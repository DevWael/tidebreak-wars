"""The soldiers of the Soviet Union: long coats, leather, brass and warm steel, and the colour of the side on helmet, shoulders and back."""
import numpy as np

import gear
from body import ARMS_L, ARMS_R, CLOAK, SKIRT, TORSO, Man
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, CHEST, FORE_L, FORE_R, HAND_L, HAND_R, HEAD, HIPS, ITEM, PACK, UP, WEAPON, WHEEL, Bones, facing, pitch, roll, unit, yaw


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


def basics(m, wide=1.05, collar=None, long=0.40, scarf="scarf", star=True, lining="leather_dark", trousers="coat_dark"):
    """A coat, boots and a round helmet: most of them wear these."""
    m.trousers(trousers, "boots_black", tucked=0.40, folds=0.014)
    coat(m, "coat", wide, long, collar=collar, lining=lining)
    m.sleeves("coat", "glove_brown", wide=1.10, cuff="coat_dark", folds=0.013)
    if scarf:
        with m.of(TORSO):
            m.skin([[0, 1.470, -0.020], [0, 1.520, -0.012], [0, 1.560, -0.010], [0, 1.575, -0.010]], [(0.128, 0.112), (0.126, 0.120), (0.112, 0.114), (0.090, 0.092)], scarf, 12, folds=0.012, far=(0, 1, 3))
    shoulders(m)


def grenadiers():
    """A thin launcher with a wooden guard and a fat pointed rocket, and more rockets that stand in a bag."""
    m = Man(192)
    basics(m)
    m.face(stern=0.8, beard=None)
    helmet_old(m, star=True)
    with m.just(2), m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.goggles("visor_amber", y=0.148, high=0.026, frame="brass", strap="leather_dark")
    with m.of(TORSO):
        m.bag([0.105, 1.075, 0.148], (0.110, 0.120, 0.066), "leather", yaw(0.3))
        m.bag([-0.105, 1.075, 0.148], (0.110, 0.120, 0.066), "leather", yaw(-0.3))
    m.straps("leather", x=0.108, deep=1.10)
    with m.of(PACK):
        m.box([0, 1.225, -0.240], [0.330, 0.330, 0.150], "leather", bottom=True, bevel=0.030)
        m.box([0, 1.380, -0.240], [0.345, 0.050, 0.165], "leather_dark", bottom=True, bevel=0.014)
        with m.baked():
            for x in (-0.100, 0.100):
                m.box([x, 1.22, -0.318], [0.030, 0.30, 0.012], "leather_dark")
                m.box([x, 1.27, -0.325], [0.042, 0.034, 0.012], "brass")
        for x, lean, high in ((-0.105, 0.05, 0.0), (0.0, 0.0, 0.035), (0.105, -0.05, -0.02)):
            with m.turned([x, 1.40 + high, -0.240], roll(lean)):
                m.lathe([0, 0, 0], [(0.024, -0.03), (0.026, 0.10), (0.066, 0.17), (0.070, 0.235), (0.050, 0.330), (0.018, 0.420), (0.006, 0.445)], ["olive", "olive", "team_plate", "warhead", "warhead", "brass"], 10)
    gear.rocket_launcher(m)
    return m


