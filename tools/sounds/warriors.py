"""Makes the sounds of the warriors out of nothing: their weapons, and what they can do besides shooting.
Usage: warriors.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds."""
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

# arsenal.py writes its files when it is loaded, so only its tools are taken: everything above the list of its sounds.
_source = Path(__file__).with_name("arsenal.py").read_text().split("\nSOUNDS = {")[0]
exec(compile(_source, "arsenal.py", "exec"))


def bells(t, heights, fall, rng=None, wide=0.0):
    """Tones that ring and die away, the higher ones sooner."""
    return sum(np.sin(2 * np.pi * f * (rng.uniform(1 - wide, 1 + wide) if rng else 1) * t) * np.exp(-t * fall * (1 + 0.35 * k)) / (1 + 0.4 * k) for k, f in enumerate(heights))


def ends(t, start, end): return np.minimum(t / start, 1) * np.minimum((t[-1] - t) / end, 1)
def slow(rng, n, height): return (y := band(noise(rng, n), None, height)) / np.abs(y).max()


# ---- Weapons ----

def long_rifle(rng):
    """A hard crack, and an echo that comes back from far away."""
    t = clock(1.7)
    crack = band(noise(rng, len(t)), 900, None) * fade(t, 0.0004, 42) * 1.7
    boom = sweep(t, 230, 48, 24) * fade(t, 0.001, 9)
    body = band(noise(rng, len(t)), 120, 1400) * fade(t, 0.001, 15) * 1.6
    echo = sum(later(band(noise(rng, len(t)), 200, 1500 / (1 + n)) * fade(t, 0.02, 7), 0.26 + 0.24 * n + rng.uniform(0, 0.05), len(t)) * 0.30 / (1 + n) for n in range(3))
    return room(drive(crack + boom + body, 1.8) + echo, rng, 0.35, 1.1)


def lance(rng):
    t = clock(0.5)
    zap = np.sin(2 * np.pi * np.cumsum(420 + 1900 * np.exp(-t * 26)) / RATE) * fade(t, 0.001, 13)
    grit = band(np.sign(np.sin(2 * np.pi * np.cumsum(210 + 900 * np.exp(-t * 20)) / RATE)), 500, 6000) * fade(t, 0.001, 18) * 0.4
    return room(zap + grit + band(noise(rng, len(t)), 2500, 9000) * fade(t, 0.0008, 40), rng, 0.25)


def gloves(rng):
    """Two pieces of metal charge up, and then the arc jumps."""
    t = clock(1.0)
    rise = np.sin(2 * np.pi * np.cumsum(180 + 1500 * np.minimum(t / 0.13, 1) ** 2) / RATE) * (t < 0.14) * t / 0.13 * 0.35
    arc = lightning(rng, False).mean(1)
    clap = later(sweep(t, 130, 50, 20) * fade(t, 0.001, 14) + band(noise(rng, len(t)), 300, 2500) * fade(t, 0.001, 28), 0.13, len(t))
    return room(rise + later(arc / np.abs(arc).max(), 0.13, len(t)) * 1.2 + clap * 0.8, rng, 0.25)


def stoker_flame(rng):
    """Deeper and wetter than the fire jets, with a cough of the valve in front."""
    t = clock(0.8)
    valve = band(noise(rng, len(t)), 300, 2200) * fade(t, 0.002, 45) * 0.9
    roar = band(noise(rng, len(t)), 60, 800) * (0.7 + 0.5 * slow(rng, len(t), 14)) * 1.5
    air = band(noise(rng, len(t)), 1500, 5000) * 0.22
    return room(valve + (roar + air + 0.7 * band(crackle(rng, t, 45, 0), 700, None)) * ends(t, 0.07, 0.28), rng, 0.2)


def shoulder_cannon(rng):
    t = clock(1.1)
    boom = sweep(t, 260, 58, 20) * fade(t, 0.001, 8) * 1.2
    crack = band(noise(rng, len(t)), 600, None) * fade(t, 0.0006, 30) * 1.2
    body = band(noise(rng, len(t)), None, 900) * fade(t, 0.001, 11) * 1.4
    spring = later(bells(t, (420, 690, 1530), 14) * 0.16 + band(noise(rng, len(t)), 1500, 5000) * fade(t, 0.001, 60) * 0.25, 0.20, len(t))
    return room(drive(boom + crack + body, 1.7) + spring, rng, 0.35, 0.8)


