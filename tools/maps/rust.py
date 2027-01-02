"""
Rust Coast, an invented desert between two seas. The sea once stood higher here, and when it went it left its ships behind: freighters, trawlers
and one great liner that broke in two. It is no real place.

One wall parts the land into west and east: a ridge of soft sand, the liner in the middle of it, and the ridge again. Each ridge has two gates, and
one of the two is always buried under a dune. In every storm a dune walks from one gate to the other (src/Rules/DunePlan.cs knows the same gates).
Between north and south lies a bay on either side that is as flat as a table: at low water everybody drives over it, and when the sea comes it covers
all of it within seconds. So two ways follow the wind, and two follow the sea.
"""
import math
import sys

import big
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "rust"
WIDE, HIGH = 1600, 1360
SEED = 8317
LOOK = {"sun": [-38, -52], "sun_colour": "ffe2b8", "sun_energy": 2.15, "sky_top": "6f9fb4", "sky_horizon": "ecdcc0", "exposure": 0.88, "saturation": 1.04, "water": [0.96, 1.16, 1.08]}

COAST = [(260, -900), (210, -300), (250, -90), (226, 30), (236, 130), (262, 216), (276, 330), (250, 420), (292, 472), (366, 462), (440, 492), (494, 560), (560, 600), (578, 668), (540, 720), (532, 790), (452, 838), (352, 852), (276, 926), (270, 1030), (240, 1124), (160, 1160),
         (84, 1230), (60, 1330), (96, 1460), (20, 1700), (60, 2400), (1350, 2400), (1400, 1710), (1340, 1430), (1392, 1300), (1372, 1206), (1346, 1126), (1322, 1030), (1352, 926), (1306, 888), (1236, 906), (1150, 850), (1096, 776), (1030, 740), (1040, 640), (1100, 580), (1128, 512), (1216, 470), (1290, 486), (1346, 428),
         (1326, 330), (1352, 220), (1440, 160), (1530, 90), (1560, -30), (1500, -140), (1580, -330), (1560, -900)]
STARTS = [
    dict(name="North-West", land=(350, 318), harbour=(232, 308), sea=(110, 300), front=(424, 372), channel=[(150, 304), (90, 296), (-10, 280)], ramps=[[(424, 290), (482, 276), (552, 262)], [(384, 394), (404, 444), (424, 504)]], room=80),
    dict(name="North-East", land=(1252, 322), harbour=(1368, 318), sea=(1490, 312), front=(1180, 380), channel=[(1450, 316), (1510, 306), (1610, 290)], ramps=[[(1178, 296), (1120, 284), (1050, 262)], [(1220, 398), (1202, 448), (1182, 506)]], room=80),
    dict(name="South-East", land=(1246, 1032), harbour=(1364, 1036), sea=(1492, 1050), front=(1174, 978), channel=[(1446, 1044), (1508, 1052), (1610, 1070)], ramps=[[(1172, 1060), (1114, 1074), (1046, 1096)], [(1212, 954), (1192, 904), (1174, 850)]], room=80),
    dict(name="South-West", land=(348, 1028), harbour=(230, 1026), sea=(108, 1040), front=(426, 1002), channel=[(150, 1030), (90, 1044), (-10, 1060)], ramps=[[(422, 1052), (480, 1068), (548, 1088)], [(386, 952), (404, 900), (424, 846)]], room=80),
]
# The ridges of soft sand: x, z, height, half the width. They end at the bow and at the stern of the liner.
RIDGES = [[(742, -420, 17, 60), (770, -200, 15, 56), (792, -40, 14, 52), (806, 60, 15, 50), (812, 150, 13, 46), (798, 250, 17, 58), (776, 335, 16, 54), (772, 418, 12, 44), (786, 496, 14, 44), (794, 536, 10, 26)],
          [(806, 786, 9, 24), (826, 856, 15, 46), (834, 938, 12, 44), (826, 1020, 16, 54), (804, 1110, 17, 58), (788, 1204, 13, 46), (796, 1300, 15, 50), (824, 1420, 14, 52), (850, 1580, 16, 58), (880, 1790, 17, 60)]]
