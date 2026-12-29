#!/usr/bin/env python3
"""Makes the sound of chalk on stone out of numbers: three short strokes, and a hand that wipes. No recording is used.
  python3 tools/sounds/chalk.py"""
import wave
from pathlib import Path
import numpy as np

R = 44100
OUT = Path(__file__).resolve().parents[2] / 'game' / 'sounds'
dice = np.random.default_rng(11)


def band(sound, low, high):
    """Only what lies between two pitches, with soft edges."""
    f = np.fft.rfftfreq(len(sound), 1 / R)
    keep = 1 / (1 + (low / np.maximum(f, 1)) ** 6) / (1 + (f / high) ** 6)
    return np.fft.irfft(np.fft.rfft(sound) * keep, len(sound))


def slow(count, points):
    return np.interp(np.arange(count), np.linspace(0, count, points), dice.uniform(0, 1, points))


def stroke(long, low, high, rough):
    n = int(R * long)
    t = np.arange(n) / n
    grain = band(dice.normal(size=n), low, high) + 0.55 * band(dice.normal(size=n), low * 0.35, low * 0.9)
    # The stick jumps over the grains of the stone: many tiny pushes, never two alike.
    pushes = slow(n, int(long * rough)) ** 2.2
    press = np.sin(np.pi * t ** 0.62) ** 0.7 * (0.65 + 0.35 * slow(n, 7))
    tap = band(dice.normal(size=n), 900, 3800) * np.exp(-np.arange(n) / R / 0.006) * 0.9
    return grain * pushes * press + tap


def save(name, sound, loud):
    sound = sound / np.abs(sound).max() * loud
    edge = int(R * 0.004)
    sound[:edge] *= np.linspace(0, 1, edge)
    sound[-edge:] *= np.linspace(1, 0, edge)
    with wave.open(str(OUT / f'{name}.wav'), 'wb') as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(R)
        file.writeframes((sound * 32767).astype('<i2').tobytes())


for number, (long, low, high) in enumerate(((0.21, 1900, 6200), (0.26, 1600, 5600), (0.18, 2200, 6800))):
    save(f'chalk{number}', stroke(long, low, high, 420), 0.5)
save('chalkoff', stroke(0.38, 500, 2400, 90), 0.4)
