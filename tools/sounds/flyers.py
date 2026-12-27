"""Makes the sounds of the aircraft of the big arsenal out of nothing: their weapons, the hook, and the cold bomb.
Usage: flyers.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds."""
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

# warriors.py writes its files when it is loaded, so only its tools are taken: everything above the list of its sounds.
_source = Path(__file__).with_name("warriors.py").read_text().split("\nSOUNDS = {")[0]
exec(compile(_source, str(Path(__file__).with_name("warriors.py")), "exec"))


def burst(rng, count, step, high, low, long, bark=1.0):
    """Shots so close together that they become one rough tone."""
    t = clock(long)
    x = np.zeros(len(t))
    for n in range(count):
        k = clock(0.22)
        one = band(noise(rng, len(k)), high * 0.4, high) * fade(k, 0.0006, 48) * bark + sweep(k, low * 2.4, low, 34) * fade(k, 0.001, 24)
        x += later(one * rng.uniform(0.85, 1), n * step * rng.uniform(0.96, 1.04), len(t))
    return t, x


def rain_guns(rng):
    """A heavy gun that falls from high above: a deep tearing, and the echo of the ground."""
    t, x = burst(rng, 6, 0.045, 2600, 70, 1.0, 1.4)
    echo = later(band(x, None, 700), 0.16, len(t)) * 0.5
    return room(drive(x + echo, 1.8), rng, 0.35, 0.8)


def dragon_guns(rng):
    """Seven guns one after the other, and a gong that hums with them."""
    t, x = burst(rng, 7, 0.036, 4200, 105, 0.9)
    gong = bells(t, (196, 311, 523, 790), 5, rng, 0.01) * 0.35
    return room(drive(x, 1.6) + gong, rng, 0.3, 0.7)


def sharp_feathers(rng):
    """Two blades of steel fly off with a ring, on one beat of the wing."""
    t = clock(0.85)
    beat = band(noise(rng, len(t)), 90, 900) * np.exp(-((t - 0.08) / 0.06) ** 2) * 1.5
    ring = sum(later(bells(t, (1740 * f, 2890 * f, 4310 * f), 15, rng, 0.02) + band(noise(rng, len(t)), 2500, None) * fade(t, 0.001, 45), 0.05 + 0.11 * n, len(t)) for n, f in enumerate((1.0, 1.12)))
    return room(beat + ring * 0.7, rng, 0.35, 0.7)


def boar_rockets(rng):
    """Eight rockets out of their tubes, a ragged row of coughs and one long hiss."""
    t = clock(1.7)
    x = np.zeros(len(t))
    for n in range(8):
        k = clock(0.7)
        cough = band(noise(rng, len(k)), 130, 1500) * fade(k, 0.003, 13) * 1.4 + sweep(k, 170, 60, 22) * fade(k, 0.002, 16)
        hiss = band(noise(rng, len(k)), 1300, 6500) * np.minimum(k / 0.03, 1) * np.exp(-k * 7) * 0.7
        x += later((cough + hiss) * rng.uniform(0.7, 1), n * 0.135 * rng.uniform(0.9, 1.1), len(t))
    return room(drive(x, 1.6), rng, 0.3, 0.8)


def glider_lightning(rng):
    """The coil charges, and the arc snaps over the water."""
    t = clock(1.2)
    rise = np.sin(2 * np.pi * np.cumsum(120 + 900 * np.minimum(t / 0.12, 1) ** 2) / RATE) * (t < 0.13) * t / 0.12 * 0.5
    arc = lightning(rng, True).mean(1)
    water = later(band(noise(rng, len(t)), 500, 5000) * fade(t, 0.03, 7), 0.22, len(t)) * 0.35
    return room(rise + later(arc / np.abs(arc).max(), 0.11, len(t)) * 1.3 + water, rng, 0.4, 0.9)


def talon_charge(rng):
    """A small cry that falls as the bird dives."""
    t = clock(0.7)
    k = np.clip(t / 0.4, 0, 1)
    height = rng.uniform(2600, 3000) * (1 - 0.45 * k)
    cry = np.sin(2 * np.pi * np.cumsum(height) / RATE) * (1 + 0.6 * np.sin(2 * np.pi * 75 * t)) * np.sin(np.pi * k) * 0.6
    air = band(noise(rng, len(t)), 600, 4200) * np.sin(np.pi * np.clip(t / 0.55, 0, 1)) ** 2 * 0.6
    return room(cry + air, rng, 0.3)