# The gates: x, z, the way through (degrees from east), half the width of the open ground. The rules have the same numbers.
GATES = [(812, 150, 6, 25), (772, 418, -6, 25), (834, 938, -5, 25), (788, 1204, 7, 25)]
LINER = (803, 680, math.radians(4))                                                                  # the gap between its two halves, and how it lies
PAN = [(648, 640), (672, 584), (734, 552), (800, 566), (868, 548), (932, 580), (958, 650), (950, 726), (922, 782), (862, 808), (804, 796), (742, 812), (680, 780), (652, 716)]      # the low ground around the liner
RUNS = [[(430, 640, 1), (478, 660, 9), (560, 676, 15), (610, 682, 15), (664, 676, 12), (720, 690, 8), (752, 676, 1)], [(1176, 720, 1), (1130, 696, 9), (1040, 680, 15), (992, 676, 15), (940, 684, 12), (890, 668, 8), (852, 684, 1)]]                 # the two creeks through which the sea gets there: x, z, half the width
FORDS = [(608, 682, 24), (992, 676, 24)]                                                             # where the ring road wades through them: as deep as a tank can wade at high water, and as shallow as a ship can sail
# The ships that lie on the land: model, x, z, turn (degrees, the bow looks that way from south over east), name if it is a fort, its yard, on which side.
SHIPS = [("rust-freighter", 690, 206, 62, "Sandbound Freighter", (694, 180)), ("rust-freighter", 896, 378, 238, "Red Freighter", (892, 404)), ("rust-freighter", 712, 980, 118, "Silent Freighter", (708, 954)), ("rust-freighter", 912, 1150, 298, "Lost Freighter", (916, 1176)),
         ("rust-coaster", 396, 664, 24, "West Hulk", (378, 690)), ("rust-coaster", 1206, 690, 205, "East Hulk", (1224, 664))]
BOATS = [("rust-trawler", 560, 392, 20), ("rust-trawler", 1036, 426, 160), ("rust-trawler", 566, 944, 205), ("rust-trawler", 1030, 936, 345), ("rust-trawler", 612, 84, 80), ("rust-trawler", 1008, 1290, 250), ("rust-trawler", 470, 1230, 130), ("rust-trawler", 1130, 120, 300)]
HULLS = {"rust-freighter": (72, 15), "rust-coaster": (52, 12), "rust-trawler": (26, 8), "rust-bow": (84, 23), "rust-stern": (78, 23)}     # how long and how wide
ROADS = [[(552, 262), (620, 250), (700, 160), (812, 150), (930, 170), (1000, 240), (1050, 262)], [(552, 262), (600, 330), (680, 414), (772, 418), (870, 440), (980, 360), (1050, 262)], [(548, 1088), (600, 1010), (690, 930), (834, 938), (940, 960), (1000, 1020), (1046, 1096)],
         [(548, 1088), (620, 1130), (690, 1200), (788, 1204), (900, 1206), (980, 1150), (1046, 1096)], [(600, 330), (596, 480), (604, 600), (606, 656), (610, 708), (614, 780), (604, 900), (600, 1010)], [(980, 360), (996, 490), (998, 600), (994, 650), (990, 702), (988, 790), (1000, 900), (1000, 1020)]]
SHOALS = [(394, 672, 50), (1208, 682, 50)]                                                           # the banks on which the ships in the bays lie

BAYS = [[(232, 400), (420, 420), (640, 560), (640, 760), (440, 900), (240, 940), (214, 800), (196, 670), (222, 540)], [(1372, 420), (1180, 420), (980, 560), (980, 760), (1160, 920), (1370, 930), (1392, 800), (1420, 690), (1384, 540)]]
LEAN = 9                                                                                            # degrees: the plan above is drawn upright, and the whole land leans


def lay(p):
    """A place of the plan on the map: leaned, and swung in an S, so that no half looks like the other one in a mirror."""
    dx, dz, c, s = p[0] - 800, p[1] - 680, math.cos(math.radians(LEAN)), math.sin(math.radians(LEAN))
    qx, qz = 800 + dx * c - dz * s, 680 + dx * s + dz * c
    return (qx + 30 * math.sin((qz - 560) / 210) * math.exp(-((qx - 800) / 420) ** 2), qz + 26 * math.sin((qx - 640) / 250) * math.exp(-((qz - 680) / 500) ** 2), *p[2:])