def sappers():
    """A leather apron over the coat, a welder's round glasses, a tank of gas in brass, and a long arm with a lamp."""
    m = Man(193)
    m.trousers("coat_dark", "boots_brown", wide=1.10, tucked=0.36, folds=0.016, knee="leather")
    m.torso("coat", 1.04, 1.03)
    m.sleeves("coat", "leather", wide=1.10, cuff="leather", folds=0.014)
    m.belt("leather_dark", 1.05, buckle="brass", high=0.034, deep=1.06)
    # The apron before him, with pockets.
    u = np.linspace(-1.12, 1.12, 9)
    with m.of(SKIRT), m.whole():
        rows = [np.stack([w * np.sin(u), np.full(9, y), z + d * np.cos(u)], 1) for y, w, d, z in ((0.50, 0.225, 0.215, 0.0), (0.72, 0.208, 0.184, 0.0), (0.90, 0.192, 0.152, 0.0), (1.02, 0.186, 0.144, 0.0))]
        m.cloth(rows, "leather", 0.010, False, far=(0, 2, 3))
        m.cloth([r * [0.97, 1, 0.97] for r in rows[::-1]], "leather_dark", 0, False, far=(0, 3))
    with m.of(TORSO):
        m.cloth([np.stack([w * np.sin(u * 0.78), np.full(9, y), z + d * np.cos(u * 0.78)], 1) for y, w, d, z in ((1.01, 0.190, 0.146, 0.0), (1.16, 0.180, 0.142, 0.0), (1.30, 0.186, 0.158, 0.0), (1.42, 0.165, 0.146, -0.005))], "team", 0.006, False, far=(0, 2, 3))
        for side in (-1, 1):
            m.bag([side * 0.072, 1.145, 0.158], (0.100, 0.100, 0.034), "leather", yaw(side * 0.3))
            m.bag([side * 0.200, 0.955, 0.02], (0.064, 0.16, 0.14), "leather_dark", yaw(np.pi / 2 * side))
        with m.of(HIPS):
            m.tube([-0.225, 0.84, -0.050], [-0.225, 1.08, -0.050], 0.015, "timber", 6)
            m.box([-0.225, 1.09, -0.050], [0.042, 0.052, 0.150], "warm_steel", bottom=True, bevel=0.010)
            m.tube([0.225, 0.86, -0.055], [0.225, 1.08, -0.055], 0.016, "warm_steel", 6)
            m.box([0.225, 1.100, -0.055], [0.026, 0.070, 0.074], "warm_steel", bottom=True, bevel=0.008)
    m.straps("leather_dark", x=0.110, deep=1.10)
    m.face(stern=0.4, hair="hair_grey", beard="hair_grey")
    helmet_old(m, "team_plate", star=False)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # round glasses, one of them has them down
        for one, y, z, tilt in ((1, 0.262, 0.150, 0.75), (2, 0.150, 0.118, 0.0)):
            with m.just(one):
                for x in (-0.045, 0.045):
                    d = unit([0, tilt, 1])
                    p = np.array([x, y, z])
                    m.tube(p - d * 0.012, p + d * 0.036, 0.040, "brass", 10, bevel=0.007)
                    m.disc(p + d * 0.0375, d, 0.032, "visor_amber", 10)
                m.cloth([[[0.153 * np.sin(a), y - 0.012 + h - 0.05 * tilt * (1 - np.cos(a)) * 0.5, -0.008 + 0.174 * np.cos(a)] for a in np.linspace(0.5, 2 * np.pi - 0.5, 9)] for h in (-0.012, 0.018)], "leather_dark", 0, False, far=(0, 1))
    shoulders(m, "leather", 0.95)
    with m.of(PACK):
        m.box([0, 1.25, -0.200], [0.300, 0.350, 0.070], "timber", bottom=True, bevel=0.012)
        m.skin([[0, 1.02, -0.310], [0, 1.05, -0.310], [0, 1.42, -0.310], [0, 1.47, -0.310], [0, 1.495, -0.310]], [0.080, 0.118, 0.118, 0.085, 0.030], "brass", 12, ends=True, far=(0, 1, 2, 4))
        for y in (1.12, 1.34):
            m.tube([0, y - 0.018, -0.310], [0, y + 0.018, -0.310], 0.124, "warm_steel", 12)
        m.tube([0, 1.49, -0.310], [0, 1.56, -0.310], 0.022, "warm_steel", 6)
        m.tube([-0.050, 1.555, -0.310], [0.050, 1.555, -0.310], 0.018, "warhead", 6)
        m.disc([0, 1.40, -0.4285], [0, 0, -1], 0.040, "bone", 10)
        m.hose([[0.115, 1.38, -0.230], [0.180, 1.64, -0.255], [0.225, 1.88, -0.180], [0.195, 1.990, -0.010]], 0.020, "warm_steel", 6)
        m.tube([0.192, 1.995, -0.035], [0.184, 1.970, 0.070], 0.050, "brass", 8, bevel=0.010)
        m.disc([0.1835, 1.969, 0.0715], [-0.08, -0.22, 1], 0.043, "glow_amber", 8)
    with m.held():
        m.tube([0, 0.0, -0.090], [0, 0.0, 0.090], 0.023, "timber", 8, bevel=0.005)
        m.tube([0, 0.0, 0.085], [0, 0.030, 0.25], 0.015, "brass", 6)
        m.tube([0, 0.030, 0.245], [0, 0.074, 0.320], 0.022, "copper", 8, bevel=0.004)
        m.ball([0, 0.086, 0.340], [0.016, 0.016, 0.028], "glow_amber", 6, 4)
        m.hose([[0, 0, -0.090], [0, -0.05, -0.165], [0.02, -0.16, -0.175]], 0.011, "leather_dark", 5)
    with m.held(ITEM):
        m.box([0, -0.205, 0.0], [0.160, 0.220, 0.390], "timber", bottom=True, bevel=0.014)
        for z in (-0.180, 0.180):
            m.box([0, -0.205, z], [0.170, 0.230, 0.034], "warm_steel", bottom=True, bevel=0.006)
        m.box([0.0, -0.205, 0.0], [0.168, 0.110, 0.170], "team_plate", bottom=True, bevel=0.006)
        for z in (-0.095, 0.095):
            m.tube([0, -0.095, z * 1.1], [0, 0.0, z * 0.8], 0.011, "warm_steel", 5)
        m.tube([0, 0, -0.085], [0, 0, 0.085], 0.018, "leather_dark", 6)
    return m


