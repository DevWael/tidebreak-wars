"""
Northern Fjords, after the coast of northern Norway at the end of winter. A mainland of granite comes in from the east with long
fjords, and large islands with peaks of their own lie in front of it. Between them the shallow sounds freeze at every Ebb and carry
tanks; the fjords and the lanes along the outer coast never do. So the middle belongs to tanks at Ebb and to ships at Flood, and
in the middle of the middle stands a fortress on a rock. It is wetter than other maps on purpose.

How ships and tanks both get everywhere: the open sea lies around the islands in the north, west and south, and every harbour hangs on
it by a fjord or a sound that ends before the middle. The frozen sounds join the land inside of these ends to one ring.
"""
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS, ROOT

NAME = "fjords"
WIDE, HIGH = 1920, 1760
SEED = 2207
FABRIC = -42        # degrees: the grain of the old rock. Ridges, skerries and clefts all follow it
LOOK = {"sun": [-30, -122], "sun_colour": "ffe4c8", "sun_energy": 1.75, "sky_top": "5f80a4", "sky_horizon": "d3dbe1", "exposure": 0.84, "saturation": 0.97, "snow": 0.25, "water": [0.60, 0.80, 0.98]}

# ---- The plan, drawn by hand, in metres ----

COASTS = [
    # Kettle Island, a horseshoe around its fjord, for start 1
    [(120, 470), (130, 380), (160, 300), (196, 256), (246, 188), (318, 166), (388, 198), (446, 168), (522, 188), (562, 250), (540, 320), (592, 372), (576, 450), (520, 492), (502, 560), (432, 572), (380, 622), (300, 602), (232, 642), (172, 694), (118, 672), (140, 600), (108, 540)],
    # Gull Island, long and thin, for start 2
    [(960, 90), (1030, 92), (1058, 140), (1010, 232), (1002, 300), (958, 342), (976, 400), (930, 452), (862, 470), (842, 530), (762, 560), (702, 604), (648, 580), (670, 500), (640, 440), (690, 398), (668, 330), (718, 280), (700, 204), (758, 170), (798, 120), (880, 130)],
    # Whaleback Island, for start 8
    [(110, 900), (148, 830), (230, 800), (290, 756), (370, 770), (430, 736), (484, 780), (460, 850), (506, 910), (544, 980), (522, 1052), (440, 1070), (392, 1122), (312, 1108), (250, 1142), (150, 1122), (98, 1060), (78, 980)],
    # The Anvil
    [(560, 690), (612, 640), (684, 652), (700, 722), (660, 792), (602, 834), (544, 802), (528, 740)],
    # Birch Island, for start 7
    [(420, 1270), (480, 1220), (560, 1230), (620, 1190), (702, 1210), (742, 1280), (720, 1350), (764, 1410), (730, 1490), (762, 1560), (692, 1622), (602, 1600), (540, 1652), (450, 1640), (388, 1592), (412, 1510), (358, 1462), (380, 1400), (350, 1330)],
    # Kelp Island
    [(822, 1262), (880, 1284), (900, 1370), (852, 1424), (796, 1384), (790, 1310)],
    # Islands far out
    [(20, 130), (64, 96), (92, 150), (60, 214), (18, 200)], [(20, 700), (52, 640), (66, 700), (40, 772), (8, 760)], [(596, 36), (690, 20), (720, 60), (640, 82)], [(180, 1660), (260, 1610), (300, 1660), (230, 1730), (170, 1720)], [(780, 1722), (860, 1700), (890, 1740), (820, 1790)],
    [(-210, 420), (-120, 360), (-90, 440), (-150, 560), (-230, 560)], [(-180, 960), (-100, 900), (-60, 980), (-130, 1100)], [(420, 1890), (560, 1840), (640, 1900), (520, 1990)], [(420, -190), (560, -240), (620, -180), (500, -120)], [(-160, -60), (-90, -140), (-40, -90), (-110, 0)],
    # The mainland
    [(1210, 140), (1262, 90), (1350, 112), (1420, 60), (1500, 82), (1570, 40), (1660, 52), (1750, -20), (1900, -90), (2100, -180), (2600, -260), (2600, 2500), (1480, 2500), (1440, 1960), (1452, 1840), (1420, 1760), (1370, 1700), (1300, 1704), (1230, 1660), (1160, 1692), (1090, 1650), (1010, 1652), (950, 1600),
     (962, 1530), (910, 1470), (950, 1390), (928, 1320), (972, 1260), (940, 1190), (1000, 1130), (1070, 1112), (1110, 1060), (1180, 1042), (1190, 970), (1232, 920), (1180, 870), (1202, 800), (1150, 752), (1100, 700), (1122, 622), (1080, 560), (1130, 490), (1108, 430), (1160, 350), (1130, 280), (1170, 210)],
]
# The crests of the mountains, along the grain of the rock: x, z, height, half the width. Between them stay passes and the level floors of the valleys.
CRESTS = [
    [(140, 640, 10, 24), (165, 560, 17, 36), (175, 470, 22, 42), (182, 380, 18, 34), (190, 312, 11, 24)], [(396, 216, 12, 28), (460, 236, 20, 38), (502, 290, 23, 40), (524, 352, 15, 30)], [(222, 632, 9, 22), (270, 602, 14, 30), (302, 566, 10, 22)],
    [(1012, 112, 9, 22), (955, 116, 17, 32), (890, 128, 12, 26)], [(944, 376, 12, 28), (890, 410, 20, 38), (832, 470, 23, 42), (780, 522, 14, 30)], [(690, 420, 10, 24), (676, 500, 16, 32), (690, 562, 10, 24)],
    [(1230, 172, 12, 28), (1300, 150, 20, 40), (1380, 152, 23, 42), (1452, 172, 16, 32)], [(1150, 664, 12, 28), (1198, 606, 23, 44), (1250, 572, 16, 34), (1300, 548, 24, 42), (1350, 520, 14, 30)], [(1480, 330, 14, 28), (1502, 400, 22, 38), (1532, 480, 23, 38), (1552, 556, 15, 30)],
    [(1640, 130, 12, 28), (1720, 112, 20, 42), (1820, 92, 24, 50), (1930, 60, 25, 66), (2100, 20, 25, 100), (2400, 0, 25, 130)], [(1680, 380, 12, 28), (1740, 368, 20, 40), (1820, 400, 25, 54), (1870, 480, 21, 54), (1850, 560, 19, 46), (1870, 640, 23, 50), (1900, 700, 17, 44)],
    [(1870, 480, 21, 54), (1980, 430, 25, 90), (2140, 460, 25, 120), (2400, 420, 25, 140)], [(1870, 640, 22, 50), (1990, 660, 25, 90), (2200, 640, 25, 120)],
    [(1290, 862, 12, 28), (1350, 830, 21, 44), (1430, 800, 25, 50), (1500, 838, 18, 40), (1552, 872, 12, 28)], [(1430, 800, 22, 44), (1420, 884, 14, 34)], [(1440, 1102, 14, 30), (1510, 1080, 22, 40), (1590, 1088, 15, 32)],
    [(1856, 900, 14, 38), (1900, 980, 22, 54), (1880, 1080, 20, 48), (1850, 1180, 24, 50), (1876, 1300, 20, 46), (1842, 1420, 23, 50), (1880, 1560, 25, 66), (1860, 1700, 20, 54), (1900, 1900, 25, 90)], [(1900, 980, 22, 54), (2050, 900, 25, 110), (2300, 860, 25, 130)],
    [(1876, 1300, 22, 50), (2050, 1200, 25, 110), (2300, 1240, 25, 140)], [(1880, 1560, 25, 66), (2060, 1480, 25, 110), (2300, 1560, 25, 150)], [(1900, 1900, 25, 90), (2100, 1840, 25, 130), (2400, 1900, 25, 150)],
    [(1480, 1560, 12, 28), (1530, 1480, 23, 42), (1600, 1430, 20, 42), (1682, 1450, 13, 32)], [(1530, 1480, 22, 42), (1562, 1580, 21, 40), (1540, 1680, 18, 36), (1570, 1800, 22, 46), (1600, 1960, 24, 60)],
    [(1000, 1282, 12, 28), (1050, 1232, 22, 42), (1120, 1220, 17, 36), (1180, 1190, 24, 42), (1212, 1132, 12, 28)], [(1240, 1622, 13, 30), (1270, 1532, 23, 40), (1300, 1450, 19, 36), (1322, 1370, 12, 28)],
    [(420, 1302, 12, 26), (490, 1270, 20, 36), (560, 1262, 14, 30)], [(690, 1230, 12, 26), (716, 1292, 14, 26)], [(450, 1592, 14, 30), (520, 1552, 22, 40), (600, 1540, 17, 34), (662, 1582, 20, 36)],
    [(130, 902, 12, 24), (170, 842, 18, 32), (240, 816, 15, 28), (302, 790, 11, 24)], [(390, 1084, 12, 28), (450, 1050, 21, 38), (492, 1000, 15, 30)], [(390, 790, 11, 24), (442, 776, 14, 28)], [(572, 780, 12, 28), (620, 734, 21, 42), (662, 690, 13, 28)],
]
# Water that never freezes and never falls dry: x, z, half the width, depth.
LANES = {
    "Kettle Fjord": [(60, -330, 66, 7), (110, -60, 52, 7), (134, 60, 42, 7), (186, 150, 36, 7), (236, 240, 31, 5.5), (298, 324, 30, 4)],
    "North Sound": [(1330, -330, 80, 7), (1250, -80, 66, 7), (1180, 60, 54, 7), (1118, 170, 47, 7), (1086, 290, 42, 6.5), (1060, 400, 38, 6), (1000, 484, 28, 4.5)],
    "Gull Harbour": [(1110, 180, 34, 6), (1010, 176, 31, 5), (895, 210, 30, 4)],
    "Three Sisters Harbour": [(1078, 320, 34, 6), (1150, 372, 31, 5), (1225, 388, 30, 4)],
    "Troll Fjord": [(1540, -330, 70, 7), (1584, -100, 60, 7), (1540, 40, 50, 7), (1566, 150, 42, 7), (1524, 260, 38, 7), (1556, 360, 34, 6.5), (1592, 460, 31, 5.5), (1624, 565, 30, 4)],
    "Troll Fjord, eastern arm": [(1550, 190, 30, 6), (1640, 246, 34, 6), (1730, 226, 30, 5), (1830, 272, 18, 3.5)],
    "Whale Sound": [(-330, 1300, 80, 7), (-60, 1276, 66, 7), (80, 1244, 52, 7), (180, 1190, 44, 7), (300, 1196, 42, 6.5), (410, 1160, 38, 6), (520, 1168, 32, 5), (604, 1122, 24, 4)],
    "Whale Harbour": [(196, 1190, 34, 6), (178, 1120, 31, 5), (204, 1053, 30, 4)],
    "Birch Fjord": [(-330, 1650, 70, 7), (-30, 1604, 56, 7), (120, 1550, 44, 7), (226, 1480, 38, 6), (340, 1428, 32, 5), (448, 1386, 30, 4)],
    "Copper Fjord": [(1290, 2090, 76, 7), (1340, 1900, 62, 7), (1326, 1780, 52, 7), (1376, 1670, 44, 7), (1350, 1580, 40, 7), (1402, 1490, 36, 6.5), (1448, 1400, 33, 5.5), (1506, 1323, 30, 4)],
    "Cod Harbour": [(960, 1830, 44, 7), (984, 1710, 38, 6), (1026, 1644, 32, 5), (1062, 1586, 30, 4)],
    "Long Fjord": [(1066, 964, 24, 4.5), (1120, 1002, 32, 6), (1210, 988, 36, 7), (1300, 1032, 40, 7), (1400, 1010, 38, 7), (1490, 958, 34, 7), (1580, 972, 28, 6), (1650, 926, 18, 4)],
    "Long Fjord, southern arm": [(1300, 1032, 30, 6), (1334, 1110, 26, 5.5), (1302, 1190, 22, 4.5), (1326, 1256, 14, 3)],
}
# Inside of this line the sounds freeze, as long as they are no lane.
FROZEN = [(100, 690), (180, 660), (330, 560), (480, 400), (560, 260), (610, 150), (700, 150), (720, 300), (700, 560), (900, 500), (1040, 540), (1150, 560), (1250, 900), (1150, 1080), (1020, 1120), (970, 1250), (1000, 1400), (950, 1560), (890, 1640), (770, 1650), (740, 1500), (700, 1200), (560, 1180), (480, 1060), (420, 800), (300, 800), (150, 830), (80, 780)]
# Gravel that falls dry: x, z, half the width.
BARS = [[(958, 930, 20), (984, 980, 17), (972, 1040, 20), (1010, 1106, 22)], [(1040, 810, 14), (1090, 770, 20), (1140, 760, 22)], [(760, 690, 16), (800, 700, 26), (840, 670, 14)], [(740, 830, 22), (786, 838, 28), (810, 872, 18)], [(690, 1000, 16), (740, 1030, 30), (756, 1090, 16)], [(850, 1050, 14), (880, 1100, 22), (860, 1160, 14)],
        [(210, 730, 14), (290, 700, 22), (400, 680, 16)], [(610, 400, 12), (606, 470, 20), (590, 560, 14)], [(740, 1290, 14), (790, 1330, 26), (850, 1330, 18), (930, 1360, 16)], [(790, 1480, 16), (830, 1540, 24), (900, 1550, 12)], [(900, 600, 18), (960, 610, 26), (1040, 580, 18)], [(500, 620, 20), (470, 680, 14)]]
