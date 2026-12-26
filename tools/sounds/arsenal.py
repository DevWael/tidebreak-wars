"""Makes the sounds of the big arsenal out of nothing: lightning, beams, flames, cold, harpoons, a mortar, fireworks, domes.
Usage: arsenal.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds."""
import os
import sys
import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 44100


def clock(seconds): return np.arange(int(RATE * seconds)) / RATE
def noise(rng, n): return rng.standard_normal(n)


def band(x, low, high):
    if low and high: sos = butter(2, [low, high], "bandpass", fs=RATE, output="sos")
    elif low: sos = butter(2, low, "highpass", fs=RATE, output="sos")
    else: sos = butter(2, high, "lowpass", fs=RATE, output="sos")
    return sosfilt(sos, x)


def fade(t, attack, fall): return np.minimum(t / attack, 1) * np.exp(-t * fall)
def sweep(t, start, end, how): return np.sin(2 * np.pi * np.cumsum(end + (start - end) * np.exp(-t * how)) / RATE)
def drive(x, much): return np.tanh(x * much) / np.tanh(much)


def later(x, seconds, n):
    y = np.zeros(n)
    at = int(seconds * RATE)
    part = x[:max(0, n - at)]
    y[at:at + len(part)] = part
    return y


def room(x, rng, much=0.25, long=0.5):
    """A short tail of the open field, a little different on each side."""
    sides = []
    for _ in range(2):
        t = clock(long)
        tail = band(noise(rng, len(t)), 200, 5000) * np.exp(-t * 7 / long)
        tail /= np.sqrt((tail ** 2).sum())
        wet = fftconvolve(x, tail)[:len(x)]
        sides.append(x + much * wet)
    return np.stack(sides, 1)


def crackle(rng, t, often, fall):
    """Single sparks: short clicks of many heights."""
    x = np.zeros(len(t))
    for _ in range(int(often * t[-1])):
        at = rng.uniform(0, 1) ** 1.6 * t[-1]
        k = clock(rng.uniform(0.002, 0.012))
        click = noise(rng, len(k)) * np.exp(-k * 500) * rng.uniform(0.3, 1)
        x += later(click, at, len(t))
    return x * np.exp(-t * fall)


def lightning(rng, big):
    t = clock(1.0 if big else 0.8)
    hum = np.sign(np.sin(2 * np.pi * (100 if big else 130) * t)) * (0.6 + 0.4 * noise(rng, len(t)).clip(-1, 1))
    buzz = band(hum, 300, 6000) * fade(t, 0.002, 7)
    crack = band(noise(rng, len(t)), 900, None) * fade(t, 0.0008, 26) * 1.6
    low = sweep(t, 160, 42, 18) * fade(t, 0.002, 9) * (1.1 if big else 0.6)
    second = later(band(noise(rng, len(t)), 1500, None) * fade(t, 0.0008, 34), 0.10, len(t))
    return room(drive(crack + 0.9 * buzz + low + 0.8 * second + 1.4 * band(crackle(rng, t, 70, 4), 1200, None), 1.6), rng, 0.3)


def beam(rng):
    t = clock(0.7)
    tone = sum(np.sin(2 * np.pi * f * np.cumsum(1 - 0.12 * t) / RATE + k) / (1 + k) for k, f in enumerate((392, 587, 784, 1568)))
    air = band(noise(rng, len(t)), 3000, 9000) * 0.5
    glass = np.sin(2 * np.pi * rng.uniform(2400, 2700) * t) * np.exp(-t * 14) * 0.6
    return room((tone * 0.5 + air) * fade(t, 0.004, 6.5) + glass, rng, 0.35)


def burning(rng):
    t = clock(0.62)
    hiss = band(noise(rng, len(t)), 1800, 7000) * (0.7 + 0.3 * np.sin(2 * np.pi * 31 * t))
    tone = np.sin(2 * np.pi * 220 * t) + 0.6 * np.sin(2 * np.pi * 331 * t + 1)
    shape = np.minimum(t / 0.05, 1) * np.minimum((t[-1] - t) / 0.18, 1)
    return room((0.6 * hiss + 0.35 * tone + 0.5 * band(crackle(rng, t, 40, 0), 2000, None)) * shape, rng, 0.2)


