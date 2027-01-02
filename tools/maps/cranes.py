"""
Crane Harbour, an invented port in a cold grey-green sea. A canal cuts an isthmus in two, and in its middle lies the terminal, an island
of concrete. Sea in the north, sea in the south, two bases on each shore. North and south of the terminal lie the docks: mud at low
water, where tanks drive from shore to shore, and a harbour for ships at high water. The canal beside the terminal never falls dry, and
four cranes stand over it. Who holds a crane sends his tanks over the canal on its hooks, at every tide.

Between the bases stand the boxes, in rows and heaps: streets of steel in which nobody sees far. Low stacks carry soldiers.
"""
import math
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "cranes"
WIDE, HIGH = 1600, 1440
SEED = 8431
LOOK = {"sun": [-43, -52], "sun_colour": "ffe2bc", "sun_energy": 2.15, "sky_top": "5b88a6", "sky_horizon": "d3dad4", "exposure": 0.90, "saturation": 1.05, "water": [0.90, 1.06, 1.02]}

# ---- The plan of the port. It is turned a little against the map: u to the east, v to the south, from the middle of the terminal ----
TURN, HEART = math.radians(-6), (800, 720)
def port(u, v):
    return (HEART[0] + u * math.cos(TURN) - v * math.sin(TURN), HEART[1] + u * math.sin(TURN) + v * math.cos(TURN))
def plan_of(x, z):
    dx, dz = x - HEART[0], z - HEART[1]
    return dx * math.cos(TURN) + dz * math.sin(TURN), dz * math.cos(TURN) - dx * math.sin(TURN)
QUAY = 5.0                                  # m: how high the concrete lies, and the line of the cranes
ISLAND, SHORE, LONG = 122, 196, 196         # half the width of the terminal, where the quays of the shores begin, and half its length
CRANES = [("North-West Crane", -1, -112), ("North-East Crane", 1, -96), ("South-East Crane", 1, 118), ("South-West Crane", -1, 104)]      # which shore, and v

WEST_LAND = [(-900, 250), (-300, 244), (20, 258), (110, 232), (200, 214), (290, 222), (380, 206), (460, 216), (528, 256), (560, 318), (544, 380), (524, 430), (536, 480), (572, 516)]
WEST_END = [(600, 922), (566, 962), (520, 996), (538, 1052), (566, 1108), (548, 1172), (480, 1216), (396, 1232), (300, 1218), (210, 1236), (110, 1216), (10, 1230), (-300, 1212), (-900, 1220)]
EAST_LAND = [(2500, 232), (1900, 240), (1610, 222), (1500, 240), (1400, 216), (1290, 226), (1200, 210), (1120, 232), (1062, 282), (1048, 344), (1076, 404), (1060, 462), (1010, 500)]
EAST_END = [(1030, 906), (1068, 948), (1084, 1010), (1052, 1068), (1046, 1130), (1090, 1192), (1170, 1228), (1260, 1216), (1360, 1238), (1470, 1218), (1590, 1236), (1900, 1220), (2500, 1228)]
FAR = [[(640, 60), (700, 34), (764, 44), (744, 84), (672, 92)], [(846, 1380), (910, 1356), (968, 1372), (944, 1410), (870, 1414)], [(900, -210), (990, -236), (1060, -200), (980, -170)]]
STARTS = [
    dict(name="North-West", land=(318, 340), harbour=(322, 226), sea=(300, 110), front=(390, 372), channel=[(318, 170), (300, 110), (296, 20)], ramps=[[(394, 342), (452, 346), (516, 356)], [(312, 418), (322, 470), (330, 530)]], room=80),
    dict(name="North-East", land=(1276, 346), harbour=(1274, 232), sea=(1296, 112), front=(1206, 380), channel=[(1280, 174), (1298, 112), (1304, 20)], ramps=[[(1200, 352), (1142, 360), (1080, 364)], [(1284, 424), (1276, 476), (1266, 534)]], room=80),
    dict(name="South-East", land=(1290, 1098), harbour=(1286, 1212), sea=(1306, 1332), front=(1222, 1060), channel=[(1292, 1270), (1308, 1332), (1310, 1420)], ramps=[[(1214, 1094), (1158, 1088), (1096, 1082)], [(1284, 1020), (1276, 968), (1268, 910)]], room=80),
    dict(name="South-West", land=(310, 1104), harbour=(308, 1218), sea=(290, 1336), front=(382, 1068), channel=[(304, 1276), (288, 1336), (284, 1420)], ramps=[[(386, 1100), (444, 1094), (510, 1086)], [(316, 1026), (326, 974), (334, 914)]], room=80),
]
# Old docks that lie between the roads: mud at low water. A ship stands in one of them.
DOCKS = [[(56, 566), (226, 552), (236, 640), (66, 654)], [(70, 800), (240, 812), (230, 900), (60, 892)], [(1376, 548), (1540, 560), (1532, 648), (1366, 636)], [(1364, 806), (1536, 794), (1546, 880), (1372, 896)]]
DRY_DOCK = [(-216, 24, 140, 23), (216, -30, 132, 22)]          # cut into the shores from the canal: u of its mouth, v, how long, half its width. Only at low water it can be driven through
FORTS = [dict(name="Box Fort", style="box", great=True, floor=QUAY, corners=[port(-60, -58), port(58, -62), port(66, 50), port(0, 66), port(-64, 54)], gates=[(0, 0.5), (1, 0.52), (4, 0.5)], breaches=[(2, 0.5)], keep=(*port(2, 4), -TURN), skirt=6, inside=None),
         dict(name="Customs House", style="yard", kind="tower", great=False, floor=6.4, middle=(150, 726), size=43, gates=[(192, 728)], breaches=[(150, 690)], keep=None, inside=None, skirt=9),
         dict(name="Pilot House", style="yard", kind="tower", great=False, floor=6.4, middle=(1452, 720), size=43, gates=[(1410, 722)], breaches=[(1452, 756)], keep=None, inside=None, skirt=9)]
