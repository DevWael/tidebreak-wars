"""Makes the sounds of the special abilities out of nothing: one for each way of working, short, and told apart without a picture.
Usage: abilities.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds. docs/abilities.md."""
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

# warriors.py writes its files when it is loaded, so only its tools are taken: everything above the list of its sounds.
_source = Path(__file__).with_name("warriors.py").read_text().split("\nSOUNDS = {")[0]
exec(compile(_source, str(Path(__file__).with_name("warriors.py")), "exec"))


def saw(height): return 2 * ((np.cumsum(height) / RATE) % 1) - 1
def hum(height): return np.sin(2 * np.pi * np.cumsum(height) / RATE)
def clack(rng, t, at, hard=1.0, tone=(1650, 2900, 4300)):
    """Two pieces of metal meet."""
    return later(band(noise(rng, len(t)), 900, 7000) * fade(t, 0.0005, 95) * hard + bells(t, tone, 55, rng, 0.02) * 0.5 * hard, at, len(t))


def surge(rng):
    """A turbine takes a breath and throws it out behind."""
    t = clock(0.95)
    whine = band(saw(260 + 1150 * np.minimum(t / 0.3, 1) ** 1.6), 300, 5200) * ends(t, 0.02, 0.5) * np.exp(-t * 2.4) * 0.5
    thump = later(sweep(t, 210, 62, 20) * fade(t, 0.002, 12), 0.1, len(t)) * 1.2
    air = band(noise(rng, len(t)), 500, 6500) * np.exp(-((t - 0.24) / 0.17) ** 2) * 1.1
    return room(drive(whine + thump + air, 1.5), rng, 0.25)


def ram(rng):
    """An old engine is given everything, and its chains strike."""
    t = clock(1.15)
    shots = (np.sin(2 * np.pi * np.cumsum(13 + 24 * np.minimum(t / 0.55, 1)) / RATE) > 0.3) * 1.0
    engine = band(saw(58 + 66 * np.minimum(t / 0.55, 1)) * (0.45 + shots), 50, 1100) * ends(t, 0.02, 0.35) * 1.5
    grind = band(noise(rng, len(t)), 700, 3600) * (0.3 + 0.8 * shots) * ends(t, 0.15, 0.4) * 0.5
    return room(drive(engine + grind + clack(rng, t, 0.03, 1.5, (310, 640, 1120)), 2.1), rng, 0.25)


def quick(rng):
    """Three rounds go in, quicker and quicker, and the breech shuts."""
    t = clock(0.62)
    x = sum(clack(rng, t, at, 0.8, (1350 + 260 * n, 2500 + 300 * n, 4100)) for n, at in enumerate((0.0, 0.11, 0.19)))
    shut = clack(rng, t, 0.29, 1.4, (420, 910, 1740)) + later(sweep(t, 190, 90, 30) * fade(t, 0.001, 30), 0.29, len(t))
    return room(drive(x + shut, 1.5), rng, 0.2)


def salvo(rng):
    """A heavy drum turns, clicks into its place, and steam comes off."""
    t = clock(0.95)
    drum = band(noise(rng, len(t)), 200, 1400) * (0.4 + 0.7 * np.abs(np.sin(2 * np.pi * 11 * t))) * (t < 0.36) * np.minimum(t / 0.04, 1) * 0.8
    lock_ = clack(rng, t, 0.36, 1.7, (250, 530, 980)) + later(sweep(t, 150, 55, 22) * fade(t, 0.001, 18), 0.36, len(t)) * 1.1
    steam = later(band(noise(rng, len(t)), 2400, 9000) * fade(t, 0.02, 8) * 0.5, 0.42, len(t))
    return room(drive(drum + lock_ + steam, 1.5), rng, 0.3)


def over(rng):
    """Current climbs up a coil until it sings."""
    t = clock(1.0)
    up = np.minimum(t / 0.45, 1)
    sing = (hum(330 + 1400 * up ** 2) + 0.5 * hum(662 + 2804 * up ** 2)) * ends(t, 0.03, 0.4) * (0.7 + 0.3 * np.sin(2 * np.pi * 34 * t))
    spit = band(crackle(rng, t, 90, 1), 1500, None) * up * ends(t, 0.05, 0.4) * 0.8
    return room(sing * 0.5 + spit, rng, 0.3, 0.8)


