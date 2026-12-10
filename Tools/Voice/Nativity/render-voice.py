#!/usr/bin/env python3
"""Render the exact Korean story lines using the stock Supertonic 2 cast, fully offline.

Provide the pinned model directory (onnx/, voice_styles/) and its pinned Python
reference helper. The game ships finished recordings and does not ship inference code.
"""
import argparse
import hashlib
import importlib.util
import io
import json
from pathlib import Path
import re
import subprocess

import numpy as np
import onnxruntime as ort
import soundfile as sf

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ASSETS = Path("Games/PathOfDawn/Assets/Resources")
VOICE = ASSETS / "Voice/GospelNativity"
PACKS = (("nativity-voice", "production"), ("visitation-voice", "visitation-production"))
# Stock speaker embeddings, speech rate and the breath between sentences in seconds.
CAST = {
    "이야기": ("F3", 1.09, .21), "마리아": ("F1", 1.03, .20), "엘리사벳": ("F5", 1.01, .27),
    "요셉": ("M2", 1.04, .19), "어린 예수": ("M1", 1.08, .16), "성인 예수": ("M3", 1.00, .27),
    "주의 사자": ("M4", 1.04, .24), "가브리엘": ("M4", 1.01, .27), "천사": ("M4", 1.04, .23),
    "천군": ("M1", 1.06, .19), "시므온": ("M5", .97, .28), "세례 요한": ("M2", .98, .24),
    "목자": ("M1", 1.11, .14), "목자들": ("M1", 1.08, .17), "성전 길잡이": ("M3", 1.08, .18),
    "성전의 선생": ("M5", 1.04, .23), "율법 선생": ("M2", 1.04, .20),
    "요단 길잡이": ("M4", 1.07, .19), "하늘에서 들린 소리": ("M5", 1.02, .26),
}
# Mark breaths and interrogatives in printed verses that have no punctuation.
# Words and the exact subtitle hashes remain unchanged.
SPOKEN_PUNCTUATION = {
    "birth-birth-good-news:1": "무서워 말라. 보라, 내가 온 백성에게 미칠 큰 기쁨의 좋은 소식을 너희에게 전하노라.",
    "birth-birth-good-news:2": "오늘날 다윗의 동네에 너희를 위하여 구주가 나셨으니, 곧 그리스도 주시니라.",
    "parents-reunite:0": "아이야, 어찌하여 우리에게 이렇게 하였느냐? 보라, 네 아버지와 내가 근심하여 너를 찾았노라.",
    "parents-reunite:1": "어찌하여 나를 찾으셨나이까? 내가 내 아버지 집에 있어야 될 줄을 알지 못하셨나이까?",
    "baptism-request:1": "이제 허락하라. 우리가 이와 같이 하여 모든 의를 이루는 것이 합당하니라.",
}

# Individual takes keep the role's timbre and adjust only emphasis and tempo.
RETAKES = {
    "birth-road-bethlehem:0": ("갈릴리 나사렛. 마리아는, 다윗의 집안 사람 요셉과 정혼한 처녀였습니다.", 1.04, "take-5"),
    "listening-court:1": ("회랑을 따라, 들어오렴. 함께 앉을 자리가 있단다.", 1.00, "take-4"),
}

def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

