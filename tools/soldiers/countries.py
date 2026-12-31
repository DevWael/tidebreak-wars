"""The soldiers that only one country has. Each wears the coat of that country, painted by the game, and something that is made there with
pride. No signs, no saints, no jokes about a people: see Respect in docs/countries.md."""
import numpy as np

import carried as gear    # tools/blender has a gear.py of its own, for vehicles
from body import ARMS_L, ARMS_R, CLOAK, LEGS_L, LEGS_R, SKIRT, TORSO, Man
from nato import basics, cape, helmet_new, pads, vest
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, CHEST, FOOT_L, FOOT_R, FORE_L, FORE_R, FRONT, HAND_L, HAND_R, HEAD, HIPS, ITEM, PACK, SHIN_L, SHIN_R, THIGH_L, THIGH_R, UP, WEAPON, WHEEL, WHEEL2, Bones, facing, pitch, roll, unit, yaw
from soviet import badge, coat, helmet_old, shoulders, skirt, suit


def exo_ranger():
    """United States: a soldier in a walking frame, on long legs of steel, with a cannon on the shoulder."""
    b = Bones(1.0, 0.62)
    m = Man(181, bones=b)
    up = np.array([0, b.stilts, 0])
    for side, thigh, shin, foot in ((1, THIGH_L, SHIN_L, FOOT_L), (-1, THIGH_R, SHIN_R, FOOT_R)):
        f = np.array([side, 1, 1.0])
        hip, knee, ankle = b.hip * f, b.knee * f, b.ankle * f
        o = np.array([side, 0, 0])
        with m.of(thigh):    # his own leg, strapped to the frame
            m.skin([hip + [0, 0.05, 0], hip, hip * 0.6 + knee * 0.4, hip * 0.25 + knee * 0.75], [(0.098, 0.112), (0.104, 0.116), (0.086, 0.094), (0.066, 0.072)], "coat", 12, folds=0.013, far=(0, 1, 3))
            a, c = hip + o * 0.125 + [0, -0.01, 0], knee + o * 0.075
            m.tube(hip + o * 0.080, hip + o * 0.185, 0.082, "armour", 12, bevel=0.014)
            m.disc(hip + o * 0.186, o, 0.048, "glow_blue", 10)
            m.box((a + c) / 2, [0.062, np.linalg.norm(a - c) * 0.92, 0.120], "armour", bottom=True, bevel=0.018)
            m.box((a + c) / 2 + o * 0.036, [0.016, np.linalg.norm(a - c) * 0.55, 0.070], "team_plate", bottom=True, bevel=0.006)
            m.tube(a + [0, -0.10, -0.075], c + [0, 0.10, -0.080], 0.024, "steel", 8)
            m.box(hip * 0.45 + knee * 0.55 + [0, 0, 0.055], [0.170, 0.055, 0.040], "webbing", bottom=True, bevel=0.010)
        with m.of(shin):    # a leg like that of a deer
            m.tube(knee - o * 0.055, knee + o * 0.115, 0.074, "armour_dark", 12, bevel=0.012)
            m.disc(knee + o * 0.116, o, 0.040, "steel", 10)
            m.box(knee * 0.5 + ankle * 0.5 + [0, 0.02, -0.005], [0.074, np.linalg.norm(knee - ankle) * 0.86, 0.110], "armour", bottom=True, bevel=0.020, taper=(1.25, 1.35))
            m.tube(knee + [0, -0.06, -0.090], ankle + [0, 0.10, -0.070], 0.021, "steel", 8)
            m.tube(knee * 0.72 + ankle * 0.28 + [0, 0, -0.085], knee * 0.42 + ankle * 0.58 + [0, 0, -0.078], 0.036, "gunmetal", 8, bevel=0.006)
            m.plate(knee + [0, 0.02, 0.085], [0.074, 0.105, 0.036], "team_plate", (0, 0.1, 1))
        with m.of(foot):
            m.tube(ankle - o * 0.060, ankle + o * 0.060, 0.048, "armour_dark", 10, bevel=0.008)
            m.box([ankle[0], 0.034, 0.040], [0.150, 0.056, 0.330], "armour_dark", bottom=True, bevel=0.018, taper=(0.86, 0.80))
            for x in (-0.050, 0.050):
                m.box([ankle[0] + x, 0.024, 0.225], [0.052, 0.044, 0.120], "steel", bottom=True, bevel=0.012, taper=(0.8, 0.6))
            m.box([ankle[0], 0.024, -0.165], [0.060, 0.044, 0.110], "steel", bottom=True, bevel=0.012)
    m.torso("coat")
    m.sleeves("coat", "glove", forearm="armour", elbow="armour_dark")
    vest(m, pouches=2)
    with m.of(HIPS):
        m.box(up + [0, 0.965, -0.02], [0.390, 0.120, 0.250], "armour_dark", bottom=True, bevel=0.030)
        m.box(up + [0, 0.965, 0.110], [0.160, 0.080, 0.030], "team_plate", bottom=True, bevel=0.010)
    m.face()
    helmet_new(m)
    pads(m, size=1.06)
    with m.of(CHEST):    # the handles
        for side in (-1, 1):
            m.tube(up + [side * 0.215, 1.10, -0.10], up + [side * 0.265, 1.040, 0.255], 0.022, "armour_dark", 6)
            m.tube(up + [side * 0.270, 1.020, 0.262], up + [side * 0.270, 1.150, 0.272], 0.020, "gun_black", 8, bevel=0.005)
            m.ball(up + [side * 0.270, 1.170, 0.274], 0.018, "glow_red", 6, 4)
        m.box(up + [0, 1.260, -0.235], [0.360, 0.440, 0.150], "armour", bottom=True, bevel=0.034)
        m.box(up + [0, 1.330, -0.318], [0.240, 0.120, 0.022], "team_plate", bottom=True, bevel=0.008)
        for x in (-0.085, 0.085):
            m.tube(up + [x, 1.10, -0.330], up + [x, 1.24, -0.330], 0.050, "gunmetal", 10, bevel=0.010)
            m.disc(up + [x, 1.098, -0.330], [0, -1, 0], 0.036, "glow_blue", 8)
        m.box(up + [-0.225, 1.560, -0.215], [0.150, 0.190, 0.120], "armour_dark", bottom=True, bevel=0.018)
    with m.of(PACK):    # the cannon over the right shoulder
        y, x = 1.780, -0.310
        m.box(up + [x, y, -0.180], [0.180, 0.200, 0.440], "armour", bottom=True, bevel=0.034)
        m.box(up + [x, y + 0.104, -0.200], [0.110, 0.024, 0.300], "team_plate", bottom=True, bevel=0.008)
        with m.turned(up + [x, y, 0], np.eye(3)):
            m.lathe_ahead([0, 0, 0], [(0.066, 0.02), (0.070, 0.30), (0.044, 0.34), (0.042, 0.84), (0.070, 0.86), (0.070, 1.00), (0.050, 1.01)], ["armour_grey", "armour_dark", "gunmetal", "gun_black", "gun_black", "gun_black"], 12)
        m.disc(up + [x, y, 1.011], [0, 0, 1], 0.044, "glow_blue", 10)
        m.box(up + [x - 0.115, y - 0.010, -0.140], [0.070, 0.130, 0.220], "gunmetal", bottom=True, bevel=0.014)
        m.box(up + [x + 0.105, y + 0.045, 0.030], [0.060, 0.080, 0.130], "gun_black", bottom=True, bevel=0.012)
        m.disc(up + [x + 0.105, y + 0.045, 0.0965], [0, 0, 1], 0.026, "glow_blue", 8)
    return m


