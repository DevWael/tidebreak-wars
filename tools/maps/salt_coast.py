"""
Salt Coast, after the desert coasts of Arabia and North Africa, but no single place. A tableland of sandstone and limestone, cut by
canyons and dry rivers, comes down to the sea in cliffs. Below it lies a great salt lake, which one narrow inlet joins to the sea: at Ebb a
white plain, the fastest and the most dangerous way across, at Flood a wide shallow sea. Everything that the wind has made shows the same
wind, from the north-west: long crests in the dune sea, crescents at its edge, and tongues of sand that climb the cliffs behind it.
For eight players around the lake, each with a harbour that is deep at every tide: bays outside, drowned valleys (sharms), and the deep
channel through the lake. Where ships and tanks have to cross each other's way there are sills: 1.15 m under water at Ebb, so that ships just
float over them (they need 1.10) and tanks just wade through (they manage 1.20).
"""
import math
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS

NAME = "salt-coast"
WIDE, HIGH = 1920, 1920
SEED = 907
WIND = (math.sqrt(0.5), math.sqrt(0.5))         # the way it blows: to the south-east
SILL = -1.15
LOOK = {"sun": [-46, -38], "sun_colour": "ffe4ba", "sun_energy": 2.25, "sky_top": "4f86b4", "sky_horizon": "ecdcbe", "exposure": 0.90, "saturation": 1.03, "water": [1.55, 1.10, 0.74]}

# ---- The plan, drawn by hand. x goes east, z goes south ----
SHORE = [(-80, 2700), (30, 2330), (95, 2150), (60, 1990), (150, 1890), (90, 1790), (120, 1700), (205, 1640), (172, 1580), (118, 1510), (180, 1440), (262, 1400), (236, 1310), (286, 1230), (250, 1150), (160, 1115), (108, 1045), (165, 985), (232, 940), (236, 870),
         (165, 822), (92, 775), (120, 690), (215, 640), (286, 580), (262, 500), (160, 455), (118, 370), (160, 290), (240, 268), (290, 212), (365, 230), (425, 305), (505, 330), (560, 288), (588, 225), (648, 186), (712, 225), (750, 262), (800, 245), (846, 180), (915, 160),
         (962, 215), (1050, 222), (1100, 236), (1122, 290), (1190, 330), (1275, 346), (1365, 325), (1418, 268), (1450, 195), (1530, 130), (1630, 118), (1722, 172), (1764, 260), (1728, 335), (1748, 400), (1700, 470), (1655, 545), (1702, 622), (1792, 668), (1804, 742),
         (1732, 802), (1700, 862), (1716, 932), (1790, 985), (1832, 1070), (1800, 1170), (1730, 1242), (1700, 1330), (1722, 1440), (1802, 1488), (1790, 1590), (1738, 1662), (1812, 1762), (1775, 1870), (1835, 1990), (1800, 2160), (1905, 2400), (1980, 2700)]
ISLETS = [(118, 168, 34), (70, 205, 16), (858, 74, 30), (1858, 560, 32), (1880, 1240, 24), (62, 1330, 26), (1500, 52, 20), (64, 628, 18)]          # old reefs that the sea has lifted: x, z, radius
SPIT = [(1448, 206, 24), (1380, 176, 17), (1300, 160, 14), (1225, 160, 13), (1170, 180, 15), (1150, 208, 11)]          # the current along the coast has built it; x, z, half the width
LAGOON = [(1132, 240), (1180, 200), (1260, 188), (1350, 200), (1410, 232), (1395, 285), (1330, 318), (1250, 325), (1180, 302)]
# Drowned valleys: x, z, half the width, depth
SHARMS = [[(10, 1575, 50, 5), (120, 1558, 36, 4), (215, 1590, 29, 3.4), (300, 1558, 30, 3), (378, 1566, 34, 2.6)], [(215, 1590, 20, 2.6), (252, 1652, 15, 2), (296, 1694, 7, 1)],
          [(1880, 1392, 54, 5), (1765, 1398, 34, 4), (1690, 1368, 29, 3.4), (1632, 1408, 31, 3), (1586, 1414, 34, 2.6)], [(1690, 1368, 20, 2.6), (1652, 1306, 15, 2), (1668, 1256, 7, 1)],
          [(1890, 452, 54, 5), (1775, 432, 36, 4), (1692, 466, 30, 3.4), (1622, 446, 32, 3), (1590, 456, 34, 2.8)], [(1692, 466, 18, 2.6), (1662, 520, 13, 1.8), (1622, 548, 7, 1)]]
# The way of the ships through the inlet and the lake to the harbour in the south
DEEP = [(735, 20, 80, 6), (722, 150, 44, 4), (738, 240, 30, 3.4), (762, 330, 27, 3.0), (784, 422, 26, 2.8), (762, 512, 27, 3.0), (778, 610, 36, 3.2), (842, 690, 62, 4.0), (880, 775, 72, 5), (850, 880, 44, 4.0), (834, 982, 28, 2.8),
        (862, 1075, 30, 3.0), (912, 1170, 44, 3.4), (902, 1280, 32, 3.0), (930, 1380, 32, 2.8), (928, 1462, 36, 2.6)]