def voiced_span(wave, rate):
    # Keep soft consonants and natural intra-sentence silence. Only crop outside the utterance.
    active = np.flatnonzero(np.abs(wave) > .008)
    if not len(active):
        raise ValueError("Synthesis produced silence")
    return wave[max(0, active[0] - int(rate * .075)): min(len(wave), active[-1] + int(rate * .095))]

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--model-dir", type=Path, required=True)
    parser.add_argument("--helper", type=Path, required=True)
    args = parser.parse_args()
    pin = json.loads((HERE / "supertonic-model.json").read_text())
    if sha(args.helper) != pin["referenceHelper"]["sha256"]:
        raise ValueError("Reference helper SHA differs from the pinned Supertonic 2 revision")
    for rel, checksum in pin["files"].items():
        if sha(args.model_dir / rel) != checksum:
            raise ValueError("Model content differs: " + rel)
    spec = importlib.util.spec_from_file_location("pinned_supertonic", args.helper)
    helper = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(helper)
    opts = ort.SessionOptions()
    opts.intra_op_num_threads, opts.inter_op_num_threads = 2, 1
    folder = str(args.model_dir / "onnx")
    model = helper.TextToSpeech(helper.load_cfgs(folder), helper.load_text_processor(folder),
                                *helper.load_onnx_all(folder, opts, ["CPUExecutionProvider"]))
    styles = {name: helper.load_voice_style([str(args.model_dir / "voice_styles" / (name + ".json"))])
              for name in sorted({row[0] for row in CAST.values()})}
    script = json.loads((HERE / "dialogue-lines.json").read_text())["lines"]
    for manifest, production in PACKS:
        path = ROOT / VOICE / (manifest + ".json")
        table = {"lines": [row.copy() for row in script
                           if (row["beatIndex"] < 0) == (manifest == "visitation-voice")]}
        table.update(version="korean-cast-december-2026", provider="Supertone Supertonic 2 (offline)",
                     speakerDescription="Korean dialogue cast with stock female and male speaker embeddings.")
        recordings = []
        for row in table["lines"]:
            role = row["speaker"]
            if role == "예수님":
                role = "어린 예수" if row["questId"] == "parents-reunite" else "성인 예수"
            style, speed, pause = CAST[role]
            text = row["text"]
            marked = SPOKEN_PUNCTUATION.get(row["key"], text)
            take = ""
            if row["key"] in RETAKES:
                marked, speed, take = RETAKES[row["key"]]
            if re.sub(r"\W", "", marked) != re.sub(r"\W", "", text):
                raise ValueError("Spoken words differ from subtitle: " + row["key"])
            if hashlib.sha256(text.encode()).hexdigest() != row["textSha256"]:
                raise ValueError("Changed subtitle hash: " + row["key"])
            row.update(speechText=marked, castVoice=style, castRole=role)
            np.random.seed(int(hashlib.sha256((row["key"] + take).encode()).hexdigest()[:8],16))
            segments = re.split(r"(?<=[.!?])\s+", marked.strip())
            pieces = []
            for index, segment in enumerate(segments):
                if index:
                    pieces.append(np.zeros(round(pause * model.sample_rate), dtype=np.float32))
                voiced, duration = model(segment, "ko", styles[style], total_step=12, speed=speed)
                pieces.append(voiced_span(voiced[0,:round(float(duration[0]) * model.sample_rate)], model.sample_rate))
            wav = io.BytesIO()
            sf.write(wav, np.concatenate(pieces), model.sample_rate, format="WAV", subtype="FLOAT")
            rel = ASSETS / (row["resourcePath"] + ".ogg")
            subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", "pipe:0",
                            "-af", "loudnorm=I=-18:TP=-2:LRA=8", "-ac", "1", "-ar", "32000",
                            "-c:a", "libvorbis", "-q:a", "2", "-fflags", "+bitexact",
                            "-map_metadata", "-1", str(ROOT/rel)], input=wav.getvalue(), check=True)
            info = sf.info(ROOT / rel)
            recordings.append(dict(key=row["key"], speaker=row["speaker"], castRole=role, castVoice=style,
                                   speed=speed, resourcePath=row["resourcePath"], textSha256=row["textSha256"],
                                   file=rel.as_posix(), bytes=(ROOT / rel).stat().st_size, sha256=sha(ROOT / rel),
                                   seconds=info.duration, sampleRate=info.samplerate, channels=info.channels))
            print(row["key"], role, style, round(info.duration,2), flush=True)
        write_json(path,table)
        write_json(HERE/(production + ".json"), dict(provider=table["provider"], model=pin["model"],
                   modelRevision=pin["revision"], modelLicense="OpenRAIL-M", onnxRuntime=ort.__version__,
                   denoisingSteps=12, codec="mono 32 kHz Vorbis quality 2", targetLufs=-18,
                   truePeakDb=-2, manifest=dict(file=path.relative_to(ROOT).as_posix(), sha256=sha(path)),
                   generator=dict(file=Path(__file__).resolve().relative_to(ROOT).as_posix(), sha256=sha(Path(__file__))),
                   voiceCloning=False, paidApi=False, totalBytes=sum(item["bytes"] for item in recordings),
                   lines=recordings))

if __name__ == "__main__":
    main()