def blade_dancer():
    """France: a fencer with a mask and a plume, a jacket of white cloth, a half cape, and a blade of light."""
    m = Man(182)
    m.trousers("coat", "boots_black", wide=0.92, tucked=0.46, folds=0.010, knee="armour", thigh=0.86)
    m.torso("cream", 0.96, 1.0, 0.009, low=0.95)
    m.sleeves("cream", "glove", wide=0.96, cuff="team", folds=0.010, elbow="armour")
    m.belt("team", 1.02, 1.020, "brass", 1.06, 0.036)
    with m.of(TORSO):    # quilted, and a plate over the heart
        with m.baked():
            for x in (-0.09, -0.045, 0.0, 0.045, 0.09):
                m.hose([[x, y, 0.004 + d * np.sqrt(max(0.1, 1 - (x / w) ** 2)) + 0.002] for y, w, d in ((1.06, 0.155, 0.122), (1.18, 0.162, 0.128), (1.30, 0.180, 0.136), (1.40, 0.180, 0.128))], 0.0045, "gap", 6)
    with m.of(CHEST):
        m.plate([0, 1.330, 0.146], [0.128, 0.110, 0.040], "armour", (0, 0.1, 1), 3.0)
        m.plate([0, 1.330, 0.166], [0.040, 0.060, 0.018], "team_plate", (0, 0.1, 1), 2.4)
    skirt(m, [(0.66, 0.232, 0.205, -0.012), (0.80, 0.208, 0.176, -0.006), (0.90, 0.190, 0.154, -0.003), (1.00, 0.180, 0.141, 0.0)], "cream", 0.012, 0.42, lining="team", edge="brass")
    m.face(mask="wire")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.helmet("armour", 0.122, 0.142, 0.302, 0.220, 0.060, 0.090, flat=0.70, inner=False)
        rows = [[[w * np.sin(u), y, -0.004 + d * np.cos(u)] for u in np.linspace(-1.35, 1.35, 9)] for y, w, d in ((-0.018, 0.070, 0.100), (0.035, 0.094, 0.142), (0.110, 0.112, 0.158), (0.180, 0.116, 0.150), (0.232, 0.112, 0.126))]
        m.cloth(rows, "gun_black", 0, False, far=(0, 2, 4))
        with m.baked():
            for y, w, d in ((0.02, 0.092, 0.139), (0.06, 0.104, 0.152), (0.10, 0.112, 0.160), (0.14, 0.116, 0.158), (0.18, 0.118, 0.153)):
                m.hose([[w * np.sin(u), y, -0.004 + d * np.cos(u)] for u in np.linspace(-1.3, 1.3, 12)], 0.0032, "steel", 5)
            for u0 in np.linspace(-1.2, 1.2, 9):
                m.hose([[w * np.sin(u0), y, -0.004 + d * np.cos(u0) + 0.002] for y, w, d in ((-0.018, 0.070, 0.100), (0.035, 0.094, 0.142), (0.110, 0.112, 0.158), (0.180, 0.116, 0.150), (0.232, 0.112, 0.126))], 0.0032, "steel", 5)
        m.box([0, 0.152, 0.150], [0.150, 0.020, 0.016], "glow_blue", bottom=True)
        m.skin([[0, -0.060, 0.030], [0, -0.030, 0.050], [0, 0.0, 0.050]], [(0.098, 0.090), (0.090, 0.094), (0.076, 0.078)], "cream", 12, far=(0, 2))
        # The plume sweeps back.
        m.skin([[0, 0.300, 0.060], [0, 0.375, 0.010], [0, 0.400, -0.090], [0, 0.350, -0.220], [0, 0.235, -0.310], [0, 0.120, -0.340]], [(0.020, 0.024), (0.036, 0.060), (0.042, 0.080), (0.040, 0.076), (0.030, 0.050), (0.008, 0.012)], "team", 8, folds=0.014, ends=True, far=(0, 1, 2, 3, 5), toward=UP)
    pads(m, "armour", 0.94)
    # A cape over the left shoulder only.
    grid = []
    for y, w, d, z in ((0.52, 0.330, 0.290, -0.100), (0.82, 0.300, 0.255, -0.085), (1.12, 0.272, 0.218, -0.060), (1.36, 0.262, 0.178, -0.030), (1.475, 0.190, 0.130, -0.020), (1.530, 0.120, 0.112, -0.015)):
        u = np.linspace(-0.75, 2.75, 12) if y > 1.3 else np.linspace(-0.45, 2.75, 12)
        r = 1 + 0.05 * (1.5 - y) * np.sin(u * 7)
        grid.append(np.stack([w * r * np.cos(u - 0.75 + 0.45), np.full(12, y), z - d * r * np.sin(u - 0.75 + 0.45)], 1))
    with m.of(CLOAK), m.whole():
        m.cloth(grid, "team", 0.012, False, crease=80, far=(0, 2, 3, 5), long=1)
        m.cloth([(g * [0.96, 1, 0.96] + [0, 0.003, 0.004])[::-1] for g in grid[::-1]], "navy", 0, False, crease=80, far=(0, 2, 5))
    with m.of(CHEST):
        m.ball([-0.095, 1.450, 0.115], 0.026, "brass", 8, 5)
        m.hose([[-0.095, 1.450, 0.120], [0.02, 1.405, 0.150], [0.145, 1.470, 0.095]], 0.010, "brass", 6)
    with m.held():    # the blade
        m.tube([0, 0.0, -0.085], [0, 0.0, 0.075], 0.021, "leather_dark", 8)
        m.ball([0, 0.0, -0.100], 0.030, "brass", 8, 5)
        t = np.linspace(0, 2 * np.pi, 14, endpoint=False)
        ring = lambda r, z: np.stack([r * np.cos(t), r * np.sin(t), np.full(14, z)], 1)
        with m.whole():
            m.cloth([ring(0.030, 0.105), ring(0.085, 0.085), ring(0.108, 0.045)], "brass", 0, True, far=(0, 1, 2))
            m.cloth([ring(0.106, 0.046), ring(0.082, 0.080), ring(0.026, 0.098)], "gunmetal", 0, True, far=(0, 2), inside=True)
        m.hose([[0, -0.100, 0.055], [0, -0.120, -0.020], [0, -0.030, -0.098]], 0.010, "brass", 5)
        m.skin([[0, 0, 0.09], [0, 0, 0.20], [0, 0, 1.05], [0, 0, 1.22], [0, 0, 1.30]], [(0.013, 0.034), (0.013, 0.034), (0.011, 0.028), (0.008, 0.018), (0.002, 0.003)], "glow_blue", 6, ends=True, toward=UP, far=(0, 2, 4))
        m.skin([[0, 0, 0.095], [0, 0, 0.17]], [(0.022, 0.044), (0.018, 0.038)], "steel", 6, 3, toward=UP, far=(0, 1))
    return m


def shield_bearer():
    """Germany: a heavy guard behind a tall bent shield with a window, and a short gun at its edge."""
    m = Man(183)
    m.trousers("coat", "boots", wide=1.16, knee="armour_grey", shin="armour_grey", folds=0.013)
    m.torso("coat", 1.06, 1.05)
    m.sleeves("coat", "glove", wide=1.14, forearm="armour_grey", elbow="armour_dark")
    vest(m, plate="armour_grey", pouches=3)
    m.belt(wide=1.06, deep=1.05)
    with m.of(HIPS):
        for side in (-1, 1):
            m.plate([side * 0.155, 0.900, 0.080], [0.090, 0.110, 0.030], "armour_grey", (side * 0.8, 0.1, 0.8), 3.0)
    m.face()
    helmet_new(m, shell="armour_grey", glass=None, wide=0.146)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # a clear visor before the face
        band = lambda y, r: [[r * 0.118 * np.sin(u), y, -0.004 + r * 0.155 * np.cos(u)] for u in np.linspace(-1.2, 1.2, 7)]
        m.cloth([band(0.030, 1.0), band(0.110, 1.10), band(0.205, 1.12)], "visor", 0, False, far=(0, 1, 2))
        m.skin([[0, -0.055, 0.0], [0, 0.0, 0.004], [0, 0.030, 0.004]], [(0.116, 0.116), (0.124, 0.128), (0.112, 0.120)], "armour_dark", 12, far=(0, 2))
    pads(m, "team_plate", 1.16)
    gear.pack(m, (0.32, 0.36, 0.13), "armour_dark", (0, 1.28, -0.235), pockets=False, lid="team")
    with m.held(ITEM):    # the shield: bent, seen from inside at its grip
        u = np.linspace(-0.92, 0.92, 9)
        r, o = 0.470, 0.330
        row = lambda y, k, far=0.0: np.stack([k * r * np.sin(u), np.full(9, y), (r + far) * np.cos(u) - o], 1)
        heights = ((-0.800, 0.86), (-0.740, 0.98), (-0.300, 1.0), (0.060, 1.0), (0.330, 1.0), (0.500, 1.0), (0.640, 0.96), (0.700, 0.84))
        bands = ((0, 1, "armour_dark"), (1, 2, "coat_plate"), (2, 3, "team_plate"), (3, 4, "coat_plate"), (5, 7, "coat_plate"))
        with m.whole():
            for a, z, paint in bands:
                m.cloth([row(*heights[k], 0.024) for k in range(a, z + 1)], paint, 0, False, crease=30, far=(0, z - a), coarse=[0, 2, 4, 6, 8])
            m.cloth([row(*heights[k]) for k in range(7, -1, -1)], "armour_dark", 0, False, crease=30, far=(0, 3, 7), coarse=[0, 2, 4, 6, 8])
            m.cloth([row(0.330, 1.0, 0.012), row(0.500, 1.0, 0.012)], "visor", 0, False, far=(0, 1), coarse=[0, 2, 4, 6, 8])
        edge = [row(*heights[k], 0.012) for k in range(8)]
        m.hose([*edge[0], *[e[-1] for e in edge[1:]], *edge[7][::-1][1:], *[e[0] for e in edge[::-1][1:]]], 0.024, "gunmetal", 6)
        for y in (0.330, 0.500):
            m.hose(row(y, 1.0, 0.026), 0.013, "gunmetal", 5)
        with m.baked():
            for y in (-0.62, -0.42, 0.22, 0.58):
                for k in (0, 2, 4, 6, 8):
                    p = row(y, 0.985, 0.026)[k]
                    m.ball(p, 0.015, "steel", 8, 5)
        p = row(-0.12, 1.0, 0.030)[4]
        m.box(p + [0, 0.0, 0.004], [0.200, 0.130, 0.016], "armour", bottom=True, bevel=0.006)
        for x in (-0.300, 0.300):    # two lamps
            q = [x, 0.590, np.sqrt(r * r - x * x) - o + 0.030]
            m.tube(q, np.array(q) + [x * 0.05, 0, 0.040], 0.034, "gun_black", 8, bevel=0.006)
            m.disc(np.array(q) + [x * 0.05, 0, 0.041], [x * 0.3, 0, 1], 0.026, "glow_white", 8)
        m.tube([0.060, -0.085, 0.0], [0.060, 0.085, 0.0], 0.020, "gun_black", 6)
        for y in (-0.085, 0.085):
            m.tube([0.060, y, 0.0], [0.055, y, 0.120], 0.016, "gunmetal", 5)
    with m.held():    # a short gun with a wide mouth
        m.box([0, 0.058, 0.03], [0.060, 0.094, 0.30], "gunmetal", bottom=True, bevel=0.014)
        m.box([0, -0.034, -0.012], [0.044, 0.115, 0.054], "gun_black", bottom=True, bevel=0.012, shift=(0, 0.024))
        m.tube([0, 0.070, 0.16], [0, 0.070, 0.56], 0.028, "gun_black", 10)
        m.tube([0, 0.070, 0.46], [0, 0.070, 0.60], 0.042, "gunmetal", 10, bevel=0.007)
        m.tube([-0.045, -0.030, 0.135], [0.045, -0.030, 0.135], 0.070, "armour_grey", 12, bevel=0.010)
        m.box([0, 0.044, -0.180], [0.046, 0.100, 0.130], "armour_dark", bottom=True, bevel=0.014)
    return m


