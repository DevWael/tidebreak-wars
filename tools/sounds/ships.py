"""Makes the sounds of the ships out of nothing: their weapons, and the light that they send over the shore.
Usage: ships.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds."""
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

# warriors.py takes the tools of arsenal.py in the same way: everything above the list of its sounds.
_source = Path(__file__).with_name("warriors.py").read_text().split("\nSOUNDS = {")[0]
exec(compile(_source, str(Path(__file__).with_name("warriors.py")), "exec"))


def ship_missiles(rng):
    """A lid springs open, and a heavy missile tears out of its box."""
    t = clock(1.5)
    lid = bells(t, (520, 1130, 1870), 30, rng, 0.03) * 0.5 + band(noise(rng, len(t)), 1500, None) * fade(t, 0.0005, 90) * 0.7
    kick = later(sweep(t, 170, 44, 14) * fade(t, 0.002, 8) * 1.4 + band(noise(rng, len(t)), 200, 3500) * fade(t, 0.002, 14) * 1.2, 0.07, len(t))
    roar = later(band(noise(rng, len(t)), 90, 2200) * np.minimum(t / 0.04, 1) * np.exp(-t * 2.6) * (0.8 + 0.3 * slow(rng, len(t), 18)) * 1.5, 0.08, len(t))
    return room(lid + drive(kick + roar, 1.5), rng, 0.35, 0.9)


def forty_barrels(rng):
    """Many small guns that never fire quite together."""
    t = clock(1.25)
    x = np.zeros(len(t))
    for n in range(17):
        k = clock(0.16)
        shot = band(noise(rng, len(k)), 500, None) * fade(k, 0.0005, 55) * 1.2 + sweep(k, 260 * rng.uniform(0.85, 1.2), 85, 40) * fade(k, 0.001, 34)
        x += later(shot * rng.uniform(0.55, 1), 0.052 * n + rng.uniform(0, 0.022), len(t))
    return room(drive(x, 1.5), rng, 0.35, 0.7)


def long_guns(rng):
    """The deepest gun of the game: the air is pushed away, and the shore answers."""
    t = clock(2.3)
    boom = sweep(t, 120, 27, 9) * fade(t, 0.003, 3.2) * 1.6
    crack = band(noise(rng, len(t)), 500, None) * fade(t, 0.0006, 24) * 1.1
    body = band(noise(rng, len(t)), None, 420) * fade(t, 0.002, 5) * 2.2
    answer = later(band(noise(rng, len(t)), 60, 500) * fade(t, 0.08, 3.4) * 0.8, 0.55, len(t))
    return room(drive(boom + crack + body, 1.9) + answer, rng, 0.4, 1.3)


def patrol_gun(rng):
    t = clock(0.5)
    shot = band(noise(rng, len(t)), 600, None) * fade(t, 0.0005, 45) * 1.3 + sweep(t, 230, 74, 30) * fade(t, 0.001, 18) * 1.2 + band(noise(rng, len(t)), 150, 1200) * fade(t, 0.001, 26)
    case = later(bells(t, (2100, 3350, 4900), 34, rng, 0.05) * 0.14, 0.14, len(t))
    return room(drive(shot, 1.6) + case, rng, 0.3)


def charges(rng):
    """A thrower coughs, the barrel turns in the air, and falls into the water."""
    t = clock(1.0)
    cough = sweep(t, 190, 62, 22) * fade(t, 0.002, 12) * 1.4 + band(noise(rng, len(t)), 250, 1500) * fade(t, 0.002, 18) * 1.5
    turns = band(noise(rng, len(t)), 400, 1500) * (0.5 + 0.5 * np.sin(2 * np.pi * 11 * t)) * np.exp(-((t - 0.32) / 0.16) ** 2) * 0.5
    water = later(band(noise(rng, len(t)), 300, 4500) * fade(t, 0.012, 9), 0.5, len(t)) * 0.8
    return room(cough + turns + water, rng, 0.25)


def under_water(rng):
    """A blow from below, then the column falls back."""
    t = clock(1.7)
    blow = sweep(t, 95, 30, 10) * fade(t, 0.006, 4.5) * 1.7 + band(noise(rng, len(t)), None, 260) * fade(t, 0.005, 7) * 2.4
    column = later(band(noise(rng, len(t)), 500, 6000) * np.minimum(t / 0.12, 1) * np.exp(-t * 2.6), 0.10, len(t)) * 0.9
    drops = band(crackle(rng, t, 90, 0), 900, 5000) * np.clip((t - 0.5) / 0.4, 0, 1) * np.exp(-t * 1.5) * 1.3
    return room(drive(blow, 1.4) + column + drops, rng, 0.3, 0.9)


def flock(rng):
    """Six small engines start one after another and climb."""
    t = clock(1.6)
    x = np.zeros(len(t))
    for n in range(6):
        k = clock(1.1)
        height = rng.uniform(150, 185) * (1 + 0.75 * np.minimum(k / 0.5, 1))
        motor = band(np.sign(np.sin(2 * np.pi * np.cumsum(height) / RATE)) + 0.4 * noise(rng, len(k)), 200, 3600)
        x += later((motor * 0.5 + band(noise(rng, len(k)), 700, 4000) * fade(k, 0.004, 22) * 0.8) * np.minimum(k / 0.03, 1) * np.exp(-k * 3.2), 0.09 * n, len(t))
    return room(x, rng, 0.35, 0.7)


def flare(rng):
    """A mortar, a whistle that climbs, a soft burst, and the hiss of burning metal."""
    t = clock(3.0)
    thump = sweep(t, 160, 52, 18) * fade(t, 0.002, 10) * 1.6 + band(noise(rng, len(t)), 200, 1400) * fade(t, 0.002, 18) * 1.4
    k = np.clip((t - 0.12) / 0.9, 0, 1)
    whistle = np.sin(2 * np.pi * np.cumsum(850 + 950 * k) / RATE) * np.sin(np.pi * k) ** 1.2 * 0.22
    burst = later(band(noise(rng, len(t)), 150, 2500) * fade(t, 0.002, 14) * 1.0 + sweep(t, 210, 90, 20) * fade(t, 0.002, 12) * 0.6, 1.08, len(t))
    hiss = later(band(noise(rng, len(t)), 2600, 9000) * (0.7 + 0.5 * slow(rng, len(t), 12)) * np.minimum(t / 0.08, 1) * np.exp(-t * 1.6), 1.10, len(t)) * 0.45
    return room(thump + whistle + burst + hiss, rng, 0.4, 1.1)


SOUNDS = {
    "shot_splinter-missiles": (ship_missiles, 2), "shot_bristle-guns": (forty_barrels, 2), "shot_swell-guns": (long_guns, 2), "shot_coxswain-gun": (patrol_gun, 3),
    "shot_depth-charges": (charges, 2), "impact_depth-charges": (under_water, 2), "shot_dovecote-drones": (flock, 2), "flare": (flare, 2),
}

if __name__ == "__main__":
    for which, (name, (make, count)) in enumerate(SOUNDS.items()):
        for n in range(count):
            x = make(np.random.default_rng(8000 + 100 * which + n))
            x = x * np.minimum(np.arange(len(x))[::-1] / (0.03 * RATE), 1)[:, None]
            sf.write(os.path.join(sys.argv[1], f"{name}{n}.wav"), x / np.abs(x).max() * 0.7, RATE, subtype="PCM_16")
