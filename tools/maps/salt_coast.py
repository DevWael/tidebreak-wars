"""
Salt Coast, after the desert coasts of Arabia and North Africa, but no single place. A tableland of sandstone and limestone, cut by
canyons and dry rivers, comes down to the sea in cliffs. Below it lies a great salt lake, which one narrow inlet joins to the sea: at Ebb a
white plain, the fastest and the most dangerous way across, at Flood a wide shallow sea. Everything that the wind has made shows the same
wind, from the north-west: long crests in the dune sea, crescents at its edge, and tongues of sand that climb the cliffs behind it.
For eight players around the lake, each with a harbour that is deep at every tide: bays outside, drowned valleys (sharms), and the deep
channel through the lake.

Two heights matter here. Sills in the channel lie 1.15 m under water at Ebb: ships just float over them (they need 1.10) and tanks just wade
through (they manage 1.20). And four strips of old sea bed, now salt flats, lie at 1.85 m: there the same is true at Flood, so that the
Flood opens short ways for fleets from the outer coasts to the lake and closes nothing to tanks.
Land is clearly dry (above 3.2 m) or clearly flat (below 1.7 m), so that one sees at Flood what is land.
"""
import math
import sys

import big
import forts
import land as tools
from big import *
from land import *
from pack import KINDS

NAME = "salt-coast"
WIDE, HIGH = 1920, 1920
SEED = 907
WIND = (math.sqrt(0.5), math.sqrt(0.5))         # the way it blows: to the south-east
SILL, STRAND = -1.15, 1.85
LOOK = {"sun": [-46, -38], "sun_colour": "ffe4ba", "sun_energy": 2.25, "sky_top": "4f86b4", "sky_horizon": "ecdcbe", "exposure": 0.90, "saturation": 1.03, "water": [1.55, 1.10, 0.74]}
# Start 2 lies between two rivals in a match of four and had the least salvage: it won 1 of 20 such matches, and 6 of 30 with other seeds.
# Three vents that hardly anybody used went to starts 1 and 2, and the starts with little salvage got some. docs/maps.md, "Fair starts in matches of four".
FAIRER = {
    "vents": {
        "South Vent": ("North Vent", (1079, 329)),
        "Island Vent": ("Village Vent", (827, 221)),
        "East Canyon Vent": ("Beach Vent", (551, 421)),
    },
    "salvage": [(827, 173), (1127, 207), (953, 139), (1055, 577), (813, 519), (333, 249), (555, 573), (609, 277), (1093, 157)],  # the last one lay at (211, 455): docs/fair-countries.md
}

# ---- The plan, drawn by hand. x goes east, z goes south ----
SHORE = [(-900, 2700), (-900, 1780), (-240, 1742), (-60, 1690), (50, 1662), (130, 1632), (196, 1640), (184, 1560), (164, 1508), (206, 1450), (270, 1410), (322, 1346), (306, 1268), (334, 1200), (310, 1136), (246, 1096), (190, 1062), (158, 1016), (190, 972), (236, 940), (226, 872),
         (150, 832), (92, 782), (84, 700), (150, 632), (128, 570), (186, 510), (176, 430), (226, 362), (296, 306), (330, 244), (398, 232), (470, 302), (530, 318), (556, 272), (584, 196), (646, 146), (700, 190), (748, 262), (800, 240), (826, 168), (876, 98), (946, 84), (986, 156),
         (1002, 214), (1060, 224), (1092, 176), (1134, 214), (1118, 292), (1172, 350), (1252, 376), (1330, 362), (1392, 300), (1428, 214), (1500, 168), (1588, 188), (1640, 128), (1700, 76), (1772, 62), (1806, 122), (1768, 212), (1722, 292), (1744, 372), (1706, 440), (1728, 506), (1692, 548),
         (1640, 562), (1606, 604), (1600, 656), (1624, 706), (1676, 730), (1728, 772), (1700, 836), (1708, 900), (1744, 944), (1788, 976), (1812, 1026), (1790, 1082), (1726, 1106), (1696, 1172), (1668, 1244), (1692, 1330), (1726, 1400), (1690, 1462), (1712, 1536), (1784, 1580), (1822, 1668), (1900, 1716), (1936, 1812), (2060, 1880), (2700, 1960), (2700, 2700)]
OUTLAND = [(-900, -700), (270, -700), (236, -300), (196, -120), (222, -26), (178, 62), (100, 92), (124, 160), (76, 214), (-16, 232), (-60, 330), (-170, 402), (-320, 424), (-900, 470)]          # the other shore of the strait in the north-west
ISLES = [[(1676, 640), (1716, 612), (1756, 624), (1762, 654), (1724, 672), (1690, 664)], [(1236, 128), (1276, 118), (1312, 126), (1296, 142), (1250, 144)], [(150, 1216), (186, 1184), (212, 1222), (206, 1284), (180, 1322), (158, 1276)], [(404, 132), (444, 118), (462, 146), (424, 162)], [(1770, 1214), (1800, 1200), (1812, 1230), (1784, 1248)]]
SPIT = [(1440, 226, 22), (1384, 196, 16), (1310, 180, 13), (1240, 184, 12), (1186, 206, 14), (1168, 232, 10)]          # the current along the coast has built it; x, z, half the width
LAGOON = [(1144, 262), (1196, 226), (1266, 208), (1346, 218), (1400, 248), (1390, 300), (1328, 350), (1252, 364), (1186, 334)]
# Drowned valleys: x, z, half the width, depth. They narrow inland and end where a dry river comes down.
SHARMS = [[(10, 1572, 54, 5), (110, 1556, 40, 4), (206, 1586, 27, 3.4), (296, 1554, 31, 3), (376, 1564, 35, 2.6), (430, 1590, 16, 1.4), (470, 1610, 5, 0.4)], [(206, 1586, 20, 2.6), (244, 1644, 14, 2), (270, 1692, 8, 1), (262, 1740, 4, 0)],
          [(1890, 1396, 56, 5), (1772, 1400, 34, 4), (1696, 1366, 27, 3.4), (1636, 1406, 33, 3), (1586, 1414, 35, 2.6)], [(1696, 1366, 19, 2.6), (1650, 1310, 14, 2), (1656, 1262, 9, 1), (1640, 1216, 4, 0)],
          [(1890, 456, 56, 5), (1778, 430, 35, 4), (1696, 468, 28, 3.4), (1626, 444, 34, 3), (1590, 456, 35, 2.8), (1546, 486, 14, 1.0)]]
# The way of the ships through the inlet and the lake to the harbour in the south: wide where the lake is deep, narrow where rock comes near
DEEP = [(735, 20, 80, 6), (722, 150, 48, 4), (738, 240, 30, 3.4), (770, 330, 24, 3.0), (794, 420, 27, 2.8), (764, 512, 30, 3.0), (774, 590, 50, 3.4), (836, 668, 92, 4.6), (876, 752, 104, 5.4), (838, 838, 66, 4.6), (846, 910, 40, 3.4), (824, 978, 24, 2.8),
        (850, 1052, 34, 3.0), (918, 1138, 72, 3.8), (930, 1220, 50, 3.4), (892, 1300, 26, 3.0), (916, 1384, 34, 2.8), (932, 1466, 40, 2.6), (984, 1484, 22, 1.8), (1022, 1478, 8, 0.8)]
SEALANE = [(-300, 1590), (30, 1566), (40, 1440), (30, 1330), (26, 1180), (40, 1060), (34, 930), (24, 800), (26, 690), (50, 540), (112, 416), (176, 282), (250, 172), (330, 96), (430, 66), (580, 66), (735, 24), (900, 22), (1040, 44), (1200, 24), (1400, 50), (1560, 62), (1660, 24), (1800, 10), (1872, 100), (1850, 240), (1866, 420), (1872, 560),
           (1862, 730), (1892, 880), (1906, 1010), (1896, 1130), (1876, 1260), (1892, 1396), (2300, 1420)]       # outside the reefs it is deep all around
STRANDS = [[(1740, 1150), (1684, 1080), (1622, 990), (1540, 954), (1420, 930), (1310, 944), (1210, 920), (1120, 884)], [(196, 1118), (330, 1078), (420, 1050), (490, 1006), (572, 985)], [(376, 1566), (470, 1572), (560, 1536), (634, 1456), (700, 1396), (770, 1352)], [(1590, 1424), (1574, 1480), (1520, 1504), (1450, 1494), (1392, 1464), (1330, 1448), (1262, 1436), (1190, 1420), (1130, 1370), (1090, 1300)]]
FLATS = [[(1712, 598, 34), (1636, 580, 30), (1570, 566, 27), (1500, 566, 24), (1446, 548, 12)], [(170, 1236, 60), (250, 1212, 50), (330, 1196, 42), (352, 1194, 34)], [(1096, 1262, 54), (1140, 1350, 38), (1158, 1440, 34), (1166, 1510, 40), (1190, 1590, 26), (1238, 1660, 16), (1276, 1740, 8)]]          # where the tide goes far inland: x, z, half the width
APRONS = [[(960, 838, 16), (900, 872, 34), (880, 950, 52), (916, 1036, 36), (996, 1074, 22)], [(664, 398, 26), (700, 425, 62), (745, 440, 34)], [(1488, 676, 9), (1484, 640, 15), (1470, 594, 30), (1486, 562, 32), (1530, 556, 34), (1584, 562, 28)], [(1184, 1462, 24), (1170, 1526, 42), (1194, 1598, 32), (1240, 1614, 18)], [(376, 1128, 12), (340, 1136, 26), (322, 1196, 46), (344, 1256, 26), (384, 1266, 14)]]          # low ground before the weak sides, part of the flats there
SILLS = [(794, 420, 22), (824, 980, 22)]                                                                       # x, z, half the length
LANES = [[(600, 466), (650, 560), (694, 690), (740, 830), (790, 950), (824, 980)], [(480, 922), (620, 940), (740, 968), (824, 980), (915, 950)], [(1100, 1140), (1040, 1110), (1040, 1076)], [(690, 1340), (690, 1200), (740, 1060), (824, 980)]]          # firm ways over the salt
LAKE = [(700, 590), (668, 512), (640, 440), (690, 376), (756, 352), (828, 392), (828, 470), (846, 530), (930, 590), (1026, 560), (1130, 600), (1226, 676), (1252, 782), (1214, 866), (1130, 896), (1050, 858), (964, 846), (906, 872), (888, 950), (906, 1016), (984, 1066),
        (1070, 1096), (1140, 1156), (1136, 1250), (1086, 1340), (1040, 1420), (1010, 1496), (930, 1512), (862, 1462), (776, 1400), (700, 1310), (630, 1226), (536, 1160), (556, 1060), (480, 966), (532, 868), (500, 770), (576, 704), (596, 620)]
PANS = [(1650, 300, 34), (246, 760, 36), (330, 700, 22), (1700, 1010, 24), (1246, 1010, 24), (300, 400, 26), (900, 200, 26), (1790, 1040, 22), (226, 1480, 26), (520, 400, 20), (1700, 200, 28), (1290, 420, 24), (960, 540, 26)]          # small salt pans in the plain: x, z, radius
TABLES = [
    [(1176, 1190), (1184, 1096), (1250, 1040), (1360, 1014), (1462, 1022), (1552, 1006), (1612, 1050), (1640, 1130), (1620, 1216), (1556, 1262), (1482, 1268), (1404, 1330), (1336, 1376), (1262, 1384), (1206, 1340), (1196, 1250)],     # red: between the lake and the east coast
    [(1290, 1580), (1318, 1512), (1400, 1512), (1500, 1546), (1590, 1522), (1660, 1524), (1690, 1592), (1760, 1640), (1800, 1730), (1880, 1780), (1910, 1870), (2060, 1960), (2700, 2040), (2700, 2700), (1330, 2700), (1312, 2060), (1352, 1862), (1322, 1746), (1294, 1640)],
    [(1110, 1590), (1150, 1660), (1214, 1740), (1254, 1850), (1216, 1990), (1236, 2700), (664, 2700), (690, 2100), (636, 1910), (614, 1780), (606, 1690), (640, 1580), (706, 1506), (770, 1490), (812, 1540), (832, 1650), (892, 1712), (980, 1716), (1050, 1690), (1076, 1630)],
    [(30, 1760), (150, 1716), (230, 1780), (300, 1712), (400, 1684), (500, 1716), (532, 1860), (560, 2050), (542, 2700), (-900, 2700), (-900, 1850), (-200, 1810)],
    [(1254, 566), (1326, 516), (1410, 540), (1462, 592), (1480, 690), (1474, 786), (1420, 852), (1340, 884), (1272, 852), (1258, 780), (1266, 690)],
    [(-340, -300), (-120, -260), (40, -280), (110, -180), (60, -60), (-60, -20), (-120, 90), (-340, 140)]]
