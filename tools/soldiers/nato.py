"""The soldiers of NATO: smooth white plates over the cloth of their country, dark glass, blue light, and the colour of the side on
shoulders, helmet and pack."""
import numpy as np

import caps
import carried as gear    # tools/blender has a gear.py of its own, for vehicles
from body import ARMS_L, ARMS_R, CLOAK, SKIRT, TORSO, Man
from kit import Forge
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, CHEST, FORE_L, FORE_R, HEAD, HIPS, ITEM, PACK, UP, WEAPON, Bones, facing, pitch, roll, unit, yaw


def pads(m, material="team_plate", size=1.0, high=0.0, under="armour_dark"):
    """Plates over both shoulders: what one sees of a man from above."""
    b = m.bones
    for side, bone in ((1, ARM_L), (-1, ARM_R)):
        f = np.array([side, 1, 1.0])
        a, d = b.arm * f, b.down * f
        out = unit([side * 0.80, 0.60, 0])
        rows = []
        for along, lift, wide in ((-0.055, 0.082, 0.076), (0.005, 0.103 + high, 0.106), (0.065, 0.106 + high, 0.110), (0.125, 0.092, 0.092)):
            middle = a + d * along * size
            rows.append([middle + out * lift * size * np.cos(u) * (1 if abs(u) < 1.2 else 0.9) + np.array([0, 0, wide * size * np.sin(u)]) for u in np.linspace(-1.35, 1.35, 7)][::side])
        with m.of(bone):
            m.cloth(rows, material, 0, False, crease=70, far=(0, 1, 3), coarse=[0, 2, 4, 6])
            m.cloth([[p + (a - p) * 0.10 for p in row] for row in rows[::-1]], under, 0, False, crease=70, far=(0, 3), coarse=[0, 3, 6])
            with m.baked():
                m.hose([p * 1.0 for p in rows[3]], 0.006, under, 6)
                m.hose([rows[1][k] + out * 0.001 for k in range(7)], 0.004, "gap", 6)


def vest(m, plate="armour", cloth="webbing", radio=True, pouches=3):
    """Plates before chest and back, with bags below."""
    up = np.array([0, m.bones.stilts, 0])
    with m.of(TORSO):
        m.skin([up + [0, 1.10, 0], up + [0, 1.17, 0.001], up + [0, 1.30, -0.001], up + [0, 1.40, -0.008]], [(0.176, 0.136), (0.180, 0.140), (0.201, 0.150), (0.196, 0.142)], cloth, 14, 2.7, far=(0, 2, 3))
    with m.of(CHEST):
        m.plate(up + [0, 1.330, 0.150], [0.142, 0.115, 0.050], plate, (0, 0.10, 1), 3.2)
        m.plate(up + [0, 1.330, -0.150], [0.145, 0.135, 0.044], plate, (0, 0.05, -1), 3.2)
        with m.baked():
            m.hose([up + [x, 1.300 + 0.35 * abs(x), 0.181 - 1.0 * x * x] for x in np.linspace(-0.11, 0.11, 7)], 0.005, "gap", 6)
            m.hose([up + [0, 1.302, 0.182], up + [0, 1.42, 0.170]], 0.005, "gap", 6)
        if radio:
            m.box(up + [0.088, 1.395, 0.176], [0.052, 0.078, 0.032], "gun_black", bottom=True, bevel=0.008)
            m.disc(up + [0.088, 1.405, 0.1925], [0, 0, 1], 0.012, "glow_blue", 6)
    m.straps(cloth, x=0.104)
    with m.of(TORSO):
        for x in np.linspace(-0.098, 0.098, pouches) if pouches else ():
            m.bag(up + [x, 1.130, 0.158 - 1.3 * x * x], (0.080, 0.122, 0.054), cloth, yaw(x * 2.4))


def helmet_new(m, shell="armour", mark="team_plate", glass="visor", ears=True, lamp=True, wide=0.140):
    """A smooth white helmet with ears, a lamp, and a stripe of the side from front to back."""
    b = m.bones
    with m.of(HEAD), m.turned(b.neck, np.eye(3)):
        m.helmet(shell, wide, 0.160, 0.312, 0.190, 0.098, 0.112, flat=0.66, back_out=0.05)
        m.band(mark, 0.036, 0.325, 0.172, flat=0.66, low=0.150)
        if ears:
            for side in (-1, 1):
                with m.same("ear"):
                    m.tube([side * 0.088, 0.140, -0.010], [side * 0.146, 0.140, -0.010], 0.047, "armour_dark", 10, bevel=0.012)
                with m.baked():
                    m.tube([side * 0.140, 0.140, -0.010], [side * 0.150, 0.140, -0.010], 0.024, "armour", 12)
            m.hose([[0.130, 0.120, 0.020], [0.112, 0.070, 0.085], [0.050, 0.055, 0.130]], 0.008, "gun_black", 5)
        if lamp:
            m.box([-0.120, 0.232, 0.060], [0.036, 0.040, 0.085], "gun_black", bottom=True, bevel=0.008)
            m.disc([-0.120, 0.232, 0.1035], [0, 0, 1], 0.015, "glow_white", 8)
        if glass:
            m.goggles(glass, y=0.150, high=0.036)


def basics(m, bags=-1, forearm="armour", knee="armour", shin="armour", glove="glove", pouches=3, helmet=True, face=True):
    m.trousers("coat", "boots", knee=knee, shin=shin, bags=bags)
    m.torso("coat")
    m.sleeves("coat", glove, forearm=forearm, elbow="armour_dark" if forearm else None)
    vest(m, pouches=pouches)
    m.belt()
    if face:
        m.face()
    if helmet:
        helmet_new(m)
    pads(m)


def head_of(m):
    """What is made inside sits on his head, measured from his neck."""
    return m.turned(m.bones.neck, np.eye(3))


def fighters(m):
    """Three men of NATO, no two alike: their faces, what they wear on them, and their sleeves. From far away they are one."""
    m.heads({6: "lean", 2: "broad", 3: "old"})
    with m.of(HEAD), head_of(m), m.only(0, 1):
        with m.just(6):    # the leader: clean, his glasses pushed up on the helmet
            m.goggles("visor", y=0.238, high=0.026, frame="armour_dark", strap="gun_black")
        with m.just(2):    # the one with the heavy bag: a beard and dark glasses, and the net with leaves
            m.beard("hair")
            m.goggles("visor", y=0.150, high=0.030)
        with m.just(caps.HELMET_OF_NATO):
            m.leaves("leaf", 11, 5, 0.144, 0.166, 0.318)
        with m.just(3):    # the one who looks after the others: a cloth before his mouth
            m.mask("scarf")
            m.goggles("visor_amber", y=0.150, high=0.030)
        with m.just(7):
            m.spectacles()


