"""Those who serve on something: sailors, gunners, workers of a base, and the two who look out of hatches. The same bodies, faces and cloth as the
soldiers (body.py), with the life vest, the coat or the helmet of their post. What they do: posts.py. In the game: Posts.cs.

    /opt/blender/bin/python tools/soldiers/recruit.py crew-sailor ..."""
from contextlib import contextmanager

import numpy as np

import caps
import nato
import soviet
from body import ARMS_L, ARMS_R, SKIRT, TORSO, Man
from posts import CRATE, GLASSES, SHIELD, TOOL, TORCH, crew_bones
from rig import *  # noqa: F401,F403
from rig import CHEST, HEAD, HIPS, UP, facing, pitch, roll, unit, yaw


def crewman(seed):
    return Man(seed, bones=crew_bones())


@contextmanager
def thing(m, bone):
    """What he takes into his hands is made around its grip, far from his body. posts.py brings it there, or hides it."""
    way, at = m.way, m.at
    m.way, m.at = np.eye(3), m.bones.at[bone].copy()
    with m.of(bone):
        yield m
    m.way, m.at = way, at


def on_head(m):
    return m.turned(m.bones.neck, np.eye(3))


# ---- What they use ----

def glasses(m):
    """Field glasses. The grip is between both hands, and the eyes are 9 cm behind it."""
    with thing(m, GLASSES):
        for s in (-1, 1):
            m.tube([s * 0.036, 0.0, -0.080], [s * 0.036, 0.0, -0.020], 0.024, "gun_black", 9, bevel=0.005)
            m.tube([s * 0.040, 0.0, -0.020], [s * 0.050, -0.004, 0.030], 0.034, "webbing", 9, bevel=0.006)
            m.tube([s * 0.050, -0.004, 0.030], [s * 0.052, -0.005, 0.105], 0.040, "gun_black", 10, bevel=0.006)
            m.disc([s * 0.052, -0.005, 0.1065], [0, 0, 1], 0.033, "visor_amber", 9)
        m.box([0, 0.004, 0.0], [0.055, 0.022, 0.060], "gunmetal", bottom=True, bevel=0.005)


def broom(m):
    """A deck brush on a long pole. The grip is in the middle of the pole, the brush ahead and below."""
    with thing(m, TOOL):
        m.tube([0, 0, -0.62], [0, 0, 0.74], 0.0165, "timber_pale", 8)
        m.box([0, 0, 0.755], [0.36, 0.085, 0.045], "timber", bottom=True, bevel=0.010)
        m.box([0, 0, 0.805], [0.34, 0.070, 0.065], "rope_tan", bottom=True, bevel=0.006)


def shell(m, band="brass"):
    """A round for a gun, as long as an arm. The grip is its middle."""
    with thing(m, TOOL):
        m.lathe_ahead([0, 0, -0.26], [(0.050, 0), (0.074, 0.012), (0.071, 0.05), (0.069, 0.30)], "brass", 12, cap="brass")
        m.lathe_ahead([0, 0, 0.04], [(0.064, 0), (0.066, 0.10), (0.050, 0.20), (0.018, 0.275)], "armour_grey" if band == "grey" else "olive", 12, cap="gunmetal")
        m.lathe_ahead([0, 0, 0.065], [(0.0665, 0), (0.0675, 0.022)], "sewn_red", 12)


def hammer(m):
    with thing(m, TOOL):
        m.tube([0, 0, -0.10], [0, 0, 0.27], 0.0155, "timber_pale", 7)
        m.box([0, 0, 0.285], [0.060, 0.155, 0.058], "gunmetal", bottom=True, bevel=0.010)


def gun_post(m):
    """What a gun is laid with: a post with a grip for the right hand, a wheel with a crank for the left one, and a sight to look through."""
    with thing(m, TORCH):    # made around the place on the deck below it
        m.lathe([0, 0, 0], [(0.150, 0), (0.150, 0.030), (0.060, 0.060), (0.052, 0.90), (0.070, 0.94), (0.070, 1.00)], "gunmetal", 12, cap="gunmetal")
        m.box([0.0, 1.085, 0.0], [0.200, 0.190, 0.150], "armour_dark", bottom=True, bevel=0.018)
        m.tube([0.095, 1.120, -0.030], [0.150, 1.120, -0.030], 0.030, "gunmetal", 10)
        m.tube([-0.095, 1.120, -0.010], [-0.150, 1.150, -0.010], 0.022, "gunmetal", 8)
        m.tube([-0.150, 1.130, -0.010], [-0.150, 1.300, -0.010], 0.020, "gun_black", 9, bevel=0.006)
        m.tube([0.030, 1.235, -0.100], [0.030, 1.235, 0.120], 0.032, "gun_black", 10, bevel=0.006), m.box([0.030, 1.190, 0.010], [0.030, 0.06, 0.06], "gunmetal", bottom=True)
        m.disc([0.030, 1.235, 0.1215], [0, 0, 1], 0.026, "visor_amber", 9)
        with m.only(0, 1):
            m.disc([-0.035, 1.110, -0.0765], [0, 0, -1], 0.036, "cream", 12), m.disc([-0.035, 1.110, -0.0772], [0, 0, -1], 0.008, "sewn_red", 8)
            m.hose([[0.05, 1.00, 0.06], [0.08, 0.60, 0.10], [0.06, 0.20, 0.09], [0.05, 0.03, 0.12]], 0.013, "gun_black", 6)
    with thing(m, CRATE):    # the wheel, around its axle
        t = np.linspace(0, 2 * np.pi, 13)
        m.hose([[0, 0.115 * np.cos(a), 0.115 * np.sin(a)] for a in t], 0.012, "steel", 6)
        for a in np.arange(3) * 2 * np.pi / 3:
            m.tube([0, 0, 0], [0, 0.112 * np.cos(a), 0.112 * np.sin(a)], 0.009, "steel", 5)
        m.tube([-0.020, 0, 0], [0.020, 0, 0], 0.024, "brass", 8)
        m.tube([0, 0.100, 0], [0.085, 0.100, 0], 0.014, "timber", 7)