def summit_guard():
    """Pakistan: a guard of the high mountains, in a parka and a cap of rolled wool, with a tall pack, a rope, an ice axe and snow shoes."""
    m = Man(184)
    m.trousers("coat", "boots_brown", wide=1.10, tucked=0.30, folds=0.015, shaft="fur_pale", thigh=0.86)
    m.torso("coat", 1.08, 1.10, 0.017)
    skirt(m, [(0.74, 0.232, 0.205, -0.006), (0.86, 0.214, 0.180, -0.004), (0.95, 0.196, 0.158, 0.0)], "coat", 0.014, 0.14, lining="coat_dark")
    m.sleeves("coat", "glove_brown", wide=1.18, cuff="fur_pale", folds=0.016)
    m.belt("webbing_tan", 1.12, 0.995, "steel", 1.14)
    m.straps("webbing_tan", x=0.112, deep=1.16)
    with m.of(TORSO):    # a thick scarf in the colour of the side
        m.skin([[0, 1.445, -0.016], [0, 1.500, -0.010], [0, 1.555, -0.006], [0, 1.590, -0.006]], [(0.150, 0.128), (0.156, 0.142), (0.136, 0.136), (0.098, 0.106)], "team", 12, folds=0.014, far=(0, 1, 2, 3))
        m.around([[0.060, 1.46, 0.140], [0.078, 1.35, 0.172], [0.085, 1.20, 0.168]], [(0.042, 0.020), (0.050, 0.018), (0.054, 0.014)], "team", 8, folds=0.008)
        for x in (-0.100, 0.100):
            m.bag([x, 1.080, 0.158], (0.094, 0.110, 0.056), "webbing_tan", yaw(x * 3))
    m.face(beard="hair_black", hair="hair_black")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # the cap: flat, with a thick rolled rim
        m.skin([[0, 0.215, -0.006], [0, 0.262, -0.008], [0, 0.300, -0.010], [0, 0.312, -0.012]], [(0.112, 0.130), (0.128, 0.146), (0.122, 0.140), (0.070, 0.084)], "canvas", 14, 2.1, 0.004, True, far=(0, 1, 2, 3))
        t = np.linspace(0, 2 * np.pi, 13)
        m.hose([[0.122 * np.cos(a), 0.212 + 0.010 * np.sin(a) * -1, -0.006 + 0.142 * np.sin(a)] for a in t], 0.031, "canvas", 8)
        m.goggles("visor_amber", y=0.262, high=0.024, frame="gunmetal")
        badge(m, [0.0, 0.225, 0.160], (0, 0.2, 1), 0.020, "steel")
    pads(m, "team", 0.98, under="coat_dark")
    with m.of(PACK):
        m.box([0, 1.300, -0.285], [0.360, 0.560, 0.200], "webbing_tan", bottom=True, bevel=0.046)
        m.box([0, 1.590, -0.290], [0.375, 0.090, 0.225], "coat", bottom=True, bevel=0.030)
        m.box([0, 1.190, -0.410], [0.240, 0.240, 0.070], "webbing_tan", bottom=True, bevel=0.022)
        for side in (-1, 1):
            m.box([side * 0.205, 1.180, -0.280], [0.070, 0.260, 0.140], "webbing_tan", bottom=True, bevel=0.022)
            with m.baked():
                m.box([side * 0.095, 1.300, -0.392], [0.030, 0.560, 0.014], "leather_dark")
                m.box([side * 0.095, 1.420, -0.398], [0.044, 0.036, 0.014], "steel")
        m.skin([[-0.300, 1.700, -0.275], [-0.285, 1.700, -0.275], [0.285, 1.700, -0.275], [0.300, 1.700, -0.275]], [0.060, 0.086, 0.086, 0.060], "team", 10, toward=UP, ends=True, far=(0, 1, 2, 3), folds=0.005)
        with m.baked():
            for x in (-0.150, 0.150):
                m.skin([[x - 0.016, 1.700, -0.275], [x + 0.016, 1.700, -0.275]], [0.092, 0.092], "leather_dark", 14, toward=UP)
        t = np.linspace(0, 2 * np.pi, 13)    # the rope
        for k, (r, z) in enumerate(((0.108, -0.460), (0.100, -0.486))):
            m.hose([[r * np.cos(a), 1.380 + r * 1.15 * np.sin(a), z] for a in t], 0.022, "rope_tan", 6)
        m.tube([0.245, 1.020, -0.345], [0.225, 1.740, -0.345], 0.015, "timber_pale", 6)    # the axe
        m.solid([[[0.225, 1.760, -0.480], [0.225, 1.700, -0.340], [0.225, 1.755, -0.300], [0.225, 1.775, -0.225]], [[0.235, 1.775, -0.225], [0.235, 1.755, -0.300], [0.235, 1.700, -0.340], [0.235, 1.760, -0.480]]], "steel")
    with m.just(2), m.of(PACK):    # the other one carries snow shoes
        for x in (-0.09, 0.09):
            t = np.linspace(0, 2 * np.pi, 11)
            m.hose([[x + 0.075 * np.cos(a), 1.230 + 0.215 * np.sin(a), -0.468] for a in t], 0.013, "timber", 5)
    gear.rifle_new(m, long=1.12)
    return m