def lay_all(q):
    if isinstance(q, tuple) and len(q) >= 2 and all(isinstance(v, (int, float)) for v in q[:2]):
        return lay(q)
    if isinstance(q, dict):
        return {k: lay_all(v) for k, v in q.items()}
    return type(q)(lay_all(v) for v in q) if isinstance(q, (list, tuple)) else q


COAST, STARTS, RIDGES, PAN, RUNS, FORDS, ROADS, SHOALS, BAYS = (lay_all(q) for q in (COAST, STARTS, RIDGES, PAN, RUNS, FORDS, ROADS, SHOALS, BAYS))
GATES = [(*lay((x, z)), turn + LEAN, half) for x, z, turn, half in GATES]
LINER = (*lay(LINER[:2]), LINER[2] - math.radians(LEAN) + 0.10)
SHIPS = [(name, *lay((x, z)), turn - LEAN, title, lay(yard)) for name, x, z, turn, title, yard in SHIPS]
BOATS = [(name, *lay((x, z)), turn - LEAN) for name, x, z, turn in BOATS]


def hull(name, half=0.0):
    """Half the length and half the width of a ship."""
    long, wide = HULLS[name]
    return long / 2 + half, wide / 2 + half


def ships():
    """All ships: model, x, z, turn in radians. Both halves of the liner belong to them."""
    x, z, turn = LINER
    far = lambda d: (x + d * math.sin(turn), z + d * math.cos(turn))
    return [("rust-stern", *far(15 + 39), turn), ("rust-bow", *far(-15 - 42), turn + math.pi)] + [(n, sx, sz, math.radians(t)) for n, sx, sz, t, *_ in SHIPS + BOATS]


def under(x, z, more=0.0):
    """Metres inside the hulls: each is pointed at the bow and round at the stern."""
    out = np.full(x.shape, -99, np.float32)
    for name, sx, sz, turn in ships():
        long, wide = hull(name)
        u, v = (x - sx) * math.cos(turn) - (z - sz) * math.sin(turn), (x - sx) * math.sin(turn) + (z - sz) * math.cos(turn)
        t = np.clip(v / long, -1, 1)
        if name == "rust-bow":
            side = wide * np.where(t > 0.1, np.sqrt(np.clip(1 - ((t - 0.1) / 0.9) ** 2, 0, 1)), 1)
        elif name == "rust-stern":
            side = wide * np.where(t > -0.75, 1, 0.9)              # v points away from the gap: the round end is there
            side = wide * np.where(t > 0.55, np.sqrt(np.clip(1 - ((t - 0.55) / 0.5) ** 2, 0, 1)), 1)
        else:
            side = wide * np.where(t > 0.35, np.sqrt(np.clip(1 - ((t - 0.35) / 0.65) ** 2, 0, 1)), np.where(t < -0.8, 0.86, 1))
        out = np.maximum(out, np.minimum(side - np.abs(u), long - np.abs(v)))
    return out + more