def torch(m):
    """The burner of a welder, and the shield that he holds before his face."""
    with thing(m, SHIELD):
        bow = [[0.155 * np.sin(u), 0, -0.155 * np.cos(u) + 0.12] for u in np.linspace(-1.05, 1.05, 7)]
        rows = [[np.array(p) * [1 - 0.10 * (k == 0), 1, 1] + [0, y, 0] for p in bow[::-1]] for k, y in enumerate((-0.17, -0.10, 0.10, 0.17))]
        rows = [[p * [1, 1, -1] for p in row] for row in rows]
        m.ribbon(rows, "leather_dark", 0.0, thick=0.012, far=(0, 3))
        m.box([0, 0.055, 0.052], [0.130, 0.070, 0.020], "gunmetal", bottom=True, bevel=0.006)
        m.box([0, 0.055, 0.064], [0.105, 0.048, 0.006], "visor", bottom=True)
        m.tube([0, -0.15, 0.015], [0, -0.31, -0.01], 0.015, "timber", 7)
    with thing(m, TORCH):
        m.tube([0, 0, -0.10], [0, 0, 0.10], 0.022, "gun_black", 8, bevel=0.006)
        m.hose([[0, 0, 0.09], [0, 0.004, 0.18], [0, -0.004, 0.25], [0, -0.030, 0.295]], 0.012, "brass", 7)
        m.hose([[0, 0, -0.10], [0, -0.06, -0.22], [-0.05, -0.24, -0.30], [-0.10, -0.50, -0.22]], 0.014, "gun_black", 6)


def crate(m):
    with thing(m, CRATE):
        m.box([0, 0, 0], [0.46, 0.27, 0.32], "timber_pale", bottom=True, bevel=0.008)
        for y in (-0.105, 0.105):
            m.box([0, y, 0], [0.475, 0.045, 0.335], "timber", bottom=True, bevel=0.005)
        m.box([0, 0, 0.165], [0.13, 0.075, 0.006], "team")
        m.box([0, 0.137, 0], [0.13, 0.006, 0.32], "team")


# ---- What they wear ----

def life_vest(m, material="team", straps="webbing", tape="glow_white", wide=1.0, collar=True):
    """Thick cushions around chest and back in the colour of the side: it is what one sees of him from above."""
    with m.of(TORSO):
        rows = [(1.085, 0.184, 0.150), (1.110, 0.204, 0.172), (1.230, 0.214, 0.180), (1.345, 0.226, 0.182), (1.425, 0.212, 0.168), (1.478, 0.166, 0.128)]
        m.skin([[0, y, -0.002 - 0.014 * (y > 1.4)] for y, _, _ in rows], [(w * wide, d) for _, w, d in rows], material, 16, 2.9, folds=0.008, far=(0, 2, 3, 4, 5), ends=True)
        for y, w, d in ((1.135, 0.2085, 0.1765), (1.275, 0.2215, 0.1840)):
            m.skin([[0, y - 0.016, -0.002], [0, y + 0.016, -0.002]], [(w * wide, d), (w * wide, d)], straps, 16, 2.9, far=(0, 1))
            m.box([0, y, d], [0.062, 0.042, 0.020], "gun_black", bottom=True, bevel=0.006)
    with m.of(CHEST):
        with m.only(0, 1):
            m.cloth([[[s * 0.004, y, z] for s in (-1, 1)] for y, z in ((1.10, 0.181), (1.24, 0.186), (1.36, 0.184), (1.44, 0.162))], "gap", 0, False)
            for s in (-1, 1):
                m.bag([s * 0.108, 1.190, 0.184], (0.094, 0.094, 0.032), material, yaw(s * 0.22))
                m.box([s * 0.118, 1.385, 0.166], [0.060, 0.026, 0.012], tape, bottom=True, bevel=0.003)
        m.box([0, 1.365, -0.190], [0.235, 0.034, 0.010], tape, bottom=True)
        if collar:
            m.around([[0.088, 1.492, 0.088], [0.122, 1.518, 0.020], [0.104, 1.540, -0.070], [0, 1.555, -0.118], [-0.104, 1.540, -0.070], [-0.122, 1.518, 0.020], [-0.088, 1.492, 0.088]], [(0.018, 0.022), (0.030, 0.032), (0.036, 0.036), (0.038, 0.040), (0.036, 0.036), (0.030, 0.032), (0.018, 0.022)], material, 8, toward=UP, folds=0.006, far=(0, 1, 3, 5, 6))
        with m.only(0, 1):    # a whistle and a small lamp, as every life vest has
            m.tube([0.150, 1.405, 0.150], [0.150, 1.345, 0.166], 0.010, "glow_amber", 6)


