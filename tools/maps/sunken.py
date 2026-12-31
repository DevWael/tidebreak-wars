"""
Sunken Harbour, an invented shore of Egypt. A wide bay between two arms of limestone opens to the north. In high water a few old
columns look out of it, and the fishermen tie their boats to them. In low water a whole harbour town lies there: walls, stairs,
streets, a lighthouse on its side, and a door in the rock in the middle. It is no real place, and nothing in it copies one.

Four bases lie on the arms, two on each, with their harbours on the open sea. In low water tanks drive through the old town; in
high water only the coast road through the fishing village joins the two sides.
"""
import math
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "sunken"
WIDE, HIGH = 1600, 1280
SEED = 7121
LOOK = {"sun": [-44, -48], "sun_colour": "ffe4b6", "sun_energy": 2.2, "sky_top": "4f8db8", "sky_horizon": "ead9b8", "exposure": 0.88, "saturation": 1.06, "water": [1.10, 1.20, 1.02]}

COAST = [(-900, 1270), (-400, 1240), (-120, 1210), (0, 1190), (66, 1150), (118, 1090), (134, 1010), (114, 920), (150, 830), (106, 740), (92, 660), (124, 552), (140, 446), (170, 356), (222, 300), (292, 292), (346, 340), (372, 430), (356, 540), (404, 618), (482, 662), (520, 712), (486, 770), (420, 822),
         (420, 890), (466, 946), (552, 972), (640, 958), (716, 986), (800, 966), (884, 990), (962, 972), (1060, 990), (1150, 972), (1222, 914), (1236, 820), (1258, 742), (1290, 664), (1236, 596), (1206, 516), (1236, 410), (1290, 322), (1380, 276), (1462, 310), (1506, 390), (1494, 500), (1462, 590),
         (1524, 680), (1540, 780), (1490, 860), (1484, 940), (1500, 1010), (1494, 1090), (1560, 1160), (1700, 1190), (1900, 1240), (2100, 1250), (2500, 1240), (2500, 2600), (-900, 2600)]
# Islets before the bay, where hovercraft and a few palms find room in high water, and one at the edge of the world.
FAR = [[(300, 170), (352, 118), (430, 104), (486, 140), (470, 206), (398, 236), (330, 226)], [(1246, 150), (1300, 96), (1390, 88), (1430, 134), (1404, 196), (1330, 188), (1280, 214)], [(300, -260), (380, -300), (470, -270), (440, -216), (350, -210)]]
STARTS = [
    dict(name="North-West", land=(238, 484), harbour=(126, 480), sea=(48, 408), front=(300, 540), channel=[(60, 454), (30, 390), (20, 310)], ramps=[[(312, 504), (366, 516), (424, 530)], [(232, 564), (238, 620), (248, 676)]], room=80),
    dict(name="North-East", land=(1362, 510), harbour=(1474, 498), sea=(1552, 420), front=(1300, 544), channel=[(1540, 470), (1572, 400), (1584, 320)], ramps=[[(1288, 526), (1232, 540), (1160, 552)], [(1368, 590), (1370, 648), (1362, 706)]], room=80),
    dict(name="South-East", land=(1346, 1006), harbour=(1458, 1010), sea=(1560, 1066), front=(1270, 954), channel=[(1546, 1022), (1590, 1016), (1670, 996)], ramps=[[(1352, 926), (1358, 868), (1356, 810)], [(1268, 1016), (1208, 1028), (1150, 1034)]], room=80),
    dict(name="South-West", land=(262, 1000), harbour=(150, 1004), sea=(44, 1060), front=(330, 950), channel=[(60, 1010), (14, 1020), (-60, 990)], ramps=[[(256, 922), (250, 866), (254, 808)], [(340, 1010), (400, 1022), (458, 1030)]], room=80),
]
VILLAGE = [(690, 1050), (706, 1010), (760, 998), (806, 1008), (868, 1000), (930, 1020), (944, 1070), (914, 1114), (850, 1128), (790, 1122), (726, 1126), (690, 1094)]
SLIP = [(790, 1022), (786, 976), (772, 926), (752, 862), (748, 800)]                             # the creek in which the boats of the village lie
ROADS = [[(458, 1030), (540, 1044), (610, 1050), (680, 1066), (800, 1068), (930, 1064), (1000, 1046), (1068, 1046), (1150, 1034)], [(800, 1068), (806, 1120), (790, 1210), (800, 1330), (770, 1700)],
         [(248, 676), (270, 740), (254, 808)], [(1362, 706), (1340, 760), (1356, 810)], [(270, 740), (232, 742)], [(1340, 760), (1400, 762)], [(610, 1050), (590, 1130), (560, 1230), (590, 1400)], [(1000, 1046), (1040, 1130), (1050, 1230), (1020, 1400)]]
FORTS = [dict(name="West Watch", style="desert", kind="tower", great=False, floor=7.2, middle=(186, 742), size=43, gates=[(228, 742)], breaches=[(186, 778)], keep=None, inside=None, skirt=8),
         dict(name="East Watch", style="desert", kind="tower", great=False, floor=7.2, middle=(1446, 762), size=42, gates=[(1404, 762)], breaches=[(1446, 726)], keep=None, inside=None, skirt=8)]