def cracker():
    """A field radio in a wooden case before the chest, headphones over a cap, and a large loop of brass on the back."""
    m = Man(194)
    basics(m, collar="coat_dark", scarf=None, long=0.44)
    m.face(stern=0.3, glasses=None, hair="hair_grey")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        with m.only(0, 1):    # small round glasses
            for side in (-1, 1):
                t = np.linspace(0, 2 * np.pi, 11)
                m.hose([[side * 0.036 + 0.025 * np.cos(a), 0.144 + 0.025 * np.sin(a), 0.119 - 0.012 * abs(np.cos(a))] for a in t], 0.0036, "brass", 4)
        # A flat cap with a peak, in the colour of the side.
        m.skin([[0, 0.196, -0.004], [0, 0.236, -0.004], [0, 0.262, -0.008], [0, 0.300, -0.014], [0, 0.314, -0.016]], [(0.104, 0.122), (0.108, 0.126), (0.150, 0.165), (0.148, 0.160), (0.080, 0.090)], "team", 14, 2.1, 0.004, True, far=(0, 2, 3, 4))
        m.skin([[0, 0.194, -0.004], [0, 0.232, -0.004]], [(0.109, 0.127), (0.112, 0.130)], "leather_dark", 14, far=(0, 1))
        m.cloth([[[r * np.sin(a) * 1.0, y, -0.004 + d * np.cos(a)] for a in np.linspace(-0.95, 0.95, 7)] for r, y, d in ((0.112, 0.205, 0.130), (0.128, 0.182, 0.192))], "leather_dark", 0, False, far=(0, 1))
        badge(m, [0, 0.262, 0.152], (0, 0.2, 1), 0.026)
        m.cloth([[[0.128 * np.sin(a), 0.150 + 0.186 * np.cos(a), z] for a in np.linspace(-1.5, 1.5, 9)] for z in (-0.034, 0.002)], "warm_steel", 0, False, far=(0, 1))
        for side in (-1, 1):
            m.tube([side * 0.086, 0.140, -0.014], [side * 0.140, 0.140, -0.014], 0.056, "leather_dark", 10, bevel=0.014)
            m.tube([side * 0.138, 0.140, -0.014], [side * 0.152, 0.140, -0.014], 0.036, "brass", 10)
    with m.of(PACK):
        m.box([0, 1.280, -0.250], [0.350, 0.400, 0.160], "timber", bottom=True, bevel=0.018)
        for y in (1.115, 1.445):
            m.box([0, y, -0.250], [0.362, 0.040, 0.172], "brass", bottom=True, bevel=0.006)
        for k, x in enumerate((-0.095, 0.0, 0.095)):    # valves that glow
            m.tube([x, 1.460, -0.290], [x, 1.500, -0.290], 0.026, "brass", 8)
            m.ball([x, 1.535, -0.290], [0.027, 0.046, 0.027], "glow_amber", 8, 6)
        m.disc([-0.085, 1.300, -0.331], [0, 0, -1], 0.052, "bone", 12)
        m.disc([0.085, 1.300, -0.331], [0, 0, -1], 0.052, "bone", 12)
        # The loop, in a frame that looks like a kite.
        c = np.array([0, 1.980, -0.275])
        m.tube([0, 1.44, -0.255], [0, 2.300, -0.275], 0.016, "timber", 6)
        m.tube(c - [0.310, 0, 0], c + [0.310, 0, 0], 0.013, "timber", 6)
        t = np.linspace(0, 2 * np.pi, 17)
        for r, z in ((0.310, -0.018), (0.310, 0.018)):
            m.hose([c + [r * np.cos(a), r * np.sin(a), z] for a in t], 0.012, "brass", 5)
        for a in (0, np.pi / 2, np.pi, 3 * np.pi / 2):
            m.ball(c + [0.310 * np.cos(a), 0.310 * np.sin(a), 0], 0.024, "leather_dark", 6, 4)
        m.solid([[c + [-0.002, 0.040, 0], c + [0.190, -0.055, 0], c + [-0.002, -0.140, 0]], [c + [-0.002, 0.040, -0.002], c + [-0.002, -0.140, -0.002], c + [0.190, -0.055, -0.002]]], "team")
    with m.held(ITEM):
        m.box([0, -0.010, 0.0], [0.400, 0.110, 0.240], "timber", bottom=True, bevel=0.012)
        for x in (-0.192, 0.192):
            m.box([x, -0.010, 0.0], [0.024, 0.120, 0.250], "brass", bottom=True, bevel=0.005)
        m.box([0, 0.0465, 0.0], [0.350, 0.006, 0.200], "gun_black")
        with m.turned([0, 0.045, 0.118], pitch(0.35)):
            m.box([0, 0.100, 0.006], [0.390, 0.200, 0.022], "timber", bottom=True, bevel=0.008)
            m.disc([-0.095, 0.105, -0.0065], [0, 0, -1], 0.066, "glow_amber", 12)
            m.disc([0.095, 0.105, -0.0065], [0, 0, -1], 0.066, "glow_amber", 12)
            m.box([0, 0.105, 0.0185], [0.150, 0.110, 0.006], "team_plate")
        for x in (-0.120, -0.040, 0.040, 0.120):
            m.tube([x, 0.048, -0.055], [x, 0.070, -0.055], 0.022, "bone", 8, bevel=0.004)
        m.tube([0.140, 0.048, 0.040], [0.140, 0.078, 0.040], 0.030, "brass", 8, bevel=0.005)
        for side in (-1, 1):
            m.tube([side * 0.195, 0.02, -0.09], [side * 0.150, 0.36, -0.215], 0.011, "leather", 4)
    return m


