"""The cloth, leather and metal that soldiers wear. They come on top of those in tools/blender/paints.py. What a face is made of also
decides what the game paints on it (game/soldier.gdshader):
    team...     the colour of the side
    coat...     the coat of his country, or the plain colour of his union
    skin        skin, a little different on each man
    all others  stay as they are"""
import numpy as np

import paints
from make_models import noise, smooth

TEAM, COAT, SKIN = 1, 2, 3


def kind_of(name):
    name = name.removeprefix("edge:")
    return TEAM if name.startswith("team") else COAT if name.startswith("coat") else SKIN if name.startswith("skin") else 0


MUD, DUST = np.array([0.235, 0.185, 0.125]), np.array([0.47, 0.40, 0.30])


def soiled(s, colour, much=1.0):
    """What a man in the field has on him: mud on boots and hems, splashes above, dark knees and elbows, dust where he lay."""
    if not paints.GROUND[0]:
        return colour, 0
    y = s.P[..., 1] / 1.65    # in m of the model
    blot, fine = noise(s.P, 0.13, 19), noise(s.P, 0.035, 20, 2)
    foot = smooth(0.62, 0.10, y) * smooth(0.30, 0.68, blot + 0.22 * smooth(0.40, 0.08, y))
    drops = smooth(0.70, 0.76, fine) * smooth(1.15, 0.35, y) * 0.75
    knee = np.exp(-((y - 0.50) / 0.085) ** 2) * smooth(-0.2, 0.7, s.N[2]) * smooth(0.25, 0.60, blot)
    mud = np.clip(0.62 * foot + drops + 0.55 * knee, 0, 0.85) * much
    dust = smooth(0.52, 0.74, noise(s.P, 0.24, 21)) * 0.20 * much
    colour = colour * (1 - dust[..., None]) + DUST * colour.mean(-1, keepdims=True) * 1.5 * dust[..., None]
    return colour * (1 - mud[..., None]) + (MUD * (0.8 + 0.5 * fine)[..., None]) * mud[..., None], mud


def cloth(s, base, weave=0.13, fold=0.24):
    big = noise(s.P * [1, 0.6, 1], 0.20, 33) - 0.5
    fine = noise(s.P, 0.018, 34, 1) - 0.5
    worn = smooth(0.12, 0.50, s.rim) * smooth(0.3, 0.6, noise(s.P, 0.08, 35))    # ridges of folds are rubbed pale, hollows stay dark
    colour = np.array(base) * (1 + fold * big + weave * fine + 0.20 * worn - 0.16 * smooth(0.10, 0.55, s.deep))[..., None]
    colour, _ = soiled(s, colour)
    return colour, 0.93, 0.0, 0, 0.0030 * fine


def leather(s, base):
    big, crack = noise(s.P, 0.22, 3) - 0.5, noise(s.P, 0.035, 4, 2) - 0.5
    shine = smooth(0.45, 0.75, noise(s.P, 0.13, 8))
    foot = smooth(0.40, 0.05, s.P[..., 1]) * 0.40 * smooth(0.3, 0.7, noise(s.P, 0.15, 19))
    colour = np.array(base) * (1 + 0.30 * big + 0.22 * crack + 0.20 * shine + 0.55 * smooth(0.12, 0.45, s.rim))[..., None]
    if paints.GROUND[0]:
        colour = colour * (1 - foot[..., None]) + np.array([0.36, 0.29, 0.20]) * foot[..., None]
    return colour, 0.62 - 0.18 * shine, 0.0, 0, 0.002 * crack


def hard(s, base, rough=0.48, metal=0.0):
    return np.array(base) * (0.94 + 0.12 * noise(s.P, 0.3, 3))[..., None], rough + 0.1 * noise(s.P, 0.1, 7), metal, 0, 0