GROVES = [(520, 1090, 46), (586, 1000, 24), (660, 1136, 28), (1086, 1090, 44), (1020, 1000, 22), (960, 1140, 32), (430, 1092, 34), (1176, 1090, 36), (420, 716, 34), (1300, 806, 26), (396, 170, 34), (1336, 142, 36)]
# The edge of the tableland in the south, and hills on the arms: x, z, height, half the width.
CRESTS = [[(-20, 1330, 10, 40), (180, 1290, 15, 56), (330, 1322, 13, 50), (430, 1296, 11, 34)], [(1190, 1330, 11, 34), (1290, 1310, 14, 50), (1440, 1290, 15, 56), (1640, 1320, 10, 40)], [(150, 652, 8, 20), (160, 620, 10, 24)], [(1478, 660, 8, 20), (1470, 690, 10, 24)],
          [(470, 700, 8, 20), (486, 716, 11, 26), (478, 740, 8, 18)], [(890, 1300, 10, 30), (930, 1330, 14, 46)], [(640, 1326, 9, 30), (676, 1316, 9, 30)]]

# ---- The old town. Everything stands on one plan that is turned a little against the shore, as an old surveyor laid it ----
TURN = math.radians(-14)
HEART = (716, 606)
def old(u, v):
    """A place of the old plan (east, south, from its heart) on the map."""
    return (HEART[0] + u * math.cos(TURN) - v * math.sin(TURN), HEART[1] + u * math.sin(TURN) + v * math.cos(TURN))
ROCK = [(700, 440), (730, 424), (780, 420), (826, 432), (842, 462), (826, 488), (792, 494), (768, 492), (730, 494), (704, 474)]     # the rock in the middle; the door looks south
DOOR = (766, 497)
STREETS = [(-150, 196, 40, -86, 9), (-196, 40, 190, 40, 8), (-120, -40, 150, -40, 7), (-90, 150, -90, -120, 7), (120, 130, 120, -100, 7)]      # u0, v0, u1, v1, half the width
BASIN = (-20, 104, 62, 34)                                                                         # the inner harbour: u, v, half of each side; it keeps its water
HOST = (-46, 100)                                                                                  # the statue in it, on its back, with a cup in its hand
MOSAIC, ROUND = (-146, 0), 15                                                                       # a floor of small stones that lost its house, and half its width
LIGHT = [(884, 560, 0.62)]                                                                          # the lighthouse on its side: middle and turn
WALLS = [((-240, 150), (-250, 40)), ((-250, 40), (-226, -70)), ((-226, -70), (-150, -138)), ((236, 110), (246, 10)), ((246, 10), (214, -80))]     # the old moles, in straight pieces


def bent(g, seed, *steps):
    return bend(g, seed, *steps)


def plan_of(x, z):
    dx, dz = x - HEART[0], z - HEART[1]
    return dx * math.cos(TURN) + dz * math.sin(TURN), dz * math.cos(TURN) - dx * math.sin(TURN)