MESAS = [(560, 540, 14, 13), (884, 446, 30, 17), (934, 492, 14, 12), (1126, 560, 27, 18), (1080, 528, 11, 10), (664, 866, 24, 15), (708, 898, 10, 9), (1104, 782, 27, 16), (1062, 812, 11, 9),
         (640, 1120, 14, 11), (400, 700, 15, 12), (1186, 1046, 18, 14), (1694, 806, 17, 13), (130, 740, 22, 15), (1660, 226, 26, 15), (1714, 130, 15, 12), (250, 1016, 15, 12), (890, 150, 17, 13), (610, 220, 16, 12), (40, 60, 40, 17), (1560, 226, 13, 11)]     # x, z, radius, height
# Fins of hard rock beside each base, 16 m above the plain: a landmark for each. x, z, half the width
FINS = [[(262, 440, 10), (290, 500, 14), (326, 552, 11)], [(1140, 380, 10), (1152, 430, 14), (1134, 474, 11)], [(1410, 292, 9), (1424, 336, 13), (1404, 362, 9)], [(1470, 868, 9), (1488, 814, 12), (1520, 768, 10)], [(1380, 1350, 9), (1352, 1392, 9)],
        [(1066, 1570, 12), (1078, 1620, 13), (1062, 1670, 10)], [(500, 1290, 10), (546, 1312, 14), (590, 1322, 10)], [(396, 780, 10), (430, 812, 14), (442, 860, 11)]]
# Dry rivers: x, z, half the width of the floor, its height. They begin in canyons of the high desert and widen to one mouth.
WADIS = [[(1290, 2500, 40, 5.4), (1270, 2150, 34, 4.8), (1286, 1960, 28, 4.3), (1300, 1800, 24, 3.7), (1250, 1670, 26, 2.8), (1190, 1560, 38, 1.9), (1156, 1460, 40, 1.5), (1134, 1360, 44, 1.3), (1090, 1280, 60, 1.0)],
         [(1478, 1400, 30, 3.6), (1400, 1440, 26, 3.7), (1330, 1444, 22, 3.6), (1262, 1436, 24, 3.4), (1180, 1420, 26, 2.0)],
         [(1540, 1050, 8, 9.0), (1500, 1100, 11, 6.5), (1428, 1144, 12, 5.0), (1352, 1186, 11, 4.2), (1266, 1196, 14, 3.0), (1130, 1210, 28, 1.4)],
         [(640, 2500, 36, 5.4), (612, 2100, 30, 4.6), (590, 1920, 24, 4.0), (566, 1780, 24, 3.5), (556, 1660, 30, 2.6), (490, 1606, 38, 1.7), (420, 1586, 40, 0.9)],
         [(985, 2500, 30, 5.4), (960, 2050, 24, 5.0), (930, 1880, 17, 4.4), (890, 1800, 9, 7.5)],
         [(1640, 1650, 8, 9.0), (1560, 1690, 11, 6.6), (1480, 1650, 13, 5.2), (1390, 1668, 14, 4.2), (1280, 1700, 20, 3.4)],
         [(1360, 800, 7, 9.0), (1344, 736, 10, 6.4), (1372, 690, 12, 4.8), (1396, 620, 13, 3.8), (1440, 556, 20, 2.2)],
         [(590, 1950, 14, 4.2), (680, 1880, 12, 4.8), (780, 1840, 12, 5.2), (850, 1870, 12, 5.0), (930, 1880, 16, 4.5)],
         [(340, 1960, 8, 9.0), (370, 1880, 11, 6.0), (470, 1850, 13, 4.6), (580, 1870, 18, 3.8)],
         [(1700, 1880, 9, 9.0), (1600, 1850, 12, 6.8), (1480, 1880, 14, 5.4), (1390, 1850, 15, 4.6), (1296, 1840, 20, 3.9)]]
DUNES = [[(310, 620), (350, 560), (440, 590), (540, 620), (560, 740), (500, 850), (480, 930), (420, 960), (396, 830), (330, 740)], [(420, 1100), (500, 1050), (580, 1110), (620, 1200), (680, 1310), (640, 1390), (560, 1360), (480, 1280), (420, 1230)],
         [(880, 380), (900, 520), (1000, 580), (1120, 500), (1240, 470), (1330, 470), (1310, 410), (1180, 400), (1120, 440), (1000, 450)]]
TONGUES = [[(600, 1540, 40), (622, 1590, 30), (664, 1640, 22), (706, 1690, 17), (742, 1742, 9)], [(676, 1420, 36), (722, 1470, 26), (752, 1524, 19), (800, 1572, 10)], [(1284, 470, 34), (1326, 512, 24), (1364, 566, 16), (1404, 602, 8)], [(1130, 1110, 30), (1184, 1132, 22), (1236, 1166, 15), (1282, 1184, 8)]]

STARTS = [
    dict(name="Lantern Cape", land=(460, 430), harbour=(436, 319), water=[(390, 270), (412, 236), (444, 250), (460, 284), (494, 296), (482, 326), (458, 336), (444, 356), (408, 350), (398, 324), (372, 306)], channel=[(418, 220, 74), (386, 130, 60), (360, 60, 90)], sea=(378, 116), front=(512, 440), high=7.0, edge=30,
         shape=[(330, 356), (398, 352), (470, 360), (540, 372), (556, 424), (520, 470), (478, 516), (410, 500), (372, 452), (318, 410)], ramps=[[(500, 430), (552, 448), (604, 470)], [(420, 480), (384, 546), (330, 596)]]),
    dict(name="Port Middle", land=(992, 303), harbour=(1006, 191), water=[(966, 166), (990, 138), (1034, 130), (1060, 160), (1046, 188), (1076, 210), (1048, 232), (1012, 224), (978, 234), (956, 204)], channel=[(1000, 110, 80), (992, 30, 90)], sea=(992, 90), front=(1010, 372), high=6.2, edge=32,
         shape=[(886, 262), (948, 232), (1010, 238), (1080, 246), (1110, 306), (1092, 384), (1030, 392), (960, 408), (896, 372), (872, 312)], ramps=[[(940, 350), (880, 372), (832, 406)], [(1060, 370), (1070, 430), (1050, 490)]]),
    dict(name="Coral Head", land=(1502, 384), harbour=(1586, 456), water=[(1546, 444), (1568, 418), (1590, 424), (1628, 416), (1646, 446), (1632, 474), (1604, 478), (1590, 502), (1558, 490), (1562, 468)], channel=[(1622, 446, 62), (1696, 468, 54), (1778, 430, 70), (1880, 452, 100)], sea=(1850, 190), front=(1450, 420), high=7.4, edge=20,
         shape=[(1424, 344), (1470, 270), (1540, 246), (1596, 290), (1590, 360), (1552, 420), (1530, 474), (1450, 462), (1408, 404)], ramps=[[(1450, 380), (1390, 392), (1326, 404)], [(1480, 440), (1500, 500), (1540, 556)]]),
    dict(name="Red Gate", land=(1626, 872), harbour=(1738, 872), water=[(1706, 842), (1732, 808), (1772, 830), (1796, 866), (1768, 888), (1778, 922), (1738, 920), (1716, 908), (1698, 878)], channel=[(1800, 880, 70), (1900, 866, 100)], sea=(1836, 884), front=(1562, 890), high=7.0, edge=28,
         shape=[(1530, 818), (1590, 770), (1650, 760), (1690, 812), (1700, 880), (1722, 940), (1660, 950), (1590, 926), (1534, 902)], ramps=[[(1570, 880), (1510, 900), (1440, 912)], [(1620, 810), (1600, 746), (1580, 690)]]),
    dict(name="Long Sharm", land=(1480, 1412), harbour=(1588, 1414), water=[(1552, 1404), (1572, 1374), (1600, 1382), (1628, 1370), (1646, 1402), (1628, 1434), (1604, 1438), (1584, 1458), (1560, 1444), (1566, 1424)], channel=[(1636, 1406, 66), (1696, 1366, 52), (1772, 1400, 70), (1880, 1394, 100)], sea=(1862, 1450), front=(1420, 1410), high=6.8, edge=28,
         shape=[(1402, 1388), (1440, 1344), (1500, 1310), (1556, 1304), (1580, 1350), (1558, 1412), (1566, 1446), (1520, 1470), (1460, 1464), (1410, 1440)], ramps=[[(1440, 1410), (1376, 1424), (1310, 1436)], [(1540, 1350), (1588, 1300), (1606, 1240)]]),
    dict(name="Salt Works", land=(942, 1582), harbour=(928, 1470), water=[(884, 1440), (930, 1430), (978, 1446), (1000, 1478), (960, 1502), (906, 1506), (878, 1478)], channel=[(916, 1384, 60), (892, 1300, 50), (930, 1220, 90)], sea=(898, 1330), front=(960, 1548), high=6.6, edge=30,
         shape=[(838, 1560), (884, 1514), (950, 1524), (1030, 1512), (1050, 1572), (1020, 1640), (960, 1690), (900, 1668), (848, 1630)], ramps=[[(1000, 1570), (1056, 1552), (1112, 1524)], [(880, 1560), (820, 1500), (770, 1430)]]),
    dict(name="Palm Creek", land=(440, 1452), harbour=(376, 1564), water=[(336, 1532), (366, 1524), (386, 1508), (410, 1528), (412, 1552), (440, 1570), (424, 1594), (392, 1590), (372, 1608), (340, 1590)], channel=[(296, 1554, 60), (206, 1586, 52), (110, 1556, 76), (10, 1572, 100)], sea=(236, 1574), front=(500, 1420), high=6.4, edge=32,
         shape=[(336, 1404), (400, 1370), (470, 1384), (536, 1370), (560, 1430), (530, 1490), (470, 1530), (410, 1510), (340, 1490), (310, 1446)], ramps=[[(490, 1420), (556, 1406), (616, 1380)], [(490, 1490), (536, 1540), (566, 1600)]]),
    dict(name="Pearl Bank", land=(304, 936), harbour=(192, 934), water=[(146, 906), (184, 880), (212, 894), (222, 914), (248, 934), (230, 960), (206, 968), (188, 998), (156, 974), (166, 942)], channel=[(120, 930, 76), (30, 920, 100)], sea=(46, 985), front=(366, 940), high=7.0, edge=30,
         shape=[(238, 858), (290, 812), (352, 840), (384, 900), (396, 960), (360, 1024), (300, 1040), (244, 1000), (226, 936)], ramps=[[(350, 936), (420, 938), (490, 930)], [(320, 990), (356, 1046), (410, 1096)]])]

