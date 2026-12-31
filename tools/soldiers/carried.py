"""What soldiers carry: weapons, packs and tools. Weapons are made around their grip and point ahead; MUZZLES says where their shots leave,
and moves.py where the other hand is."""
import numpy as np

from rig import *  # noqa: F401,F403
from rig import CHEST, HIPS, ITEM, PACK, UP, WEAPON, facing, unit, yaw, pitch, roll


def rifle_new(m, stripe="team_plate", long=1.0):
    """NATO: short, smooth and pale, with a large sight and a thick barrel."""
    with m.held():
        m.box([0, 0.060, 0.02], [0.054, 0.098, 0.34], "armour_grey", bottom=True, bevel=0.014)
        m.box([0, 0.066, 0.33 * long], [0.062, 0.082, 0.30 * long], "armour", bottom=True, bevel=0.018)
        m.box([0, 0.060, 0.20], [0.066, 0.052, 0.06], stripe, bottom=True, bevel=0.006)
        m.tube([0, 0.072, 0.46 * long], [0, 0.072, 0.74 * long], 0.017, "gunmetal", 8)
        m.tube([0, 0.072, 0.66 * long], [0, 0.072, 0.78 * long], 0.028, "gun_black", 8, bevel=0.005)
        m.box([0, -0.030, -0.010], [0.044, 0.120, 0.058], "gun_black", bottom=True, bevel=0.012, shift=(0, 0.024))
        m.box([0, -0.050, 0.130], [0.046, 0.185, 0.084], "gunmetal", bottom=True, bevel=0.012, shift=(0, -0.030))
        m.box([0, 0.040, -0.235], [0.050, 0.130, 0.170], "armour", bottom=True, bevel=0.018)
        m.box([0, 0.070, -0.150], [0.040, 0.050, 0.060], "gunmetal", bevel=0.006)
        m.box([0, 0.138, 0.060], [0.050, 0.056, 0.170], "gun_black", bottom=True, bevel=0.012)
        m.disc([0, 0.140, 0.1465], [0, 0, 1], 0.021, "glow_blue", 10)
        with m.baked():
            for z in np.arange(0.24, 0.46, 0.030) * long:
                for x in (-0.031, 0.031):
                    m.box([x, 0.068, z], [0.006, 0.044, 0.012], "gap")
            m.box([0, 0.112, 0.33], [0.026, 0.014, 0.28], "gunmetal")


def rifle_old(m, bayonet=True, wood="timber", sling=True):
    """Soviet: wood and steel, long, with a round drum under it."""
    with m.held():
        m.box([0, 0.054, 0.05], [0.050, 0.082, 0.33], "warm_steel", bottom=True, bevel=0.012)
        m.skin([[0, 0.052, 0.18], [0, 0.056, 0.28], [0, 0.060, 0.44], [0, 0.062, 0.52]], [(0.034, 0.036), (0.038, 0.040), (0.034, 0.036), (0.026, 0.028)], wood, 8, 2.6, ends=True, toward=UP, far=(0, 1, 3))
        m.tube([0, 0.066, 0.50], [0, 0.066, 0.86], 0.0165, "gunmetal", 8)
        m.tube([0, 0.066, 0.80], [0, 0.066, 0.90], 0.025, "gun_black", 8)
        m.box([0, 0.105, 0.81], [0.012, 0.050, 0.020], "gun_black")
        m.box([0, -0.034, -0.012], [0.042, 0.115, 0.052], wood, bottom=True, bevel=0.012, shift=(0, 0.026))
        m.tube([-0.036, -0.052, 0.145], [0.036, -0.052, 0.145], 0.082, "gunmetal", 12, bevel=0.010)
        m.skin([[0, 0.044, -0.10], [0, 0.030, -0.19], [0, 0.008, -0.31], [0, 0.004, -0.335]], [(0.024, 0.030), (0.026, 0.042), (0.028, 0.064), (0.027, 0.064)], wood, 8, 2.6, ends=True, toward=UP, far=(0, 2, 3))
        m.tube([0.030, 0.066, 0.10], [0.074, 0.056, 0.10], 0.011, "steel", 6)
        if bayonet:
            m.solid([[[-0.007, 0.040, 0.86], [0.007, 0.040, 0.86], [0, 0.040, 1.13]], [[-0.007, 0.040, 0.86], [0, 0.040, 1.13], [0, 0.004, 0.88]], [[0.007, 0.040, 0.86], [0, 0.004, 0.88], [0, 0.040, 1.13]]], "steel")
        with m.baked():
            m.disc([0.037, -0.052, 0.145], [1, 0, 0], 0.052, "warm_steel", 12)
            m.disc([-0.037, -0.052, 0.145], [-1, 0, 0], 0.052, "warm_steel", 12)
            for z in (0.24, 0.46):
                m.tube([0, 0.057, z - 0.012], [0, 0.057, z + 0.012], 0.044, "brass", 14)


