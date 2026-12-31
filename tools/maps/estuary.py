"""
Amber Estuary, after the cold river mouths of the far north in autumn. A cape of tundra and golden larch, whole and dry at every tide,
is cut open from the west by one broad river mouth. At Ebb the mouth is a plain of grey mud with creeks, bars and a few pools, and the
sea freezes in the narrow gate between the capes. At Flood the ice breaks and the mouth is one large sheet of water.

How ships and tanks both get everywhere: all harbours lie on the outer coast, in bays and two long rias, and the sea runs around the
cape in the north, west and south. Tanks have a ring road that no tide covers, over one bridge in the east, and at Ebb the short ways
across the mud and over the ice. At Flood ships sail into the mouth, and through the old marsh valley behind the eastern bases.
"""
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "estuary"
WIDE, HIGH = 1960, 1960
SEED = 6211
LOOK = {"sun": [-38, -52], "sun_colour": "ffe2b8", "sun_energy": 1.95, "sky_top": "6f8fae", "sky_horizon": "e2dccf", "exposure": 0.86, "saturation": 0.96, "snow": 0.0, "water": [0.80, 0.86, 0.80]}

# ---- The plan, drawn by hand, in metres ----

# The cape as if no river had ever cut it, and what the river and the tide took away.
CAPE = [(244, 826), (206, 762), (238, 690), (192, 618), (232, 538), (308, 492), (330, 416), (424, 372), (472, 296), (556, 262), (580, 190), (654, 170), (742, 218), (838, 164), (930, 208), (1010, 146), (1104, 184), (1180, 146), (1290, 200), (1372, 158), (1430, 210), (1446, 300), (1490, 356), (1536, 310), (1530, 220), (1570, 160), (1606, 110), (1700, 330), (1790, 350), (1826, 230), (1800, 120), (1880, 10), (1960, -190), (2440, -360), (2440, 2200),
        (1990, 2060), (1870, 1900), (1770, 1752), (1660, 1660), (1560, 1704), (1452, 1646), (1360, 1692), (1250, 1662), (1150, 1704), (1040, 1644), (930, 1690), (830, 1644), (720, 1676), (612, 1616), (556, 1560), (470, 1536), (424, 1456), (330, 1432), (306, 1350), (222, 1312), (256, 1230), (198, 1150), (240, 1070), (286, 1020), (420, 930)]
MOUTH = [(60, 806), (230, 836), (320, 818), (430, 832), (530, 806), (590, 740), (560, 660), (520, 596), (548, 524), (600, 508), (640, 560), (690, 610), (740, 600), (780, 540), (836, 500), (884, 516), (908, 580), (922, 640), (966, 672), (1024, 662), (1056, 622), (1060, 560), (1094, 516), (1150, 540), (1230, 514), (1270, 446), (1330, 424), (1384, 474), (1404, 540), (1376, 620), (1410, 700), (1384, 780), (1450, 832), (1430, 900),
         (1446, 970), (1400, 1040), (1352, 1086), (1376, 1150), (1436, 1204), (1462, 1290), (1400, 1366), (1310, 1388), (1250, 1330), (1170, 1304), (1090, 1340), (1040, 1400), (960, 1430), (880, 1400), (840, 1322), (770, 1292), (690, 1322), (610, 1350), (560, 1300), (600, 1210), (560, 1110), (450, 1050), (310, 1050), (210, 1030), (60, 1056)]
# The river comes down from the hills in the east in braids: x, z, half the width.
RIVER = [(2300, 690, 22), (2060, 770, 24), (1880, 846, 26), (1760, 880, 34), (1640, 884, 25), (1500, 902, 22), (1420, 936, 34), (1330, 984, 44)]
# The deep channel in the mud, and pools that no Ebb empties: x, z, half the width; x, z, radius, depth.
CHANNEL = [(20, 930, 90), (200, 936, 84), (330, 934, 70), (470, 976, 50), (610, 1020, 42), (750, 1072, 36), (900, 1098, 38), (1080, 1076, 34), (1200, 1034, 32), (1300, 1000, 28)]
POOLS = [(680, 880, 44, 5), (742, 794, 50, 6), (856, 736, 46, 5), (1010, 742, 42, 5), (1120, 800, 48, 6), (1290, 640, 44, 5), (640, 700, 40, 5), (1300, 1190, 50, 6), (900, 1240, 40, 5), (640, 1160, 40, 5)]
# Gravel bars across the channel where tanks wade at Ebb: x, z, half the width.
FORDS = [[(650, 980, 40), (700, 1050, 24), (680, 1130, 44)], [(880, 1010, 50), (826, 1084, 20), (780, 1160, 40)], [(980, 1020, 36), (1030, 1086, 38), (1020, 1170, 60)], [(1120, 990, 44), (1196, 1050, 18), (1240, 1120, 34)], [(1230, 930, 30), (1290, 1010, 34), (1300, 1090, 50)], [(1450, 830, 30), (1446, 920, 22), (1420, 1000, 36)], [(1690, 800, 40), (1690, 880, 34), (1700, 970, 40)]]
# Where the sea freezes at Ebb, and leads in it that stay open: x, z, half the width.
FROZEN = [(128, 700), (170, 812), (330, 790), (520, 850), (600, 930), (640, 1010), (580, 1070), (420, 1080), (230, 1080), (160, 1150), (112, 1080), (140, 950), (104, 830)]
LEADS = [[(100, 1000, 9), (190, 976, 7), (270, 992, 3)], [(360, 880, 3), (440, 906, 7), (520, 930, 4)], [(210, 870, 4), (290, 890, 6), (340, 940, 3)]]
# The old valley behind the eastern bases, a marsh that only the Flood covers: x, z, half the width.
MARSH = [(1688, 560, 34), (1744, 660, 46), (1764, 770, 54), (1750, 880, 60), (1768, 1000, 54), (1748, 1110, 46), (1700, 1220, 34)]
# The two rias, wider here and narrower there: x, z, half the width.
RIAS = [[(1664, 640, 36), (1716, 570, 44), (1738, 480, 74), (1714, 390, 60), (1684, 280, 38), (1682, 180, 44), (1660, 80, 70), (1650, -60, 110)], [(1654, 1186, 36), (1710, 1260, 42), (1738, 1360, 72), (1706, 1460, 58), (1690, 1560, 36), (1716, 1660, 46), (1700, 1770, 72), (1690, 1920, 110)]]
# Islands in the mouth. The first is the rock of the old shipyard.
ISLANDS = [[(872, 912), (886, 846), (962, 806), (1050, 822), (1096, 884), (1078, 962), (1010, 1010), (920, 984)], [(480, 896), (522, 852), (590, 862), (626, 920), (576, 954), (508, 946)], [(1250, 914), (1286, 856), (1354, 844), (1400, 876), (1384, 924), (1336, 954), (1276, 950)], [(898, 1238), (950, 1190), (1040, 1196), (1130, 1166), (1200, 1140), (1270, 1172), (1284, 1230), (1210, 1266), (1120, 1250), (1030, 1290), (936, 1296)],
           [(684, 906), (750, 862), (836, 872), (862, 926), (806, 990), (726, 980)], [(1120, 706), (1170, 636), (1250, 624), (1316, 672), (1296, 742), (1204, 776)], [(684, 1196), (736, 1128), (830, 1136), (858, 1200), (796, 1246), (716, 1246)], [(676, 700), (736, 652), (812, 660), (828, 716), (756, 740)]]