def jam(rng):
    """Three waves of spoiled radio."""
    t = clock(1.1)
    gate = sum(np.exp(-((t - at) / 0.085) ** 2) for at in (0.10, 0.38, 0.66))
    buzz = band(np.sign(hum(147 + 90 * np.sin(2 * np.pi * 27 * t))), 200, 3600) * 0.6 + band(noise(rng, len(t)), 1200, 5200) * 0.5
    return room(buzz * gate + hum(74 + 0 * t) * gate * 0.7, rng, 0.3)


def sweeps(rng):
    """A dish turns once, and two small clear tones come back."""
    t = clock(0.9)
    turn = band(noise(rng, len(t)), 500, 2600) * np.exp(-((t - 0.18) / 0.13) ** 2) * 0.6
    tones = sum(later(hum(f + 0 * t) * np.exp(-t * 13) * np.minimum(t / 0.004, 1), at, len(t)) for f, at in ((1245, 0.22), (1865, 0.36)))
    return room(turn + tones * 0.6, rng, 0.45, 0.9)


def jinks(rng):
    """A wing snaps over, and small lights pop out behind it."""
    t = clock(0.7)
    snap = band(noise(rng, len(t)), 350, 3200) * np.exp(-((t - 0.09) / 0.055) ** 2) * 1.3
    pops = sum(later((band(noise(rng, len(t)), 900, None) * fade(t, 0.0005, 60) + sweep(t, 520, 210, 50) * fade(t, 0.001, 45)) * 0.7, at, len(t)) for at in (0.11, 0.19, 0.27, 0.35))
    return room(drive(snap + pops, 1.4), rng, 0.3)


def burner(rng):
    """A double blow of fire, and a long roar that goes away."""
    t = clock(1.5)
    light = later(sweep(t, 160, 42, 14) * fade(t, 0.002, 8), 0.0, len(t)) * 1.3 + later(sweep(t, 190, 50, 16) * fade(t, 0.002, 9), 0.11, len(t)) * 1.3
    roar = band(noise(rng, len(t)), 60, 1500) * (0.8 + 0.4 * slow(rng, len(t), 22)) * ends(t, 0.05, 0.9) * np.exp(-t * 1.5) * 1.4
    return room(drive(light + roar + band(noise(rng, len(t)), 2000, 6500) * ends(t, 0.05, 1.0) * np.exp(-t * 3) * 0.35, 1.7), rng, 0.25)


def steam_(rng):
    """Valves open one after the other, and a big whistle under them."""
    t = clock(1.35)
    hiss = sum(later(band(noise(rng, len(t)), 1600 + 500 * n, 8500) * ends(t, 0.02, 0.6) * np.exp(-t * 4), 0.13 * n, len(t)) for n in range(3)) * 0.6
    pipe = (hum(233 + 4 * np.sin(2 * np.pi * 5 * t)) + 0.6 * hum(311 + 0 * t) + 0.3 * hum(466 + 0 * t)) * ends(t, 0.09, 0.5) * 0.45
    return room(hiss + pipe, rng, 0.35, 1.0)


def head(rng):
    """Plates slide over each other and lock in front."""
    t = clock(0.75)
    slide = band(noise(rng, len(t)), 1100, 5200) * np.minimum(t / 0.17, 1) * (t < 0.19) * 0.6
    shut = later(bells(t, (262, 524, 831, 1310), 9, rng, 0.01) + band(noise(rng, len(t)), 300, 3000) * fade(t, 0.0006, 45) * 1.2, 0.19, len(t))
    return room(drive(slide + shut, 1.5), rng, 0.3)