def long_rifle(m, length=1.75, wrap=None):
    """For somebody who lies in wait: thin and longer than he is tall, with two feet and a telescope."""
    end = length - 0.45
    with m.held():
        m.box([0, 0.056, 0.05], [0.050, 0.080, 0.38], "gunmetal", bottom=True, bevel=0.012)
        m.skin([[0, 0.054, 0.22], [0, 0.058, 0.40], [0, 0.062, 0.62]], [(0.034, 0.036), (0.036, 0.038), (0.026, 0.028)], "armour_grey", 8, 2.6, ends=True, toward=UP, far=(0, 2))
        m.tube([0, 0.066, 0.60], [0, 0.066, end], 0.018, "gunmetal", 8, thin=0.014)
        m.tube([0, 0.066, end - 0.02], [0, 0.066, end + 0.16], 0.034, "gun_black", 8, bevel=0.006)
        m.box([0, -0.034, -0.012], [0.042, 0.115, 0.052], "gun_black", bottom=True, bevel=0.012, shift=(0, 0.026))
        m.box([0, -0.030, 0.150], [0.040, 0.110, 0.074], "gunmetal", bottom=True, bevel=0.010)
        m.skin([[0, 0.048, -0.10], [0, 0.034, -0.20], [0, 0.020, -0.33]], [(0.024, 0.030), (0.026, 0.050), (0.028, 0.066)], "armour_grey", 8, 2.6, ends=True, toward=UP, far=(0, 2))
        with m.only(2, 3):    # from high above it is one long pale line: that is what one knows him by
            m.tube([0, 0.066, 0.16], [0, 0.066, end + 0.10], 0.052, "canvas", 6)
        m.tube([0, 0.142, -0.09], [0, 0.142, 0.24], 0.024, "gun_black", 10)
        m.tube([0, 0.142, 0.19], [0, 0.142, 0.30], 0.037, "gun_black", 10, bevel=0.006)
        m.disc([0, 0.142, 0.302], [0, 0, 1], 0.031, "glow_blue", 10)
        for side in (-1, 1):
            m.tube([side * 0.012, 0.045, 0.58], [side * 0.045, -0.02, 0.86], 0.010, "gunmetal", 5)
        if wrap:
            for z in (0.30, 0.52, 0.78, 1.02):
                if z < end:
                    m.skin([[0, 0.062, z - 0.05], [0, 0.064, z], [0, 0.066, z + 0.05]], [0.040, 0.046, 0.036], wrap, 7, folds=0.008, toward=UP, far=(0, 2))