def suit(m, cloth="coat_quilt", wide=1.26, deep=1.30, boot="boots_black", glove="leather_dark", folds=0.018):
    """A thick suit without a waist, for divers and for those who work with great heat or cold."""
    m.trousers(cloth, boot, wide=1.42, tucked=0.27, folds=folds)
    m.torso(cloth, wide, deep, folds)
    m.sleeves(cloth, glove, wide=1.34, folds=folds, shoulder=1.12)


def volt_trooper():
    """One large man in the round suit of a diver, with a helmet of brass. Coils glow around his arms, and lightning climbs on his back."""
    m = Man(195, bones=Bones(1.16))
    suit(m, "olive")
    with m.of(TORSO):    # a heavy belt and weights of lead
        m.skin([[0, 0.960, 0], [0, 1.050, 0]], [(0.232, 0.180), (0.226, 0.176)], "leather_dark", 16, 2.4, far=(0, 1))
        for x in (-0.13, 0.0, 0.13):
            m.box([x, 1.005, 0.176 - 1.5 * x * x], [0.095, 0.080, 0.050], "warm_steel" if x else "brass", bottom=True, bevel=0.012)
    with m.of(CHEST):    # the collar of brass that carries the helmet
        m.skin([[0, 1.335, -0.004], [0, 1.420, -0.006], [0, 1.500, -0.012], [0, 1.545, -0.012]], [(0.258, 0.196), (0.250, 0.200), (0.190, 0.172), (0.152, 0.150)], "brass", 16, 2.5, far=(0, 1, 3))
        with m.baked():
            for a in np.linspace(0, 2 * np.pi, 14, endpoint=False):
                m.ball([0.243 * np.cos(a), 1.440, -0.006 + 0.192 * np.sin(a)], 0.015, "brass", 8, 5)
        m.disc([0, 1.350, 0.1985], [0, 0.05, 1], 0.055, "gun_black", 12)
        m.disc([0, 1.350, 0.2005], [0, 0.05, 1], 0.040, "glow_blue", 10)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.skin([[0, 0.000, -0.004], [0, 0.030, -0.004], [0, 0.105, -0.004], [0, 0.195, -0.004], [0, 0.275, -0.006], [0, 0.325, -0.008], [0, 0.340, -0.008]], [0.136, 0.160, 0.182, 0.182, 0.142, 0.078, 0.020], "brass", 16, ends=True, far=(0, 1, 3, 4, 6))
        for d, r in (((0, 0.02, 1), 0.086), ((1, 0.10, 0.25), 0.056), ((-1, 0.10, 0.25), 0.056), ((0, 0.85, 0.75), 0.044)):
            d = unit(d)
            p = np.array([0, 0.150, -0.004]) + d * 0.158
            m.tube(p, p + d * 0.036, r + 0.016, "copper", 12, bevel=0.010)
            m.disc(p + d * 0.0365, d, r, "glow_blue", 12)
            with m.baked():
                s = unit(np.cross(d, UP))
                m.tube(p + d * 0.041 - s * r, p + d * 0.041 + s * r, 0.006, "brass", 6)
        m.around([[0, 0.330, 0.075], [0, 0.372, 0.0], [0, 0.330, -0.100]], [(0.030, 0.012), (0.036, 0.014), (0.030, 0.012)], "team_plate", 6, toward=UP, far=(0, 1, 2))
    for side, bone in ((1, ARM_L), (-1, ARM_R)):    # great round shoulders in the colour of the side
        a = m.bones.arm * [side, 1, 1]
        with m.of(bone):
            m.ball(a + [side * 0.030, 0.030, 0], [0.138, 0.122, 0.142], "team_plate", 12, 6, low=-0.35)
            with m.baked():
                m.hose([a + [side * 0.030 + 0.131 * np.cos(t), -0.010, 0.135 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 20)], 0.010, "brass", 6)
    for side, bone in ((1, FORE_L), (-1, FORE_R)):    # the coils
        f = np.array([side, 1, 1.0])
        e, d = m.bones.elbow * f, m.bones.down * f
        with m.of(bone):
            m.tube(e + d * 0.045, e + d * 0.235, 0.100, "gun_black", 12, bevel=0.012)
            for t in (0.070, 0.118, 0.166, 0.214):
                m.tube(e + d * (t - 0.014), e + d * (t + 0.014), 0.124, "copper", 12, bevel=0.008)
        with m.of(HAND_L if side > 0 else HAND_R):    # three points where it leaves
            w = m.bones.wrist * f
            for z in (-0.050, 0.0, 0.050):
                m.tube(w + d * 0.080 + [0, 0, z], w + d * 0.215 + [0, 0, z * 1.25], 0.015, "brass", 6, thin=0.007)
                m.ball(w + d * 0.225 + [0, 0, z * 1.25], 0.020, "glow_blue", 6, 5)
    with m.of(PACK):    # two pillars
        m.box([0, 1.250, -0.275], [0.420, 0.440, 0.190], "warm_steel", bottom=True, bevel=0.034)
        m.box([0, 1.235, -0.378], [0.260, 0.230, 0.030], "team_plate", bottom=True, bevel=0.010)
        for side in (-1, 1):
            x, z = side * 0.135, -0.290
            m.tube([x, 1.45, z], [x, 2.03, z], 0.036, "gun_black", 8)
            for k in range(5):
                y, r = 1.515 + 0.105 * k, 0.092 - 0.009 * k
                m.tube([x, y - 0.024, z], [x, y + 0.024, z], r, "copper", 12, bevel=0.010)
            m.ball([x, 2.095, z], 0.074, "glow_blue", 10, 7)
            m.hose([[side * 0.200, 1.30, -0.260], [side * 0.300, 1.36, -0.180], [side * 0.290, 1.44, -0.060]], 0.026, "leather_dark", 6)
    return m