ROADS = [[(330, 530), (336, 600), (330, 726), (338, 850), (334, 914)], [(1266, 534), (1262, 610), (1270, 720), (1260, 840), (1268, 910)], [(192, 728), (260, 730), (330, 726), (420, 740), (560, 752)], [(1410, 722), (1340, 716), (1270, 720), (1190, 704), (1050, 690)],
         [(-500, 690), (0, 700), (40, 610), (150, 520), (330, 530)], [(0, 700), (36, 800), (40, 920), (150, 946), (334, 914)], [(2100, 760), (1600, 730), (1566, 640), (1560, 540), (1440, 516), (1266, 534)], [(1600, 730), (1570, 820), (1566, 910), (1450, 930), (1268, 910)],
         [(330, 530), (430, 516), (520, 512)], [(334, 914), (440, 930), (540, 946)], [(1266, 534), (1160, 520), (1062, 496)], [(1268, 910), (1170, 920), (1072, 930)]]
TOWN = [[(252, 616), (392, 610), (398, 690), (392, 840), (256, 846), (246, 730)], [(1206, 612), (1346, 606), (1352, 720), (1342, 836), (1210, 842), (1202, 730)]]
WOODS = [(90, 470, 50), (20, 360, 46), (180, 450, 26), (96, 980, 48), (30, 1080, 44), (1508, 460, 46), (1560, 350, 50), (1420, 452, 24), (1500, 980, 46), (1572, 1080, 44), (430, 440, 24), (1168, 444, 24), (420, 1010, 24), (1176, 1006, 24), (204, 1000, 24), (1410, 1000, 24)]
TANKS = [(1420, 930), (1452, 926), (1484, 934)]


def layout():
    """Where the boxes stand: model, x, z, turn, and how many layers. Each stack is 12 m long and 6 m wide; lanes between them are 14 m and more."""
    dice, out = np.random.default_rng(SEED + 5), []
    def stack(u, v, across, high):
        out.append((u, v, across, high))
    def block(u0, v0, rows, columns, empty=0.16, high=(2, 3, 3, 4)):
        """Rows of stacks end to end, two deep, with gaps."""
        for r in range(rows):
            for c in range(columns):
                if dice.random() < empty:
                    continue
                stack(u0 + 12.6 * c, v0 + 6.3 * r, False, int(dice.choice(high)))
    # The terminal: two blocks at each end, streets to the cranes between them.
    block(-88, -168, 2, 4), block(38, -172, 2, 4), block(-92, -138, 1, 3, 0.1), block(50, -140, 1, 3, 0.1)
    block(-88, 160, 2, 4), block(40, 164, 2, 4), block(-84, 136, 1, 3, 0.1), block(46, 138, 1, 3, 0.1)
    for v in (-30, -12, 20, 38):
        stack(-94, v, True, 2 if abs(v) < 25 else 3), stack(96, v - 4, True, 2 if abs(v) < 25 else 3)
    # The yards on the shores: long blocks beside the canal, with a street along the quay and one behind.
    for side in (-1, 1):
        for k, v in enumerate((-176, -148, -72, -48, 62, 86, 146, 172)):
            if side > 0:
                v = -v + 8
            inner = 226 + 6 * (k % 3)
            n = 9 if k % 2 == 0 else 8
            lane = 3 + k % 3
            for c in range(n):
                if c == lane or dice.random() < 0.10:
                    continue
                u = inner + 12.6 * c
                if abs(v - (104 if side < 0 else 118)) < 20 and c < 2 or abs(v + (112 if side < 0 else 96)) < 20 and c < 2:
                    continue
                stack(side * u, v, False, int(dice.choice((2, 2, 3, 3, 4))))
    return out


STACKS = layout()
CAN = {2: ("port-low-a", "port-low-b"), 3: ("port-mid-a", "port-mid-b"), 4: ("port-high-a", "port-high-b")}
SHEDS = [(-262, 20, 0, "port-shed"), (-262, -4, 0, "port-shed"), (-300, 8, 1, "port-shed"), (270, -34, 0, "port-shed"), (270, 2, 0, "port-shed"), (306, -16, 1, "port-shed")]


def box(x, z, px, pz, turn, wide, deep):
    dx, dz = x - px, z - pz
    return (np.abs(dx * math.cos(turn) - dz * math.sin(turn)) <= wide / 2) & (np.abs(dx * math.sin(turn) + dz * math.cos(turn)) <= deep / 2)