def bay(rng):
    """Two doors under a belly, and the wind in them."""
    t = clock(1.05)
    motor = band(saw(118 + 40 * np.minimum(t / 0.28, 1)), 120, 1500) * (t < 0.33) * np.minimum(t / 0.03, 1) * 0.5
    wind = later(band(noise(rng, len(t)), 180, 1100) * (0.7 + 0.5 * np.sin(2 * np.pi * 17 * t)) * ends(t, 0.06, 0.5), 0.3, len(t)) * 0.9
    return room(drive(motor + wind + clack(rng, t, 0.31, 1.3, (340, 700, 1210)), 1.4), rng, 0.3)


def lockdown(rng):
    """Four feet go into the ground, two and two."""
    t = clock(0.95)
    servo = band(saw(190 + 150 * np.minimum(t / 0.3, 1)), 250, 3200) * (t < 0.34) * np.minimum(t / 0.03, 1) * 0.35
    feet = sum(later(sweep(t, 140, 48, 22) * fade(t, 0.001, 15) * 1.3 + band(noise(rng, len(t)), 90, 1300) * fade(t, 0.001, 24), at, len(t)) + clack(rng, t, at, 0.9, (480, 1020, 1900)) for at in (0.33, 0.45))
    return room(drive(servo + feet, 1.7), rng, 0.2)


def spades(rng):
    """Spades in sand, three times."""
    t = clock(1.0)
    x = sum(later(band(noise(rng, len(t)), 700, 5200) * fade(t, 0.012, 21) + bells(t, (1900, 3300), 50, rng, 0.05) * 0.18, at, len(t)) + later(band(noise(rng, len(t)), 150, 900) * fade(t, 0.01, 17) * 0.7, at + 0.11, len(t)) for at in (0.0, 0.27, 0.52))
    return room(x, rng, 0.15)


def silent(rng):
    """The engine goes down and out. Bubbles."""
    t = clock(1.3)
    engine = band(saw(112 - 74 * np.minimum(t / 0.7, 1)), 40, 520) * (1 - np.minimum(t / 0.75, 1)) * 1.1
    drops = sum(later(hum(320 + 900 * np.minimum(t / 0.07, 1)) * np.exp(-t * 34), at, len(t)) for at in rng.uniform(0.3, 1.0, 9)) * 0.4
    return room(engine + drops, rng, 0.5, 1.1)


def wipe(rng):
    """Keys, and a tone that is taken back."""
    t = clock(0.7)
    keys = sum(later(band(noise(rng, len(t)), 2000, 8000) * fade(t, 0.0004, 150), at, len(t)) for at in (0.0, 0.055, 0.10, 0.17, 0.21)) * 0.8
    back = later(hum(1500 * np.exp(-t * 7) + 180) * ends(t, 0.005, 0.2) * np.exp(-t * 8), 0.24, len(t)) * 0.7
    return room(keys + back, rng, 0.3)


def magazine(rng):
    """One long pull at a heavy slide."""
    t = clock(0.6)
    pull = band(noise(rng, len(t)), 900, 4200) * np.minimum(t / 0.1, 1) * (t < 0.13) * 0.8
    return room(drive(pull + clack(rng, t, 0.0, 0.8) + clack(rng, t, 0.15, 1.8, (540, 1130, 2260)) + later(sweep(t, 230, 80, 28) * fade(t, 0.001, 22), 0.15, len(t)), 1.8), rng, 0.25)


SOUNDS = {"ability_surge": surge, "ability_ram": ram, "ability_quick": quick, "ability_salvo": salvo, "ability_over": over, "ability_jam": jam, "ability_sweep": sweeps, "ability_jink": jinks,
          "ability_burner": burner, "ability_steam": steam_, "ability_head": head, "ability_bay": bay, "ability_lock": lockdown, "ability_dig": spades, "ability_silent": silent, "ability_wipe": wipe, "ability_magazine": magazine}

folder = Path(sys.argv[1])
folder.mkdir(parents=True, exist_ok=True)
for number, (name, make) in enumerate(SOUNDS.items()):
    for n in range(2):
        x = make(np.random.default_rng(900 + number * 10 + n))
        sf.write(folder / f"{name}{n}.wav", x / np.abs(x).max() * 0.9, RATE, subtype="PCM_16")
        print(name, n, f"{len(x) / RATE:.2f} s")