def riflemen():
    """Three who fight together: the leader with his radio, one with a machine gun's belt pack, one with a bag for the wounded."""
    m = Man(91)
    m.trousers("coat", "boots", knee="armour", shin="armour", bags=-1, folds=0.019)
    m.torso("coat", folds=0.018)
    with m.only(2, 3):
        m.sleeves("coat", "glove", forearm="armour", elbow="armour_dark")
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "glove", forearm="armour", elbow="armour_dark", folds=0.017)
        with m.just(2):    # his sleeves are rolled up
            m.sleeves("coat", "glove", bare=0.86, folds=0.017, elbow="armour_dark")
    vest(m, pouches=3)
    m.belt()
    with m.only(2, 3):
        helmet_new(m, glass=None)
    with m.only(0, 1):
        for who in (5, caps.HELMET_OF_NATO):
            with m.just(who):
                helmet_new(m, glass=None)
    caps.of_nato(m)
    fighters(m)
    pads(m)
    gear.pack(m, (0.31, 0.36, 0.145), "armour_grey", (0, 1.30, -0.245), roll_of="team", pockets=True)
    b = m.bones
    with m.just(6):
        gear.aerial(m, (0.13, 1.46, -0.27), 0.62, flag="glow_blue")
        with m.of(PACK):
            m.box([0.0, 1.33, -0.350], [0.20, 0.24, 0.070], "gun_black", bottom=True, bevel=0.016)
        with m.of(CHEST), m.only(0, 1):    # the map on his chest, and the cord of his radio
            m.bag([-0.092, 1.215, 0.196], (0.100, 0.130, 0.022), "canvas", yaw(-0.22))
            m.hose([[0.10, 1.42, 0.17], [0.15, 1.47, 0.09], [0.14, 1.50, -0.05], [0.09, 1.44, -0.20]], 0.007, "gun_black", 5)
    with m.just(2):
        with m.of(PACK):
            m.box([-0.215, 1.235, -0.22], [0.115, 0.23, 0.16], "gunmetal", bottom=True, bevel=0.018)
            m.tube([0.185, 1.02, -0.300], [0.215, 1.66, -0.255], 0.020, "gun_black", 7)    # another barrel
        with m.of(CHEST), m.only(0, 1):    # a belt of cartridges from the shoulder to the hip
            for t in np.linspace(0, 1, 15):
                x, y = 0.150 - 0.290 * t, 1.430 - 0.330 * t
                m.tube([x - 0.016, y - 0.018, 0.186 - 1.2 * x * x + 0.012 * np.sin(np.pi * t)], [x + 0.020, y + 0.024, 0.186 - 1.2 * x * x + 0.012 * np.sin(np.pi * t)], 0.0105, "brass", 5)
    with m.just(3):
        with m.of(PACK):
            m.box([0, 1.29, -0.350], [0.24, 0.20, 0.080], "armour", bottom=True, bevel=0.022)
            m.box([0, 1.29, -0.392], [0.030, 0.100, 0.006], "glow_blue")
        with m.of(HIPS), m.only(0, 1):
            m.bag([-0.205, 0.955, -0.02], (0.150, 0.170, 0.085), "armour", yaw(-np.pi / 2))
        with m.of(TORSO), m.only(0, 1):
            m.skin([[0, 1.480, -0.018], [0, 1.525, -0.012], [0, 1.562, -0.008]], [(0.118, 0.108), (0.122, 0.116), (0.096, 0.098)], "scarf", 12, folds=0.014)
    gear.rifle_new(m)
    return m


def missile_team():
    """A guided missile in a fat white tube on the shoulder, and the next ones on the back."""
    m = Man(92)
    basics(m, bags=1, pouches=2, helmet=False, face=False)
    helmet_new(m, glass=None)
    m.heads({1: "broad", 2: "lean"})
    with m.of(HEAD), head_of(m), m.only(0, 1):
        with m.just(1):    # he who aims sees with bare eyes, and chews on his beard
            m.beard("hair_fair")
            m.goggles("visor", y=0.238, high=0.026, frame="armour_dark", strap="gun_black")
        with m.just(2):    # he who loads keeps the smoke out
            m.mask("webbing_tan")
            m.leaves("leaf", 9, 8, 0.144, 0.166, 0.318)
    with m.just(2), m.of(HIPS), m.only(0, 1):
        m.bag([-0.205, 0.955, -0.02], (0.150, 0.170, 0.085), "canvas", yaw(-np.pi / 2))
    with m.just(1), m.of(TORSO), m.only(0, 1):
        m.skin([[0, 1.480, -0.018], [0, 1.525, -0.012], [0, 1.562, -0.008]], [(0.118, 0.108), (0.122, 0.116), (0.096, 0.098)], "scarf", 12, folds=0.014)
    with m.of(PACK):
        m.box([0, 1.27, -0.215], [0.28, 0.36, 0.10], "armour_dark", bottom=True, bevel=0.022)
        for x, high in ((0.095, 0.0), (-0.055, -0.05)):
            foot, top = np.array([x, 0.96 + high, -0.325]), np.array([x, 1.66 + high, -0.325])
            m.tube(foot, top, 0.066, "armour", 10, bevel=0.012)
            for t in (0.03, 0.80):
                m.tube(foot + (top - foot) * t, foot + (top - foot) * (t + 0.15), 0.077, "team_plate" if t > 0.5 else "armour_dark", 10, bevel=0.008)
        m.box([0.02, 1.24, -0.325], [0.33, 0.055, 0.17], "webbing", bottom=True, bevel=0.010)
    with m.just(2):
        with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # glasses to see far, pushed up on the helmet
            for x in (-0.036, 0.036):
                m.tube([x, 0.262, 0.125], [x, 0.280, 0.225], 0.030, "gun_black", 8, bevel=0.006)
                m.disc([x, 0.2805, 0.2265], [0, 0.18, 1], 0.024, "glow_blue", 8)
    gear.missile_tube(m)
    return m