STARTS = [
    dict(name="Kettle Island", land=(350, 420), harbour=(298, 324), sea=(150, 90), front=(385, 460), channel=[(236, 240), (186, 150), (134, 60)], shape=[(268, 402), (300, 372), (352, 340), (396, 344), (430, 376), (446, 430), (420, 472), (356, 498), (300, 486), (264, 446)],
         ramps=[[(395, 450), (450, 480), (505, 503)], [(345, 480), (345, 540), (365, 600)]]),
    dict(name="Gull Island", land=(800, 270), harbour=(895, 210), sea=(1112, 150), front=(800, 320), channel=[(1010, 176), (1110, 180)], shape=[(724, 250), (752, 214), (806, 196), (850, 212), (872, 262), (862, 312), (818, 346), (760, 350), (724, 310)],
         ramps=[[(755, 315), (735, 380), (729, 450)], [(850, 290), (910, 310), (965, 325)]]),
    dict(name="Three Sisters", land=(1330, 350), harbour=(1225, 388), sea=(1086, 270), front=(1350, 400), channel=[(1150, 372), (1078, 320)], shape=[(1256, 330), (1290, 280), (1350, 258), (1400, 280), (1424, 334), (1410, 392), (1362, 430), (1300, 440), (1262, 410), (1268, 370)],
         ramps=[[(1370, 395), (1405, 440), (1435, 490)], [(1300, 405), (1270, 455), (1220, 492)]]),
    dict(name="Troll Fjord", land=(1690, 660), harbour=(1624, 565), sea=(1552, 340), front=(1636, 690), channel=[(1592, 460), (1556, 360), (1524, 260)], shape=[(1606, 640), (1630, 606), (1684, 580), (1740, 590), (1776, 630), (1782, 690), (1746, 738), (1690, 752), (1630, 740), (1600, 694)],
         ramps=[[(1640, 675), (1585, 690), (1530, 703)], [(1735, 710), (1770, 760), (1795, 810)]]),
    dict(name="Copper Fjord", land=(1590, 1240), harbour=(1506, 1323), sea=(1396, 1500), front=(1550, 1206), channel=[(1448, 1400), (1402, 1490), (1350, 1580)], shape=[(1510, 1246), (1534, 1206), (1590, 1170), (1650, 1164), (1696, 1200), (1702, 1262), (1664, 1310), (1600, 1326), (1546, 1300), (1520, 1276)],
         ramps=[[(1540, 1225), (1476, 1222), (1415, 1245)], [(1640, 1190), (1655, 1130), (1664, 1060)]]),
    dict(name="Cod Harbour", land=(1120, 1490), harbour=(1062, 1586), sea=(980, 1720), front=(1090, 1450), channel=[(1026, 1644), (984, 1710)], shape=[(1040, 1462), (1070, 1414), (1130, 1396), (1190, 1420), (1216, 1470), (1200, 1524), (1150, 1562), (1086, 1550), (1046, 1512)],
         ramps=[[(1150, 1440), (1190, 1400), (1232, 1362)], [(1060, 1460), (1010, 1425), (965, 1385)]]),
    dict(name="Birch Island", land=(560, 1400), harbour=(448, 1386), sea=(220, 1484), front=(610, 1390), channel=[(340, 1428), (226, 1480), (120, 1550)], shape=[(486, 1350), (530, 1318), (590, 1312), (640, 1340), (662, 1396), (640, 1448), (580, 1474), (520, 1462), (484, 1420)],
         ramps=[[(620, 1405), (680, 1420), (736, 1431)], [(610, 1350), (635, 1300), (640, 1240)]]),
    dict(name="Whaleback Island", land=(250, 950), harbour=(204, 1053), sea=(130, 1220), front=(300, 930), channel=[(178, 1120), (196, 1190)], shape=[(170, 910), (212, 872), (280, 866), (328, 896), (344, 950), (322, 1004), (268, 1026), (208, 1010), (170, 970)],
         ramps=[[(310, 920), (370, 880), (430, 860)], [(310, 985), (350, 1030), (352, 1085)]]),
]
FORTS = [
    dict(name="Sound Fortress", style="north", great=True, floor=8.0, corners=[(872, 872), (886, 800), (946, 772), (1014, 806), (1020, 872), (958, 914)], gates=[(5, 0.5), (2, 0.5)], breaches=[(0, 0.5)], keep=None, inside=None, skirt=22, seed=3),
    dict(name="Frozen Sound Fort", style="north", great=False, floor=5.0, corners=[(306, 722), (300, 674), (346, 662), (360, 712)], gates=[(1, 0.5)], breaches=[(3, 0.5)], skirt=14),
    dict(name="Narrows Fort", style="north", great=False, floor=5.5, corners=[(1066, 610), (1062, 560), (1112, 552), (1118, 604)], gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=14),
    dict(name="Pass Fort", style="north", great=False, floor=7.0, corners=[(1712, 990), (1706, 940), (1756, 930), (1766, 982)], gates=[(1, 0.5)], breaches=[(3, 0.5)], skirt=14),
    dict(name="Kelp Fort", style="north", great=False, floor=5.5, corners=[(822, 1366), (818, 1314), (868, 1310), (874, 1362)], gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=14),
]