def bike(m):
    """A light electric bike. Its frame moves with FRONT, its wheels with WHEEL and WHEEL2."""
    rear, front, r = np.array([0, 0.37, -0.74]), np.array([0, 0.37, 0.86]), 0.37
    for bone, c in ((WHEEL, rear), (WHEEL2, front)):
        with m.of(bone):
            t = np.linspace(0, 2 * np.pi, 20, endpoint=False)
            ring = lambda rr, x: c + np.stack([np.full(20, x), rr * np.cos(t), rr * np.sin(t)], 1)
            with m.whole():
                m.cloth([ring(r * 0.80, 0.030), ring(r * 0.94, 0.056), ring(r, 0.030), ring(r, -0.030), ring(r * 0.94, -0.056), ring(r * 0.80, -0.030)], "rubber", 0, True, crease=50, far=(0, 1, 2, 3, 4, 5), coarse=list(range(0, 20, 2)))
                m.cloth([ring(r * 0.80, -0.030), ring(r * 0.72, 0.0), ring(r * 0.80, 0.030)], "team_plate", 0, True, crease=50, far=(0, 2), coarse=list(range(0, 20, 2)), inside=True)
            m.tube(c - [0.052, 0, 0], c + [0.052, 0, 0], 0.085, "gunmetal", 10, bevel=0.012)
            for a in np.arange(5) * 2 * np.pi / 5:
                d = np.array([0, np.cos(a), np.sin(a)])
                m.box(c + d * 0.185, [0.030, 0.050, 0.050], "steel") if False else m.tube(c + d * 0.070, c + d * 0.290, 0.017, "steel", 5)
            with m.baked():
                for a in np.arange(26) * 2 * np.pi / 26:
                    d = np.array([0, np.cos(a), np.sin(a)])
                    m.tube(c + d * r * 0.99 - [0.045, 0, 0], c + d * r * 0.99 + [0.045, 0, 0], 0.012, "rubber", 6)
    with m.of(FRONT):
        for side in (-1, 1):
            o = np.array([side, 0, 0])
            m.tube(rear + o * 0.080, [side * 0.075, 0.440, -0.180], 0.026, "gunmetal", 8)
            m.tube(front + o * 0.080, [side * 0.080, 0.960, 0.560], 0.026, "steel", 8)
            m.tube([side * 0.080, 0.610, 0.735], [side * 0.080, 0.960, 0.560], 0.036, "armour", 8, bevel=0.006)
            m.tube([side * 0.080, 1.005, 0.525], [side * 0.225, 1.050, 0.440], 0.018, "gunmetal", 6)
            m.tube([side * 0.225, 1.050, 0.440], [side * 0.405, 1.056, 0.395], 0.021, "gun_black", 8, bevel=0.004)
            m.tube([side * 0.080, 0.300, 0.030], [side * 0.270, 0.292, 0.040], 0.020, "steel", 6)
        m.box([0, 1.000, 0.530], [0.200, 0.060, 0.090], "gunmetal", bottom=True, bevel=0.012)
        m.skin([[0, 0.300, 0.020], [0, 0.340, 0.020], [0, 0.560, 0.045], [0, 0.640, 0.060]], [(0.085, 0.170), (0.110, 0.210), (0.110, 0.235), (0.085, 0.200)], "armour_dark", 10, 3.2, ends=True, far=(0, 1, 2, 3))    # the battery
        m.box([0, 0.450, 0.040], [0.232, 0.150, 0.200], "gunmetal", bottom=True, bevel=0.014)
        for x in (-0.117, 0.117):
            m.box([x, 0.450, 0.040], [0.004, 0.040, 0.140], "glow_blue")
        m.skin([[0, 0.700, 0.500], [0, 0.770, 0.380], [0, 0.785, 0.180], [0, 0.735, 0.030], [0, 0.735, -0.020]], [(0.060, 0.075), (0.115, 0.095), (0.125, 0.080), (0.080, 0.050), (0.060, 0.040)], "team_plate", 10, 2.6, toward=UP, ends=True, far=(0, 1, 2, 4))
        m.skin([[0, 0.745, 0.040], [0, 0.775, -0.100], [0, 0.785, -0.330], [0, 0.840, -0.580], [0, 0.880, -0.700]], [(0.080, 0.045), (0.120, 0.045), (0.130, 0.045), (0.090, 0.034), (0.050, 0.016)], "leather_dark", 10, 2.6, toward=UP, ends=True, far=(0, 1, 2, 4))
        m.tube([0, 0.700, -0.240], [0, 0.480, -0.420], 0.040, "steel", 8, bevel=0.006)
        for c, a0, a1 in ((front, 0.35, 2.10), (rear, 0.10, 1.75)):    # mudguards
            a = np.linspace(a0, a1, 6)
            rows = [[c + [x, 0.425 * np.sin(b), 0.425 * np.cos(b)] for b in a] for x in (-0.075, 0.075)]
            m.cloth(rows, "coat_plate", 0, False, far=(0, 1), coarse=[0, 2, 3, 5])
            m.cloth([[p * [1, 1, 1] - (p - c) * [0, 0.02, 0.02] for p in row] for row in rows[::-1]], "gun_black", 0, False, far=(0, 1), coarse=[0, 2, 3, 5])
        m.plate([0, 0.870, 0.690], [0.110, 0.120, 0.060], "team_plate", (0, 0.25, 1), 2.6)
        m.disc([0, 0.870, 0.7215], [0, 0.25, 1], 0.060, "glow_white", 12)
        for side in (-1, 1):    # bags at the back
            m.box([side * 0.170, 0.640, -0.560], [0.120, 0.240, 0.300], "coat", bottom=True, bevel=0.030)
            m.box([side * 0.234, 0.660, -0.560], [0.020, 0.120, 0.180], "webbing", bottom=True, bevel=0.008)


def wind_rider():
    """Ukraine: a rider on a silent electric bike with a charge in the raised hand, and a scarf that flies behind."""
    m = Man(185, 1024)
    m.trousers("coat", "boots", wide=1.0, knee="armour_grey", shin="armour_grey", folds=0.012)
    m.torso("coat", 1.0)
    m.sleeves("coat", "glove", wide=1.04, forearm="armour_grey", elbow="armour_dark")
    m.belt()
    vest(m, plate="armour_grey", pouches=3)
    m.face(mask="cloth")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.helmet("armour_grey", 0.140, 0.164, 0.316, 0.198, 0.075, 0.090, flat=0.62)
        m.band("team_plate", 0.040, 0.322, 0.168, flat=0.62, low=0.140)
        m.cloth([[[r * 0.122 * np.sin(a), y, -0.004 + d * np.cos(a)] for a in np.linspace(-0.95, 0.95, 7)] for r, y, d in ((1.10, 0.222, 0.160), (1.12, 0.234, 0.232))], "armour_grey", 0, False, far=(0, 1))
        m.goggles("visor_amber", y=0.150, high=0.034)
    pads(m, size=0.98)
    with m.of(CLOAK), m.whole():    # the scarf
        for side in (-1, 1):
            rows = [[[side * 0.055 + w * s + 0.03 * np.sin(k * 1.4 + side), y + 0.018 * np.sin(k * 1.9), z] for s in (-1, 0, 1)] for k, (y, z, w) in enumerate(((1.545, -0.105, 0.045), (1.470, -0.210, 0.058), (1.385, -0.330, 0.066), (1.310, -0.460, 0.072), (1.250, -0.600, 0.070)))]
            m.ribbon(rows, "team", 0.008, far=(0, 2, 4))
    with m.of(TORSO):
        m.skin([[0, 1.460, -0.020], [0, 1.515, -0.014], [0, 1.560, -0.012]], [(0.132, 0.118), (0.132, 0.128), (0.108, 0.112)], "team", 12, folds=0.012, far=(0, 1, 2))
    gear.pack(m, (0.26, 0.26, 0.11), "webbing", (0, 1.34, -0.215), pockets=False, lid="armour_dark")
    bike(m)
    with m.held():    # the charge
        m.lathe([0, 0, 0], [(0.030, -0.130), (0.052, -0.105), (0.052, 0.040), (0.066, 0.055), (0.066, 0.105), (0.034, 0.130)], ["gunmetal", "olive", "olive", "team_plate", "gunmetal"], 10)
        m.ball([0, 0.142, 0], 0.024, "glow_amber", 8, 5)
        m.tube([0, 0.005, 0], [0, 0.035, 0], 0.056, "warhead", 10)
    return m