def light_blade(rng):
    """A hum that sweeps past the ear, and the hiss of metal that parts."""
    t = clock(0.62)
    bend = 1 + 0.45 * np.exp(-((t - 0.13) / 0.07) ** 2)
    hum = sum(np.sin(2 * np.pi * f * np.cumsum(bend) / RATE) / (1 + k) for k, f in enumerate((147, 294, 441, 735)))
    near = np.exp(-((t - 0.14) / 0.10) ** 2)
    cut = later(band(noise(rng, len(t)), 2800, None) * fade(t, 0.002, 17) + bells(t, (2350, 3720), 16, rng, 0.06) * 0.5, 0.15, len(t))
    return room(drive(hum * (0.15 + near), 1.4) * ends(t, 0.02, 0.2) + band(noise(rng, len(t)), 700, 3500) * near * 0.5 + cut * 0.7, rng, 0.25)


def riot_gun(rng):
    t = clock(0.8)
    thump = sweep(t, 170, 66, 26) * fade(t, 0.002, 13) * 1.3
    tube_ = band(noise(rng, len(t)), 250, 1600) * fade(t, 0.002, 20) + bells(t, (210, 385, 610), 20) * 1.1
    slide = sum(later(band(noise(rng, len(t)), 1800, 6000) * fade(t, 0.001, 75), at, len(t)) for at in (0.30, 0.40)) * 0.35
    return room(drive(thump + tube_, 1.5) + slide, rng, 0.25)


def marking_rifle(rng):
    """A rifle, and a small clear tone that says: marked."""
    t = clock(0.75)
    shot = band(noise(rng, len(t)), 700, None) * fade(t, 0.0005, 38) * 1.4 + sweep(t, 240, 70, 28) * fade(t, 0.001, 17) + band(noise(rng, len(t)), 150, 1500) * fade(t, 0.001, 24)
    tone = later(np.sin(2 * np.pi * 1760 * t) * ends(t, 0.004, 0.1) * np.exp(-t * 16), 0.16, len(t)) + later(np.sin(2 * np.pi * 2637 * t) * np.exp(-t * 18), 0.23, len(t))
    return room(drive(shot, 1.6) + tone * 0.20, rng, 0.35, 0.8)


def riding_charge(rng):
    """An arm swings, a pin clicks, and something heavy flies off."""
    t = clock(0.6)
    swing = band(noise(rng, len(t)), 400, 2200) * np.exp(-((t - 0.13) / 0.06) ** 2)
    click = band(noise(rng, len(t)), 2500, None) * fade(t, 0.0005, 120) + bells(t, (3100, 4700), 40) * 0.4
    fuse = later(band(crackle(rng, t, 160, 5), 2500, None) + band(noise(rng, len(t)), 4000, None) * fade(t, 0.03, 8) * 0.15, 0.12, len(t))
    return room(swing + click * 0.8 + fuse * 0.8 + later(sweep(t, 180, 80, 20) * fade(t, 0.004, 18), 0.12, len(t)) * 0.6, rng, 0.2)


def cold_gun(rng):
    """A stream of cold from a pump: it breathes, and ice sings in it."""
    t = clock(0.8)
    hiss = band(noise(rng, len(t)), 2600, 9000) * (0.75 + 0.35 * np.sin(2 * np.pi * 13 * t))
    pump = band(noise(rng, len(t)), 120, 500) * (0.6 + 0.6 * np.sin(2 * np.pi * 13 * t).clip(0, 1)) * 0.9
    ice = sum(later(np.sin(2 * np.pi * rng.uniform(2200, 5200) * t) * np.exp(-t * 26), rng.uniform(0.08, 0.6), len(t)) for _ in range(8)) * 0.28
    return room((hiss * 0.6 + pump) * ends(t, 0.05, 0.25) + ice, rng, 0.3)