def white_cap(m):
    """Round and white, its edge turned up, and worn a little aslant."""
    with m.turned([0, 0, 0], roll(0.05)):
        m.cloth([caps.ring(0.182, 0.100, 0.120, front=0.014), caps.ring(0.176, 0.114, 0.134, front=0.016), caps.ring(0.232, 0.122, 0.142, front=0.016), caps.ring(0.236, 0.112, 0.132, front=0.014), caps.ring(0.226, 0.106, 0.126, front=0.010)], "cream", 0.004, True)
        m.cloth([caps.ring(0.214, 0.108, 0.126), caps.ring(0.266, 0.100, 0.116), caps.ring(0.290, 0.066, 0.078), caps.ring(0.294, 0.004, 0.005)], "cream", 0.006, True)


def sea_cap(m):
    """The flat cap of a Soviet sailor: a dark plate on a band with a brass anchor's button, and two ribbons behind."""
    m.cloth([caps.ring(0.176, 0.106, 0.126, front=0.020), caps.ring(0.222, 0.109, 0.129, front=0.016)], "team", 0, True)
    m.cloth([caps.ring(0.222, 0.109, 0.129, front=0.016), caps.ring(0.262, 0.158, 0.172, front=0.018), caps.ring(0.280, 0.154, 0.168, front=0.018), caps.ring(0.288, 0.080, 0.090, front=0.008), caps.ring(0.290, 0.004, 0.005)], "black_cloth", 0.004, True)
    m.ball([0, 0.222, 0.146], [0.018, 0.018, 0.008], "brass", 8, 5)
    for s in (-1, 1):
        rows = [[[s * 0.030 + w + s * 0.030 * t, 0.190 - 0.235 * t, -0.132 - 0.050 * t] for w in (-0.016, 0.016)] for t in np.linspace(0, 1, 5)]
        m.ribbon(rows, "black_cloth", 0.008, thick=0.006, far=(0, 4))


def knitted(m, material):
    """A cap of wool with a rolled edge."""
    m.cloth([caps.ring(0.160, 0.108, 0.128, front=0.032), caps.ring(0.166, 0.118, 0.138, front=0.032), caps.ring(0.212, 0.120, 0.140, front=0.024), caps.ring(0.216, 0.108, 0.128, front=0.022), caps.ring(0.268, 0.104, 0.120), caps.ring(0.302, 0.062, 0.074), caps.ring(0.308, 0.004, 0.005)], material, 0.007, True)


def ears_covered(m, shell_="armour_dark", mike=True):
    """Cups over both ears, and a microphone: nobody hears anything beside a gun."""
    m.around([[0.108, 0.150, -0.010], [0.118, 0.235, -0.012], [0.070, 0.318, -0.012], [0, 0.340, -0.012], [-0.070, 0.318, -0.012], [-0.118, 0.235, -0.012], [-0.108, 0.150, -0.010]], [(0.010, 0.018)] * 7, "gun_black", 6, toward=(0, 0, 1.0), far=(0, 1, 3, 5, 6))
    for s in (-1, 1):
        with m.same("cup"):
            m.tube([s * 0.090, 0.138, -0.008], [s * 0.138, 0.138, -0.008], 0.044, shell_, 10, bevel=0.012)
    if mike:
        m.hose([[0.126, 0.118, 0.016], [0.108, 0.072, 0.082], [0.044, 0.060, 0.128]], 0.007, "gun_black", 5)


def striped_shirt(m):
    """Blue and white at the neck, where the jacket stands open."""
    with m.of(CHEST), m.only(0, 1):
        for k in range(5):
            y = 1.400 + k * 0.026
            w = 0.060 - 0.006 * k
            m.cloth([[[x, yy, 0.150 - 2.4 * x * x - 1.1 * max(0, yy - 1.38) ** 1.15 * 0.55] for x in np.linspace(-w, w, 5)] for yy in (y, y + 0.026)], "cream" if k % 2 else "sewn_blue", 0, False)


def quilted(m, cloth="coat_quilt", wide=1.10):
    """The padded jacket: seams from top to bottom, a low hem and a collar that stands."""
    m.torso(cloth, wide, 1.10, 0.014, collar=False)
    with m.of(TORSO):
        m.skin([[0, 0.865, -0.004], [0, 0.930, -0.003], [0, 1.02, 0]], [(0.204 * wide, 0.166), (0.197 * wide, 0.158), (0.178 * wide, 0.142)], cloth, 18, 2.3, folds=0.012, far=(0, 2), ends=True)
        with m.baked():
            for a in np.linspace(0, 2 * np.pi, 21)[:-1]:
                side = np.array([np.sin(a), 0, np.cos(a)])
                m.hose([side * [w, 0, d] + [0, y, -0.004] for y, w, d in ((0.88, 0.202 * wide, 0.164), (0.98, 0.186 * wide, 0.150), (1.10, 0.166 * wide, 0.132), (1.25, 0.184 * wide, 0.150), (1.38, 0.196 * wide, 0.146))], 0.0045, "gap", 5)
        m.skin([[0, 1.480, -0.018], [0, 1.530, -0.014], [0, 1.566, -0.012]], [(0.112, 0.104), (0.116, 0.114), (0.106, 0.110)], cloth, 12, folds=0.006, far=(0, 2))


