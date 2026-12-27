"""Makes the sounds of the vehicles of the big arsenal out of nothing: their weapons, and what they can do besides shooting.
Usage: vehicles.py FOLDER. Then: level.py --write FOLDER, and copy the files into game/sounds."""
import os
import sys
from pathlib import Path

import numpy as np
import soundfile as sf

# warriors.py writes its files when it is loaded, so only its tools are taken: everything above the list of its sounds.
_source = Path(__file__).with_name("warriors.py").read_text().split("\nSOUNDS = {")[0]
exec(compile(_source, str(Path(__file__).with_name("warriors.py")), "exec"))


def saw(height): return 2 * ((np.cumsum(height) / RATE) % 1) - 1


# ---- Weapons ----

def cannon(rng, deep, hard, long=1.2):
    """The bark of a tank gun. The deeper, the bigger."""
    t = clock(long)
    boom = sweep(t, deep * 4.5, deep, 19) * fade(t, 0.001, 7) * 1.3
    crack = band(noise(rng, len(t)), 700, None) * fade(t, 0.0005, 30) * hard
    body = band(noise(rng, len(t)), 90, 1100) * fade(t, 0.001, 11) * 1.5
    return drive(boom + crack + body, 1.8)


def hidden_cannon(rng):
    """Leaves rustle, then the gun."""
    x = later(cannon(rng, 52, 1.3, 1.3), 0.07, int(1.3 * RATE))
    t = clock(1.3)
    leaves = band(noise(rng, len(t)), 2500, 8000) * np.exp(-((t - 0.05) / 0.05) ** 2) * 0.5 + later(band(crackle(rng, t, 60, 4), 2000, None), 0.3, len(t)) * 0.4
    return room(x + leaves, rng, 0.35, 0.8)


def prism(rng):
    """A long clear chord of glass that splits into three at its end."""
    t = clock(1.0)
    chord = sum(np.sin(2 * np.pi * f * np.cumsum(1 + 0.004 * np.sin(2 * np.pi * 6 * t)) / RATE) / (1 + 0.5 * k) for k, f in enumerate((523, 659, 988, 1318)))
    split = sum(later(bells(t, (1976 * r, 3951 * r), 9, rng, 0.01), 0.22 + 0.05 * n, len(t)) for n, r in enumerate((1, 1.26, 1.5))) * 0.35
    air = band(noise(rng, len(t)), 4000, 11000) * 0.35
    return room((chord * 0.45 + air) * ends(t, 0.006, 0.5) * np.exp(-t * 3) + split, rng, 0.45, 0.9)


def twin(rng):
    """Two quick light barrels, one a little higher than the other."""
    t = clock(0.5)
    one = lambda deep: drive(sweep(t, deep * 4, deep, 34) * fade(t, 0.0008, 22) + band(noise(rng, len(t)), 500, 5500) * fade(t, 0.0006, 40) * 1.3, 1.7)
    return room(one(95) + later(one(108), 0.085, len(t)) * 0.9 + bells(t, (1650, 2480), 30) * 0.12, rng, 0.25)


def crawler(rng):
    """Two coils whine up, and it strikes."""
    t = clock(1.15)
    rise = saw(90 + 620 * np.minimum(t / 0.16, 1) ** 2) * (t < 0.17) * (t / 0.16) ** 2 * 0.35
    strike = lightning(rng, True).mean(1)
    return room(band(rise, 150, 5000) + later(strike / np.abs(strike).max(), 0.15, len(t)) * 1.3, rng, 0.35, 0.8)


def battleship(rng):
    """Three barrels as wide as a man: a wall of low sound."""
    t = clock(2.0)
    boom = sweep(t, 150, 27, 10) * fade(t, 0.002, 3.4) * 1.7
    x = cannon(rng, 38, 1.1, 2.0) + boom + band(noise(rng, len(t)), 40, 400) * fade(t, 0.004, 4) * 1.6
    ring = later(bells(t, (233, 349, 587, 910), 5, rng, 0.02), 0.03, len(t)) * 0.10
    return room(drive(x, 1.5) + ring, rng, 0.45, 1.4)


