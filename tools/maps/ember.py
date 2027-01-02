"""
Ember Island, after the young volcanic islands of cold and warm seas. One island around one crater: black beaches, tongues of lava that
run down to the sea, bright moss on old ash, and hot springs with pale rims.

How the tide changes it: at Ebb the black beach is a ring road around the whole island, past the feet of the lava ridges, and the floor of
the crater carries tanks. At Flood the beach is under water. Then the four parts of the island are joined only over the passes of the
crater wall and by the ledge that runs around inside it, and ships sail through the gorge in the west up to the fortress.

The plan is drawn in rings: at(r, a) is a place r metres from the middle, a in degrees, 180 in the west and 270 in the north.
lay() then leans and bends all of it, and the crater is no circle: see wide().
"""
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "ember"
WIDE, HIGH = 1980, 1960
SEED = 7307
# Starts 3 and 4 held 3 to 5 vents at minute 10 where their neighbours held 7 or 8, and start 8 lost to 1 (docs/fair-countries.md). So vents of nobody lie near them now.
FAIRER = {"vents": {
    "Crater Vent": ("Valley Vent", (1525, 997)), "Sulphur Floor Vent": ("Fell Vent", (1357, 685)), "Gorge Mouth Vent": ("Headland Vent", (1309, 469)),
    "Steam Floor Vent": ("Village Vent", (1477, 709)), "Battery Vent": ("Quarry Vent", (637, 1093)),
}}
LOOK = {"sun": [-42, -66], "sun_colour": "fff0dc", "sun_energy": 2.0, "sky_top": "5c86a6", "sky_horizon": "dfe4e0", "exposure": 0.92, "saturation": 0.98, "snow": 0.0, "water": [0.86, 1.06, 1.04]}
MIDDLE_AT = (985, 975)


def wide(a):
    """How far out the crater reaches in each direction, as a part of its mean."""
    t = np.radians(a)
    return 1 + 0.13 * np.sin(2 * t + 0.7) + 0.09 * np.sin(3 * t + 2.1) + 0.04 * np.sin(5 * t + 4.0)


def lay(p):
    """The land leans and swings, so that no half looks like the other."""
    px, pz = p[0] - MIDDLE_AT[0], p[1] - MIDDLE_AT[1]
    x, z = 1.00 * px + 0.00 * pz, 0.02 * px + 0.98 * pz              
    x, z = x + 58 * math.sin(z / 470 + 0.6) - 33, z + 56 * math.sin(x / 430 - 0.9) + 44
    return (MIDDLE_AT[0] + x + 20 * math.sin(z / 190 + 2), MIDDLE_AT[1] + z + 18 * math.sin(x / 210 + 1), *p[2:])


def at(r, a, *more, crater=False):
    k = r * (float(wide(a)) if crater else 1)
    return lay((MIDDLE_AT[0] + k * math.cos(math.radians(a)), MIDDLE_AT[1] + k * math.sin(math.radians(a)), *more))


# ---- The plan ----

# The coast: metres from the middle for every few degrees. Lava has built headlands into the sea and the surf has cut coves between them.
COAST = [(0, 742), (6, 716), (13, 752), (22, 786), (30, 780), (36, 800), (41, 884), (46, 900), (50, 830), (57, 776), (66, 780), (73, 792), (79, 850), (84, 890), (90, 876), (95, 800), (102, 752), (110, 786), (118, 802), (125, 736), (132, 674), (140, 690), (149, 772), (158, 784), (166, 760), (172, 780), (178, 748),
         (183, 744), (187, 820), (190, 896), (194, 880), (198, 800), (206, 790), (214, 730), (222, 690), (229, 716), (236, 800), (243, 816), (252, 768), (260, 752), (268, 812), (275, 826), (282, 780), (290, 776), (298, 770), (306, 700), (313, 654), (320, 690), (328, 790), (337, 798), (346, 776), (353, 790)]