def engineers():
    """Work clothes with bright bands, a helmet of a building site in the colour of the side, a mask against the light, and tools everywhere."""
    m = Man(93)
    m.trousers("coat", "boots_brown", wide=1.10, knee="gun_black", folds=0.016, bags=1)
    m.torso("coat", 1.03)
    with m.only(2, 3):
        m.sleeves("coat", "glove_brown", wide=1.06, cuff="canvas", shoulder=0.92)
    with m.only(0, 1):
        with m.just(1):
            m.sleeves("coat", "glove_brown", wide=1.06, cuff="canvas", folds=0.017, shoulder=0.92)
        with m.just(2):    # it is hot beside the flame
            m.sleeves("coat", "glove_brown", wide=1.06, bare=0.86, folds=0.017, shoulder=0.92)
    # The vest in the colour of the side, with two bright bands around it.
    with m.of(TORSO):
        m.skin([[0, 1.075, 0], [0, 1.17, 0.001], [0, 1.30, -0.001], [0, 1.41, -0.008], [0, 1.47, -0.015]], [(0.180, 0.140), (0.184, 0.143), (0.206, 0.153), (0.203, 0.146), (0.150, 0.105)], "team", 16, 2.7, folds=0.006, far=(0, 2, 3, 4))
        for y, w, d in ((1.145, 0.1875, 0.1465), (1.300, 0.2095, 0.1565)):
            m.skin([[0, y - 0.020, 0], [0, y + 0.020, 0]], [(w, d), (w + 0.003, d + 0.001)], "glow_white", 16, 2.7, far=(0, 1))
    m.straps("armour", x=0.100, deep=1.09)
    m.belt("leather", 1.04, buckle="steel", high=0.034)
    with m.of(TORSO):
        for side in (-1, 1):
            m.bag([side * 0.195, 0.965, 0.03], (0.062, 0.15, 0.13), "leather", yaw(np.pi / 2 * side))
        with m.of(HIPS):
            m.tube([-0.215, 0.90, -0.045], [-0.215, 1.10, -0.055], 0.014, "steel", 6)    # a spanner and a hammer
            m.box([-0.215, 1.115, -0.057], [0.022, 0.048, 0.062], "steel", bottom=True, bevel=0.006)
            m.tube([0.215, 0.86, -0.060], [0.215, 1.06, -0.060], 0.013, "timber_pale", 6)
            m.box([0.215, 1.07, -0.060], [0.036, 0.044, 0.130], "gunmetal", bottom=True, bevel=0.008)
    m.face()
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.helmet("safety", 0.140, 0.162, 0.318, 0.198, 0.165, 0.176, brim=0.036, flat=0.62, rim="safety")
        m.around([[0, 0.262, 0.135], [0, 0.318, 0.070], [0, 0.330, 0.0], [0, 0.318, -0.080], [0, 0.262, -0.140]], [(0.024, 0.008), (0.034, 0.012), (0.036, 0.014), (0.034, 0.012), (0.024, 0.008)], "team_plate", 6, toward=UP, far=(0, 2, 4))
        with m.only(0, 1):
            with m.just(1):
                m.beard("hair_grey", 0.02)
            with m.just(2):
                m.moustache("hair_black")
        with m.just(1):    # the mask, pushed up
            m.plate([0, 0.300, 0.165], [0.098, 0.105, 0.070], "gun_black", (0, 0.72, 1), 3.0)
            m.box([0, 0.330, 0.205], [0.110, 0.050, 0.016], "visor_amber", bevel=0.004)
        with m.just(2):
            m.goggles("visor_amber", y=0.205, high=0.026)
            for side in (-1, 1):
                m.tube([side * 0.090, 0.140, -0.006], [side * 0.142, 0.140, -0.006], 0.044, "gun_black", 8, bevel=0.012)
    pads(m, "armour", 0.96)
    # On the back two bottles of gas, and an arm that holds a lamp.
    with m.of(PACK):
        m.box([0, 1.26, -0.205], [0.30, 0.34, 0.075], "armour_dark", bottom=True, bevel=0.018)
        for x, paint in ((-0.080, "warhead"), (0.080, "armour")):
            m.tube([x, 1.03, -0.300], [x, 1.43, -0.300], 0.070, paint, 10, bevel=0.022)
            m.tube([x, 1.43, -0.300], [x, 1.49, -0.300], 0.026, "brass", 6)
            m.tube([x, 1.17, -0.300], [x, 1.21, -0.300], 0.075, "gun_black", 10)
        m.hose([[0.120, 1.40, -0.235], [0.170, 1.62, -0.260], [0.215, 1.86, -0.190], [0.190, 1.985, -0.020]], 0.019, "gunmetal", 6)
        m.tube([0.186, 1.990, -0.045], [0.178, 1.965, 0.065], 0.046, "gun_black", 8, bevel=0.010)
        m.disc([0.1775, 1.964, 0.0665], [-0.08, -0.22, 1], 0.040, "glow_white", 8)
    with m.held():    # the burner
        m.tube([0, 0.0, -0.085], [0, 0.0, 0.085], 0.021, "gun_black", 8, bevel=0.005)
        m.tube([0, 0.0, 0.08], [0, 0.030, 0.24], 0.014, "brass", 6)
        m.tube([0, 0.030, 0.235], [0, 0.070, 0.305], 0.020, "copper", 8, bevel=0.004)
        m.ball([0, 0.082, 0.325], [0.014, 0.014, 0.026], "glow_blue", 6, 4)
        m.hose([[0, 0, -0.085], [0, -0.05, -0.16], [0.02, -0.16, -0.17]], 0.010, "warhead", 5)
    with m.held(ITEM):    # the case hangs under its handle
        m.box([0, -0.205, 0.0], [0.150, 0.230, 0.400], "team_plate", bottom=True, bevel=0.022)
        m.box([0, -0.110, 0.0], [0.158, 0.030, 0.408], "gun_black", bottom=True, bevel=0.006)
        for z in (-0.135, 0.135):
            m.box([0.0, -0.105, z], [0.166, 0.060, 0.034], "steel", bottom=True, bevel=0.006)
            m.tube([0, -0.095, z * 0.55], [0, 0.0, z * 0.50], 0.011, "gunmetal", 5)
        m.tube([0, 0, -0.080], [0, 0, 0.080], 0.017, "gun_black", 6)
    return m


