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

WEST_LAND = [(-900, 262), (-300, 250), (-60, 226), (40, 176), (104, 152), (168, 168), (212, 206), (288, 224), (376, 202), (440, 176), (500, 196), (540, 250), (566, 318), (540, 376), (518, 432), (536, 480), (572, 516)]
WEST_END = [(600, 922), (560, 958), (508, 992), (530, 1052), (560, 1104), (530, 1158), (462, 1196), (396, 1224), (300, 1214), (232, 1204), (168, 1160), (96, 1152), (30, 1196), (-60, 1236), (-300, 1224), (-900, 1232)]
EAST_LAND = [(2500, 212), (1900, 226), (1680, 214), (1590, 236), (1500, 282), (1424, 276), (1370, 232), (1290, 222), (1200, 216), (1128, 240), (1070, 286), (1040, 344), (1072, 404), (1060, 462), (1010, 500)]
EAST_END = [(1030, 906), (1076, 950), (1096, 1012), (1054, 1066), (1040, 1124), (1080, 1184), (1168, 1222), (1260, 1212), (1352, 1244), (1420, 1292), (1490, 1304), (1548, 1268), (1620, 1222), (1900, 1206), (2500, 1214)]
MOLES = [[(548, 300), (592, 262), (652, 240), (700, 236)], [(1060, 292), (1016, 258), (968, 250)], [(548, 1118), (598, 1160), (640, 1172)], [(1046, 1122), (1002, 1172), (940, 1198), (886, 1196)]]      # of stone, 13 m wide: the harbour lies behind them
FAIRWAYS = [[(-500, 60), (100, 44), (296, 46), (520, 92), (700, 138), (820, 120), (980, 132), (1130, 84), (1304, 40), (1600, 70), (2100, 50)], [(-500, 1396), (100, 1376), (286, 1392), (470, 1340), (660, 1290), (820, 1304), (960, 1286), (1120, 1340), (1308, 1396), (1600, 1380), (2100, 1400)]]      # where ships always find water
RAILS = [[port(-372, v) for v in (-180, -90, 0, 90, 168)] + [(400, 962), (330, 968), (190, 984), (60, 990), (-400, 1006)], [port(372, v) for v in (180, 90, 0, -90, -168)] + [(1206, 474), (1290, 478), (1420, 486), (1560, 470), (2100, 452)]]
SHIPS = [(752, 336, 0.42, -0.35), (*port(-185, -42), None, -2.5), (*port(185, 52), None, -2.5)]      # x, z, turn, and where the keel lies. One lies on the mud of the north dock since the last storm
FAR = [[(560, 10), (640, -20), (724, 4), (736, 50), (680, 76), (596, 60)], [(846, 1400), (930, 1366), (1010, 1380), (1016, 1440), (930, 1470), (850, 1450)], [(900, -210), (990, -236), (1060, -200), (980, -170)]]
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
HAMLETS = [(140, 300, 42), (1492, 372, 40), (120, 1096, 40), (1452, 1180, 44)]
TOWN = [[(252, 616), (392, 610), (398, 690), (392, 840), (256, 846), (246, 730)], [(1206, 612), (1346, 606), (1352, 720), (1342, 836), (1210, 842), (1202, 730)]]
WOODS = [(70, 440, 54), (16, 330, 46), (196, 452, 28), (44, 1060, 40), (216, 1040, 30), (1560, 300, 44), (1586, 410, 36), (1410, 430, 30), (1566, 1120, 50), (1410, 1120, 26), (436, 452, 24), (1160, 444, 26), (424, 1022, 24), (1184, 1000, 28), (20, 700, 26), (1580, 700, 26), (236, 250, 20), (1560, 1230, 34)]
OIL = [(1386, 944), (1540, 952), (1544, 1052), (1392, 1046)]                        # the terminal for oil in the south-east, and the yard where ships are broken up in the south-west
TANKS = [(1408 + 28 * c + 3 * (k % 2), 966 + 30 * k + c) for k in range(3) for c in range(5) if (k, c) not in ((1, 2), (2, 3), (2, 4))]
WRECKERS = [(64, 916), (216, 918), (214, 956), (150, 974), (60, 972)]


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
    for v in (-44, -30, -12, 8, 22, 38):
        stack(-93, v, True, 2 if abs(v) < 25 else 3), stack(93, v - 3, True, 2 if abs(v) < 25 else 3)
    block(-88, -94, 1, 3, 0.1), block(52, -79, 1, 3, 0.1), block(-88, 84, 1, 3, 0.1), block(50, 88, 1, 3, 0.1)
    # The yards on the shores: blocks of eight stacks, streets of 14 m between them, a wide one along the quay and one behind.
    for side in (-1, 1):
        crane = [v for _, c, v in CRANES if c == side]
        mouth = next(d for d in DRY_DOCK if (d[0] < 0) == (side < 0))
        rows = [v for v in np.arange(-188, 190, 1.0)]
        v = -187.0
        while v < 184:
            low, high = v - 3.2, v + 9.5                        # two deep
            if any(low < c + 13 and high > c - 13 for c in crane) or low < mouth[1] + mouth[3] + 9 and high > mouth[1] - mouth[3] - 9:
                v += 1.0
                continue
            for group, first in enumerate((232, 300)):
                tall = int(dice.choice((2, 3, 3, 4)))
                for c in range(4):
                    for d in range(2):
                        if dice.random() < 0.13:
                            continue
                        stack(side * (first + 12.6 * c), v + 6.3 * d, False, int(np.clip(tall + dice.integers(-1, 2), 2, 4)))
            v += 27.0
    return out