# The crests of the hills: x, z, height, half the width. Nobody drives over them.
CRESTS = [
    [(560, 330, 11, 28), (610, 290, 15, 34), (640, 250, 10, 22)], [(300, 560, 11, 22), (340, 580, 9, 18)], [(884, 230, 9, 22), (950, 256, 15, 36), (1030, 226, 18, 40), (1090, 240, 11, 24)], [(1010, 230, 15, 34), (1000, 280, 10, 20)], [(1360, 236, 12, 30), (1410, 270, 17, 40), (1450, 330, 14, 34)], [(1410, 270, 14, 36), (1480, 250, 11, 28), (1530, 280, 9, 20)], [(1600, 560, 9, 16)] * 2,
    [(1870, 40, 15, 60), (1900, 150, 20, 74), (1980, 220, 21, 80), (2090, 230, 17, 70)], [(1900, 150, 17, 60), (1850, 220, 12, 40)], [(1980, 220, 18, 60), (1960, 330, 16, 50), (1890, 400, 19, 60), (1870, 480, 12, 40)], [(2020, 480, 18, 80), (2110, 560, 21, 90), (2240, 540, 18, 80)], [(1930, 590, 13, 40), (2020, 640, 15, 50)], [(2110, 560, 17, 60), (2130, 660, 13, 50)],
    [(1890, 1050, 13, 40), (1930, 1130, 18, 56), (2020, 1160, 21, 74), (2140, 1120, 18, 70)], [(1930, 1130, 15, 46), (1860, 1230, 13, 40)], [(1900, 1360, 17, 56), (1970, 1430, 21, 76), (2080, 1450, 19, 80), (2200, 1520, 17, 80)], [(1970, 1430, 17, 54), (1890, 1530, 15, 46), (1850, 1610, 11, 34)], [(2020, 1650, 18, 70), (1940, 1740, 16, 56)],
    [(1366, 1560, 11, 26), (1420, 1530, 16, 36), (1500, 1550, 17, 40), (1540, 1610, 11, 26)], [(1420, 1530, 13, 32), (1440, 1590, 10, 22)], [(920, 1606, 9, 20), (984, 1590, 14, 32), (1040, 1610, 10, 24)], [(520, 1450, 9, 20), (570, 1490, 15, 34), (590, 1540, 10, 24)], [(290, 1290, 11, 20), (330, 1310, 9, 18)],
]
STARTS = [
    dict(name="Hoar Cape", high=6.8, edge=8, land=(404, 684), harbour=(300, 668), sea=(88, 560), front=(450, 660), channel=[(220, 650), (130, 610), (60, 560)], ramps=[[(430, 640), (466, 580), (496, 524)], [(446, 700), (500, 730), (556, 770)], [(410, 736), (424, 790), (430, 850)]]),
    dict(name="Amber Bay", high=7.2, edge=7, land=(734, 354), harbour=(696, 256), sea=(650, 60), front=(734, 410), channel=[(672, 170), (656, 90), (650, 30)], ramps=[[(684, 380), (630, 410), (572, 446)], [(748, 410), (766, 470), (780, 540)], [(790, 350), (850, 336), (910, 326)]]),
    dict(name="Larch Bay", high=7.5, edge=7, land=(1204, 350), harbour=(1244, 250), sea=(1276, 66), front=(1204, 404), channel=[(1262, 170), (1278, 90), (1280, 30)], ramps=[[(1148, 350), (1090, 336), (1030, 326)], [(1200, 404), (1190, 464), (1176, 540)], [(1260, 366), (1320, 396), (1390, 436)]]),
    dict(name="North Ria", high=7.0, edge=6, land=(1558, 676), harbour=(1664, 640), sea=(1722, 486), front=(1504, 664), channel=[(1716, 566), (1722, 470), (1704, 380), (1684, 280), (1680, 170), (1660, 70), (1656, -60)], ramps=[[(1530, 620), (1494, 560), (1460, 500)], [(1500, 690), (1440, 710), (1370, 730)], [(1552, 736), (1530, 790), (1506, 850)]]),
    dict(name="South Ria", high=7.3, edge=8, land=(1552, 1150), harbour=(1654, 1186), sea=(1724, 1346), front=(1500, 1160), channel=[(1710, 1262), (1724, 1360), (1702, 1460), (1690, 1560), (1714, 1660), (1698, 1770), (1690, 1920)], ramps=[[(1544, 1092), (1520, 1030), (1504, 966)], [(1494, 1150), (1440, 1140), (1370, 1120)], [(1520, 1204), (1480, 1266), (1450, 1340)]]),
    dict(name="Peat Bay", high=6.6, edge=10, land=(1214, 1486), harbour=(1252, 1590), sea=(1284, 1776), front=(1214, 1430), channel=[(1270, 1670), (1284, 1750), (1284, 1810)], ramps=[[(1268, 1462), (1330, 1440), (1390, 1410)], [(1204, 1430), (1194, 1370), (1186, 1296)], [(1156, 1488), (1090, 1500), (1030, 1514)]]),
    dict(name="Heather Bay", high=6.3, edge=12, land=(742, 1494), harbour=(690, 1592), sea=(646, 1776), front=(750, 1440), channel=[(664, 1670), (650, 1750), (646, 1810)], ramps=[[(800, 1498), (860, 1510), (930, 1516)], [(750, 1436), (766, 1376), (770, 1300)], [(690, 1470), (640, 1434), (580, 1410)]]),
    dict(name="Snow Goose Cape", high=6.6, edge=9, land=(408, 1168), harbour=(304, 1188), sea=(90, 1300), front=(456, 1160), channel=[(222, 1210), (130, 1250), (60, 1300)], ramps=[[(430, 1220), (470, 1276), (506, 1336)], [(460, 1150), (510, 1130), (570, 1100)], [(412, 1108), (420, 1060), (424, 1000)]]),
]
# Places for a second base: x, z, radius.
HEADS = [(474, 470, 42), (560, 470, 34), (960, 344, 42), (1420, 446, 42), (1440, 1420, 44), (980, 1524, 40), (520, 1370, 42), (620, 1390, 36), (1610, 800, 34), (1600, 1010, 36), (1840, 720, 40), (1850, 880, 34)]
MEADOWS = [(776, 940, 90), (1220, 700, 90), (1190, 1200, 100), (770, 1190, 90), (756, 696, 80)]