def standing():
    """All that stands in the port: model, x, z, turn, wide, deep, kind of ground under it. Nothing stands in a dock, on a road to a crane or in the sea."""
    dice = np.random.default_rng(SEED + 6)
    for u, v, across, high in STACKS:
        yield (str(dice.choice(CAN[high])), *port(u, v), -TURN + (math.pi / 2 if across else 0) + (math.pi if dice.random() < 0.5 else 0), 12, 6, "wall" if high == 2 else "block")
    for u, v, across, name in SHEDS:
        if not any(abs(u - s * 0) < 0 for s in (1,)):
            yield (name, *port(u, v), -TURN + (math.pi / 2 if across else 0), 24, 14, "block")
    for _, side, v in CRANES:
        for u in (side * (ISLAND - 5), side * (SHORE + 5)):
            for w_ in (-10.5, 10.5):
                yield ("", *port(u, v + w_), -TURN, 4, 3, "block")


def clear_of_dock(px, pz, wide):
    u, v = plan_of(px, pz)
    return all(not (abs(v - dv) < half + 10 and (u < mouth + 6 and u > mouth - long - 14 if mouth < 0 else u > mouth - 6 and u < mouth + long + 14)) for mouth, dv, long, half in DRY_DOCK)


STANDING = [s for s in standing() if not s[0] or clear_of_dock(s[1], s[2], s[4])]


