#!/usr/bin/env python3
"""Makes the sound of the living world out of numbers: the bell of a village, rung in a hurry. No recording is used.
  python3 tools/sounds/life.py     then python3 tools/sounds/level.py if it should be as loud as the others"""
import wave
from pathlib import Path
import numpy as np

R = 44100
OUT = Path(__file__).resolve().parents[2] / 'game' / 'sounds'
dice = np.random.default_rng(5)


def strike(note, loud, long=2.6):
    """One stroke on a small ship's bell: partials that are no harmonics, each dying at its own speed."""
    t = np.arange(int(R * long)) / R
    sound = np.zeros_like(t)
    for ratio, share, dies in ((0.5, .22, 1.5), (1, .55, 1.1), (1.19, .32, .85), (1.51, .2, .65), (2.0, .5, .55), (2.74, .22, .32), (3.76, .15, .2), (5.1, .1, .11), (6.6, .06, .07)):
        for beat in (-.0012, .0011):
            sound += .5 * share * np.sin(2 * np.pi * note * ratio * (1 + beat) * t + dice.uniform(0, 6)) * np.exp(-t / dies)
    sound += .12 * dice.normal(size=len(t)) * np.exp(-t / .004)
    return loud * sound * np.minimum(1, t / .0015)


for number, note in enumerate((742, 655)):
    whole = np.zeros(int(R * 6.2))
    at = 0.0
    for n in range(10):
        one = strike(note, (.75 if n % 2 else 1) * (1 - .05 * n) * dice.uniform(.9, 1.05))
        start = int(at * R)
        end = min(len(whole), start + len(one))
        whole[start:end] += one[:end - start]
        at += .36 + dice.uniform(-.025, .03)
    whole *= np.minimum(1, (len(whole) - np.arange(len(whole))) / (R * .8))
    whole = np.tanh(whole / np.abs(whole).max() * 1.1) * .62
    with wave.open(str(OUT / f'bell{number}.wav'), 'wb') as file:
        file.setparams((1, 2, R, 0, 'NONE', ''))
        file.writeframes((whole * 32767).astype('<i2').tobytes())