# A long broken arm in the south-west, a chain of stacks in the north-east, and a young cone in the south.
ISLETS = [[at(r, a) for r, a in line] for line in ([(1010, 141), (1060, 133), (1130, 131), (1190, 136), (1150, 141), (1080, 146), (1040, 152)], [(1060, 157), (1100, 153), (1120, 158), (1080, 163)], [(1090, 314), (1130, 310), (1160, 314), (1120, 319)], [(1080, 322), (1105, 320), (1112, 324), (1090, 327)], [(1200, 306), (1230, 305), (1224, 309)], [(930, 88), (975, 83), (1010, 89), (980, 96), (940, 95)], [(1150, 222), (1180, 219), (1190, 223), (1165, 226)])]
# The wall of the crater between its four passes, and the ridges of lava from it to the sea: metres from the middle, degrees, height, half the width. Nobody drives over them.
PASSES = (228, 318, 42, 134)
WALLS = [
    [(338, 239, 13, 26), (352, 247, 19, 44), (360, 257, 23, 54), (356, 268, 25, 60), (352, 280, 22, 52), (346, 292, 20, 46), (340, 302, 17, 38), (336, 308, 12, 24)],
    [(336, 328, 12, 24), (346, 336, 18, 42), (356, 347, 21, 50), (360, 358, 24, 56), (354, 9, 22, 52), (346, 20, 18, 42), (338, 31, 13, 26)],
    [(336, 52, 12, 24), (346, 62, 19, 42), (354, 74, 22, 50), (360, 87, 24, 58), (354, 100, 21, 50), (344, 112, 18, 42), (338, 123, 12, 26)],
    [(336, 144, 12, 26), (346, 153, 18, 42), (352, 163, 21, 46), (350, 170, 16, 30)], [(350, 192, 16, 30), (354, 200, 21, 46), (346, 209, 18, 42), (338, 218, 12, 26)],
]
RIDGES = [
    [(380, 268, 22, 50), (440, 263, 19, 46), (510, 262, 16, 38), (575, 267, 15, 44), (640, 273, 11, 28), (684, 276, 7, 18)], [(500, 262, 13, 28), (540, 256, 10, 22), (580, 253, 7, 14)],
    [(380, 0, 21, 52), (450, 5, 19, 52), (520, 7, 15, 34), (580, 3, 16, 44), (640, 356, 11, 26)], [(440, 352, 15, 34), (490, 347, 12, 26), (540, 346, 8, 16)], [(590, 6, 11, 26), (640, 9, 8, 18)],
    [(380, 88, 21, 46), (440, 93, 18, 40), (500, 97, 17, 46), (560, 95, 13, 32), (620, 88, 12, 30), (664, 83, 8, 18)], [(420, 80, 13, 30), (470, 77, 10, 20)],
    [(376, 166, 18, 36), (450, 167, 17, 40), (530, 170, 13, 28), (600, 170, 12, 28), (640, 168, 8, 18)], [(460, 160, 12, 26), (510, 157, 8, 16)], [(376, 196, 18, 36), (450, 194, 15, 32), (530, 192, 16, 38), (590, 193, 10, 24)],
    # Small cones and old spurs
    [(424, 283, 14, 34), (440, 286, 9, 20)], [(424, 206, 10, 24), (470, 207, 8, 16)], [(690, 228, 9, 24), (712, 233, 8, 16)], [(650, 317, 9, 22), (668, 321, 7, 16)], [(676, 44, 11, 28), (690, 48, 8, 18)], [(656, 137, 9, 20), (674, 140, 8, 16)],
]
RIDGES = [[at(r, a, high, half, crater=r < 381) for r, a, high, half in line] for line in RIDGES]
WALLS = [[at(r, a, high, half, crater=True) for r, a, high, half in line] for line in WALLS]
# The gorge: ships come through it at Flood, tanks at Ebb.
GORGE = [at(r, a, half) for r, a, half in ((900, 183, 70), (800, 182, 48), (700, 181, 32), (600, 180, 26), (500, 182, 24), (400, 181, 24), (320, 181, 28), (240, 180, 40))]
# Black beaches in front of the ridges, wide enough for two armies: they close the ring at Ebb.
BEACHES = [[at(r, a, half) for r, a, half in line] for line in (
    [(724, 253, 34), (722, 262, 58), (738, 271, 74), (726, 280, 50), (732, 288, 36)], [(722, 343, 38), (706, 351, 48), (718, 359, 66), (734, 7, 72), (724, 15, 40)], [(738, 73, 44), (762, 81, 80), (748, 89, 76), (690, 97, 48), (724, 105, 38)], [(728, 160, 42), (724, 168, 58), (706, 176, 50), (716, 184, 52), (744, 192, 62), (752, 199, 40)],
    [(724, 214, 34), (700, 222, 44), (732, 231, 38)], [(716, 303, 34), (680, 311, 48), (706, 320, 34)], [(716, 33, 38), (676, 40, 48), (706, 48, 36)], [(738, 125, 36), (694, 133, 50), (700, 141, 38)])]
# Pools on the floor of the crater that never fall dry, and hot springs with pale rims: metres from the middle, degrees, radius, depth.
POOLS = [at(r, a, radius, deep, crater=True) for r, a, radius, deep in ((176, 262, 30, 5), (190, 14, 34, 6), (182, 96, 30, 5), (200, 196, 26, 4))]
SPRINGS = [at(r, a, radius, 0.7, crater=True) for r, a, radius in ((206, 286, 13), (222, 296, 8), (196, 304, 10), (214, 340, 9), (208, 352, 12), (200, 38, 12), (216, 48, 8), (206, 66, 11), (222, 76, 8), (204, 118, 12), (218, 128, 8), (200, 150, 10), (206, 222, 11), (220, 232, 8), (200, 244, 10))] + [
    at(r, a, radius, 0.7) for r, a, radius in ((716, 266, 12), (700, 276, 9), (712, 4, 12), (700, 355, 9), (704, 92, 12), (716, 84, 9), (716, 172, 10))]


def start(name, a, high, edge, **more):
    """A base on its own tongue of lava, with a harbour on the sea side."""
    r, turn = more.pop("r", 638), more.pop("turn", 3)
    left, right = more.pop("ways")
    return dict(name=name, high=high, edge=edge, land=at(r, a), harbour=at(r + 100, a + turn), sea=at(898, a + turn), front=at(r - 56, a), channel=[at(r + 180, a + turn), at(900, a + turn), at(1010, a + turn)],
                ramps=[[at(r - 50, a), at(r - 110, a + 1), at(r - 170, a + 2)], [at(r - 14, a - 5), at(r - 4, a - 10), at(left, a - 15)], [at(r - 14, a + 5), at(r - 4, a + 10), at(right, a + 15)]], **more)


STARTS = [
    start("Raven Beach", 203, 7.0, 7, ways=(676, 676), turn=-2, r=614), start("Basalt Bay", 249, 7.4, 6, ways=(676, 680), turn=1, r=618), start("Moss Bay", 297, 6.8, 9, ways=(684, 670), turn=-2, r=642), start("Puffin Bay", 334, 7.2, 7, ways=(676, 680), turn=3, r=642),
    start("Pumice Bay", 24, 6.6, 10, ways=(684, 672), turn=-2, r=640), start("Whale Bay", 64, 7.1, 7, ways=(676, 680), turn=2), start("Fern Bay", 113, 6.9, 8, ways=(684, 672), turn=-3, r=642), start("Seal Bay", 154, 7.3, 6, ways=(676, 680), turn=3, r=636),
]
HEADS = [at(r, a, reach) for r, a, reach in ((478, 246, 38), (480, 293, 38), (474, 336, 38), (478, 24, 38), (474, 66, 38), (478, 114, 38), (474, 146, 36), (478, 214, 36), (560, 226, 34), (556, 315, 34), (556, 43, 34), (556, 134, 34))]


def knoll(n, s):
    """High ground with the shape of a real one: longer one way, with bays and corners, and no two alike. Its short side looks at the harbour."""
    dice, (cx, cz) = np.random.default_rng(SEED + 500 + n), s["land"]
    lean, long, wide = math.atan2(s["harbour"][1] - cz, s["harbour"][0] - cx), dice.uniform(0.92, 1.0), dice.uniform(1.06, 1.18)
    out = []
    for a in np.linspace(0, math.tau, 13, endpoint=False):
        size = s.get("size", 116)
        u, v = size * long * math.cos(a) * dice.uniform(0.88, 1.12), size * wide * math.sin(a) * dice.uniform(0.86, 1.14)
        out.append((cx + u * math.cos(lean) - v * math.sin(lean), cz + u * math.sin(lean) + v * math.cos(lean)))
    return out


for number, start_ in enumerate(STARTS):
    start_["shape"] = knoll(number, start_)