def frost_walker():
    """Russia: a thick white suit with a collar of fur and a round window, a tank of cold on the back, and a gun with a mouth like a horn."""
    m = Man(186)
    suit(m, "coat_quilt", 1.24, 1.28, "boots_brown", "leather_dark", 0.020)
    for side, bone in ((1, SHIN_L), (-1, SHIN_R)):
        k = m.bones.knee * [side, 1, 1]
        with m.of(bone):    # boots of felt with fur
            m.skin([k + [0, -0.250, -0.018], k + [0, -0.205, -0.016], k + [0, -0.165, -0.014]], [(0.106, 0.112), (0.122, 0.128), (0.108, 0.114)], "fur", 10, folds=0.012, far=(0, 1, 2))
    with m.of(TORSO):
        m.skin([[0, 0.965, 0], [0, 1.045, 0]], [(0.232, 0.182), (0.226, 0.178)], "leather", 16, 2.4, far=(0, 1))
        m.box([0, 1.005, 0.184], [0.090, 0.075, 0.026], "brass", bottom=True, bevel=0.010)
        for y in (1.125, 1.235, 1.345):    # quilted in rings
            with m.baked():
                t = np.linspace(0, 2 * np.pi, 26)
                m.hose([[0.222 * np.sign(np.cos(a)) * abs(np.cos(a)) ** 0.8, y, 0.170 * np.sign(np.sin(a)) * abs(np.sin(a)) ** 0.8] for a in t], 0.008, "gap", 6)
        m.skin([[0, 1.440, -0.012], [0, 1.490, -0.006], [0, 1.560, -0.004], [0, 1.600, -0.004]], [(0.205, 0.168), (0.222, 0.190), (0.206, 0.186), (0.160, 0.152)], "fur", 16, folds=0.020, far=(0, 1, 2, 3))
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.skin([[0, 0.000, -0.010], [0, 0.070, -0.012], [0, 0.165, -0.014], [0, 0.250, -0.018], [0, 0.310, -0.022], [0, 0.330, -0.022]], [(0.140, 0.140), (0.162, 0.168), (0.166, 0.174), (0.138, 0.146), (0.076, 0.084), (0.020, 0.022)], "coat_quilt", 14, 2.1, 0.010, True, far=(0, 1, 2, 3, 5))
        c, d = np.array([0, 0.145, 0.135]), unit([0, 0.0, 1])
        t = np.linspace(0, 2 * np.pi, 15)
        m.hose([c + [0.122 * np.cos(a), 0.122 * np.sin(a), -0.006] for a in t], 0.038, "fur", 7)
        with m.just(1):
            m.around([[0, 0.335, -0.02], [0, 0.352, -0.02]], [0.030, 0.024], "fur", 8)
        m.tube(c - d * 0.02, c + d * 0.030, 0.100, "brass", 14, bevel=0.010)
        m.disc(c + d * 0.0305, d, 0.084, "pane_ice", 14)
        m.band("team", 0.052, 0.338, 0.166, start=-0.75, end=1.35, middle=-0.014, flat=0.62, low=0.120)
    shoulders(m, "team", 1.20)
    with m.of(PACK):
        m.box([0, 1.250, -0.260], [0.360, 0.380, 0.120], "warm_steel", bottom=True, bevel=0.022)
        y, z = 1.400, -0.385
        m.skin([[-0.380, y, z], [-0.345, y, z], [-0.290, y, z], [0.290, y, z], [0.345, y, z], [0.380, y, z]], [0.040, 0.105, 0.132, 0.132, 0.105, 0.040], "armour", 14, toward=UP, ends=True, far=(0, 2, 3, 5))
        for x in (-0.235, 0.235):
            m.tube([x - 0.022, y, z], [x + 0.022, y, z], 0.138, "warm_steel", 14)
        m.tube([-0.100, y, z], [0.100, y, z], 0.136, "team_plate", 14)
        for x, l in ((-0.31, 0.10), (-0.17, 0.15), (-0.14, 0.08), (0.15, 0.13), (0.19, 0.08), (0.30, 0.11)):    # ice hangs from it
            m.tube([x, y - 0.122, z], [x, y - 0.130 - l, z], 0.020, "pane_ice", 5, thin=0.002)
        m.hose([[0.100, 1.12, -0.310], [-0.190, 1.02, -0.250], [-0.310, 1.02, -0.060], [-0.300, 1.04, 0.040]], 0.028, "glow_blue", 6)
        for x in (-0.10, 0.0, 0.10):
            m.disc([x, 1.170, -0.3215], [0, 0, -1], 0.030, "bone", 10)
    gear.cold_gun(m)
    return m


def drum(m, c, way, r, deep, body="leather_red", skin="bone"):
    """A drum with a rim of brass and studs. way: where its skin looks."""
    c, d = np.asarray(c, float), unit(way)
    m.skin([c - d * deep / 2, c - d * deep * 0.25, c + d * deep * 0.25, c + d * deep / 2], [r * 0.94, r * 1.06, r * 1.06, r * 0.94], body, 16, toward=UP if abs(d[1]) < 0.9 else (0, 0, 1.0), far=(0, 1, 2, 3))
    for s in (-1, 1):
        e = c + d * s * deep / 2
        m.tube(e - d * 0.020, e + d * 0.020, r * 1.0, "brass", 16, bevel=0.008)
        m.disc(e + d * s * 0.0205, d * s, r * 0.90, skin, 16)
        m.disc(e + d * s * 0.0215, d * s, r * 0.40, "team_plate", 14)
    side = unit(np.cross(d, UP if abs(d[1]) < 0.9 else [0, 0, 1.0]))
    other = np.cross(d, side)
    with m.baked():
        for a in np.linspace(0, 2 * np.pi, 18, endpoint=False):
            for s in (-0.36, 0.36):
                m.ball(c + d * deep * s + (side * np.cos(a) + other * np.sin(a)) * r * 1.045, 0.016, "brass", 8, 5)


def thunder_drummer():
    """China: a great red drum before the chest and two more high over the shoulders, with ribbons in the colour of the side."""
    m = Man(187)
    m.trousers("coat", "boots_black", wide=1.06, tucked=0.40, folds=0.015, thigh=0.86)
    m.torso("coat", 1.03, 1.03)
    skirt(m, [(0.60, 0.250, 0.224, -0.012), (0.78, 0.222, 0.190, -0.008), (0.92, 0.192, 0.154, -0.004), (1.02, 0.180, 0.140, 0.0)], "coat", 0.014, 0.35, lining="leather_red", edge="brass")
    m.sleeves("coat", "glove_brown", wide=1.10, bare=0.45, forearm="leather", folds=0.014)
    m.belt("team", 1.04, 1.020, "brass", 1.04, 0.040)
    m.straps("leather_dark", x=0.112, deep=1.06)
    m.face(hair="hair_black", stern=0.7)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        t = np.linspace(0, 2 * np.pi, 13)[:-1]
        m.cloth([[[0.106 * np.sin(a), y, -0.006 + 0.124 * np.cos(a)] for a in t] for y in (0.186, 0.240)], "team", 0.004, True, far=(0, 1))
        for side in (-1, 1):    # its ends
            m.around([[side * 0.015, 0.212, -0.128], [side * 0.050, 0.150, -0.190], [side * 0.075, 0.040, -0.230]], [(0.022, 0.006), (0.030, 0.006), (0.034, 0.005)], "team", 6)
        m.ball([0, 0.300, -0.050], [0.042, 0.042, 0.042], "hair_black", 8, 5, folds=0.004)
    pads(m, "team", 0.98, under="leather_dark")
    with m.of(CHEST):
        drum(m, (0, 1.060, 0.415), (0, 0.72, 0.42), 0.315, 0.270)
        for side in (-1, 1):
            m.tube([side * 0.180, 1.270, 0.130], [side * 0.270, 1.150, 0.340], 0.018, "leather_dark", 5)
    with m.of(PACK):
        m.box([0, 1.260, -0.210], [0.300, 0.380, 0.060], "timber_red", bottom=True, bevel=0.012)
        for side in (-1, 1):
            m.tube([side * 0.130, 1.060, -0.235], [side * 0.150, 1.760, -0.260], 0.024, "timber_red", 6)
            m.hose([[side * 0.150, 1.660, -0.255], [side * 0.260, 1.700, -0.260], [side * 0.320, 1.790, -0.250]], 0.022, "timber_red", 6)
            drum(m, (side * 0.345, 1.920, -0.240), (side * 0.18, 0.50, 0.80), 0.200, 0.170)
            m.ball([side * 0.150, 1.790, -0.260], 0.034, "brass", 8, 5)
        m.tube([-0.160, 1.700, -0.258], [0.160, 1.700, -0.258], 0.022, "timber_red", 6)
    with m.of(CLOAK), m.whole():    # two ribbons
        for side in (-1, 1):
            rows = [[[side * (0.150 + 0.05 * k) + w * s, y, z - 0.012 * np.sin(k * 2.0)] for s in (-1, 1)] for k, (y, z, w) in enumerate(((1.700, -0.285, 0.036), (1.480, -0.360, 0.044), (1.240, -0.420, 0.050), (1.000, -0.460, 0.052)))]
            m.ribbon(rows, "team", 0.006, far=(0, 1, 3))
    for what in (WEAPON, ITEM):
        with m.held(what):
            m.tube([0, 0, -0.080], [0, 0.010, 0.300], 0.017, "timber_pale", 6, thin=0.012)
            m.ball([0, 0.012, 0.320], [0.040, 0.040, 0.048], "leather_red", 8, 6)
            m.tube([0, 0, -0.050], [0, 0, 0.050], 0.022, "team", 6)
    return m