def stones():
    """What stands of the old town: model, x, z, turn, and what it covers in metres (wide, deep), 0 for nothing."""
    dice, out = np.random.default_rng(SEED + 5), []
    turn = -TURN
    def put(name, u, v, more=0.0, wide=0, deep=0, size=1.0):
        out.append((name, *old(u, v), turn + more, wide, deep, size))
    # The great street from the south to the rock, with columns on both sides, more of them fallen the nearer it comes to the sea.
    long = math.hypot(190, 282)
    a = math.atan2(190, -282)
    for n in range(12):
        t = (n + 0.5) / 12
        u, v = -150 + 190 * t, 196 - 282 * t
        for side in (-1, 1):
            pu, pv = u + side * 15 * math.cos(a), v + side * 15 * math.sin(a)
            if abs(pu - BASIN[0]) < BASIN[2] + 5 and abs(pv - BASIN[1]) < BASIN[3] + 5:
                continue
            luck = dice.random()
            if n in (3, 8):
                put("sunk-portal", pu, pv, -a, 16, 4)
            elif luck < 0.60:
                put("sunk-column", pu, pv, dice.uniform(0, 6), 3, 3)
            elif luck < 0.85:
                put("sunk-drums", pu + side * 4 * math.cos(a), pv + side * 4 * math.sin(a), -a + math.pi / 2 + dice.uniform(-0.4, 0.4), 16, 3)
    for u, v in ((-60, -62), (-34, -62), (60, -62), (92, -62), (150, 18), (170, 18), (-180, 62), (-150, 62), (40, 62 - 40), (76, 22)):
        put("sunk-column" if dice.random() < 0.7 else "sunk-drums", u, v, dice.uniform(0, 6), 3, 3)
    put("sunk-arch", 60, 66, 0, 16, 4), put("sunk-portal", 160, -66, 0, 16, 4)
    # Quays with stairs around the inner harbour.
    put("sunk-stairs", -20, 60, math.pi, 14, 8), put("sunk-stairs", 56, 118, -math.pi / 2, 14, 8), put("sunk-stairs", -168, -18, 0.3, 14, 8), put("sunk-stairs", 196, 70, -0.5, 14, 8)
    for (u0, v0), (u1, v1) in WALLS:
        far = math.hypot(u1 - u0, v1 - v0)
        way = math.atan2(u1 - u0, v1 - v0)
        for n in range(int(far // 16)):
            t = (n + 0.5) * 16 / far
            if dice.random() < 0.20 or n in (3,):       # gaps for tanks
                continue
            put("sunk-wall", u0 + (u1 - u0) * t, v0 + (v1 - v0) * t, way + math.pi / 2, 16, 5)
    for u, v in ((-104, 84), (96, 76), (-190, 96), (30, -92), (176, -30), (-60, -8), (110, 150), (-206, -20)):
        put("sunk-jars", u, v, dice.uniform(0, 6), 6, 5)
    put("sunk-host", *HOST, 0.5, 15, 5)
    for x, z, way in LIGHT:
        out.append(("sunk-light", x, z, way, 0, 0, 1.0))
    out.append(("sunk-door", DOOR[0], DOOR[1] - 4, 0.0, 22, 10, 1.0))
    return out


STONES = stones()


def light_parts():
    """The three pieces of the lighthouse: middle, turn, wide and long."""
    for x, z, way in LIGHT:
        for at, wide, long in ((-27, 18, 28), (6, 14, 24), (34, 11, 17)):
            yield x + at * math.sin(way), z + at * math.cos(way), way, wide, long


def covered(x, z):
    """Where the old stones stand, for the cells of the rules."""
    out = np.zeros(x.shape, bool)
    def box(px, pz, turn, wide, deep):
        dx, dz = x - px, z - pz
        out[(np.abs(dx * math.cos(turn) - dz * math.sin(turn)) <= wide / 2) & (np.abs(dx * math.sin(turn) + dz * math.cos(turn)) <= deep / 2)] = True
    for name, px, pz, turn, wide, deep, _ in STONES:
        if wide:
            box(px, pz, turn, wide, deep)
    for px, pz, turn, wide, long in light_parts():
        box(px, pz, turn, wide, long)
    return out


def build():
    w, r = World(WIDE, HIGH), {}
    x, z = w.x, w.z
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    bx, bz = bend(w, SEED + 10, (170, 26), (62, 16), (24, 7), (9, 2.4))
    land_ = area(bx, bz, COAST)
    for line in FAR:
        land_ = np.maximum(land_, area(bx, bz, line))
    away = -land_
    # Inside the bay the bottom is one wide plain; outside it goes down fast.
    mouth = np.interp(x, [120, 340, 560, 800, 1040, 1260, 1480], [470, 392, 348, 330, 346, 388, 470]) + 26 * large + 14 * middle + 5 * small     # north of this line is the open sea
    bay = np.minimum(z - mouth, np.minimum(x - 250, 1350 - x) + 60)
    outer = np.interp(away, [-12, 0, 10, 26, 60, 150, 320], [1.9, 0.4, -0.6, -1.8, -3.6, -6.2, -8.5]) + 0.3 * middle * step(8, 30, away) - 0.7 * large * step(40, 120, away)
    # The plain: long bars, shallow troughs between them that keep a little water, creeks that drain it to the north.
    bars = noise(x, z, 74, SEED + 20, 4, stretch=2.2, turn=-14)
    plain = 0.66 + 0.30 * bars + 0.16 * middle + 0.05 * small + 0.0011 * np.clip(z - 560, -200, 400)
    fall = np.interp(bay, [-140, -60, -16, 24], [-7.0, -3.4, -1.3, 0.0])
    height = mix(outer, plain, step(-6, 40, bay))
    height = np.where(bay < 40, np.minimum(np.maximum(height, outer), plain + fall), height)
    creek = creeks(w, (bay > 20) & (land_ < -6), (bay <= 20) & (land_ < 0), SEED + 21, wild=1.7, size=30)
    cut = carve(creek, 900, 2.4, 0.95, power=0.36, most=8, soft=1.0) * step(4, -10, land_)
    # ---- The old town: streets a little higher, plots with the feet of walls ----
    u, v = plan_of(x, z)
    town = np.minimum(np.minimum(u + 214, 214 - u), np.minimum(v + 116, 176 - v)) + 22 * noise(x, z, 70, SEED + 30, 3)
    in_town = step(-6, 14, town)
    street = np.full(w.shape, -99, np.float32)
    for u0, v0, u1, v1, half in STREETS:
        far = near_line(u, v, np.array([(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t) for t in np.linspace(0, 1, 9)], float))[0]
        street = np.maximum(street, half - far)
    plot_u, plot_v = np.mod(u + 7, 27.0), np.mod(v + 3, 22.0)
    who = np.floor((u + 7) / 27) * 17.3 + np.floor((v + 3) / 22) * 31.7
    luck = np.mod(np.sin(who) * 43758.5453, 1)
    edge = np.minimum(np.minimum(plot_u, 27 - plot_u) - 2.2, np.minimum(plot_v, 22 - plot_v) - 2.0)           # metres inside the plot
    cross = np.minimum(np.abs(plot_u - 9 - 8 * luck), np.where(plot_u < 9 + 8 * luck, np.abs(plot_v - 11), 9))
    line = np.where(edge > -0.2, np.minimum(np.abs(edge - 0.6), np.where(edge > 0.6, cross, 9)), 9)
    broken = noise(x, z, 16, SEED + 31, 3)
    feet = step(1.15, 0.55, line) * step(-0.30, 0.10, broken + 0.7 * (luck - 0.35)) * step(4, 14, town) * step(-3, -5, street) * step(ROUND + 1, ROUND + 3, np.hypot(u - MOSAIC[0], v - MOSAIC[1]))
    ground_ = 0.62 + 0.22 * large + 0.12 * middle + 0.03 * small
    height = mix(height, np.maximum(height * 0.35 + ground_ * 0.65, 0.28), in_town * step(0, 30, bay))
    cut = cut * (1 - 0.92 * in_town)
    height = height - cut
    paved = step(-0.5, 1.5, street) * in_town * step(-0.52, -0.22, noise(x, z, 24, SEED + 32, 3))
    height = np.where(paved > 0, np.maximum(height, mix(height, 0.86 + 0.05 * small, paved)), height)
    # The great street lies higher than the others, on its own dam: it is the last to go under, and one sees that from above.
    u0, v0, u1, v1, half = STREETS[0]
    great = half - near_line(u, v, np.array([(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t) for t in np.linspace(0, 1, 9)], float))[0]
    great = step(-3.5, 1.5, great) * step(0, 14, town)
    height = mix(height, np.maximum(height, 1.55 + 0.05 * small), great)
    height = height + 0.62 * feet * (0.7 + 0.5 * luck)
    hollow = np.minimum(BASIN[2] - np.abs(u - BASIN[0]), BASIN[3] - np.abs(v - BASIN[1])) + 0.5 * small
    height = mix(height, np.minimum(height, -1.7 + 0.25 * middle), step(-0.4, 1.2, hollow))
    quay = step(-7.5, -6.5, hollow) * step(0.6, -0.4, hollow)
    height = np.where(quay > 0.05, mix(height, 1.12 + 0.05 * small, quay * step(-0.7, -0.4, noise(x, z, 20, SEED + 33, 2))), height)
    # The rock in the middle.
    rx, rz = bend(w, SEED + 34, (30, 6), (11, 2.6), (4, 1.0))
    rock = area(rx, rz, ROCK)
    front = step(16, 8, np.abs(x - DOOR[0])) * step(DOOR[1] - 2, DOOR[1] + 4, z)
    rock = np.minimum(rock, mix(rock, -4, front))
    height = np.maximum(height, np.interp(rock, [-5, 0, 2.5, 7, 16, 30], [-9, 0.9, 6.5, 10.5, 12.4, 13.2]) + (0.7 * small + 0.5 * middle) * step(1, 6, rock))
    level = np.hypot((x - DOOR[0]) / 1.4, z - DOOR[1] - 26)                                       # an open square before the door
    height = mix(height, 0.92 + 0.03 * small, step(27, 20, level) * step(2, -1, rock))
    # ---- The land ----
    crest = np.zeros(w.shape, np.float32)
    kx, kz = bend(w, SEED + 40, (60, 14), (22, 6), (8, 2))
    for l in CRESTS:
        c = curve(l)
        far, at, _ = near_line(kx, kz, c)
        up = np.clip(1 - far / along(c, at, 3), 0, 1)
        crest = np.maximum(crest, along(c, at, 2) * step(0, 0.42, up) * (0.72 + 0.28 * up))
    strata = lambda q: np.floor(q / 2.6) * 2.6 + 2.6 * step(0.55, 1.0, np.mod(q / 2.6, 1))
    rise = np.interp(land_, [0, 8, 18, 34, 70, 200], [0.4, 1.6, 2.7, 3.4, 3.9, 4.4]) + 0.22 * middle + 0.3 * large * step(20, 60, land_)
    on_land = step(-3, 3, land_)
    height = mix(height, rise, on_land)
    crest = strata(crest + 0.5 * middle * step(1, 3, crest)) * step(14, 34, land_)
    desert = step(1160, 1230, z + 40 * large + 16 * middle) * step(20, 50, land_)
    waves = blur(ridges(x + 9 * middle, z, 58, SEED + 41, octaves=2, stretch=2.4, turn=20) ** 2.2, 1.6)
    height = height + 2.4 * waves * desert * step(1225, 1290, z) * step(1.5, 0.2, crest) + crest
    road = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, SEED + 200, (80, 5), (24, 1.4))
    for l in ROADS:
        road = np.minimum(road, near_line(jx, jz, curve(l))[0])
    bx, bz = bend(w, SEED + 50, (44, 9), (16, 4), (6, 1.2))
    village = area(bx, bz, VILLAGE)
    height = np.where(village > -10, np.maximum(height, mix(height, 4.7 + 0.12 * middle, step(-10, 3, village))), height)
    slip = near_line(bx, bz, np.array(SLIP, float))[0]
    height = mix(height, np.minimum(height, -0.5 - 0.6 * step(980, 900, z)), step(13, 6, slip + 2 * small) * step(2, -4, village - 6))
    # ---- Bases, roads, the fort ----
    height, home = homes(w, height.astype(np.float32), STARTS, SEED + 100)
    r.update(home)
    even, on = blur(height, 7), step(7, 4, road) * (land_ > 5) * (crest < 1.5)
    height = mix(height, np.maximum(even, 3.3), on * (1 - r["ramp"]) * (1 - r["top"]))
    r["built"], r["way"], r["level"], r["court"], r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height.astype(np.float32), f)
        height = out["height"]
        for k in ("built", "way", "level"):
            r[k] = np.maximum(r[k], out[k])
        r["court"] |= out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    grove = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (50, 10), (18, 4))
    for px, pz, radius in GROVES:
        grove = np.maximum(grove, radius - np.hypot((bx - px) * 0.9, (bz - pz) * 1.12))
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    fields = (z > 1040) & (z < 1180) & (land_ > 40) & (road > 9) & (village < -12) & (r["level"] < 0.02) & (near > 150) & (desert < 0.3) & (crest < 0.3)
    grove = np.where((land_ > 16) & (road > 8) & (r["ramp"] < 0.02) & (r["base"] < -8) & (village < -4) & (r["level"] < 0.02) & (crest < 0.3), grove, -99)
    r.update(height=np.minimum(height, 25).astype(np.float32), land=land_, large=large, middle=middle, small=small, bay=bay, cut=cut, bars=bars, town=town, street=street, great=great, paved=paved, feet=feet, hollow=hollow, quay=quay, rock=rock,
             crest=crest, desert=desert, waves=waves, road=road, village=village, slip=slip, grove=grove, fields=fields, near=near, luck=luck, edge=edge)
    r["houses"] = settle(w, r)
    return w, r