LEDGE = [at(262, a, crater=True) for a in range(194, 527, 8)]                    # inside the wall, all around but for the gorge
ROADS = [[at(r, a, crater=r < 381) for r, a in line] for line in (
    [(468, 207), (500, 214), (512, 226), (500, 238), (468, 249)], [(470, 297), (500, 304), (512, 316), (500, 327), (464, 338)], [(470, 26), (500, 33), (510, 43), (500, 54), (468, 66)], [(472, 115), (500, 122), (512, 133), (498, 144), (466, 156)],
    [(512, 226), (478, 238), (430, 239), (376, 231), (300, 228), (262, 230)], [(512, 316), (478, 306), (430, 306), (376, 315), (300, 318), (262, 319)], [(510, 43), (478, 54), (430, 54), (376, 45), (300, 42), (262, 43)], [(512, 133), (478, 122), (430, 122), (376, 131), (300, 134), (262, 135)])] + [LEDGE]
DOWN = [[at(262, a, crater=True), at(222, a + 1, crater=True), at(186, a + 2, crater=True)] for a in (232, 316, 45, 137)]      # from the ledge to the floor
VILLAGES = [(*at(r, a), count, spread) for r, a, count, spread in ((560, 238, 7, 28), (556, 304, 7, 28), (550, 327, 7, 28), (560, 33, 7, 28), (556, 55, 7, 28), (560, 122, 7, 28), (552, 143, 7, 28), (560, 216, 7, 28), (740, 239, 5, 24), (744, 287, 5, 24), (744, 328, 5, 24), (744, 56, 5, 24), (744, 105, 5, 24), (744, 16, 5, 24))]
WOODS = [at(r, a, reach) for r, a, reach in ((500, 260, 40), (560, 262, 46), (500, 279, 40), (570, 281, 46), (500, 352, 40), (570, 350, 46), (506, 10, 40), (574, 11, 44), (500, 80, 40), (566, 78, 44), (500, 98, 40), (570, 100, 44), (520, 160, 36), (590, 161, 34), (520, 202, 34), (600, 217, 40), (600, 306, 40), (600, 326, 36), (604, 36, 36), (600, 52, 38), (604, 124, 38), (600, 142, 38), (610, 236, 36))]
LIGHTS = [at(772, 201), at(780, 249), at(780, 332), at(784, 62), at(780, 116)]
WRECKS = [(*at(r, a), turn, size) for r, a, turn, size in ((724, 258, 0.7, 1.0), (722, 12, 2.4, 1.1), (716, 101, 1.2, 1.0), (180, 326, 5.4, 0.9), (170, 70, 0.4, 0.9), (724, 164, 3.6, 1.0))]


def ring(a, r, size, seed, count=6):
    """Corners of a small fort around the place at(r, a), uneven like the rock it stands on."""
    dice, (cx, cz) = np.random.default_rng(seed), at(r, a)
    turn = math.radians(a) + dice.uniform(-0.2, 0.2)
    return [(cx + size * dice.uniform(0.86, 1.14) * math.cos(turn + math.tau * n / count), cz + size * dice.uniform(0.86, 1.14) * math.sin(turn + math.tau * n / count)) for n in range(count)]


def edge(corners, place):
    """The number of the wall that is nearest to a place."""
    ends = zip(corners, corners[1:] + corners[:1])
    return int(np.argmin([math.dist(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), place) for a, b in ends]))