def sand_conjurer():
    """Egypt: a traveller of the desert in a long coat, with a wide hat against the sun, scarves in the wind, and a staff with a turning fan of brass."""
    m = Man(188)
    m.trousers("canvas", "boots_brown", wide=1.0, tucked=0.30, folds=0.014, thigh=0.86)
    m.torso("coat", 0.98, 1.0, 0.012)
    skirt(m, [(0.15, 0.370, 0.340, -0.035), (0.42, 0.305, 0.275, -0.024), (0.70, 0.240, 0.212, -0.014), (0.90, 0.192, 0.158, -0.004), (1.02, 0.182, 0.143, 0.0)], "coat", 0.022, 0.20, sides=19, lining="canvas", edge="brass", waves=0.05)
    m.sleeves("coat", "skin", wide=1.16, cuff="team", folds=0.016)
    m.belt("team", 1.03, 1.020, "brass", 1.07, 0.050)
    with m.of(TORSO):
        m.around([[0.060, 1.000, 0.145], [0.075, 0.880, 0.172], [0.085, 0.700, 0.192]], [(0.036, 0.012), (0.044, 0.010), (0.048, 0.008)], "team", 6)
        m.skin([[0, 1.430, -0.020], [0, 1.490, -0.012], [0, 1.560, -0.008], [0, 1.610, -0.006]], [(0.176, 0.140), (0.170, 0.150), (0.136, 0.138), (0.104, 0.112)], "team", 14, folds=0.016, far=(0, 1, 2, 3))
        for side in (-1, 1):
            m.tube([side * 0.150, 1.350, 0.120], [side * -0.140, 1.090, 0.142], 0.014, "leather", 5) if side > 0 else None
        m.bag([-0.180, 0.985, 0.060], (0.110, 0.140, 0.070), "leather", yaw(-0.9))
        for k in range(3):    # three small bottles of sand
            m.tube([0.100 + 0.040 * k, 1.030, 0.140 - 0.022 * k], [0.100 + 0.040 * k, 1.100, 0.145 - 0.022 * k], 0.017, ("glow_amber", "canvas", "glow_amber")[k], 6)
    m.face(beard="hair_grey", hair=None)
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        with m.turned([0, 0.205, -0.006], pitch(-0.06)):    # the hat: straw and cloth, with a band
            t = np.linspace(0, 2 * np.pi, 20, endpoint=False)
            ring = lambda r, y: np.stack([r * np.cos(t), np.full(20, y) + (0.024 * np.cos(2 * t) if r > 0.2 else 0), r * np.sin(t)], 1)
            with m.whole():
                m.cloth([ring(0.330, 0.000), ring(0.225, 0.022), ring(0.122, 0.034), ring(0.112, 0.105), ring(0.078, 0.215), ring(0.018, 0.300)], "coat_pale", 0.003, True, True, crease=50, far=(0, 2, 3, 5))
                m.cloth([ring(0.116, 0.018), ring(0.225, 0.012), ring(0.330, -0.008)], "canvas", 0, True, crease=80, far=(0, 2), inside=False)
            m.cloth([ring(0.124, 0.030), ring(0.119, 0.082)], "team", 0.003, True, far=(0, 1))
            m.hose([*ring(0.330, -0.004), ring(0.330, -0.004)[0]], 0.010, "brass", 5)
    with m.of(CLOAK), m.whole():    # two long scarves that the wind takes
        for side, long in ((-1, 1.0), (1, 0.82)):
            rows = [[[side * (0.070 + 0.055 * k) + w * s, y, z] for s in (-1, 0, 1)] for k, (y, z, w) in enumerate(((1.500, -0.130, 0.050), (1.360, -0.240 * long - 0.02, 0.070), (1.180, -0.350 * long, 0.082), (0.980, -0.440 * long, 0.090), (0.760, -0.540 * long, 0.086)))]
            m.ribbon(rows, "team", 0.012, far=(0, 2, 4), long=1)
    with m.held():
        m.tube([0, -1.10, 0], [0, 1.24, 0], 0.019, "timber", 8)
        m.tube([0, -1.115, 0], [0, -1.02, 0], 0.026, "brass", 8)
        m.tube([0, -0.09, 0], [0, 0.09, 0], 0.025, "leather", 8)
        t = np.linspace(0, 2 * np.pi, 17)
        c = np.array([0, 1.240, 0.050])
        with m.only(0, 1):
            m.hose([c + [0.275 * np.cos(a), 0.275 * np.sin(a), 0] for a in t], 0.016, "brass", 6)
        m.hoop(c, 0.275, 0.034, "brass")
        m.tube(c - [0, 0, 0.07], c + [0, 0, 0.03], 0.034, "brass", 10, bevel=0.007)
        with m.of(WHEEL), m.whole():
            for k in range(6):
                with m.turned(c, roll(k * np.pi / 3)):
                    blade = np.array([[-0.020, 0.030, 0.012], [0.028, 0.040, -0.012], [0.062, 0.235, -0.020], [-0.050, 0.245, 0.018]])
                    kit_face(m, blade, "brass" if k % 2 else "team_plate")
                    kit_face(m, blade[::-1] - [0, 0, 0.006], "brass" if k % 2 else "team_plate")
            m.ball(c + [0, 0, 0.012], [0.040, 0.040, 0.034], "glow_amber", 8, 5)
    return m


def kit_face(m, points, material):
    import kit
    kit.Forge.face(m, points, material)


def mole():
    """North Korea: a digger in a leather coat, with a great drill before him, a helmet with a lamp, and an engine on the back."""
    m = Man(189)
    m.trousers("coat", "boots_brown", wide=1.14, tucked=0.34, folds=0.016, knee="leather")
    m.torso("coat", 1.08, 1.08, 0.015)
    m.sleeves("coat", "leather_dark", wide=1.18, cuff="leather", folds=0.015)
    m.belt("leather_dark", 1.10, 1.005, "brass", 1.12, 0.036)
    with m.of(TORSO):
        m.skin([[0, 1.090, 0.0], [0, 1.200, 0.0], [0, 1.330, -0.002], [0, 1.430, -0.012]], [(0.186, 0.146), (0.192, 0.152), (0.216, 0.162), (0.200, 0.140)], "leather", 14, 2.6, 0.006, far=(0, 2, 3))
        for side in (-1, 1):
            m.bag([side * 0.105, 1.110, 0.160], (0.100, 0.120, 0.052), "leather_dark", yaw(side * 0.3))
    with m.of(CHEST):
        m.plate([0, 1.320, 0.158], [0.120, 0.090, 0.030], "team_plate", (0, 0.05, 1), 3.0)
    m.straps("leather_dark", x=0.114, deep=1.14)
    m.face(mask="cloth")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):
        m.helmet("team_plate", 0.146, 0.168, 0.320, 0.200, 0.130, 0.150, brim=0.036, flat=0.60, rim="brass")
        m.tube([0, 0.258, 0.130], [0, 0.270, 0.205], 0.056, "brass", 12, bevel=0.010)
        m.disc([0, 0.2702, 0.2065], [0, 0.16, 1], 0.045, "glow_white", 12)
        for x in (-0.044, 0.044):
            m.tube([x, 0.148, 0.090], [x * 1.08, 0.148, 0.130], 0.038, "brass", 10, bevel=0.007)
            m.disc([x * 1.08, 0.148, 0.1315], [0, 0, 1], 0.030, "visor_amber", 10)
    shoulders(m, "team", 1.10)
    with m.of(PACK):    # the engine, with two chimneys
        m.box([0, 1.250, -0.285], [0.380, 0.420, 0.210], "warm_steel", bottom=True, bevel=0.030)
        m.box([0, 1.300, -0.3965], [0.280, 0.170, 0.020], "gun_black", bottom=True, bevel=0.006)
        with m.baked():
            for k in range(5):
                m.box([0, 1.235 + 0.033 * k, -0.410], [0.260, 0.013, 0.014], "warm_steel")
        m.box([0, 1.115, -0.400], [0.240, 0.090, 0.030], "team_plate", bottom=True, bevel=0.010)
        for side in (-1, 1):
            m.tube([side * 0.135, 1.44, -0.300], [side * 0.150, 1.830, -0.320], 0.034, "gun_black", 8)
            m.tube([side * 0.150, 1.800, -0.319], [side * 0.152, 1.870, -0.322], 0.046, "copper", 8, bevel=0.006)
            m.disc([side * 0.152, 1.8705, -0.322], [0, 1, 0], 0.034, "gun_black", 8)
            m.tube([side * 0.195, 1.10, -0.290], [side * 0.195, 1.38, -0.290], 0.046, "brass", 8, bevel=0.012)
        m.tube([0, 1.46, -0.260], [0, 1.50, -0.260], 0.080, "brass", 12, bevel=0.010)
        m.hose([[-0.150, 1.08, -0.300], [-0.300, 1.02, -0.170], [-0.320, 1.03, 0.000]], 0.030, "leather_dark", 6)
    with m.held():
        m.box([0, 0.075, 0.03], [0.150, 0.170, 0.300], "warm_steel", bottom=True, bevel=0.030)
        m.box([0, 0.165, 0.02], [0.090, 0.030, 0.220], "team_plate", bottom=True, bevel=0.010)
        m.box([0, -0.040, -0.015], [0.048, 0.110, 0.056], "timber", bottom=True, bevel=0.012)
        m.tube([0, 0.075, 0.17], [0, 0.075, 0.42], 0.092, "copper", 12, bevel=0.012)
        m.box([0, -0.030, 0.300], [0.042, 0.110, 0.048], "timber", bottom=True, bevel=0.012)
        with m.baked():
            for z in (0.20, 0.25, 0.30, 0.35, 0.40):
                m.tube([0, 0.075, z - 0.008], [0, 0.075, z + 0.008], 0.099, "brass", 16)
        with m.of(WHEEL), m.whole():    # the drill: a cone with a blade wound around it
            c = np.array([0, 0.075, 0.0])
            m.lathe_ahead(c, [(0.120, 0.44), (0.150, 0.47), (0.128, 0.62), (0.090, 0.82), (0.045, 1.00), (0.006, 1.10)], "warm_steel", 14)
            a = np.linspace(0, 2 * np.pi * 3.1, 32)
            z = 0.48 + 0.56 * a / a[-1]
            r = np.interp(z, [0.47, 0.62, 0.82, 1.00, 1.10], [0.150, 0.128, 0.090, 0.045, 0.006])
            put = lambda rr, dz: c + np.stack([rr * np.cos(a), rr * np.sin(a), z + dz], 1)
            m.cloth([put(r * 0.96, 0.028), put(r + 0.034, 0.004), put(r * 0.96, -0.028)], "steel", 0, False, crease=20, far=(0, 1, 2), coarse=list(range(0, 32, 2)) + [31])
    return m