def shell(s, base, rough=0.50):
    """A plate that somebody has worn for months: scratches, rubbed places, streaks of dirt under every edge."""
    streak = smooth(0.52, 0.80, noise(s.P * [1, 0.16, 1], 0.06, 9)) * (1 - np.abs(s.N[1]))
    line = smooth(0.70, 0.78, noise(s.P * [1, 0.25, 1.6], 0.022, 41, 2)) * smooth(0.45, 0.62, noise(s.P, 0.11, 42))
    colour = np.array(base) * (0.93 + 0.14 * noise(s.P, 0.22, 3) - 0.17 * streak - 0.30 * line)[..., None]
    colour, mud = soiled(s, colour, 0.75)
    return colour, np.minimum(1, rough + 0.18 * streak + 0.3 * mud + 0.1 * noise(s.P, 0.1, 7)), 0.0, 0, -0.0010 * line


def metal(s, base, rough=0.42, shine=0.75):
    scratch = noise(s.P * [1, 0.2, 1], 0.03, 41, 2) - 0.5
    return np.array(base) * (0.90 + 0.20 * noise(s.P, 0.16, 3) + 0.18 * scratch)[..., None], rough + 0.2 * noise(s.P, 0.12, 9), shine, 0, 0.0006 * scratch


def fur(s, base):
    tuft, big = noise(s.P * [1, 0.45, 1], 0.026, 44, 2) - 0.5, noise(s.P, 0.09, 45) - 0.5
    return np.array(base) * (1 + 0.75 * tuft + 0.35 * big)[..., None], 1.0, 0.0, 0, 0.012 * tuft


def grain(s, base):
    line = noise(s.P * [6, 1, 0.7], 0.12, 51, 3) - 0.5
    return np.array(base) * (1 + 0.55 * line)[..., None], 0.55, 0.0, 0, 0


def lit(s, base, glow=0.6):
    core = smooth(0.0, 0.8, 1 - np.abs(s.b / np.maximum(s.high, 1e-3) - 0.5) * 2)
    return np.array(base) * (0.75 + 0.35 * core)[..., None], 0.25, 0.0, glow, 0


def flesh(s):
    tone = noise(s.P, 0.10, 61) - 0.5
    warm = smooth(0.35, 0.75, noise(s.P, 0.05, 62))
    return np.array([0.80, 0.80, 0.80]) * (1 + 0.10 * tone)[..., None] + warm[..., None] * np.array([0.05, -0.015, -0.02]), 0.58, 0.0, 0, 0


def lively(s, base, blush, cheeks=0.5):
    """The skin of one certain person: warm, with blood in cheeks, nose and ears. Its corners get redder, not greyer."""
    x, y, z = (s.P / 1.65 - [0, 1.535, -0.012]).T    # from the neck, in m of the model
    at = lambda dx, dy, w, h: np.exp(-(dx / w) ** 2 - (dy / h) ** 2)
    red = cheeks * at(np.abs(x) - 0.054, y - 0.106, 0.024, 0.020) + 0.75 * cheeks * at(x, y - 0.100, 0.020, 0.016) * (z > 0.095) + 0.5 * cheeks * (np.abs(x) > 0.088) + 0.3 * cheeks * at(x, y - 0.045, 0.030, 0.014)
    corner = smooth(0.12, 0.62, s.deep)[..., None]
    colour = np.array(base) * (1 + 0.05 * (noise(s.P, 0.10, 61) - 0.5))[..., None]
    colour = colour * (1 - red[..., None]) + np.array(blush) * red[..., None]
    return colour * (1 + corner * ([0.85, 0.52, 0.42])), 0.52, 0.0, 0.05, 0


def bright(s):
    """The white of an eye. No corner makes it grey, or nobody would see it from above."""
    return np.array([1.30, 1.28, 1.24]) * (1 + 1.2 * smooth(0.12, 0.62, s.deep))[..., None], 0.35, 0.0, 0.06, 0


