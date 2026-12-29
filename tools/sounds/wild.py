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

# The horn of a ship on which nobody is: two low reeds that do not quite agree, far away in the fog.
t = np.arange(int(R * 5.5)) / R
horn = sum(np.sin(2 * np.pi * f * k * t * (1 - .012 * np.clip((t - 3.1) / .8, 0, 1)) + k) / k ** 1.25 for f in (87.3, 88.4, 130.6) for k in range(1, 9))
blown = np.clip(t / .16, 0, 1) * np.clip((3.6 - t) / .45, 0, 1)
horn = band(horn, 60, 1500) * blown
for late, part in ((.37, .32), (.81, .20), (1.3, .11)):
    back = np.zeros_like(horn)
    back[int(late * R):] = horn[:-int(late * R)]
    horn = horn + part * band(back, 60, 700)
save('foghorn0', full(horn * np.minimum(1, (5.5 - t) / .8), .7))

# It runs aground: the blow, plates that groan, and gravel under the keel.
t = np.arange(int(R * 7)) / R
blow = np.sin(2 * np.pi * (31 * t + 40 * .14 * (1 - np.exp(-t / .14)))) * np.exp(-t / .6)
groan = np.zeros_like(t)
for at, f, lasts in ((.15, 74, 2.6), (1.1, 52, 2.9), (2.3, 97, 1.9), (3.4, 61, 2.6)):
    s = np.clip(t - at, 0, None)
    bend = f * (1 + .22 * np.sin(2 * np.pi * .55 * s) + .06 * slow(7, 7))
    phase = 2 * np.pi * np.cumsum(bend) / R
    groan += sum(np.sin(phase * k * 1.007 ** k) / k for k in range(1, 12)) * np.clip(s / .25, 0, 1) * np.exp(-(s / lasts) ** 2 * 2.2) * (t > at)
gravel = band(noise(7), 220, 4200) * slow(7, 22) ** 3 * np.exp(-t / 1.9)
clang = sum(np.sin(2 * np.pi * f * np.clip(t - at, 0, None)) * np.exp(-np.clip(t - at, 0, None) / .35) * (t > at) for at, f in ((.5, 311), (.5, 497), (1.3, 266), (1.35, 713), (2.1, 388), (2.9, 341)))
whole = blow + band(groan, 45, 1800) / np.abs(groan).max() * .75 + gravel / np.abs(gravel).max() * .6 + band(clang, 200, 3000) / np.abs(clang).max() * .28
save('aground0', full(whole * np.minimum(1, (7 - t) / 1.5), .85))