# ---- The men ----

def sailor():
    """NATO at sea: dungarees of dark blue, a shirt in the cloth of the country with its sleeves up, a life vest and a round white cap."""
    m = crewman(311)
    m.trousers("navy", "boots_black", tucked=0.21, wide=1.06, folds=0.017)
    m.torso("coat", folds=0.016)
    with m.only(2, 3):
        m.sleeves("coat", "skin", bare=0.55)
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "skin", bare=0.92, folds=0.016)
        with m.just(2):
            m.sleeves("coat", "glove_brown", folds=0.016, cuff="coat_dark")
    m.belt("leather_dark", buckle="brass")
    life_vest(m)
    m.heads({6: "lean", 2: "broad", 3: "old"})
    with m.of(HEAD), on_head(m):
        with m.only(2, 3):
            white_cap(m)
        with m.only(0, 1):
            with m.just(6):
                m.hair("hair", full=0.97), white_cap(m)
            with m.just(2):
                m.beard("hair_fair"), knitted(m, "navy")
            with m.just(3):
                m.hair("hair_grey", full=0.97), m.moustache("hair_grey"), caps.field_cap(m, "navy", 0.292, 0.072, "team")
    with m.of(HIPS), m.only(0, 1):
        m.bag([0.205, 0.930, 0.00], (0.120, 0.150, 0.070), "canvas", yaw(np.pi / 2))
        m.hose([[-0.190, 1.00, 0.02], [-0.225, 0.90, 0.03], [-0.215, 0.80, 0.02], [-0.190, 0.88, -0.03], [-0.185, 0.99, -0.03]], 0.011, "rope_tan", 6)
    glasses(m), gun_post(m), broom(m)
    return m


def gunner():
    """NATO at a gun: a helmet with cups over the ears, plates, gloves, and a round in his arms."""
    m = crewman(312)
    m.trousers("coat", "boots", knee="armour_dark", folds=0.017, bags=1)
    m.torso("coat", folds=0.016)
    with m.only(2, 3):
        m.sleeves("coat", "glove")
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "glove", elbow="armour_dark", folds=0.016)
        with m.just(2):
            m.sleeves("coat", "glove", bare=0.86, folds=0.016)
    m.belt()
    with m.of(TORSO):
        m.skin([[0, 1.085, 0], [0, 1.12, 0.001], [0, 1.24, 0.001], [0, 1.36, -0.004], [0, 1.44, -0.012], [0, 1.485, -0.016]], [(0.182, 0.146), (0.194, 0.158), (0.204, 0.164), (0.214, 0.164), (0.194, 0.142), (0.140, 0.104)], "team", 16, 2.9, folds=0.007, far=(0, 2, 3, 4, 5), ends=True)
        for y, w, d in ((1.155, 0.1985, 0.1625),):
            m.skin([[0, y - 0.019, 0], [0, y + 0.019, 0]], [(w, d), (w + 0.002, d + 0.001)], "webbing", 16, 2.9, far=(0, 1))
        with m.only(0, 1):
            for x in (-0.118, -0.040, 0.040, 0.118):
                m.bag([x, 1.160, 0.180 - 1.5 * x * x], (0.066, 0.118, 0.046), "webbing", yaw(x * 2.2))
    with m.of(CHEST):
        m.plate([0, 1.345, 0.164], [0.118, 0.080, 0.034], "armour", (0, 0.10, 1), 3.2)
        m.plate([0, 1.320, -0.166], [0.130, 0.125, 0.036], "team_plate", (0, 0.05, -1), 3.2)
        m.box([0.100, 1.395, 0.172], [0.050, 0.080, 0.034], "gun_black", bottom=True, bevel=0.008)
        m.hose([[0.100, 1.43, 0.17], [0.155, 1.47, 0.09], [0.150, 1.53, 0.02], [0.128, 1.62, -0.01]], 0.007, "gun_black", 5)
    nato.pads(m)
    m.heads({6: "broad", 2: "lean", 3: "old"})
    nato.helmet_new(m, glass=None, lamp=False)
    with m.of(HEAD), on_head(m), m.only(0, 1):
        with m.just(6):
            m.goggles("visor", y=0.236, high=0.026, frame="armour_dark", strap="gun_black"), m.beard("hair")
        with m.just(2):
            m.goggles("visor_amber", y=0.150, high=0.030)
        with m.just(3):
            m.spectacles(), m.moustache("hair_grey")
    glasses(m), gun_post(m), shell(m, "grey")
    return m