def build():
    w, r = World(WIDE, HIGH), {}
    x, z = w.x, w.z
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    bx, bz = bend(w, SEED + 10, (150, 20), (58, 12), (22, 5), (8, 2))
    u, v = plan_of(x, z)
    west = [*WEST_LAND, *[port(-SHORE, q) for q in (-LONG - 4, LONG + 6)], *WEST_END, (-900, 700)]
    east = [*EAST_LAND, *[port(SHORE, q) for q in (-LONG - 8, LONG - 2)], *EAST_END, (2500, 700)]
    calm = step(36, 4, np.maximum(np.abs(np.abs(u) - SHORE) - 2, np.abs(v) - LONG))               # a quay is straight
    qx, qz = mix(bx, x, calm), mix(bz, z, calm)
    land_ = np.maximum(area(qx, qz, west, soft=False), area(qx, qz, east, soft=False))
    for line in FAR:
        land_ = np.maximum(land_, area(bx, bz, line))
    isle = np.minimum(ISLAND - np.abs(u), LONG - np.abs(v))                                         # metres inside the terminal
    corner = np.hypot(np.maximum(np.abs(u) - ISLAND + 24, 0), np.maximum(np.abs(v) - LONG + 24, 0))
    isle = np.where(corner > 0, 24 - corner, isle)
    away = -land_
    # ---- The sea. Outside it goes down fast; between the shores north and south of the terminal lies the plain of the docks ----
    north = np.interp(x, [420, 540, 680, 820, 960, 1070, 1180], [200, 232, 210, 196, 214, 226, 196]) + 22 * large + 12 * middle + 4 * small
    south = np.interp(x, [420, 540, 680, 820, 960, 1060, 1180], [1236, 1212, 1230, 1246, 1226, 1206, 1240]) + 22 * large + 12 * middle + 4 * small
    bay = np.minimum(np.minimum(z - north, south - z), np.minimum(x - 470, 1130 - x))
    outer = np.interp(away, [-12, 0, 10, 26, 60, 150, 320], [1.9, 0.5, -0.5, -1.8, -3.8, -6.6, -9]) + 0.3 * middle * step(8, 30, away) - 0.7 * large * step(40, 120, away)
    bars = noise(x, z, 66, SEED + 20, 4, stretch=1.9, turn=22)
    plain = 0.70 + 0.26 * bars + 0.16 * middle + 0.05 * small
    fall = np.interp(bay, [-150, -60, -16, 24], [-7.5, -3.6, -1.4, 0.0])
    height = mix(outer, plain, step(-6, 40, bay))
    height = np.where(bay < 40, np.minimum(np.maximum(height, outer), plain + fall), height)
    canal = np.minimum(np.minimum(np.abs(u) - ISLAND + 8, SHORE + 8 - np.abs(u)), LONG - 20 - np.abs(v) + 6 * middle + 3 * small)      # metres inside the deep water
    creek = creeks(w, (bay > 20) & (land_ < -6) & (isle < -6) & (canal < 2), (bay <= 20) & (land_ < 0) | (canal >= 2), SEED + 21, wild=1.7, size=30)
    cut = carve(creek, 900, 2.3, 0.9, power=0.36, most=7, soft=1.0) * step(4, -10, land_) * step(4, -8, isle)
    height = height - cut
    height = mix(height, np.minimum(height, -5.6 + 0.5 * middle), step(-16, 10, canal))
    # ---- The land ----
    rise = np.interp(land_, [0, 8, 18, 34, 70, 200], [0.5, 1.9, 3.2, 4.2, 4.7, 5.2]) + 0.24 * middle * step(6, 30, land_) + 0.35 * large * step(20, 60, land_)
    height = mix(height, rise, step(-3, 3, land_))
    yard = np.minimum(np.minimum(np.abs(u) - SHORE, 356 - np.abs(u) + 10 * middle), LONG + 2 - np.abs(v) + 2 * small)      # the concrete of the shores
    concrete = np.maximum(isle, yard)
    height = np.where(yard > -24, mix(height, QUAY, step(-24, 0, yard) * step(-1, 1, np.abs(u) - SHORE)), height)
    height = np.where(isle > -1.5, mix(height, QUAY, step(-1.5, 0.5, isle)), height)
    # Ways down to the mud at both ends of the terminal, and from the quays of the shores.
    slip = np.zeros(w.shape, np.float32)
    for su, sv, half, way in ((-20, -LONG, 24, -1), (26, LONG, 24, 1), (-262, -LONG, 21, -1), (-258, LONG, 21, 1), (262, -LONG, 21, -1), (266, LONG, 21, 1)):
        far = (v - sv) * way                                      # 0 at the edge, positive outwards
        on = step(half + 3, half, np.abs(u - su)) * step(-36, -34, far) * step(34, 22, far)
        slope_ = np.interp(far, [-34, 20], [QUAY, 0.9])
        height = np.where(on > 0, mix(height, slope_, on), height)
        slip = np.maximum(slip, on)
    dock = np.full(w.shape, -99, np.float32)
    dx_, dz_ = bend(w, SEED + 30, (40, 2.0), (12, 0.8))
    for line in DOCKS:
        dock = np.maximum(dock, area(dx_, dz_, line, soft=False))
    bed = 0.62 + 0.20 * middle + 0.05 * small
    quay = step(-10, -2, dock)
    height = mix(height, np.maximum(4.9, 0), quay * step(0.5, -1.5, dock) * step(8, 20, land_))
    ramp_ = np.zeros(w.shape, np.float32)
    for line in DOCKS:                                              # one broken corner of each is a way down
        cx, cz = np.mean(line, 0)
        px, pz = (line[1] if cx < 800 and cz < 720 else line[2] if cx < 800 and cz > 720 else line[3] if cz < 720 else line[0])
        px, pz = px + np.sign(cx - px) * 30, (line[0][1] + line[1][1]) / 2 if cz > 720 and cx < 800 else pz
        edge_x = max(p[0] for p in line) if cx < 800 else min(p[0] for p in line)
        out_ = (x - edge_x) * (1 if cx < 800 else -1)
        on = step(21, 17, np.abs(z - cz)) * step(-34, -30, out_) * step(16, 10, out_)
        ramp_ = np.maximum(ramp_, on)
        height = np.where(dock > 0, mix(height, bed, step(-0.3, 0.9, dock) * (1 - 0)), height)
        height = mix(height, np.interp(out_, [-30, 10], [0.7, 4.9]), on)
    dry = np.full(w.shape, -99, np.float32)
    for mouth, dv, long, half in DRY_DOCK:
        inward = (mouth - u) if mouth < 0 else (u - mouth)          # from the canal into the land
        d = np.minimum(np.minimum(half - np.abs(v - dv), long - inward), inward + 26)
        dry = np.maximum(dry, d)
        up = np.interp(inward, [-26, -12, 84, long], [-3.0, 0.5, 0.8, QUAY])
        height = np.where(d > -0.5, mix(height, np.minimum(up, height), step(-0.5, 0.6, d)), height)
    # Low banks with grass beyond the port, so that it is no plain.
    hill = np.maximum(0, noise(x, z, 90, SEED + 41, 3) - 0.05) * 5.2 * step(20, 60, land_) * step(-30, -80, concrete) * step(-14, -40, dock)
    road = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, SEED + 200, (80, 5), (24, 1.4))
    for line in ROADS:
        road = np.minimum(road, near_line(jx, jz, curve(line))[0])
    town = np.full(w.shape, -99, np.float32)
    tx, tz = bend(w, SEED + 50, (44, 8), (16, 3), (6, 1))
    for line in TOWN:
        town = np.maximum(town, area(tx, tz, line))
    hill = hill * step(-6, -40, town) * step(6, 26, road)
    height = height + hill
    height = np.where(town > -10, mix(height, 5.1 + 0.10 * middle, step(-12, 3, town) * step(-4, -12, dock)), height)
    height, home = homes(w, height.astype(np.float32), STARTS, SEED + 100)
    r.update(home)
    even, on = blur(height, 7), step(7, 4, road) * (land_ > 8) * (dock < -8) * (concrete < -2)
    height = mix(height, np.maximum(even, 3.6), on * (1 - r["ramp"]) * (1 - r["top"]))
    r["built"], r["way"], r["level"], r["court"], r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height.astype(np.float32), f)
        height = out["height"]
        for k in ("built", "way", "level"):
            r[k] = np.maximum(r[k], out[k])
        r["court"] |= out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    # The ends of the cranes lie exactly as high as their line.
    for _, side, cv in CRANES:
        for cu in (side * (ISLAND - 17), side * (SHORE + 17)):
            height = mix(height, QUAY, step(21, 18, np.maximum(np.abs(u - cu) + 2, np.abs(v - cv))) * (np.abs(u) < ISLAND if abs(cu) < ISLAND else np.abs(u) > SHORE))
    wood = np.full(w.shape, -99, np.float32)
    kx, kz = bend(w, SEED + 206, (50, 12), (18, 5))
    for px, pz, radius in WOODS:
        wood = np.maximum(wood, radius - np.hypot((kx - px) * 0.9, (kz - pz) * 1.12))
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    wood = np.where((land_ > 18) & (road > 9) & (r["ramp"] < 0.02) & (r["base"] < -10) & (town < -6) & (r["level"] < 0.02) & (concrete < -14) & (dock < -12), wood, -99)
    r.update(height=np.minimum(height, 25).astype(np.float32), land=land_, large=large, middle=middle, small=small, bay=bay, cut=cut, bars=bars, u=u, v=v, isle=isle, yard=yard, concrete=concrete, canal=canal, dock=dock, dry=dry, slip=np.maximum(slip, ramp_), hill=hill, road=road, town=town, wood=wood, near=near)
    r["houses"] = settle(w, r)
    return w, r