def lay(p):
    """The plan above is drawn straight. The land leans, and the river swings through it in an S, so that no half looks like the other."""
    px, pz = p[:2]
    return (px + 0.13 * (pz - 920), pz + 60 + 84 * math.sin((px - 180) / 1600 * math.tau), *p[2:])


def lay_all(q):
    """The same for every place in lists of places; numbers, names and (edge, share) stay."""
    if isinstance(q, dict):
        return {k: v if k in ("gates", "breaches") and len(v[0]) == 2 and v[0][0] < 20 else lay_all(v) for k, v in q.items()}
    if isinstance(q, tuple) and len(q) > 1 and all(isinstance(v, (int, float)) for v in q):
        return lay(q)
    if isinstance(q, tuple) and len(q) > 1 and isinstance(q[0], str):
        return tuple(lay_all(v) for v in q)
    return [lay_all(v) for v in q] if isinstance(q, list) else q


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


DECK = 3.72
BRIDGES = [("Raftsmen's Bridge", (1506, 870), (1498, 934))]
ROADS = [
    [(430, 640), (466, 580), (496, 524), (530, 476), (572, 446), (630, 410), (684, 380)], [(790, 350), (850, 336), (910, 326), (970, 330), (1030, 326), (1090, 336), (1148, 350)], [(1260, 366), (1320, 396), (1390, 436), (1430, 466), (1460, 500), (1494, 560), (1530, 620)], [(1552, 736), (1530, 790), (1508, 850), (1506, 870)],
    [(1498, 934), (1504, 966), (1520, 1030), (1544, 1092)], [(1520, 1204), (1480, 1266), (1450, 1340), (1424, 1380), (1390, 1410), (1330, 1440), (1268, 1462)], [(1156, 1488), (1090, 1500), (1030, 1514), (980, 1520), (930, 1516), (860, 1510), (800, 1498)], [(690, 1470), (640, 1434), (580, 1410), (540, 1380), (506, 1336), (470, 1276), (430, 1220)],
    [(748, 410), (766, 470), (790, 560), (860, 640), (920, 740), (960, 820)], [(1200, 404), (1190, 464), (1160, 560), (1080, 660), (1040, 760), (1030, 826)], [(1500, 690), (1440, 710), (1370, 730), (1330, 780), (1326, 826)], [(1494, 1150), (1440, 1140), (1360, 1080), (1240, 1020), (1090, 950)],
    [(1204, 1430), (1194, 1370), (1130, 1300), (1060, 1250)], [(750, 1436), (766, 1376), (850, 1300), (950, 1240)], [(460, 1150), (510, 1130), (600, 1090), (690, 1070), (800, 1060), (880, 980)], [(446, 700), (500, 730), (580, 780), (680, 820), (790, 850), (880, 890)],
]
# Hamlets of log houses: x, z, how many, how far they spread; and woods of larch: x, z, radius.
VILLAGES = [(520, 330, 8, 32), (330, 480, 6, 28), (860, 420, 7, 32), (1100, 260, 6, 26), (1080, 420, 8, 34), (1340, 330, 7, 30), (1500, 250, 6, 30), (1420, 560, 6, 26), (1600, 480, 7, 30), (1620, 830, 6, 26), (1590, 960, 8, 32), (1460, 1240, 6, 26), (1620, 1330, 7, 32), (1330, 1500, 6, 28), (1110, 1410, 8, 34), (1070, 1560, 6, 28), (860, 1420, 8, 34), (840, 1590, 7, 30), (480, 1500, 6, 28), (380, 1370, 7, 30), (560, 1330, 6, 26), (780, 930, 4, 24), (1190, 1200, 5, 26), (1220, 700, 4, 24)]
WOODS = [(520, 400, 60), (610, 350, 66), (360, 460, 50), (840, 250, 54), (930, 260, 56), (1060, 290, 50), (1390, 340, 80), (1500, 420, 64), (1580, 300, 70), (1560, 520, 50), (1630, 780, 40), (1590, 1290, 60), (1500, 1450, 80), (1620, 1500, 90), (1360, 1590, 54), (1090, 1600, 60), (900, 1580, 60), (560, 1500, 66), (460, 1430, 54), (640, 1360, 40), (340, 1400, 44), (1850, 760, 70), (1860, 960, 60), (1880, 1200, 100), (1860, 400, 110), (1840, 640, 60), (1860, 1500, 100), (780, 660, 40), (770, 1210, 40), (1210, 690, 36), (1190, 1190, 36)]
LIGHTS = [(230, 770), (250, 1090), (1560, 230), (1600, 1650)]
WRECKS = [(700, 730, 0.7, 1.0), (1180, 860, 2.4, 1.1), (900, 1180, 1.2, 1.0), (1330, 1120, 5.4, 1.0), (590, 1010, 0.4, 1.1), (1060, 720, 3.6, 0.9)]
# The new yard on the southern shore: what stands there, where, and how it is turned.
YARDS = [("yard-hull", (906, 1452), 0.25), ("yard-crane", (926, 1456), 3.4), ("yard-shed", (870, 1462), 0.15), ("yard-hull", (1100, 1398), 0.9), ("yard-shed", (1128, 1424), 0.5), ("yard-crane", (1372, 916), 0.6)]
FORTS = [
    dict(name="Old Shipyard", style="yard", great=True, floor=8.0, corners=[(894, 910), (906, 858), (966, 826), (1040, 836), (1076, 884), (1062, 950), (1006, 988), (930, 968)], gates=[(1, 0.5), (3, 0.5), (6, 0.5)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=12, seed=4, free=[(984, 906, 13)], extra=[("yard-hull", (940, 930), 0.45), ("yard-crane", (962, 938), 0.45), ("yard-shed", (1040, 888), 1.3)]),
    dict(name="Pilot Battery", style="yard", kind="battery", to=(200, 930), great=False, floor=5.6, corners=[(510, 910), (528, 874), (576, 876), (588, 916), (552, 940)], gates=[(2, 0.5)], breaches=[(552, 940)], skirt=11, seed=2, free=[(552, 906, 17)]),
    dict(name="Raft Tower", style="yard", kind="tower", great=False, floor=6.4, corners=[(966, 606), (992, 574), (1038, 584), (1046, 624), (994, 638)], gates=[(978, 590)], breaches=[(1020, 634)], skirt=10, seed=6, free=[(1008, 606, 13)]),
    dict(name="Ropewalk Fort", style="yard", great=False, floor=5.8, corners=[(1280, 906), (1302, 870), (1348, 876), (1352, 920), (1310, 934)], gates=[(1, 0.5)], breaches=[(3, 0.5)], skirt=11, seed=3, free=[(1318, 902, 13)]),
    dict(name="Tar Kiln Ruin", style="yard", kind="ruin", great=False, floor=5.2, corners=[(926, 1242), (958, 1214), (1002, 1224), (1008, 1262), (974, 1278), (936, 1272)], gates=[(1, 0.5)], breaches=[(4, 0.5)], skirt=11, seed=5, free=[(966, 1246, 13)]),
]


CAPE, MOUTH, RIVER, CHANNEL, POOLS, FORDS, FROZEN, LEADS, MARSH, ISLANDS, CRESTS, STARTS, HEADS, MEADOWS, RIAS, BRIDGES, ROADS, VILLAGES, WOODS, LIGHTS, WRECKS, YARDS, FORTS = (
    lay_all(q) for q in (CAPE, MOUTH, RIVER, CHANNEL, POOLS, FORDS, FROZEN, LEADS, MARSH, ISLANDS, CRESTS, STARTS, HEADS, MEADOWS, RIAS, BRIDGES, ROADS, VILLAGES, WOODS, LIGHTS, WRECKS, YARDS, FORTS))
for number, start in enumerate(STARTS):
    start["shape"] = knoll(number, start)


def bent(w, seed, *steps):
    bx, bz = w.x, w.z
    for n, (size, far) in enumerate(steps):
        bx, bz = bx + far * noise(w.x, w.z, size, seed + 2 * n), bz + far * noise(w.x, w.z, size, seed + 2 * n + 1)
    return bx, bz


def shores(bx, bz):
    """Metres inside the land, above 0 on the cape and the islands: with the mouth cut out, and the cape alone."""
    cape, mouth = area(bx, bz, CAPE), area(bx, bz, MOUTH)
    isle = np.maximum.reduce([area(bx, bz, line) for line in ISLANDS])
    return np.maximum(np.minimum(cape, -mouth), isle), cape, mouth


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
    # ---- Hills, on the coarse grid, and the rain on them ----
    coast, _, _ = shores(*bent(c, SEED + 10, (170, 30), (62, 20), (24, 8)))
    keep = np.full(c.shape, 9999, np.float32)                       # metres to the nearest road, base or river
    for line in ROADS:
        keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 20)
    for s in STARTS:
        keep = np.minimum(keep, np.hypot(c.x - s["land"][0], c.z - s["land"][1]) - 136)
        for line in s["ramps"]:
            keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 40)
        keep = np.minimum(keep, near_line(c.x, c.z, curve([s["harbour"], *[q[:2] for q in s["channel"]]], 8))[0] - 48)
    keep = np.minimum(keep, -widest(c.x, c.z, [RIVER, MARSH, *RIAS]) - 14)
    for px, pz, reach in HEADS:
        keep = np.minimum(keep, np.hypot(c.x - px, c.z - pz) - reach - 12)
    spur = noise(c.x, c.z, 44, SEED + 31, 3)
    top, rock = np.zeros(c.shape, np.float32), np.full(c.shape, -999, np.float32)
    bx, bz = bent(c, SEED + 32, (70, 16), (28, 7))
    for line in CRESTS:
        cv = curve(line, 6)
        far, at, _ = near_line(bx, bz, cv)
        half = along(cv, at, 3) * (1 + 0.35 * spur)
        inside = np.minimum(np.minimum(half - far, keep), coast - 4 + 5 * spur)
        up = np.clip(inside / np.maximum(half, 8), 0, 1)
        top, rock = np.maximum(top, along(cv, at, 2) * (0.35 * up + 0.65 * up ** 1.3) * step(0, 4, inside)), np.maximum(rock, inside)
    top = top * (0.86 + 0.3 * ridges(*bent(c, SEED + 40, (50, 14)), 44, SEED + 41, octaves=3))
    base = np.interp(coast, [-10, 0, 10, 26, 60, 120], [-1, 0.6, 2.0, 3.3, 4.2, 4.9]) + 0.7 * noise(c.x, c.z, 90, SEED + 33, 3) * step(14, 50, coast)
    worn = erode(np.where(coast > 0, base + top, np.maximum(0.05 * coast, -5)), times=18, strong=0.006, soft=np.where(rock > 0, 0.8, 0.15), creep=0.02, fill=np.where(rock > 2, 0.0, 0.9), rise=0.35 * top)
    lines = streams(c, worn, 14000, wander=9, seed=SEED + 34)

    # ---- The same on the fine grid ----
    coast, cape, mouth = shores(*bend(w, SEED + 10, (170, 30), (62, 20), (24, 8), (9, 3)))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    height, rock = finer(w, worn, 1.6), finer(w, rock, 1.0)
    height = height + step(2, 12, rock) * (1.6 * (ridges(x, z, 26, SEED + 35, octaves=3) - 0.6) + 0.3 * small)
    # Shores: low bluffs of peat at the open sea with a beach of shingle, soft banks of silt in the mouth.
    flatter = np.clip(1.0 + 0.5 * large + 0.6 * middle, 0.45, 1.9)
    open_sea = np.interp(coast / flatter, [-26, -12, -4, 3, 9, 13, 24, 42], [-1.6, -0.8, -0.1, 0.8, 1.5, 3.1, 3.7, 4.0])
    silt = np.interp(coast / flatter, [-26, -12, -3, 6, 14, 24, 34, 46], [0.75, 0.9, 1.1, 1.5, 2.2, 3.2, 3.6, 3.9])
    inner = step(-24, 12, mouth + 20) * step(60, 150, x + 10 * middle)
    shore = mix(open_sea, silt, inner) + 0.10 * small
    height = np.where(coast < 50, mix(shore, height, np.maximum(step(24, 50, coast), step(0, 9, rock) * step(2, 12, coast))), height)

    # ---- The sea, and the mud of the mouth ----
    away = -coast
    deep = np.interp(away, [0, 30, 60, 100, 180, 320], [-0.8, -1.7, -3.0, -4.8, -6.4, -8.0]) - 0.8 * large
    height = np.where(coast < -8, mix(height, deep, step(-8, -26, coast) * (1 - inner)), height)
    bars = noise(x, z, 74, SEED + 47, 4, stretch=2.6, turn=8)                                 # the tide draws the bars out along its way
    mud = 0.62 + 0.26 * large + 0.34 * bars + 0.10 * middle + 0.05 * small + 0.35 * step(70, 20, away)
    bed = np.clip(mud, 0.15, 1.5) + 0.03 * noise(x, z, 5, SEED + 48, 2, stretch=4, turn=70)
    height = np.where(coast < -4, mix(height, bed, step(-4, -22, coast) * inner), height)

    # ---- The old valley, the river and its channel ----
    bx, bz = bend(w, SEED + 50, (80, 16), (30, 8), (11, 3))
    ria = widest(bx, bz, RIAS)
    height = np.where(ria > -30, mix(height, np.minimum(height, np.interp(ria, [-30, -14, -4, 4, 14, 30, 60], [4.0, 3.0, 0.9, -0.9, -2.6, -3.8, -6.0]) + 0.15 * small), step(-30, -16, ria)), height)
    marsh = np.where(ria > 6, -99, widest(bx, bz, [MARSH]))
    low = np.interp(marsh, [-26, -12, 0, 14, 40], [3.9, 3.2, 1.9, 1.35, 1.0]) + 0.14 * middle + 0.12 * small
    height = np.where(marsh > -26, mix(height, np.minimum(height, low), step(-26, -14, marsh)), height)
    bx, bz = bend(w, SEED + 56, (120, 24), (44, 11), (15, 4))
    river = widest(bx, bz, [RIVER])
    braid = step(0.10, 0.34, noise(x, z, 34, SEED + 58, 3, stretch=2.4, turn=-14)) * step(16, 22, river + 6 * middle)
    water = np.interp(river, [-20, -8, 0, 8, 20], [3.6, 2.2, 0.7, -0.35, -0.9]) + 0.12 * small
    height = np.where(river > -20, mix(height, np.minimum(height, water), step(-20, -10, river) * step(10, 0, rock)), height)
    height = np.maximum(height, mix(height, 0.55 + 0.2 * small, braid * (river > 0)))
    channel = widest(bx, bz, [CHANNEL])
    hollow = np.interp(channel, [-26, -10, 0, 10, 26, 60], [0.6, 0.2, -0.5, -2.2, -4.2, -6.0]) - 0.4 * large
    height = np.where((channel > -26) & (coast < 2), mix(height, np.minimum(height, hollow), step(-26, -8, channel) * step(2, -8, coast)), height)
    pool = np.full(w.shape, -999, np.float32)
    for px, pz, radius, down in POOLS:
        lean = 0.5 * math.sin(px)                                   # drawn out along the current, with bays and tongues of mud
        u, v = (bx - px) * math.cos(lean) + (bz - pz) * math.sin(lean), (bz - pz) * math.cos(lean) - (bx - px) * math.sin(lean)
        k = radius * (1 + 0.55 * bars) + 0.42 * radius * noise(x, z, 30, SEED + 57, 3) - np.hypot(u * 0.74, v * 1.22)
        height = np.where(coast < -4, mix(height, np.minimum(height, -down * np.interp(k, [-12, 0, 12, 30], [0.0, 0.14, 0.40, 1.0]) + 0.3 * middle), step(-14, 0, k) * step(-4, -16, coast)), height)
        pool = np.maximum(pool, k)

    # ---- Creeks: the mud drains into the channel, the marsh into the river ----
    flats = (coast < 4) & (inner > 0.5) & (height > 0.0) | (marsh > 2) & (height < 2.2) & (height > 0)
    run = creeks(w, flats, (height <= 0.0), SEED + 71, wild=2.0, size=19)
    cut = carve(run, 260, 1.7, 1.15, power=0.40, most=7, soft=0.8) * flats
    ford = np.full(w.shape, -999, np.float32)
    fx, fz = bend(w, SEED + 60, (70, 20), (28, 11), (10, 3.5))
    ford = widest(fx, fz, FORDS)
    height = height - cut * step(6, -6, ford)
    gravel = 0.16 + 0.12 * middle + 0.10 * small
    height = np.where(coast < 12, np.maximum(height, mix(height, gravel, step(-10, 6, ford))), height).astype(np.float32)

    # ---- Brooks ----
    dry = height
    height, brook = carve_streams(w, height, lines, wide=0.015, least=1.2, most=6, deep=0.7, bank=6, mouth=2.0, below=-0.2)
    height = mix(height, dry, np.maximum(step(-2, 6, rock), step(4, -4, coast)))
    foot = to_edge((rock + 1.2 * small + 1.5 * middle > 0) & (coast > 3))
    height = height + (3.0 + large) * step(-0.4, 3.4 + small, foot) * step(60, 18, foot)
    height = np.where(height > 17, 17 + 8.6 * np.tanh((height - 17) / 11), height).astype(np.float32)

    # ---- Bases, second bases, roads, the bridge and the forts ----
    road = np.full(w.shape, 999, np.float32)
    bx, bz = bend(w, SEED + 200, (70, 7), (24, 2.2), (9, 0.6))
    for line in ROADS:
        road = np.minimum(road, near_line(bx, bz, curve(line))[0])
    ring = np.minimum.reduce([near_line(bx, bz, curve(line))[0] for line in ROADS[:8]])      # the first eight are the ring road, which no tide covers
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    for px, pz, radius in HEADS:
        k = step(radius + 18, radius, np.hypot(x - px, z - pz) + 9 * noise(x, z, 60, SEED + 182, 3)) * (1 - r["ramp"]) * (1 - r["basin"]) * step(-6, -16, river)
        height = np.maximum(height, mix(height, 3.95 + 0.15 * middle, k)).astype(np.float32)
    meadow = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in MEADOWS])
    height = np.maximum(height, mix(height, 3.8 + 0.25 * middle + 0.15 * large, step(9, 24, coast + 4 * middle) * step(12, -12, meadow))).astype(np.float32)
    for name, (px, pz), turn in YARDS:
        height = mix(height, 4.0, step(32 if name != "yard-crane" else 16, 20 if name != "yard-crane" else 7, np.hypot(x - px, z - pz) + 3 * middle)).astype(np.float32)
    even, on = blur(height, 8), step(6, 3.4, road) * (coast > 3) * step(0, -3, foot) * step(-6, -12, river)
    height = mix(height, even, on * (1 - r["ramp"]) * (1 - r["top"]))
    height = np.maximum(height, mix(height, 3.7 + 0.1 * middle, step(30, 13, ring + 4 * middle) * step(-2, -9, river) * (1 - r["basin"]))).astype(np.float32)
    for _, a, b in BRIDGES:
        u, v = np.array(b, float) - a, np.array(a, float)
        long_ = float(np.hypot(*u))
        u = u / long_
        ahead, side = (x - v[0]) * u[0] + (z - v[1]) * u[1], np.abs((x - v[0]) * u[1] - (z - v[1]) * u[0])
        end = np.maximum(-ahead, ahead - long_)                     # metres onto the bank, on either side
        height = mix(height, DECK, step(15, 10, side) * step(-3, 0, end) * step(40, 22, end))
        height = np.where((end < -4) & (side < 18), np.minimum(height, np.interp(-end, [4, 12, 20], [2.2, 0.4, -0.7])), height)
    height = height.astype(np.float32)
    keep = np.full(w.shape, 999, np.float32)
    for f in FORTS:
        keep = np.minimum(keep, -area(x, z, f["corners"], soft=False))
    clear = step(14, 26, coast) * (r["basin"] < 0.02) * step(-7, -14, r["base"]) * step(0.3, 0.02, r["ramp"]) * step(8, 15, road) * step(12, 22, keep) * step(-3, -8, brook) * step(-14, -22, river) * step(-14, -24, marsh) * step(-14, -24, ria)
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    heads = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in HEADS])
    wood = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (60, 22), (22, 9), (8, 3))
    for px, pz, radius in WOODS:
        wood = np.maximum(wood, radius - np.hypot(bx - px, bz - pz))
    forest = step(-2, 5, wood) * clear * (near + 6 * middle > 140) * (heads > 5) * (foot < 6)
    r["built"], r["way"], r["level"], r["court"], r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        for k in ("built", "way", "level"):
            r[k] = np.maximum(r[k], out[k])
        r["court"] |= out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    # Around the gap in the wall of a small fort the sea comes up to the stones, so nobody walks there along the wall at Flood.
    for f, plan_ in zip(FORTS[1:], r["forts"][1:]):
        px, pz = plan_["breaches"][0][:2]
        far, wall = np.hypot(x - px, z - pz) + 3 * small, -area(x, z, f["corners"], soft=False)
        most = np.maximum(np.interp(far, [12, 20, 40, 54], [6.0, 1.1, 1.1, 5.0]), 0) + 0.12 * small
        gate = np.minimum.reduce([np.hypot(x - g[0], z - g[1]) for g in plan_["gates"]])
        height = np.where((wall > 0) & (gate > 26) & (r["way"] < 0.05) & (r["built"] == 0) & ~r["court"] & (far < 54), np.minimum(height, most), height)
    # The ice of the gate hangs on the ground at the shore and breaks there at every tide. Leads stay open.
    ragged = 9 * noise(x, z, 46, SEED + 61, 3) + 5 * noise(x, z, 10, SEED + 62, 2)
    bx, bz = bend(w, SEED + 63, (40, 9), (12, 3.5))
    lane = np.minimum.reduce([near_line(x, z, curve([s["harbour"], *[q[:2] for q in s["channel"]]]))[0] for s in STARTS])
    ice = step(-0.45, -0.80, height + 0.12 * small) * step(-1, 5, area(x, z, FROZEN) + ragged) * step(0, -2, widest(bx, bz, LEADS)) * step(40, 50, lane + ragged) * (r["basin"] < 0.02)
    r.update(height=np.minimum(height, 26.5).astype(np.float32), ice=ice.astype(np.float32), coast=coast, mouth=mouth, inner=inner.astype(np.float32), rock=rock, foot=foot, large=large, middle=middle, small=small, bars=bars, pool=pool, river=river, brook=brook, marsh=marsh, ford=ford, channel=channel, cut=cut,
             forest=forest.astype(np.float32), road=road, clear=clear, near=near, braid=(braid * (river > 0)).astype(np.float32))
    return w, r