def frost_bomb(rng):
    """A dull burst, and then everything around it cracks and freezes."""
    t = clock(2.2)
    dull = sweep(t, 150, 38, 10) * fade(t, 0.002, 5) * 1.3 + band(noise(rng, len(t)), None, 700) * fade(t, 0.003, 8) * 1.6
    hiss = band(noise(rng, len(t)), 2200, 9000) * fade(t, 0.05, 2.6) * 0.7
    ice = band(crackle(rng, t, 90, 1.6), 1500, 9000) * 1.1 + sum(later(np.sin(2 * np.pi * rng.uniform(1800, 5600) * t) * np.exp(-t * 14), rng.uniform(0.1, 1.5) ** 1.2, len(t)) for _ in range(18)) * 0.2
    return room(drive(dull, 1.5) + hiss + ice, rng, 0.4, 1.0)


def hook(rng):
    """A winch lets its cable run, faster and faster."""
    t = clock(1.6)
    x = np.zeros(len(t))
    at, step = 0.0, 0.09
    while at < 1.35:
        k = clock(0.06)
        x += later(bells(k, (830, 1370, 2650), 60, rng, 0.05) + band(noise(rng, len(k)), 1500, 6000) * fade(k, 0.0008, 90) * 0.8, at, len(t))
        at, step = at + step, max(0.026, step * 0.94)
    motor = band(np.sign(np.sin(2 * np.pi * np.cumsum(60 + 60 * np.minimum(t / 1.2, 1)) / RATE)), 100, 1200) * ends(t, 0.1, 0.2) * 0.4
    return room(x * 0.7 + motor, rng, 0.25)


def lift(rng):
    """A clamp shuts, and something heavy leaves the ground."""
    t = clock(1.3)
    clamp = bells(t, (240, 610, 1130, 2210), 11, rng, 0.02) + band(noise(rng, len(t)), 300, 4000) * fade(t, 0.0008, 40) * 1.3 + sweep(t, 120, 50, 20) * fade(t, 0.002, 13)
    creak = later(band(np.sign(np.sin(2 * np.pi * np.cumsum(90 + 40 * slow(rng, len(t), 5)) / RATE)), 250, 1800) * ends(t, 0.1, 0.4) * 0.35, 0.18, len(t))
    return room(drive(clamp, 1.4) + creak, rng, 0.35, 0.7)


def drop(rng):
    t = clock(1.1)
    clack = bells(t, (520, 1290, 2710), 26, rng, 0.03) * 0.6
    thud = later(sweep(t, 110, 36, 12) * fade(t, 0.002, 7) * 1.6 + band(noise(rng, len(t)), 60, 1100) * fade(t, 0.002, 13) * 1.5 + bells(t, (170, 390, 870), 12, rng, 0.04) * 0.6, 0.16, len(t))
    return room(clack + drive(thud, 1.5), rng, 0.3, 0.7)


SOUNDS = {
    "shot_rain-guns": (rain_guns, 3), "shot_dragon-guns": (dragon_guns, 3), "shot_sharp-feathers": (sharp_feathers, 2), "shot_boar-rockets": (boar_rockets, 2), "shot_glider-lightning": (glider_lightning, 2),
    "shot_talon-charge": (talon_charge, 2), "impact_frost-bombs": (frost_bomb, 2), "hook": (hook, 1), "lift": (lift, 2), "drop": (drop, 2),
}

for which, (name, (make, count)) in enumerate(SOUNDS.items()):
    for n in range(count):
        x = make(np.random.default_rng(9000 + 100 * which + n))
        x = x * np.minimum(np.arange(len(x))[::-1] / (0.03 * RATE), 1)[:, None]
        sf.write(os.path.join(sys.argv[1], f"{name}{n if count > 1 else 0}.wav"), x / np.abs(x).max() * 0.7, RATE, subtype="PCM_16")