def harpoon(rng):
    t = clock(1.1)
    thump = sweep(t, 190, 55, 22) * fade(t, 0.002, 11)
    gas = band(noise(rng, len(t)), 700, 4500) * fade(t, 0.004, 9) * 0.8
    rope = band(np.sign(np.sin(2 * np.pi * np.cumsum(48 + 70 * np.exp(-t * 2)) / RATE)) * noise(rng, len(t)), 1500, 6000) * np.minimum(t / 0.05, 1) * np.exp(-t * 3) * 0.35
    ring = later(sum(np.sin(2 * np.pi * f * t) * np.exp(-t * (6 + k)) for k, f in enumerate((830, 1370, 2110))) * 0.12, 0.05, len(t))
    return room(thump + gas + rope + ring, rng, 0.25)


def mortar(rng):
    t = clock(1.9)
    boom = sweep(t, 120, 27, 9) * fade(t, 0.004, 3.2) * 1.5
    body = band(noise(rng, len(t)), None, 420) * fade(t, 0.003, 4.5) * 2.4
    crack = band(noise(rng, len(t)), 500, 5000) * fade(t, 0.001, 20)
    return room(drive(boom + body + crack, 1.8), rng, 0.45, 1.2)


def cannon(rng):
    t = clock(1.2)
    boom = sweep(t, 210, 44, 16) * fade(t, 0.002, 6)
    crack = band(noise(rng, len(t)), 700, None) * fade(t, 0.0008, 24) * 1.2
    steel = later(sum(np.sin(2 * np.pi * f * t) * np.exp(-t * 9) for f in (310, 497, 1210)) * 0.16, 0.16, len(t))
    return room(drive(boom + crack + band(noise(rng, len(t)), None, 700) * fade(t, 0.002, 8) * 1.3 + steel, 1.7), rng, 0.4, 0.9)


def flames(rng):
    t = clock(0.75)
    roar = band(noise(rng, len(t)), 90, 1300) * (0.75 + 0.25 * band(noise(rng, len(t)), None, 18) * 14)
    air = band(noise(rng, len(t)), 1800, 6000) * 0.3
    shape = np.minimum(t / 0.06, 1) * np.minimum((t[-1] - t) / 0.22, 1)
    return room((roar + air) * shape + 0.6 * band(crackle(rng, t, 35, 0), 800, None) * shape, rng, 0.2)


def cold(rng):
    t = clock(0.75)
    hiss = band(noise(rng, len(t)), 3500, 11000) + 0.4 * band(noise(rng, len(t)), 500, 1500)
    chime = sum(later(np.sin(2 * np.pi * rng.uniform(3000, 6500) * t) * np.exp(-t * 32), rng.uniform(0.05, 0.6), len(t)) for _ in range(9)) * 0.3
    shape = np.minimum(t / 0.05, 1) * np.minimum((t[-1] - t) / 0.25, 1)
    return room(hiss * shape * 0.7 + chime, rng, 0.3)


def pulse(rng):
    t = clock(1.2)
    charge = np.sin(2 * np.pi * np.cumsum(140 + 900 * np.minimum(t / 0.16, 1) ** 2) / RATE) * np.minimum(t / 0.14, 1) * (t < 0.17) * 0.5
    drop = later(sweep(t, 900, 38, 13) * fade(t, 0.002, 4.2) * 1.3, 0.17, len(t))
    air = later(band(noise(rng, len(t)), 400, 3000) * fade(t, 0.002, 10) * 0.6, 0.17, len(t))
    return room(charge + drop + air, rng, 0.35, 0.8)


def struck_by_pulse(rng):
    t = clock(0.9)
    return room(sweep(t, 520, 45, 10) * fade(t, 0.002, 6) + 1.6 * band(crackle(rng, t, 90, 4), 1500, None), rng, 0.25)


def firework(rng):
    t = clock(0.7)
    height = rng.uniform(1300, 1900)
    whistle = np.sin(2 * np.pi * np.cumsum(height + 1100 * t + 40 * np.sin(2 * np.pi * 27 * t)) / RATE) * np.minimum(t / 0.05, 1) * np.exp(-t * 4) * 0.4
    push = band(noise(rng, len(t)), 500, 5000) * fade(t, 0.004, 7)
    return room(push + whistle, rng, 0.25)