def stoker():
    """A mask with round eyes, two tanks with a small chimney between them, and a long lance with a flame."""
    m = Man(196)
    m.trousers("coat_dark", "boots_black", wide=1.06, tucked=0.36, folds=0.014)
    coat(m, "leather", 1.10, 0.46, collar=None, belt="leather_dark", folds=0.012)
    m.sleeves("leather", "leather_dark", wide=1.16, cuff="leather_dark", folds=0.012)
    m.face(mask="metal")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # the mask
        m.skin([[0, -0.030, -0.006], [0, 0.020, -0.004], [0, 0.090, -0.004], [0, 0.170, -0.006], [0, 0.215, -0.008]], [(0.084, 0.092), (0.082, 0.108), (0.096, 0.126), (0.100, 0.126), (0.096, 0.120)], "leather_dark", 14, folds=0.004, far=(0, 2, 4))
        for side in (-1, 1):
            d = unit([side * 0.28, 0.04, 1])
            p = np.array([side * 0.047, 0.148, 0.098])
            m.tube(p, p + d * 0.030, 0.040, "brass", 10, bevel=0.008)
            m.disc(p + d * 0.0315, d, 0.031, "glow_amber", 10)
        d = unit([0, -0.35, 1])
        p = np.array([0, 0.062, 0.100])
        m.tube(p, p + d * 0.075, 0.050, "warm_steel", 10, bevel=0.010)
        m.disc(p + d * 0.0755, d, 0.038, "gun_black", 10)
        m.hose([p + [0.045, -0.01, 0.03], [0.120, 0.0, 0.080], [0.150, -0.060, -0.020], [0.130, -0.100, -0.150]], 0.022, "leather", 6)
    helmet_old(m, star=False)
    shoulders(m)
    with m.of(CHEST):
        m.plate([0, 1.300, 0.165], [0.128, 0.120, 0.034], "warm_steel", (0, 0.06, 1), 3.0)
        with m.baked():
            for x, y in ((-0.095, 1.385), (0.095, 1.385), (-0.095, 1.215), (0.095, 1.215)):
                m.ball([x, y, 0.180], [0.012, 0.012, 0.008], "brass", 8, 5)
    m.straps("leather_dark", x=0.112, deep=1.14)
    with m.of(PACK):
        m.box([0, 1.240, -0.215], [0.340, 0.420, 0.060], "warm_steel", bottom=True, bevel=0.012)
        for side in (-1, 1):
            x, z = side * 0.108, -0.325
            m.skin([[x, 0.985, z], [x, 1.030, z], [x, 1.440, z], [x, 1.510, z], [x, 1.535, z]], [0.070, 0.104, 0.104, 0.070, 0.024], "warm_steel" if side < 0 else "copper", 12, ends=True, far=(0, 1, 2, 4))
            for y in (1.120, 1.360):
                m.tube([x, y - 0.018, z], [x, y + 0.018, z], 0.110, "brass", 12)
            m.tube([x, 1.200, z], [x, 1.285, z], 0.1075, "team_plate", 12)
        m.tube([0, 1.42, -0.285], [0, 1.900, -0.285], 0.034, "gun_black", 8)    # the chimney
        m.lathe([0, 1.885, -0.285], [(0.036, 0.0), (0.056, 0.030), (0.056, 0.055), (0.040, 0.075)], "gun_black", 10)
        m.disc([0, 1.955, -0.285], [0, 1, 0], 0.036, "glow_amber", 8)
        m.box([0, 1.060, -0.415], [0.120, 0.110, 0.050], "gun_black", bottom=True, bevel=0.010)
        m.box([0, 1.060, -0.4415], [0.080, 0.064, 0.004], "glow_amber")
        m.hose([[-0.150, 1.05, -0.300], [-0.270, 1.02, -0.160], [-0.300, 1.02, -0.020]], 0.024, "leather_dark", 6)
    gear.flame_lance(m)
    return m