def hacker():
    """An open computer before the chest that lights the face, a set over the ears, and a pack with a dish."""
    m = Man(94)
    m.trousers("coat", "boots", wide=1.05, bags=True, folds=0.016)
    m.torso("coat", 1.02, folds=0.016)
    m.sleeves("coat", "glove", wide=1.05)
    m.belt()
    with m.of(TORSO):    # a hood that lies on the shoulders, and a jacket that is open
        m.skin([[0, 1.455, -0.030], [0, 1.505, -0.035], [0, 1.545, -0.040], [0, 1.530, -0.045]], [(0.150, 0.125), (0.160, 0.140), (0.130, 0.125), (0.100, 0.100)], "coat_dark", 12, folds=0.012, far=(0, 1, 3))
    with m.of(CHEST):
        m.plate([0, 1.330, 0.146], [0.118, 0.100, 0.036], "armour", (0, 0.1, 1), 3.2)
        m.disc([0.062, 1.362, 0.1665], [0, 0.1, 1], 0.013, "glow_blue", 8)
    m.straps("webbing")
    m.face(hair="hair_black")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.cloth([[[x, 0.140 + 0.158 * np.cos(a), -0.012 + 0.0], [x * 0.0 + 0.118 * np.sin(a) + 0 * x, 0.140 + 0.158 * np.cos(a), 0]] for a in (0, 1) for x in (0,)] if False else [[[0.112 * np.sin(a), 0.145 + 0.158 * np.cos(a), z] for a in np.linspace(-1.45, 1.45, 9)] for z in (-0.040, 0.020)], "team_plate", 0, False, far=(0, 1))
        for side in (-1, 1):
            m.tube([side * 0.088, 0.142, -0.008], [side * 0.142, 0.142, -0.008], 0.054, "armour", 10, bevel=0.014)
            m.disc([side * 0.1425, 0.142, -0.008], [side, 0, 0], 0.030, "glow_blue", 8)
        m.hose([[0.125, 0.115, 0.020], [0.110, 0.070, 0.085], [0.045, 0.060, 0.130]], 0.008, "gun_black", 5)
        m.goggles("visor", y=0.148, high=0.024)
    pads(m, size=0.94)
    with m.of(PACK):
        m.box([0, 1.290, -0.235], [0.330, 0.420, 0.160], "armour", bottom=True, bevel=0.036)
        m.box([0, 1.200, -0.325], [0.230, 0.200, 0.040], "gun_black", bottom=True, bevel=0.010)
        for k in range(3):
            m.box([-0.065 + 0.065 * k, 1.235, -0.347], [0.036, 0.016, 0.006], "glow_blue")
            m.box([-0.065 + 0.065 * k, 1.190, -0.347], [0.036, 0.016, 0.006], "glow_green")
        m.box([0, 1.415, -0.322], [0.240, 0.070, 0.030], "team_plate", bottom=True, bevel=0.010)
        # The dish looks up, ahead and a little aside.
        m.tube([-0.090, 1.49, -0.255], [-0.090, 1.800, -0.255], 0.020, "gunmetal", 6)
        r = facing([-0.25, 0.75, 0.62])
        t = np.linspace(0, 2 * np.pi, 14, endpoint=False)
        ring = lambda w, z: np.array([-0.090, 1.830, -0.250]) + np.stack([w * np.cos(t), w * np.sin(t), np.full(14, z)], 1) @ r.T
        with m.whole():
            m.cloth([ring(0.235, 0.085), ring(0.150, 0.022), ring(0.030, 0.0)], "armour", 0, True, far=(0, 1, 2), inside=True)
            m.cloth([ring(0.030, -0.010), ring(0.155, 0.014), ring(0.240, 0.080), ring(0.235, 0.085)], "team_plate", 0, True, far=(0, 1, 2, 3))
        middle = np.array([-0.090, 1.830, -0.250])
        m.tube(middle, middle + r @ [0, 0, 0.150], 0.011, "gunmetal", 5)
        m.ball(middle + r @ [0, 0, 0.160], 0.026, "glow_blue", 6, 5)
    gear.aerial(m, (0.140, 1.50, -0.26), 0.55, flag="glow_blue")
    with m.held(ITEM):    # y is up, he stands behind it, at z < 0
        m.box([0, 0.0, 0.0], [0.400, 0.036, 0.250], "armour_dark", bottom=True, bevel=0.012)
        m.box([0, 0.0205, -0.010], [0.350, 0.005, 0.180], "gun_black")
        r = pitch(0.42)
        back = np.array([0, 0.016, 0.125])
        with m.turned(back, r):
            m.box([0, 0.150, 0.008], [0.400, 0.290, 0.020], "armour", bottom=True, bevel=0.008)
            m.box([0, 0.152, -0.0045], [0.362, 0.245, 0.006], "glow_blue")
            m.box([0, 0.155, 0.0195], [0.120, 0.120, 0.006], "team_plate")
        with m.baked():
            for i in range(9):
                for k in range(3):
                    m.box([-0.148 + 0.037 * i, 0.0235, -0.075 + 0.045 * k], [0.026, 0.006, 0.030], "armour_grey")
        for side in (-1, 1):    # the belt that carries it
            m.tube([side * 0.195, 0.01, -0.09], [side * 0.150, 0.36, -0.215], 0.009, "webbing", 4)
    return m