def mole_charge(rng):
    """A short bark of the drill, then a dull throw."""
    t = clock(0.7)
    drill = band(np.sign(np.sin(2 * np.pi * np.cumsum(70 + 60 * np.minimum(t / 0.1, 1)) / RATE)) * (0.7 + 0.3 * noise(rng, len(t)).clip(-1, 1)), 200, 3000) * ends(t, 0.01, 0.1) * np.exp(-t * 9) * 0.6
    throw = later(sweep(t, 150, 52, 20) * fade(t, 0.002, 11) * 1.3 + band(noise(rng, len(t)), 250, 1800) * fade(t, 0.002, 16) * 2, 0.13, len(t))
    return room(drill + throw, rng, 0.25)


def falcon_strike(rng):
    """One bird of steel leaves the arm: three quick wing beats and a cry that a machine makes."""
    t = clock(1.05)
    wings = sum(later(band(noise(rng, len(t)), 250, 2600) * fade(t, 0.012, 24), at, len(t)) for at in (0.0, 0.13, 0.25, 0.36))
    turn = band(np.sign(np.sin(2 * np.pi * np.cumsum(160 + 240 * np.minimum(t / 0.5, 1)) / RATE)), 300, 3500) * ends(t, 0.15, 0.5) * 0.22
    k = np.clip((t - 0.30) / 0.42, 0, 1)
    height = rng.uniform(2300, 2550) * (1 + 0.16 * np.sin(np.pi * k) - 0.22 * k)
    cry = (np.sin(2 * np.pi * np.cumsum(height) / RATE) + 0.5 * np.sin(2 * np.pi * np.cumsum(2 * height) / RATE)) * (1 + 0.5 * np.sin(2 * np.pi * 62 * t)) * np.sin(np.pi * k) ** 0.7 * 0.35
    return room(wings + turn + cry, rng, 0.35, 0.8)


# ---- What they can do ----

def leap(rng):
    t = clock(1.25)
    jet = band(noise(rng, len(t)), 150, 2600) * np.minimum(t / 0.03, 1) * np.exp(-t * 2.3) * 1.3
    kick = band(noise(rng, len(t)), 60, 500) * fade(t, 0.002, 12) * 1.6 + sweep(t, 150, 45, 12) * fade(t, 0.002, 7)
    whine = np.sin(2 * np.pi * np.cumsum(500 + 1300 * np.minimum(t / 0.5, 1)) / RATE) * ends(t, 0.1, 0.7) * np.exp(-t * 2) * 0.16
    return room(drive(jet + kick, 1.4) + whine, rng, 0.3, 0.7)


def rubble(rng, t, often, low, high):
    """Lumps of earth and small stones that fall."""
    x = np.zeros(len(t))
    for _ in range(int(often * t[-1])):
        k = clock(rng.uniform(0.02, 0.07))
        x += later(band(noise(rng, len(k)), low, rng.uniform(low * 2, high)) * np.exp(-k * rng.uniform(60, 130)) * rng.uniform(0.3, 1), rng.uniform(0, t[-1] * 0.9), len(t))
    return x


def dig(rng):
    """The drill goes down: it gets deeper and duller until only the ground hums."""
    t = clock(1.9)
    down = np.exp(-t * 1.3)
    grind = np.sign(np.sin(2 * np.pi * np.cumsum(38 + 75 * down) / RATE)) * (0.6 + 0.4 * noise(rng, len(t)).clip(-1, 1))
    high, low = band(grind, 300, 3000) * np.exp(-t * 2.0) * 3.0, band(grind, 40, 260) * 0.9
    ground = band(noise(rng, len(t)), 30, 130) * 1.4
    return room((high + low + ground) * ends(t, 0.05, 0.9) + rubble(rng, t, 26, 200, 2400) * np.exp(-t * 1.8), rng, 0.2, 0.6)