def build():
    w, r = World(WIDE, HIGH), {}
    x, z = w.x, w.z
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    bx, bz = bend(w, SEED + 10, (170, 22), (62, 14), (24, 6), (9, 2.2))
    land_ = area(bx, bz, COAST)
    away = -land_
    # ---- The sea and the two bays ----
    outer = np.interp(away, [-12, 0, 10, 26, 60, 150, 320], [1.9, 0.4, -0.6, -1.8, -3.6, -6.2, -8.5]) + 0.3 * middle * step(8, 30, away) - 0.7 * large * step(40, 120, away)
    bay = np.full(w.shape, -99, np.float32)                        # metres inside the flat of a bay
    for line in BAYS:
        bay = np.maximum(bay, area(bx, bz, line) + 10 * large)
    bars = noise(x, z, 66, SEED + 20, 4, stretch=3.0, turn=86)
    plain = 0.98 + 0.11 * bars + 0.07 * middle + 0.02 * small + 0.0006 * np.clip(bay, 0, 330)          # so flat that the sea needs seconds and no more
    fall = np.interp(bay, [-140, -60, -16, 16], [-7.0, -3.4, -1.3, 0.0])
    height = mix(outer, plain, step(-6, 34, bay))
    height = np.where(bay < 34, np.minimum(np.maximum(height, outer), plain + fall), height)
    creek = creeks(w, (bay > 14) & (land_ < -6), (bay <= 14) & (land_ < 0), SEED + 21, wild=1.5, size=34)
    cut = carve(creek, 1500, 1.8, 0.62, power=0.34, most=6, soft=1.0) * step(4, -10, land_)
    height = height - cut
    # ---- The land: a low coastal plain, and dunes that the wind from the west has drawn up ----
    rise = np.interp(land_, [0, 8, 20, 44, 110, 260], [0.9, 2.0, 2.9, 3.4, 3.8, 4.3]) + 0.18 * middle + 0.28 * large * step(20, 60, land_)
    height = mix(height, rise, step(-3, 4, land_))
    road = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, SEED + 200, (80, 6), (24, 1.6))
    for l in ROADS:
        road = np.minimum(road, near_line(jx, jz, curve(l))[0])
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    afloat = under(x, z)
    pan = area(*bend(w, SEED + 30, (60, 12), (22, 5), (8, 1.4)), PAN)
    # Long crests across the wind, gentle towards it and steep behind.
    qx, qz = x + 16 * middle + 30 * large, z
    wave = noise(qx, qz, 74, SEED + 41, 3, stretch=2.6, turn=82)
    lee = noise(qx - 9, qz, 74, SEED + 41, 3, stretch=2.6, turn=82)
    crest = np.clip(ridges(qx, qz, 92, SEED + 43, octaves=2, stretch=2.8, turn=80), 0, 1) ** 2.4
    lot = step(-0.05, 0.45, noise(x, z, 230, SEED + 44, 2) + 0.25 * step(560, 660, x) * step(1040, 940, x) + 0.35 * step(200, 60, np.minimum(z, HIGH - z)))
    clear = step(26, 60, land_ + 10 * middle) * step(9, 24, road) * step(108, 150, near) * step(-10, -30, pan) * step(-8, -26, afloat)
    field = lot * clear
    dunes = (4.6 * crest + 0.9 * np.clip(wave - lee + 0.5, 0, 1)) * field
    height = height + dunes
    # ---- The ridges: one crest that winds like a snake, long towards the wind and steep behind, with the arms of older dunes on its back ----
    ridge, gate, top = np.zeros(w.shape, np.float32), np.full(w.shape, -99, np.float32), np.zeros(w.shape, np.float32)
    kx, kz = bend(w, SEED + 40, (90, 12), (34, 6), (12, 1.4))
    for l in RIDGES:
        c = curve(l)
        far, at, _ = near_line(kx, kz, c)
        line = sorted(l, key=lambda p: p[1])
        side = kx - np.interp(kz, [p[1] for p in line], [p[0] for p in line])
        snake = np.sin(kz / 21.0 + 1.3 * large) + 0.5 * np.sin(kz / 9.7 + 2 * middle)
        d = np.sign(side) * far - 8 * snake                         # metres behind the crest
        half = along(c, at, 3)
        k = np.where(d < 0, np.clip(1 + d / (half * 1.25), 0, 1), np.clip(1 - d / (half * 0.62), 0, 1))
        k = np.where(far > half * 1.5, 0, k)
        arms = ridges(kx + 0.5 * kz, kz, 46, SEED + 45, octaves=2, stretch=2.2, turn=-28) ** 2
        high = along(c, at, 2) * (1 + 0.10 * middle + 0.10 * snake)
        up = high * np.where(d < 0, k ** 1.25 + 0.16 * arms * k * (1 - k) * 2, k ** 0.92)
        top, ridge = np.maximum(top, up), np.maximum(ridge, k)
    for gx, gz, turn, half in GATES:
        t = math.radians(turn)
        u, v = (x - gx) * math.cos(t) + (z - gz) * math.sin(t), (z - gz) * math.cos(t) - (x - gx) * math.sin(t)
        gate = np.maximum(gate, half + 2.2 * middle + 1.2 * small + 0.0016 * u * u - np.abs(v) - 6 * np.clip((np.abs(u) - 70) / 10, 0, 9))
    open_ = step(-22, 0, gate)                                      # it opens like a funnel to both sides
    height = height + top * (1 - open_)
    height = mix(height, 3.75 + 0.05 * middle + 0.08 * large, step(-5, 1, gate) * step(0.02, 0.2, ridge))
    # ---- The pan around the liner, and the creeks that bring the sea there ----
    low = 1.12 + 0.10 * middle + 0.05 * small
    height = mix(height, np.minimum(height, low), step(-9, 7, pan) * step(0.55, 0.2, ridge * (1 - open_) + 0))
    runs = np.full(w.shape, -99, np.float32)
    for l in RUNS:
        c = curve(l)
        far, at, _ = near_line(bx * 0.25 + x * 0.75, bz * 0.25 + z * 0.75, c)
        runs = np.maximum(runs, along(c, at, 2) - far)
    height = mix(height, np.minimum(height, mix(1.05, -0.15, step(0, 7, runs))), step(-6, 3, runs)).astype(np.float32)
    # ---- Bases, roads, bridges ----
    height, home = homes(w, height.astype(np.float32), STARTS, SEED + 100)
    r.update(home)
    even, on = blur(height, 7), step(8, 4, road) * (land_ > 5) * (pan < -6) * (runs < -6)
    height = mix(height, np.maximum(even, 3.4), on * (1 - r["ramp"]) * (1 - r["top"]))
    for px, pz, wide in FORDS:
        far = np.hypot((x - px) * 0.8, z - pz) + 2 * middle
        height = mix(height, np.maximum(np.minimum(height, 1.85 + 0.015 * small), np.where(runs > -4, 1.84, 0)), step(wide + 8, wide - 4, far) * step(-16, -7, runs) * step(7.5, 5.5, np.abs(x - px) * 0.3))
    # ---- The ground under the ships is level, and the wind has scoured it: a hollow in front, a long tail of sand behind. ----
    r["court"] = np.zeros(w.shape, bool)
    for px, pz, radius in SHOALS:
        k = step(radius + 15, radius - 3, np.hypot((x - px) * 0.94, z - pz) + 5 * middle)
        height = mix(height, 3.45 + 0.05 * middle, k)
    lx, lz, _ = LINER
    yard = np.hypot((x - lx) * 0.55, z - lz) + 2 * small
    height = mix(height, 3.55, step(26, 15, yard) * (np.abs(x - lx) < 60))
    r["court"] |= (yard < 12) & (np.abs(x - lx) < 22)
    tail = np.zeros(w.shape, np.float32)
    for name, sx, sz, turn in ships():
        long, wide = hull(name)
        floor = 3.55 if name in ("rust-bow", "rust-stern") else 3.45 if name == "rust-coaster" else None
        d = np.hypot(x - sx, z - sz)
        own = under_one(x, z, name, sx, sz, turn)
        if floor is None:
            row, column = int((sz + BEYOND) / land.GRID), int((sx + BEYOND) / land.GRID)
            floor = max(3.5, float(blur(height[row - 40:row + 40, column - 40:column + 40], 12)[40, 40]))
        height = mix(height, floor, step(-9, -2.5, own) * (d < long + 30))
        behind = np.clip((x - sx - 2) / (long * 1.3), 0, 1)
        reach = np.abs((x - sx) * 0 + (z - sz))
        across = abs(long * math.cos(turn)) + wide * abs(math.sin(turn))
        t = step(0, 0.12, behind) * (1 - behind) ** 1.3 * step(across * 1.0, across * 0.45, reach) * step(2.5, 9, -own) * (d < long * 2)
        tail = np.maximum(tail, t)
        r["court"] |= (own > -11) & (own < -3) & (name != "rust-trawler")
    height = height + 1.5 * tail * step(3.0, 3.3, height) * step(5, 11, road) * (gate < -6) * (r["base"] < -10) * (r["ramp"] < 0.02)
    r["built"] = np.where(under(x, z) > 0, 1, 0).astype(np.uint8)
    soft = (1 - open_) * step(1.6, 3.4, top) * (pan < 2)
    r.update(height=np.minimum(height, 25).astype(np.float32), land=land_, large=large, middle=middle, small=small, bay=bay, cut=cut, bars=bars, field=field, crest=crest, dunes=dunes, ridge=ridge, soft=soft, gate=gate, pan=pan, runs=runs, road=road, near=near,
             ship=under(x, z), tail=tail, level=np.zeros(w.shape, np.float32))
    return w, r