# The ground of each base: frozen gravel, cinders, ochre heath, sawdust, clay, peat, moss, sand.
GROUNDS = [("8d8a80", "a39d90", "7a6c4c"), ("6a625a", "7f7568", "8a7448"), ("94703e", "a88650", "7c5a3a"), ("a88c60", "bba278", "7e6c48"), ("8a7462", "9c8874", "85683c"), ("5e4a3a", "75604a", "86703e"), ("7c7c4c", "918c5c", "8c5a3a"), ("b0a286", "c0b498", "8e8050")]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    lean = slope(blur(h, 1.0))
    one = np.ones((*h.shape, 1), np.float32)
    # The open shore: dark sand and shingle.
    pic = lerp(c3("5c6058") * one, c3("a39a86"), step(-3.4, 0.6, h + 0.5 * middle))
    pic = lerp(pic, c3("7f7a70"), 0.7 * some(13, 121, -0.1, 0.4) * step(0.4, 1.2, h))
    pic = lerp(pic, c3("4c4a3a"), 0.6 * step(0.35, 0.05, np.abs(h - 1.9 - 0.25 * small)) * some(9, 128, -0.2, 0.4))
    # The mud: silver where it lies high and dries, brown and wet in the hollows, green with algae, rust where iron seeps out.
    m = lerp(c3("5e584e") * one, c3("989284"), step(0.1, 1.15, h + 0.12 * middle))
    m = lerp(m, c3("b4ab98"), 0.7 * step(0.12, 0.6, r["bars"]) * step(0.5, 1.0, h))
    m = m * (1 + 0.07 * noise(x, z, 5, SEED + 122, 2, stretch=4, turn=70))[..., None]
    m = lerp(m, c3("6b7046"), 0.75 * some(36, 123, 0.05, 0.42) * step(1.4, 0.9, h) * step(0.2, 0.6, h))
    m = lerp(m, c3("8e5c36"), 0.6 * some(26, 124, 0.24, 0.6))
    m = lerp(m, c3("3c3a32"), 0.75 * step(0.2, 0.8, r["cut"]))
    muddy = np.maximum(r["inner"] * step(6, -4, r["coast"]), step(-4, 6, r["marsh"])) * step(2.4, 1.9, h)
    pic = lerp(pic, m, muddy)
    # Salt marsh: a belt of glasswort, crimson in autumn, then yellow sedge. The old valley is all of it.
    belt = np.maximum(r["inner"], step(-24, -6, r["marsh"])) * step(1.05, 1.35, h + 0.25 * middle) * step(3.4, 2.7, h) * (1 - 0.8 * step(0.2, 0.7, r["cut"])) * mix(some(58, 144, -0.25, 0.10), 1, step(-24, -6, r["marsh"]))
    g = lerp(c3("8c3a30") * one, c3("b06a34"), step(1.5, 2.2, h + 0.5 * small))
    g = lerp(g, c3("b89a4e"), step(1.9, 2.7, h + 0.4 * middle))
    pic = lerp(pic, g, 0.88 * belt * some(12, 125, -0.5, -0.05))
    # Gravel of the river and the fords.
    stones = np.maximum(step(-12, -2, r["river"]) * step(2.4, 1.4, h), 0.9 * step(-6, 4, r["ford"]) * step(1.2, 0.5, h))
    pic = lerp(pic, lerp(c3("7d7a70") * one, c3("a8a294"), 0.5 + 0.8 * noise(x, z, 9, SEED + 126, 3)), 0.9 * stones)
    # The tundra: gold and rust, burgundy bearberry, pale lichen, and bogs in long strings across the slope.
    cover = step(2.5, 3.2, h + 0.35 * small + 0.25 * fine)
    g = lerp(c3("70623a") * one, c3("958250"), step(-0.5, 0.6, middle + 0.5 * small))
    g = lerp(g, c3("99763c"), 0.7 * some(150, 137, -0.1, 0.3))
    g = lerp(g, c3("a2532c"), 0.62 * some(74, 129, 0.08, 0.50))
    g = lerp(g, c3("74302c"), 0.60 * some(40, 130, 0.22, 0.6))
    g = lerp(g, c3("c2b78e"), 0.60 * some(19, 127, 0.26, 0.6))
    g = lerp(g, c3("6f7440"), 0.60 * some(62, 131, 0.12, 0.5))
    bog = some(150, 132, 0.10, 0.34) * step(-6, -14, r["foot"]) * step(20, 40, r["coast"]) * step(-4, -20, r["base"]) * (r["level"] < 0.02)
    sx, sz = bend(w, SEED + 133, (80, 26), (30, 9), (10, 2.5))
    string = np.abs(np.mod(sx * 0.42 + sz * 0.91, 13) / 13 - 0.5) * 2
    wet = lerp(c3("453c2e") * one, c3("5c5038"), string)
    g = lerp(g, lerp(wet, c3("a8783a"), step(0.42, 0.62, string)), 0.85 * bog)
    g = g * (1 + 0.18 * noise(x, z, 4.5, SEED + 134, 3))[..., None]
    pic = lerp(pic, g, cover)
    # Under the larches lie their needles.
    pic = lerp(pic, lerp(c3("9a6a24") * one, c3("c08e34"), 0.5 + 0.7 * small), 0.85 * r["forest"])
    # Hills: heath below, bare grey stone and scree on the steep sides, the first snow on top.
    hill = step(-2, 3, r["foot"])
    pic = lerp(pic, lerp(c3("6e4a30") * one, c3("8f7a4c"), 0.5 + 0.7 * small + 0.4 * middle), 0.75 * hill)
    bare = np.maximum(step(0.75, 1.2, lean + 0.2 * fine), 0.8 * step(12, 17, h + 3 * middle)) * (h > 1) * (1 - step(0.1, 0.5, r["ramp"])) * step(3, 0, r["base"])
    stone = lerp(c3("5c5852") * one, c3("8f8a80"), 0.5 + 0.7 * noise(x, z, 8, SEED + 135, 4, stretch=2, turn=20))
    stone = lerp(stone, c3("7a6a44"), 0.4 * some(14, 136, 0.1, 0.5))
    pic = lerp(pic, stone, 0.9 * bare)
    snow = 0.85 * step(20.5, 24.0, h + 5 * middle + 4 * small + 6 * noise(x, z, 14, SEED + 149, 4, stretch=3, turn=60)) * step(1.0, 0.45, lean + 0.3 * fine)
    pic = lerp(pic, c3("dfe2e2"), 0.9 * snow)
    # Bases.
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.4, 6.0, h)
    t = np.zeros_like(pic)
    who = np.stack([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]).argmin(0)
    for n, (a, b, d) in enumerate(GROUNDS):
        k = who == n
        t[k] = lerp(lerp(c3(a)[0, 0] * np.ones((int(k.sum()), 3), np.float32), c3(b)[0, 0], some(24, 138, -0.3, 0.3)[k]), c3(d)[0, 0], 0.8 * some(17, 139, 0.08, 0.40)[k])
    pic = lerp(pic, t, (0.15 + 0.62 * some(42, 143, -0.30, 0.30) * (0.6 + 0.4 * some(15, 145, -0.3, 0.2))) * yard)
    slab = lerp(c3("7c746a") * one, c3("979084"), some(9, 141, -0.4, 0.4))
    paved = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"])
    pic = lerp(pic, slab, (0.6 + 0.3 * r["court"]) * paved * step(1.0, 0.6, lean) * (1 - 0.35 * some(6, 146, 0.1, 0.5)))
    # Tracks of dark earth with two ruts.
    fade = step(20, -4, r["base"] + 9 * middle + 3 * small)
    way = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * step(2.0, 2.8, h) * fade, r["way"] * step(0.8, 1.4, h))
    pic = lerp(pic, lerp(c3("6d5a46") * one, c3("8c7860"), 0.5 + 0.5 * large), 0.9 * way)
    pic = lerp(pic, c3("4c3e30"), 0.5 * way * step(0.8, 0.2, np.abs(r["road"] - 1.6)))
    pic = lerp(pic, c3("85705a"), 0.55 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.06 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(cover=cover, muddy=muddy, belt=belt, stones=stones, bog=bog, hill=hill, bare=bare, snow=snow, way=way, yard=yard, paved=paved)
    return np.clip(pic, 0, 0.92).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("mud", share(more["muddy"]) > 0.5)
    is_("sand", (share(more["muddy"]) > 0.5) & (share(r["bars"]) > 0.22))
    is_("meadow", share(more["belt"]) > 0.5)
    is_("gravel", share(more["stones"]) > 0.5)
    is_("grass", (h > 2.8) & (share(more["cover"]) > 0.5))
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1))
    is_("packed", (share(more["yard"]) > 0.5) | (share(r["court"]) > 0.5))
    is_("forest", share(r["forest"]) > 0.5)
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("block", share(r["foot"]) > 4)
    is_("ice", share(r["ice"]) > 0.5)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, px, pz, size, turn, _ in houses(w, r):
        if min(px, pz) > 8 and px < WIDE - 8 and pz < HIGH - 8:
            row, column = int(pz // 2), int(px // 2)
            if name.startswith("yard"):
                cz, cx = np.mgrid[row - 12:row + 13, column - 12:column + 13] * 2 + 1.0
                kind[row - 12:row + 13, column - 12:column + 13][forts.covers(name, *forts.frame(turn, cx, cz, px, pz)) > 0] = KINDS.index("block")
                continue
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
    free = lambda px, pz: pick(r["road"], px, pz) > 7 and pick(r["base"], px, pz) < -9 and pick(r["ramp"], px, pz) < 0.02 and pick(r["level"], px, pz) < 0.02 and pick(r["foot"], px, pz) < -4 and pick(r["river"], px, pz) < -12
    for name, (px, pz), turn in YARDS:
        out.append((name, px, pz, 1.0, turn, 0.1))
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
BETWEEN = [("Lichen Vent", 0, 1, "any"), ("Bearberry Vent", 1, 2, "any"), ("Reindeer Vent", 2, 3, "any"), ("Bridge Vent", 3, 4, "any"), ("Sedge Vent", 4, 5, "any"), ("Bog Vent", 5, 6, "any"), ("Crowberry Vent", 6, 7, "any"), ("Ice Gate Vent", 7, 0, "any")]
MIDDLE = [("Shipyard Vent", (984, 906), "yard"), ("Battery Vent", (552, 906), "yard"), ("Tower Vent", (1008, 606), "yard"), ("Ropewalk Vent", (1318, 902), "yard"), ("Kiln Vent", (966, 1246), "yard"), ("Seal Pool Vent", (742, 794), "sea"), ("Herring Vent", (1657, 46), "sea"), ("Walrus Vent", (1622, 1772), "sea")]
WEAK = ["The wall fell towards the river in the south-east. At Ebb the mud leads up to it; at Flood it is a shore for hovercraft.", "The gap looks at the mud, dry at Ebb.", "The gap looks at the mud, dry at Ebb.", "The gap looks at the river, and only the Ebb opens the way to it.", "The gap looks at the mud in the south, dry at Ebb."]


def plan(w, r, h, kind):
    out = {"title": "Amber Estuary", "about": "A river mouth in the cold north. At low water tanks cross the mud and the ice.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [],
           "bridges": [{"name": n, "from": a, "to": b, "wide": 16, "deck": DECK} for n, a, b in BRIDGES],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["River mud", "Dry at low water, slow for tanks. Ships only at high water."], ["Sea ice", "It carries tanks at low water. When the sea rises it breaks."], ["Salt marsh", "The sea covers it at high water. Then ships sail there."], ["Larch forest", "Hides units. Slow, and no hovercraft."], ["Ring road", "Dry at every tide. Where fire breaks its bridge, ships get through."], ["Fortresses", "Each has a gap in its wall that opens at low water."]]}
    middle_ = [(name, lay(place), k) for name, place, k in MIDDLE]
    find = Finder(w, r, h, kind, out, STARTS, soft=("forest", "ice"))
    find.vents("home", "Home", 9, 36)
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.70)
    find.vents("field", "Heath", 27, 40, within=0.05)
    find.vents("flats", "Shore", 43, 42)
    find.between(BETWEEN)
    find.near(middle_)
    fort = lay((1318, 902))         # not on the road between starts 4 and 5: start 4 got half as much as the others there
    find.small &= np.hypot(find.land.x - fort[0], find.land.z - fort[1]) > 175
    find.salvage((40, 46, 52), [lay(q) for q in ((860, 700), (1100, 1000), (1240, 580), (900, 1180))])
    # Near their own bases. Without this start 4 had its vent where start 5 comes through the marsh and start 6 beside start 7, and both lost 20 of 24 duels there.
    find.finish(wish={3: (1743, 725), 5: (1400, 1270)})
    # A second place for the vents on the heath, last of all, so that nothing else moves: the seed chooses between the two for everybody.
    # The rias are too narrow for a second place at sea.
    find.take([p for v in out["vents"] + out["salvage"] for p in v["places"]] + [s["front"] for s in out["starts"]])
    more = find.own("field", 31, 40)
    for v in out["vents"]:
        if v["ground"] == "field" and v["start"] is not None:
            v["places"].append(more[v["start"]])
    return out