def mesmer():
    """A slim man in a long red coat with a very high collar, and before him the great disc that turns."""
    m = Man(197)
    m.trousers("black_cloth", "boots_black", wide=0.94, tucked=0.34, folds=0.010)
    m.torso("wine", 0.96, 1.0, 0.009)
    skirt(m, [(0.17, 0.315, 0.300, -0.030), (0.45, 0.265, 0.245, -0.020), (0.72, 0.218, 0.196, -0.012), (0.90, 0.188, 0.156, -0.004), (1.02, 0.180, 0.141, 0.0)], "wine", 0.016, 0.24, sides=19, lining="team", edge="brass", waves=0.03)
    m.sleeves("wine", "glove", wide=0.96, cuff="team", folds=0.010)
    m.belt("leather_dark", 1.02, 1.015, "brass", 1.06, 0.024)
    with m.of(TORSO), m.baked():
        for y, z in ((1.08, 0.127), (1.15, 0.131), (1.22, 0.138), (1.29, 0.142), (1.36, 0.136)):
            for side in (-1, 1):
                m.ball([side * 0.052, y, z - 0.003], [0.012, 0.012, 0.008], "brass", 8, 5)
            m.tube([-0.052, y, z + 0.001], [0.052, y, z + 0.001], 0.005, "brass", 6)
    m.face(hair="hair_black", stern=1.0, beard=None)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.around([[0, 0.012, 0.094], [0, -0.022, 0.110], [0, -0.052, 0.110]], [(0.020, 0.012), (0.013, 0.010), (0.003, 0.003)], "hair_black", 6)
        m.tube([0.036, 0.145, 0.108], [0.036, 0.145, 0.121], 0.026, "brass", 10)    # one eye behind a lens
        m.disc([0.036, 0.145, 0.1217], [0, 0, 1], 0.021, "glow_pink", 10)
    with m.of(CHEST), m.whole():    # the collar stands up behind his head like a shell
        u = np.linspace(0.78, 2 * np.pi - 0.78, 13)
        rows = [np.stack([-w * np.sin(u), y + lift * np.clip(-np.cos(u), -0.3, 1), -0.020 + d * np.cos(u)], 1) for y, w, d, lift in ((1.480, 0.122, 0.118, 0.0), (1.570, 0.168, 0.158, 0.035), (1.670, 0.225, 0.205, 0.075), (1.740, 0.262, 0.240, 0.110))]
        m.cloth([r[::-1] for r in rows], "wine", 0, False, far=(0, 1, 3))
        m.cloth([r * [0.975, 1, 0.975] for r in rows[::-1]], "team", 0, False, far=(0, 2, 3))
        with m.baked():
            m.hose(rows[3], 0.010, "brass", 6)
    shoulders(m, "team", 0.94)
    with m.held():    # the staff, and on it the disc
        m.tube([0, -1.10, 0], [0, 0.88, 0], 0.018, "gun_black", 8)
        m.tube([0, -1.115, 0], [0, -1.03, 0], 0.026, "brass", 8)
        m.tube([0, -0.09, 0], [0, 0.09, 0], 0.024, "leather_red", 8)
        m.tube([0, 0.86, -0.035], [0, 0.86, 0.045], 0.050, "brass", 10, bevel=0.010)
        spiral(m, np.array([0, 0.86, 0.060]), 0.330)
    return m


