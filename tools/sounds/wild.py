#!/usr/bin/env python3
"""Makes the sounds of the wild land out of numbers: the roll of a mountain that works, and the moment when it opens. No recording is used.
  python3 tools/sounds/wild.py     needs numpy, scipy and ffmpeg; then python3 tools/sounds/level.py"""
import subprocess
import wave
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt

R = 44100
OUT = Path(__file__).resolve().parents[2] / 'game' / 'sounds'
dice = np.random.default_rng(11)


def band(sound, low, high, order=2):
    return sosfilt(butter(order, [low, high], 'band', fs=R, output='sos'), sound)


def noise(seconds):
    return dice.normal(size=int(R * seconds))


def slow(seconds, speed):
    """A soft random line from 0 to 1."""
    n = int(seconds * speed) + 3
    return np.interp(np.arange(int(R * seconds)) / R * speed, np.arange(n), dice.uniform(0, 1, n))


def full(sound, top=.8):
    return np.tanh(sound / np.abs(sound).max() * 1.6) / np.tanh(1.6) * top


def save(name, sound):
    path = OUT / f'{name}.wav'
    with wave.open(str(path), 'wb') as file:
        file.setparams((1, 2, R, 0, 'NONE', ''))
        file.writeframes((sound * 32767).astype('<i2').tobytes())
    return path


# The roll: deep, uneven, with thuds of clots that fall back and a rush of gas. Its end goes over into its beginning.
long, over = 24, 3
s = long + over
roll = 1.0 * band(noise(s), 24, 75) * (.45 + .9 * slow(s, 1.7) ** 2) + .55 * band(noise(s), 70, 210) * (.3 + slow(s, 2.6) ** 2) + .10 * band(noise(s), 400, 2400) * slow(s, 3.1) ** 3
roll /= np.abs(roll).max()
for at in np.cumsum(dice.uniform(.35, 1.5, 24)):
    start, t = int(at * R), np.arange(int(R * .9)) / R
    if start + len(t) > len(roll):
        break
    roll[start:start + len(t)] += dice.uniform(.15, .5) * np.sin(2 * np.pi * (34 * t + 9 * (1 - np.exp(-t / .06)) / 6)) * np.exp(-t / .22)
n, join = int(R * long), int(R * over)
fade = np.sqrt(np.linspace(0, 1, join))
roll[:join] = roll[:join] * fade + roll[n:n + join] * fade[::-1]
path = save('mountain', full(roll[:n], .7))
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', path, '-c:a', 'libvorbis', '-q:a', '4', OUT / 'mountain.ogg'], check=True)
path.unlink()

# It opens: a crack, the blow, and the long roll that comes back from the hills.
for number in range(2):
    t = np.arange(int(R * 7)) / R
    blow = np.sin(2 * np.pi * (26 * t + 62 * .11 * (1 - np.exp(-t / .11)))) * np.exp(-t / .75) * 1.5
    crack = band(noise(7), 180, 5200) * np.exp(-t / .09) * .9
    roar = band(noise(7), 38, 260) * (np.exp(-t / 1.5) * .9 + .35 * np.exp(-((t - 1.3 - .4 * number) / .5) ** 2)) * (.6 + .8 * slow(7, 5))
    fire = band(noise(7), 500, 3000) * np.clip(t / .3, 0, 1) * np.exp(-t / 1.7) * .16 * slow(7, 9)
    whole = blow / 1.5 + crack / np.abs(crack).max() * .5 + roar / np.abs(roar).max() * .8 + fire / np.abs(fire).max() * .12
    save(f'eruption{number}', full(whole * np.minimum(1, (7 - t) / 1.5), .85))