def matros():
    """The Soviet Union at sea: a dark jacket open over a striped shirt, a life vest, high boots, and the flat cap with two ribbons."""
    m = crewman(313)
    m.trousers("black_cloth", "boots_black", tucked=0.38, wide=1.10, folds=0.018, shaft="leather_dark")
    m.torso("coat", 1.05, 1.06, folds=0.017, collar=False)
    with m.of(TORSO):
        m.skin([[0, 0.880, -0.004], [0, 0.94, -0.003], [0, 1.03, 0]], [(0.206, 0.166), (0.200, 0.158), (0.180, 0.140)], "coat", 16, 2.3, folds=0.018, far=(0, 2), ends=True)
    with m.only(2, 3):
        m.sleeves("coat", "glove_brown", wide=1.10)
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "glove_brown", wide=1.10, cuff="coat_dark", folds=0.018)
        with m.just(2):    # one is never cold
            m.sleeves("coat", "skin", wide=1.10, bare=0.90, folds=0.018)
    m.belt("leather_dark", 1.06, 1.03, "brass", 1.10, 0.030)
    life_vest(m, straps="leather", wide=1.03, tape="brass")
    striped_shirt(m)
    with m.of(TORSO), m.only(0, 1):    # the wide collar of a sailor lies over the vest behind
        m.ribbon([[[x, 1.520 - 0.185 * t, -0.118 - 0.082 * min(1, t * 1.8) + 0.9 * x * x] for x in np.linspace(-0.135, 0.135, 6)] for t in np.linspace(0, 1, 4)], "sewn_blue", 0.006, thick=0.010)
    m.heads({6: "broad", 2: "old", 3: "lean"}, stern=0.5)
    with m.of(HEAD), on_head(m):
        with m.only(2, 3):
            sea_cap(m)
        with m.only(0, 1):
            with m.just(6):
                m.hair("hair_black", full=0.97), m.moustache("hair_black"), sea_cap(m)
            with m.just(3):
                m.hair("hair_fair", full=0.97), sea_cap(m)
            with m.just(2):
                m.beard("hair_grey", 0.03)
    with m.just(2), m.only(0, 1):
        soviet.hat_of_fur(m, "team", "fur_dark")
    with m.of(HIPS), m.only(0, 1):
        m.tube([-0.212, 0.84, 0.02], [-0.212, 1.00, 0.01], 0.022, "leather", 7)    # his knife
        m.box([0.215, 0.92, -0.02], [0.060, 0.145, 0.120], "leather", bottom=True, bevel=0.012)
    glasses(m), gun_post(m), broom(m)
    return m


def kanonier():
    """The Soviet Union at a gun: a padded jacket, a steel helmet over cups, thick gloves, and a shell."""
    m = crewman(314)
    m.trousers("coat_dark", "boots_black", tucked=0.40, wide=1.12, folds=0.018)
    quilted(m)
    m.sleeves("coat_quilt", "glove_brown", wide=1.18, cuff="leather", folds=0.018)
    m.belt("leather", 1.12, 1.02, "brass", 1.16, 0.032)
    with m.of(TORSO):    # a bib of leather in front, and the colour of the side on his back
        m.skin([[0, 1.120, 0], [0, 1.240, 0.0], [0, 1.37, -0.004], [0, 1.445, -0.012]], [(0.190, 0.155), (0.207, 0.166), (0.222, 0.164), (0.204, 0.142)], "team", 16, 2.7, folds=0.009, far=(0, 1, 2, 3))
        for y, w, d in ((1.20, 0.2045, 0.1665),):
            m.skin([[0, y - 0.020, 0], [0, y + 0.020, 0]], [(w, d), (w + 0.003, d)], "leather", 16, 2.7, far=(0, 1))
    with m.of(CHEST), m.only(0, 1):
        for s in (-1, 1):
            m.box([s * 0.098, 1.215, 0.170], [0.100, 0.110, 0.050], "leather", bottom=True, bevel=0.012)
            m.ball([s * 0.098, 1.190, 0.198], [0.010, 0.010, 0.006], "brass", 7, 4)
    m.straps("leather", x=0.100, deep=1.16)
    soviet.shoulders(m, "team", 1.04)
    m.heads({6: "old", 2: "broad", 3: "lean"}, stern=0.8)
    with m.only(0, 1):
        with m.just(5):
            soviet.helmet_old(m)
        with m.just(2):
            soviet.hat_of_fur(m, "team", "fur")
    with m.only(2, 3):
        soviet.helmet_old(m)
    with m.of(HEAD), on_head(m), m.only(0, 1):
        with m.just(6):
            m.moustache("hair_grey")
        with m.just(3):
            m.goggles("visor_amber", y=0.150, high=0.030, frame="brass")
        with m.just(2):
            m.beard("hair", 0.02)
    with m.of(TORSO), m.only(0, 1), m.just(3):
        m.skin([[0, 1.500, -0.018], [0, 1.545, -0.012], [0, 1.585, -0.008]], [(0.122, 0.116), (0.128, 0.124), (0.100, 0.104)], "scarf", 12, folds=0.014)
    glasses(m), gun_post(m), shell(m)
    return m