HOUSES = {"house-a": (10, 10), "house-b": (14, 10), "house-c": (12, 12), "apartments": (16, 12), "water-tower": (8, 8)}


def settle(w, r):
    dice, taken, out = np.random.default_rng(SEED + 7), [], []
    def put(name, hx, hz, turned=False, gap=3.6):
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        hx, hz = 2 * round((hx - a / 2) / 2) + a / 2, 2 * round((hz - b / 2) / 2) + b / 2
        if any(abs(hx - q[0]) < (a + q[2]) / 2 + gap and abs(hz - q[1]) < (b + q[3]) / 2 + gap for q in taken):
            return
        corners = [(hx + i * (a / 2 + 1), hz + j * (b / 2 + 1)) for i in (-1, 1) for j in (-1, 1)]
        if any(pick(r["town"], [cx], [cz])[0] < 1 or pick(r["road"], [cx], [cz])[0] < 8 or pick(r["dock"], [cx], [cz])[0] > -13 or pick(r["concrete"], [cx], [cz])[0] > -5 for cx, cz in corners):
            return
        taken.append((hx, hz, a, b)), out.append((name, hx, hz, turned))
    put("water-tower", 276, 800), put("water-tower", 1330, 640)
    for x0, x1 in ((256, 396), (1208, 1348)):
        for hz in (632, 660, 690, 758, 790, 820, 646, 676, 772, 806):
            for hx in range(x0, x1, 5):
                if dice.random() < 0.5:
                    put(dice.choice(["house-a", "house-b", "house-c", "apartments"], p=[.30, .26, .24, .20]), hx + dice.uniform(-2, 2), hz + dice.uniform(-2, 2), dice.random() < 0.4, dice.choice([3.6, 3.6, 9]))
    return out