def dig_up(rng):
    """The hum comes nearer, and the ground breaks open."""
    t = clock(1.7)
    comes = np.minimum(t / 0.42, 1) ** 2 * (t < 0.45)
    hum = band(np.sign(np.sin(2 * np.pi * np.cumsum(45 + 90 * np.minimum(t / 0.42, 1)) / RATE)) + noise(rng, len(t)), 40, 700) * comes * 0.8
    burst = later(sweep(t, 140, 34, 11) * fade(t, 0.002, 5) * 1.5 + band(noise(rng, len(t)), 60, 900) * fade(t, 0.003, 7) * 1.7 + band(noise(rng, len(t)), 900, 4500) * fade(t, 0.001, 22) * 0.8, 0.42, len(t))
    stones = later(rubble(rng, t, 34, 250, 3200) * np.exp(-t * 2.2), 0.50, len(t))
    return room(drive(hum + burst, 1.5) + stones * 1.1, rng, 0.3, 0.8)


def charm(rng):
    """Glasses that are rubbed: they swell, sway against each other, and never quite rest."""
    t = clock(2.4)
    base = rng.choice([1.0, 1.0595])
    x = 0
    for k, f in enumerate((311, 466.5, 622, 880, 1244)):
        sway = 1 + 0.006 * np.sin(2 * np.pi * (1.6 + 0.3 * k) * t + k)
        x = x + np.sin(2 * np.pi * f * base * np.cumsum(sway) / RATE) * (0.65 + 0.35 * np.sin(2 * np.pi * (2.2 + 0.4 * k) * t + 1.3 * k)) / (1 + 0.45 * k)
    breath = band(noise(rng, len(t)), 1500, 4000) * 0.05 * (1 + np.sin(2 * np.pi * 2.2 * t))
    return room((x + breath) * np.sin(np.pi * np.clip(t / t[-1], 0, 1)) ** 1.4, rng, 0.6, 1.4)


def charm_off(rng):
    """A string snaps, and the tone falls out of tune."""
    t = clock(0.9)
    snap = band(noise(rng, len(t)), 1500, None) * fade(t, 0.0005, 70) * 1.3 + bells(t, (1870, 2960, 4410), 24, rng, 0.03) * 0.7
    fall = sum(np.sin(2 * np.pi * np.cumsum(f * (0.45 + 0.55 * np.exp(-t * 6))) / RATE) for f in (622, 933)) * fade(t, 0.003, 6) * 0.5
    return room(snap + fall, rng, 0.4, 0.7)


def copy(rng):
    """Small bells that run upwards, with a rush of air behind them."""
    t = clock(1.4)
    steps = np.array([1, 1.125, 1.25, 1.5, 1.6875, 2, 2.25, 2.5, 3]) * 880
    run = sum(later(bells(t, (f, f * 2.01), 7), 0.05 * n + rng.uniform(0, 0.02), len(t)) * (0.5 + 0.06 * n) for n, f in enumerate(steps))
    dust = sum(later(np.sin(2 * np.pi * rng.uniform(3500, 8000) * t) * np.exp(-t * 22), rng.uniform(0.1, 1.0), len(t)) for _ in range(24)) * 0.14
    air = band(noise(rng, len(t)), 1200, 6000) * np.sin(np.pi * np.clip(t / 0.7, 0, 1)) ** 2 * 0.35
    return room(run * 0.6 + dust + air, rng, 0.5, 1.0)


def copy_gone(rng):
    """A thin glass bursts like a bubble."""
    t = clock(0.7)
    pop = np.sin(2 * np.pi * np.cumsum(350 + 900 * np.minimum(t / 0.03, 1)) / RATE) * fade(t, 0.001, 55) * 1.2
    parts = sum(later(np.sin(2 * np.pi * rng.uniform(2300, 7500) * t) * np.exp(-t * rng.uniform(20, 50)), rng.uniform(0.01, 0.28) ** 1.3, len(t)) for _ in range(18)) * 0.24
    return room(pop + parts + band(noise(rng, len(t)), 3000, None) * fade(t, 0.0008, 45) * 0.8, rng, 0.35)