STACKS = layout()
CAN = {2: ("port-low-a", "port-low-b"), 3: ("port-mid-a", "port-mid-b"), 4: ("port-high-a", "port-high-b")}
SHEDS = []


def box(x, z, px, pz, turn, wide, deep):
    dx, dz = x - px, z - pz
    return (np.abs(dx * math.cos(turn) - dz * math.sin(turn)) <= wide / 2) & (np.abs(dx * math.sin(turn) + dz * math.cos(turn)) <= deep / 2)


def wagons():
    """Two trains that wait behind the yards: where each wagon stands."""
    for line, start, n in ((RAILS[0], 30, 7), (RAILS[1], 120, 6), (RAILS[0], 250, 5)):
        c = np.array(curve(line, 1.0))[:, :2]
        at = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(c, axis=0).T))])
        for k in range(n):
            s = start + 14.8 * k
            (ax, az), (bx, bz) = [(np.interp(q, at, c[:, 0]), np.interp(q, at, c[:, 1])) for q in (s - 5, s + 5)]
            yield (ax + bx) / 2, (az + bz) / 2, math.atan2(-(bz - az), bx - ax)


WORKS = [(96, 944, 0.15, "yard-hull", 15, 40), (128, 940, 0.22, "yard-hull", 15, 40), (176, 938, -0.05, "yard-shed", 24, 14), (150, 952, 0.6, "yard-crane", 7, 7), (1510, 1034, 0.0, "port-shed", 24, 14),
         *[(1414 + 12 * k, 952.0, 0.0, "port-pipes", 12, 4) for k in range(8)]]
LORRIES = [(-364, -60, 0.05), (-364, -38, -0.03), (-358, 70, 0.02), (364, 36, 3.1), (364, 58, 3.2), (-70, -96, 1.5), (74, 92, 1.7), (-212, -150, 0.03), (212, 150, 3.1)]