def missile_tube(m):
    """NATO: a fat white tube with a square sight, on the shoulder. Its grip is under it."""
    with m.held():
        y = 0.150
        m.lathe_ahead([0, y, 0], [(0.072, -0.62), (0.094, -0.60), (0.094, -0.44), (0.074, -0.41), (0.074, 0.46), (0.098, 0.49), (0.098, 0.72), (0.082, 0.74)], ["armour_dark", "armour_dark", "armour_dark", "armour", "armour_dark", "armour_dark", "armour_dark"], 12)
        m.disc([0, y, 0.741], [0, 0, 1], 0.080, "glow_blue", 12)
        m.disc([0, y, -0.621], [0, 0, -1], 0.066, "gun_black", 12)
        m.tube([0, y, 0.10], [0, y, 0.24], 0.0775, "team_plate", 12)
        m.box([0.122, y + 0.035, 0.08], [0.090, 0.140, 0.230], "armour_grey", bottom=True, bevel=0.018)
        m.disc([0.122, y + 0.045, 0.197], [0, 0, 1], 0.036, "glow_blue", 10)
        m.box([0, 0.0, 0.0], [0.042, 0.150, 0.056], "gun_black", bottom=True, bevel=0.012)
        m.box([0, 0.045, 0.27], [0.044, 0.120, 0.052], "gun_black", bottom=True, bevel=0.012)
        m.box([0, y - 0.075, -0.14], [0.110, 0.050, 0.17], "webbing", bottom=True, bevel=0.018)
        with m.baked():
            for z in (-0.30, 0.36):
                m.tube([0, y, z - 0.012], [0, y, z + 0.012], 0.080, "gunmetal", 16)


def rocket_launcher(m, loaded=True):
    """Soviet: a thin tube with a wooden guard, a bell behind and a fat pointed rocket in front."""
    with m.held():
        y = 0.125
        m.tube([0, y, -0.62], [0, y, 0.46], 0.036, "olive", 10)
        m.lathe_ahead([0, y, 0], [(0.092, -0.86), (0.074, -0.80), (0.044, -0.66), (0.038, -0.60)], "warm_steel", 12)
        m.tube([0, y, -0.34], [0, y, 0.02], 0.056, "timber", 10, bevel=0.010)
        for z in (-0.35, 0.03):
            m.tube([0, y, z - 0.014], [0, y, z + 0.014], 0.060, "brass", 10)
        m.box([0, 0.0, 0.0], [0.040, 0.140, 0.056], "timber", bottom=True, bevel=0.012)
        m.box([0, 0.020, 0.215], [0.038, 0.140, 0.052], "timber", bottom=True, bevel=0.012)
        m.box([-0.052, y + 0.082, 0.04], [0.044, 0.056, 0.150], "gun_black", bottom=True, bevel=0.010)
        m.lathe_ahead([0, y, 0], [(0.034, 0.42), (0.036, 0.52), (0.088, 0.62), (0.096, 0.72), (0.070, 0.86), (0.026, 1.00), (0.008, 1.05)], ["olive", "olive", "team_plate", "warhead", "warhead", "brass"], 12)


def flame_lance(m):
    with m.held():
        m.box([0, 0.050, 0.02], [0.064, 0.094, 0.26], "warm_steel", bottom=True, bevel=0.016)
        m.box([0, -0.034, -0.012], [0.044, 0.115, 0.054], "timber", bottom=True, bevel=0.012, shift=(0, 0.024))
        m.tube([0, 0.062, 0.12], [0, 0.062, 0.92], 0.024, "gunmetal", 8)
        m.tube([0, 0.062, 0.30], [0, 0.062, 0.58], 0.046, "copper", 10, bevel=0.008)
        m.lathe_ahead([0, 0.062, 0], [(0.030, 0.88), (0.062, 0.95), (0.070, 1.08), (0.052, 1.10)], "gun_black", 10)
        m.tube([0.052, 0.02, 0.62], [0.030, 0.045, 1.10], 0.011, "brass", 6)
        m.ball([0, 0.062, 1.115], [0.036, 0.036, 0.050], "glow_amber", 8, 5)
        m.box([0, -0.030, 0.38], [0.036, 0.090, 0.042], "gun_black", bottom=True, bevel=0.010)
        m.lathe_ahead([0, 0.062, 0], [(0.040, -0.15), (0.040, -0.24)], "brass", 8, cap="brass")
        with m.baked():
            for z in np.arange(0.33, 0.57, 0.034):
                m.tube([0, 0.062, z - 0.006], [0, 0.062, z + 0.006], 0.053, "brass", 14)