# ---- Fortresses ----
FORTS = [
    dict(name="Fortress of the Salt", style="desert", great=True, floor=8.2, corners=[(900, 898), (938, 858), (1012, 854), (1060, 898), (1056, 982), (988, 1026), (918, 1006)], gates=[(3, 0.5), (4, 0.5), (2, 0.8)], breaches=[(6, 0.5)], keep=None, inside=None, skirt=9),
    dict(name="Customs Rock", style="desert", kind="battery", to=(748, 320), great=False, floor=5.6, middle=(715, 430), size=35, gates=[(716, 472)], breaches=[(758, 430)], keep=False, inside=None, skirt=7),
    dict(name="Cistern Tower", style="desert", kind="tower", great=False, floor=7.2, middle=(1536, 640), size=33, gates=[(1536, 682)], breaches=[(1524, 606)], keep=None, inside=None, skirt=7),
    dict(name="Canyon Watch", style="desert", great=False, floor=7.8, corners=[(1204, 1488), (1246, 1478), (1262, 1506), (1262, 1572), (1218, 1578)], gates=[(2, 0.5)], breaches=[(4, 0.5)], keep=None, inside=None, skirt=7),
    dict(name="Fort of the Wells", style="desert", kind="ruin", great=False, floor=7.0, corners=[(354, 1168), (390, 1146), (432, 1164), (438, 1206), (404, 1232), (358, 1224)], gates=[(2, 0.5)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=7)]
SIDES = [(900, 950), (758, 430), (1524, 606), (1206, 1530), (354, 1196)]          # where each has its weak side
WEAK = ["The western wall has fallen towards the ford. Tanks climb the breach from the salt at Ebb, and at Flood the sea stands in front of it.", "A gap in the wall towards the sill. At Flood the rock is an island.", "The creek below the cliff has undercut the northern wall. The tide fills it.",
        "The dry river has washed the western wall away. The Flood comes up the canyon.", "A gap in the wall towards the flats of the bay."]

# ---- Roads: the caravan road from the desert in the south to the coast in the north, and ways that join it. They lie dry at every tide, except on strands and salt ----
ROADS = [[(1300, 2300), (1290, 1980), (1322, 1840), (1290, 1720), (1284, 1640), (1298, 1560), (1300, 1490), (1240, 1440), (1184, 1370), (1172, 1290), (1160, 1180), (1146, 1070), (1138, 990), (1172, 928), (1236, 890), (1256, 800), (1246, 690), (1190, 616), (1120, 600), (1080, 560), (1050, 490), (1066, 430), (1050, 372)],
         [(1580, 890), (1510, 902), (1450, 910)], [(1138, 990), (1112, 958), (1074, 941)], [(1490, 440), (1500, 500), (1536, 556), (1590, 600), (1596, 650), (1588, 690), (1600, 746), (1620, 820)], [(1450, 1410), (1376, 1424), (1310, 1436), (1236, 1436)],
         [(1000, 1570), (1056, 1552), (1112, 1520), (1130, 1450), (1184, 1370)], [(890, 1570), (820, 1500), (770, 1430), (700, 1380), (616, 1380), (556, 1406), (490, 1420)], [(490, 1490), (536, 1540), (566, 1600), (572, 1700), (578, 1800), (600, 1930), (622, 2100), (650, 2500)],
         [(420, 1420), (400, 1360), (420, 1290), (452, 1230), (446, 1170), (410, 1096), (356, 1046), (310, 980)], [(300, 880), (280, 800), (250, 700), (280, 630), (330, 596), (384, 546), (420, 480)], [(500, 430), (552, 448), (600, 450), (640, 424), (676, 420)], [(540, 446), (566, 496), (610, 556), (640, 590)], [(840, 404), (880, 372), (940, 350)], [(1080, 350), (1130, 350), (1190, 392), (1326, 404), (1390, 392), (1450, 380)],
         [(1540, 1350), (1588, 1300), (1606, 1240), (1680, 1160), (1722, 1060), (1720, 980), (1680, 920)], [(1540, 330), (1600, 250), (1690, 150)], [(1290, 1720), (1390, 1680), (1480, 1662), (1550, 1690)], [(600, 1900), (690, 1890), (780, 1850), (850, 1880), (930, 1890)]]

for road in ROADS:                              # into the bases they go on as a track to the command
    for end, where in ((0, 0), (-1, len(road))):
        for s in STARTS:
            far = math.dist(road[end], s["land"])
            if 30 < far < 130:
                road.insert(where, tuple(q + (o - q) * 24 / far for q, o in zip(s["land"], road[end])))
                break

# ---- What lives there ----
OASES = [(1190, 1300, 30), (1100, 1410, 40), (484, 1650, 44), (430, 1626, 32), (450, 1400, 60), (380, 1480, 40), (530, 1440, 40), (900, 1720, 30), (440, 1250, 34), (400, 1140, 26), (1660, 966, 30), (1530, 740, 28), (1110, 420, 26), (1216, 900, 30), (660, 1420, 30), (1310, 1770, 30), (590, 1840, 30), (330, 330, 26), (960, 420, 26), (1250, 1220, 20), (1640, 1220, 22)]
VILLAGES = [(1090, 1484, 34, 7), (870, 230, 34, 7), (1700, 262, 30, 5), (1660, 170, 26, 4), (226, 410, 32, 6), (180, 690, 32, 6), (1748, 1024, 32, 6), (700, 1432, 26, 5), (1224, 628, 28, 5), (262, 1440, 26, 4), (1370, 440, 26, 4), (180, 1036, 26, 4), (1080, 210, 26, 5), (650, 180, 24, 4)]       # x, z, radius, houses
FAR_VILLAGES = [(1220, 2080, 36, 8), (560, 2130, 34, 7)]
HOUSES = {"house-a": (10, 10), "house-b": (14, 10), "house-c": (12, 12), "dovecote": (6, 6), "water-tower": (8, 8), "clock-tower": (20, 20)}
CLOSED = {"dovecote", "water-tower", "clock-tower"}
# Vents that belong to nobody: around the great fortress, in the mangroves and in the canyons of the south
FREE_VENTS = [("Island Vent", "flats", (1064, 740)), ("Mesa Vent", "flats", (700, 940)), ("Shoal Vent", "flats", (1050, 1190)), ("Mangrove Vent", "flats", (1272, 286)), ("East Canyon Vent", "field", (1480, 1656)), ("South Vent", "field", (1296, 1830)), ("West Canyon Vent", "field", (690, 1880))]
MIDDLE_VENTS = {1: "Lagoon Vent", 3: "Slot Vent", 5: "Old Shore Vent", 7: "Dune Vent"}      # between a start and the next, where no fort holds the prize


# ---- Tools ----

def region(x, z, points, gap=9.0):
    """Like area(), with fewer points on the line: many times faster on a big map."""
    line = curve([*points, points[0]], gap)
    far, _, _ = near_line(x, z, line)
    return np.where(tools._inside(x.astype(np.float32), z.astype(np.float32), line[:, :2].astype(np.float64)), far, -far)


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


def ways_near(x, z, lines, gap=8.0):
    """Metres to the nearest of some plain lines."""
    return np.minimum.reduce([near_line(x, z, curve([p[:2] for p in l], gap))[0] for l in lines])


def river_place(x, z, lines, stretch=3.4):
    """Coordinates that follow the nearest line: along it (drawn out) and across it, so that noise in them looks like the braids of a river."""
    best = None
    for n, l in enumerate(lines):
        c = curve(l, 8.0)
        far, at, side = near_line(x, z, c)
        here = (far - along(c, at, 2), at * 8.0 / stretch + 700 * n, far * side)
        best = here if best is None else tuple(np.where(here[0] < best[0], new, old) for new, old in zip(here, best))
    return best[1].astype(np.float32), best[2].astype(np.float32)


def in_cells(mask):
    """A mask on the grid, grown to whole cells of 2 m."""
    k = 2 // tools.GRID
    return np.repeat(np.repeat(mask.reshape(mask.shape[0] // k, k, mask.shape[1] // k, k).any((1, 3)), k, 0), k, 1)


def strata(e):
    """Hard layers stand as cliffs, soft ones lie as terraces between them. e is the height that the rain has left, in metres above the plain."""
    return np.interp(e, [-1, 0, 2.2, 3.4, 4.6, 7.0, 7.9, 9.6, 12.2, 13.0, 15, 19, 20.4, 26], [-0.2, 0, 1.0, 2.2, 7.4, 8.2, 12.2, 12.9, 13.6, 17.0, 17.6, 18.2, 20.2, 21.0]).astype(np.float32)


def tableland(w):
    """The high desert: blocks between the dry rivers, eaten by rain, with cliffs where the layers are hard. Metres above the plain, metres inside a block, and which block."""
    c = Coarse(w)
    bx = c.x + 34 * noise(c.x, c.z, 190, SEED + 60, 2) + 13 * noise(c.x, c.z, 60, SEED + 61, 2) + 5 * noise(c.x, c.z, 22, SEED + 62)
    bz = c.z + 34 * noise(c.x, c.z, 190, SEED + 63, 2) + 13 * noise(c.x, c.z, 60, SEED + 64, 2) + 5 * noise(c.x, c.z, 22, SEED + 65)
    each = [region(bx, bz, t) for t in TABLES]
    d = np.maximum.reduce(each)
    e = np.interp(d, [0, 14, 60, 150, 320], [0, 8.5, 12, 16.5, 22]) + step(0, 60, d) * (4.0 * noise(c.x, c.z, 170, SEED + 66, 3) + 1.6 * noise(c.x, c.z, 45, SEED + 67, 2))
    e += 9 * step(0.30, 0.70, noise(c.x, c.z, 210, SEED + 68, 2)) * step(40, 110, d)
    valley = lines_near(bx, bz, WADIS)[0]
    e = np.maximum(np.where(d > 0, mix(e, 0, step(-16, 2, valley)), 0), 0)
    e = erode(e, 34, strong=0.010, soft=np.exp(1.1 * noise(c.x, c.z, 90, SEED + 69, 3)), power=0.5, creep=0.015, fill=0.7, sea=0.05)
    e = finer(w, e, 3.0)
    e = e + step(0.5, 4, e) * (0.9 * noise(w.x, w.z, 34, SEED + 70, 3) + 0.5 * noise(w.x, w.z, 12, SEED + 71, 2))
    share = np.stack([finer(w, step(-90, 10, q), 12) for q in each])
    return e, finer(w, d, 4), share


def dunes(w, u, v, dune, middle):
    """
    A dune sea in metres above its sand, 0 to about 1 high for the great crests. They lie across the wind, far apart in the middle and close at the edge, gentle to
    windward and steep to lee. Where two crests meet or end, that comes from a second field of waves which takes over there.
    """
    x, z = w.x, w.z
    out = np.zeros(w.shape, np.float32)
    for n, (long, turn, least, most) in enumerate(((78, -7, 40, 130), (47, 6, 4, 90), (31, 13, -26, 40))):
        c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        a = u * c + v * s + 0.75 * long * noise(x, z, 210, SEED + 140 + n, 2) + 0.28 * long * noise(x, z, 64, SEED + 150 + n, 2)
        t = np.mod(a / long, 1)
        wave = np.where(t < 0.76, step(-0.12, 0.82, t), step(1.0, 0.74, t))
        there = step(-0.5, 0.55, noise(u * 1.15, v * 0.62, 105, SEED + 160 + n, 3))                 # crests rise, sink and end
        inside = step(least - 30, least + 26, dune + 14 * middle) * (1 if n == 0 else step(most + 30, most - 26, dune + 14 * middle))
        out = np.maximum(out, wave * there * inside * long / 78)
    return blur(out, 1.6)


def crescents(w, dune, free, u, v):
    """Crescent dunes that have left the dune sea and run ahead of it, small ones faster and further than large ones. Their horns point the way the wind blows."""
    dice, out, spots = np.random.default_rng(SEED + 170), np.zeros(w.shape, np.float32), []
    for low, high, count, reach in ((30, 42, 10, 50), (18, 27, 16, 80), (9, 14, 22, 120)):
        found = 0
        for _ in range(9000):
            px, pz = dice.uniform(60, WIDE - 60), dice.uniform(60, HIGH - 60)
            if noise(np.float32([[px]]), np.float32([[pz]]), 110, SEED + 171)[0, 0] < 0.12:             # they travel in swarms
                continue
            here = float(pick(dune, [px], [pz])[0])
            wide = dice.uniform(low, high)
            upwind = float(pick(dune, [px - WIND[0] * reach], [pz - WIND[1] * reach])[0])
            if not -reach < here < -6 or upwind < here or float(pick(free, [px], [pz])[0]) < wide * 1.15 or any(math.hypot(px - q[0], pz - q[1]) < (wide + q[2]) * 1.15 for q in spots):
                continue
            spots.append((px, pz, wide))
            found += 1
            if found == count:
                break
    for px, pz, wide in spots:
        k = int(2.2 * wide / tools.GRID)
        r, c = int((pz + BEYOND) / tools.GRID), int((px + BEYOND) / tools.GRID)
        part = (slice(r - k, r + k), slice(c - k, c + k))
        x, z = w.x[part] - px, w.z[part] - pz
        lean, one, fat = dice.uniform(-0.28, 0.28), dice.uniform(0.75, 1.25), dice.uniform(0.8, 1.25)
        a = x * WIND[0] + z * WIND[1] + 0.10 * wide * noise(w.x[part], w.z[part], wide, SEED + 28, 2)
        b = z * WIND[0] - x * WIND[1] + 0.14 * wide * noise(w.x[part], w.z[part], wide * 1.1, SEED + 29, 2)
        b, a = b * np.where(b > 0, one, 1 / one), a - lean * b
        s = np.clip(1 - (b / wide) ** 2, 0, 1)
        crest = wide * 0.95 * (1 - s) - 0.2 * wide
        back = np.clip(1 - (crest - a) / (wide * fat * (0.25 + 1.0 * s)), 0, 1)
        front = np.clip(1 - (a - crest) / (0.10 * wide + 0.20 * wide * s), 0, 1)
        out[part] = np.maximum(out[part], np.where(a < crest, step(0, 1, back), front) * s ** 0.7 * wide * 0.125)
    return blur(out, 1.0)


def drained(w, height, level=3.0):
    """No pond without a way to the sea: every hollow that would hold water at Flood but does not get any is filled. Returns the new height and how many hollows there were."""
    k = 2 // tools.GRID
    low = np.minimum.reduce([height[a::k, b::k] for a in range(k) for b in range(k)]) < level
    parts, count = nd.label(low, np.ones((3, 3), int))
    sizes = np.bincount(parts.ravel())
    sizes[0] = 0
    dry = (parts > 0) & (parts != sizes.argmax())
    dry = np.repeat(np.repeat(nd.binary_dilation(dry), k, 0), k, 1)
    return np.where(dry, np.maximum(height, level + 0.12), height).astype(np.float32), count - 1


# ---- The land ----

def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    r = {}
    large, middle, small = noise(x, z, 160, SEED + 1, 3), noise(x, z, 46, SEED + 2, 3), noise(x, z, 12, SEED + 3, 3)
    u, v = x * WIND[0] + z * WIND[1], z * WIND[0] - x * WIND[1]
    # ---- The coast ----
    bx, bz = bend(w, SEED + 10, (150, 20), (58, 13), (22, 5), (8, 1.8))
    land = np.maximum(region(bx, bz, SHORE), region(bx, bz, OUTLAND))
    spit = lines_near(bx, bz, [SPIT])[0]
    isle = np.maximum.reduce([region(bx, bz, i) for i in ISLES])
    away = -np.maximum.reduce([land, spit, isle])
    jx, jz = bend(w, SEED + 18, (110, 16), (36, 6), (12, 2))
    kx, kz = bend(w, SEED + 20, (130, 22), (46, 11), (17, 4), (7, 1.2))
    qx, qz = bend(w, SEED + 32, (90, 13), (32, 6), (11, 2))
    broad = np.clip(0.72 + 0.8 * noise(x, z, 230, SEED + 4, 2), 0.3, 1.7)                     # here a wide flat, there deep water close to the shore
    height = np.interp(away / broad, [-40, -14, 0, 26, 60, 110, 260], [2.4, 1.5, 0.35, -0.5, -1.8, -4.0, -7.5]) + 0.35 * middle * step(6, 40, away) + 0.5 * large * step(40, 120, away)
    # ---- Reef: it grows along the drop, so it follows the shore and not the frame, with gaps where fresh water comes, and heads of coral behind it ----
    line = 52 + 26 * noise(x, z, 260, SEED + 12, 2) + 9 * noise(x, z, 60, SEED + 13, 2)
    reef = 15 + 8 * noise(x, z, 50, SEED + 14, 2) - np.abs(away - line) - 60 * step(0.02, 0.30, noise(x, z, 240, SEED + 15, 2)) - 40 * step(0.30, 0.45, noise(x, z, 75, SEED + 16, 2))
    heads = step(0.40, 0.55, noise(x, z, 17, SEED + 17, 3)) * step(-60, -14, reef) * step(12, 40, away)
    coral = np.maximum(step(-5, 6, reef), heads) * step(8, 24, away)
    lagoon = region(bx, bz, LAGOON)
    coral = coral * step(-6, -26, lagoon)
    height = np.maximum(height, mix(-9, -0.25 + 0.50 * small + 0.45 * middle, coral))
    # ---- Plans that lie on top of the land ----
    roads = ways_near(*bend(w, SEED + 34, (60, 5), (22, 1.6)), ROADS)
    dune = np.maximum.reduce([region(*bend(w, SEED + 24, (120, 30), (40, 12)), l) for l in DUNES])
    mound = np.maximum.reduce([q * (1 + 0.25 * noise(x, z, 34, SEED + 39, 2)) - np.hypot(bx - a, bz - b) for a, b, q, _ in VILLAGES + FAR_VILLAGES])
    lake = region(kx, kz, LAKE)
    homes_ = np.min([np.hypot(x - s["land"][0], z - s["land"][1]) for s in STARTS], axis=0)
    # ---- The plain: either dry land or salt flat, with a low step between them ----
    pan = np.maximum.reduce([q * (1 + 0.5 * noise(x, z, q * 1.3, SEED + 23, 2)) - np.hypot(kx - a, kz - b) for a, b, q in PANS])
    flat = np.maximum(0.9 * noise(x, z, 150, SEED + 6, 4) + 0.41 - 0.17 * step(620, 480, z) + 0.15 * step(1300, 1450, x) * step(1050, 1200, z), step(-12, 14, pan) - 0.4) - 1.2 * step(36, 14, roads) - 1.5 * step(134, 104, homes_) - 1.2 * step(-30, -8, mound) - 1.5 * step(-30, 0, dune) - 0.5 * step(50, 16, np.minimum(land, -lake)) * (pan < -14)
    dry = step(0.13, -0.17, flat + 0.02 * small)                                   # a long soft beach, no step
    plain = mix(1.42 + 0.16 * middle, 3.55 + 0.35 * large + 0.22 * middle + 0.05 * small, dry)
    height = mix(height, plain, step(8, 40, land + 8 * middle))
    height = np.maximum(height, np.interp(spit, [-10, 0, 7, 16], [-9, 0.4, 3.0, 3.8]) + 0.3 * small)
    height = np.where(isle > -4, np.maximum(height, np.interp(isle, [-4, 0, 4, 9, 13, 30], [-1, 0.6, 1.6, 3.4, 5.0, 5.8]) + 0.5 * middle), height)
    ledge = noise(x + 14 * middle, z, 105, SEED + 7, 4) + 0.12 * small
    ledges = (3.0 * step(0.44, 0.475, ledge) + 1.8 * step(0.58, 0.61, ledge)) * step(10, -14, dune) * step(30, 60, land) * step(0.97, 1.0, dry) * step(12, 26, roads) * step(110, 124, homes_)        # low cliffs of limestone with rubble at their foot
    height = height + ledges
    # ---- The tableland ----
    e, d, share = tableland(w)
    for mx, mz, radius, tall in MESAS:
        q = radius - np.hypot((bx - mx) * (1 + 0.25 * math.sin(mx)), (bz - mz) * (1 - 0.25 * math.sin(mx))) + 0.42 * radius * noise(x, z, radius * 1.1, SEED + 19, 2)
        e = np.maximum(e, np.interp(q, [-0.75 * radius - 3, 0, 5, 9, radius], [0, 2.6, 4.8, 7.9, 9]) * min(1, tall / 12) + max(0, tall - 12) * 1.1 * step(0.35 * radius, 0.6 * radius, q))
    for l in FINS:
        fin = lines_near(bx, bz, [l])[0] + 3.5 * noise(x, z, 20, SEED + 17, 2)
        e = np.maximum(e, np.interp(fin, [-9, -1, 2, 5, 9], [0, 2.6, 7.9, 13.2, 14.5]))
    above = strata(e + 0.35 * small * step(1, 3, e))
    height = np.where(above > 0.05, np.maximum(height, mix(height, 3.4, step(0.05, 1.0, above))), height) + above * step(-6, 10, land)
    # ---- Dry rivers: a floor of gravel with braids in it, and low terraces beside it ----
    valley, half, floor, _ = lines_near(jx, jz, WADIS)
    braid = ridges(*river_place(jx, jz, WADIS), 26, SEED + 21, octaves=2)
    bed = floor + 0.12 * middle - 0.45 * step(0.80, 0.97, braid) * (floor > 2.6) + 0.10 * np.clip(-valley, 0, 30)
    height = mix(height, np.minimum(height, bed), step(-10, 1, valley))
    # ---- The salt lake ----
    pools = step(0.40, 0.64, noise(x, z, 52, SEED + 22, 3)) * step(16, 46, lake)
    salt = 0.95 - 0.35 * step(0, 90, lake) + 0.13 * middle + 0.10 * large
    low = np.minimum(height, np.interp(lake, [-24, -8, 6, 16], [3.6, 2.4, 1.15, 0.9]))
    low = mix(low, salt, step(2, 22, lake))
    height = mix(height, np.where(above > 1.5, height, low), step(-26, -6, lake))
    height = mix(height, np.minimum(height, -0.45 + 0.1 * small), pools * (above < 0.5))
    # ---- Flats where the tide goes far inland ----
    tide = np.maximum(lines_near(jx, jz, FLATS)[0] + 6 * middle, lines_near(x, z, APRONS)[0] + 4 * middle)
    height = mix(height, np.minimum(height, 1.15 + 0.16 * middle), step(-9, 3, tide))
    # The strands are wide and ragged: old sea bed, on which the salt lies white
    old = ways_near(jx, jz, STRANDS) - 50 - 46 * noise(x, z, 90, SEED + 41, 3)
    height = mix(height, np.minimum(height, 1.50 + 0.14 * middle), step(5, -7, old) * (above < 0.5) * step(-3, -10, mound) * step(104, 122, homes_))
    # ---- Lagoon behind the spit, with creeks between the mangroves ----
    height = mix(height, np.minimum(np.maximum(height, 0.55 + 0.30 * middle + 0.12 * small), 1.4), step(-2, 12, lagoon) * (spit < 2))
    height = mix(height, np.minimum(height, -0.7), step(0.86, 0.97, ridges(bx, bz, 60, SEED + 25, octaves=2)) * step(0, 10, lagoon))
    # ---- Sand ----
    way, _, deep, _ = lines_near(qx, qz, [DEEP])
    sandy = step(-46, 30, dune + 12 * middle) * (1 - step(0.8, 3, above)) * step(-4, 24, land) * step(-4, -22, lake) * step(-8, -26, valley) * step(-4, -18, tide)
    waves = dunes(w, u, v, dune, middle) * sandy
    height = height + sandy * 0.35 + 5.8 * waves
    clear = np.minimum.reduce([roads - 10, homes_ - 118, np.where(above > 0.3, 0, 60), -valley + 8, np.where(way > -44, 0, 60), np.where(land < 10, 0, 60), -tide]).astype(np.float32)
    crescent = crescents(w, dune, clear, u, v)
    height = height + crescent
    # The wind heaps sand against every cliff that faces it.
    behind = nd.shift(np.minimum(above, 6), (-11 / tools.GRID, -11 / tools.GRID), order=1, mode="nearest")
    drift = step(1.0, 5.0, blur(behind, 5)) * (above < 0.8) * step(-6, -20, lake) * step(-6, -18, valley) * step(0.0, 0.5, noise(x, z, 70, SEED + 48, 3) + 0.25) * step(16, 30, land)
    height = height + 0.9 * drift * step(0.8, 0.2, above)
    # Tongues that the wind has driven up the cliffs: soft ways up, with ragged edges
    tongue = np.zeros(w.shape, np.float32)
    for l in TONGUES:
        inside, half, _, at = lines_near(jx, jz, [l], 4)
        inside = inside + 0.35 * half * noise(x, z, 26, SEED + 26, 3)
        top, bottom = (float(np.median(height[part & (inside > 0)])) for part in (at > 0.9, at < 0.05))
        climb = mix(bottom, top, step(0.0, 1.0, at) * 0.5 + at * 0.5) + 0.5 * middle + 0.7 * np.clip(inside / half, 0, 1)
        k = step(-0.2 * half - 3, 0.5 * half, inside) * step(0, 0.10, at) * step(1.0, 0.93, at)
        height = mix(height, climb, k)
        # Sand lies deep at the foot and wide to both sides; higher up only streaks of it are left between the stones.
        streak = noise(u, v, 17, SEED + 46, 3, stretch=1.0) + 0.6 * noise(v, u, 9, SEED + 47, 2)
        tongue = np.maximum.reduce([tongue, k * step(1.35 * at - 0.55, 1.35 * at - 0.15, 0.5 + 0.7 * streak), step(-1.1 * half, 0.2 * half, inside + 0.4 * half * middle) * step(0.42, 0.10, at) * step(0, 0.06, at)])
    # ---- Deep water: sharms, inlet, and the channel through the lake, with creeks that drain the salt into it ----
    sharm, _, depth, _ = lines_near(qx, qz, SHARMS)
    cut = np.where(sharm > 3, -np.minimum(depth, 1.3 + 0.17 * (sharm - 3)), np.interp(sharm, [-24, -7, 3], [2.6, 1.2, -1.3]))
    height = mix(height, np.minimum(height, cut), step(-26, -8, sharm) * (above < 2) + step(-3, 2, sharm) * (above >= 2))
    water = creeks(w, (lake > 2) & (above < 0.4) & (way < 0), (way >= 0) & (lake > -40), SEED + 27, wild=1.5, size=34)
    creek = carve(water, 700, 2.4, 0.62, power=0.40, most=8) * step(2, 14, lake) * step(26, 0, way)
    height = height - creek * (height > -0.3)
    way = way + 0.10 * np.clip(way + 40, 0, 40) * middle
    cut = np.where(way > 0, -np.minimum(deep, 0.7 + 0.16 * way), np.interp(way, [-30, 0], [0.9, -0.7]))
    height = mix(height, np.minimum(height, cut), step(-34, -8, way))
    open_sea = 27 - near_line(qx + 24 * noise(x, z, 150, SEED + 33, 2), qz + 24 * noise(x, z, 150, SEED + 35, 2), curve(SEALANE, 10))[0]
    height = mix(height, np.minimum(height, -3.6 + 0.5 * middle), step(-40, 2, open_sea + 10 * middle))
    # Sills: ragged bars of salt and stones right across the channel. In the middle ships find just enough water, at the sides the stones lie high.
    sill = np.maximum.reduce([step(b + 7, b - 5, np.abs(z - c + (0.45 if c > 700 else -0.35) * (x - a)) + 15 * noise(x, z, 30, SEED + 44, 3) + 4 * small) * step(80, 60, np.hypot(x - a, z - c)) for a, c, b in SILLS])
    heaps = np.where(z < 700, step(-3, -12, way), step(15, 5, way)) * step(-0.05, 0.35, noise(x, z, 11, SEED + 45, 3)) * sill
    height = mix(height, np.where(way > -2, SILL + 0.02 * small + 0.75 * heaps, np.minimum(height, np.interp(way, [-26, -2], [0.6, SILL]))), sill * step(-34, -18, way))
    # ---- Bases ----
    height, bases = homes(w, height, STARTS, SEED + 40)
    r.update(bases)
    # ---- Villages stand on mounds, and roads on low dams that the Flood does not reach ----
    free = (above < 0.6) & (bases["base"] < -8) & (bases["basin"] < 0.1)
    height = np.where(free & (mound > -12), np.maximum(height, mix(height, 4.2 + 0.1 * middle, step(-12, 1, mound))), height)
    road = 5.0 - roads
    wet = np.maximum(way, sharm)
    calm = blur(height, 7)
    bed = np.where(lake > 0, calm, np.maximum(calm, 3.4))
    height = mix(height, bed, step(-12, 0, road) * (1 - bases["top"]) * step(-3, -9, wet) * (1 - sill))
    # ---- Strands of old sea bed, where the Flood joins the outer sea with the lake ----
    strand = 21 - ways_near(qx, qz, STRANDS) + 5 * middle.clip(-0.6, 1)
    cross = (road > -3) & (tide > -6) & (above < 1)
    height = np.where(cross & (tide > -6), np.where(height > 1.7, np.minimum(height, STRAND), np.maximum(height, STRAND)), height)
    height = mix(height, np.minimum(height, STRAND + 0.16 * np.clip(-strand, 0, 20)), step(-20, -8, strand) * (above < 1.5) * (1 - bases["top"]))
    height = mix(height, STRAND + 0.03 * small.clip(-1, 1), step(-7, -1, strand) * step(0.9, 1.5, height) * step(-2, -8, np.maximum(wet, np.minimum(wet, sharm))) * (1 - bases["top"]))
    height = mix(height, blur(height, 5), step(-7, -2, road) * step(-34, -24, np.maximum(tide, strand)) * (above < 1) * step(-4, -10, wet))          # no steps where a road goes down to a ford
    # ---- Fortresses ----
    r["forts"], r["prizes"], built = [], [], np.zeros(w.shape, np.uint8)
    for k, fort in enumerate(FORTS):
        # A vent lies in each court: where the walls and the lanes from the gates are farthest away it stays free, and only then the houses are placed.
        f = forts.raise_fort(w, height, dict(fort, seed=SEED + k, inside=[], keep=False))
        room = nd.distance_transform_edt((f["court"] > 0) & (f["built"] == 0)) * tools.GRID
        for gx, gz in f["gates"] + f["breaches"]:
            room = np.minimum(room, 0.8 * np.hypot(x - gx, z - gz) - 4)
        at = int(room.argmax())
        prize = (2 * int(x.flat[at] // 2) + 1.0, 2 * int(z.flat[at] // 2) + 1.0)
        r["prizes"].append(prize)
        f = forts.raise_fort(w, height, dict(fort, seed=SEED + k, free=[(*prize, 16)]))
        # They stand on crags: the ground falls away within one cell of the rules, so that nobody drives along the face of the rock from a gate to the gap.
        near, level = f["level"] > 0, (f["court"] > 0) | (f["built"] > 0)
        crag = in_cells(near & ((f["built"] > 0) | (f["court"] > 0)))
        on_way = nd.distance_transform_edt((np.maximum(f["way"], f["rubble"]) < 0.3) | level) * tools.GRID < 5
        height = np.where(near & ~on_way, np.where(crag, fort["floor"], height), f["height"]).astype(np.float32)
        for px, pz in f["breaches"]:                    # the fallen wall lies there as an uneven cone, not as a plank
            far, near_way = nd.distance_transform_edt((np.maximum(f["way"], f["rubble"]) < 0.3) | level, return_indices=True)
            far = far * tools.GRID + 5 * noise(x, z, 15, SEED + 42, 3)
            cone = f["height"][tuple(near_way)] - 0.42 * np.maximum(far, 0) + 0.25 * noise(x, z, 7, SEED + 43, 2)
            here = (np.hypot(x - px, z - pz) < 50) & near & ~level & (cone < f["height"][tuple(near_way)] + 0.3) & (far > 1)
            height = np.where(here, np.maximum(height, cone), height).astype(np.float32)
        built = np.maximum(built, f["built"])
        r["forts"].append({q: f[q] for q in ("things", "gates", "breaches", "plan")})
        for q, field in (("way", f["way"]), ("level", crag.astype(np.float32)), ("court", f["court"].astype(np.float32)), ("rubble", f["rubble"]), ("grass", f["grass"])):
            r["fort_" + q] = np.maximum(r.get("fort_" + q, 0), field)
    # ---- Quicksand: where the salt is wet below, around the brine pools and in patches along the shore of the lake ----
    soft = step(0.30, 0.42, noise(x, z, 58, SEED + 36, 3)) * step(2, 9, lake) * step(44, 26, lake)
    ring = step(0.14, 0.26, noise(x, z, 52, SEED + 22, 3)) * step(16, 46, lake)
    bank = step(-36, -28, way) * step(-8, -13, way) * step(0.12, 0.26, noise(x, z, 70, SEED + 37, 2)) * (lake > 20)
    lanes = np.minimum.reduce([near_line(jx, jz, curve(l, 9))[0] for l in LANES])
    quick = np.maximum.reduce([soft, ring * (pools < 0.6), bank]) * (above < 0.4) * (r["fort_level"] < 0.05) * (r["fort_way"] < 0.05) * (crescent < 0.2) * step(-12, -20, road) * (sill < 0.05) * step(11, 17, lanes) * (bases["top"] < 0.05) * (bases["ramp"] < 0.05) * (height > -0.7)
    height = mix(height, np.minimum(height, 0.55 + 0.05 * small), quick * step(0, 6, lake))
    height, ponds = drained(w, height)
    # Where two rules of the ground meet, a thin step can be left on open sand. The wind would fill it: every step that is no cliff, no wall and no bank of the sea is smoothed away.
    n = 8 // tools.GRID | 1
    steps = (nd.maximum_filter(height, 3) - nd.minimum_filter(height, 3) > 0.22 * tools.GRID) & (nd.minimum_filter(height, n) > 1.2) & (dune < 8) & (crescent < 0.4) & (bases["ramp"] < 0.05)
    rock = nd.maximum_filter(np.maximum.reduce([above, 3 * r["fort_level"], 3 * r["fort_way"], 3.0 * (built > 0), ledges]), 12 // tools.GRID | 1) > 0.3
    height = mix(height, blur(height, 7), np.clip(2.2 * blur(nd.maximum_filter((steps & ~rock).astype(np.float32), n), 4), 0, 1) * step(0.35, 0.0, blur(rock.astype(np.float32), 3)))
    # The rain leaves ripples all over the tableland. They took two thirds of the triangles of the ground (game/Budget.cs), and nobody sees them from above.
    height = (height + step(0.6, 2.0, above) * np.clip(blur(height, 3) - height, -0.4, 0.4)).astype(np.float32)
    height, _ = drained(w, height)
    print(f"{ponds} hollows without a way to the sea are filled")
    r["houses"] = settle(w, mound, road, above, height)
    for name, hx, hz, turned in r["houses"]:
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        built[(np.abs(x + tools.GRID / 2 - hx) < a / 2) & (np.abs(z + tools.GRID / 2 - hz) < b / 2)] = 2 if name in CLOSED else 3
    # ---- What grows: palms where the dry rivers bring water, mangroves in the lagoon ----
    clear = (above < 0.5) & (bases["ramp"] < 0.05) & (r["fort_level"] < 0.05) & (road < -9) & (height > 1.5) & (lake < -6) & (built == 0) & (ledges < 0.1) & (strand < -4) & (homes_ > 122)          # no palms where the base grows
    moist = np.maximum.reduce([step(q * 1.6, q * 0.3, np.hypot(bx - a, bz - b)) for a, b, q in OASES])
    grove = (clear & (moist * 1.5 + 0.8 * noise(x, z, 26, SEED + 50, 3) > 0.78) & (moist > 0.05)).astype(np.float32)
    clearing = np.hypot(x - 1272, z - 286) + 8 * middle
    mangrove = ((lagoon > 3) & (height > -0.2) & (height < 1.6) & (noise(x, z, 34, SEED + 51, 3) > -0.22) & (bases["base"] < -10) & (road < -8) & (clearing > 21)).astype(np.float32)
    height = mix(height, 0.75, step(26, 17, clearing))
    r.update(height=height.astype(np.float32), built=built, land=np.maximum(land, isle), large=large, middle=middle, small=small, spit=spit, reef=coral, above=above, valley=valley, braid=braid, lake=lake, pools=pools, lagoon=lagoon, dune=dune, waves=waves, sandy=sandy, drift=drift, crescent=crescent, tongue=tongue,
             sharm=sharm, way=way, sill=sill, heaps=heaps, creek=creek, pan=pan, strand=strand, tide=tide, old=old, dry=dry, ledges=ledges, road=road, mound=mound, quick=quick, lanes=lanes, grove=grove, moist=moist, mangrove=mangrove, share=share, homes=homes_)
    return w, r


def settle(w, mound, road, above, height):
    """Houses of mud brick on the mounds. They stand on whole cells of the rules, with lanes between them that a tank fits through."""
    dice, out, taken = np.random.default_rng(SEED + 5), [], []
    for vx, vz, radius, most in VILLAGES + FAR_VILLAGES:
        count = 0
        for n in range(500):
            if count == most:
                break
            name = "water-tower" if count == 1 else "dovecote" if count == 4 else dice.choice(["house-a", "house-b", "house-c"], p=[.45, .3, .25])
            turned = dice.random() < 0.5
            a, b = HOUSES[name][::-1] if turned else HOUSES[name]
            hx, hz = vx + dice.uniform(-radius, radius), vz + dice.uniform(-radius, radius)
            hx, hz = 2 * round((hx - a / 2) / 2) + a / 2, 2 * round((hz - b / 2) / 2) + b / 2
            cx, cz = zip(*[(hx + i * (a / 2 + 2), hz + j * (b / 2 + 2)) for i in (-1, 0, 1) for j in (-1, 0, 1)])
            if any(abs(hx - q[0]) < (a + q[2]) / 2 + 5 and abs(hz - q[1]) < (b + q[3]) / 2 + 5 for q in taken) or (pick(mound, cx, cz) < 1).any() or (pick(road, cx, cz) > -5).any() or (pick(above, cx, cz) > 0.5).any() or np.ptp(pick(height, cx, cz)) > 0.6:
                continue
            taken.append((hx, hz, a, b))
            out.append((name, hx, hz, bool(turned)))
            count += 1
    return out


# ---- What it looks like ----

GROUNDS = [("cdbb98", "9d8f78", "wind"), ("b89a6c", "94795a", "trodden"), ("ecdfc0", "b9a58a", "wind"), ("c58c62", "8e5a42", "trodden"), ("c79a72", "8d6a50", "water"), ("d9ccb0", "a48f6c", "water"), ("a98f5c", "7f7046", "trodden"), ("deb982", "b98d58", "wind")]


def worn(n):
    """Tracks of wheels in the ground of a base: they lead from the command to its edges and past the harbour."""
    dice, (lx, lz) = np.random.default_rng(SEED + 200 + n), STARTS[n]["land"]
    out = []
    for k in range(7):
        a = k * math.tau / 7 + dice.uniform(-0.4, 0.4)
        out.append([(lx + math.cos(a + bend_ * t) * far, lz + math.sin(a + bend_ * t) * far) for bend_ in [dice.uniform(-0.9, 0.9)] for t, far in ((0.0, 22), (0.5, 55), (1.0, 88), (1.3, 118))])
    hx, hz = STARTS[n]["harbour"]
    return out + [[(lx + 20, lz + 8), (lx * 0.6 + hx * 0.4 + 14, lz * 0.6 + hz * 0.4), (lx * 0.42 + hx * 0.58, lz * 0.42 + hz * 0.58)]]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, lake, above = r["large"], r["middle"], r["small"], r["lake"], r["above"]
    fine, u, v = noise(x, z, 3.6, SEED + 100, 2), x * WIND[0] + z * WIND[1], z * WIND[0] - x * WIND[1]
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    ashore = np.maximum(r["land"], r["spit"])
    ragged = 0.6 * middle + 0.4 * small + 0.25 * fine
    # Each part of the country has its own stone: red in the east, brown and dark in the south, pale limestone in the north-east. This is how one knows where one is.
    red, brown, dark, rust, pale, _ = r["share"]
    def country(plain, *tones):
        out = c3(plain) * ones
        for tone, how in zip(tones, (red, brown, dark, rust, pale)):
            out = lerp(out, c3(tone), how)
        return out
    pic = lerp(c3("8c8460") * ones, c3("dccda2"), step(-4, 0.2, h + 0.4 * middle))
    pic = lerp(pic, lerp(c3("6a6246") * ones, c3("a48c72"), 0.5 + small), 0.85 * r["reef"])
    # The plain: pale sand near the coast, gravel inland, darker where the wind has left only stones.
    stones = step(0.05, 0.55, noise(x, z, 70, SEED + 101, 4) + 0.2 * fine)
    p = lerp(c3("cdb58c") * ones, c3("e2d2ae"), step(-0.5, 0.6, ragged))
    p = lerp(p, lerp(country("c3a273", "bd8259", "b48d64", "ab865f", "b07a55", "cfb789"), country("d4b98c", "cf9a70", "c8a57c", "bf9c76", "c59068", "dcc89e"), 0.5 + ragged), step(20, 110, r["land"] + 30 * large))
    p = lerp(p, country("94795a", "8a5a42", "80644c", "745a45", "815844", "a18c6c"), 0.62 * stones)
    pic = lerp(pic, p, step(2, 18, ashore + 5 * small))
    # Salt flats in the plain, with a dark wet rim
    damp = step(2.6, 1.75, h + 0.25 * ragged) * step(6, 20, ashore)
    pic = lerp(pic, lerp(c3("b39a74") * ones, c3("cbb793"), 0.5 + ragged), 0.8 * damp)
    # Beds of the dry rivers: washed gravel, grey where the last water ran
    bed = step(-9, 0, r["valley"] + 3 * small)
    pic = lerp(pic, lerp(c3("cbb491") * ones, c3("e0d1b2"), 0.5 + ragged), 0.9 * bed * (above < 6))
    pic = lerp(pic, c3("a29277"), 0.6 * bed * step(0.78, 0.95, r["braid"]))
    pic = lerp(pic, lerp(country("b99468", "b97a50", "ab8056", "9d7650", "a86e4a", "d2bd92"), country("d3b98e", "cf9468", "c49c72", "b8946c", "c0875f", "e6d7b4"), 0.5 + 0.8 * small), 0.6 * step(0.5, 1.5, r["ledges"]))
    # The high ground: bare rock and dark desert varnish, with sand in the hollows
    high = step(1.4, 2.6, above)
    top = lerp(country("b08a60", "b06c46", "a37a54", "8f6b4b", "9d6344", "cdb589"), country("cbab7e", "c88a60", "be986e", "aa8661", "b87d58", "e0cda4"), step(-0.5, 0.6, large + ragged))
    top = lerp(top, country("7d6248", "6f3f2c", "664a37", "54402f", "613c2b", "9a835f"), 0.65 * step(0.05, 0.6, noise(x, z, 60, SEED + 102, 4) + 0.25 * fine))
    cracks = step(0.86, 0.97, ridges(x, z, 38, SEED + 107, octaves=3))
    top = top * (1 - 0.22 * cracks)[..., None]
    pic = lerp(pic, top, high)
    # Cliffs: soft bands of the same stone, a pale cap and a dark foot
    lean = slope(blur(h, 0.8))
    face = step(0.45, 0.95, lean + 0.12 * fine) * step(1.8, 3.4, h)
    k = 0.5 + 0.5 * np.sin(h * 1.9 + 1.2 * middle + 0.4 * small)
    band = lerp(country("9a7048", "8f4a2e", "815638", "6b4a33", "7b442d", "b29668"), country("d2b082", "cd8458", "bd8e62", "a37a56", "b87450", "ecdcb8"), 0.15 + 0.7 * k + 0.2 * fine)
    face = face * step(0.6, 2.2, np.maximum.reduce([above, 3 * r["fort_level"], 1.2 * r["ledges"], 3.0 * (np.abs(r["base"]) < 9) * (lean > 0.5)])) + 0.45 * face * (above < 1.4)
    # ---- Salt ----
    s = lerp(c3("dcd2be") * ones, c3("f4f0e6"), step(-0.4, 0.5, ragged))
    s = lerp(s, c3("c9b796"), 0.8 * step(30, 4, np.maximum(lake, 1.6 * r["pan"]) + 10 * small))
    s = lerp(s, c3("b7a184"), 0.8 * step(0.55, 0.0, h))
    s = lerp(s, c3("dba598"), 0.55 * step(0.20, 0.65, noise(x, z, 120, SEED + 104, 3)))
    s = lerp(s, c3("c3cdb8"), 0.40 * step(0.30, 0.70, noise(x, z, 150, SEED + 108, 3)))
    shore = lake + 5 * middle + 2 * small
    s = lerp(s, c3("a08a66"), 0.5 * step(0.55, 0.9, np.sin(shore * 0.62)) * step(46, 14, shore) * (lake > -9))       # old shores in rings
    border, _ = parcels(x + 3 * small, z + 3 * fine, 15, SEED + 103)
    s = lerp(s, c3("a8957a"), 0.50 * step(1.3, 0.3, border) * step(1.0, 0.4, np.abs(large) * 1.6))
    s = lerp(s, c3("8f7d62"), 0.75 * step(0.12, 0.5, r["creek"]))
    s = lerp(s, c3("b59a74"), 0.75 * step(5.5, 3.5, r["lanes"] + fine + 1.5 * small))
    white = np.maximum(step(-3, 8, lake + 4 * small), 0.9 * step(-3, 8, r["pan"] + 5 * small) * (h < 1.8)) * (above < 1)
    white = np.maximum(white, 0.75 * step(-12, 2, r["strand"] + 8 * middle) * step(2.3, 1.95, h) * step(1.2, 1.5, h))
    white = np.maximum(white, 0.5 * step(-6, 6, r["tide"] + 5 * small) * step(1.7, 1.4, h) * step(0.4, 0.8, h))
    pic = lerp(pic, s, white)
    pic = lerp(pic, lerp(c3("b98f78") * ones, c3("9fb0a0"), 0.5 + middle), 0.7 * step(-0.1, -0.5, h) * step(0, 10, lake))
    bar = r["sill"] * step(-30, -8, r["way"])
    crust = step(-0.15, 0.35, noise(x, z, 9, SEED + 110, 4))
    pic = lerp(pic, lerp(lerp(c3("8a7a5e") * ones, c3("b3a17e"), 0.5 + fine), c3("f1ece0"), 0.85 * crust), 0.95 * bar)
    pic = lerp(pic, lerp(c3("6f5f48") * ones, c3("a08c6a"), 0.5 + fine), 0.8 * r["heaps"])
    # ---- Sand that the wind moves ----
    sand = np.clip(np.maximum.reduce([0.9 * r["sandy"], 0.75 * r["drift"], step(0.05, 0.6, r["crescent"]), step(0.15, 0.7, r["tongue"] + 0.15 * small)]), 0, 1)
    ds = lerp(c3("c98f56") * ones, c3("eac58c"), step(0.05, 0.9, r["waves"] + r["crescent"] / 5 + 0.35 * middle + 0.15 * large + r["tongue"] * (0.42 + 0.35 * small + 0.3 * noise(u, v, 13, SEED + 109, 2, stretch=4)) + 0.12 * r["sandy"]))
    ripple = np.sin((x * WIND[0] + z * WIND[1] + 5 * middle) * 2 * np.pi / 3.3)
    pic = lerp(pic, ds * (1 + 0.03 * ripple + 0.04 * fine)[..., None], sand)
    pic = lerp(pic, band, 0.95 * face * (1 - 0.85 * sand))
    talus = step(0.25, 0.7, blur(slope(h), 5)) * (1 - face) * (h > 1.8) * (1 - sand) * (1 - np.clip(r["ramp"] + r["fort_way"], 0, 1)) * (above < 3) * (above + r["fort_level"] + r["ledges"] > 0.02)
    pic = lerp(pic, lerp(country("8a6a4a", "7c4630", "745238", "634a36", "6d4532", "a48c66"), country("b08d62", "a96a48", "9b7552", "8b6b50", "996246", "ccb588"), 0.5 + 0.8 * fine), 0.65 * talus)
    # ---- What lives ----
    green = lerp(c3("8c8450") * ones, c3("a59a5c"), 0.5 + ragged)
    pic = lerp(pic, green, 0.55 * step(0.12, 0.7, r["moist"] + 0.4 * ragged) * (h > 1.6) * (1 - face) * (above < 1) * (1 - white))
    pic = lerp(pic, lerp(c3("545228") * ones, c3("6e6a38"), 0.5 + small), 0.8 * blur(r["grove"], 2))
    pic = lerp(pic, c3("6d6a45"), 0.6 * step(0, 8, r["lagoon"]) * step(1.5, 0.8, h) * step(-0.6, 0, h))
    pic = lerp(pic, c3("454a2c"), 0.75 * blur(r["mangrove"], 1.5))
    q = r["quick"]
    rings = 0.5 + 0.5 * np.sin(24 * noise(x, z, 40, SEED + 106, 2))
    pic = lerp(pic, lerp(c3("6a593f") * ones, c3("8a785b"), rings * 0.45 + 0.3 * small + 0.2), 0.88 * q)
    pic = lerp(pic, c3("cdbd9c"), 0.6 * step(0.05, 0.4, q) * step(0.9, 0.5, q))
    # ---- What people have trodden and built ----
    people = step(-7, 1, r["mound"] + 3 * small) * (above < 0.6)
    pic = lerp(pic, lerp(c3("8f7550") * ones, c3("b89c70"), 0.5 + ragged), 0.8 * people)
    yard = step(78, 34, r["homes"] + 16 * ragged) * (1 - face)
    pic = lerp(pic, lerp(c3("9c8056") * ones, c3("c2a67a"), 0.5 + ragged), 0.5 * yard)
    # Each base stands on ground of its own: gravel, trodden earth, broken coral, red grit, washed stones, salt, soil under palms, blown sand.
    for n, st in enumerate(STARTS):
        lx, lz = st["land"]
        near = step(150, 95, np.hypot(x - lx, z - lz) + 22 * middle) * step(-14, 6, r["base"] + 6 * small) * (1 - face)
        if not near.any():
            continue
        one, two, how = GROUNDS[n]
        patch = step(-0.15, 0.40, noise(x, z, 24, SEED + 120 + n, 4) + 0.2 * fine)
        g = lerp(c3(one) * ones, c3(two), patch)
        if how == "wind":
            g = g * (1 + 0.10 * np.sin((u + 4 * middle + 2 * small) * 2 * np.pi / 6.5) * step(-0.2, 0.4, noise(x, z, 40, SEED + 130 + n, 2)))[..., None]
        if how == "water":
            g = lerp(g, c3("e3d3b2"), 0.7 * step(0.82, 0.96, ridges(x, z, 40, SEED + 130 + n, octaves=3, stretch=2.2, turn=15)))
        pic = lerp(pic, g * (1 + 0.10 * fine)[..., None], 0.72 * near)
        ruts = np.minimum.reduce([np.abs(near_line(x, z, curve(l, 6))[0] - 1.3) for l in worn(n)])
        pic = lerp(pic, c3("7d6444"), 0.42 * step(1.3, 0.4, ruts + 0.3 * fine) * step(-0.5, 0.2, noise(x, z, 30, SEED + 125, 2)) * near)
        trod = step(52, 20, np.hypot(x - lx, z - lz) + 14 * middle + 6 * small)
        pic = lerp(pic, c3("a3875f"), 0.45 * trod * near)
        stones = np.maximum(stones, near * patch * (0.9 if how != "wind" else 0.2))
    track = step(20, 62, r["homes"] + 10 * middle) * step(-1.2, 1.0, r["road"] + 0.8 * fine) * (h > 1.2) * (lake < 2)
    pic = lerp(pic, c3("7c6448"), 0.35 * step(20, 62, r["homes"] + 10 * middle) * step(-5, -1, r["road"] + fine) * (h > 1.2) * (lake < 2))
    pic = lerp(pic, lerp(c3("a88c66") * ones, c3("c4aa82"), step(-0.8, 0.8, 0.18 * np.sin(r["road"] * 2.6) + ragged)), 0.9 * track)
    court = r["fort_court"] * (1 - np.clip(r["fort_way"], 0, 1) * 0.4)
    pic = lerp(pic, country("4e2f22", "4e2f22", "4e2f22", "4e2f22", "4e2f22", "5c4630"), 0.75 * step(0, 1, blur(r["fort_level"], 3) * 2) * (1 - court) * (r["fort_way"] < 0.3))            # a dark foot of shadow and rubble makes them stand out
    pic = lerp(pic, lerp(c3("cdbd9e") * ones, c3("ece2cc"), 0.5 + ragged), 0.92 * court)
    pic = lerp(pic, c3("a08258"), 0.7 * step(0.25, 0.75, blur(r["fort_way"], 2.5) + 0.45 * noise(x, z, 9, SEED + 126, 3)) * (1 - 0.6 * court))
    pic = lerp(pic, lerp(c3("6f7038") * ones, c3("8e8a4a"), 0.5 + ragged), 0.8 * r["fort_grass"])
    heap = step(0.25, 0.65, r["fort_rubble"] + 0.25 * fine)
    pic = lerp(pic, lerp(c3("8a5638") * ones, c3("c08a62"), 0.5 + 0.9 * fine + 0.3 * small), 0.92 * heap)             # stones in the colour of the walls
    pic *= (1 + 0.05 * fine)[..., None]
    r["high"] = high
    inland = step(4, 24, ashore) * (1 - white)
    more = dict(steep=np.maximum(face, 0.6 * high * cracks), white=white * (1 - q), sand=sand, plain=inland, stones=np.maximum(stones * inland, 0.7 * talus), bed=bed * (1 - white), damp=np.clip(np.maximum(step(0.3, -0.2, h) * step(0, 10, np.maximum(lake, r["lagoon"])), 0.6 * damp * (1 - white)), 0, 1),
                trodden=np.clip(np.maximum.reduce([track, r["fort_way"], people, 0.6 * yard]), 0, 1), court=court * (1 - r["fort_grass"]), heap=heap)
    return np.clip(pic, 0, 1).astype(np.float32), more


# ---- What the rules know ----

def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    def lay(name, where):
        kind[where] = KINDS.index(name)
    ashore, lake, above, road = share(np.maximum(r["land"], r["spit"])), share(r["lake"]), share(r["above"]), share(r["road"])
    lay("desert", (ashore > 24) & (h > 1.3))
    lay("gravel", (share(r["valley"]) > -2) & (lake < 0) & (h > 0.6))
    lay("mud", (share(r["strand"]) > -2) & (lake < 0) & (h > 1.7) & (h < 2.0))
    lay("sand", (share(r["pan"]) > 0) & (h < 1.7))
    lay("mud", (share(r["tide"]) > 0) & (np.hypot(share(w.x) - 700, share(w.z) - 425) < 80) & (h > 0.3) & (h < 1.7))
    lay("mud", (share(r["old"]) < 0) & (lake < 0) & (h > 1.1) & (h < 1.8) & (ashore > 24))                 # salt over wet ground: it carries, but not fast
    lay("mud", (share(r["lagoon"]) > 0) & (h < 1.5))
    lay("sand", lake > 0)
    lay("mud", (lake > 0) & (h < 0.30) & (h > -1.6) & (share(r["sill"]) < 0.3) & (share(r["lanes"]) > 9))
    lay("reef", share(r["reef"]) > 0.4)
    lay("dune", (share(np.maximum(r["sandy"] * step(0.1, 0.35, r["waves"]), r["crescent"] > 0.5)) > 0.5) & (above < 1.5))
    lay("desert", above > 1.0)
    lay("rock", (share(r["high"]) > 0.5) & (share(noise(w.x, w.z, 44, SEED + 80, 3)) > 0.20))
    lay("rock", (share(slope(blur(r["height"], 1))) > 0.42) & (h > 1.6) & (share(r["sandy"]) < 0.4) & (share(r["crescent"]) < 0.3))
    lay("sand", share(r["tongue"]) > 0.5)
    lay("rock", share(r["fort_rubble"]) > 0.8)
    lay("road", (lake > 0) & (share(r["lanes"]) < 7) & (h > 0.1))                # caravans have beaten tracks over the salt
    lay("quicksand", share(r["quick"]) > 0.5)
    lay("mangrove", share(r["mangrove"]) > 0.5)
    lay("desert", share(np.maximum(r["top"], r["fort_level"])) > 0.5)
    lay("grove", share(r["grove"]) > 0.5)
    lay("plain", share(r["mound"]) > -3)
    lay("road", (share(np.maximum(r["road"], np.where(r["fort_way"] > 0.5, 3, -9))) > 0) & (h > 0.3) & (share(r["top"]) < 0.5) & (lake < 4))
    built = cells(r["built"], w, np.max)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        lay(name, built == code)
    return h, kind


def plan(w, r, h, kind):
    """Finds vents and salvage: the same time from each start for the same thing, measured by the clock of the rules."""
    import check_big as check
    from concurrent.futures import ThreadPoolExecutor
    out = {"title": "Salt Coast", "about": "A desert coast. Canyons and dry rivers run down to a salt lake that the sea fills through one narrow inlet. At Ebb it is a white plain and the fastest way to everybody, with quicksand at its rims. At Flood it is a sea, and tanks take the roads around it.",
           "starts": [{**{k: s[k] for k in ("name", "land", "sea", "harbour", "front")}, "landReach": 42, "seaReach": 24} for s in STARTS],
           "forts": [{**f["plan"], "breaches": f["breaches"], "weak": {"place": min(f["breaches"], key=lambda b: math.dist(b, want)), "opens": "Ebb", "how": how}} for f, how, want in zip(r["forts"], WEAK, SIDES)], "bridges": [], "vents": [], "salvage": [],
           "lands": [["Salt lake", "White salt carries everybody at Ebb. At Flood it is a sea."], ["Quicksand", "Dark patches at the rims of the lake and around brine pools. Never stop there."], ["Sills and strands", "Shallow bars where tanks wade through and ships just float over: sills at Ebb, strands at Flood."],
                     ["Dunes", "Loose sand slows everybody. The crests hide you from the other side."], ["Tableland", "High and dry. Up lead canyons, and tongues of sand that the wind has heaped against the cliffs."], ["Reef and mangrove", "Ships cross the reef only at Flood. Hovercraft and soldiers hide in the mangrove."]]}
    field = check.Land(h, kind, out)
    with ThreadPoolExecutor(3) as pool:
        tank = np.stack(list(pool.map(lambda s: field.drive(check.TANK, 0, s["land"]), STARTS))).reshape(8, *h.shape)
        ship = np.stack(list(pool.map(lambda s: field.drive(check.SHIP, 2, s["sea"]), STARTS))).reshape(8, *h.shape)
    tank, ship = np.minimum(tank, 1e4), np.minimum(ship, 1e4)
    names = np.array(KINDS)[kind]
    whole = lambda mask, size: nd.minimum_filter(mask.astype(np.uint8), size) > 0
    open_ = ~np.isin(names, ["wall", "block", "house", "grove", "mangrove", "quicksand", "reef"])
    level = whole(field.level, 7) & whole(open_, 13) & ~nd.maximum_filter(field.ramp, 15) & whole(names != "road", 7)
    never, deep = field.never[check.TANK], field.never[check.SHIP]
    far = lambda places: np.min([np.hypot(field.x - p[0], field.z - p[1]) for p in places], axis=0)
    home, yard = np.stack([np.hypot(field.x - s["land"][0], field.z - s["land"][1]) for s in STARTS]), far([s["harbour"] for s in STARTS])
    forts_off = np.min([np.hypot(field.x - f["middle"][0], field.z - f["middle"][1]) - f["reach"] for f in out["forts"]], axis=0)
    border = np.minimum.reduce([field.x, field.z, w.wide - field.x, w.high - field.z]) > 24
    lake = cells(r["lake"], w)
    dry, floods = level & whole(never, 7) & border & (forts_off > 12), level & whole(~never, 7) & border & (forts_off > 12) & (h > 0.15)
    fits = {"home": dry & (home.min(0) < 125), "field": dry & (nd.minimum_filter(h, 7) > 3.05) & (h < 7) & (home.min(0) > 105), "flats": floods & (home.min(0) > 95), "sea": whole(deep, 15) & border & (yard > 62), "salvage": level & border & (forts_off > 12) & (h > 0.15) & (h < 1.8) & (yard > 60) & (home.min(0) > 100)}
    taken = [tuple(s["front"]) for s in STARTS]
    dice = np.random.default_rng(SEED + 7)
    x, z = field.x.ravel(), field.z.ravel()

    def find(ground, wish, gap, own=0.80, first=()):
        """One place for each start, all equally far away in seconds, and as near to `wish` seconds as the land allows. first: other places of the same vent, which are never there together with these."""
        time_, off = (ship if ground == "sea" else tank), np.full(h.shape, 999.0)
        for p in taken:
            off = np.minimum(off, np.hypot(field.x - p[0], field.z - p[1]) + (15 if p in first else 0))
        mine = [np.flatnonzero(fits[ground] & (off > gap) & (time_[n] < own * np.min(np.delete(time_, n, 0), axis=0))) for n in range(8)]
        off = off.ravel()
        luck = noise(field.x, field.z, 60, int(dice.integers(9999))).ravel() + 0.3 * (lake.ravel() > 0) * (ground in ("flats", "salvage"))
        for wait in sorted(np.arange(wish * 0.45, wish * 2.2, 0.5), key=lambda v: abs(v - wish)):
            spots = []
            for n in range(8):
                at = mine[n][np.abs(time_[n].ravel()[mine[n]] - wait) < max(0.4, 0.044 * wait)]
                if not len(at):
                    break
                near = [np.hypot(x[at] - q[0], z[at] - q[1]) for q in spots]
                at = at[np.argmax(np.minimum(off[at], 120) / 120 + 0.4 * luck[at] - 2.0 * (np.min(near, axis=0) < gap if near else 0))]
                spots.append((float(x[at]), float(z[at])))
            if len(spots) == 8:
                taken.extend(spots)
                print(f"{ground}: {wait:.0f} s", [round(float(time_[n][int(q[1] // 2), int(q[0] // 2)]), 1) for n, q in enumerate(spots)])
                return spots
        print(f"WRONG: no fair places for {ground}: {[(len(m), round(float(time_[n].ravel()[m].min())), round(float(time_[n].ravel()[m].max()))) if len(m) else None for n, m in enumerate(mine)]}")
        return None

    for f, where in zip(r["forts"], r["prizes"]):
        for at in np.argsort(np.hypot(x - where[0], z - where[1]))[:400]:
            ring = field.under(check.EXTRACTOR, int(at), 3)
            if field.site(check.EXTRACTOR, int(at)) == "Fine" and not (field.barred[check.TANK] | field.barred[check.HOVER])[ring].any():
                break
        else:
            print(f"WRONG: no room for a vent in {f['plan']['name']}")
        spot = (float(x[at]), float(z[at]))
        taken.append(spot)
        out["vents"].append({"name": f"{f['plan']['name']} Vent", "ground": "field", "start": None, "places": [spot]})
    for name, kind_, where in FREE_VENTS:
        at = int(np.where((dry if kind_ == "field" else floods) & (far(taken) > 40), np.hypot(field.x - where[0], field.z - where[1]), 1e9).argmin())
        spot = (float(x[at]), float(z[at]))
        print(name, where, spot)
        taken.append(spot)
        out["vents"].append({"name": name, "ground": kind_, "start": None, "places": [spot]})
    for n, name in MIDDLE_VENTS.items():
        a, b = tank[n], tank[(n + 1) % 8]
        good = (dry | floods) & (h < 7) & (far(taken) > 40) & (np.minimum(a, b) < 1.05 * tank.min(0)) & (home.min(0) > 130) & ((n != 1) | (h > 1.85))
        coast = 3 * (nd.distance_transform_edt(~deep) * 2 > 62)                     # ships should have something to fight for too
        at = int(np.where(good, coast + np.abs(np.maximum(a, b) - 54) + 4 * np.maximum(0, 46 - np.minimum(a, b)) + 40 * np.abs(a - b) / np.maximum(np.minimum(a, b), 1), 1e9).argmin())
        spot = (float(x[at]), float(z[at]))
        print(name, spot, round(float(a.flat[at])), round(float(b.flat[at])))
        taken.append(spot)
        out["vents"].append({"name": name, "ground": "field" if dry.flat[at] else "flats", "start": None, "places": [spot]})
    for ground, wish, title in (("home", 11, "Hill Vent"), ("sea", 22, "Sea Vent"), ("flats", 46, "Salt Vent"), ("field", 34, "Desert Vent")):
        choices = [find(ground, wish, 37)]
        if ground != "home" and choices[0]:
            choices.append(find(ground, wish * 1.15, 37, 0.88, first=choices[0]))
        choices = [c for c in choices if c]
        out["vents"] += [{"name": f"{s['name']} {title}", "ground": ground, "start": n, "places": [c[n] for c in choices]} for n, s in enumerate(STARTS)]
    for wish in (42, 55):
        choices = [find("salvage", wish, 26, 0.98)]
        if choices[0]:
            choices.append(find("salvage", wish * 1.1, 26, 0.98, first=choices[0]))
        choices = [c for c in choices if c]
        out["salvage"] += [{"start": n, "places": [c[n] for c in choices]} for n in range(8)]
    guard_fronts(out, h, kind)
    fair_flats(out, h, kind)
    r["vents"] = [p for v in out["vents"] for p in v["places"]]
    return out


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("desert", more["plain"])
    lay("gravel", 0.8 * np.maximum(more["stones"], more["bed"]))
    lay("desert", more["sand"])
    lay("salt", more["white"])
    lay("mud", np.maximum(0.85 * more["damp"], r["quick"]))
    lay("soil", np.maximum(0.8 * more["trodden"], 0.7 * r["grove"]))
    lay("rock", np.maximum.reduce([more["steep"], 0.8 * r["reef"], more["heap"]]))
    lay("paving", 0.9 * more["court"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    all_ = [t for f in r["forts"] for t in f["things"]]
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    for name, hx, hz, turned in r["houses"]:
        put(name, hx, hz, 1.0, (np.pi / 2 if turned else 0) + np.pi * dice.integers(2), 0.0)
    clear = (r["road"] < -5) & (r["top"] < 0.05) & (r["ramp"] < 0.05) & (r["fort_level"] < 0.05) & (r["fort_way"] < 0.05) & (r["built"] == 0)
    away = np.minimum.reduce([np.hypot(x - a, z - b) for a, b in r["vents"]]) > 14
    lean = slope(blur(h, 1))
    foot = step(0.35, 0.8, blur(slope(h), 4)) * (lean < 0.75) * (h > 1.0) * (r["sandy"] < 0.3) * (r["tongue"] < 0.2) * clear * (r["strand"] < 0)
    add("palm", 0.95 * r["grove"] * away, 420000, (0.75, 1.25), 0.1, gap=5.0)
    walls = blur((r["built"] > 0).astype(np.float32), 1.5) < 0.02
    add("palm", np.where((r["mound"] > -8) & walls & (r["road"] < -7) & (h > 2) & away, 0.12, 0), 260000, (0.7, 1.1), 0.1, gap=8)
    add("mangrove", 0.95 * r["mangrove"], 420000, (0.7, 1.2), 0.1, gap=4.2)
    dots = np.where((r["land"] > 24) & (r["sandy"] < 0.2) & (r["lake"] < -8) & (r["above"] < 0.5) & (h > 2.2) & clear, 0.02 + 0.10 * step(0.1, 0.6, noise(x, z, 50, SEED + 85, 3)) + 0.12 * (r["valley"] > -12), 0)
    # At the edge of each base: a few palms, and what others have left there.
    for n, st in enumerate(STARTS):
        lx, lz = st["land"]
        far = np.hypot(x - lx, z - lz)
        rim = (far > 78) & (far < 135) & (r["base"] > -22) & (h > 3.4) & (r["ramp"] < 0.05) & (r["road"] < -10) & (r["basin"] < 0.02) & (r["built"] == 0) & away & (lean < 0.45)
        add("palm", np.where(rim & (noise(x, z, 30, SEED + 180 + n, 2) > (0.10 if n == 6 else 0.32)), 0.25, 0), 60000, (0.6, 1.1), 0.1, gap=7)
        add("shrub", np.where(rim, 0.08, 0), 120000, (0.25, 0.5), 0.03)
        add("rocks", np.where(rim & (noise(x, z, 26, SEED + 190 + n, 2) > 0.30), 0.16, 0), 60000, (0.25, 0.6), 0.25, power=2, gap=6)
        spots = np.flatnonzero(rim)
        for name in (("tank-wreck", "crates", "drums"), ("crates", "crates", "drums"), ("tank-wreck", "sandbags", "crates"))[n % 3]:
            if len(spots):
                at = int(dice.choice(spots))
                put(name, float(x.flat[at]), float(z.flat[at]), 1.0, dice.uniform(0, math.tau), 0.15)
    side = np.where((r["heaps"] > 0.4), 0.5, 0)
    add("rocks", side, 160000, (0.25, 0.7), 0.2, power=2, gap=4)
    add("shrub", dots, 260000, (0.2, 0.42), 0.03)
    add("rocks", foot * 0.35 * away, 90000, (0.4, 1.0), 0.2, power=2, gap=6)
    add("boulder", foot * 0.40 * away, 90000, (0.4, 1.3), 0.3, power=2, gap=5)
    add("rocks", 0.5 * step(0.4, 0.7, r["fort_rubble"]), 90000, (0.18, 0.5), 0.3, power=2, gap=3.4)
    add("stone", foot * 0.8, 200000, (0.3, 1.1), 0.1, power=2)
    add("stone", np.where((r["above"] > 1) & clear & (lean < 0.4), 0.10, 0), 200000, (0.3, 0.9), 0.1, power=2)
    add("coral", np.where((r["reef"] > 0.5) & (h < 0.9), 0.35, 0), 160000, (0.7, 1.8), 0.1, gap=4)
    for name, px, pz, size, turn, sink in (("lighthouse", 350, 268, 1.0, 0, 0), ("lighthouse", 1744, 98, 0.9, 0, 0), ("lighthouse", 636, 176, 0.9, 0, 0), ("shipwreck", 560, 128, 1.2, 0.5, 0.8), ("shipwreck", 1836, 1130, 1.3, 1.9, 0.8), ("shipwreck", 700, 742, 1.0, 1.1, 1.2), ("shipwreck", 98, 1470, 1.1, 2.4, 0.8), ("shipwreck", 1290, 140, 1.0, 0.2, 0.9),
                                           ("tank-wreck", 610, 905, 1, 0.8, 0.4), ("tank-wreck", 1130, 740, 1, 2.0, 0.4), ("tank-wreck", 1245, 1080, 1, 0.2, 0.2), ("tank-wreck", 1030, 1250, 1, 2.6, 0.5), ("tank-wreck", 700, 1180, 1, 1.4, 0.5), ("tank-wreck", 1330, 1186, 1, 1.0, 0.1), ("tank-wreck", 470, 760, 1, 2.2, 0.4)):
        put(name, px, pz, size, turn, sink)
    for px, pz, turn in ((900, 60, 0.4), (846, 90, 1.0), (1826, 150, 2.0), (92, 480, 1.3), (60, 740, 0.2), (1886, 1040, 1.9), (250, 1580, 1.4), (1700, 1386, 1.7), (1200, 160, 0.8), (640, 60, 0.9), (870, 740, 0.7), (900, 820, 2.0), (1700, 600, 0.4), (930, 1150, 1.2)):
        put("felucca", px, pz, dice.uniform(0.9, 1.15), turn, 0.0)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