def standing():
    """All that stands in the port: model, x, z, turn, wide, deep, kind of ground under it. Nothing stands in a dock, on a road to a crane or in the sea."""
    dice = np.random.default_rng(SEED + 6)
    for u, v, across, high in STACKS:
        yield (str(dice.choice(CAN[high])), *port(u, v), -TURN + (math.pi / 2 if across else 0) + (math.pi if dice.random() < 0.5 else 0), 12, 6, "wall" if high == 2 else "block")
    for u, v, across, name in SHEDS:
        if not any(abs(u - s * 0) < 0 for s in (1,)):
            yield (name, *port(u, v), -TURN + (math.pi / 2 if across else 0), 24, 14, "block")
    for n, (px, pz, turn, _) in enumerate(SHIPS):
        yield ("port-ship", px, pz, turn if turn is not None else -TURN + math.pi / 2 * (1 if n == 1 else -1), 90, 14, "block")
    for px, pz, turn in wagons():
        yield ("port-wagon", px, pz, turn, 14, 3, "block")
    for px, pz, turn, name, a, b in WORKS:
        yield (name, px, pz, turn, a, b, "block")
    for u, v, turn in LORRIES:
        yield ("port-truck", *port(u, v), -TURN + turn, 3, 15, "block")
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
    # Banks along the whole coast fall dry at low water; ships keep to the fairway that the port digs.
    lane = np.minimum.reduce([near_line(bx, bz, curve(line))[0] for line in FAIRWAYS])
    shoal = noise(x, z, 120, SEED + 60, 4, stretch=2.4, turn=6) + 0.07 * small
    bank = step(-0.16, 0.20, shoal) * step(4, 16, away) * step(40, 74, lane + 14 * middle) * step(420, 260, away)
    bars = noise(x, z, 66, SEED + 20, 4, stretch=1.9, turn=22)
    plain = 0.70 + 0.26 * bars + 0.16 * middle + 0.05 * small
    outer = mix(outer, 0.52 + 0.30 * bars + 0.14 * middle + 0.05 * small, bank)
    outer = mix(outer, np.minimum(outer, -4.6 + 0.6 * middle), step(44, 22, lane))
    fall = np.interp(bay, [-150, -60, -16, 24], [-7.5, -3.6, -1.4, 0.0])
    height = mix(outer, plain, step(-6, 40, bay))
    height = np.where(bay < 40, mix(np.minimum(np.maximum(height, outer), plain + fall), outer, np.maximum(bank, step(40, 24, lane)) * step(34, 0, bay)), height)
    canal = np.minimum(np.minimum(np.abs(u) - ISLAND + 8, SHORE + 8 - np.abs(u)), LONG - 20 - np.abs(v) + 6 * middle + 3 * small)      # metres inside the deep water
    creek = creeks(w, ((bay > 20) | (bank > 0.6)) & (land_ < -6) & (isle < -6) & (canal < 2), (bay <= 20) & (bank < 0.4) & (land_ < 0) | (canal >= 2), SEED + 21, wild=1.7, size=30)
    cut = carve(creek, 900, 2.3, 0.9, power=0.36, most=7, soft=1.0) * step(4, -10, land_) * step(4, -8, isle)
    height = height - cut
    height = mix(height, np.minimum(height, -5.6 + 0.5 * middle), step(-16, 10, canal))
    # ---- The land ----
    rise = np.interp(land_, [0, 8, 18, 34, 70, 200], [0.5, 1.9, 3.2, 4.2, 4.7, 5.2]) + 0.24 * middle * step(6, 30, land_) + 0.35 * large * step(20, 60, land_)
    height = mix(height, rise, step(-3, 3, land_))
    mole = np.full(w.shape, 999, np.float32)
    for line in MOLES:
        mole = np.minimum(mole, near_line(x + 1.2 * small, z + 1.2 * middle, curve(line))[0])
    height = np.where(mole < 16, np.maximum(height, np.interp(mole, [0, 6.2, 8.0, 15], [4.4, 4.4, 3.0, -1.5]) + 0.25 * small * step(5, 8, mole)), height)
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
    hill = np.maximum(0, noise(x, z, 90, SEED + 41, 3) - 0.02) * (6.0 + 4.0 * step(90, 30, np.minimum(x, WIDE - x))) * step(20, 60, land_) * step(-30, -80, concrete) * step(-14, -40, dock)
    road = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, SEED + 200, (80, 5), (24, 1.4))
    for line in ROADS:
        road = np.minimum(road, near_line(jx, jz, curve(line))[0])
    rail = np.minimum.reduce([near_line(x, z, curve(line))[0] for line in RAILS])
    oil = np.maximum(area(x, z, OIL, soft=False), area(x, z, WRECKERS, soft=False))
    town = np.full(w.shape, -99, np.float32)
    tx, tz = bend(w, SEED + 50, (44, 8), (16, 3), (6, 1))
    for line in TOWN:
        town = np.maximum(town, area(tx, tz, line))
    for px, pz, radius in HAMLETS:
        town = np.maximum(town, radius + 12 * middle - np.hypot(tx - px, tz - pz))
    hill = hill * step(-4, -24, oil) * step(6, 24, rail) * step(-6, -40, town) * step(6, 26, road)
    height = height + hill
    height = np.where(oil > -14, mix(height, 5.0 + 0.05 * middle, step(-14, -1, oil)), height)
    height = np.where(town > -10, mix(height, 5.1 + 0.10 * middle, step(-12, 3, town) * step(-4, -12, dock)), height)
    height, home = homes(w, height.astype(np.float32), STARTS, SEED + 100)
    r.update(home)
    even, on = blur(height, 7), np.maximum(step(7, 4, road), step(8, 4, rail)) * (land_ > 8) * (dock < -8) * (concrete < -2)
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
    wood = np.where((land_ > 18) & (road > 9) & (r["ramp"] < 0.02) & (r["base"] < -10) & (town < -6) & (rail > 7) & (oil < -6) & (r["level"] < 0.02) & (concrete < -14) & (dock < -12), wood, -99)
    r.update(height=np.minimum(height, 25).astype(np.float32), land=land_, large=large, middle=middle, small=small, bay=bay, cut=cut, bars=bars, u=u, v=v, isle=isle, yard=yard, concrete=concrete, canal=canal, dock=dock, dry=dry, slip=np.maximum(slip, ramp_), hill=hill, lane=lane, bank=bank, mole=mole, rail=rail, oil=oil, road=road, town=town, wood=wood, near=near)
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
        if any(pick(r["town"], [cx], [cz])[0] < 1 or pick(r["road"], [cx], [cz])[0] < 8 or pick(r["rail"], [cx], [cz])[0] < 6 or pick(r["dock"], [cx], [cz])[0] > -13 or pick(r["concrete"], [cx], [cz])[0] > -5 for cx, cz in corners):
            return
        taken.append((hx, hz, a, b)), out.append((name, hx, hz, turned))
    put("water-tower", 276, 800), put("water-tower", 1330, 640)
    for (x0, x1, z0, z1), many, tall in (((250, 400, 612, 846), 1500, 0.22), ((1204, 1354, 606, 842), 1500, 0.22), *[((px - q, px + q, pz - q, pz + q), 130, 0.0) for px, pz, q in HAMLETS]):
        for _ in range(many):
            put(dice.choice(["house-a", "house-b", "house-c", "apartments"], p=[.32, .28, .40 - tall, tall]), dice.uniform(x0, x1), dice.uniform(z0, z1), dice.random() < 0.4, dice.choice([3.6, 4.5, 10], p=[.5, .3, .2]))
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
    e = lerp(c3("66734a") * ones, c3("878c56"), step(-0.5, 0.7, middle + 0.4 * small))
    e = lerp(e, c3("a79a62"), 0.60 * some(34, 129, 0.05, 0.45))
    e = lerp(e, c3("566a38"), 0.65 * some(24, 130, 0.10, 0.5))
    e = lerp(e, c3("7d5a6e"), 0.50 * step(0.5, 1.6, r["hill"] + 0.5 * small) * some(18, 131, -0.1, 0.4))
    e = lerp(e, c3("c2b184"), 0.60 * step(1.8, 3.0, r["hill"] + 0.8 * small))
    pic = lerp(pic, e, inland)
    pic = lerp(pic, lerp(c3("3c4a26") * ones, c3("57602f"), 0.5 + pattern), 0.85 * step(-3, 4, r["wood"]))
    # Concrete: slabs of 9 m with tar in the joints, darker lanes, old oil, paint.
    steel = np.maximum(r["concrete"], np.where((r["dock"] > -9) & (r["dock"] < 0) & (land_ > 16), 1, -9))
    slab_u, slab_v = np.mod(u, 12.0), np.mod(v, 12.0)
    joint = np.maximum(step(0.80, 0.35, np.minimum(slab_u, 12 - slab_u)), step(0.80, 0.35, np.minimum(slab_v, 12 - slab_v)))
    tone = np.sin(np.floor(u / 12) * 12.9 + np.floor(v / 12) * 78.2)
    c = lerp(c3("82857f") * ones, c3("a9aaa2"), 0.5 + 0.30 * tone + 0.40 * pattern)
    c = lerp(c, c3("74766f"), 0.4 * some(40, 132, 0.0, 0.5))
    c = lerp(c, c3("4b4b49"), 0.45 * some(7, 133, 0.30, 0.52) * some(30, 134, -0.1, 0.3))
    c = lerp(c, c3("8d5f3e"), 0.28 * some(12, 135, 0.34, 0.6))
    c = lerp(c, c3("5a5b55"), 0.62 * joint)
    c = lerp(c, c3("7d8450"), 0.55 * joint * some(22, 136, 0.0, 0.4))
    lanes = np.zeros(h.shape, np.float32)
    for lu, half in ((-213, 9), (213, 9), (-291, 6), (291, 6), (-108, 8), (108, 8)):
        lanes = np.maximum(lanes, step(half + 0.6, half, np.abs(u - lu)))
    for _, side, cv in CRANES:
        lanes = np.maximum(lanes, step(9.6, 9, np.abs(v - cv)) * ((u * side > SHORE) & (u * side < 352) | (np.abs(u) < ISLAND) & (u * side > 62)))
    c = lerp(c, lerp(c3("4d5050") * ones, c3("5f6160"), 0.5 + pattern), 0.88 * lanes)
    dash = (np.mod(v, 9) < 5) & (np.abs(np.abs(u) - 213) < 0.55) | (np.mod(v, 9) < 5) & (np.abs(np.abs(u) - 108) < 0.55)
    c = lerp(c, c3("d8cfa4"), 0.8 * dash * step(-0.35, 0.1, pattern + 0.2))
    edge = np.minimum(np.abs(np.abs(u) - SHORE - 1.4), np.abs(np.abs(u) - ISLAND + 1.4))
    c = lerp(c, np.where((np.mod(v, 4) < 2)[..., None], c3("d8a823"), c3("2e2e2c")), 0.85 * step(0.75, 0.55, edge) * (np.abs(v) < LONG))      # the stripes at the edge
    for _, side, cv in CRANES:                                      # the field under each crane: yellow lines and a cross of hatching
        for cu in (side * (ISLAND - 15), side * (SHORE + 15)):
            du, dv = np.abs(u - cu), np.abs(v - cv)
            inside = (du < 11) & (dv < 9)
            rim_ = inside & ((du > 9.7) | (dv > 7.7))
            c = lerp(c, c3("6b5a2a"), 0.30 * inside)
            c = lerp(c, c3("e0ab1e"), 0.92 * (rim_ | inside & (np.mod(u + v, 6.4) < 1.5)) * step(-0.5, -0.1, pattern))
    for bu, bv, across, _ in STACKS:                                # the fields of the boxes
        a, b = (3.6, 6.6) if across else (6.6, 3.6)
        du, dv = np.abs(u - bu), np.abs(v - bv)
        near_ = (du < a) & (dv < b)
        c = np.where(near_[..., None], lerp(c, c3("c9c4b2"), 0.5 * ((du > a - 0.9) | (dv > b - 0.9))), c)
    pic = lerp(pic, c, step(-0.4, 0.4, steel))
    # The yards of the oil and of the breakers, the moles, and the rails on their grey bed.
    oil_ = step(-1.5, 1.0, r["oil"] + 1.5 * middle)
    pic = lerp(pic, lerp(c3("77756b") * ones, c3("92907f"), 0.5 + pattern), 0.9 * oil_)
    pic = lerp(pic, c3("3a3a38"), 0.55 * oil_ * some(13, 150, 0.15, 0.45))
    for tx_, tz_ in TANKS:
        far_ = np.hypot(x - tx_, z - tz_)
        pic = lerp(pic, c3("a7a596"), 0.8 * step(12.6, 11.8, far_))
        pic = lerp(pic, c3("54544e"), 0.8 * step(0.8, 0.4, np.abs(far_ - 12.2)))
    mole_ = step(8.5, 6.5, r["mole"])
    pic = lerp(pic, lerp(c3("77766d") * ones, c3("a09e92"), 0.5 + 0.5 * tone), 0.9 * mole_ * step(6.6, 5.6, r["mole"]))
    pic = lerp(pic, lerp(c3("4d5045") * ones, c3("77766a"), 0.5 + pattern), 0.9 * step(13, 9, r["mole"]) * step(5.8, 6.6, r["mole"]))
    bed_ = step(4.0, 3.0, r["rail"] + 0.5 * small)
    pic = lerp(pic, lerp(c3("5f5b53") * ones, c3("7c776b"), 0.5 + pattern), 0.92 * bed_)
    pic = lerp(pic, c3("2f2a26"), 0.85 * step(0.75, 0.35, np.abs(r["rail"] - 1.3)) * bed_)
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
    r["more"] = dict(bare=np.maximum(bare, wall), way=way, yard=ground_, paved=paved, slab=np.maximum(step(-0.4, 0.4, steel), step(7, 6, r["mole"])) * (1 - wall), oil=oil_, rail=bed_, beach=beach, inland=inland, people=people, wet=wet, weed=weed, slip=slip, bed=bed)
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
    is_("packed", (share(more["slab"]) > 0.5) | (share(more["oil"]) > 0.5) | (share(more["yard"]) > 0.5) | (share(r["court"].astype(np.float32)) > 0.5) | (share(more["people"]) > 0.6))
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97) | (share(more["slip"]) > 0.5) | (share(r["rail"]) < 3) | (np.abs(np.abs(u) - 213) < 9) & (share(r["yard"]) > 1) | (np.abs(np.abs(u) - 108) < 8) & (share(r["isle"]) > 1))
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
    out = {"title": "Crane Harbour", "about": "Take a crane: it lifts your tanks over the canal.", "wet": True,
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
    lay("gravel", np.maximum(0.7 * more["beach"], 0.9 * more["rail"]))
    lay("meadow", 0.95 * more["inland"])
    lay("soil", np.maximum(np.maximum(0.6 * more["yard"], 0.6 * more["people"]), 0.5 * more["oil"]))
    lay("rock", more["bare"] * step(-5, -8, np.maximum(np.maximum(r["concrete"], r["dock"]), r["dry"])))      # the walls of the quays are of concrete
    lay("paving", np.maximum(np.maximum(0.95 * more["slab"], 0.8 * more["paved"]), np.maximum(np.maximum(0.9 * more["way"], more["bare"] * step(-6, -4, np.maximum(np.maximum(r["concrete"], r["dock"]), r["dry"]))), 0.9 * more["slip"])))
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    lean = slope(blur(h, 1.5))
    free = np.ones(w.shape, bool)
    for name, hx, hz, _ in r["houses"]:
        free[(np.abs(x - hx) < 9) & (np.abs(z - hz) < 9)] = False
    open_ = (lean < 0.45) & (r["road"] > 7) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["basin"] < 0.05) & (r["concrete"] < -3) & (r["dock"] < -11) & (r["slip"] < 0.05) & (r["rail"] > 5) & (r["oil"] < -3) & (r["mole"] > 16) & free
    all_ = [*r["fort_things"]]
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    for name, hx, hz, turned in r["houses"]:
        put(name, hx, hz, 1.0, (math.pi / 2 if turned else 0) + (math.pi * dice.integers(2) if name.startswith("house") else 0), 0.0)
    for name, px, pz, turn, *_ in STANDING:
        if name == "port-ship":
            keel = next(q[3] for q in SHIPS if (q[0], q[1]) == (px, pz))
            put(name, px, pz, 1.0, turn, float(pick(h, [px], [pz])[0]) - keel)
        elif name:
            put(name, px, pz, 1.0, turn, 0.0)
    for px, pz in TANKS:
        put("port-tank", px, pz, 1.0, dice.uniform(0, 6), 0.1)
    add("pine", np.where((r["wood"] > 0) & (r["land"] > 10), 0.95, 0), 260000, (0.75, 1.25), 0.1, gap=4.1)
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
        if any(np.hypot(port(ru, rv)[0] - q[1], port(ru, rv)[1] - q[2]) < 9 for q in STANDING if q[0] in ("port-truck", "port-wagon")) or any(abs(rv - cv) < 15 for _, _, cv in CRANES) or any(abs(ru - q[0]) < 11 and abs(rv - q[1]) < 9 for q in STACKS) or abs(abs(ru) - 213) < 10 or abs(abs(ru) - 108) < 9 or not clear_of_dock(*port(ru, rv), 4):
            continue
        put(str(dice.choice(["crates", "drums", "crates", "fort-stores"], p=[.4, .35, .15, .1])), *port(ru, rv), dice.uniform(0.7, 1.0), dice.uniform(0, 6), 0.05)
    for side in (-1, 1):                                           # lamps over the yards, at the ends of the moles and around the oil
        for mv in (-172, -60, 60, 176):
            put("port-mast", *port(side * 224.5, mv + 3 * side), 1.0, 0.3, 0.0), put("port-mast", *port(side * 93, mv * 0.96), 0.9, 0.3, 0.0)
    for line in MOLES:
        put("port-mast", *line[-1], 0.6, 0.0, 0.0)
    for px, pz in ((1396, 1000), (1534, 1000), (70, 926), (206, 968)):
        put("port-mast", px, pz, 0.85, 0.0, 0.0)
    for k in range(9):                                             # posts at the edge of the docks, where ships waited for the water
        put("port-posts", 648 + 38 * k, 498 - 3.6 * k + 5 * (k % 2), 1.0, 0.1 * k, 0.0) if k not in (3, 4) else None
        put("port-posts", 640 + 38 * k, 956 - 3.0 * k + 5 * (k % 2), 1.0, 0.1 * k, 0.0) if k not in (4, 5) else None
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
