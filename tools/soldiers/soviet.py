"""The soldiers of the Soviet Union: long coats, leather, brass and warm steel, and the colour of the side on helmet, shoulders and back."""
import numpy as np

import gear
from body import ARMS_L, ARMS_R, CLOAK, SKIRT, TORSO, Man
from rig import *  # noqa: F401,F403
from rig import CHEST, HEAD, HIPS, ITEM, PACK, UP, WEAPON, ARM_L, ARM_R, Bones, facing, pitch, roll, unit, yaw


def skirt(m, rows, material, folds=0.020, open=0.10, sides=17, lining=None, edge=None, waves=0.0):
    """The lower part of a coat. rows: height, half width, half depth, where its middle is. open: the gap in front at the lowest row, half of it, as an angle. waves: how much its edge swings in and out."""
    up = m.bones.stilts
    grid = []
    for k, (y, w, d, z) in enumerate(rows):
        gap = open * (1 - k / max(1, len(rows) - 1)) + (0.02 if open else 0)
        u = np.linspace(gap, 2 * np.pi - gap, sides)
        r = 1 + waves * (1 - k / max(1, len(rows) - 1)) * np.sin(u * 7)
        grid.append(np.stack([-w * r * np.sin(u), np.full(sides, y + up), z + d * r * np.cos(u)], 1))
    with m.of(SKIRT):
        with m.whole():
            m.cloth([row[::-1] for row in grid], material, folds, False, crease=80, far=(0, len(rows) - 2, len(rows) - 1) if len(rows) > 3 else None, long=1.0)
            m.cloth([[p * [0.95, 1, 0.95] + [0, 0.004, 0] for p in row][::-1] for row in grid[::-1]], lining or material, 0, False, crease=80, far=(0, len(rows) - 1))
        if edge:
            with m.baked():
                m.hose([p + [0, 0.006, 0] for p in grid[0]], 0.011, edge, 6)


def shoulders(m, material="team", size=1.0, trim="brass"):
    """Thick boards of cloth in the colour of the side over both shoulders."""
    b = m.bones
    for side, bone in ((1, ARM_L), (-1, ARM_R)):
        f = np.array([side, 1, 1.0])
        a, d = b.arm * f, b.down * f
        out = unit([side * 0.80, 0.60, 0])
        rows = []
        for along, lift, wide in ((-0.085, 0.078, 0.070), (-0.02, 0.104, 0.098), (0.055, 0.108, 0.102), (0.105, 0.092, 0.088)):
            middle = a + d * along * size
            rows.append([middle + out * lift * size * np.cos(u) + np.array([0, 0, wide * size * np.sin(u)]) for u in np.linspace(-1.25, 1.25, 7)][::side])
        with m.of(bone):
            m.cloth(rows, material, 0.006, False, crease=80, far=(0, 1, 3), coarse=[0, 2, 4, 6])
            with m.baked():
                m.hose([p + out * 0.002 for p in rows[3]], 0.007, trim, 6)
                for k in (1, 3, 5):
                    m.ball(rows[2][k] + out * 0.004, 0.010, trim, 8, 5)


def helmet_old(m, material="team_plate", rim="brass", brim=0.020, star=True, wide=0.146):
    """A round helmet of steel in the colour of the side, with a rim and a crest."""
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.helmet(material, wide, 0.166, 0.318, 0.196, 0.118, 0.142, brim=brim, flat=0.60, rim=rim)
        m.around([[0, 0.250, 0.150], [0, 0.312, 0.085], [0, 0.330, 0.0], [0, 0.312, -0.095], [0, 0.240, -0.160]], [(0.012, 0.008), (0.020, 0.014), (0.022, 0.016), (0.020, 0.014), (0.012, 0.008)], rim, 6, toward=UP, far=(0, 2, 4))
        for side in (-1, 1):
            m.hose([[side * 0.118, 0.150, 0.020], [side * 0.098, 0.060, 0.050], [side * 0.030, 0.000, 0.080]], 0.008, "leather_dark", 4)
        if star:
            badge(m, [0, 0.232, 0.166], (0, 0.35, 1), 0.030)


def badge(m, at, out, size, material="brass"):
    """A star of brass."""
    r = facing(out)
    at = np.asarray(at, float)
    ring = [at + r @ np.array([(size if n % 2 == 0 else size * 0.42) * np.sin(n * np.pi / 5), (size if n % 2 == 0 else size * 0.42) * np.cos(n * np.pi / 5), 0]) for n in range(10)]
    top = at + r @ np.array([0, 0, size * 0.35])
    with m.only(0, 1):
        m.solid([[ring[(n + 1) % 10], ring[n], top] for n in range(10)], material)


