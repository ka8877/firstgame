"""Render the three original Nazareth packing sounds; no external samples."""
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile


RATE = 32000
OUTPUT = Path(__file__).resolve().parents[3] / "Games/PathOfDawn/Assets/Resources/Audio/GospelStorybook"


def timeline(duration):
    return np.arange(round(RATE * duration)) / RATE


def texture(rng, length, low, high):
    band = signal.butter(2, [low, high], btype="bandpass", fs=RATE, output="sos")
    tone = signal.sosfilt(band, rng.standard_normal(length))
    return tone / np.sqrt(np.mean(tone ** 2))


def swell(t, start, length):
    phase = np.clip((t - start) / length, 0, 1)
    return np.sin(phase * np.pi) ** 2


def contact(t, start, attack, decay):
    age = np.maximum(t - start, 0)
    return (1 - np.exp(-age / attack)) * np.exp(-age / decay)


def bread():
    rng = np.random.default_rng(421)
    t = timeline(.34)
    # Fingertips brush a floury crust, followed by one soft board contact.
    crust = texture(rng, len(t), 1000, 3900)
    sound = .14 * crust * (swell(t, .012, .064) + .67 * swell(t, .086, .108))
    for start in rng.uniform(.042, .185, 17):
        sound += rng.uniform(.07, .17) * contact(t, start, .0004, .003) * crust
    sound += .42 * contact(t, .087, .002, .023) * texture(rng, len(t), 96, 350)
    return sound


def water():
    rng = np.random.default_rng(458)
    t = timeline(.54)
    # A porous clay vessel leaves the table. Water displaces, then rocks back.
    sound = .34 * texture(rng, len(t), 140, 480) * contact(t, .013, .002, .026)
    waterbed = texture(rng, len(t), 240, 980)
    sound += waterbed * (.18 * swell(t, .034, .173) + .115 * swell(t, .21, .176))
    for start, base, strength in [(0.078, 515, .43), (.133, 386, .25), (.259, 463, .32), (.339, 359, .15)]:
        age = np.maximum(t - start, 0)
        # Rising bubble pitch and quick damping give each liquid pocket a distinct release.
        phase = 2 * np.pi * base * (age - .009 * (1 - np.exp(-age / .035)))
        bubble = np.sin(phase) + .19 * np.sin(2 * phase)
        sound += strength * contact(t, start, .004, .023) * bubble
    return sound


def wrap():
    rng = np.random.default_rng(487)
    t = timeline(.64)
    # One broad fold, then a shorter cross-grain pull and a muffled landing.
    weave = texture(rng, len(t), 1200, 6800)
    folds = texture(rng, len(t), 280, 1800)
    creases = np.arange(0, t[-1] + .011, .011)
    grain = np.interp(t, creases, rng.uniform(.45, 1, len(creases)))
    sound = (.13 * weave * grain + .13 * folds) * (swell(t, .014, .229) + .82 * swell(t, .264, .171))
    sound += .091 * folds * swell(t, .435, .126)
    sound += .18 * texture(rng, len(t), 100, 420) * contact(t, .475, .006, .027)
    return sound


def render(name, sound):
    sound[:128] *= np.linspace(0, 1, 128)
    sound[-128:] *= np.linspace(1, 0, 128)
    sound *= .34 / np.max(np.abs(sound))
    wavfile.write(OUTPUT / f"visit-{name}.wav", RATE, np.rint(sound * 32767).astype("<i2"))


if __name__ == "__main__":
    for name, make_sound in (("bread", bread), ("water", water), ("wrap", wrap)):
        render(name, make_sound())