SILLS = [(783, 422, 22), (834, 982, 24)]                                                                       # x, z, half the length
LAKE = [(690, 575), (665, 505), (652, 430), (688, 372), (756, 348), (818, 392), (812, 470), (842, 548), (940, 610), (1040, 600), (1120, 655), (1200, 700), (1238, 785), (1200, 862), (1110, 888), (1010, 872), (930, 890), (906, 962), (922, 1030), (990, 1066),
        (1064, 1096), (1124, 1160), (1116, 1245), (1066, 1330), (1012, 1420), (930, 1500), (850, 1450), (775, 1372), (715, 1290), (640, 1215), (610, 1120), (545, 1040), (516, 935), (570, 850), (542, 770), (590, 700), (632, 630)]
TABLES = [
    [(1165, 1185), (1180, 1090), (1250, 1036), (1360, 1012), (1462, 1026), (1556, 1012), (1650, 1060), (1690, 1140), (1650, 1225), (1572, 1262), (1482, 1268), (1404, 1330), (1336, 1378), (1262, 1392), (1202, 1340), (1190, 1250)],     # between the lake and the east coast
    [(1262, 1560), (1312, 1492), (1400, 1486), (1500, 1520), (1590, 1496), (1690, 1500), (1748, 1560), (1700, 1660), (1756, 1770), (1730, 1900), (1762, 2100), (1800, 2700), (1330, 2700), (1312, 2060), (1352, 1862), (1322, 1746), (1290, 1640)],
    [(1118, 1580), (1190, 1660), (1240, 1760), (1254, 1850), (1216, 1990), (1236, 2700), (664, 2700), (690, 2100), (640, 1910), (618, 1780), (606, 1690), (640, 1580), (706, 1506), (770, 1490), (812, 1540), (832, 1650), (892, 1712), (980, 1716), (1060, 1690), (1092, 1630)],
    [(212, 1740), (276, 1704), (352, 1692), (440, 1672), (506, 1720), (532, 1860), (560, 2050), (542, 2700), (120, 2700), (160, 2150), (196, 1960), (168, 1830)],
    [(1262, 560), (1332, 520), (1420, 540), (1478, 592), (1506, 690), (1490, 786), (1428, 852), (1340, 884), (1272, 852), (1262, 780), (1272, 690)]]
ROCK = [(912, 902), (984, 878), (1064, 902), (1076, 992), (1016, 1046), (928, 1030)]                          # under the great fortress
MESAS = [(566, 470, 34, 15), (612, 528, 16, 12), (540, 545, 12, 10), (880, 452, 30, 15), (930, 500, 14, 11), (1130, 560, 28, 15), (1082, 528, 12, 10), (680, 870, 24, 13), (728, 906, 11, 9), (1100, 782, 27, 14), (1056, 818, 11, 9),
         (672, 1128, 15, 11), (1092, 1500, 19, 14), (1070, 1540, 10, 10), (600, 1462, 15, 13), (400, 706, 15, 12), (1150, 1010, 20, 13), (1660, 700, 22, 14), (1700, 730, 11, 9), (300, 470, 20, 12), (1760, 1090, 16, 11), (196, 1190, 15, 11), (1620, 200, 24, 12)]     # x, z, radius, height
# Dry rivers: x, z, half the width of the floor, its height
WADIS = [[(1290, 2500, 40, 4.6), (1270, 2150, 34, 4.0), (1286, 1960, 28, 3.6), (1300, 1800, 25, 3.2), (1250, 1670, 25, 2.8), (1190, 1560, 27, 2.4), (1144, 1460, 32, 2.1), (1130, 1360, 38, 1.8), (1090, 1280, 48, 1.3)],
         [(1478, 1400, 30, 2.6), (1400, 1418, 22, 2.9), (1330, 1434, 17, 3.1), (1262, 1424, 22, 2.8), (1150, 1420, 30, 2.1)],
         [(1552, 990, 20, 3.4), (1506, 1092, 12, 3.6), (1428, 1140, 13, 3.6), (1352, 1186, 11, 3.4), (1266, 1192, 14, 2.8), (1140, 1210, 24, 1.8)],
         [(1660, 958, 38, 2.0), (1540, 950, 32, 2.6), (1420, 930, 30, 2.9), (1310, 944, 34, 2.5), (1210, 920, 40, 1.8), (1130, 890, 44, 1.2)],
         [(640, 2500, 36, 4.6), (612, 2100, 30, 3.9), (590, 1920, 24, 3.4), (566, 1780, 24, 3.0), (560, 1660, 28, 2.7), (480, 1604, 34, 2.1), (400, 1575, 38, 1.4)],
         [(985, 2500, 30, 4.6), (960, 2050, 24, 4.0), (930, 1880, 19, 3.6), (972, 1790, 17, 3.4), (950, 1710, 24, 3.0), (940, 1660, 34, 2.6)],
         [(1720, 1712, 12, 3.8), (1590, 1706, 12, 4.2), (1480, 1650, 13, 4.0), (1390, 1668, 14, 3.6), (1270, 1690, 20, 2.9)],
         [(1210, 762, 24, 1.9), (1290, 742, 13, 2.9), (1362, 706, 12, 3.3), (1392, 620, 12, 3.2), (1440, 510, 20, 2.8)],
         [(590, 1950, 14, 3.6), (680, 1880, 12, 4.0), (780, 1840, 12, 4.4), (850, 1870, 12, 4.4), (930, 1880, 16, 3.8)],
         [(150, 1880, 14, 2.6), (300, 1850, 11, 4.0), (420, 1880, 11, 4.2), (590, 1880, 18, 3.4)]]