def falconer():
    """Iran: a woman in a long field coat and a scarf, with a falcon of steel and glass on the raised arm."""
    m = Man(190)
    m.trousers("coat_dark", "boots_brown", wide=0.94, tucked=0.42, folds=0.012, thigh=0.86)
    m.torso("coat", 0.94, 0.98, 0.011)
    skirt(m, [(0.26, 0.312, 0.285, -0.030), (0.50, 0.262, 0.236, -0.020), (0.74, 0.216, 0.190, -0.012), (0.90, 0.184, 0.152, -0.004), (1.02, 0.174, 0.138, 0.0)], "coat", 0.018, 0.22, sides=19, lining="team", edge="brass", waves=0.03)
    m.sleeves("coat", "glove_brown", wide=0.98, cuff="team", folds=0.011)
    with m.of(FORE_L):    # the long glove for the bird
        b = m.bones
        at = lambda t: b.elbow + (b.wrist - b.elbow) * t
        m.skin([at(0.08), at(0.30), at(0.98)], [(0.082, 0.082), (0.078, 0.078), (0.058, 0.058)], "leather", 10, folds=0.004, far=(0, 2))
    m.belt("leather", 0.99, 1.020, "brass", 1.04, 0.030)
    with m.of(TORSO):
        m.tube([0.140, 1.400, 0.110], [-0.150, 1.060, 0.118], 0.018, "leather", 6)
        m.bag([-0.175, 0.985, 0.045], (0.080, 0.140, 0.120), "leather", yaw(-1.2))
        with m.baked():
            m.hose([[0.022, y, z] for y, z in ((1.05, 0.130), (1.18, 0.135), (1.30, 0.142), (1.42, 0.124))], 0.006, "coat", 6)
            for y, z in ((1.09, 0.131), (1.19, 0.136), (1.29, 0.142), (1.39, 0.134)):
                m.ball([0.050, y, z - 0.002], [0.010, 0.010, 0.007], "brass", 8, 5)
    m.face(ears=False, brows="hair_black")
    with m.of(HEAD), m.turned(m.bones.neck, np.eye(3)):    # the scarf frames the face
        t = np.linspace(0, 2 * np.pi, 16, endpoint=False) + np.pi / 16
        rows = []
        for f in np.linspace(0, 1, 6):
            ring = []
            for a in t:
                # From the opening around the face to the back of the head.
                x, y = 0.082 * np.cos(a), 0.132 + 0.108 * np.sin(a)
                grow = np.sin(np.pi * (0.10 + 0.40 * f)) if f < 0.7 else np.cos((f - 0.7) / 0.3 * np.pi / 2 * 0.99) ** 0.6
                ring.append([1.32 * np.cos(a) * 0.082 * (0.72 + 0.40 * grow) if f < 0.7 else 0.108 * np.cos(a) * grow, 0.140 + 0.118 * np.sin(a) * (0.82 + 0.38 * grow) if f < 0.7 else 0.150 + 0.140 * np.sin(a) * grow, 0.086 - 0.215 * f])
            rows.append(ring)
        m.cloth(rows, "team", 0.007, True, "team", crease=80, far=(0, 1, 3, 5))
        m.skin([[0, -0.085, 0.004], [0, -0.030, 0.008], [0, 0.040, 0.012]], [(0.128, 0.112), (0.106, 0.112), (0.078, 0.098)], "team", 14, folds=0.010, far=(0, 1, 2))
        # A field cap over it, with a peak.
        m.skin([[0, 0.226, -0.010], [0, 0.290, -0.014], [0, 0.318, -0.018]], [(0.118, 0.134), (0.116, 0.130), (0.090, 0.104)], "coat", 14, 2.2, 0.003, True, far=(0, 1, 2))
        m.cloth([[[r * np.sin(a), y, -0.006 + d * np.cos(a)] for a in np.linspace(-0.95, 0.95, 7)] for r, y, d in ((0.112, 0.240, 0.132), (0.120, 0.222, 0.196))], "coat", 0, False, far=(0, 1))
    pads(m, "team", 0.88, under="coat_dark")
    with m.of(CLOAK), m.whole():    # the end of the scarf on the back
        rows = [[[0.020 + w * s, y, z] for s in (-1, 0, 1)] for y, z, w in ((1.535, -0.110, 0.070), (1.380, -0.165, 0.092), (1.180, -0.185, 0.100), (0.980, -0.200, 0.092))]
        m.ribbon(rows, "team", 0.010, far=(0, 1, 3), long=1)
    with m.held(ITEM):    # the falcon: it looks ahead, y is up
        with m.only(2, 3), m.whole():    # from above one sees that it is a bird. Wider ones were taken for planks
            for side in (-1, 1):
                wing = [np.array(p) for p in ([0.03 * side, 0.27, 0.10], [0.34 * side, 0.32, 0.02], [0.28 * side, 0.31, -0.15], [0.03 * side, 0.25, -0.12])][::side]
                m.solid([wing], "eye_clear")
                m.solid([[p - [0, 0.012, 0] for p in wing[::-1]]], "armour_grey")
        m.skin([[0, 0.060, -0.110], [0, 0.105, -0.080], [0, 0.185, -0.010], [0, 0.255, 0.050], [0, 0.300, 0.080]], [(0.028, 0.022), (0.056, 0.050), (0.074, 0.070), (0.056, 0.056), (0.034, 0.036)], "armour", 10, ends=True, far=(0, 1, 2, 3, 4))
        m.ball([0, 0.330, 0.100], [0.046, 0.046, 0.056], "armour_grey", 10, 6)
        m.tube([0, 0.326, 0.145], [0, 0.300, 0.192], 0.019, "brass", 6, thin=0.003)
        for side in (-1, 1):
            m.disc([side * 0.0415, 0.340, 0.125], [side, 0.1, 0.55], 0.014, "glow_amber", 8)
            m.tube([side * 0.028, 0.110, -0.030], [side * 0.030, 0.010, 0.010], 0.013, "brass", 6)
            m.box([side * 0.030, 0.008, 0.030], [0.028, 0.018, 0.070], "brass", bottom=True, bevel=0.005)
        m.plate([0, 0.200, 0.066], [0.046, 0.060, 0.022], "glow_blue", (0, 0.5, 1))
        for k in range(-1, 2):    # its tail
            feather = np.array([[0.012 * k + 0.018, 0.095, -0.095], [0.052 * k + 0.026, 0.020, -0.330], [0.052 * k - 0.026, 0.020, -0.330], [0.012 * k - 0.018, 0.095, -0.095]])
            kit_face(m, feather, "team_plate" if k == 0 else "armour_grey")
            kit_face(m, feather[::-1] - [0, 0.008, 0], "armour_grey")
        for side, bone in ((1, WHEEL), (-1, WHEEL2)):    # wings of plates like feathers
            with m.of(bone), m.whole():
                o = np.array([0.055 * side, 0.235, 0.0])
                m.skin([o, o + [side * 0.160, 0.015, 0.030], o + [side * 0.330, 0.0, 0.010]], [(0.020, 0.030), (0.015, 0.024), (0.009, 0.013)], "gunmetal", 6, ends=True, far=(0, 1, 2))
                for k in range(8):
                    a, b2 = 0.02 + 0.038 * k, 0.02 + 0.038 * (k + 1.12)
                    z = 0.028 - 0.0008 * k * k
                    long = 0.150 + 0.022 * k - 0.0012 * k * k
                    lean = 0.030 * k
                    quad = [[a, 0.004 + 0.002 * k, z], [b2, 0.004 + 0.002 * k, z], [b2 + lean, -0.006, z - long], [a + lean + 0.006, -0.006, z - long * 0.97]]
                    quad = [o + np.array(p) * [side, 1, 1] for p in quad]
                    paint = "team_plate" if k >= 5 else "armour" if k % 2 else "armour_grey"
                    kit_face(m, quad if side > 0 else quad[::-1], paint)
                    kit_face(m, [p - [0, 0.009, 0] for p in (quad[::-1] if side > 0 else quad)], paint)
    with m.held():    # a whistle and a lure at the belt
        m.tube([0, 0, -0.030], [0, 0, 0.050], 0.014, "brass", 6)
    return m