BATTERY, TOWER, CINDER, RUIN = ring(227, 432, 44, 2, 5), ring(317, 436, 37, 1, 5), ring(43, 432, 43, 3, 5), ring(133, 434, 39, 9)
MID = [forts.centre(c) for c in (BATTERY, TOWER, CINDER, RUIN)]
FORTS = [
    dict(name="Crater Fortress", style="ash", great=True, floor=8.0, corners=[at(r, a, crater=True) for r, a in ((92, 188), (88, 232), (96, 278), (90, 322), (94, 5), (90, 48), (97, 95), (90, 142))], gates=[(1, 0.5), (3, 0.5), (6, 0.5)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=12, seed=4, free=[(*at(0, 0), 13)]),
    dict(name="Sulphur Battery", style="ash", kind="battery", to=at(900, 228), great=False, floor=6.0, corners=BATTERY, gates=[at(480, 227)], breaches=[at(432, 218)], skirt=11, seed=2, free=[(*MID[0], 17)]),
    dict(name="Obsidian Tower", style="ash", kind="tower", great=False, floor=6.8, corners=TOWER, gates=[at(480, 317)], breaches=[at(436, 326)], skirt=10, seed=6, free=[(*MID[1], 13)]),
    dict(name="Cinder Fort", style="ash", great=False, floor=6.2, corners=CINDER, gates=[(edge(CINDER, at(480, 43)), 0.5)], breaches=[(edge(CINDER, at(432, 34)), 0.5)], skirt=11, seed=3, free=[(*MID[2], 13)]),
    dict(name="Bathhouse Ruin", style="ash", kind="ruin", great=False, floor=5.6, corners=RUIN, gates=[at(480, 133)], breaches=[at(434, 142)], skirt=11, seed=3, free=[(*MID[3], 13)]),
]


def bent(w, seed, *steps):
    bx, bz = w.x, w.z
    for n, (size, far) in enumerate(steps):
        bx, bz = bx + far * noise(w.x, w.z, size, seed + 2 * n), bz + far * noise(w.x, w.z, size, seed + 2 * n + 1)
    return bx, bz


def widest(x, z, lines, most=4000.0):
    """Metres inside the widest of some lines of x, z, half the width."""
    best = np.full(x.shape, -999, np.float32)
    for line in lines:
        cv = curve(line)
        far, at, _ = near_line(x, z, cv, most)
        best = np.maximum(best, along(cv, at, 2) - far)
    return best


def build():
    w = World(WIDE, HIGH)
    c = Coarse(w)
    x, z = w.x, w.z
    r = {}
    COASTLINE = [at(q, a) for a, q in COAST]
    # ---- Hills, on the coarse grid, and the rain on them ----
    bx, bz = bent(c, SEED + 10, (150, 26), (54, 20), (22, 9))
    coast = np.maximum.reduce([area(bx, bz, line) for line in [COASTLINE, *ISLETS]])
    keep = np.full(c.shape, 9999, np.float32)                       # metres to the nearest road, base or gorge
    for line in ROADS:
        keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 22)
    for s in STARTS:
        keep = np.minimum(keep, np.hypot(c.x - s["land"][0], c.z - s["land"][1]) - 134)
        for line in s["ramps"]:
            keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 36)
        keep = np.minimum(keep, near_line(c.x, c.z, curve([s["harbour"], *s["channel"]], 8))[0] - 48)
    for line in DOWN:
        keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 20)
    for px, pz, reach in HEADS:
        keep = np.minimum(keep, np.hypot(c.x - px, c.z - pz) - reach - 10)
    for f in FORTS:
        keep = np.minimum(keep, -area(c.x, c.z, f["corners"]) - 20)
    keep = np.minimum(keep, -widest(c.x, c.z, [GORGE]) - 3)
    keep = np.minimum(keep, -widest(c.x, c.z, BEACHES) + 6)
    spur = noise(c.x, c.z, 40, SEED + 31, 3)
    top, rock = np.zeros(c.shape, np.float32), np.full(c.shape, -999, np.float32)
    bx, bz = bent(c, SEED + 32, (80, 20), (28, 9))
    for line in WALLS + RIDGES:
        cv = curve(line, 6)
        far, k, _ = near_line(bx, bz, cv)
        half = along(cv, k, 3) * (1 + 0.40 * spur)
        inside = np.minimum(np.minimum(half - far, keep), coast - 4 + 5 * spur)
        up = np.clip(inside / np.maximum(half, 8), 0, 1)
        top, rock = np.maximum(top, along(cv, k, 2) * (0.40 * up + 0.60 * up ** 1.4) * step(0, 4, inside)), np.maximum(rock, inside)
    top = top * (0.80 + 0.36 * ridges(*bent(c, SEED + 40, (50, 14)), 40, SEED + 41, octaves=3))
    base = np.interp(coast, [-10, 0, 10, 26, 60, 120], [-1, 0.6, 2.0, 3.3, 4.2, 4.9]) + 0.6 * noise(c.x, c.z, 90, SEED + 33, 3) * step(14, 50, coast)
    worn = erode(np.where(coast > 0, base + top, np.maximum(0.05 * coast, -5)), times=22, strong=0.008, soft=np.where(rock > 0, 1.2, 0.15), creep=0.012, fill=np.where(rock > 2, 0.0, 0.9), rise=0.35 * top)
    lines = streams(c, worn, 12000, wander=8, seed=SEED + 34)

    # ---- The same on the fine grid ----
    bx, bz = bend(w, SEED + 10, (150, 26), (54, 20), (22, 9), (9, 3.5))
    coast = np.maximum.reduce([area(bx, bz, line) for line in [COASTLINE, *ISLETS]])
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    height, rock = finer(w, worn, 1.3), finer(w, rock, 1.0)
    height = height + step(2, 12, rock) * (2.0 * (ridges(x, z, 20, SEED + 35, octaves=3) - 0.6) + 0.35 * small)
    # Shores: steep edges of lava with a strip of black sand.
    flatter = np.clip(1.0 + 0.5 * large + 0.6 * middle, 0.45, 1.9)
    shore = np.interp(coast / flatter, [-26, -12, -4, 3, 9, 13, 24, 42], [-1.6, -0.8, -0.1, 0.8, 1.5, 3.0, 3.7, 4.0]) + 0.10 * small
    height = np.where(coast < 50, mix(shore, height, np.maximum(step(24, 50, coast), step(0, 9, rock) * step(2, 12, coast))), height)
    away = -coast
    deep = np.interp(away, [0, 30, 60, 100, 180, 320], [-0.8, -1.8, -3.4, -5.4, -7.2, -9.0]) - 0.8 * large
    height = np.where(coast < -8, mix(height, deep, step(-8, -26, coast)), height)

    # ---- Black beaches: broad, with bars and runnels that the surf made ----
    bx, bz = bend(w, SEED + 60, (70, 16), (26, 9), (9, 3))
    beach = widest(bx, bz, BEACHES)
    runnel = noise(x, z, 26, SEED + 61, 3, stretch=3.5, turn=20)
    sand = 0.95 + 0.22 * large + 0.24 * runnel + 0.06 * small
    height = np.where(beach > -30, mix(height, sand, step(-26, -4, beach) * step(8, 0, rock)), height)
    rock = np.where(beach > 0, np.minimum(rock, -beach), rock)

    # ---- The crater: a ledge inside the wall, a floor of sand, pools, and the gorge ----
    out_ = np.hypot(x - lay(MIDDLE_AT)[0], z - lay(MIDDLE_AT)[1])
    rim = [at(236, a, crater=True) for a in range(0, 360, 8)]
    bx, bz = bend(w, SEED + 50, (60, 11), (22, 6), (9, 2.4))
    bowl = area(bx, bz, rim)
    floor = np.interp(bowl, [-14, 0, 12, 26, 60], [3.95, 3.5, 2.0, 1.25, 0.85]) + 0.20 * middle + 0.16 * runnel + 0.06 * small
    height = np.where(bowl > -14, mix(height, np.minimum(height, floor), step(-14, -6, bowl) * step(6, -2, rock)), height)
    inner = area(bx, bz, [at(292, a, crater=True) for a in range(0, 360, 8)])
    ledge = step(-4, 6, inner) * step(2, -10, bowl) * step(4, -4, rock)
    height = mix(height, np.maximum(height, 3.95 + 0.15 * middle), ledge)
    for line in DOWN:
        cv = curve(line)
        far, k, _ = near_line(bx, bz, cv)
        t = k / (len(cv) - 1)
        slope_ = 3.9 + (1.0 - 3.9) * step(0.12, 0.85, t)
        height = mix(height, slope_, step(24, 13, far) * step(1.0, 0.92, t))
    bx, bz = bend(w, SEED + 56, (60, 9), (22, 5), (8, 2))
    gorge = widest(bx, bz, [GORGE])
    bed = np.interp(gorge, [-14, -4, 4, 16], [4.0, 2.2, 0.75, 0.35]) + 0.12 * middle + 0.10 * small - 0.012 * np.clip(out_ - 560, 0, 400)
    height = np.where(gorge > -14, mix(height, np.minimum(height, bed), step(-14, -5, gorge)), height)
    pool = np.full(w.shape, -999, np.float32)
    for px, pz, radius, down in POOLS + SPRINGS:
        k = radius * (1 + 0.40 * middle) + 0.30 * radius * noise(x, z, 14, SEED + 57, 3) - np.hypot(bx - px, bz - pz)
        height = np.where(height < 1.9, mix(height, np.minimum(height, -down * np.interp(k, [-6, 0, 8, 24], [0.0, 0.25, 0.7, 1.0])), step(-5, 1, k)), height)
        pool = np.maximum(pool, k)
    hot = np.maximum.reduce([radius * (1 + 0.40 * middle) + 0.30 * radius * noise(x, z, 14, SEED + 57, 3) - np.hypot(bx - px, bz - pz) for px, pz, radius, _ in SPRINGS])

    # ---- Brooks ----
    dry = height
    height, brook = carve_streams(w, height, lines, wide=0.014, least=1.1, most=5, deep=0.7, bank=6, mouth=2.0, below=-0.2)
    height = mix(height, dry, np.maximum.reduce([step(-2, 6, rock), step(-20, -8, beach), step(-26, -14, bowl), step(-20, -10, gorge)]))
    foot = to_edge((rock + 1.2 * small + 1.5 * middle > 0) & (coast > 3))
    height = height + (4.4 + large) * step(-0.4, 3.0 + small, foot) * step(60, 18, foot)
    height = np.where(height > 17, 17 + 8.6 * np.tanh((height - 17) / 11), height).astype(np.float32)

    # ---- Bases, second bases, roads and the forts ----
    road = np.full(w.shape, 999, np.float32)
    bx, bz = bend(w, SEED + 200, (70, 7), (24, 2.2), (9, 0.6))
    for line in ROADS:
        road = np.minimum(road, near_line(bx, bz, curve(line))[0])
    ringed = np.minimum.reduce([near_line(bx, bz, curve(line))[0] for line in ROADS])
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    for px, pz, radius in HEADS:
        k = step(radius + 18, radius, np.hypot(x - px, z - pz) + 9 * noise(x, z, 60, SEED + 182, 3)) * (1 - r["ramp"]) * (1 - r["basin"]) * step(2, -4, rock)
        height = np.maximum(height, mix(height, 3.95 + 0.15 * middle, k)).astype(np.float32)
    even, on = blur(height, 8), step(6, 3.4, road) * (coast > 3) * step(0, -3, foot) * step(-8, -14, gorge)
    height = mix(height, even, on * (1 - r["ramp"]) * (1 - r["top"]))
    height = np.maximum(height, mix(height, 3.8 + 0.1 * middle, step(24, 12, ringed) * step(-8, -16, gorge) * (1 - r["basin"]) * step(2, -4, rock))).astype(np.float32)
    keep = np.full(w.shape, 999, np.float32)
    for f in FORTS:
        keep = np.minimum(keep, -area(x, z, f["corners"], soft=False))
    clear = step(14, 26, coast) * (r["basin"] < 0.02) * step(-7, -14, r["base"]) * step(0.3, 0.02, r["ramp"]) * step(8, 15, road) * step(16, 60, keep) * step(-3, -8, brook) * step(-14, -22, gorge) * step(-14, -24, beach) * step(-50, -60, bowl)
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    heads = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in HEADS])
    wood = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (60, 22), (22, 9), (8, 3))
    for px, pz, radius in WOODS:
        wood = np.maximum(wood, 1.12 * radius - np.hypot(bx - px, bz - pz) + 12 * middle + 5 * small)
    forest = step(-2, 5, wood) * clear * (near + 6 * middle > 140) * (heads > 5) * (foot < 6)
    r["built"], r["way"], r["level"], r["court"], r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    # The ground before the gap of each small fort lies low before the fort stands, so that the way through the gap runs down to it.
    for f in FORTS[1:]:
        q = forts.shape(f, forts.STYLES[f["style"]])
        spot = lambda e, t: [q["corners"][e][n] + (q["corners"][(e + 1) % len(q["corners"])][n] - q["corners"][e][n]) * t for n in (0, 1)]
        px, pz = spot(*q["breaches"][0])
        gate = np.minimum.reduce([np.hypot(x - spot(*g)[0], z - spot(*g)[1]) for g in q["gates"]])
        far = np.hypot(x - px, z - pz) + 5 * middle + 3 * small
        most = np.interp(far, [12, 20, 45, 62], [0.95, 0.95, 0.95, 5.0]) + 0.12 * small
        height = np.where((area(x, z, q["corners"], soft=False) < 0) & (gate > 26) & (far < 62), np.minimum(height, most), height).astype(np.float32)
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        for k in ("built", "way", "level"):
            r[k] = np.maximum(r[k], out[k])
        r["court"] |= out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    # A hot basin lies before the gap in the wall of each small fort. The tide fills it through the ash, and nobody walks along the wall there at Flood.
    basin = np.full(w.shape, -99, np.float32)
    for f, plan_ in zip(FORTS[1:], r["forts"][1:]):
        px, pz = plan_["breaches"][0][:2]
        far, wall = np.hypot(x - px, z - pz) + 5 * middle + 3 * small, -area(x, z, f["corners"], soft=False)
        gate = np.minimum.reduce([np.hypot(x - g[0], z - g[1]) for g in plan_["gates"]])
        most = np.interp(far, [12, 20, 43, 56], [6.0, 0.95, 0.95, 5.0]) + 0.12 * small
        here = (wall > 0) & (gate > 26) & (r["way"] < 0.05) & (r["built"] == 0) & ~r["court"] & (far < 56)
        # The ramp through the gap has banks of loose ash instead of a cut edge.
        ramp = (wall > 0) & (far < 62) & (gate > 26) & (r["way"] >= 0.05)
        if ramp.any():
            aside, (row, column) = nd.distance_transform_edt(~ramp, return_indices=True)
            most = np.maximum(most, np.where(aside * land.GRID < 9, height[row, column] - 0.55 * aside * land.GRID * (1 + 0.5 * small), -9))
        height = np.where(here, np.minimum(height, most), height)
        basin = np.maximum(basin, np.where((wall > 0) & (gate > 26) & (r["built"] == 0) & ~r["court"] & (far < 62), 50 - far, -99))
    r.update(height=np.minimum(height, 26.4).astype(np.float32), coast=coast, rock=rock, foot=foot, large=large, middle=middle, small=small, runnel=runnel, beach=beach, bowl=bowl, gorge=gorge, pool=pool, hot=hot, hotbasin=basin, brook=brook,
             forest=forest.astype(np.float32), road=road, clear=clear, near=near)
    return w, r