def flak_guns(rng):
    t = clock(0.55)
    return room(sum(later(drive(sweep(t, 420, 120, 40) * fade(t, 0.0006, 30) + band(noise(rng, len(t)), 700, 6500) * fade(t, 0.0005, 48), 1.6), at, len(t)) for at in (0, 0.055, 0.11)), rng, 0.3)


def magnet_shot(rng):
    """A switch as big as a door, and a hum that grabs."""
    t = clock(1.2)
    clank = bells(t, (180, 410, 733, 1190), 12, rng, 0.03) * 0.8 + band(noise(rng, len(t)), 300, 3000) * fade(t, 0.0008, 50)
    hum = sum(np.sin(2 * np.pi * f * t) / (1 + k) for k, f in enumerate((55, 110, 220, 330, 440))) * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * t)) * ends(t, 0.12, 0.6)
    return room(drive(clank + hum * 0.8, 1.4), rng, 0.3, 0.7)


def rail(rng):
    """No powder: a crack like a whip as long as a street, and iron that sings after it."""
    t = clock(1.6)
    whip = band(noise(rng, len(t)), 1800, None) * fade(t, 0.0003, 24) * 1.8
    zip_ = np.sin(2 * np.pi * np.cumsum(260 + 5200 * np.exp(-t * 34)) / RATE) * fade(t, 0.0005, 12)
    low = sweep(t, 210, 36, 22) * fade(t, 0.001, 6) * 1.3
    sing = later(bells(t, (1244, 1865, 2793), 3.2, rng, 0.004), 0.02, len(t)) * 0.16
    return room(drive(whip + zip_ + low, 1.9) + sing, rng, 0.45, 1.3)


def cuirassier(rng):
    """A dry gun with the clatter of a drum that turns."""
    t = clock(0.95)
    turn = sum(later(bells(t, (950, 1720), 60) * 0.3 + band(noise(rng, len(t)), 1500, 6000) * fade(t, 0.0006, 90) * 0.4, 0.24 + 0.05 * n, len(t)) for n in range(3))
    return room(cannon(rng, 66, 1.5, 0.95) + turn * 0.6, rng, 0.3, 0.6)


def field_gun(rng):
    t = clock(0.5)
    return room(drive(sweep(t, 340, 82, 30) * fade(t, 0.0008, 20) + band(noise(rng, len(t)), 400, 4200) * fade(t, 0.0006, 34) * 1.2, 1.6) + bells(t, (720, 1130), 26) * 0.18, rng, 0.25)


def indus(rng):
    """A gun over water: the sound comes back flat and wide."""
    t = clock(1.4)
    back = later(band(noise(rng, len(t)), 150, 900) * fade(t, 0.03, 6), 0.20, len(t)) * 0.5
    wet = band(noise(rng, len(t)), 1500, 5000) * np.exp(-((t - 0.16) / 0.10) ** 2) * 0.18
    return room(cannon(rng, 46, 1.1, 1.4) + back + wet, rng, 0.35, 0.9)


def wagon(rng):
    """Two heavy barrels in a box of oak and steel."""
    t = clock(0.6)
    knock = bells(t, (190, 285, 460), 24, rng, 0.02) * 0.7
    return room(drive(sweep(t, 300, 74, 28) * fade(t, 0.0008, 17) + band(noise(rng, len(t)), 300, 3200) * fade(t, 0.0006, 28) * 1.3 + knock, 1.7), rng, 0.28)


def frost(rng):
    """A thump of cold air, and ice that forms in flight."""
    t = clock(1.1)
    thump = sweep(t, 190, 60, 16) * fade(t, 0.003, 11) * 1.2 + band(noise(rng, len(t)), 200, 1500) * fade(t, 0.003, 14)
    hiss = band(noise(rng, len(t)), 3200, 10000) * ends(t, 0.02, 0.6) * np.exp(-t * 4) * 0.7
    ice = sum(later(np.sin(2 * np.pi * rng.uniform(1900, 5600) * t) * np.exp(-t * 20), rng.uniform(0.05, 0.6), len(t)) for _ in range(14)) * 0.24
    return room(thump + hiss + ice, rng, 0.4, 0.8)