def spiral(m, c, r):
    """Black and white, wound up twice. It turns with the bone of the wheels."""
    with m.of(WHEEL), m.whole():
        t = np.linspace(0, 2 * np.pi, 24, endpoint=False)
        for z, back in ((0.014, False), (-0.014, True)):
            m.disc(c + [0, 0, z], [0, 0, -1 if back else 1], r * 0.97, "bone", 24)
            for arm in range(2):
                a = np.linspace(0, 2 * np.pi * 1.35, 22)
                far = r * 0.95 * (a / a[-1]) ** 0.85
                wide = 0.007 + 0.031 * a / a[-1]
                mirror = -1 if back else 1
                line = np.stack([np.cos(a + arm * np.pi) * far, np.sin(a + arm * np.pi) * far], 1)
                off = np.stack([np.cos(a + arm * np.pi), np.sin(a + arm * np.pi)], 1)
                rows = [np.stack([(line + off * s * wide[:, None])[:, 0], (line + off * s * wide[:, None])[:, 1], np.full(22, z * 1.35)], 1) + c for s in (-1, 1)]
                m.cloth(rows if (mirror > 0) else rows[::-1], "gun_black", 0, False, far=(0, 1), coarse=list(range(0, 22, 3)))
        m.cloth([c + np.stack([k * np.cos(t), k * np.sin(t), np.full(24, z)], 1) for k, z in ((r * 0.96, 0.022), (r * 1.06, 0.022), (r * 1.06, -0.022), (r * 0.96, -0.022))], "team_plate", 0, True, crease=40, far=(0, 1, 2, 3))
        m.ball(c + [0, 0, 0.016], [0.050, 0.050, 0.024], "glow_pink", 10, 5)


MEN = {"conscripts": conscripts, "grenadiers": grenadiers, "sappers": sappers, "cracker": cracker, "volt-trooper": volt_trooper, "stoker": stoker, "mesmer": mesmer}