HOUSES = {"house-a": (10, 10), "house-b": (14, 10), "house-c": (12, 12), "dovecote": (6, 6), "water-tower": (8, 8)}


def settle(w, r):
    dice, taken, out = np.random.default_rng(SEED + 7), [], []
    def put(name, hx, hz, turned=False, gap=3.4):
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        hx, hz = 2 * round((hx - a / 2) / 2) + a / 2, 2 * round((hz - b / 2) / 2) + b / 2
        if any(abs(hx - q[0]) < (a + q[2]) / 2 + gap and abs(hz - q[1]) < (b + q[3]) / 2 + gap for q in taken):
            return
        corners = [(hx + i * (a / 2 + 1), hz + j * (b / 2 + 1)) for i in (-1, 1) for j in (-1, 1)]
        if any(pick(r["village"], [cx], [cz])[0] < 1 or pick(r["road"], [cx], [cz])[0] < 7 or pick(r["slip"], [cx], [cz])[0] < 17 for cx, cz in corners):
            return
        taken.append((hx, hz, a, b)), out.append((name, hx, hz, turned))
    put("dovecote", 744, 1030), put("water-tower", 902, 1102)
    for hz in (1046, 1086, 1028, 1104, 1014, 1118):
        for hx in range(700, 940, 5):
            if dice.random() < 0.55:
                put(dice.choice(["house-a", "house-b", "house-c"], p=[.44, .24, .32]), hx + dice.uniform(-2, 2), hz + dice.uniform(-2, 2), dice.random() < 0.4, dice.choice([3.4, 3.4, 9]))
    return out