def longshot():
    """A sniper who looks like a bush, with a rifle that is longer than he is tall."""
    m = Man(95)
    m.trousers("coat", "boots", folds=0.017, wide=1.05)
    m.torso("coat", 1.02)
    m.sleeves("webbing_green", "glove", wide=1.05)    # nothing pale on somebody who hides
    m.belt()
    m.face(mask="cloth")
    rng = np.random.default_rng(3)

    def leaves(rows, count, long, paint, bone):
        """Strips and leaves that hang from a skin."""
        rows = np.asarray(rows, float)
        with m.whole():
            for k in range(count):
                j, i = (k * 0.618 % 1) * (len(rows) - 1), (k * 0.7549 % 1) * (rows.shape[1] - 1)
                a, b, s, t = int(j), int(i), j % 1, i % 1
                p = (rows[a, b] * (1 - t) + rows[a, b + 1] * t) * (1 - s) + (rows[a + 1, b] * (1 - t) + rows[a + 1, b + 1] * t) * s
                middle = rows[a].mean(0) * [1, 0, 1] + p * [0, 1, 0]
                out = unit(p - middle + [0, 0.02, 0])
                side = unit(np.cross(out, UP) + rng.normal(0, 0.25, 3))
                l = long * rng.uniform(0.7, 1.25)
                drop = unit(out * rng.uniform(0.5, 1.0) + [0, -0.75, 0] + rng.normal(0, 0.18, 3))
                w = l * 0.24
                leaf = np.array([p - side * w * 0.5, p + drop * l * 0.55 + out * 0.012 - side * w, p + drop * l, p + drop * l * 0.55 + out * 0.012 + side * w, p + side * w * 0.5])
                Forge.face(m, leaf[::-1], paint[k % len(paint)])
                Forge.face(m, leaf - out * 0.012, paint[(k + 1) % len(paint)])
    u = np.linspace(0.62, 2 * np.pi - 0.62, 13)
    row = lambda y, w, d, z: np.stack([-w * np.sin(u), np.full(13, y), z + d * np.cos(u)], 1)
    cape = [row(0.55, 0.330, 0.330, -0.05), row(0.85, 0.300, 0.290, -0.04), row(1.15, 0.285, 0.250, -0.03), row(1.38, 0.268, 0.200, -0.02), row(1.50, 0.170, 0.150, -0.02), row(1.56, 0.110, 0.115, -0.015)]
    with m.of(CLOAK):
        m.cloth([r[::-1] for r in cape], "leaf", 0.022, False, far=(0, 2, 3, 5), long=1)
        m.cloth([r * [0.94, 1, 0.94] for r in cape[::-1]], "webbing_green", 0, False, far=(0, 3, 5))
        leaves(cape, 95, 0.17, ("leaf", "leaf_dry", "leaf"), CLOAK)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        hood = m.helmet("leaf", 0.138, 0.160, 0.318, 0.200, 0.020, 0.040, flat=0.62)
        leaves(np.concatenate([hood[:5], hood[:5, :1]], 1), 34, 0.13, ("leaf", "leaf_dry"), HEAD)
        m.cloth([[[0.150 * np.sin(a), 0.232 + h, -0.008 + 0.172 * np.cos(a)] for a in np.linspace(0, 2 * np.pi, 13)[:-1]] for h in (-0.018, 0.022)], "team", 0.004, True, far=(0, 1))
        m.goggles("visor", y=0.150, high=0.022)
    with m.of(CHEST):    # a broad scarf of the side, or nobody would find him from above
        t = np.linspace(0, 2 * np.pi, 13)[:-1]
        m.cloth([np.stack([w * np.cos(t), y + 0.05 * np.sin(t) * -1, -0.018 + d * np.sin(t)], 1) for y, w, d in ((1.430, 0.235, 0.175), (1.500, 0.215, 0.165), (1.555, 0.140, 0.130))], "team", 0.012, True, far=(0, 1, 2))
    gear.long_rifle(m, wrap="leaf_dry")
    return m


def sky_trooper():
    """Two fat engines with short wings on his back."""
    m = Man(96)
    basics(m, bags=None, pouches=2)
    with m.of(PACK):
        m.box([0, 1.280, -0.215], [0.300, 0.420, 0.130], "armour_dark", bottom=True, bevel=0.024)
        for side in (-1, 1):
            f = np.array([side, 1, 1.0])
            x, z = 0.175 * side, -0.350
            profile = [(0.030, 1.780), (0.082, 1.690), (0.120, 1.560), (0.128, 1.380), (0.118, 1.080), (0.094, 0.985)]
            m.lathe([x, 0, z], [(0.094, 0.985), (0.118, 1.080), (0.128, 1.380), (0.120, 1.560), (0.082, 1.690), (0.030, 1.780)], ["armour_grey", "armour", "armour", "team_plate", "team_plate"], 14)
            m.lathe([x, 0, z], [(0.112, 0.830), (0.080, 0.930), (0.090, 0.990)], "gunmetal", 12)
            m.lathe([x, 0.845, z], [(0.100, 0.0), (0.010, 0.012)], "glow_blue", 10)
            m.disc([x, 0.850, z], [0, -1, 0], 0.092, "glow_blue", 10)
            # A wing with the colour of the side at its tip.
            wing = lambda a, b, y0, y1, zz0, zz1: [[a, y0, z + zz0], [a, y0, z - zz0], [b, y1, z - zz1], [b, y1, z + zz1]]
            for a, b, y0, y1, w0, w1, paint in ((0.270, 0.430, 1.420, 1.455, 0.115, 0.095, "armour"), (0.430, 0.590, 1.455, 1.500, 0.095, 0.060, "team_plate")):
                top = np.array(wing(a, b, y0, y1, w0, w1)) * f
                low = top - [0, 0.036, 0]
                ring = [top, low[::-1]]
                faces = [top[::-side] if side > 0 else top, low if side > 0 else low[::-1]]
                faces += [[top[k], top[(k + 1) % 4], low[(k + 1) % 4], low[k]][::-side] for k in range(4)]
                m.solid(faces, paint, bevel=0.007)
            m.box([0.125 * side, 1.40, -0.275], [0.120, 0.060, 0.070], "gunmetal", bottom=True, bevel=0.010)
    gear.rifle_new(m, long=0.92)
    return m


def cape(m, outer, inner, rows=None, open=0.95, waves=0.05, edge=None):
    """A cape from the shoulders to the calves."""
    rows = rows or [(0.30, 0.420, 0.300, -0.13), (0.62, 0.375, 0.265, -0.11), (0.95, 0.325, 0.230, -0.085), (1.22, 0.285, 0.205, -0.055), (1.40, 0.255, 0.165, -0.030), (1.490, 0.175, 0.125, -0.020), (1.545, 0.115, 0.115, -0.015)]
    grid = []
    for k, (y, w, d, z) in enumerate(rows):
        t = k / (len(rows) - 1)
        u = np.linspace(open * (1 - 0.35 * t), 2 * np.pi - open * (1 - 0.35 * t), 17)
        r = 1 + waves * (1 - t) * np.sin(u * 8)
        grid.append(np.stack([-w * r * np.sin(u), np.full(17, y), z + d * r * np.cos(u)], 1))
    with m.of(CLOAK), m.whole():
        m.cloth([g[::-1] for g in grid], outer, 0.012, False, crease=80, far=(0, 2, 4, 5, 6) if len(rows) == 7 else None, long=1)
        m.cloth([g * [0.965, 1, 0.965] + [0, 0.003, 0.004] for g in grid[::-1]], inner, 0, False, crease=80, far=(0, 2, len(rows) - 1))
        if edge:
            with m.baked():
                m.hose([p + [0, 0.006, 0] for p in grid[0]], 0.012, edge, 6)
    return grid