def crossbow(rng):
    """A string of steel as thick as a thumb."""
    t = clock(0.75)
    snap = band(noise(rng, len(t)), 900, 7000) * fade(t, 0.0005, 60) * 1.2
    string = sum(np.sin(2 * np.pi * f * np.cumsum(1 + 0.05 * np.exp(-t * 30)) / RATE) * np.exp(-t * (9 + 3 * k)) / (1 + k) for k, f in enumerate((98, 197, 296, 494)))
    stone = later(bells(t, (610, 1380), 34, rng, 0.05), 0.03, len(t)) * 0.3
    fly = later(band(noise(rng, len(t)), 1200, 4200) * np.exp(-((t - 0.10) / 0.06) ** 2), 0.02, len(t)) * 0.6
    return room(drive(snap + string * 1.1, 1.4) + stone + fly, rng, 0.25)


def sun(rng):
    """Short, warm and bright: a lens that catches the sun, and sand that melts."""
    t = clock(0.5)
    tone = sum(np.sin(2 * np.pi * f * t) / (1 + k) for k, f in enumerate((440, 660, 1108))) * ends(t, 0.01, 0.2) * np.exp(-t * 4) * 0.6
    melt = band(noise(rng, len(t)), 2200, 8000) * (0.7 + 0.3 * np.sin(2 * np.pi * 43 * t)) * ends(t, 0.02, 0.2) * 0.8
    return room(tone + melt + band(crackle(rng, t, 90, 3), 1500, None) * 0.7, rng, 0.25)


def turtle(rng):
    """The shell opens with a groan of iron, and fire goes out on all sides."""
    t = clock(0.7)
    roar = band(noise(rng, len(t)), 50, 900) * (0.75 + 0.5 * slow(rng, len(t), 16)) * 1.6
    air = band(noise(rng, len(t)), 1200, 4500) * 0.3
    whoosh = sweep(t, 90, 45, 8) * fade(t, 0.02, 6) * 0.9
    return room((roar + air + whoosh + 0.5 * band(crackle(rng, t, 50, 0), 700, None)) * ends(t, 0.05, 0.25), rng, 0.25)


def mirror_lance(rng):
    """A gun with a ring of glass in it."""
    t = clock(1.0)
    return room(cannon(rng, 60, 1.3, 1.0) + bells(t, (1480, 2217, 3322), 10, rng, 0.02) * 0.22, rng, 0.32, 0.7)


# ---- What they can do ----

def charge(rng):
    """Something fills up for two seconds: everybody who hears it knows that he should not stand still."""
    t = clock(1.9)
    part = np.minimum(t / 1.75, 1)
    tone = band(saw(110 * 2 ** (2.2 * part)), 150, 4000) * 0.5 + np.sin(2 * np.pi * np.cumsum(220 * 2 ** (2.2 * part)) / RATE) * 0.6
    beat = 0.7 + 0.3 * np.sin(2 * np.pi * np.cumsum(5 + 17 * part) / RATE)
    return room((tone * beat + band(noise(rng, len(t)), 3000, 9000) * part * 0.12) * (0.15 + 0.85 * part ** 1.5) * ends(t, 0.05, 0.12), rng, 0.3)


def magnet(rng):
    """Iron that is torn from its place: it groans and scrapes, and hits the plate."""
    t = clock(1.7)
    groan = band(saw(70 + 50 * np.sin(np.pi * np.minimum(t / 1.2, 1)) + 6 * slow(rng, len(t), 9)), 120, 2200) * np.sin(np.pi * np.minimum(t / 1.25, 1)) * 0.8
    scrape = band(noise(rng, len(t)), 1500, 5000) * (0.5 + 0.5 * slow(rng, len(t), 25)) * np.sin(np.pi * np.minimum(t / 1.2, 1)) ** 2 * 0.5
    clang = later(bells(t, (147, 311, 523, 880, 1430), 6, rng, 0.03) + band(noise(rng, len(t)), 200, 3000) * fade(t, 0.0008, 40) * 1.4, 1.12, len(t))
    return room(groan + scrape + clang * 1.1, rng, 0.35, 0.8)