DUNES = [[(300, 640), (340, 570), (430, 600), (520, 640), (556, 740), (510, 850), (490, 960), (540, 1080), (610, 1180), (660, 1310), (640, 1420), (560, 1440), (520, 1370), (450, 1310), (360, 1330), (300, 1290), (310, 1150), (380, 1080), (400, 960), (390, 830), (330, 760)],
         [(880, 360), (910, 520), (1000, 570), (1130, 480), (1250, 470), (1330, 460), (1300, 396), (1180, 372), (1130, 420), (1000, 440)]]
TONGUES = [[(560, 1500, 30), (610, 1570, 26), (668, 1632, 22), (722, 1686, 17), (770, 1730, 10)], [(664, 1400, 28), (712, 1460, 26), (760, 1520, 20), (796, 1570, 12)], [(1300, 460, 26), (1340, 508, 22), (1384, 562, 17), (1416, 604, 10)], [(1130, 1110, 24), (1180, 1138, 22), (1240, 1166, 16), (1290, 1190, 9)]]
CRESCENTS = [(690, 1300, 36), (738, 1352, 24), (640, 1450, 30), (566, 640, 30), (598, 586, 20), (600, 975, 22), (586, 1064, 34), (654, 1236, 25), (1370, 460, 32), (1412, 500, 22), (1180, 606, 27), (1010, 590, 30), (820, 545, 20), (430, 560, 26), (500, 1405, 21), (640, 730, 18), (700, 980, 17), (760, 1240, 16), (1230, 400, 19)]
REEFS = [[(1790, 560), (1836, 700), (1872, 790), (1826, 880), (1864, 1010), (1890, 1130), (1850, 1250)], [(200, 190), (110, 250), (60, 350), (80, 450), (150, 540), (62, 690), (36, 800)], [(330, 140), (430, 190), (520, 160), (600, 110)], [(800, 110), (920, 84), (1060, 100), (1170, 60), (1330, 90), (1440, 60)],
         [(50, 1060), (110, 1190), (180, 1290), (90, 1420)], [(1730, 60), (1830, 160), (1810, 300)], [(1850, 1500), (1820, 1640), (1880, 1800)], [(40, 1700), (60, 1830), (20, 1960)]]

STARTS = [
    dict(name="Lantern Cape", land=(452, 432), harbour=(430, 292), channel=[(415, 220), (400, 110), (390, 10)], sea=(405, 130), front=(512, 440), shape=[(382, 384), (420, 350), (500, 366), (544, 420), (520, 482), (450, 512), (380, 492), (358, 430)], ramps=[[(500, 425), (560, 410), (622, 412)], [(420, 480), (380, 540), (330, 590)]]),
    dict(name="Middle Bay", land=(1010, 312), harbour=(1006, 186), channel=[(1000, 110), (985, 0)], sea=(992, 90), front=(1010, 372), shape=[(920, 282), (1000, 250), (1076, 268), (1112, 322), (1092, 384), (1010, 402), (930, 390), (900, 332)], ramps=[[(940, 350), (880, 372), (826, 408)], [(1070, 370), (1100, 430), (1116, 490)]]),
    dict(name="Coral Head", land=(1502, 384), harbour=(1586, 456), channel=[(1622, 446), (1692, 466), (1775, 432), (1890, 452)], sea=(1790, 436), front=(1450, 420), shape=[(1432, 330), (1500, 306), (1572, 330), (1590, 386), (1546, 432), (1530, 470), (1450, 460), (1416, 396)], ramps=[[(1450, 380), (1390, 384), (1326, 390)], [(1480, 440), (1500, 500), (1530, 556)]]),
    dict(name="Red Gate", land=(1626, 872), harbour=(1744, 872), channel=[(1800, 880), (1910, 860)], sea=(1812, 878), front=(1562, 890), shape=[(1566, 800), (1636, 780), (1694, 810), (1702, 880), (1680, 938), (1600, 942), (1546, 920), (1536, 850)], ramps=[[(1570, 890), (1510, 916), (1440, 928)], [(1620, 810), (1606, 746), (1590, 690)]]),
    dict(name="Long Sharm", land=(1480, 1412), harbour=(1588, 1414), channel=[(1632, 1408), (1690, 1368), (1765, 1398), (1880, 1392)], sea=(1790, 1395), front=(1420, 1410), shape=[(1430, 1352), (1510, 1330), (1570, 1360), (1560, 1414), (1570, 1464), (1500, 1492), (1430, 1472), (1410, 1412)], ramps=[[(1440, 1410), (1376, 1424), (1310, 1432)], [(1530, 1360), (1580, 1310), (1610, 1262)]]),
    dict(name="Old Delta", land=(942, 1582), harbour=(928, 1464), channel=[(930, 1380), (902, 1280), (912, 1170)], sea=(910, 1190), front=(990, 1540), shape=[(862, 1540), (930, 1522), (1010, 1536), (1044, 1590), (1006, 1650), (930, 1664), (866, 1640), (846, 1590)], ramps=[[(1000, 1580), (1060, 1580), (1122, 1530)], [(880, 1560), (820, 1500), (770, 1430)]]),
    dict(name="Palm Creek", land=(440, 1452), harbour=(376, 1564), channel=[(300, 1558), (215, 1590), (120, 1558), (10, 1575)], sea=(120, 1560), front=(500, 1420), shape=[(362, 1412), (430, 1378), (510, 1396), (536, 1456), (500, 1512), (430, 1514), (360, 1490), (338, 1450)], ramps=[[(490, 1420), (556, 1400), (616, 1370)], [(490, 1490), (536, 1540), (566, 1600)]]),
    dict(name="Pearl Bank", land=(304, 936), harbour=(186, 934), channel=[(120, 930), (0, 910)], sea=(110, 930), front=(366, 940), shape=[(246, 876), (310, 850), (372, 870), (396, 936), (370, 1000), (304, 1022), (244, 996), (232, 936)], ramps=[[(350, 936), (420, 926), (490, 920)], [(300, 990), (306, 1050), (322, 1110)]])]