def illusionist():
    """A magician of the stage: a tall hat, a wide cape with a bright lining, and a staff with three lights."""
    m = Man(97)
    m.trousers("black_cloth", "boots_black", wide=0.92, tucked=0.13, folds=0.010)
    m.torso("black_cloth", 0.92, 0.93, folds=0.006)
    m.sleeves("black_cloth", "cream", wide=0.95, cuff="cream")
    with m.of(TORSO):    # a white shirt, a waistcoat in the colour of the side
        m.skin([[0, 0.985, 0.004], [0, 1.08, 0.006], [0, 1.22, 0.008], [0, 1.36, 0.002]], [(0.166, 0.132), (0.160, 0.128), (0.182, 0.140), (0.186, 0.138)], "team", 14, 2.5, 0.004, far=(0, 2, 3))
        m.solid([[[-0.050, 1.478, 0.092], [0, 1.255, 0.158], [0.050, 1.478, 0.092]]], "cream")
        for side in (-1, 1):
            m.around([[0.0, 1.475, 0.102], [side * 0.030, 1.478, 0.112], [side * 0.052, 1.478, 0.104]], [0.008, 0.020, 0.024], "wine", 6, toward=UP)
        with m.baked():
            for y in (1.06, 1.12, 1.18, 1.24):
                m.ball([0, y, 0.138 + (y - 1.06) * 0.08], [0.010, 0.010, 0.006], "brass", 8, 5)
    m.face(hair="hair_black")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        with m.baked():    # a fine moustache
            m.hose([[-0.046, 0.090, 0.094], [-0.022, 0.081, 0.112], [0, 0.085, 0.117], [0.022, 0.081, 0.112], [0.046, 0.090, 0.094]], 0.006, "hair_black", 6)
        m.box([0, 0.150, 0.102], [0.150, 0.046, 0.030], "armour", bottom=True, bevel=0.012)    # a white half mask
        for side in (-1, 1):
            m.disc([side * 0.036, 0.150, 0.1175], [0, 0, 1], 0.017, "glow_blue", 8)
        tilt = pitch(-0.10) @ roll(0.07)
        with m.turned([0, 0.205, -0.004], tilt):
            m.lathe([0, 0, 0], [(0.235, 0.012), (0.232, 0.0), (0.108, 0.004), (0.108, 0.030)][::1], "black_cloth", 18)
            m.lathe([0, 0, 0], [(0.232, -0.003), (0.236, 0.014), (0.112, 0.020)], "black_cloth", 18)
            m.lathe([0, 0.018, 0], [(0.116, 0.0), (0.116, 0.078)], "team", 16)
            m.lathe([0, 0.096, 0], [(0.114, 0.0), (0.116, 0.110), (0.132, 0.225)], "black_cloth", 16, cap="black_cloth")
    cape(m, "black_cloth", "team", edge="brass")
    # A second, short one in the colour of the side: that is what one sees from above.
    cape(m, "team", "black_cloth", [(1.13, 0.330, 0.250, -0.065), (1.27, 0.305, 0.226, -0.050), (1.40, 0.272, 0.182, -0.032), (1.500, 0.182, 0.134, -0.022), (1.552, 0.122, 0.122, -0.015)], open=0.80, waves=0.03, edge="brass")
    with m.of(CHEST):
        m.tube([-0.120, 1.475, 0.090], [0.120, 1.475, 0.090], 0.013, "brass", 6)
        for side in (-1, 1):
            m.ball([side * 0.120, 1.475, 0.090], 0.027, "brass", 8, 5)
    # A high collar.
    with m.of(CHEST), m.whole():
        u = np.linspace(0.85, 2 * np.pi - 0.85, 13)
        rows = [np.stack([-w * np.sin(u), y + 0.045 * k * (1 - np.cos(u)) * 0.5, -0.018 + d * np.cos(u)], 1) for k, (y, w, d) in enumerate(((1.485, 0.125, 0.120), (1.560, 0.160, 0.150), (1.630, 0.200, 0.185)))]
        m.cloth([r[::-1] for r in rows], "black_cloth", 0, False, far=(0, 2))
        m.cloth([r * [0.97, 1, 0.97] for r in rows[::-1]], "team", 0, False, far=(0, 2))
    staff_of_lights(m)
    return m


def staff_of_lights(m):
    with m.held():
        m.tube([0, -1.10, 0], [0, 0.78, 0], 0.017, "gun_black", 8)
        m.tube([0, -1.115, 0], [0, -1.03, 0], 0.024, "brass", 8)
        m.tube([0, -0.09, 0], [0, 0.09, 0], 0.023, "leather_dark", 8)
        m.lathe([0, 0.70, 0], [(0.022, 0.0), (0.045, 0.05), (0.030, 0.10), (0.050, 0.16)], "brass", 10)
        for k in range(3):
            a = k * 2 * np.pi / 3
            d = np.array([np.sin(a), 0, np.cos(a)])
            m.hose([[0, 0.84, 0], d * 0.100 + [0, 0.88, 0], d * 0.130 + [0, 0.98, 0]], 0.013, "brass", 5)
            c = d * 0.130 + [0, 1.045, 0]
            m.tube(c - d * 0.030, c + d * 0.045, 0.066, "brass", 10, bevel=0.010)
            m.disc(c + d * 0.0465, d, 0.054, "glow_blue", 10)
        m.ball([0, 1.045, 0], 0.058, "glow_white", 8, 6)


LINING = ("sewn_sand", "sewn_blue", "sewn_red", "sewn_green", "sewn_grey", "sewn_brown", "sewn_blue", "sewn_sand", "sewn_red", "sewn_green", "olive")