def glassy(s, base, sky=(0.35, 0.55, 0.75)):
    up = s.b / np.maximum(s.high, 1e-3)
    return np.array(base) + 0.55 * (smooth(0.50, 0.66, up) * smooth(0.98, 0.84, up))[..., None] * np.array(sky), 0.10, 0.35, 0, 0


def stone(s, base):
    big, small = noise(s.P, 0.45, 71) - 0.5, noise(s.P, 0.05, 72, 2) - 0.5
    crack = smooth(0.055, 0.0, np.abs(noise(s.P, 0.24, 73, 2) - 0.5)) * smooth(0.45, 0.6, noise(s.P, 0.5, 74))
    return np.array(base) * (1 + 0.30 * big + 0.22 * small - 0.55 * crack)[..., None], 0.95, 0.0, 0, 0.006 * small - 0.010 * crack


WORN = dict(
    team=(cloth, (0.84, 0.84, 0.84), 0.06, 0.12), team_plate=(shell, (0.86, 0.86, 0.86)),
    coat=(cloth, (0.72, 0.72, 0.72)), coat_dark=(cloth, (0.50, 0.50, 0.50)), coat_pale=(cloth, (0.88, 0.88, 0.88)), coat_plate=(shell, (0.80, 0.80, 0.80)), coat_quilt=(cloth, (0.74, 0.74, 0.74), 0.05, 0.10),
    face_actor=(lively, (0.775, 0.555, 0.430), (0.76, 0.335, 0.245), 0.60), face_diver=(lively, (0.830, 0.620, 0.510), (0.80, 0.335, 0.285), 0.70),
    eye_clear=(bright,), rouge=(hard, (0.70, 0.15, 0.13), 0.35), lip_warm=(hard, (0.72, 0.36, 0.29), 0.5), mouth=(hard, (0.27, 0.07, 0.06), 0.6), brow_gold=(hard, (0.45, 0.255, 0.085), 0.8), brow_black=(hard, (0.050, 0.040, 0.040), 0.8),
    skin=(flesh,), lip=(hard, (0.50, 0.27, 0.23), 0.6), eye=(hard, (0.86, 0.85, 0.82), 0.3), pupil=(hard, (0.07, 0.05, 0.04), 0.2),
    hair=(fur, (0.13, 0.095, 0.07)), hair_grey=(fur, (0.46, 0.45, 0.43)), hair_fair=(fur, (0.42, 0.29, 0.15)), hair_black=(fur, (0.055, 0.05, 0.052)),
    armour=(shell, (0.88, 0.90, 0.92)), armour_grey=(shell, (0.46, 0.50, 0.55)), armour_dark=(shell, (0.19, 0.215, 0.245)),
    webbing=(cloth, (0.215, 0.235, 0.26)), webbing_tan=(cloth, (0.45, 0.375, 0.26)), webbing_green=(cloth, (0.24, 0.255, 0.16)), canvas=(cloth, (0.56, 0.475, 0.33)), blanket=(cloth, (0.36, 0.32, 0.27)),
    navy=(cloth, (0.115, 0.165, 0.265)), slate=(cloth, (0.27, 0.32, 0.39)), black_cloth=(cloth, (0.075, 0.078, 0.088)), khaki=(cloth, (0.43, 0.365, 0.235)), wine=(cloth, (0.30, 0.055, 0.075)), cream=(cloth, (0.80, 0.755, 0.655)), scarf=(cloth, (0.55, 0.52, 0.46)),
    plum=(cloth, (0.205, 0.135, 0.215)), felt=(cloth, (0.80, 0.78, 0.74), 0.05, 0.10), wet_rubber=(hard, (0.085, 0.098, 0.105), 0.34),
    sewn_blue=(cloth, (0.17, 0.29, 0.50)), sewn_red=(cloth, (0.52, 0.12, 0.105)), sewn_green=(cloth, (0.31, 0.40, 0.18)), sewn_sand=(cloth, (0.72, 0.58, 0.36)), sewn_grey=(cloth, (0.52, 0.56, 0.60)), sewn_brown=(cloth, (0.40, 0.25, 0.13)),
    glove=(leather, (0.17, 0.165, 0.165)), glove_brown=(leather, (0.29, 0.165, 0.085)), boots=(leather, (0.20, 0.175, 0.155)), boots_black=(leather, (0.088, 0.078, 0.074)), boots_brown=(leather, (0.27, 0.155, 0.080)),
    leather=(leather, (0.36, 0.195, 0.090)), leather_dark=(leather, (0.17, 0.095, 0.055)), wet_leather=(leather, (0.235, 0.215, 0.135)), leather_red=(leather, (0.36, 0.085, 0.060)),
    gunmetal=(metal, (0.185, 0.195, 0.215), 0.40, 0.6), gun_black=(metal, (0.085, 0.09, 0.10), 0.45, 0.45), steel=(metal, (0.52, 0.53, 0.54), 0.36), warm_steel=(metal, (0.37, 0.335, 0.30), 0.42), brass=(metal, (0.80, 0.55, 0.20), 0.30), copper=(metal, (0.72, 0.36, 0.18), 0.34),
    olive=(hard, (0.275, 0.29, 0.165), 0.60), warhead=(hard, (0.62, 0.17, 0.08), 0.5), bone=(hard, (0.84, 0.78, 0.64), 0.6), plastic=(hard, (0.70, 0.73, 0.76), 0.5),
    fur=(fur, (0.42, 0.33, 0.235)), fur_pale=(fur, (0.80, 0.76, 0.70)), fur_fox=(fur, (0.60, 0.40, 0.22)), hair_gold=(fur, (0.74, 0.52, 0.24)), fur_dark=(fur, (0.20, 0.14, 0.095)), leaf=(fur, (0.23, 0.255, 0.115)), leaf_dry=(fur, (0.43, 0.36, 0.18)), rope_tan=(fur, (0.56, 0.44, 0.27)),
    timber=(grain, (0.44, 0.245, 0.105)), timber_red=(grain, (0.46, 0.13, 0.065)), timber_pale=(grain, (0.62, 0.45, 0.25)),
    glow_blue=(lit, (0.36, 0.78, 1.0)), glow_white=(lit, (0.92, 0.97, 1.0)), glow_amber=(lit, (1.0, 0.62, 0.18)), glow_green=(lit, (0.35, 1.0, 0.55)), glow_red=(lit, (1.0, 0.22, 0.10)), glow_pink=(lit, (1.0, 0.45, 0.75)), glow_violet=(lit, (0.62, 0.50, 1.0)),
    visor=(glassy, (0.045, 0.075, 0.115)), visor_amber=(glassy, (0.30, 0.13, 0.03), (0.6, 0.4, 0.15)), visor_red=(glassy, (0.20, 0.03, 0.03), (0.6, 0.25, 0.15)), pane_ice=(glassy, (0.25, 0.42, 0.52)),
    clay=(stone, (0.60, 0.385, 0.255)), clay_dark=(stone, (0.40, 0.25, 0.165)), clay_pale=(stone, (0.73, 0.54, 0.39)),
)
SHINE = dict(gunmetal=0.55, gun_black=0.7, steel=0.35, warm_steel=0.45, brass=0.45, copper=0.4)

for _name, (_kind, *_rest) in WORN.items():
    setattr(paints.Paint, _name, staticmethod(lambda s, kind=_kind, rest=_rest: kind(s, *rest)))
    if _kind in (cloth, leather, fur, flesh, lively, bright, lit, glassy) or _name in ("lip", "eye", "pupil", "rouge", "lip_warm", "mouth", "brow_gold", "brow_black"):
        paints.SOFT.add(_name)
    if _name in SHINE:
        paints.BARE[_name] = SHINE[_name]