# ---- Fortresses ----
FORTS = [
    dict(name="Fortress of the Salt", style="desert", great=True, floor=9.6, corners=[(928, 916), (986, 894), (1050, 916), (1062, 984), (1012, 1032), (942, 1016)], gates=[(2, 0.5), (4, 0.45)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=9),
    dict(name="Customs Rock", style="desert", great=False, floor=6.0, corners=[(676, 398), (712, 390), (738, 420), (722, 456), (682, 452)], gates=[(4, 0.5)], breaches=[(2, 0.5)], keep=None, inside=None, skirt=8),
    dict(name="Cistern Hill", style="desert", great=False, floor=8.0, corners=[(1546, 596), (1590, 588), (1616, 622), (1598, 660), (1552, 656)], gates=[(3, 0.5)], breaches=[(0, 0.5)], keep=None, inside=None, skirt=9),
    dict(name="Canyon Watch", style="desert", great=False, floor=7.0, corners=[(1186, 1452), (1226, 1444), (1250, 1478), (1232, 1516), (1190, 1512)], gates=[(0, 0.5)], breaches=[(3, 0.5)], keep=None, inside=None, skirt=8),
    dict(name="Fort of the Wells", style="desert", great=False, floor=6.6, corners=[(300, 1190), (342, 1182), (366, 1216), (348, 1254), (304, 1248)], gates=[(1, 0.5)], breaches=[(4, 0.5)], keep=None, inside=None, skirt=10)]
WEAK = ["Ebb"] * 5

# ---- Roads: the caravan road from the desert in the south to the coast in the north, and ways that join it ----
ROADS = [[(1300, 2300), (1284, 1980), (1312, 1830), (1262, 1690), (1206, 1580), (1160, 1500), (1158, 1400), (1160, 1290), (1160, 1190), (1138, 1080), (1118, 985), (1160, 925), (1240, 880), (1256, 800), (1240, 690), (1180, 620), (1130, 610), (1090, 560), (1112, 500)],
         [(1440, 928), (1340, 950), (1240, 960), (1140, 965), (1118, 985)], [(1530, 556), (1520, 620), (1530, 680), (1590, 690)], [(1310, 1432), (1260, 1420), (1158, 1400)], [(1122, 1530), (1160, 1500)],
         [(770, 1430), (700, 1370), (616, 1370)], [(566, 1600), (572, 1700), (578, 1800), (600, 1930), (622, 2100), (650, 2500)], [(322, 1110), (290, 1170), (280, 1260), (310, 1330), (362, 1370), (392, 1400)],
         [(330, 590), (290, 660), (250, 740), (270, 820), (290, 870)], [(622, 412), (650, 420), (668, 424)], [(738, 432), (784, 424), (826, 408)], [(1116, 490), (1200, 440), (1326, 390)], [(1590, 690), (1600, 730)], [(1610, 1262), (1700, 1200), (1740, 1080), (1720, 1000), (1650, 950)]]


def lines_near(x, z, lines, gap=8.0):
    """For lines with half the width and a height at each point: metres inside the nearest one, its half width, its height, and how far along it (0 to 1)."""
    best = None
    for l in lines:
        c = curve(l, gap)
        far, at, _ = near_line(x, z, c)
        half = along(c, at, 2)
        here = (half - far, half, along(c, at, 3) if c.shape[1] > 3 else half * 0, at / (len(c) - 1))
        best = here if best is None else tuple(np.where(here[0] > best[0], new, old) for new, old in zip(here, best))
    return [b.astype(np.float32) for b in best]


def river_place(x, z, lines, stretch=3.4):
    """Coordinates that follow the nearest line: along it (drawn out) and across it, so that noise in them looks like the braids of a river."""
    best = None
    for n, l in enumerate(lines):
        c = curve(l, 8.0)
        far, at, side = near_line(x, z, c)
        here = (far - along(c, at, 2), at * 8.0 / stretch + 700 * n, far * side)
        best = here if best is None else tuple(np.where(here[0] < best[0], new, old) for new, old in zip(here, best))
    return best[1].astype(np.float32), best[2].astype(np.float32)


def strata(e):
    """Hard layers stand as cliffs, soft ones lie as terraces between them. e is the height that the rain has left, in metres above the plain."""
    return np.interp(e, [-1, 0, 2.6, 3.4, 4.6, 7.0, 7.9, 9.6, 12.2, 13.0, 15, 19, 20.4, 26], [-0.2, 0, 0.6, 1.4, 7.0, 7.8, 12.2, 12.9, 13.6, 17.4, 18.2, 19.0, 22.0, 23.0]).astype(np.float32)


def tableland(w):
    """The high desert: blocks between the dry rivers, eaten by rain, with cliffs where the layers are hard. Metres above the plain."""
    c = Coarse(w)
    bx = c.x + 34 * noise(c.x, c.z, 190, SEED + 60, 2) + 13 * noise(c.x, c.z, 60, SEED + 61, 2) + 5 * noise(c.x, c.z, 22, SEED + 62)
    bz = c.z + 34 * noise(c.x, c.z, 190, SEED + 63, 2) + 13 * noise(c.x, c.z, 60, SEED + 64, 2) + 5 * noise(c.x, c.z, 22, SEED + 65)
    d = np.maximum.reduce([area(bx, bz, t) for t in TABLES])
    e = np.interp(d, [0, 14, 60, 150, 320], [0, 8.5, 12, 16.5, 22]) + step(0, 60, d) * (4.0 * noise(c.x, c.z, 170, SEED + 66, 3) + 1.6 * noise(c.x, c.z, 45, SEED + 67, 2))
    e += 9 * step(0.35, 0.75, noise(c.x, c.z, 210, SEED + 68, 2)) * step(40, 110, d)
    valley = lines_near(bx, bz, WADIS)[0]
    e = np.maximum(np.where(d > 0, mix(e, 0, step(-16, 2, valley)), 0), 0)
    e = erode(e, 34, strong=0.010, soft=np.exp(1.1 * noise(c.x, c.z, 90, SEED + 69, 3)), power=0.5, creep=0.015, fill=0.7, sea=0.05)
    e = finer(w, e, 3.0)
    e = e + step(0.5, 4, e) * (0.9 * noise(w.x, w.z, 34, SEED + 70, 3) + 0.5 * noise(w.x, w.z, 12, SEED + 71, 2))
    return e, finer(w, d, 4)


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    r = {}
    large, middle, small = noise(x, z, 160, SEED + 1, 3), noise(x, z, 46, SEED + 2, 3), noise(x, z, 12, SEED + 3, 3)
    # ---- The coast ----
    bx, bz = bend(w, SEED + 10, (150, 20), (58, 13), (22, 5), (8, 1.8))
    land = area(bx, bz, SHORE)
    spit = lines_near(bx, bz, [SPIT])[0]
    islet = np.maximum.reduce([q - np.hypot(bx - a, bz - b) + 0.3 * q * noise(x, z, q, SEED + 5, 2) for a, b, q in ISLETS])
    away = -np.maximum.reduce([land, spit, islet])
    broad = np.clip(1 + 0.75 * noise(x, z, 230, SEED + 4, 2), 0.35, 2)                     # here a wide flat, there deep water close to the shore
    height = np.interp(away / broad, [-40, -14, 0, 26, 60, 110, 260], [2.4, 1.5, 0.35, -0.5, -1.8, -4.0, -7.5]) + 0.35 * middle * step(6, 40, away) + 0.5 * large * step(40, 120, away)
    plain = 2.45 + 0.34 * large + 0.20 * middle + 0.05 * small + 0.6 * step(60, 260, land)
    height = mix(height, plain, step(6, 46, land))
    height = np.maximum(height, np.interp(spit, [-10, 0, 7, 16], [-9, 0.4, 2.3, 2.9]) + 0.3 * small)
    height = np.where(islet > -4, np.maximum(height, np.interp(islet, [-4, 0, 3, 5.5, 9], [-1, 0.6, 1.4, 4.0, 4.6]) + 0.4 * middle), height)
    # ---- Low ledges of limestone in the plain, and channels that rain has cut on its way to the sea ----
    ledge = noise(x + 14 * middle, z, 105, SEED + 6, 4) + 0.12 * small
    ledges = 1.7 * step(0.30, 0.335, ledge) + 1.5 * step(0.50, 0.53, ledge)
    height = height + ledges * step(30, 60, land)
    # ---- Reef: a wall of coral along the drop, with gaps, and heads behind it ----
    rx, rz = bend(w, SEED + 12, (120, 22), (40, 12), (14, 5))
    reef = np.maximum.reduce([24 - near_line(rx, rz, curve(l, 8))[0] for l in REEFS]) + 12 * noise(x, z, 60, SEED + 13, 2) - 26 * step(0.42, 0.62, noise(x, z, 120, SEED + 14, 2))
    heads = step(0.40, 0.55, noise(x, z, 17, SEED + 15, 3)) * step(-60, -20, reef) * step(12, 40, away)
    coral = np.maximum(step(-5, 6, reef), heads) * step(4, 20, away)
    height = np.maximum(height, mix(-9, 0.25 + 0.45 * small + 0.25 * middle, coral))
    # ---- The tableland ----
    e, d = tableland(w)
    for mx, mz, radius, tall in MESAS:
        q = radius - np.hypot(bx - mx, bz - mz) + 0.22 * radius * noise(x, z, radius * 1.1, SEED + 16, 2)
        e = np.maximum(e, np.interp(q, [-0.75 * radius - 3, 0, 5, 9, radius], [0, 2.6, 4.8, 7.9, 9]) * min(1, tall / 12) + max(0, tall - 12) * 1.1 * step(0.35 * radius, 0.6 * radius, q))
    rock = area(bx, bz, ROCK)
    e = np.where(rock > -12, np.maximum(e, np.interp(rock, [-12, 0, 5, 9], [0, 2.6, 4.8, 7.6])), e)
    above = strata(e + 0.35 * small * step(1, 3, e))
    height = height + above * step(-6, 10, land)
    # ---- Dry rivers: a flat floor of gravel with braids in it ----
    jx, jz = bend(w, SEED + 18, (110, 16), (36, 6), (12, 2))
    valley, half, floor, _ = lines_near(jx, jz, WADIS)
    braid = np.maximum.reduce([ridges(*where, 26, SEED + 19 + n, octaves=2) for n, where in enumerate([river_place(jx, jz, WADIS)])])
    bed = floor + 0.16 * middle - 0.55 * step(0.80, 0.97, braid) + 0.10 * np.clip(-valley, 0, 30)
    height = mix(height, np.minimum(height, bed), step(-9, 1, valley))
    # ---- The salt lake ----
    lx, lz = bend(w, SEED + 20, (130, 22), (46, 11), (17, 4), (7, 1.2))
    lake = area(lx, lz, LAKE)
    pools = step(0.36, 0.62, noise(x, z, 52, SEED + 21, 3)) * step(16, 46, lake)
    salt = 0.95 - 0.35 * step(0, 90, lake) + 0.13 * middle + 0.10 * large
    pan = np.minimum(height, np.interp(lake, [-30, -8, 6, 16], [3.2, 2.0, 1.15, 0.9]))
    pan = mix(pan, salt, step(2, 22, lake))
    height = mix(height, np.where(above > 1.5, height, pan), step(-32, -6, lake))
    height = mix(height, np.minimum(height, -0.45 + 0.1 * small), pools * (above < 0.5))
    # ---- Lagoon behind the spit, with creeks between the mangroves ----
    lagoon = area(bx, bz, LAGOON)
    marsh = 0.55 + 0.30 * middle + 0.12 * small
    height = mix(height, np.minimum(np.maximum(height, marsh), 1.4), step(-2, 12, lagoon) * (spit < 2))
    ditch = step(0.86, 0.97, ridges(bx, bz, 60, SEED + 22, octaves=2)) * step(0, 10, lagoon)
    height = mix(height, np.minimum(height, -0.7), ditch)
    # ---- Dunes: long crests across the wind, gentle to windward and steep to lee ----
    u, v = x * WIND[0] + z * WIND[1], z * WIND[0] - x * WIND[1]
    sx, sz = bend(w, SEED + 24, (120, 26), (40, 9))
    dune = np.maximum.reduce([area(sx, sz, l) for l in DUNES])
    t = np.mod((u + 26 * noise(x, z, 170, SEED + 25, 2) + 10 * noise(x, z, 60, SEED + 26, 2)) / 62, 1)
    wave = np.where(t < 0.74, step(-0.10, 0.80, t), step(1.0, 0.72, t))
    waves = blur(wave * (0.45 + 0.75 * step(-0.55, 0.6, noise(u, v, 95, SEED + 27, 2))), 1.8)
    sandy = step(-6, 40, dune) * (1 - step(0.8, 3, above)) * step(-4, 10, land)
    height = height + sandy * (0.35 + 5.2 * waves + 0.10 * small)
    crescent = np.zeros(w.shape, np.float32)
    for k, (px, pz, wide) in enumerate(CRESCENTS):
        a, b = (x - px) * WIND[0] + (z - pz) * WIND[1] + 3 * noise(x, z, 30, SEED + 28, 2), (z - pz) * WIND[0] - (x - px) * WIND[1] + 4 * noise(x, z, 34, SEED + 29, 2) + wide * 0.10 * (k % 3 - 1)
        s = np.clip(1 - (b / wide) ** 2, 0, 1)
        crest = wide * 0.95 * (1 - s)                                    # the horns run ahead with the wind
        back = np.clip(1 - (crest - a) / (wide * (0.25 + 1.0 * s)), 0, 1)
        front = np.clip(1 - (a - crest) / (3 + 6 * s), 0, 1)
        crescent = np.maximum(crescent, np.where(a < crest, step(0, 1, back), front) * s ** 0.7 * wide * 0.125)
    crescent = blur(crescent, 1.2) * (above < 3)
    height = height + crescent
    # ---- Tongues of sand that the wind has driven up the cliffs: soft ways up ----
    tongue = np.zeros(w.shape, np.float32)
    for l in TONGUES:
        inside, _, _, at = lines_near(jx, jz, [l], 4)
        top, low = (float(np.median(height[part & (inside > 0)])) for part in (at > 0.9, at < 0.05))
        way = mix(low, top, step(0.0, 1.0, at) * 0.5 + at * 0.5) + 0.5 * middle
        k = step(-3, 9, inside) * (at > 0) * (at < 0.999)
        height, tongue = mix(height, way, k), np.maximum(tongue, k)
    # ---- Deep water: sharms, inlet, and the channel through the lake ----
    qx, qz = bend(w, SEED + 32, (90, 13), (32, 6), (11, 2))
    sharm, _, deep, _ = lines_near(qx, qz, SHARMS)
    cut = np.where(sharm > 3, -np.minimum(deep, 1.3 + 0.17 * (sharm - 3)), np.interp(sharm, [-24, -7, 3], [2.6, 1.2, -1.3]))
    height = mix(height, np.minimum(height, cut), step(-26, -8, sharm) * (above < 2) + step(-3, 2, sharm) * (above >= 2))
    way, _, deep, _ = lines_near(qx, qz, [DEEP])
    sill = np.maximum.reduce([step(b + 12, b, np.hypot(x - a, z - c) + 4 * middle) for a, c, b in SILLS])
    cut = np.where(way > 0, -np.minimum(deep, 0.7 + 0.22 * way), np.interp(way, [-26, 0], [0.9, -0.7]))
    height = mix(height, np.minimum(height, cut), step(-30, -8, way))
    height = mix(height, np.where(way > -2, SILL + 0.02 * small, np.minimum(height, np.interp(way, [-26, -2], [0.6, SILL]))), sill * step(-34, -18, way))
    # ---- Bases ----
    height, bases = homes(w, height, STARTS, SEED + 40)
    # ---- Roads: they never lie so low that the Flood stops tanks, except where they cross flats ----
    qx, qz = bend(w, SEED + 34, (60, 5), (22, 1.6))
    road = 5.0 - np.minimum.reduce([near_line(qx, qz, curve(l, 6))[0] for l in ROADS])
    calm = blur(height, 7)
    bed = np.where((lake > 0) | (sill > 0.02), calm, np.maximum(calm, 2.1))
    height = mix(height, bed, step(-9, 0, road) * (1 - bases["top"]) * step(-3, -9, np.maximum(way, sharm)) * (1 - sill))
    # ---- Fortresses ----
    r["forts"], built = [], np.zeros(w.shape, np.uint8)
    for k, fort in enumerate(FORTS):
        f = forts.raise_fort(w, height, dict(fort, seed=SEED + k))
        height, built = f["height"], np.maximum(built, f["built"])
        r["forts"].append({q: f[q] for q in ("things", "gates", "breaches", "plan")})
        for q in ("way", "level"):
            r["fort_" + q] = np.maximum(r.get("fort_" + q, 0), f[q])
        r["court"] = r.get("court", False) | f["court"]
    r["built"] = built
    r.update(bases)
    r.update(height=height.astype(np.float32), land=land, large=large, middle=middle, small=small, away=away, spit=spit, reef=coral, above=above, valley=valley, braid=braid, lake=lake, pools=pools, lagoon=lagoon, dune=dune, waves=waves, sandy=sandy,
             crescent=crescent, tongue=tongue, sharm=sharm, way=way, sill=sill, table=d, road=road, ledges=ledges, islet=islet)
    return w, r


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land, lake = r["large"], r["middle"], r["small"], r["land"], r["lake"]
    fine = noise(x, z, 3.6, SEED + 100, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    pic = lerp(c3("8c8460") * ones, c3("dccda2"), step(-4, 0.2, h + 0.4 * middle))
    pic = lerp(pic, lerp(c3("6f6448") * ones, c3("a08a68"), 0.5 + small), 0.85 * r["reef"])
    # The plain: gravel and sand, darker where the wind has left only stones.
    p = lerp(c3("c4a478") * ones, c3("d8bf94"), step(-0.5, 0.6, middle + 0.5 * small))
    p = lerp(p, c3("a68862"), 0.6 * step(0.1, 0.6, noise(x, z, 70, SEED + 101, 4) + 0.2 * fine))
    pic = lerp(pic, p, step(2, 20, np.maximum.reduce([land, r["spit"], r["islet"]]) + 5 * small))
    # Beds of the dry rivers
    pic = lerp(pic, lerp(c3("cdb48c") * ones, c3("e0cfad"), 0.5 + middle), step(-6, 2, r["valley"]))
    pic = lerp(pic, c3("a8977a"), 0.6 * step(-4, 2, r["valley"]) * step(0.78, 0.95, r["braid"]))
    # Rock: layers with their colours, and dark stones on the high ground.
    lean = slope(blur(h, 0.8))
    layers = np.stack([colour(t) for t in ("b98a5c", "a9693f", "c79a68", "ddc6a0", "b27850", "8e5a3a", "cda87a", "b98456", "e0cda8", "a06a44")])
    k = np.mod(h * 0.85 + 0.6 * middle + 0.25 * small, len(layers))
    band = layers[k.astype(int)] * (0.9 + 0.25 * fine)[..., None]
    top = lerp(c3("b08a60") * ones, c3("cbab7e"), step(-0.5, 0.6, large + 0.7 * middle))
    top = lerp(top, c3("7d6248"), 0.65 * step(0.05, 0.6, noise(x, z, 60, SEED + 102, 4) + 0.25 * fine))
    high = step(0.8, 2.0, r["above"])
    pic = lerp(pic, top, high)
    steep = step(0.40, 0.80, lean + 0.12 * fine) * step(1.6, 2.6, h)
    # ---- Salt ----
    s = lerp(c3("e2d8c4") * ones, c3("f4f0e6"), step(-0.4, 0.5, middle + 0.5 * small))
    s = lerp(s, c3("c9b796"), 0.8 * step(30, 4, lake + 10 * small))
    s = lerp(s, c3("b7a184"), 0.8 * step(0.55, 0.0, h))
    border, _ = parcels(x + 3 * small, z + 3 * fine, 15, SEED + 103)
    s = lerp(s, c3("a8957a"), 0.55 * step(1.3, 0.3, border))
    white = step(-3, 8, lake + 4 * small) * (r["above"] < 1)
    pic = lerp(pic, s, white)
    pic = lerp(pic, lerp(c3("b98f78") * ones, c3("9fb0a0"), 0.5 + middle), 0.7 * step(-0.1, -0.5, h) * step(0, 10, lake))
    # Dunes
    sand = np.clip(np.maximum.reduce([r["sandy"], step(0.05, 0.6, r["crescent"]), r["tongue"]]), 0, 1)
    ds = lerp(c3("cf9f64") * ones, c3("ebc992"), step(0.05, 0.9, r["waves"] + r["crescent"] / 5 + 0.2 * middle))
    ripple = np.sin((x * WIND[0] + z * WIND[1] + 5 * middle) * 2 * np.pi / 3.3)
    pic = lerp(pic, ds * (1 + 0.03 * ripple + 0.04 * fine)[..., None], sand)
    pic = lerp(pic, band, 0.95 * steep * (1 - 0.8 * sand))
    base = step(0.4, 0.8, r["top"])
    pic = lerp(pic, lerp(c3("bd9a6c") * ones, c3("d3b688"), step(-0.4, 0.6, middle + 0.5 * small)), base * (1 - steep))
    pic = lerp(pic, c3("b3956c"), 0.7 * step(0.4, 0.9, r["ramp"]))
    pic = lerp(pic, c3("a58a66"), 0.8 * step(-1.5, 0.8, r["road"] + 0.8 * fine) * step(0.8, 1.2, h))
    pic = lerp(pic, lerp(c3("b49468") * ones, c3("c9ac80"), 0.5 + small), r["fort_level"] * (1 - steep))
    pic = lerp(pic, c3("9c8260"), 0.7 * r["fort_way"])
    pic = lerp(pic, c3("6d6a45"), 0.6 * step(0, 8, r["lagoon"]) * step(1.5, 0.8, h) * step(-0.6, 0, h))
    pic *= (1 + 0.05 * fine)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep, white=white, sand=sand, high=high)


def ground(w, r):
    h = cells(r["height"], w)
    return h, np.full(h.shape, KINDS.index("sand"), np.uint8)


def plan(w, r, h, kind):
    starts = [{**{k: s[k] for k in ("land", "sea", "harbour", "front")}, "landReach": 42, "seaReach": 24} for s in STARTS]
    return {"title": "Salt Coast", "about": "", "starts": starts, "vents": [], "salvage": [], "forts": [{**f["plan"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": ""}} for f in r["forts"]], "bridges": [], "lands": []}


def stuff(w, r, more):
    return {"sand": np.ones(w.shape, np.float32)}


def things(w, r):
    return [t for f in r["forts"] for t in f["things"]]


if __name__ == "__main__":
    big.main(sys.modules[__name__])
