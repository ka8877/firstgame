"""Bake the actual Korean cast recordings into WebGL-safe A/I/O blend-shape curves.

Run from the project root after re-recording lines. Requires FFmpeg, NumPy and SciPy.
The first two vocal-tract resonances distinguish an open, forward or rounded vowel.
Unvoiced intervals and silence relax the jaw, including pauses inside a sentence.
"""
import argparse
import base64
import json
from pathlib import Path
import subprocess

import numpy as np
from scipy.linalg import solve_toeplitz
from scipy.signal import correlate, find_peaks


SAMPLE_RATE = 12000
FRAME_RATE = 25
HOP = SAMPLE_RATE // FRAME_RATE
WINDOW = 480
TAPER = np.hamming(WINDOW)
ORDER = 14


def wav_samples(path):
    command = ["ffmpeg", "-v", "error", "-nostdin", "-i", str(path), "-f", "f32le",
               "-ac", "1", "-ar", str(SAMPLE_RATE), "pipe:1"]
    raw = subprocess.run(command, check=True, stdout=subprocess.PIPE).stdout
    return np.frombuffer(raw, dtype="<f4").astype(float)


def formants(frame):
    emphasized = np.r_[frame[0], frame[1:] - .97 * frame[:-1]] * TAPER
    correlation = correlate(emphasized, emphasized, mode="full", method="fft")[WINDOW-1:WINDOW+ORDER]
    correlation[0] *= 1.0001
    predictor = solve_toeplitz(correlation[:-1], correlation[1:])
    poles = np.roots(np.r_[1, -predictor])
    positive = poles[poles.imag > 0]
    frequency = np.angle(positive) * SAMPLE_RATE / (2 * np.pi)
    bandwidth = -np.log(np.maximum(1e-8, np.abs(positive))) * SAMPLE_RATE / np.pi
    candidates = sorted(frequency[(bandwidth < 470) & (frequency > 220) & (frequency < 3500)])
    first = next((x for x in candidates if x < 1070), None)
    if first is None:
        return None
    second = next((x for x in candidates if x > max(720, first + 190)), None)
    return (first, second) if second is not None else None


def periodicity(frame):
    # Normalize by the energy of the overlapping parts, so low male notes do not
    # lose their voiced label simply because their period is longer.
    corr = correlate(frame, frame, mode="full", method="fft")[WINDOW-1:]
    energy = np.r_[0, np.cumsum(frame * frame)]
    lags = np.arange(30, 173)
    score = corr[lags] / np.sqrt(np.maximum(1e-16, energy[WINDOW-lags] * (energy[-1] - energy[lags])))
    peaks, _ = find_peaks(score)
    return max(0, score[peaks].max()) if len(peaks) else 0


def measure(samples):
    if len(samples) < WINDOW:
        raise ValueError("Speech recording shorter than one analysis window")
    # Window centers coincide with the AudioSource clock. Both ends are padded
    # explicitly so an abrupt clip ending cannot leave a half-open mouth.
    padded = np.pad(samples, (WINDOW//2, WINDOW + HOP))
    count = int(np.ceil(len(samples) / HOP)) + 1
    frames = np.lib.stride_tricks.sliding_window_view(padded, WINDOW)[::HOP][:count]
    rms_db = 10 * np.log10(np.maximum(1e-12, np.mean(frames * frames, axis=1)))
    speech_db = np.percentile(rms_db, 88)
    gate = max(-56, speech_db - 35)
    poses = np.zeros((count, 3))
    for i, (frame, level) in enumerate(zip(frames, rms_db)):
        if level <= gate:
            continue
        frame = frame - np.mean(frame)
        resonant = np.clip((periodicity(frame) - .24) / .57, 0, 1)
        amplitude = np.clip((level - gate) / (speech_db - gate + .01), 0, 1)
        resonances = formants(frame)
        # Fricatives can part the lips slightly, but do not take on a sustained
        # open vowel shape. Plosive closures are left closed.
        if resonances is None:
            poses[i, 0] = amplitude * (3 + 9 * resonant)
            continue
        f1, f2 = resonances
        opening = np.clip((f1 - 310) / 470, 0, 1)
        front = np.clip((f2 - 1430) / 810, 0, 1) * (1 - .70 * opening)
        roundness = np.clip((1750 - f2) / 710, 0, 1) * (1 - .72 * opening)
        poses[i] = amplitude * np.array([3 + resonant * (8 + 31 * opening),
                                        resonant * front * 29, resonant * roundness * 34])
    # Coarticulation across one neighbouring frame; keep truly silent frames shut.
    expanded = np.pad(poses, ((1, 1), (0, 0)), mode="edge")
    poses = .16 * expanded[:-2] + .68 * expanded[1:-1] + .16 * expanded[2:]
    poses[rms_db <= gate] = 0
    poses[-1] = 0
    return np.rint(poses).astype(np.uint8)


def source_clips(folder):
    # Follow the playback manifests: several original lines share a score, and
    # archived recordings in this folder need not be packaged a second time.
    paths = set()
    for manifest in sorted(folder.glob("*.json")):
        data = json.loads(manifest.read_text(encoding="utf-8"))
        for line in data.get("lines", []):
            path = line.get("resourcePath", "")
            if path.startswith("Voice/"):
                paths.add(folder.parents[1] / (path + ".ogg"))
    if not paths:
        raise ValueError("No recorded speech resources found in cast manifests")
    if len(paths) != len({p.stem for p in paths}):
        raise ValueError("Each recorded performance needs a distinct clip name")
    return sorted(paths)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--folder", type=Path, default=Path("Games/PathOfDawn/Assets/Resources/Voice/GospelNativity"))
    parser.add_argument("--check", action="store_true", help="verify committed curves against all source recordings")
    args = parser.parse_args()
    rows = []
    for clip in source_clips(args.folder):
        poses = measure(wav_samples(clip))
        rows.append({"name": clip.stem, "weights": base64.b64encode(poses.tobytes()).decode("ascii")})
    result = json.dumps({"frameRate": FRAME_RATE, "clips": rows}, indent=2) + "\n"
    target = args.folder / "speech-articulation.json"
    if args.check:
        if result != target.read_text(encoding="utf-8"):
            raise SystemExit("Recorded dialogue and facial timing differ; regenerate speech-articulation.json")
    else:
        target.write_text(result, encoding="utf-8")
    print(f"Verified {len(rows)} recorded performances at {FRAME_RATE} poses per second.")


if __name__ == "__main__":
    main()