def clay_guard():
    """China: a guard of fired clay, taller and wider than a man, with a crossbow of bronze. Scales, a topknot, a calm face."""
    b = Bones(1.20)
    m = Man(180, bones=b)
    m.dusty = True
    m.trousers("clay", "clay_dark", wide=1.34, tucked=0.22, folds=0.006, sole="clay_dark", shin="clay_dark")
    m.torso("clay", 1.22, 1.20, 0.004)
    skirt(m, [(0.52, 0.310, 0.275, -0.010), (0.70, 0.286, 0.246, -0.006), (0.88, 0.250, 0.206, -0.002), (1.02, 0.222, 0.172, 0.0)], "clay", 0.010, 0.10, lining="clay_dark")
    m.sleeves("clay", "clay", wide=1.34, folds=0.007, shoulder=1.14)
    # The armour: rows of plates, each tied with cords.
    with m.of(TORSO):
        m.skin([[0, 0.985, 0.0], [0, 1.10, 0.0], [0, 1.26, 0.0], [0, 1.40, -0.006], [0, 1.480, -0.012]], [(0.236, 0.186), (0.228, 0.180), (0.258, 0.196), (0.252, 0.184), (0.170, 0.130)], "clay_dark", 16, 2.7, far=(0, 2, 3, 4))
        with m.baked():
            for j, (y, w, d) in enumerate(((1.030, 0.236, 0.186), (1.100, 0.234, 0.184), (1.170, 0.244, 0.190), (1.240, 0.256, 0.197), (1.310, 0.260, 0.198), (1.380, 0.254, 0.190))):
                for a in np.linspace(0, 2 * np.pi, 18, endpoint=False) + (j % 2) * np.pi / 18:
                    c, s = np.cos(a), np.sin(a)
                    p = np.array([w * np.sign(c) * abs(c) ** 0.74, y, d * np.sign(s) * abs(s) ** 0.74])
                    n = unit([c / w, 0.12, s / d])
                    with m.turned(p, facing(n)):
                        m.box([0, 0, 0.004], [0.072, 0.074, 0.020], "clay", bottom=True, bevel=0.006)
                        m.ball([0, 0.020, 0.016], 0.008, "team", 6, 4)
        m.skin([[0, 0.975, 0.0], [0, 1.020, 0.0]], [(0.246, 0.196), (0.242, 0.192)], "team", 16, 2.7, far=(0, 1))
        m.box([0, 0.998, 0.200], [0.080, 0.060, 0.022], "brass", bottom=True, bevel=0.008)
        m.skin([[0, 1.470, -0.012], [0, 1.540, -0.008], [0, 1.580, -0.006]], [(0.146, 0.128), (0.132, 0.130), (0.100, 0.104)], "team", 14, folds=0.010, far=(0, 1, 2))
    for side, bone in ((1, ARM_L), (-1, ARM_R)):    # broad plates over the shoulders
        f = np.array([side, 1, 1.0])
        a, d = b.arm * f, b.down * f
        out = unit([side * 0.80, 0.60, 0])
        with m.of(bone):
            for k, (along, paint) in enumerate(((-0.060, "clay_dark"), (0.020, "team_plate"), (0.105, "clay_dark"), (0.185, "team_plate"))):
                rows = [[a + d * (along + e) + out * (0.128 - 0.010 * k + lift) * np.cos(u) + np.array([0, 0, (0.150 - 0.008 * k) * np.sin(u)]) for u in np.linspace(-1.35, 1.35, 7)][::side] for e, lift in ((0.0, 0.0), (0.092, 0.012))]
                m.cloth(rows, paint, 0, False, crease=70, far=(0, 1), coarse=[0, 2, 4, 6])
                m.cloth([[p * 0.985 + a * 0.015 for p in row] for row in rows[::-1]], "clay_dark", 0, False, crease=70, far=(0, 1), coarse=[0, 3, 6])
    # A face of clay: calm, with a small beard and the hair tied up.
    m.face(skin="clay_pale", brows="clay_dark", hair="clay_dark")
    with m.of(HEAD), m.turned(b.neck, np.eye(3)):
        with m.baked():
            m.hose([[-0.050, 0.082, 0.092], [-0.024, 0.090, 0.112], [0, 0.088, 0.116], [0.024, 0.090, 0.112], [0.050, 0.082, 0.092]], 0.007, "clay_dark", 6)
            m.ball([0, 0.036, 0.104], [0.014, 0.024, 0.010], "clay_dark", 8, 5)
        m.skin([[0.022, 0.255, -0.030], [0.026, 0.310, -0.036], [0.030, 0.360, -0.040], [0.030, 0.385, -0.040]], [0.040, 0.052, 0.050, 0.024], "clay_dark", 10, ends=True, far=(0, 1, 3))
        m.tube([0.024, 0.285, -0.032], [0.026, 0.310, -0.034], 0.058, "team_plate", 10)
        m.tube([-0.060, 0.345, -0.040], [0.120, 0.345, -0.040], 0.009, "brass", 6)
    with m.held():    # the crossbow
        m.box([0, 0.045, 0.10], [0.056, 0.070, 0.62], "timber", bottom=True, bevel=0.014)
        m.box([0, -0.036, -0.012], [0.046, 0.120, 0.056], "timber", bottom=True, bevel=0.012, shift=(0, 0.024))
        m.box([0, 0.020, -0.240], [0.054, 0.120, 0.120], "timber", bottom=True, bevel=0.018)
        m.box([0, 0.092, 0.03], [0.064, 0.040, 0.140], "brass", bottom=True, bevel=0.010)
        for side in (-1, 1):
            m.skin([[side * 0.02, 0.060, 0.400], [side * 0.160, 0.062, 0.405], [side * 0.290, 0.066, 0.340], [side * 0.375, 0.070, 0.225]], [(0.020, 0.030), (0.018, 0.028), (0.014, 0.022), (0.008, 0.012)], "brass", 6, ends=True, toward=UP, far=(0, 1, 2, 3))
            m.tube([side * 0.372, 0.070, 0.230], [0, 0.086, 0.040], 0.005, "bone", 4)
        m.box([0, 0.060, 0.410], [0.074, 0.066, 0.040], "brass", bottom=True, bevel=0.008)
        m.tube([0, 0.092, 0.050], [0, 0.092, 0.560], 0.010, "timber_pale", 5)
        m.tube([0, 0.092, 0.550], [0, 0.092, 0.640], 0.022, "brass", 6, thin=0.002)
    return m


MEN = {"exo-ranger": exo_ranger, "blade-dancer": blade_dancer, "shield-bearer": shield_bearer, "summit-guard": summit_guard, "wind-rider": wind_rider, "frost-walker": frost_walker, "thunder-drummer": thunder_drummer,
       "sand-conjurer": sand_conjurer, "mole": mole, "falconer": falconer, "clay-guard": clay_guard}