def worker():
    """Whoever keeps a base of NATO at work: overalls, a bright vest with bands, a hard hat, a belt full of tools."""
    m = crewman(315)
    m.trousers("slate", "boots_brown", wide=1.10, knee="webbing", folds=0.018)
    m.torso("slate", 1.03, folds=0.016)
    with m.only(2, 3):
        m.sleeves("coat", "glove_brown", wide=1.06)
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "glove_brown", wide=1.06, cuff="canvas", folds=0.017)
        with m.just(2):
            m.sleeves("coat", "glove_brown", wide=1.06, bare=0.88, folds=0.017)
    with m.of(TORSO):
        m.skin([[0, 1.060, 0], [0, 1.17, 0.001], [0, 1.30, -0.001], [0, 1.41, -0.008], [0, 1.47, -0.015]], [(0.184, 0.144), (0.186, 0.145), (0.208, 0.155), (0.205, 0.148), (0.152, 0.107)], "team", 16, 2.7, folds=0.009, far=(0, 2, 3, 4), ends=True)
        for y, w, d in ((1.130, 0.1885, 0.1480), (1.285, 0.2085, 0.1580)):
            m.skin([[0, y - 0.021, 0], [0, y + 0.021, 0]], [(w, d), (w + 0.003, d + 0.001)], "armour", 16, 2.7, far=(0, 1))
        with m.baked():
            m.hose([[0, y, z] for y, z in ((1.07, 0.146), (1.20, 0.150), (1.32, 0.157), (1.42, 0.142))], 0.005, "gap", 6)
    for s in (-1, 1):
        with m.of(CHEST), m.only(0, 1):
            m.cloth([[[s * x, y, z] for x in (0.085, 0.125)][::s] for y, z in ((1.30, 0.160), (1.40, 0.152), (1.47, 0.110), (1.505, 0.030))], "armour", 0, False)
    m.belt("leather", 1.05, buckle="steel", high=0.034)
    with m.of(HIPS), m.only(0, 1):
        for s in (-1, 1):
            m.bag([s * 0.200, 0.950, 0.03], (0.130, 0.150, 0.066), "leather", yaw(np.pi / 2 * s))
        m.tube([-0.225, 0.95, 0.055], [-0.225, 1.10, 0.060], 0.012, "steel", 6)
        m.tube([-0.225, 0.95, 0.015], [-0.225, 1.08, 0.010], 0.011, "sewn_red", 6)
        m.hose([[0.195, 1.00, -0.06], [0.215, 0.86, -0.09], [0.170, 0.80, -0.12], [0.130, 0.88, -0.135], [0.120, 1.00, -0.130]], 0.010, "gun_black", 6)
    m.heads({6: "broad", 2: "lean", 3: "old"})
    with m.of(HEAD), on_head(m):
        m.helmet("safety", 0.138, 0.160, 0.314, 0.196, 0.160, 0.172, brim=0.034, flat=0.62, rim="safety")
        m.around([[0, 0.262, 0.133], [0, 0.316, 0.070], [0, 0.327, 0.0], [0, 0.316, -0.080], [0, 0.262, -0.138]], [(0.022, 0.008), (0.032, 0.012), (0.034, 0.014), (0.032, 0.012), (0.022, 0.008)], "team_plate", 6, toward=UP, far=(0, 2, 4))
        with m.only(0, 1):
            with m.just(6):
                m.beard("hair"), m.goggles("visor", y=0.232, high=0.024, frame="gunmetal", strap="gun_black")
            with m.just(2):
                ears_covered(m, "sewn_red", mike=False)
            with m.just(3):
                m.moustache("hair_grey"), m.spectacles()
    hammer(m), torch(m), crate(m)
    return m