def storm(rng):
    """Sand on the wind: it swells, howls once, and falls."""
    t = clock(3.0)
    shape = np.sin(np.pi * np.clip(t / t[-1], 0, 1)) ** 1.3
    wind = band(noise(rng, len(t)), 90, 700) * (0.8 + 0.5 * slow(rng, len(t), 3)) * 1.5
    howl = sum(np.sin(2 * np.pi * np.cumsum(f * (0.8 + 0.35 * shape + 0.05 * slow(rng, len(t), 4))) / RATE) for f in (330, 497)) * shape * 0.10
    sand = band(noise(rng, len(t)), 3000, 10000) * (0.6 + 0.6 * slow(rng, len(t), 9).clip(0, 1)) * 0.55
    return room((wind + howl + sand) * shape + 0.5 * band(crackle(rng, t, 160, 0), 3000, None) * shape, rng, 0.3, 0.8)


def one_drum(rng, height, long):
    t = clock(long)
    tone = np.sin(2 * np.pi * np.cumsum(height * (1 + 0.7 * np.exp(-t * 32))) / RATE) * fade(t, 0.002, 5.5)
    skin = sum(np.sin(2 * np.pi * height * f * t) * np.exp(-t * (13 + 5 * k)) for k, f in enumerate((1.59, 2.14, 2.65))) * 0.7
    stick = band(noise(rng, len(t)), 400, 2600) * fade(t, 0.0008, 45) * 1.2
    return drive(tone * 1.3 + skin + stick, 1.4)


def drums(rng):
    """One bar of exactly two seconds. What still rings at its end goes on at its beginning, so that it can be repeated without a gap."""
    n = 2 * RATE
    x = np.zeros((n * 2, 2))
    # When (in sixteenths of the bar), how high, how loud, and on which side.
    for at, height, loud, side in ((0, 58, 1.0, 0.5), (3, 92, 0.45, 0.35), (4, 78, 0.65, 0.65), (6, 58, 0.75, 0.5), (8, 58, 0.95, 0.5), (10, 92, 0.5, 0.35), (11, 92, 0.4, 0.4), (12, 78, 0.7, 0.65), (14, 92, 0.55, 0.35), (15, 92, 0.65, 0.35)):
        hit = room(one_drum(rng, height, 0.9), rng, 0.3, 0.7) * loud * np.array([np.cos(side * np.pi / 2), np.sin(side * np.pi / 2)]) * 1.4
        start = at * n // 16
        x[start:start + len(hit)] += hit
    return x[:n] + x[n:]


def ice_step(rng):
    t = clock(0.42)
    ice = sum(later(np.sin(2 * np.pi * rng.uniform(2500, 7000) * t) * np.exp(-t * rng.uniform(40, 80)), rng.uniform(0, 0.16), len(t)) for _ in range(9)) * 0.25
    return room(band(crackle(rng, t, 150, 9), 1200, 8000) * 1.4 + ice + band(noise(rng, len(t)), 300, 1500) * fade(t, 0.004, 35) * 0.4, rng, 0.25)


SOUNDS = {
    "shot_long-rifle": (long_rifle, 2), "shot_lance-carbine": (lance, 2), "shot_volt-gloves": (gloves, 2), "shot_stoker-flame": (stoker_flame, 2),
    "shot_shoulder-cannon": (shoulder_cannon, 2), "shot_light-blade": (light_blade, 2), "shot_riot-gun": (riot_gun, 2), "shot_marking-rifle": (marking_rifle, 2),
    "shot_riding-charge": (riding_charge, 2), "shot_cold-gun": (cold_gun, 2), "shot_mole-charge": (mole_charge, 2), "shot_falcon-strike": (falcon_strike, 2),
    "leap": (leap, 2), "dig": (dig, 2), "dig_up": (dig_up, 2), "charm": (charm, 2), "charm_off": (charm_off, 2), "copy": (copy, 2), "copy_gone": (copy_gone, 2),
    "storm": (storm, 1), "drums": (drums, 1), "ice_step": (ice_step, 2),
}

for which, (name, (make, count)) in enumerate(SOUNDS.items()):
    for n in range(count):
        x = make(np.random.default_rng(7000 + 100 * which + n))
        if name != "drums":
            x = x * np.minimum(np.arange(len(x))[::-1] / (0.03 * RATE), 1)[:, None]
        sf.write(os.path.join(sys.argv[1], f"{name}{n}.wav"), x / np.abs(x).max() * 0.7, RATE, subtype="PCM_16")