def patches(m, grid, start=0, wide=2):
    """The lining of the coat: pieces of the uniforms of many armies, sewn together. grid: rows of points, seen from the side where the pieces are."""
    grid = np.asarray(grid, float)
    n = start
    for k in range(len(grid) - 1):
        shift = k % wide
        cuts = sorted({0, *range(shift, grid.shape[1], wide), grid.shape[1] - 1})
        for a, b in zip(cuts[:-1], cuts[1:]):
            with m.whole():
                m.cloth([row[a:b + 1] for row in grid[k:k + 2]], LINING[n % len(LINING)], 0, False, crease=80, coarse=[0, b - a])
            with m.baked():    # thread
                m.hose([grid[k][a], grid[k + 1][a]], 0.0035, "bone", 4)
                if k:
                    m.hose(list(grid[k][a:b + 1]), 0.0035, "bone", 4)
            n += 5


def understudy():
    """An actor who never got the great part: a hat with a broad brim, worn at a slant, a long open coat lined with the uniforms of many armies, and a make-up case with a mirror and lamps."""
    m = Man(98)
    m.trousers("slate", "boots_black", wide=0.90, tucked=0.15, folds=0.010)
    m.torso("cream", 0.94, 0.98, 0.008)
    m.sleeves("plum", "cream", wide=1.02, cuff="armour", folds=0.012)
    with m.of(TORSO):    # a grey waistcoat with white buttons
        m.skin([[0, 0.965, 0.004], [0, 1.08, 0.006], [0, 1.22, 0.008], [0, 1.35, 0.002]], [(0.168, 0.130), (0.158, 0.127), (0.178, 0.139), (0.186, 0.138)], "armour_grey", 14, 2.5, 0.004, far=(0, 2, 3))
        with m.baked():
            for y in (1.04, 1.10, 1.16, 1.22):
                m.ball([0, y, 0.136 + (y - 1.04) * 0.08], [0.011, 0.011, 0.006], "armour", 8, 5)
    # The coat: its upper part is open to the belt, and the lapels are folded back.
    side_of = lambda r: r * [-1, 1, 1]
    upper = [(1.00, 0.180, 0.140, 0.0, 0.42), (1.10, 0.186, 0.146, 0.0, 0.40), (1.25, 0.208, 0.160, 0.0, 0.46), (1.38, 0.216, 0.158, -0.006, 0.52), (1.455, 0.186, 0.132, -0.014, 0.56), (1.505, 0.122, 0.104, -0.018, 0.60)]
    ring = lambda y, w, d, z, a, b, n, r=1.0: np.stack([-w * r * np.sin(np.linspace(a, b, n)), np.full(n, y), z + d * r * np.cos(np.linspace(a, b, n))], 1)
    with m.of(TORSO):
        with m.whole():
            m.cloth([ring(y, w, d, z, g, 2 * np.pi - g, 15)[::-1] for y, w, d, z, g in upper], "plum", 0.008, False, crease=80, far=(0, 2, 3, 4, 5))
        lapel = [np.stack([r[0], r[1] * [1, 1, 1] + [0, 0, 0.016], r[2] + [0, 0, 0.016]]) for r in [ring(y, w, d, z, g, g + wide, 3, 1.04) for (y, w, d, z, g), wide in zip(upper[1:], (0.10, 0.52, 0.66, 0.50, 0.25))]]
        patches(m, [r[::-1] for r in lapel], 0, 2)
        patches(m, [side_of(r) for r in lapel], 2, 2)
    # The skirts, which swing wide and show the lining in front.
    lower = [(0.235, 0.385, 0.345, -0.045, 0.74), (0.46, 0.325, 0.290, -0.032, 0.66), (0.70, 0.262, 0.226, -0.018, 0.56), (0.89, 0.232, 0.180, -0.006, 0.47), (1.035, 0.197, 0.154, 0.0, 0.42)]
    waves = lambda r, k: r * np.stack([1 + 0.045 * (1 - k / 4) * np.sin(7 * np.arctan2(-r[:, 0], r[:, 2]))] * 3, 1) ** [1, 0, 1]
    grid = [waves(ring(y, w, d, z, g, 2 * np.pi - g, 17), k) for k, (y, w, d, z, g) in enumerate(lower)]
    with m.of(SKIRT):
        with m.whole():
            m.cloth([r[::-1] for r in grid], "plum", 0.010, False, crease=80, far=(0, 1, 3, 4), long=1.0)
        patches(m, [(r * [0.93, 1, 0.93] + [0, 0.004, 0])[::-1] for r in grid[::-1]], 1, 4)
        turned = [waves(ring(y, w, d, z, g, g + wide, 3, 1.085), k) for k, ((y, w, d, z, g), wide) in enumerate(zip(lower, (0.86, 0.72, 0.52, 0.30, 0.12)))]
        for r, edge in zip(turned, grid):
            r[0] = edge[0]
        patches(m, [r[::-1] for r in turned], 3, 2)
        patches(m, [side_of(r) for r in turned], 6, 2)
    # Shoulders and the back in the colour of the side: a short yoke over the coat.
    for side, chain in ((1, ARMS_L), (-1, ARMS_R)):    # caps of cloth, no plates: he is no soldier
        a, e = (p * [side, 1, 1] for p in (m.bones.arm, m.bones.elbow))
        with m.of(chain):
            m.skin([a + (a - e) * 0.20 + [-side * 0.034, 0.010, 0], a + (a - e) * 0.05 + [0, 0.014, 0], a + (e - a) * 0.22 + [0, 0.006, 0], a + (e - a) * 0.56], [(0.072, 0.080), (0.104, 0.102), (0.103, 0.100), (0.112, 0.110)], "team", 12, 2.1, folds=0.006, ends=True, far=(0, 1, 2, 3))
            with m.baked():
                m.skin([a + (e - a) * 0.52, a + (e - a) * 0.57], [0.113, 0.115], "armour", 12)
    with m.of(CHEST), m.whole():
        yoke = [ring(y, w, d, z, 1.75, 2 * np.pi - 1.75, 9, 1.06) for y, w, d, z in ((1.17, 0.196, 0.158, -0.004), (1.30, 0.210, 0.166, -0.006), (1.41, 0.212, 0.156, -0.010), (1.500, 0.140, 0.118, -0.018))]
        m.cloth([r[::-1] for r in yoke], "team", 0.005, False, crease=80, far=(0, 2, 3))
        with m.baked():
            m.hose([p for p in yoke[0]], 0.007, "armour", 6)
    # A scarf with a long end that flies behind him.
    with m.of(CHEST):
        m.skin([[0, 1.468, -0.016], [0, 1.510, -0.008], [0, 1.560, -0.006], [0, 1.585, -0.008]], [(0.118, 0.112), (0.126, 0.128), (0.116, 0.122), (0.092, 0.096)], "team", 12, folds=0.012, far=(0, 1, 3))
        m.around([[0.030, 1.505, 0.112], [0.045, 1.42, 0.165], [0.040, 1.30, 0.182], [0.050, 1.215, 0.178]], [(0.034, 0.022), (0.042, 0.018), (0.046, 0.014), (0.050, 0.010)], "team", 8, 2.6, folds=0.006, far=(0, 1, 3))
        with m.baked():
            for x in (-0.03, -0.01, 0.01, 0.03):
                m.hose([[0.050 + x, 1.216, 0.184], [0.050 + x * 1.1, 1.190, 0.180]], 0.004, "team", 4)
    with m.of(CLOAK):
        m.ribbon([[[x + 0.055 + s * 0.052, y, z] for s in (-1, 0, 1)] for x, y, z in ((0.0, 1.530, -0.105), (0.005, 1.45, -0.205), (0.0, 1.25, -0.245), (0.020, 1.04, -0.270), (0.010, 0.86, -0.330))], "team", 0.004, thick=0.006)
    m.character("face_actor", "brow_black", "hair_black", brows=(0.004, 0.015), smile=(0.008, 0.002), wide=0.022, lips="lip_warm", nose=1.12)    # vain and wide awake: one brow is always up
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        for side in (-1, 1):    # a thin moustache whose ends point up
            m.around([[side * 0.003, 0.086, 0.119], [side * 0.026, 0.080, 0.115], [side * 0.052, 0.086, 0.103], [side * 0.070, 0.106, 0.096]], [0.0065, 0.0085, 0.0055, 0.002], "hair_black", 5, toward=UP)
        m.around([[0, 0.044, 0.110], [0, 0.022, 0.104]], [0.009, 0.003], "hair_black", 5)
        with m.turned([0.010, 0.208, -0.008], pitch(-0.25) @ roll(-0.24)):
            t = np.linspace(0, 2 * np.pi, 21)
            # The brim is turned up at the sides and over his face, or nobody would see his moustache.
            brim = lambda w, d, curl, low=0.0: np.stack([w * np.sin(t), low + curl * (0.60 * np.sin(t) ** 2 + 0.62 * np.clip(np.cos(t), 0, 1) ** 2 - 0.45 * np.clip(-np.cos(t), 0, 1) ** 2), d * np.cos(t) - 0.004], 1)
            with m.whole():
                m.cloth([brim(0.108, 0.124, 0.0), brim(0.190, 0.205, 0.030), brim(0.262, 0.274, 0.085)], "felt", 0, False, far=(0, 1, 2), coarse=list(range(0, 21, 2)))
                m.cloth([brim(0.228, 0.240, 0.055, 0.015), brim(0.108, 0.124, 0.0, 0.018)], "felt", 0, False, far=(0, 1), coarse=list(range(0, 21, 2)))
                m.cloth([brim(0.262, 0.274, 0.085, 0.008), brim(0.228, 0.240, 0.055, 0.015)], "team", 0, False, far=(0, 1), coarse=list(range(0, 21, 2)))
            with m.baked():
                m.hose(list(brim(0.262, 0.274, 0.085, 0.004)), 0.007, "plum", 6)
            m.skin([[0, 0.006, -0.004], [0, 0.070, -0.006], [0, 0.130, -0.012], [0, 0.172, -0.022]], [(0.110, 0.126), (0.104, 0.119), (0.086, 0.110), (0.046, 0.088)], "felt", 14, 2.2, ends=True, far=(0, 1, 2, 3))
            m.skin([[0, 0.010, -0.004], [0, 0.066, -0.006]], [(0.117, 0.133), (0.112, 0.127)], "team", 14, 2.2, far=(0, 1))
            m.disc([0.108, 0.040, 0.055], [1, 0, 0.45], 0.021, "glow_blue", 8)
    with m.of(HIPS):    # a white mask hangs at his belt: he can be anybody
        m.plate([-0.120, 0.905, 0.168], [0.060, 0.078, 0.036], "armour", (-0.45, 0.05, 1), 2.2)
        for x in (-0.143, -0.103):
            m.disc([x, 0.922, 0.186 + 0.45 * (x + 0.120)], [-0.45, 0.05, 1], 0.013, "visor", 8)
    m.belt("leather_dark", 0.97, 0.985, "armour", 1.0, 0.018)
    with m.held():    # two thin tools for locks
        m.tube([0, 0, -0.050], [0, 0, 0.045], 0.014, "armour", 6, bevel=0.004)
        m.tube([0, 0.004, 0.04], [0, 0.004, 0.185], 0.006, "steel", 5)
        m.tube([0, 0.002, 0.180], [0, 0.024, 0.200], 0.006, "steel", 5)
    with m.held(ITEM):    # the case of an actor, with the mirror of his dressing room on its side
        m.box([0, -0.180, 0.0], [0.130, 0.250, 0.310], "armour", bottom=True, bevel=0.024)
        m.box([0, -0.180, 0.0], [0.138, 0.256, 0.036], "leather_dark", bottom=True, bevel=0.006)
        m.box([0, -0.092, 0.0], [0.138, 0.014, 0.316], "gunmetal", bottom=True)
        m.tube([0, 0, -0.065], [0, 0, 0.065], 0.016, "leather_dark", 6)
        for z in (-0.065, 0.065):
            m.tube([0, 0.004, z], [0, -0.062, z * 1.15], 0.010, "steel", 5)
        m.tube([0.060, -0.185, 0], [0.078, -0.185, 0], 0.112, "brass", 16, bevel=0.006)
        m.disc([0.0790, -0.185, 0], [1, 0, 0], 0.082, "pane_ice", 16)
        for a in np.linspace(0, 2 * np.pi, 8, endpoint=False):
            m.ball([0.080, -0.185 + 0.097 * np.cos(a), 0.097 * np.sin(a)], 0.013, "glow_white", 6, 4)
        m.box([-0.0665, -0.185, 0.0], [0.008, 0.110, 0.200], "team_plate", bottom=True, bevel=0.003)
    return m


MEN = {"understudy": understudy, "riflemen": riflemen, "missile-team": missile_team, "engineers": engineers, "hacker": hacker, "longshot": longshot, "sky-trooper": sky_trooper, "illusionist": illusionist}