# Where the last eruptions ran down: FIELDS. The ground of each base: black ash, cinders, rust, moss, grey pumice, brown tuff, sulphur, slate.
FIELDS = [(560, 352, 330), (520, 50, 200), (560, 100, 260), (600, 190, 200)]                  # metres from the middle, degrees, metres wide
GROUNDS = [("4a4744", "5c5852", "5e6a34"), ("5a4a40", "6c5a4c", "4c5630"), ("5c5e3c", "6c7044", "4c4640"), ("706c64", "84807a", "5e6838"), ("8a867c", "9c988c", "66683c"), ("6e5440", "82664e", "56602f"), ("746a42", "8a7e50", "524a40"), ("50545a", "646a70", "5e6c38")]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    lean = slope(blur(h, 1.0))
    one = np.ones((*h.shape, 1), np.float32)
    # Black sand: wet it is nearly black, dry it is warm grey, with pale foam lines and streaks of olive green crystals.
    pic = lerp(c3("22252a") * one, c3("4a4846"), step(-1.5, 1.6, h + 0.4 * middle))
    pic = lerp(pic, c3("625e58"), 0.65 * step(0.0, 0.5, r["runnel"]) * step(0.7, 1.3, h))
    pic = lerp(pic, c3("5a5c3e"), 0.45 * some(34, 121, 0.18, 0.5) * step(0.2, 0.9, h))
    pic = lerp(pic, c3("8c887e"), 0.55 * step(0.30, 0.04, np.abs(h - 1.75 - 0.25 * small)) * some(9, 128, -0.2, 0.4))
    pic = lerp(pic, c3("343a30"), 0.7 * some(18, 122, 0.12, 0.5) * step(0.7, 0.2, h) * step(-1.2, 0.0, h))
    # Moss on old lava: bright, in cushions, with ash and bare lava between.
    cover = step(2.5, 3.3, h + 0.35 * small + 0.25 * fine)
    g = lerp(c3("545a2e") * one, c3("7a8040"), step(-0.5, 0.6, middle + 0.5 * small))
    g = lerp(g, c3("96924e"), 0.5 * some(20, 129, 0.12, 0.5))
    g = lerp(g, c3("4a4a40"), 0.85 * some(56, 130, 0.12, 0.42) * some(12, 131, -0.5, 0.1))
    g = lerp(g, c3("6e5140"), 0.55 * some(84, 132, 0.16, 0.5))
    # Fresh black lava in long tongues: whole flanks in the north-east and the south, narrow ones elsewhere. Moss sits only in its folds.
    field = np.maximum.reduce([step(size, 0.35 * size, np.hypot(x - at(q, a)[0], z - at(q, a)[1]) + 60 * large + 26 * middle) for q, a, size in FIELDS])
    tongue = noise(*bend(w, SEED + 170, (120, 40), (40, 12)), 52, SEED + 134, 4, stretch=2.4, turn=35)
    young = step(-0.04, 0.06, tongue + 0.75 * field + 0.08 * small - 0.30)
    lava = np.maximum(young, some(15, 133, 0.22, 0.42, stretch=2.2, turn=40) * some(90, 134, -0.12, 0.25))
    crust = lerp(c3("2b2b2f") * one, c3("4a4644"), step(-0.4, 0.5, noise(x, z, 6.5, SEED + 171, 4, stretch=2.6, turn=35)))
    crust = lerp(crust, c3("5c3a2e"), 0.5 * some(38, 172, 0.12, 0.5))
    crust = lerp(crust, c3("76803c"), 0.75 * some(8, 173, 0.18, 0.40))
    g = lerp(g, crust, 0.95 * lava)
    g = g * (1 + 0.20 * noise(x, z, 4.5, SEED + 135, 3))[..., None]
    pic = lerp(pic, g, cover)
    pic = lerp(pic, lerp(c3("3a3e24") * one, c3("565a30"), 0.5 + 0.7 * small), 0.75 * r["forest"])
    # The ridges: black and red lava in ribs, moss on what looks up, ochre and white where steam comes out.
    hill = step(-2, 3, r["foot"])
    stone = lerp(c3("302e30") * one, c3("565150"), 0.5 + 0.7 * noise(x, z, 8, SEED + 136, 4, stretch=2, turn=20))
    stone = lerp(stone, c3("74432f"), 0.75 * some(44, 137, 0.02, 0.4))
    stone = lerp(stone, c3("9a7a44"), 0.6 * some(24, 138, 0.30, 0.6))
    pic = lerp(pic, stone, 0.92 * hill)
    pic = lerp(pic, lerp(c3("525c2e") * one, c3("747e3c"), 0.5 + small), 0.85 * hill * step(0.9, 0.5, lean + 0.3 * middle) * some(34, 139, 0.0, 0.3) * (1 - 0.8 * lava))
    bare = np.maximum(step(0.8, 1.25, lean + 0.2 * fine), hill * step(0.6, 1.0, lean)) * (h > 1) * (1 - step(0.1, 0.5, r["ramp"])) * step(3, 0, r["base"])
    pic = lerp(pic, stone, 0.7 * bare)
    # The floor of the crater: grey ash with sulphur, and the rims of the hot springs: white sinter, then orange, then blue green water.
    floor = step(-8, 8, r["bowl"]) * step(2.6, 1.8, h)
    f = lerp(c3("5a5856") * one, c3("8a857a"), step(0.5, 1.4, h + 0.3 * r["runnel"]))
    f = lerp(f, c3("a89a52"), 0.6 * some(30, 140, 0.16, 0.5))
    f = lerp(f, c3("8e5a3a"), 0.5 * some(40, 141, 0.2, 0.55))
    pic = lerp(pic, f, 0.9 * floor)
    basin = step(-6, 4, r["hotbasin"]) * step(2.6, 1.7, h)
    warm = np.maximum(step(-9, -2, r["hot"] + 2.4 * small) * step(1.9, 1.6, h), 0.9 * basin)
    pic = lerp(pic, lerp(c3("c9c0a8") * one, c3("e6e0d0"), 0.5 + small), 0.9 * warm)
    pic = lerp(pic, c3("c27a34"), 0.8 * step(-4.5, -2.5, r["hot"] + 1.6 * small) * step(0.2, -1.2, r["hot"] + 1.0 * small) * step(1.9, 1.6, h))
    pic = lerp(pic, c3("c27a34"), 0.6 * basin * some(9, 142, 0.05, 0.4))
    pic = lerp(pic, c3("8fd6cc"), 0.95 * step(-0.6, 0.6, r["hot"]) * step(0.4, 0.0, h))
    # Bases.
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 143, 4)) * step(5.4, 6.0, h)
    t = np.zeros_like(pic)
    who = np.stack([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]).argmin(0)
    for n, (a, b, d) in enumerate(GROUNDS):
        k = who == n
        t[k] = lerp(lerp(c3(a)[0, 0] * np.ones((int(k.sum()), 3), np.float32), c3(b)[0, 0], some(24, 144, -0.3, 0.3)[k]), c3(d)[0, 0], 0.8 * some(17, 145, 0.08, 0.40)[k])
    pic = lerp(pic, t, (0.20 + 0.66 * some(42, 146, -0.30, 0.30) * (0.6 + 0.4 * some(15, 147, -0.3, 0.2))) * yard)
    pic = lerp(pic, crust, 0.72 * yard * some(48, 151, 0.10, 0.26, stretch=2.4, turn=35) * step(-0.5, 0.1, small))   # old flows show through the ash
    slab = lerp(c3("5e5a56") * one, c3("7a756e"), some(9, 148, -0.4, 0.4))
    paved = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"])
    pic = lerp(pic, slab, (0.6 + 0.3 * r["court"]) * paved * step(1.0, 0.6, lean) * (1 - 0.35 * some(6, 149, 0.1, 0.5)) * (1 - warm))
    # Tracks of red cinders with two ruts.
    fade = step(20, -4, r["base"] + 9 * middle + 3 * small)
    way = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * step(2.0, 2.8, h) * fade, r["way"] * step(0.8, 1.4, h))
    # In the picture the ramps of the forts run out into the ground, in ragged tongues of cinders. The rules keep the whole ramp.
    loose = step(0.30, 0.95, blur(r["way"], 3.5) + 0.22 * small + 0.16 * fine) * step(0.9, 2.5, blur(h, 2.0) + 0.5 * small)
    loose = np.where(r["court"], np.minimum(way, 1), loose * (1 - 0.35 * some(7, 152, 0.0, 0.5)))
    seen = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * step(2.0, 2.8, h) * fade, loose)
    pic = lerp(pic, lerp(c3("6a4a3c") * one, c3("846050"), 0.5 + 0.5 * large), 0.9 * seen)
    pic = lerp(pic, c3("463830"), 0.5 * seen * step(0.8, 0.2, np.abs(r["road"] - 1.6)))
    pic = lerp(pic, c3("6e5a4c"), 0.55 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.06 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(cover=cover, floor=floor, warm=warm, lava=lava * cover, hill=hill, bare=np.maximum(bare, hill), way=way, seen=seen, yard=yard, paved=paved)
    return np.clip(pic, 0, 0.92).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("gravel", share(more["floor"]) > 0.5)
    is_("mud", share(more["warm"]) > 0.5)
    is_("grass", (h > 2.8) & (share(more["cover"]) > 0.5))
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1))
    is_("packed", (share(more["yard"]) > 0.5) | (share(r["court"]) > 0.5))
    is_("forest", share(r["forest"]) > 0.5)
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("block", share(r["foot"]) > 4)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, px, pz, size, turn, _ in houses(w, r):
        if min(px, pz) > 8 and px < WIDE - 8 and pz < HIGH - 8:
            row, column = int(pz // 2), int(px // 2)
            deep, wide = (3, 3) if name == "farmhouse" else (2, 2)
            kind[row - deep:row + deep, column - wide:column + wide] = KINDS.index("block" if name == "lighthouse" else "house")
    return h, kind


def houses(w, r):
    """Hamlets of log houses near the road and the shore, each with a larger farm among them."""
    if "houses" in r:
        return r["houses"]
    dice, out, h = np.random.default_rng(SEED + 300), [], r["height"]
    lean, soft = slope(blur(h, 2)), blur(h, 6)
    dz, dx = np.gradient(soft, land.GRID)
    free = lambda px, pz: pick(r["road"], px, pz) > 7 and pick(r["base"], px, pz) < -9 and pick(r["ramp"], px, pz) < 0.02 and pick(r["level"], px, pz) < 0.02 and pick(r["foot"], px, pz) < -4 and pick(r["gorge"], px, pz) < -20 and pick(r["bowl"], px, pz) < -16
    for hx, hz, count, spread in VILLAGES:
        got = 0
        for _ in range(1500):
            if got == count:
                break
            px, pz = (2 * round((v + dice.normal(0, spread * 0.7)) / 2) for v in (hx, hz))
            if 3.3 < pick(h, px, pz) < 6.0 and pick(lean, px, pz) < 0.22 and free(px, pz) and all(math.hypot(px - q[1], pz - q[2]) > (26 if q[0].startswith("yard") else 13.5) for q in out):
                turn = math.atan2(-pick(dx, px, pz), -pick(dz, px, pz)) + dice.choice([0, 0, math.pi / 2]) + dice.uniform(-0.12, 0.12)
                out.append(("fishing-hut" if got % 5 != 3 else "farmhouse", float(px), float(pz), dice.uniform(0.95, 1.2) if got % 5 != 3 else 0.8, turn, 0.15))
                got += 1
    for hx, hz in LIGHTS:
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 40 // land.GRID
        part = h[row - k:row + k, column - k:column + k]
        a, b = np.unravel_index(np.argmax(np.where((slope(part) < 0.4) & (part < 9), part, 0)), part.shape)
        out.append(("lighthouse", 2.0 * round((column - k + b) * land.GRID / 2) - BEYOND, 2.0 * round((row - k + a) * land.GRID / 2) - BEYOND, 1.3, 0.4, 0.3))
    r["houses"] = out
    return out


# Vents that belong to nobody: name, the two starts between them, kind of ground; and those at places drawn by hand.
BETWEEN = [("Lava Tongue Vent", 0, 1, "any"), ("North Beach Vent", 1, 2, "any"), ("Red Cone Vent", 2, 3, "any"), ("East Beach Vent", 3, 4, "any"), ("Pumice Vent", 4, 5, "any"), ("South Beach Vent", 5, 6, "any"), ("Black Cone Vent", 6, 7, "any"), ("Gorge Beach Vent", 7, 0, "any")]
MIDDLE = [("Crater Vent", at(0, 0), "yard"), ("Battery Vent", MID[0], "yard"), ("Tower Vent", MID[1], "yard"), ("Cinder Vent", MID[2], "yard"), ("Bathhouse Vent", MID[3], "yard"), ("Sulphur Floor Vent", at(170, 330, crater=True), "flats"), ("Steam Floor Vent", at(166, 60, crater=True), "flats"), ("Gorge Mouth Vent", at(180, 160, crater=True), "flats")]
WEAK = ["The wall fell towards the floor of the crater in the south. At Ebb it is dry; at Flood it is a shore for ships and hovercraft.", *["The gap looks at a hot basin, and only the Ebb empties it."] * 4]


def plan(w, r, h, kind):
    out = {"title": "Ember Island", "about": "An island around a crater. At low water a black beach runs all the way round.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["Black beach", "A road around the island at low water. The sea covers it at high water."], ["Crater floor", "Tanks cross it at low water. Ships come through the gorge at high water."], ["Crater ledge", "Dry at every tide. It joins the four passes."], ["Lava ridges", "Nobody can climb them."], ["Woods", "They hide units. Slow, and no hovercraft."], ["Fortresses", "Each has a gap in its wall that opens at low water."]]}
    find = Finder(w, r, h, kind, out, STARTS, soft=("forest",))
    # The first hovercraft goes on from the home vent to what it sees there. So that lies on the side of the own beach on every start, else some find their salvage two minutes late.
    beach = [(275, 815), (759, 253), (1069, 347), (1657, 903), (1707, 1209), (1177, 1711), (867, 1647), (303, 1143)]
    find.vents("home", "Home", 9, 36, by=(beach, 0, 107))
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.70)
    find.vents("field", "Moss", 27, 40, choices=2, within=0.05)
    find.vents("flats", "Beach", 43, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((40, 46, 52), [at(r_, a, crater=True) for r_, a in ((190, 300), (190, 30), (190, 120), (190, 215))], beside=find.even_flats(wish={0: (275, 815), 1: (785, 245)}))
    return find.finish(flats=False)


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay_(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay_("ripples", 0.6 * step(1.3, 0.6, r["height"]))
    lay_("gravel", 0.8 * more["floor"])
    lay_("grass", more["cover"])
    lay_("rock", 0.7 * more["lava"])
    lay_("soil", np.maximum(0.6 * more["yard"] * more["cover"], 0.7 * more["warm"]))
    lay_("forest", 0.5 * r["forest"])
    lay_("rock", more["bare"])
    lay_("gravel", 0.8 * more["seen"])
    lay_("paving", 0.7 * more["paved"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    lean = slope(blur(h, 1.5))
    flat = lean < 0.38
    open_ = flat & (r["road"] > 6) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["basin"] < 0.05)
    all_ = [*r["fort_things"], *houses(w, r)]
    near = np.ones(w.shape, bool)
    for _, hx, hz, *_ in houses(w, r):
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 10 // land.GRID
        near[row - k:row + k, column - k:column + k] = False
    open_ &= near
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("pine", np.where(open_, 0.80 * r["forest"], 0), 500000, (0.6, 1.35), 0.15, gap=4.4)
    lone = (r["coast"] > 18) & (h > 3.2) & open_ & (r["foot"] < 6)
    add("shrub", np.where(lone & (r["forest"] < 0.2), 0.05 + 0.5 * step(0.0, 0.4, noise(x, z, 34, SEED + 303, 3)), 0), 420000, (0.3, 0.75), 0.05, power=1.4, gap=2.6)
    lumps = r["more"]["lava"] > 0.5
    add("boulder", np.where(lone & lumps, 0.22, 0) + np.where((r["foot"] > -7) & (r["foot"] < 1) & open_, 0.13, 0) + np.where((slope(blur(h, 1.2)) > 0.6) & (h > 1.0) & (r["ramp"] < 0.02) & (r["base"] < -2) & (r["level"] < 0.02), 0.03, 0), 380000, (0.35, 1.2), 0.35, power=2, gap=2.8)
    # Lava columns stand at the feet of the ridges, where nobody drives, and as stacks before the coast.
    cliff = (r["foot"] > 0.5) & (r["foot"] < 4) & (h > 2.5) & near & (r["road"] > 14) & (noise(x, z, 60, SEED + 311, 2) > 0.0)
    add("ash-columns", np.where(cliff, 0.10, 0), 260000, (0.6, 1.15), 1.2, gap=13)
    add("rocks", np.where((r["coast"] > -22) & (r["coast"] < 4) & near & (r["beach"] < -12) & (r["basin"] < 0.02) & (r["gorge"] < -12), 0.10 * step(0.0, 0.4, noise(x, z, 40, SEED + 307, 3)), 0), 60000, (0.5, 1.2), 0.3, power=1.5, gap=6)
    add("stone", np.where(near & (h > 0.2) & (h < 2.2), 0.12 * step(0.1, 0.5, noise(x, z, 16, SEED + 304, 2)), 0), 170000, (0.2, 0.6), 0.05, power=2.2)
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    for hx, hz, count, spread in VILLAGES:
        got = 0
        for _ in range(500):
            px, pz = hx + dice.normal(0, spread * 1.5), hz + dice.normal(0, spread * 1.5)
            if got < max(2, count // 2) and -4.5 < pick(h, px, pz) < 0.9 and pick(r["basin"], px, pz) < 0.05 and all(math.hypot(px - t[1], pz - t[2]) > 14 for t in all_[-6:]):
                put("trawler", px, pz, dice.uniform(0.7, 0.95), dice.uniform(0, 6.28))
                got += 1
    for name, hx, hz, *_ in houses(w, r):
        if name == "fishing-hut" and dice.random() < 0.4:
            put(dice.choice(["crates", "drums"]), hx + dice.uniform(6, 8), hz + dice.uniform(-5, 5), dice.uniform(0.6, 0.9), dice.uniform(0, 6.28), 0.05)
    for px, pz, turn, size in WRECKS:
        put("shipwreck", px, pz, size, turn, 0.8)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