def build():
    w = World(WIDE, HIGH)
    c = Coarse(w)
    x, z = w.x, w.z
    r = {}

    def bent(g, seed, *steps):
        """bend() for both grids."""
        bx, bz = g.x, g.z
        for n, (size, far) in enumerate(steps):
            bx, bz = bx + far * noise(g.x, g.z, size, seed + 2 * n), bz + far * noise(g.x, g.z, size, seed + 2 * n + 1)
        return bx, bz

    # ---- Land and mountains, on the coarse grid, and the rain on them ----
    bx, bz = bent(c, SEED + 10, (150, 24), (56, 13), (22, 6))
    coast = np.full(c.shape, -9999, np.float32)
    for line in COASTS:
        coast = np.maximum(coast, area(bx, bz, line))
    bx, bz = bent(c, SEED + 20, (110, 16), (40, 11), (17, 5))
    rock, top = np.full(c.shape, -9999, np.float32), np.zeros(c.shape, np.float32)
    grain = ridges(c.x, c.z, 64, SEED + 30, octaves=4, stretch=1.6, turn=FABRIC)
    spur = noise(c.x, c.z, 46, SEED + 31, 3)
    for line in CRESTS:
        cv = curve(line, 6)
        far, at, _ = near_line(bx, bz, cv)
        high, half = along(cv, at, 2), along(cv, at, 3) * (1 + 0.30 * spur)
        q = np.clip(1 - far / half, 0, 1)
        top = np.maximum(top, high * (0.40 * step(0, 0.24, q) + 0.66 * q ** 1.15) * np.clip(0.62 + 0.48 * grain ** 1.5, 0.5, 1.1))
        rock = np.maximum(rock, half - far)
    # The foot of a mountain is rubble and moraine, and the low shelf in front of it goes down to the shore in waves.
    base = np.interp(coast, [-10, 0, 10, 24, 40, 90, 200], [-1, 0.2, 1.3, 2.8, 3.7, 4.5, 5.6]) + (0.6 * noise(c.x, c.z, 90, SEED + 32, 3) + 1.8 * np.clip(1 + rock / 34, 0, 1) ** 1.6) * step(12, 50, coast)
    rough = np.where(coast > 0, base + top * step(2, 26, coast), np.maximum(0.05 * coast, -6))
    worn = erode(rough, times=24, strong=0.0050, soft=np.where(rock > 0, 1.0, 0.2), creep=0.012, fill=0.85, rise=3.5 * step(4, 20, rock))
    lines = streams(c, worn, 9000, wander=9, seed=SEED + 33)
    r["lines"] = lines

    # ---- The same on the fine grid ----
    bx, bz = bend(w, SEED + 10, (150, 24), (56, 13), (22, 6), (9, 2.6))
    coast = np.full(w.shape, -9999, np.float32)
    for line in COASTS:
        coast = np.maximum(coast, area(bx, bz, line))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    height = finer(w, worn, 1.6)
    rock = finer(w, rock, 1.0)
    crag = step(0, 9, rock)
    # Clefts and slabs along the grain of the rock.
    height = height + crag * (1.5 * noise(x, z, 24, SEED + 34, 3, stretch=2.4, turn=FABRIC) + 0.45 * small)
    height = np.minimum(height, 22 + 0.35 * (height - 22))
    # Beaches: narrow under rock, wide where it is flat.
    flatter = np.clip(1.0 + 0.55 * large + 0.45 * middle, 0.45, 1.9)
    shore = np.interp(coast / flatter, [-26, -12, -4, 3, 9, 16, 26, 40], [-2.2, -1.0, -0.25, 0.45, 1.2, 2.3, 3.4, 4.2]) + 0.12 * small
    height = np.where(coast < 40, mix(shore, height, np.maximum(step(18, 40, coast), crag * step(2, 12, coast))), height)

    # ---- The seabed: shelves in the sounds, deeper outside, and skerries along the grain ----
    bx, bz = bend(w, SEED + 40, (130, 22), (44, 10), (15, 4))
    outer = -area(bx, bz, FROZEN)
    away = -coast
    bed = -2.0 - 1.7 * step(14, 60, away) - 2.6 * step(0, 60, outer) - 0.6 * large + 0.35 * middle
    height = np.where(coast < -12, mix(height, np.minimum(bed, -0.9), step(-12, -30, coast)), height)
    bar = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 50, (60, 12), (22, 8), (9, 3))
    for line in BARS:
        cv = curve(line)
        far, at, _ = near_line(bx, bz, cv)
        bar = np.maximum(bar, along(cv, at, 2) - far)
    height = np.where(coast < 12, np.maximum(height, mix(height, 0.62 + 0.22 * large + 0.22 * middle + 0.10 * small, step(-7, 3, bar))), height)
    knobs = noise(x, z, 62, SEED + 41, 4, stretch=2.3, turn=FABRIC) + 0.30 * noise(x, z, 240, SEED + 42) - 0.10 * step(60, 200, away)
    skerry = step(0.34, 0.80, knobs) * step(6, 24, away) * step(230, 120, away)
    height = np.where(skerry > 0, np.maximum(height, mix(height, 1.2 + 6.5 * step(0.30, 1.0, skerry) + 0.9 * small, step(0, 0.42, skerry))), height)

    # ---- Rivers, then the lanes of the ships ----
    height, river = carve_streams(w, height, lines, wide=0.017, least=1.3, most=9, deep=0.8, bank=7, mouth=2.0, below=-0.4)
    r["river"] = river
    lane = np.full(w.shape, -999, np.float32)
    for n, line in enumerate(LANES.values()):
        cv = curve(line, 5)
        bx, bz = bend(w, SEED + 60 + 7 * n, (110, 13), (38, 8), (13, 3))
        far, at, _ = near_line(bx, bz, cv)
        inside = along(cv, at, 2) - far
        lane = np.maximum(lane, inside)
        height = mix(height, np.minimum(height, -along(cv, at, 3) * (0.72 + 0.28 * step(0, 16, inside)) + 0.3 * middle), step(-9, 3, inside + 1.5 * small))
    r["lane"] = lane

    # ---- Bases and forts ----
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    built, way, level, court, r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        built, way, level, court = np.maximum(built, out["built"]), np.maximum(way, out["way"]), np.maximum(level, out["level"]), court | out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    r.update(built=built, way=way, level=level, court=court)
    ice = step(0.0, -0.4, height) * step(-1, -8, lane) * step(-2, -10, outer) * (1 - step(0.02, 0.3, home["basin"]))
    r.update(height=np.minimum(height, 25.8).astype(np.float32), ice=ice.astype(np.float32), coast=coast, rock=rock, bar=bar, skerry=skerry, outer=outer, large=large, middle=middle, small=small)
    return w, r


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    lean = slope(blur(h, 1.0))
    pic = lerp(c3("46453f") * np.ones((*h.shape, 1), np.float32), c3("8a8378"), step(-0.6, 1.2, h + 0.3 * middle + 0.2 * fine))
    # Wrack: a brown belt that every tide feeds.
    pic = lerp(pic, c3("5a4a2c"), 0.75 * step(-0.2, 0.5, noise(x, z, 15, SEED + 121, 4)) * step(-0.8, 0.1, h) * step(1.7, 0.9, h))
    # Heath and last year's grass.
    g = lerp(c3("7b6a43") * np.ones_like(pic), c3("8f8053"), 0.5 + 0.8 * noise(x, z, 60, SEED + 122, 3))
    g = lerp(g, c3("5f4a32"), 0.8 * step(0.0, 0.5, noise(x, z, 33, SEED + 123, 4)))
    g = lerp(g, c3("57603a"), 0.7 * step(0.1, 0.55, noise(x, z, 48, SEED + 124, 4)))
    cover = step(1.7, 2.6, h + 0.35 * small + 0.2 * fine)
    pic = lerp(pic, g, cover)
    rock = np.maximum(step(0.38, 0.75, lean + 0.15 * fine + 0.12 * small) * step(0.8, 1.6, h), 0.9 * step(0.35, 0.7, r["skerry"]) * step(0.9, 1.6, h))
    s = lerp(c3("6f6b67") * np.ones_like(pic), c3("8d8078"), 0.5 + 0.9 * noise(x, z, 26, SEED + 126, 3, stretch=3, turn=FABRIC))
    s = lerp(s, c3("4a4a45"), 0.6 * step(0.1, 0.6, noise(x, z, 8, SEED + 127, 3)))
    pic = lerp(pic, s, rock)
    # Snow: on the heights, in the shade of the slopes, and in drifts lower down.
    dz, dx = np.gradient(blur(h, 3), land.GRID)
    shade = np.clip((dx + dz) * -1.3, -0.6, 0.9)
    snow = step(0.35, 0.75, (h - 3.0) / 9.5 + 0.42 * noise(x, z, 55, SEED + 128, 4) + 0.25 * large + 0.35 * shade + 0.10 * small - 0.55 * step(0.7, 1.4, lean)) * step(2.4, 3.6, h) * (1 - 0.75 * r["top"])
    white = lerp(c3("93a7bc") * np.ones_like(pic), c3("ccd6de"), 0.5 + 0.7 * noise(x, z, 16, SEED + 129, 3, stretch=2.6, turn=20))
    pic = lerp(pic, white, 0.95 * snow)
    pic *= (1 + 0.06 * middle + 0.05 * fine)[..., None]
    return np.clip(pic, 0, 0.92).astype(np.float32), dict(rock=rock, cover=cover, snow=snow)


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("gravel"), np.uint8)
    kind[h > 2.2] = KINDS.index("grass")
    kind[share(r["rock"]) > 3] = KINDS.index("rock")
    kind[share(r["ice"]) > 0.5] = KINDS.index("ice")
    return h, kind


def plan(w, r, h, kind):
    return {"title": "Northern Fjords", "about": "", "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [],
            "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"weak": {"place": f["breaches"][0], "opens": "Ebb", "how": ""}} for f in r["forts"]], "bridges": [], "lands": []}


def ice(w, r):
    return r["ice"]


def stuff(w, r, more):
    return {"gravel": np.ones(w.shape, np.float32)}


def things(w, r):
    return list(r["fort_things"])


if __name__ == "__main__":
    big.main(sys.modules[__name__])