def under_one(x, z, name, sx, sz, turn):
    long, wide = hull(name)
    u, v = (x - sx) * math.cos(turn) - (z - sz) * math.sin(turn), (x - sx) * math.sin(turn) + (z - sz) * math.cos(turn)
    return -np.hypot(np.maximum(np.abs(u) - wide, 0), np.maximum(np.abs(v) - long, 0)) + np.minimum(np.maximum(wide - np.abs(u), 0), np.maximum(long - np.abs(v), 0))


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land_ = r["large"], r["middle"], r["small"], r["land"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    ones = np.ones((*h.shape, 1), np.float32)
    pattern = noise(x, z, 6, SEED + 123, 4, rough=0.65)
    lean = slope(blur(h, 1.2))
    dz, dx = np.gradient(blur(h, 2.0), land.GRID)
    # The floor of the sea and of the bays: cool grey sand, a skin of dark mineral sand in long streaks, pools in the troughs.
    pic = lerp(c3("5b6a62") * ones, c3("b9a684"), step(-3.2, 0.3, h + 0.4 * middle))
    flat = step(-4, 6, r["bay"]) * step(2.0, 1.5, h)
    wet = step(1.12, 0.78, h + 0.07 * small)
    pic = lerp(pic, lerp(c3("8d7f69") * ones, c3("bba98a"), 0.5 + 0.9 * r["bars"]), 0.9 * flat)
    pic = lerp(pic, c3("6f675a"), 0.55 * flat * wet)
    streak = noise(x, z, 30, SEED + 130, 4, stretch=7, turn=4)
    pic = lerp(pic, c3("5c4a42"), 0.42 * step(0.12, 0.5, streak) * np.maximum(flat, 0.3))
    pic = lerp(pic, c3("4f5140"), 0.6 * step(0.12, 0.5, r["cut"]))
    # The land: pale apricot sand, rose where it is coarse, gravel plains swept bare between the dunes.
    e = lerp(c3("c9a271") * ones, c3("dfbf8e"), step(-0.5, 0.7, middle + 0.4 * small))
    gravel = some(70, 129, -0.10, 0.35) * (1 - r["field"]) * step(0.12, 0.05, lean)
    e = lerp(e, lerp(c3("8e7762") * ones, c3("a98f74"), 0.5 + pattern), 0.62 * gravel)
    e = lerp(e, c3("b67f5b"), 0.40 * some(54, 131, 0.05, 0.55) * (1 - gravel))
    d = lerp(c3("d3a56e") * ones, c3("ecca96"), step(-0.10, 0.14, -dx + 0.03 * fine))               # the side towards the wind is pale, the one behind it deep
    d = lerp(d, c3("b87c50"), 0.50 * step(0.10, 0.36, -dx))
    d = lerp(d, c3("7a5346"), 0.30 * step(0.15, 0.55, noise(x, z, 24, SEED + 133, 4, stretch=5, turn=84)) * step(0.02, 0.10, dx))      # dark mineral sand lies in the lee
    d = d * (1 + 0.035 * np.sin((x * 0.97 + z * 0.22 + 6 * middle) * 2 * np.pi / 3.2) + 0.04 * fine)[..., None]
    sand = np.clip(np.maximum(r["field"] * step(0.25, 0.9, r["dunes"]), np.maximum(r["soft"], step(0.1, 0.5, r["tail"]))), 0, 1)
    e = lerp(e, d, sand)
    inland = step(-2, 12, land_ + 5 * middle)
    beach = step(-8, 2, land_) * step(34, 16, land_ + 8 * middle)
    pic = lerp(pic, e, inland)
    pic = lerp(pic, lerp(c3("cbb088") * ones, c3("e2caa0"), 0.5 + middle), 0.8 * beach)
    pic = lerp(pic, c3("6c5a40"), 0.5 * step(0.35, 0.05, np.abs(h - 2.5 - 0.25 * small)) * some(9, 128, -0.2, 0.4) * (land_ > -14))
    # The pan: cracked clay with a rim of salt, stained with rust around the liner.
    pan = step(-4, 5, r["pan"]) * step(2.4, 1.6, h)
    crack = step(0.16, 0.03, np.abs(noise(x, z, 9, SEED + 140, 2))) + 0.6 * step(0.16, 0.03, np.abs(noise(x, z, 4.6, SEED + 141, 2)))
    clay = lerp(c3("a58a6c") * ones, c3("c6ac88"), 0.5 + 0.7 * middle)
    clay = lerp(clay, c3("735c48"), 0.45 * crack)
    pic = lerp(pic, clay, 0.9 * pan)
    pic = lerp(pic, c3("e6dcc8"), 0.55 * step(7, 0, np.abs(r["pan"] - 2 + 3 * small)) * some(20, 142, -0.2, 0.4) * (r["ridge"] < 0.2))
    rust = step(-22, -1, r["ship"] + 7 * middle) * step(0.5, -0.3, pattern - 0.3)
    pic = lerp(pic, lerp(c3("8a4a2c") * ones, c3("6a3a28"), 0.5 + pattern), 0.50 * rust)
    pic = lerp(pic, c3("4f5448"), 0.7 * step(-1, 5, r["runs"]) * step(1.4, 0.7, h))
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.4, 6.0, h)
    pic = lerp(pic, lerp(c3("b08f69") * ones, c3("cbae82"), some(24, 138, -0.3, 0.3)), 0.72 * some(42, 145, -0.3, 0.3) * yard)
    bare = step(0.62, 1.0, lean + 0.12 * fine) * step(1.6, 2.6, h) * (1 - step(0.1, 0.5, r["ramp"])) * (1 - sand) * (r["ship"] < -4)
    stone = lerp(c3("9c7b60") * ones, c3("c6a27c"), 0.5 + 0.8 * noise(x, z, 5, SEED + 143, 3))
    stone = lerp(stone, c3("7c5a46"), 0.45 * step(0.1, 0.5, np.sin(h * 4.2 + 2 * small)))
    pic = lerp(pic, stone, 0.95 * bare)
    way = step(5.0, 3.4, r["road"] + 0.8 * fine + 1.0 * small) * step(1.9, 2.7, h) * step(20, -4, r["base"])
    pic = lerp(pic, lerp(c3("a07c58") * ones, c3("bd9a70"), 0.5 + 0.5 * large), 0.72 * way)
    pic = lerp(pic, c3("7b5c40"), 0.40 * way * step(0.8, 0.2, np.abs(r["road"] - 1.7)))
    pic = lerp(pic, c3("ab8a62"), 0.55 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.05 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(bare=bare, way=way, yard=yard, beach=beach, inland=inland, wet=wet * step(4, -6, land_), flat=flat, sand=sand, pan=pan, gravel=gravel * inland, rust=rust)
    return np.clip(pic, 0, 0.94).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("mud", (share(r["cut"]) > 0.25) & (h < 0.7) | (share(r["runs"]) > 2) & (h < 0.9))
    is_("desert", (share(r["land"]) > 10) & (h > 2))
    is_("dune", (share(r["dunes"]) > 1.0) & (share(r["soft"]) < 0.4))
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1.5))
    is_("road", (share(more["way"]) > 0.45) & (h > 2) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("packed", (share(more["yard"]) > 0.5))
    is_("drift", (share(r["soft"]) > 0.5) & (share(r["ship"]) < -3))
    is_("wall", cells(r["built"], w, np.max) == 1)
    return h, kind


BETWEEN = [("Compass Vent", 0, 3, "flats"), ("Anchor Vent", 1, 2, "flats")]
MIDDLE = [("West Porthole Vent", (700, 690), "flats"), ("East Porthole Vent", (900, 670), "flats"), ("West Lamp Vent", (640, 560), "field"), ("East Lamp Vent", (962, 800), "field"), ("Mast Vent", (660, 300), "field"), ("Signal Vent", (930, 300), "field"), ("Rudder Vent", (670, 1060), "field"), ("Boiler Vent", (950, 1060), "field"),
          ("North Deep Vent", (70, 120), "sea"), ("South Deep Vent", (1530, 1240), "sea"), ("East Deep Vent", (1530, 120), "sea"), ("West Deep Vent", (70, 1240), "sea")]
MIDDLE = [(name, lay(place), ground) for name, place, ground in MIDDLE]
SEEN = [(470, 560), (1130, 560), (1140, 790), (470, 790)]           # where each start comes down to its bay
SEEN = [lay(p) for p in SEEN]
FREE = [lay(p) for p in ((720, 620), (890, 740), (330, 600), (1270, 760))]                          # salvage of nobody


def plan(w, r, h, kind):
    x, z, _ = LINER
    forts_ = [dict(name="The Broken Liner", great=True, middle=(x, z), reach=84, gates=[(x - 26, z), (x + 26, z)], breaches=[])]
    forts_ += [dict(name=name, great=False, middle=yard, reach=44, gates=[], breaches=[]) for _, _, _, _, name, yard in SHIPS]
    out = {"title": "Rust Coast", "about": "A desert full of ships. In a storm the dunes walk, and another way is open.", "wet": True, "first": 0,
           "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [],
           "forts": forts_,
           "lands": [["Soft sand", "Only soldiers get over it. In a storm one gate closes and another one opens."], ["Old ships", "Soldiers on deck take a quarter of the damage."], ["Flat bays", "Everybody drives there at low water. The sea covers all of it in seconds."], ["Dunes", "Slow. They hide units."]]}
    out["dunes"] = [{"place": [int(gx * 1000), int(gz * 1000)], "way": [round(1000 * math.cos(math.radians(t))), round(1000 * math.sin(math.radians(t)))], "half": half * 1000, "high": high} for (gx, gz, t, half), high in zip(GATES, (11500, 11000, 11000, 11500))]
    find = Finder(w, r, h, kind, out, STARTS)
    for gx, gz, turn, half in GATES:                                # a dune lies here now and then
        t = math.radians(turn)
        find.take([(gx + d * math.cos(t), gz + d * math.sin(t)) for d in range(-60, 61, 20)])
    find.vents("home", "Home", 9, 36, by=(SEEN, 0, 300))
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.80)
    find.vents("field", "Well", 26, 40, within=0.08)
    find.vents("flats", "Shore", 34, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((36, 42, 48), FREE, beside=find.even_flats())
    return find.finish(flats=False)


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.85 * np.maximum(more["flat"], 0.6 * step(1.3, 0.6, r["height"]) * step(4, -6, r["land"])))
    lay("wet", 0.55 * more["wet"])
    lay("desert", np.maximum(0.55 * more["inland"], more["sand"]))
    lay("gravel", 0.75 * more["gravel"])
    lay("mud", 0.55 * more["pan"])
    lay("soil", np.maximum(0.5 * more["yard"], 0.7 * more["way"]))
    lay("rock", more["bare"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    lean = slope(blur(h, 1.5))
    all_ = []
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    for name, px, pz, turn in ships():
        put(name, px, pz, 1.0, turn, 0.0)
    open_ = (lean < 0.4) & (r["road"] > 6) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["basin"] < 0.05) & (r["ship"] < -6) & (r["gate"] < -8) & (r["soft"] < 0.1)
    add("shrub", np.where(open_ & (h > 2.9) & (r["dunes"] < 0.8), 0.015 + 0.14 * step(0.15, 0.5, noise(x, z, 34, SEED + 303, 3)), 0), 120000, (0.22, 0.55), 0.05, power=1.5, gap=3)
    add("stone", np.where(open_ & (r["more"]["gravel"] > 0.5), 0.05, 0), 120000, (0.2, 0.7), 0.15, power=2)
    add("boulder", np.where((r["more"]["bare"] > 0.5) & (r["ramp"] < 0.02), 0.10, 0), 60000, (0.4, 1.1), 0.3, power=2, gap=5)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