def smith():
    """Whoever keeps a base of the Soviet Union at work: a padded vest, rolled sleeves, a long apron of leather, a flat cap or the goggles of a welder."""
    m = crewman(316)
    m.trousers("coat_dark", "boots_black", tucked=0.38, wide=1.12, folds=0.018)
    m.torso("coat", 1.07, 1.06, folds=0.017)
    with m.only(2, 3):
        m.sleeves("coat", "glove_brown", wide=1.10)
    with m.only(0, 1):
        with m.just(5):
            m.sleeves("coat", "leather", wide=1.10, bare=0.55, cuff="leather", folds=0.018)
        with m.just(2):
            m.sleeves("coat", "glove_brown", wide=1.10, bare=0.92, folds=0.018)
    with m.of(TORSO):    # the padded vest
        m.skin([[0, 0.985, -0.002], [0, 1.06, 0], [0, 1.18, 0.001], [0, 1.31, -0.001], [0, 1.42, -0.008], [0, 1.48, -0.015]], [(0.200, 0.156), (0.190, 0.148), (0.194, 0.152), (0.214, 0.160), (0.208, 0.150), (0.150, 0.108)], "team", 16, 2.6, folds=0.011, far=(0, 2, 3, 4, 5), ends=True)
        with m.baked():
            for a in np.linspace(0, 2 * np.pi, 19)[:-1]:
                side = np.array([np.sin(a), 0, np.cos(a)])
                m.hose([side * [w, 0, d] + [0, y, 0] for y, w, d in ((1.00, 0.196, 0.154), (1.10, 0.190, 0.149), (1.25, 0.206, 0.158), (1.40, 0.206, 0.152))], 0.0045, "gap", 5)
    with m.of(CHEST):    # the bib of the apron, held by a strap around the neck
        m.cloth([[[x, y, 0.166 - 1.7 * x * x - 0.10 * max(0, y - 1.30)] for x in np.linspace(-w, w, 6)] for y, w in ((1.06, 0.130), (1.20, 0.118), (1.33, 0.100), (1.40, 0.090))], "leather", 0.006, False, far=(0, 2, 3))
        m.hose([[0.085, 1.395, 0.148], [0.095, 1.485, 0.070], [0.075, 1.525, -0.030], [0, 1.535, -0.080], [-0.075, 1.525, -0.030], [-0.095, 1.485, 0.070], [-0.085, 1.395, 0.148]], 0.011, "leather_dark", 6)
    with m.of(SKIRT), m.whole():    # and its lower part, before the thighs
        front = [[[w * np.sin(u), y, z + 0.016 + d * np.cos(u)] for u in np.linspace(-1.15, 1.15, 9)] for y, w, d, z in ((0.52, 0.225, 0.215, -0.005), (0.72, 0.226, 0.200, -0.004), (0.90, 0.214, 0.172, -0.002), (1.04, 0.188, 0.152, 0.0))]
        m.cloth(front, "leather", 0.012, False, far=(0, 2, 3)), m.cloth([row[::-1] for row in np.array(front) * [0.97, 1, 0.96]], "leather_dark", 0, False, far=(0, 2, 3))
    m.belt("leather_dark", 1.12, 1.03, "brass", 1.16, 0.024)
    m.heads({6: "old", 2: "broad", 3: "lean"}, stern=0.5)
    with m.of(HEAD), on_head(m):
        with m.only(2, 3):
            caps.field_cap(m, "team", 0.286, 0.055)
        with m.only(0, 1):
            with m.just(6):    # a flat cap, and a moustache that took twenty years
                m.hair("hair_grey", full=0.96), m.moustache("hair_grey")
                m.cloth([caps.ring(0.178, 0.107, 0.127, front=0.018), caps.ring(0.216, 0.128, 0.150, front=0.004), caps.ring(0.252, 0.130, 0.150, front=-0.010), caps.ring(0.282, 0.086, 0.104), caps.ring(0.288, 0.004, 0.005)], "team", 0.008, True)
                caps.peak(m, 0.200, 0.050, "leather_dark")
            with m.just(2):    # a hood of leather and the goggles of a welder, pushed up
                knitted(m, "leather_dark"), m.beard("hair_black")
                m.goggles("visor_amber", y=0.226, high=0.026, frame="brass", strap="leather")
            with m.just(3):
                m.hair("hair_fair", full=0.96), knitted(m, "team")
    with m.of(TORSO), m.only(0, 1), m.just(6):
        m.skin([[0, 1.495, -0.018], [0, 1.540, -0.012], [0, 1.575, -0.008]], [(0.116, 0.110), (0.122, 0.118), (0.096, 0.100)], "sewn_red", 12, folds=0.014)
    hammer(m), torch(m), crate(m)
    return m


def in_a_hatch(m, arms, glove, wide, folds):
    m.torso(arms, wide, 1.0 + (wide - 1) * 0.8, folds, low=0.80)
    m.sleeves(arms, glove, wide=wide, cuff="coat_dark", folds=folds)


def driver():
    """Who looks out of a hatch of NATO. He ends below his belt: the rest is in the tank."""
    m = crewman(317)
    in_a_hatch(m, "coat", "glove", 1.02, 0.017)
    m.belt()
    nato.vest(m, "armour_grey", pouches=3)
    nato.pads(m, size=0.92)
    m.heads({6: "lean", 2: "broad", 3: "old"})
    nato.helmet_new(m, shell="armour_grey", glass=None, lamp=False)
    with m.of(HEAD), on_head(m), m.only(0, 1):
        m.goggles("visor", y=0.236, high=0.026, frame="armour_dark", strap="gun_black")
        with m.just(2):
            m.beard("hair_fair")
        with m.just(3):
            m.moustache("hair_grey")
    glasses(m)
    return m


