#!/usr/bin/env python3
"""Makes the horns of the ships that greet a victory out of numbers: two pipes that are not quite in tune, and their echo from the coast. No recording is used.
  python3 tools/sounds/horns.py     then python3 tools/sounds/level.py if it should be as loud as the others"""
import wave
from pathlib import Path
import numpy as np

R = 44100
OUT = Path(__file__).resolve().parents[2] / 'game' / 'sounds'
dice = np.random.default_rng(11)


def pipe(note, long, bright):
    """Air through one pipe: it begins a little too low, and the higher parts come later and go first."""
    t = np.arange(int(R * long)) / R
    blown = np.minimum(1, t / .16) * np.minimum(1, (long - t) / .32)
    tone = note * (1 - .045 * np.exp(-t / .07) - .03 * np.clip((t - long + .3) / .3, 0, 1) + .0016 * np.sin(2 * np.pi * 5.1 * t))
    turn = 2 * np.pi * np.cumsum(tone) / R
    sound = np.zeros_like(t)
    for n in range(1, 26):
        # The mouth of the horn lifts what lies around 500 Hz.
        share = bright ** (n - 1) / n ** .55 * (1 + 1.6 * np.exp(-((note * n - 520) / 260) ** 2))
        sound += share * np.sin(n * turn + dice.uniform(0, 6)) * blown ** (1 + .16 * n)
    air = np.convolve(dice.normal(size=len(t)), np.ones(24) / 24, 'same')
    return sound + .5 * air * blown


for number, (low, high, long) in enumerate(((98.0, 123.6, 1.9), (73.6, 110.4, 2.5), (130.8, 164.4, 1.5))):
    dry = pipe(low, long, .86) + .8 * pipe(high, long, .84)
    whole = np.zeros(int(R * (long + 2.4)))
    whole[:len(dry)] += dry
    for after, share, dull in ((.31, .20, 30), (.52, .15, 50), (.83, .11, 80), (1.27, .07, 120), (1.8, .04, 160)):
        back = np.convolve(dry, np.hanning(dull) / np.hanning(dull).sum(), 'same')[:len(whole) - int(after * R)]
        whole[int(after * R):int(after * R) + len(back)] += share * back
    whole *= np.minimum(1, (len(whole) - np.arange(len(whole))) / (R * .5))
    whole = np.tanh(whole / np.abs(whole).max() * 1.5) * .42
    with wave.open(str(OUT / f'horn{number}.wav'), 'wb') as file:
        file.setparams((1, 2, R, 0, 'NONE', ''))
        file.writeframes((whole * 32767).astype('<i2').tobytes())