CROPS = ["5f7f34", "6f8c3a", "86953f", "b59f55", "4c6a30", "7b8a44", "93a04c", "6b5238"]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land_ = r["large"], r["middle"], r["small"], r["land"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    ones = np.ones((*h.shape, 1), np.float32)
    lean = slope(blur(h, 0.9))
    pattern = noise(x, z, 6, SEED + 123, 4, rough=0.65)
    # The floor of the sea: pale sand on the bars, wet and dark in the troughs, weed where it never dries.
    pic = lerp(c3("6f7358") * ones, c3("c3ad80"), step(-3.2, 0.3, h + 0.4 * middle))
    wet = step(0.95, 0.30, h + 0.12 * small)
    pic = lerp(pic, c3("8e7a55"), 0.75 * wet * step(-0.8, 0.0, h))
    pic = lerp(pic, c3("e0cda0"), 0.8 * step(0.75, 1.15, h + 0.2 * r["bars"]) * step(2.2, 1.4, h))
    pic = pic * (1 + 0.055 * np.sin((x * 0.35 + z * 0.94 + 6 * middle + 2 * small) * 2 * np.pi / 3.4) * step(-0.2, 0.4, h) * step(1.9, 1.4, h))[..., None]
    weed = some(34, 124, 0.10, 0.40) * step(0.9, 0.3, h) * step(-3.5, -0.6, h)
    pic = lerp(pic, lerp(c3("4d5a30") * ones, c3("6d7040"), 0.5 + pattern), 0.72 * weed)
    pic = lerp(pic, c3("5d5038"), 0.7 * step(0.15, 0.7, r["cut"]))
    # The old town: slabs with weed in the joints, the feet of walls, floors of small stones in some houses.
    u, v = plan_of(x, z)
    joint = np.maximum(step(0.32, 0.12, np.abs(np.mod(u, 3.2) - 1.6 * 0)), step(0.32, 0.12, np.mod(v + 1.6 * np.mod(np.floor(u / 3.2), 2), 2.6)))
    slab = lerp(c3("b7a581") * ones, c3("d8c8a2"), step(-0.5, 0.6, pattern + 0.5 * np.sin(np.floor(u / 3.2) * 12.9 + np.floor(v / 2.6) * 78.2)))
    slab = lerp(slab, c3("5f6238"), 0.6 * joint)
    slab = lerp(slab, c3("6b7044"), 0.55 * some(20, 131, 0.12, 0.5))
    pic = lerp(pic, slab, 0.95 * np.maximum(r["paved"], step(0.3, 0.8, r["quay"])))
    # What stays dry longest is bright, what goes under first is dark and has weed: the way of the sea can be read before it comes.
    low = r["town"] > 6
    pic = lerp(pic, c3("6d6b48"), 0.42 * low * step(0.72, 0.42, h) * (r["paved"] < 0.5))
    pic = lerp(pic, lerp(c3("e2d2aa") * ones, c3("f0e4c4"), step(-0.5, 0.6, pattern)), 0.48 * r["great"] * (1 - 0.6 * joint))
    # The mosaic: a star of sixteen points in a ring of waves, in four colours.
    mu, mv = u - MOSAIC[0], v - MOSAIC[1]
    mr, ma = np.hypot(mu, mv), np.arctan2(mv, mu)
    star = np.abs(np.mod(ma * 16 / (2 * np.pi), 1) - 0.5) * 2
    tiles = lerp(c3("ead9b4") * ones, c3("a8432c"), ((mr < 4.0 + 6.0 * star) & (mr > 2.2)).astype(np.float32))
    tiles = lerp(tiles, c3("1f6674"), (((mr < 2.2) & (mr > 1.0)) | (np.abs(mr - 12.2 - 0.7 * np.sin(ma * 20)) < 0.75) | ((mr > 14.0) & (mr < 14.8))).astype(np.float32))
    tiles = lerp(tiles, c3("d79a35"), ((mr < 1.0) | (np.abs(mr - 10.6) < 0.35)).astype(np.float32))
    gone = step(0.30, 0.50, noise(x, z, 8, SEED + 144, 3) + 0.25 * step(9, 15, mr))
    pic = lerp(pic, tiles * (1 + 0.06 * fine)[..., None], 0.94 * step(ROUND, ROUND - 0.6, mr) * (1 - gone))
    square = step(27, 21, np.hypot((x - DOOR[0]) / 1.4, z - DOOR[1] - 26)) * (r["rock"] < 1)
    pic = lerp(pic, slab, 0.9 * square)
    inside = (r["edge"] > 1.2) & (r["town"] > 12) & (r["street"] < -4)
    tile = np.mod(np.floor(u / 1.6) + np.floor(v / 1.6), 2)
    floor = lerp(lerp(c3("a8543a") * ones, c3("d9c9a4"), tile), c3("3f6a74"), step(2.6, 2.0, np.abs(r["edge"] - 3.4)) * 0.8)
    pic = lerp(pic, floor, 0.62 * (inside & (r["luck"] > 0.80)) * step(-0.2, 0.2, noise(x, z, 9, SEED + 133, 3) + 0.1))
    pic = lerp(pic, lerp(c3("a3906a") * ones, c3("d5c49c"), 0.5 + pattern), 0.95 * step(0.15, 0.5, r["feet"]))
    # The shore.
    beach = step(-8, 2, land_) * step(34, 20, land_ + 8 * middle)
    pic = lerp(pic, lerp(c3("dcc592") * ones, c3("ead9b0"), 0.5 + middle), beach)
    pic = lerp(pic, c3("77683f"), 0.5 * step(0.35, 0.05, np.abs(h - 2.4 - 0.25 * small)) * some(9, 128, -0.2, 0.4) * (land_ > -14))
    # Inland: dry earth, green near the village, desert behind.
    inland = step(20, 36, land_ + 8 * middle)
    e = lerp(c3("b39763") * ones, c3("cdb483"), step(-0.5, 0.7, middle + 0.4 * small))
    e = lerp(e, c3("8b8a4c"), 0.65 * some(40, 129, 0.0, 0.45) * step(1200, 1120, z))
    e = lerp(e, c3("a5895a"), 0.5 * some(20, 130, 0.2, 0.6))
    pic = lerp(pic, e, inland)
    fu, fv = x * 0.97 + z * 0.24, z * 0.97 - x * 0.24
    strip, half = np.floor(fu / 13), np.floor(fv / 46)
    crop = np.stack([colour(c) for c in CROPS])[(np.mod(np.sin(strip * 12.9898 + half * 37.719) * 43758.5453, 1) * len(CROPS)).astype(int).clip(0, len(CROPS) - 1)]
    crop = crop * (1 + 0.12 * np.sin(fu * 2 * np.pi / 1.6) + 0.1 * fine)[..., None]
    crop = lerp(crop, c3("54402b"), 0.8 * np.maximum(step(1.0, 0.4, np.minimum(np.mod(fu, 13), 13 - np.mod(fu, 13))), step(1.2, 0.5, np.minimum(np.mod(fv, 46), 46 - np.mod(fv, 46)))))
    r["farm"] = blur(r["fields"].astype(np.float32), 3)
    pic = lerp(pic, crop, step(0.45, 0.75, r["farm"]))
    d = lerp(c3("cfa869") * ones, c3("e6ca92"), step(0.15, 0.8, r["waves"] + 0.25 * middle))
    d = d * (1 + 0.035 * np.sin((x * 0.86 + z * 0.5 + 5 * middle) * 2 * np.pi / 3.1) + 0.05 * fine)[..., None]
    pic = lerp(pic, d, r["desert"])
    pic = lerp(pic, lerp(c3("5f6a30") * ones, c3("86853f"), 0.5 + pattern), 0.8 * step(-2, 4, r["grove"]))
    # Limestone.
    bare = np.maximum(step(0.55, 1.0, lean + 0.15 * fine) * step(1.6, 2.6, h) * (1 - step(0.1, 0.5, r["ramp"])), step(0.6, 1.6, r["crest"]) * 0.75)
    bare = np.maximum(bare, step(-1, 2, r["rock"]))
    stone = lerp(c3("bfa77a") * ones, c3("e4d5ae"), 0.5 + 0.8 * noise(x, z, 5, SEED + 143, 3))
    stone = lerp(stone, c3("9c8054"), 0.45 * step(0.1, 0.5, np.sin(h * 4.2 + 2 * small)))
    stone = lerp(stone, c3("5b5c36"), 0.8 * step(3.6, 2.4, h + 0.5 * small) * step(-2, 1, r["rock"]))
    pic = lerp(pic, stone, 0.95 * bare)
    # Bases, village, ways.
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.4, 6.0, h)
    pic = lerp(pic, lerp(c3("b89a68") * ones, c3("d2ba8a"), some(24, 138, -0.3, 0.3)), 0.72 * some(42, 145, -0.3, 0.3) * yard)
    people = step(-5, 2, r["village"])
    pic = lerp(pic, lerp(c3("b59a6e") * ones, c3("d4bd90"), step(-0.5, 0.6, middle + 0.6 * small)), people)
    paved = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"])
    pic = lerp(pic, lerp(c3("b3a07a") * ones, c3("cdbb92"), some(9, 141, -0.4, 0.4)), 0.8 * paved * step(1.0, 0.6, lean))
    way = np.maximum(step(5.0, 3.6, r["road"] + 0.7 * fine) * step(1.9, 2.7, h) * step(20, -4, r["base"]), r["way"] * step(0.8, 1.4, h))
    pic = lerp(pic, lerp(c3("a88a5c") * ones, c3("cbb286"), 0.5 + 0.5 * large), 0.9 * way)
    pic = lerp(pic, c3("84683f"), 0.45 * way * step(0.8, 0.2, np.abs(r["road"] - 1.7)))
    pic = lerp(pic, c3("b3966a"), 0.55 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.05 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(bare=bare, way=way, yard=yard, paved=paved, slab=np.maximum(np.maximum(r["paved"], square), step(0.3, 0.8, r["quay"])), beach=beach, inland=inland, people=people, wet=wet, weed=weed, farm=step(0.45, 0.75, r["farm"]))
    return np.clip(pic, 0, 0.94).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("mud", (share(r["cut"]) > 0.3) & (h < 0.6) | (share(r["slip"]) < 9) & (h < 1.4) & (share(r["land"]) > -60))
    is_("plain", (share(r["land"]) > 24) & (h > 2))
    is_("desert", share(r["desert"]) > 0.5)
    is_("dune", (share(r["desert"] * r["waves"]) > 0.34) & (share(r["crest"]) < 0.5))
    is_("farm", share(more["farm"]) > 0.5)
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1.5))
    is_("road", (share(more["way"]) > 0.45) | (share(more["slab"]) > 0.6) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("packed", (share(more["yard"]) > 0.5) | (share(r["court"].astype(np.float32)) > 0.5))
    is_("grove", share(r["grove"]) > 0)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, hx, hz, turned in r["houses"]:
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        kind[int(round(hz - b / 2)) // 2:int(round(hz + b / 2)) // 2, int(round(hx - a / 2)) // 2:int(round(hx + a / 2)) // 2] = KINDS.index("house" if name.startswith("house") else "block")
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1.0
    is_("ruin", covered(cx, cz))
    return h, kind


BETWEEN = [("West Arm Vent", 3, 0, "flats"), ("East Arm Vent", 1, 2, "flats")]
MIDDLE = [("Lighthouse Vent", (930, 640), "flats"), ("Column Street Vent", (560, 700), "flats"), ("Door Vent", (840, 540), "flats"), ("Palm Vent", (290, 335), "field"), ("Well Vent", (1350, 350), "field"), ("West Watch Vent", (186, 742), "yard"), ("East Watch Vent", (1446, 762), "yard"), ("Deep Vent", (800, 250), "sea"), ("Anchor Vent", (500, 260), "sea"), ("Net Vent", (1100, 260), "sea")]


BAY = [(400, 560), (1200, 560), (1215, 860), (430, 890)]           # where each start comes down to the bay


def plan(w, r, h, kind):
    out = {"title": "Sunken Harbour", "about": "Egypt. At low water an old town comes out of the sea, and tanks drive through it.",
           "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"]} for f in r["forts"]],
           "lands": [["The old town", "Dry at low water. Its stones stop tanks and ships."], ["The bay", "At low water everybody crosses it. At high water only ships do."], ["Fishing village", "Soldiers go into the houses. The coast road stays dry."], ["Palm groves", "They hide units and slow them down."], ["Limestone", "Nobody climbs the edge of the tableland."]]}
    find = Finder(w, r, h, kind, out, STARTS)
    find.vents("home", "Home", 9, 36, by=(BAY, 0, 165))          # on the side of the bay: the first hovercraft goes on from there, and has to see its own salvage
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.80)
    find.vents("field", "Garden", 24, 40, within=0.08)
    find.vents("flats", "Shore", 40, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((38, 44, 50), ((700, 720), (900, 480), (620, 520), (1000, 700)), beside=find.even_flats())
    return find.finish(flats=False)


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.75 * step(1.3, 0.6, r["height"]) * step(4, -6, r["land"]))
    lay("wet", 0.6 * more["wet"] * step(4, -6, r["land"]))
    lay("desert", np.maximum(r["desert"], 0.6 * more["inland"]))
    lay("meadow", 0.8 * np.maximum(more["farm"], step(-2, 4, r["grove"])))
    lay("soil", np.maximum(0.7 * more["people"], np.maximum(0.5 * more["yard"], 0.8 * more["way"])))
    lay("rock", np.maximum(more["bare"], step(0.2, 0.6, r["feet"])))
    lay("paving", np.maximum(0.95 * more["slab"], 0.7 * more["paved"]))
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    lean = slope(blur(h, 1.5))
    free = np.ones(w.shape, bool)
    for name, hx, hz, _ in r["houses"]:
        free[(np.abs(x - hx) < 8) & (np.abs(z - hz) < 8)] = False
    stones_ = ~nd.binary_dilation(covered(x, z), iterations=2)
    open_ = (lean < 0.4) & (r["road"] > 6) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["basin"] < 0.05) & free
    all_ = [*r["fort_things"]]
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    for name, hx, hz, turned in r["houses"]:
        put(name, hx, hz, 1.0, (math.pi / 2 if turned else 0) + (math.pi * dice.integers(2) if name.startswith("house") else 0), 0.0)
    for name, px, pz, turn, *_, size in STONES:
        put(name, px, pz, size, turn, {"sunk-light": 0.6, "sunk-jars": 0.5, "sunk-drums": 0.4, "sunk-door": 0.0}.get(name, 0.3))
    add("palm", np.where(open_ & (r["grove"] > 0), 0.9, 0), 120000, (0.8, 1.25), 0.1, gap=6.0)
    shore = open_ & (h > 2.8) & (r["land"] > 10) & (r["land"] < 60) & (z > 900) & (r["village"] < -2)
    add("palm", np.where(shore, 0.35 * step(0.1, 0.5, noise(x, z, 40, SEED + 302, 3)), 0) + np.where((r["village"] > 2) & open_, 0.06, 0), 120000, (0.75, 1.2), 0.1, gap=6)
    add("shrub", np.where(open_ & (h > 2.9) & (r["village"] < 0) & (r["farm"] < 0.1), 0.03 + 0.2 * step(0.1, 0.5, noise(x, z, 30, SEED + 303, 3)), 0), 120000, (0.25, 0.6), 0.05, power=1.4, gap=3)
    add("stone", np.where((r["town"] > 0) & (h > 0) & stones_ & (r["paved"] < 0.3), 0.16, 0) + np.where((r["rock"] > -9) & (r["rock"] < 0) & (np.abs(x - DOOR[0]) > 16), 0.4, 0), 160000, (0.25, 0.9), 0.15, power=2)
    add("stone", np.where((r["crest"] > 0.05) & (r["crest"] < 2.2), 0.3, 0), 90000, (0.3, 0.9), 0.1, power=2)
    add("boulder", np.where((r["rock"] > -6) & (r["rock"] < 1.5) & (np.abs(x - DOOR[0]) > 20), 0.30, 0) + np.where((r["crest"] > 0.05) & (r["crest"] < 1.4), 0.12, 0), 60000, (0.4, 1.1), 0.3, power=2, gap=5)
    for px, pz, turn in ((788, 986, 0.2), (777, 952, 0.35), (767, 916, 0.3), (754, 880, 0.1), (797, 968, 0.5), (750, 830, 0.0), (610, 650, 1.2), (690, 540, 0.4), (1010, 470, 2.0), (520, 820, 1.0), (1090, 800, 2.4), (980, 250, 0.7), (560, 180, 0.4), (1190, 250, 1.0), (520, 230, 2.0), (800, 60, 0.6), (700, -80, 0.8), (1100, -60, 1.9)):
        put("felucca", px, pz, dice.uniform(0.9, 1.15), turn, 0.0)
    for name, px, pz, turn in (("crates", 766, 1002, 0.3), ("drums", 808, 1000, 1.0), ("crates", 822, 998, 1.4)):
        put(name, px, pz, 0.9, turn, 0.05)
    put("shipwreck", 1130, 640, 1.2, 0.8, 0.8)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