def tankist():
    """Who looks out of a hatch of the Soviet Union: dark overalls, a fur collar, and the cap with its padded ridges."""
    m = crewman(318)
    in_a_hatch(m, "coat", "leather_dark", 1.08, 0.018)
    m.belt("leather", 1.07, 1.02, "brass", 1.06, 0.032)
    m.straps("leather", x=0.100, deep=1.06)
    soviet.shoulders(m, "team", 0.96)
    with m.of(TORSO):
        m.skin([[0, 1.475, -0.020], [0, 1.520, -0.014], [0, 1.560, -0.012], [0, 1.582, -0.012]], [(0.120, 0.108), (0.134, 0.128), (0.128, 0.130), (0.108, 0.112)], "fur", 12, folds=0.010, far=(0, 1, 3))
    m.heads({6: "old", 2: "broad", 3: "lean"}, stern=0.7)
    with m.of(HEAD), on_head(m):
        m.helmet("leather_dark", 0.118, 0.138, 0.300, 0.192, 0.070, 0.075, flat=0.66, rim="leather_dark", inner=False)
        for x in (-0.066, 0.0, 0.066):    # ridges from front to back: whoever hits his head in a tank is glad of them
            k = np.sqrt(1 - (x / 0.125) ** 2)
            m.around([[x, 0.212, 0.126 * k], [x, 0.276 * (0.55 + 0.45 * k), 0.086 * k], [x, 0.306 * (0.62 + 0.38 * k), -0.008], [x, 0.272 * (0.55 + 0.45 * k), -0.104 * k], [x, 0.170, -0.144 * k]], [(0.019, 0.016)] * 5, "leather", 7, toward=UP, far=(0, 2, 4))
        for s in (-1, 1):
            m.ball([s * 0.110, 0.118, -0.006], [0.030, 0.058, 0.046], "leather", 9, 6)
            m.tube([s * 0.126, 0.122, -0.006], [s * 0.148, 0.122, -0.006], 0.030, "gun_black", 9, bevel=0.008)
            m.hose([[s * 0.104, 0.070, 0.010], [s * 0.070, 0.015, 0.050], [0, -0.004, 0.078]], 0.008, "leather", 5)
        with m.only(0, 1):
            m.goggles("visor_amber", y=0.226, high=0.024, frame="brass", strap="leather")
            with m.just(6):
                m.moustache("hair_grey")
            with m.just(2):
                m.beard("hair", 0.01)
    glasses(m)
    return m


def medic():
    """All in white: who looks after the wounded, and who cooks. An apron, rolled sleeves, a soft cap with a band in the colour of the side."""
    m = crewman(319)
    m.trousers("slate", "boots_brown", tucked=0.20, wide=1.04, folds=0.016)
    m.torso("felt", 1.02, folds=0.014)
    with m.of(TORSO):
        m.skin([[0, 0.820, -0.004], [0, 0.90, -0.003], [0, 1.02, 0]], [(0.212, 0.172), (0.200, 0.158), (0.178, 0.138)], "felt", 16, 2.3, folds=0.018, far=(0, 2), ends=True)
    m.sleeves("felt", "skin", wide=1.02, bare=0.85, folds=0.015)
    with m.of(CHEST):
        m.cloth([[[x, y, 0.160 - 1.7 * x * x - 0.10 * max(0, y - 1.30)] for x in np.linspace(-w, w, 6)] for y, w in ((1.06, 0.135), (1.20, 0.122), (1.33, 0.104), (1.40, 0.094))], "cream", 0.005, False, far=(0, 2, 3))
        m.hose([[0.088, 1.395, 0.144], [0.098, 1.485, 0.070], [0.075, 1.525, -0.030], [0, 1.535, -0.080], [-0.075, 1.525, -0.030], [-0.098, 1.485, 0.070], [-0.088, 1.395, 0.144]], 0.010, "cream", 6)
    with m.of(SKIRT), m.whole():
        front = [[[w * np.sin(u), y, z + 0.018 + d * np.cos(u)] for u in np.linspace(-1.25, 1.25, 9)] for y, w, d, z in ((0.46, 0.232, 0.222, -0.005), (0.70, 0.230, 0.204, -0.004), (0.90, 0.216, 0.174, -0.002), (1.04, 0.186, 0.146, 0.0))]
        m.cloth(front, "cream", 0.014, False, far=(0, 2, 3)), m.cloth([row[::-1] for row in np.array(front) * [0.97, 1, 0.96]], "felt", 0, False, far=(0, 2, 3))
    m.belt("team", 1.06, 1.03, "cream", 1.10, 0.030)
    for side, chain in ((1, ARMS_L), (-1, ARMS_R)):    # a band around each arm
        b = m.bones
        a, e = b.arm * [side, 1, 1], b.elbow * [side, 1, 1]
        with m.of(chain):
            m.skin([a + (e - a) * 0.42, a + (e - a) * 0.66], [(0.083, 0.083), (0.079, 0.080)], "team", 10, far=(0, 1))
    m.heads({6: "lean", 2: "broad", 3: "old"})
    with m.of(HEAD), on_head(m):
        m.cloth([caps.ring(0.180, 0.107, 0.127, front=0.016), caps.ring(0.216, 0.110, 0.130, front=0.012)], "team", 0, True)
        m.cloth([caps.ring(0.216, 0.110, 0.130, front=0.012), caps.ring(0.262, 0.122, 0.140), caps.ring(0.296, 0.104, 0.120), caps.ring(0.306, 0.050, 0.060), caps.ring(0.308, 0.004, 0.005)], "felt", 0.010, True)
        with m.only(0, 1):
            with m.just(6):
                m.hair("hair_black", full=0.97), m.mask("cream")
            with m.just(2):
                m.hair("hair", full=0.97), m.moustache("hair")
            with m.just(3):
                m.hair("hair_grey", full=0.97), m.spectacles()
    crate(m)
    return m


MEN = {"crew-medic": medic, "crew-sailor": sailor, "crew-gunner": gunner, "crew-matros": matros, "crew-kanonier": kanonier, "crew-worker": worker, "crew-smith": smith, "crew-driver": driver, "crew-tankist": tankist}