def cold_gun(m):
    """A wide gun with coils of frost and a mouth like a horn."""
    with m.held():
        m.box([0, 0.060, 0.02], [0.110, 0.130, 0.34], "armour_grey", bottom=True, bevel=0.026)
        m.box([0, -0.040, -0.020], [0.046, 0.120, 0.056], "gun_black", bottom=True, bevel=0.012, shift=(0, 0.024))
        m.lathe_ahead([0, 0.070, 0], [(0.062, 0.18), (0.066, 0.30), (0.058, 0.62), (0.086, 0.70), (0.128, 0.88), (0.110, 0.89)], ["steel", "steel", "steel", "armour", "steel"], 12)
        m.disc([0, 0.070, 0.80], [0, 0, 1], 0.094, "glow_blue", 12)
        for z in (0.32, 0.42, 0.52):
            m.tube([0, 0.070, z - 0.020], [0, 0.070, z + 0.020], 0.082, "glow_blue", 10)
        m.tube([0, 0.155, 0.02], [0, 0.155, 0.30], 0.045, "armour", 10, bevel=0.010)
        m.box([0, -0.035, 0.36], [0.040, 0.110, 0.046], "gun_black", bottom=True, bevel=0.012)
        m.box([0, 0.050, -0.20], [0.060, 0.130, 0.110], "armour_dark", bottom=True, bevel=0.018)


def pack(m, size=(0.34, 0.40, 0.17), material="webbing", at=(0, 1.31, -0.235), roll_of=None, pockets=True, lid=None, roll_high=None):
    """A bag on his back, with straps."""
    up = m.bones.stilts
    w, h, d = size
    x, y, z = at
    y += up
    with m.of(PACK):
        m.box([x, y, z], [w, h, d], material, bottom=True, bevel=min(size) * 0.22, taper=(0.92, 0.86))
        if lid:
            m.box([x, y + h * 0.46, z - 0.012], [w * 1.04, h * 0.16, d * 1.10], lid, bottom=True, bevel=0.022)
        if pockets:
            m.box([x, y - h * 0.18, z - d * 0.62], [w * 0.68, h * 0.44, d * 0.36], material, bottom=True, bevel=0.022)
            for side in (-1, 1):
                m.box([x + side * w * 0.56, y - h * 0.16, z + 0.006], [w * 0.20, h * 0.46, d * 0.70], material, bottom=True, bevel=0.018)
        with m.baked():
            for s in (-0.27, 0.27):
                m.box([x + s * w, y + 0.01, z - d * 0.50], [0.030, h * 0.96, 0.014], "leather_dark" if material in ("canvas", "khaki", "webbing_tan") else "gun_black")
                m.box([x + s * w, y + h * 0.20, z - d * 0.54], [0.040, 0.034, 0.016], "gunmetal")
        if roll_of:
            yy = y + h * 0.5 + 0.055 if roll_high is None else roll_high + up
            m.skin([[x - w * 0.58, yy, z], [x - w * 0.54, yy, z], [x + w * 0.54, yy, z], [x + w * 0.58, yy, z]], [0.046, 0.066, 0.066, 0.046], roll_of, 10, toward=UP, ends=True, far=(0, 1, 2, 3), folds=0.004)
            with m.baked():
                for s in (-0.28, 0.28):
                    m.skin([[x + s * w - 0.013, yy, z], [x + s * w + 0.013, yy, z]], [0.071, 0.071], "leather_dark", 14, toward=UP)


def aerial(m, foot, high=0.55, lean=(0.03, -0.06), bone=PACK, material="gun_black", flag=None):
    with m.of(bone), m.thin():
        foot = np.asarray(foot, float) + [0, m.bones.stilts, 0]
        top = foot + [lean[0], high, lean[1]]
        m.tube(foot, top, 0.0085, material, 4, thin=0.005)
        m.ball(top, [0.014, 0.014, 0.014], "glow_red" if flag is None else flag, 5, 4)