def coat(m, cloth="coat", wide=1.05, long=0.40, collar="fur", belt="leather", open=0.16, lining="leather_dark", folds=0.018):
    """A long coat with a belt and a high collar."""
    m.torso(cloth, wide, 1.06, folds * 0.85, collar=False)
    w = wide
    skirt(m, [(long, 0.290 * w, 0.262, -0.020), (long + 0.16, 0.258 * w, 0.232, -0.014), (long + 0.33, 0.224 * w, 0.194, -0.008), (0.90, 0.196 * w, 0.158, -0.004), (1.02, 0.184 * w, 0.142, 0.0)], cloth, folds * 1.25, open, lining=lining)
    m.belt(belt, wide * 1.03, 1.015, "brass", 1.10, 0.030)
    if collar:
        with m.of(TORSO):
            m.skin([[0, 1.475, -0.020], [0, 1.520, -0.014], [0, 1.565, -0.012], [0, 1.590, -0.012]], [(0.120, 0.108), (0.132, 0.126), (0.128, 0.130), (0.108, 0.112)], collar, 12, folds=0.010 if "fur" in collar else 0.004, far=(0, 1, 3))
    with m.of(TORSO), m.baked():    # the edge where it closes, and its buttons
        m.hose([[0.030, y, z] for y, z in ((1.05, 0.142), (1.16, 0.146), (1.27, 0.154), (1.37, 0.146), (1.45, 0.110))], 0.007, cloth, 6)
        for y, z in ((1.09, 0.144), (1.18, 0.149), (1.27, 0.155), (1.36, 0.149)):
            for x in (-0.055, 0.055):
                m.ball([x, y, z - 0.004], [0.013, 0.013, 0.008], "brass", 8, 5)


def conscripts():
    """Four in long coats: round helmets, rolled blankets, and a rifle of wood with a drum."""
    m = Man(191)
    m.trousers("coat_dark", "boots_black", tucked=0.40, folds=0.014)
    coat(m, "coat", collar=None)
    m.sleeves("coat", "glove_brown", wide=1.10, cuff="coat_dark", folds=0.013)
    m.face(stern=0.6)
    with m.of(TORSO):
        m.skin([[0, 1.470, -0.020], [0, 1.520, -0.012], [0, 1.560, -0.010], [0, 1.575, -0.010]], [(0.128, 0.112), (0.126, 0.120), (0.112, 0.114), (0.090, 0.092)], "scarf", 12, folds=0.012, far=(0, 1, 3))
    helmet_old(m)
    shoulders(m)
    # A bag for bread, magazines in leather, and over it a rolled blanket from shoulder to hip.
    with m.of(TORSO):
        for x in (-0.105, 0.105):
            m.bag([x, 1.075, 0.145], (0.090, 0.110, 0.062), "leather", yaw(x * 3))
        m.bag([-0.205, 0.985, 0.02], (0.050, 0.17, 0.17), "canvas", yaw(-np.pi / 2))
    t = np.linspace(0, 2 * np.pi, 13)[:-1]
    ring = np.array([[0.175 * np.cos(a) * 0.92 + 0.012, 1.285 + 0.215 * np.cos(a) - 0.01, 0.172 * np.sin(a) - 0.006] for a in t])
    with m.of(CHEST), m.just(4):
        m.skin([*ring, ring[0]], [0.052] * 13, "team", 7, folds=0.006, toward=(0.78, -0.62, 0), far=range(0, 13, 2))
    with m.of(PACK):
        m.box([0, 1.285, -0.225], [0.30, 0.30, 0.13], "leather", bottom=True, bevel=0.028)
        with m.baked():
            for x in (-0.09, 0.09):
                m.box([x, 1.285, -0.293], [0.028, 0.29, 0.012], "leather_dark")
                m.box([x, 1.33, -0.300], [0.038, 0.032, 0.012], "brass")
        m.tube([0.0, 1.27, -0.285], [0.0, 1.27, -0.325], 0.095, "warm_steel", 12, bevel=0.010)    # a pan
    with m.just(1):
        gear.aerial(m, (0.12, 1.42, -0.23), 0.60, material="brass", flag="glow_red")
        with m.of(PACK):
            m.box([0, 1.27, -0.335], [0.24, 0.24, 0.09], "olive", bottom=True, bevel=0.014)
    gear.rifle_old(m)
    return m


MEN = {"conscripts": conscripts}