def firework_bang(rng):
    t = clock(0.9)
    bang = band(noise(rng, len(t)), 200, 6000) * fade(t, 0.0008, 22) * 1.4 + sweep(t, 170, 60, 20) * fade(t, 0.002, 12)
    return room(drive(bang, 1.5) + 0.9 * later(band(crackle(rng, t, 80, 3), 2500, None), 0.09, len(t)), rng, 0.3)


def falcons(rng):
    t = clock(1.0)
    wings = sum(np.sign(np.sin(2 * np.pi * f * np.cumsum(1 + 0.5 * np.minimum(t / 0.4, 1)) / RATE)) for f in (118, 127, 151)) / 3
    return room((band(wings, 150, 3500) * 0.8 + band(noise(rng, len(t)), 900, 5000) * 0.35) * np.minimum(t / 0.08, 1) * np.exp(-t * 2.4) * np.minimum((t[-1] - t) / 0.2, 1), rng, 0.2)


def freeze(rng):
    t = clock(1.0)
    x = sum(later(np.sin(2 * np.pi * rng.uniform(1800, 7000) * t) * np.exp(-t * rng.uniform(18, 45)), rng.uniform(0, 1) ** 1.5 * 0.5, len(t)) for _ in range(26)) * 0.22
    crunch = band(crackle(rng, t, 120, 5), 1000, 7000) * 1.5
    return room(x + crunch, rng, 0.35)


def power_down(rng):
    t = clock(1.1)
    tone = drive(np.sin(2 * np.pi * np.cumsum(35 + 420 * np.exp(-t * 3.4)) / RATE), 2.5) * np.minimum(t / 0.01, 1) * np.exp(-t * 2.4)
    return room(band(tone, 60, 2600) + band(crackle(rng, t, 40, 5), 1500, None), rng, 0.2)


def dome_hit(rng):
    t = clock(0.8)
    x = sum(np.sin(2 * np.pi * f * rng.uniform(0.97, 1.03) * t) * np.exp(-t * (6 + 2 * k)) / (1 + 0.5 * k) for k, f in enumerate((262, 393, 659, 1108)))
    return room(x * np.minimum(t / 0.003, 1) + band(noise(rng, len(t)), 1000, 5000) * fade(t, 0.001, 30) * 0.8, rng, 0.45, 0.8)


def dome_down(rng):
    t = clock(1.7)
    x = sum(np.sin(2 * np.pi * np.cumsum(f * (0.35 + 0.65 * np.exp(-t * 1.9))) / RATE) / (1 + 0.4 * k) for k, f in enumerate((262, 393, 659, 990)))
    glass = band(crackle(rng, t, 90, 2.5), 2000, None) * 1.3
    return room(x * np.minimum(t / 0.005, 1) * np.exp(-t * 2.2) + glass + sweep(t, 120, 35, 6) * fade(t, 0.003, 4), rng, 0.45, 1.2)


SOUNDS = {
    "shot_storm-lightning": (lambda r: lightning(r, True), 4), "shot_windmill-lightning": (lambda r: lightning(r, False), 3), "shot_lens-beam": (beam, 3),
    "shot_burning-mirror": (burning, 3), "shot_harpoons": (harpoon, 2), "shot_siege-shells": (mortar, 2), "shot_vanishing-shells": (cannon, 3),
    "shot_fire-jets": (flames, 3), "shot_cold-stream": (cold, 3), "shot_pulse-wave": (pulse, 2), "impact_pulse-wave": (struck_by_pulse, 2),
    "shot_firework-rockets": (firework, 4), "impact_firework-rockets": (firework_bang, 4), "shot_falcons": (falcons, 2),
    "freeze": (freeze, 2), "power_down": (power_down, 2), "dome_hit": (dome_hit, 3), "dome_down": (dome_down, 1),
}

for which, (name, (make, count)) in enumerate(SOUNDS.items()):
    for n in range(count):
        x = make(np.random.default_rng(1000 * which + n))
        x = x * np.minimum(np.arange(len(x))[::-1] / (0.03 * RATE), 1)[:, None]
        sf.write(os.path.join(sys.argv[1], f"{name}{n}.wav"), x / np.abs(x).max() * 0.7, RATE, subtype="PCM_16")