def ice(w, r):
    return r["ice"]


def stuff(w, r, more):
    """A map can have eight materials, so the snow on the hills is only painted."""
    share = {"gravel": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("mud", more["muddy"])
    lay("ripples", 0.7 * more["muddy"] * step(0.1, 0.4, r["bars"]))
    lay("gravel", more["stones"])
    lay("grass", 0.8 * more["belt"])
    lay("grass", more["cover"])
    lay("soil", np.maximum(0.55 * more["yard"], 0.7 * more["bog"]) * more["cover"])
    lay("forest", 0.85 * r["forest"])
    lay("rock", more["bare"])
    lay("gravel", 0.8 * more["way"])
    lay("paving", 0.7 * more["paved"])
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
    for _, (px, pz), _ in YARDS:
        near &= np.hypot(x - px, z - pz) > 25
    open_ &= near
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    outside = (x > WIDE - 60) | (x < 0) | (z < 0) | (z > HIGH)
    add("larch", np.where(open_, np.where(outside, 0.35, 0.85) * r["forest"], 0), 300000, (0.75, 1.9), 0.15, power=1.3, gap=5.2)
    add("pine", np.where(open_, 0.10 * r["forest"], 0), 200000, (0.8, 1.3), 0.15, gap=6)
    lone = (r["coast"] > 18) & (h > 3.2) & open_ & (r["foot"] < 8)
    add("larch", np.where(lone, 0.03 + 0.16 * step(0.05, 0.45, noise(x, z, 60, SEED + 302, 3)), 0), 160000, (0.45, 1.0), 0.15, gap=6)
    add("shrub-red", np.where(lone & (r["forest"] < 0.2), 0.08 + 0.55 * step(0.0, 0.4, noise(x, z, 34, SEED + 303, 3)), 0), 170000, (0.35, 0.95), 0.05, power=1.4, gap=2.4)
    add("reeds", np.where((r["more"]["belt"] > 0.5) & (h > 1.7) & open_, 0.5 * step(0.05, 0.4, noise(x, z, 26, SEED + 305, 3)), 0), 160000, (0.6, 1.1), 0.05, gap=2.2)
    steep = (slope(blur(h, 1.2)) > 0.55) & (h > 1.0) & (r["ramp"] < 0.02) & (r["base"] < -2) & (r["level"] < 0.02)
    add("boulder", np.where(steep, 0.06, 0) + np.where((r["foot"] > -7) & (r["foot"] < 1) & open_, 0.10, 0), 170000, (0.35, 1.1), 0.35, power=2, gap=2.6)
    add("boulder", np.where(lone & (x < WIDE), 0.10 * step(0.2, 0.5, noise(x, z, 44, SEED + 306, 3)), 0), 60000, (0.35, 0.9), 0.3, power=2.5, gap=4)            # what the ice sheet left behind
    add("stone", np.where((r["more"]["stones"] > 0.5) & near & (h > -0.3), 0.20, 0), 170000, (0.2, 0.7), 0.05, power=2.2)
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    for hx, hz, count, spread in VILLAGES:
        got = 0
        for _ in range(500):
            px, pz = hx + dice.normal(0, spread * 1.5), hz + dice.normal(0, spread * 1.5)
            if got < max(2, count // 2) and -4.5 < pick(h, px, pz) < 0.9 and pick(r["ice"], px, pz) < 0.1 and pick(r["basin"], px, pz) < 0.05 and pick(r["ford"], px, pz) < -8 and all(math.hypot(px - t[1], pz - t[2]) > 14 for t in all_[-6:]):
                put("trawler", px, pz, dice.uniform(0.7, 0.95), dice.uniform(0, 6.28))
                got += 1
    for name, hx, hz, *_ in houses(w, r):
        if name == "fishing-hut" and dice.random() < 0.4:
            put(dice.choice(["crates", "drums"]), hx + dice.uniform(6, 8), hz + dice.uniform(-5, 5), dice.uniform(0.6, 0.9), dice.uniform(0, 6.28), 0.05)
    for px, pz, turn, size in WRECKS:
        put("shipwreck", px, pz, size, turn, 0.8)
    return all_


CROWNS["larch"], CROWNS["shrub-red"] = (3.0, 9, "b5852c"), (4.0, 2, "7c3e2c")

if __name__ == "__main__":
    big.main(sys.modules[__name__])