def paint(w, r):
    x, z, h, u, v = w.x, w.z, r["height"], r["u"], r["v"]
    large, middle, small, land_ = r["large"], r["middle"], r["small"], r["land"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    ones = np.ones((*h.shape, 1), np.float32)
    lean = slope(blur(h, 0.9))
    pattern = noise(x, z, 6, SEED + 123, 4, rough=0.65)
    # The mud of the docks: silver where it is wet, brown and ribbed on the bars, green with weed in the hollows.
    pic = lerp(c3("545f54") * ones, c3("a39a80"), step(-3.2, 0.3, h + 0.4 * middle))
    wet = step(1.0, 0.35, h + 0.12 * small)
    pic = lerp(pic, c3("6f6a58"), 0.75 * wet * step(-0.8, 0.0, h))
    pic = lerp(pic, c3("bcae8c"), 0.75 * step(0.78, 1.12, h + 0.2 * r["bars"]) * step(2.4, 1.5, h))
    pic = pic * (1 + 0.05 * np.sin((x * 0.5 + z * 0.87 + 6 * middle + 2 * small) * 2 * np.pi / 3.2) * step(-0.2, 0.4, h) * step(1.9, 1.4, h))[..., None]
    weed = some(30, 124, 0.06, 0.38) * step(1.0, 0.4, h) * step(-3.5, -0.6, h)
    pic = lerp(pic, lerp(c3("46532c") * ones, c3("6a7038"), 0.5 + pattern), 0.66 * weed)
    pic = lerp(pic, c3("4c4636"), 0.72 * step(0.15, 0.7, r["cut"]))
    oil = some(26, 125, 0.30, 0.5) * (h < 1.6) * (h > -1)
    pic = lerp(pic, c3("3b3a38"), 0.28 * oil)
    # The shore outside: shingle and pale sand.
    beach = step(-8, 2, land_) * step(30, 18, land_ + 8 * middle)
    pic = lerp(pic, lerp(c3("b3a684") * ones, c3("cfc3a0"), 0.5 + middle), beach)
    pic = lerp(pic, c3("5b5a3c"), 0.55 * step(0.35, 0.05, np.abs(h - 2.5 - 0.25 * small)) * some(9, 128, -0.2, 0.4) * (land_ > -14))
    # The land: grass that the wind has combed, heather on the banks, sand that shows through.
    inland = step(16, 30, land_ + 8 * middle)
    e = lerp(c3("6e7b43") * ones, c3("93994f"), step(-0.5, 0.7, middle + 0.4 * small))
    e = lerp(e, c3("a79a62"), 0.60 * some(34, 129, 0.05, 0.45))
    e = lerp(e, c3("566a38"), 0.65 * some(24, 130, 0.10, 0.5))
    e = lerp(e, c3("7d5a6e"), 0.50 * step(0.5, 1.6, r["hill"] + 0.5 * small) * some(18, 131, -0.1, 0.4))
    e = lerp(e, c3("c2b184"), 0.60 * step(1.8, 3.0, r["hill"] + 0.8 * small))
    pic = lerp(pic, e, inland)
    pic = lerp(pic, lerp(c3("3c4a26") * ones, c3("57602f"), 0.5 + pattern), 0.85 * step(-3, 4, r["wood"]))
    # Concrete: slabs of 9 m with tar in the joints, darker lanes, old oil, paint.
    steel = np.maximum(r["concrete"], np.where((r["dock"] > -9) & (r["dock"] < 0) & (land_ > 16), 1, -9))
    slab_u, slab_v = np.mod(u, 9.0), np.mod(v, 9.0)
    joint = np.maximum(step(0.30, 0.10, np.minimum(slab_u, 9 - slab_u)), step(0.30, 0.10, np.minimum(slab_v, 9 - slab_v)))
    tone = np.sin(np.floor(u / 9) * 12.9 + np.floor(v / 9) * 78.2)
    c = lerp(c3("8d8d86") * ones, c3("aaa89c"), 0.5 + 0.34 * tone + 0.5 * pattern)
    c = lerp(c, c3("7a7468"), 0.5 * some(40, 132, 0.0, 0.5))
    c = lerp(c, c3("4b4b49"), 0.45 * some(7, 133, 0.30, 0.52) * some(30, 134, -0.1, 0.3))
    c = lerp(c, c3("8d5f3e"), 0.40 * some(12, 135, 0.34, 0.6))
    c = lerp(c, c3("55554e"), 0.65 * joint)
    c = lerp(c, c3("7d8450"), 0.55 * joint * some(22, 136, 0.0, 0.4))
    lanes = np.zeros(h.shape, np.float32)
    for lu, half in ((-210, 8), (210, 8), (-108, 8), (108, 8)):
        lanes = np.maximum(lanes, step(half + 0.6, half, np.abs(u - lu)))
    for _, side, cv in CRANES:
        lanes = np.maximum(lanes, step(9.6, 9, np.abs(v - cv)) * ((u * side > SHORE) & (u * side < 352) | (np.abs(u) < ISLAND) & (u * side > 62)))
    c = lerp(c, lerp(c3("5c5e5e") * ones, c3("6e6f6c"), 0.5 + pattern), 0.80 * lanes)
    dash = (np.mod(v, 9) < 5) & (np.abs(np.abs(np.abs(u) - 210)) < 0.28) | (np.mod(v, 9) < 5) & (np.abs(np.abs(u) - 108) < 0.28)
    c = lerp(c, c3("d8cfa4"), 0.8 * dash * step(-0.35, 0.1, pattern + 0.2))
    edge = np.minimum(np.abs(np.abs(u) - SHORE - 1.4), np.abs(np.abs(u) - ISLAND + 1.4))
    c = lerp(c, np.where((np.mod(v, 4) < 2)[..., None], c3("d8a823"), c3("2e2e2c")), 0.85 * step(0.75, 0.55, edge) * (np.abs(v) < LONG))      # the stripes at the edge
    for _, side, cv in CRANES:                                      # the field under each crane: yellow lines and a cross of hatching
        for cu in (side * (ISLAND - 15), side * (SHORE + 15)):
            du, dv = np.abs(u - cu), np.abs(v - cv)
            inside = (du < 11) & (dv < 9)
            rim_ = inside & ((du > 10.2) | (dv > 8.2))
            c = lerp(c, c3("6b5a2a"), 0.30 * inside)
            c = lerp(c, c3("e0ab1e"), 0.92 * (rim_ | inside & (np.mod(u + v, 5.2) < 0.9)) * step(-0.5, -0.1, pattern))
    for bu, bv, across, _ in STACKS:                                # the fields of the boxes
        a, b = (3.6, 6.6) if across else (6.6, 3.6)
        du, dv = np.abs(u - bu), np.abs(v - bv)
        near_ = (du < a) & (dv < b)
        c = np.where(near_[..., None], lerp(c, c3("c9c4b2"), 0.5 * ((du > a - 0.35) | (dv > b - 0.35))), c)
    pic = lerp(pic, c, step(-0.4, 0.4, steel))
    bed = step(-0.5, 1.5, np.maximum(r["dock"], r["dry"])) * step(4.2, 3.2, h)
    d = lerp(c3("6b6552") * ones, c3("8f866a"), 0.5 + 0.6 * middle + 0.4 * small)
    d = lerp(d, c3("4a5430"), 0.6 * some(16, 137, 0.05, 0.45))
    pic = lerp(pic, d, 0.9 * bed)
    rails = r["dry"] > 3
    pic = lerp(pic, c3("4e4a42"), 0.6 * rails * step(0.5, 0.3, np.abs(np.mod(v, 4.0) - 2)) * step(4.0, 3.0, h))
    # Walls of the quays.
    wall = step(0.8, 1.6, lean) * step(0.2, 1.0, h)
    stone = lerp(c3("7f7c72") * ones, c3("9a968a"), 0.5 + pattern)
    stone = lerp(stone, c3("3f4630"), 0.85 * step(3.4, 2.4, h + 0.4 * small))
    pic = lerp(pic, stone, 0.95 * wall * (np.maximum(np.maximum(r["concrete"], r["dock"]), r["dry"]) > -4))
    bare = step(0.55, 1.0, lean + 0.15 * fine) * step(1.6, 2.6, h) * (1 - step(0.1, 0.5, r["ramp"])) * (1 - wall)
    pic = lerp(pic, lerp(c3("7e7660") * ones, c3("a09678"), 0.5 + 0.8 * noise(x, z, 5, SEED + 143, 3)), 0.85 * bare * (r["concrete"] < -6))
    slip = r["slip"]
    pic = lerp(pic, lerp(c3("7c7a70") * ones, c3("959184"), 0.5 + pattern), 0.9 * slip)
    pic = lerp(pic, c3("4a5232"), 0.7 * slip * step(3.0, 1.6, h))
    pic = pic * (1 - 0.14 * slip * (np.mod(v, 2.4) < 0.5))[..., None]
    # Bases, town, ways.
    ground_ = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.4, 6.0, h)
    pic = lerp(pic, lerp(c3("85806e") * ones, c3("a19b85"), some(24, 138, -0.3, 0.3)), 0.78 * some(42, 145, -0.35, 0.25) * ground_)
    people = step(-5, 2, r["town"]) * (r["concrete"] < 0)
    pic = lerp(pic, lerp(c3("7d7a6c") * ones, c3("98937f"), step(-0.5, 0.6, middle + 0.6 * small)), 0.9 * people)
    pic = lerp(pic, c3("66773c"), 0.7 * people * some(13, 146, 0.12, 0.35))
    paved = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"]) * (r["concrete"] < 0)
    pic = lerp(pic, lerp(c3("827c70") * ones, c3("9d978a"), some(9, 141, -0.4, 0.4)), 0.85 * paved * step(1.0, 0.6, lean))
    way = np.maximum(step(5.2, 4.2, r["road"] + 0.4 * fine) * step(1.9, 2.7, h) * step(20, -4, r["base"]), r["way"] * step(0.8, 1.4, h) * (r["concrete"] < 0)) * (r["concrete"] < 1)
    pic = lerp(pic, lerp(c3("5e5f5c") * ones, c3("737370"), 0.5 + pattern), 0.92 * way)
    pic = lerp(pic, c3("d6d0b4"), 0.7 * way * step(0.30, 0.15, r["road"]) * (np.mod(x * 0.7 + z, 9) < 4.5))
    pic = lerp(pic, c3("8f8666"), 0.6 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.05 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(bare=np.maximum(bare, wall), way=way, yard=ground_, paved=paved, slab=step(-0.4, 0.4, steel) * (1 - wall), beach=beach, inland=inland, people=people, wet=wet, weed=weed, slip=slip, bed=bed)
    return np.clip(pic, 0, 0.94).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    # A quay is a wall: no cell lies half way down it.
    u, v = share(r["u"]), share(r["v"])
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("mud", (share(r["cut"]) > 0.3) & (h < 0.6) | (share(more["bed"]) > 0.5) & (h < 1.4) | (share(r["bay"]) > 30) & (h < 0.62) & (share(r["land"]) < -4))
    is_("plain", (share(r["land"]) > 20) & (h > 2))
    is_("grass", (share(more["inland"]) > 0.5) & (h > 2.4))
    is_("gravel", (share(more["beach"]) > 0.6) & (h > 1.2))
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1.5))
    is_("packed", (share(more["slab"]) > 0.5) | (share(more["yard"]) > 0.5) | (share(r["court"].astype(np.float32)) > 0.5) | (share(more["people"]) > 0.6))
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97) | (share(more["slip"]) > 0.5) | (np.abs(np.abs(u) - 210) < 8) & (share(r["yard"]) > 1) | (np.abs(np.abs(u) - 108) < 8) & (share(r["isle"]) > 1))
    is_("forest", share(r["wood"]) > 0)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, hx, hz, turned in r["houses"]:
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        kind[int(round(hz - b / 2)) // 2:int(round(hz + b / 2)) // 2, int(round(hx - a / 2)) // 2:int(round(hx + a / 2)) // 2] = KINDS.index("block" if name == "water-tower" else "house")
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1.0
    for name, px, pz, turn, wide, deep, what in STANDING:
        is_(what, box(cx, cz, px, pz, turn, wide, deep))
    for px, pz in TANKS:
        is_("block", np.hypot(cx - px, cz - pz) < 9.5)
    return h, kind


BETWEEN = [("West Yard Vent", 3, 0, "field"), ("East Yard Vent", 1, 2, "field"), ("North Dock Vent", 0, 1, "flats"), ("South Dock Vent", 2, 3, "flats")]
MIDDLE = [("Box Fort Vent", port(-34, 26), "yard"), ("North End Vent", port(6, -130), "field"), ("South End Vent", port(-2, 124), "field"), ("Customs Vent", (150, 726), "yard"), ("Pilot Vent", (1452, 720), "yard"), ("Old Dock Vent", (150, 604), "flats"), ("Ship Dock Vent", (1456, 844), "flats"), ("Gate Vent", (150, 850), "flats"), ("Tar Vent", (1454, 600), "flats"),
          ("North Sea Vent", (800, 90), "sea"), ("South Sea Vent", (800, 1350), "sea"), ("West Canal Vent", port(-158, 0), "sea"), ("East Canal Vent", port(158, 6), "sea")]
BAY = [(640, 340), (960, 346), (964, 1086), (640, 1090)]


def plan(w, r, h, kind):
    out = {"title": "Crane Harbour", "about": "A canal parts two shores. Take a crane, and it lifts your tanks over the water.", "wet": True,
           "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [],
           "bridges": [{"name": name, "from": port(side * (SHORE + 3), cv), "to": port(side * (ISLAND - 3), cv), "wide": 12, "deck": QUAY, "crane": True, "stand": port(side * (SHORE + 24), cv + (16 if cv < 0 else -16))} for name, side, cv in CRANES],
           "forts": [{k: q for k, q in f.items() if k != "breaches"} | {"breaches": f["breaches"]} for f in r["forts"]],
           "lands": [["The cranes", "Soldiers take them. They lift the tanks of their side over the canal."], ["The docks", "Mud at low water, and everybody crosses. Ships come at high water."], ["Boxes", "Nobody sees through them. Soldiers climb the low stacks."], ["The canal", "It never falls dry. Ships pass below the cranes."], ["Workers' town", "Soldiers go into the houses."]]}
    find = Finder(w, r, h, kind, out, STARTS)
    find.vents("home", "Home", 9, 36, by=(BAY, 0, 400))
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.80)
    find.vents("field", "Yard", 24, 40, within=0.10)
    find.vents("flats", "Dock", 40, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((38, 44, 50), ((800, 300), (790, 1130), (740, 420), (860, 1010)), beside=find.even_flats())
    return find.finish(flats=False)


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.7 * step(1.3, 0.6, r["height"]) * step(4, -6, r["land"]))
    lay("mud", np.maximum(0.7 * more["wet"] * step(4, -6, r["land"]), more["bed"]))
    lay("gravel", 0.7 * more["beach"])
    lay("meadow", 0.95 * more["inland"])
    lay("soil", np.maximum(0.6 * more["yard"], 0.6 * more["people"]))
    lay("rock", more["bare"])
    lay("paving", np.maximum(np.maximum(0.95 * more["slab"], 0.8 * more["paved"]), np.maximum(0.9 * more["way"], 0.9 * more["slip"])))
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    lean = slope(blur(h, 1.5))
    free = np.ones(w.shape, bool)
    for name, hx, hz, _ in r["houses"]:
        free[(np.abs(x - hx) < 9) & (np.abs(z - hz) < 9)] = False
    open_ = (lean < 0.45) & (r["road"] > 7) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["basin"] < 0.05) & (r["concrete"] < -3) & (r["dock"] < -11) & (r["slip"] < 0.05) & free
    all_ = [*r["fort_things"]]
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    for name, hx, hz, turned in r["houses"]:
        put(name, hx, hz, 1.0, (math.pi / 2 if turned else 0) + (math.pi * dice.integers(2) if name.startswith("house") else 0), 0.0)
    for name, px, pz, turn, *_ in STANDING:
        if name:
            put(name, px, pz, 1.0, turn, 0.0)
    for px, pz in TANKS:
        put("port-tank", px, pz, 1.0, dice.uniform(0, 6), 0.1)
    add("pine", np.where((r["wood"] > 0) & (r["land"] > 10), 0.9, 0), 130000, (0.7, 1.15), 0.1, gap=5.2)
    add("jungle", np.where(open_ & (r["land"] > 24) & (r["town"] < -4), 0.012 + 0.10 * step(0.25, 0.6, noise(x, z, 44, SEED + 302, 3)), 0) + np.where((r["town"] > 2) & open_, 0.10, 0), 60000, (0.45, 0.8), 0.1, gap=8)
    add("shrub", np.where(open_ & (h > 2.9) & (r["town"] < 0), 0.05 + 0.35 * step(0.1, 0.5, noise(x, z, 30, SEED + 303, 3)), 0), 150000, (0.25, 0.65), 0.05, power=1.4, gap=2.6)
    add("reeds", np.where((lean < 0.5) & (h > 1.9) & (h < 3.1) & (r["land"] > -4) & (r["basin"] < 0.05) & (r["ramp"] < 0.05) & (r["slip"] < 0.05) & (r["concrete"] < -10), 0.55 * step(0.0, 0.4, noise(x, z, 50, SEED + 304, 3)), 0), 160000, (0.6, 1.1), 0.1, gap=1.6)
    add("stone", np.where((r["land"] > -12) & (r["land"] < 8) & (r["basin"] < 0.05) & (r["slip"] < 0.05) & (np.abs(r["v"]) > LONG + 6), 0.22, 0), 120000, (0.25, 0.9), 0.15, power=2)
    add("boulder", np.where((r["land"] > -7) & (r["land"] < 3) & (r["ramp"] < 0.05) & (r["basin"] < 0.05) & (r["slip"] < 0.05) & (np.abs(r["v"]) > LONG + 10), 0.05, 0), 60000, (0.4, 1.0), 0.3, power=2, gap=5)
    for px, pz, turn in ((690, 300, 0.4), (910, 280, 2.2), (620, 400, 1.2), (1000, 420, 0.2), (700, 1100, 1.0), (930, 1120, 2.6), (620, 1020, 0.2), (1010, 1010, 1.4), (500, 120, 0.7), (1090, 130, 2.0), (520, 1330, 1.8), (1080, 1320, 0.5), (150, 600, 1.5), (1460, 610, 1.6), (150, 860, 1.4)):
        put("trawler", px, pz, dice.uniform(0.9, 1.15), turn, 0.0)
    for s in range(70):                                            # what lies about on the quays
        side = dice.choice([-1, 1])
        ru, rv = (side * dice.uniform(SHORE + 24, 350), dice.uniform(-LONG + 6, LONG - 6)) if s % 3 else (dice.uniform(-112, 112), dice.choice([-1, 1]) * dice.uniform(70, LONG - 4))
        if any(abs(rv - cv) < 15 for _, _, cv in CRANES) or any(abs(ru - q[0]) < 11 and abs(rv - q[1]) < 9 for q in STACKS) or abs(abs(ru) - 210) < 9 or abs(abs(ru) - 108) < 9 or not clear_of_dock(*port(ru, rv), 4):
            continue
        put(str(dice.choice(["crates", "drums", "crates", "fort-stores"], p=[.4, .35, .15, .1])), *port(ru, rv), dice.uniform(0.7, 1.0), dice.uniform(0, 6), 0.05)
    put("port-ship", *port(-216 - 62, 24), 1.0, -TURN + math.pi / 2, 0.2) if False else None
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