def magnet_off(rng):
    t = clock(0.9)
    down = np.sin(2 * np.pi * np.cumsum(60 + 170 * np.exp(-t * 6)) / RATE) * fade(t, 0.003, 5)
    drop = later(bells(t, (196, 370, 640), 14, rng, 0.03) + band(noise(rng, len(t)), 150, 1800) * fade(t, 0.001, 30), 0.16, len(t))
    return room(down + drop, rng, 0.3)


def mirror(rng):
    """Light strikes a mirror: a bright stroke that runs upwards and away."""
    t = clock(0.8)
    ring = bells(t, (1865, 2794, 4186, 5588), 9, rng, 0.01)
    away = np.sin(2 * np.pi * np.cumsum(900 + 3200 * np.minimum(t / 0.22, 1)) / RATE) * fade(t, 0.002, 12) * 0.7
    return room(ring * 0.6 + away + band(noise(rng, len(t)), 5000, None) * fade(t, 0.0005, 45) * 0.5, rng, 0.45, 0.8)


def raise_(rng):
    """Three legs snap out, a bolt turns, and it stands."""
    t = clock(1.15)
    legs = sum(later(bells(t, (330, 760, 1250), 26, rng, 0.04) * 0.8 + band(noise(rng, len(t)), 400, 4000) * fade(t, 0.0008, 55), at, len(t)) for at in (0.02, 0.17, 0.30))
    motor = band(saw(150 + 90 * np.minimum(t / 0.8, 1)), 200, 3000) * ends(t, 0.1, 0.45) * 0.28
    stamp = later(sweep(t, 140, 48, 18) * fade(t, 0.002, 11) * 1.4 + band(noise(rng, len(t)), 100, 1200) * fade(t, 0.002, 18), 0.72, len(t))
    return room(legs + motor + stamp, rng, 0.25)


def ambush(rng):
    """Branches and nets are thrown off."""
    t = clock(0.9)
    cloth = band(noise(rng, len(t)), 500, 3500) * np.exp(-((t - 0.10) / 0.08) ** 2) * 1.1
    twigs = band(crackle(rng, t, 130, 4), 1000, 7000) * 1.6
    return room(cloth + twigs + later(bells(t, (260, 540), 22) * 0.5, 0.08, len(t)), rng, 0.3)


SOUNDS = {
    "shot_chameleon-cannon": (hidden_cannon, 2), "shot_prism-beam": (prism, 2), "shot_strider-guns": (twin, 2), "shot_crawler-lightning": (crawler, 2),
    "shot_colossus-guns": (battleship, 2), "shot_colossus-flak": (flak_guns, 2), "shot_magnet": (magnet_shot, 1), "shot_rail-gun": (rail, 2),
    "shot_cuirassier-gun": (cuirassier, 2), "shot_field-gun": (field_gun, 2), "shot_indus-cannon": (indus, 2), "shot_wagon-guns": (wagon, 2),
    "shot_frost-cannon": (frost, 2), "shot_clay-crossbow": (crossbow, 2), "shot_chariot-beam": (sun, 2), "shot_turtle-flames": (turtle, 2), "shot_mirror-lance": (mirror_lance, 2),
    "charge": (charge, 1), "magnet": (magnet, 2), "magnet_off": (magnet_off, 1), "mirror": (mirror, 2), "raise": (raise_, 1), "ambush": (ambush, 2),
}

for which, (name, (make, count)) in enumerate(SOUNDS.items()):
    for n in range(count):
        x = make(np.random.default_rng(9000 + 100 * which + n))
        x = x * np.minimum(np.arange(len(x))[::-1] / (0.03 * RATE), 1)[:, None]
        sf.write(os.path.join(sys.argv[1], f"{name}{n}.wav"), x / np.abs(x).max() * 0.7, RATE, subtype="PCM_16")
