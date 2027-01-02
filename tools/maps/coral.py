"""
Coral Isles, after the archipelagos of South East Asia. High green islands, limestone and low sand islands stand in a ragged ring
around an inner sea of coral. At Ebb the inner sea is a maze: ribbons of reef and sand carry tanks between deep blue pools, and
ships that did not leave in time are caught in them. At Flood all of it is open water, and the mangroves let boats through.

How ships and tanks both get everywhere: the open sea runs around the ring and every harbour lies on it. The reefs between the islands
fall dry at Ebb and close the ring for ships; at Flood ships sail over them into the inner sea.
"""
import sys

import big
import forts
from big import *
from land import *
from pack import KINDS
from places import Finder

NAME = "coral"
WIDE, HIGH = 2000, 1880
SEED = 5113
# Start 3 won 72 of 100 against 2 (docs/fair-countries.md): the vent between 3 and 4 lies near 2 now.
FAIRER = {"vents": {"Lantern Gap Vent": ("Hill Vent", (757, 469))}}
LOOK = {"sun": [-56, -64], "sun_colour": "fff2d8", "sun_energy": 2.05, "sky_top": "4a86b8", "sky_horizon": "d6e6e4", "exposure": 0.83, "saturation": 1.05, "water": [1.12, 1.26, 1.14]}

# ---- The plan, drawn by hand, in metres ----

COASTS = [
    # Heron Island, for start 1
    [(176, 446), (278, 410), (372, 463), (465, 452), (535, 515), (518, 578), (562, 651), (497, 704), (476, 788), (392, 830), (318, 784), (216, 825), (164, 735), (204, 643), (132, 544)],
    # Green Mountain Island, for starts 2 and 3
    [(506, 276), (543, 181), (672, 136), (769, 176), (849, 123), (961, 164), (993, 99), (1107, 143), (1228, 116), (1363, 157), (1423, 247), (1363, 340), (1390, 428), (1308, 498), (1222, 466), (1169, 533), (1085, 487), (1037, 441), (959, 494), (926, 436), (846, 465), (813, 549), (731, 534), (657, 570), (590, 507), (536, 454), (557, 360)],
    # Lantern Island, limestone, for start 4
    [(1452, 454), (1525, 396), (1621, 410), (1719, 346), (1829, 403), (1803, 508), (1869, 606), (1788, 700), (1722, 752), (1640, 800), (1530, 756), (1536, 633), (1452, 602), (1423, 528)],
    # Clove Island, for start 5
    [(1524, 922), (1618, 872), (1692, 916), (1793, 868), (1869, 948), (1834, 1041), (1897, 1165), (1826, 1260), (1742, 1277), (1705, 1382), (1597, 1352), (1555, 1248), (1484, 1174), (1534, 1080), (1471, 996)],
    # Turtle Island, for start 6
    [(1151, 1437), (1205, 1363), (1308, 1351), (1382, 1384), (1466, 1338), (1546, 1424), (1516, 1511), (1560, 1635), (1451, 1712), (1339, 1682), (1257, 1709), (1181, 1617), (1203, 1531)],
    # Palm Island, for start 7
    [(647, 1488), (694, 1400), (799, 1418), (873, 1372), (978, 1393), (1026, 1467), (978, 1540), (1022, 1638), (950, 1728), (845, 1701), (734, 1778), (625, 1712), (669, 1587)],
    # Mangrove Island, for start 8
    [(155, 1104), (236, 1037), (328, 1074), (407, 1027), (496, 1074), (548, 1158), (502, 1242), (558, 1336), (474, 1420), (391, 1389), (297, 1470), (170, 1421), (193, 1310), (126, 1210)],
    # The rock of the great fortress
    [(886, 920), (908, 846), (990, 812), (1076, 834), (1122, 906), (1090, 976), (1036, 1040), (948, 1024), (896, 980)],
    # The islands of the small forts
    [(562, 680), (610, 612), (700, 620), (730, 690), (680, 760), (596, 756)], [(1272, 600), (1324, 548), (1392, 570), (1410, 636), (1350, 680), (1286, 664)], [(1340, 1210), (1390, 1150), (1464, 1186), (1474, 1254), (1410, 1286), (1350, 1270)], [(600, 1310), (630, 1246), (700, 1260), (730, 1330), (680, 1384), (614, 1370)],
    # Islands in the inner sea, with meadows where a second base has room
    [(886, 652), (920, 596), (990, 570), (1070, 580), (1112, 624), (1090, 680), (1030, 700), (980, 680), (930, 708), (890, 690)], [(716, 852), (740, 792), (800, 776), (846, 816), (836, 880), (780, 920), (730, 906)], [(690, 1100), (750, 1050), (840, 1066), (898, 1120), (886, 1190), (824, 1212), (780, 1236), (720, 1206), (684, 1156)],
    [(1160, 1100), (1200, 1034), (1276, 1030), (1302, 1090), (1324, 1170), (1280, 1232), (1220, 1210), (1176, 1160)], [(1030, 1280), (1080, 1210), (1150, 1220), (1176, 1280), (1190, 1350), (1130, 1386), (1070, 1360)], [(1200, 820), (1240, 756), (1330, 744), (1370, 790), (1350, 860), (1280, 890), (1220, 876)],
    [(350, 930), (390, 878), (460, 886), (486, 940), (450, 1006), (380, 1000)], [(1570, 810), (1620, 756), (1690, 770), (1708, 830), (1660, 876), (1596, 866)], [(1050, 1540), (1090, 1492), (1148, 1502), (1160, 1570), (1110, 1610), (1060, 1590)],
    # Far out: a chain of hills in the west, the coast of a large land in the north-east, and two low islands
    [(-110, 70), (-30, 20), (10, 100), (-20, 210), (20, 330), (-50, 420), (-30, 520), (-110, 560), (-190, 460), (-150, 300), (-200, 170)], [(-80, 680), (-36, 650), (-10, 710), (-56, 760)], [(-10, 890), (40, 866), (54, 930), (6, 990), (-40, 960)],
    [(1660, -360), (1700, -150), (1780, -90), (1840, -120), (1920, -20), (2030, 10), (2050, 110), (2140, 170), (2100, 280), (2190, 370), (2440, 400), (2440, -360)], [(1900, 756), (1976, 730), (2024, 804), (1950, 870), (1902, 822)], [(1770, 1690), (1830, 1636), (1920, 1650), (2000, 1740), (2100, 1760), (2080, 1830), (1970, 1810), (1890, 1740), (1820, 1752)],
    [(290, 1750), (360, 1700), (432, 1740), (460, 1830), (390, 1860), (340, 1810)], [(-200, 1600), (-120, 1540), (-70, 1620), (-110, 1740), (-210, 1750)],
]
# The crests of the hills: x, z, height, half the width. Nobody drives over them.
CRESTS = [
    [(246, 740, 10, 26), (290, 720, 17, 40), (360, 760, 14, 34), (412, 784, 9, 20)], [(460, 500, 10, 22), (486, 560, 14, 28), (502, 646, 10, 22)],
    [(810, 200, 10, 26), (880, 230, 20, 44), (940, 280, 24, 56), (1010, 270, 25, 60), (1060, 220, 18, 42), (1086, 190, 10, 24)], [(940, 280, 22, 50), (920, 350, 18, 42), (890, 390, 10, 24)], [(1010, 270, 22, 48), (1030, 350, 17, 38), (1020, 392, 10, 22)],
    [(1326, 220, 9, 20), (1350, 250, 12, 24)], [(560, 420, 9, 20), (600, 460, 13, 26)],
    [(1510, 440, 10, 22), (1540, 460, 15, 28)], [(1780, 480, 9, 18)] * 2, [(1740, 640, 14, 26), (1786, 606, 10, 22)],
    [(1540, 960, 10, 22), (1580, 930, 13, 26)], [(1760, 970, 15, 32), (1786, 1000, 11, 26)], [(1630, 1290, 11, 28), (1660, 1240, 17, 38), (1730, 1210, 13, 30)],
    [(1220, 1430, 9, 22), (1240, 1400, 12, 26)], [(1460, 1620, 9, 22), (1480, 1580, 11, 24)], [(940, 1640, 9, 24), (966, 1600, 10, 22)],
    [(240, 1330, 10, 24), (300, 1370, 13, 28)], [(460, 1340, 12, 28), (500, 1310, 9, 22)],
    [(-110, 120, 14, 50), (-80, 210, 22, 66), (-100, 320, 17, 56), (-110, 440, 23, 70), (-110, 510, 13, 44)], [(1740, -220, 18, 80), (1880, -170, 24, 100), (2020, -80, 20, 80), (2140, 40, 25, 100), (2200, 190, 21, 80), (2240, 320, 17, 60)], [(-140, 1620, 19, 60), (-130, 1700, 14, 50)],
    [(1190, 1080, 9, 20), (1198, 1150, 10, 20)], [(730, 1080, 9, 20), (704, 1140, 10, 20)], [(920, 680, 9, 18), (912, 630, 9, 18)], [(1340, 780, 10, 18), (1346, 840, 9, 18)], [(1150, 1370, 9, 18), (1176, 1330, 9, 16)],
]
# Limestone towers, worn hollow at the foot, a cap of jungle on top: x, z, radius, height.
TOWERS = [(1486, 570, 15, 17), (1730, 436, 16, 19), (1600, 460, 12, 14), (1520, 800, 14, 18), (1740, 790, 11, 14), (1830, 680, 13, 17), (1426, 700, 12, 16), (1460, 760, 9, 12), (1350, 756, 9, 12),
          (1220, 740, 12, 15), (1302, 1170, 9, 12), (1170, 1060, 9, 11), (1100, 606, 9, 12), (740, 1080, 9, 12), (704, 900, 9, 11), (1160, 1220, 8, 11), (1930, 796, 20, 22), (1856, 840, 10, 13), (0, 924, 18, 20),
          (1886, 520, 10, 14), (1440, 370, 10, 14), (1480, 820, 9, 13), (1106, 596, 13, 16), (1122, 636, 9, 11), (730, 898, 11, 14), (706, 836, 8, 11), (1290, 1016, 13, 15), (1326, 1100, 9, 12), (1196, 836, 11, 14),
          (1346, 872, 9, 12), (1166, 1276, 12, 15), (1006, 1330, 9, 12), (334, 960, 10, 13), (1576, 860, 12, 15), (1700, 872, 9, 12), (1050, 1602, 10, 13), (868, 1206, 11, 14), (690, 1196, 8, 11), (1010, 560, 9, 12)]
# Reef and sand that carry tanks at Ebb: x, z, half the width.
FLATS = [
    [(510, 560, 40), (560, 540, 44), (620, 510, 40)], [(1350, 410, 40), (1406, 470, 40), (1470, 520, 40)], [(1630, 710, 36), (1580, 800, 34), (1610, 920, 40)], [(1630, 1310, 40), (1560, 1370, 44), (1480, 1410, 40)], [(1190, 1540, 40), (1130, 1480, 36), (1050, 1500, 32), (980, 1490, 40)], [(700, 1540, 40), (630, 1460, 36), (580, 1420, 32), (490, 1370, 40)], [(340, 1080, 40), (310, 1000, 34), (370, 890, 32), (370, 790, 40)],
    [(520, 620, 34), (590, 680, 38)], [(690, 530, 34), (680, 590, 32), (660, 640, 36)], [(690, 710, 32), (750, 760, 28), (830, 820, 26), (920, 890, 36)],
    [(1270, 460, 34), (1300, 520, 32), (1330, 580, 36)], [(1480, 590, 34), (1430, 610, 32), (1370, 620, 36)], [(1310, 650, 32), (1240, 700, 26), (1170, 780, 28), (1080, 870, 36)],
    [(1520, 1130, 34), (1480, 1180, 32), (1440, 1220, 36)], [(1370, 1390, 34), (1390, 1330, 30), (1410, 1260, 36)], [(1370, 1210, 30), (1310, 1110, 26), (1200, 1010, 28), (1080, 960, 36)],
    [(520, 1260, 34), (570, 1290, 30), (630, 1310, 36)], [(760, 1430, 34), (730, 1390, 30), (690, 1350, 36)], [(700, 1280, 30), (720, 1190, 26), (840, 1060, 28), (940, 990, 36)],
    [(1020, 470, 34), (1040, 540, 24), (990, 600, 28), (940, 700, 24), (980, 830, 34)], [(1050, 1510, 30), (1060, 1420, 24), (1100, 1340, 28), (1020, 1160, 24), (1000, 1020, 34)], [(440, 740, 34), (510, 840, 26), (470, 950, 26), (460, 1080, 34)], [(1550, 960, 34), (1480, 890, 24), (1420, 800, 24), (1390, 680, 30)],
    [(650, 740, 26), (600, 840, 22), (630, 960, 24), (680, 1120, 22), (680, 1250, 26)], [(1460, 880, 22), (1370, 940, 22), (1260, 920, 20), (1110, 920, 28)], [(470, 950, 22), (600, 960, 20), (740, 970, 22), (910, 950, 28)],
]
# Deep blue pools that no Ebb empties: x, z, radius, depth.
POOLS = [(840, 660, 70, 7), (1130, 680, 62, 6), (800, 970, 58, 7), (1240, 980, 52, 5), (940, 1280, 86, 8), (1240, 1280, 72, 6), (560, 1120, 56, 6), (1370, 1040, 66, 7), (520, 740, 40, 5), (820, 1300, 58, 6), (1440, 1000, 46, 5), (880, 600, 46, 6), (1330, 890, 40, 5), (680, 840, 38, 5), (570, 910, 36, 4), (1180, 600, 46, 5), (900, 1120, 34, 5), (1130, 1130, 44, 5), (860, 760, 34, 5), (1480, 1080, 40, 5), (730, 1040, 30, 4)]
# The line inside which the sea is shallow. Outside it falls away to the deep.
INNER = [(370, 600), (680, 370), (1000, 300), (1280, 340), (1600, 520), (1690, 740), (1680, 900), (1660, 1170), (1520, 1370), (1330, 1510), (1090, 1570), (840, 1560), (600, 1480), (370, 1280), (280, 1050), (310, 860)]
# Where mangrove grows on the shore, and how wide: x, z, radius.
MANGROVES = [(490, 1120, 86), (290, 1080, 74), (530, 1330, 66), (220, 1170, 64), (680, 1460, 60), (830, 480, 70), (970, 460, 56), (1110, 470, 50), (540, 372, 46), (240, 660, 60), (500, 760, 60), (1510, 1040, 50), (1590, 1330, 50), (1200, 1520, 60), (920, 1410, 50), (770, 1150, 44), (1800, 1050, 56)]
STARTS = [
    dict(name="Heron Island", high=6.8, edge=8, land=(352, 624), harbour=(254, 570), sea=(98, 480), front=(412, 630), channel=[(190, 540), (110, 510), (-20, 480)], ramps=[[(400, 600), (452, 560), (514, 556)], [(380, 670), (412, 730), (424, 784)], [(420, 630), (470, 640), (524, 630)]]),
    dict(name="Sunbird", size=118, high=7.2, edge=7, land=(712, 360), harbour=(652, 260), sea=(580, 96), front=(700, 420), channel=[(630, 170), (600, 90), (560, -40)], ramps=[[(680, 410), (660, 460), (630, 510)], [(740, 380), (780, 420), (740, 490), (710, 520)]]),
    dict(name="Green Mountain", high=7.6, edge=7, land=(1186, 336), harbour=(1236, 240), sea=(1290, 86), front=(1190, 390), channel=[(1246, 160), (1280, 80), (1310, -40)], ramps=[[(1230, 360), (1280, 400), (1350, 412)], [(1160, 380), (1130, 430), (1100, 470)]]),
    dict(name="Lantern Island", high=7.0, edge=5, land=(1614, 570), harbour=(1716, 536), sea=(1904, 460), front=(1570, 580), channel=[(1800, 510), (1880, 480), (2020, 460)], ramps=[[(1570, 550), (1520, 530), (1470, 524)], [(1600, 620), (1580, 670), (1580, 740)]]),
    dict(name="Clove Island", size=126, high=7.4, edge=8, land=(1660, 1090), harbour=(1762, 1122), sea=(1912, 1140), front=(1620, 1100), channel=[(1840, 1110), (1910, 1120), (2030, 1140)], ramps=[[(1640, 1040), (1626, 990), (1606, 920)], [(1620, 1120), (1570, 1140), (1520, 1140)], [(1630, 1140), (1600, 1210), (1600, 1280)]]),
    dict(name="Turtle Island", high=6.4, edge=11, land=(1346, 1502), harbour=(1386, 1606), sea=(1450, 1784), front=(1350, 1450), channel=[(1410, 1690), (1450, 1770), (1480, 1900)], ramps=[[(1380, 1460), (1430, 1430), (1480, 1410)], [(1300, 1490), (1250, 1500), (1200, 1534)], [(1340, 1450), (1350, 1410), (1370, 1370)]]),
    dict(name="Palm Island", high=6.2, edge=13, land=(816, 1536), harbour=(778, 1640), sea=(720, 1792), front=(840, 1490), channel=[(740, 1720), (720, 1790), (690, 1920)], ramps=[[(880, 1520), (930, 1500), (980, 1490)], [(790, 1520), (740, 1520), (680, 1530)], [(820, 1490), (790, 1450), (750, 1424)]]),
    dict(name="Mangrove Island", high=6.6, edge=9, land=(380, 1208), harbour=(276, 1250), sea=(98, 1330), front=(424, 1210), channel=[(190, 1270), (110, 1310), (-20, 1340)], ramps=[[(360, 1160), (340, 1120), (336, 1070)], [(420, 1230), (470, 1250), (520, 1256)], [(400, 1270), (430, 1320), (480, 1370)]]),
]
# Places for a second base: x, z, radius.
HEADS = [(1238, 1410, 44), (1466, 1392, 40), (420, 1086, 40), (690, 1470, 40), (948, 1500, 40), (1656, 734, 40), (460, 740, 40), (810, 480, 40), (1050, 430, 34), (1320, 440, 44), (1700, 650, 42), (1570, 990, 42), (1640, 1240, 34), (1470, 1480, 40), (940, 1460, 44), (480, 1190, 40)]
# Level meadows on the islands of the inner sea, as far as each island goes: x, z, how far from there it counts.
MEADOWS = [(1006, 634, 130), (782, 846, 130), (800, 1136, 130), (1252, 1130, 130), (1280, 818, 130), (1110, 1290, 130), (416, 942, 100), (1640, 816, 100), (1104, 1550, 100)]


def knoll(n, s):
    """High ground with the shape of a real one: longer one way, with bays and corners, and no two alike. Its short side looks at the harbour."""
    dice, (cx, cz) = np.random.default_rng(SEED + 500 + n), s["land"]
    lean, long, wide = math.atan2(s["harbour"][1] - cz, s["harbour"][0] - cx), dice.uniform(0.92, 1.0), dice.uniform(1.06, 1.18)
    out = []
    for a in np.linspace(0, math.tau, 13, endpoint=False):
        size = s.get("size", 114)
        u, v = size * long * math.cos(a) * dice.uniform(0.88, 1.12), size * wide * math.sin(a) * dice.uniform(0.86, 1.14)
        out.append((cx + u * math.cos(lean) - v * math.sin(lean), cz + u * math.sin(lean) + v * math.cos(lean)))
    return out


for number, start in enumerate(STARTS):
    start["shape"] = knoll(number, start)
ROADS = [
    [(400, 600), (452, 560), (514, 556), (570, 536), (630, 510), (660, 460), (680, 410)], [(380, 670), (412, 730), (424, 784), (380, 890), (316, 990), (336, 1070), (340, 1120), (360, 1160)], [(420, 630), (470, 640), (524, 630), (600, 680)],
    [(740, 380), (780, 420), (740, 490), (690, 540), (670, 620)], [(780, 420), (860, 430), (940, 440), (1040, 440), (1130, 430)], [(1230, 360), (1280, 400), (1350, 412), (1406, 470), (1470, 524), (1520, 530), (1570, 550)], [(1280, 410), (1280, 470), (1310, 540), (1340, 600)],
    [(1600, 620), (1580, 670), (1580, 740), (1580, 830), (1606, 920), (1626, 990), (1640, 1040)], [(1620, 1120), (1570, 1140), (1520, 1140), (1460, 1200)], [(1630, 1140), (1600, 1210), (1600, 1280), (1560, 1370), (1480, 1410), (1430, 1430), (1380, 1460)], [(1340, 1450), (1350, 1410), (1380, 1340), (1410, 1260)],
    [(1300, 1490), (1250, 1500), (1200, 1534), (1130, 1480), (1050, 1500), (980, 1490), (930, 1500), (880, 1520)], [(820, 1490), (790, 1450), (750, 1424), (700, 1350)], [(790, 1520), (740, 1520), (680, 1530), (630, 1460), (550, 1410), (480, 1370), (430, 1320), (400, 1270)], [(420, 1230), (470, 1250), (520, 1256), (630, 1310)],
]
# Fishing villages on the shore: x, z, how many houses, how far they spread. And groves of palms in rows: x, z, radius.
VILLAGES = [(340, 500, 8, 34), (460, 680, 7, 30), (740, 240, 9, 34), (600, 340, 6, 28), (780, 500, 8, 34), (1130, 240, 7, 32), (1290, 300, 8, 34), (1100, 460, 6, 30), (1690, 460, 8, 32), (1540, 660, 7, 30), (1780, 580, 6, 28), (1730, 1040, 7, 30), (1580, 1000, 7, 32), (1560, 1200, 6, 30), (1280, 1620, 8, 34), (1470, 1460, 7, 30), (1220, 1580, 6, 28),
            (720, 1640, 8, 34), (940, 1480, 8, 34), (880, 1660, 6, 30), (260, 1340, 6, 30), (480, 1150, 7, 32), (370, 1350, 6, 28), (810, 1130, 3, 26), (1100, 1280, 3, 24), (1006, 660, 3, 26), (340, 1770, 6, 40), (1820, 1720, 6, 40), (-80, 340, 6, 40), (2120, 300, 6, 50)]
GROVES = [(460, 520, 46), (280, 510, 40), (800, 270, 56), (1270, 460, 50), (1100, 240, 44), (1700, 660, 50), (1600, 1000, 60), (1700, 1280, 60), (1280, 1420, 54), (1440, 1540, 60), (1240, 1620, 50), (900, 1450, 60), (940, 1600, 60), (720, 1690, 50), (730, 1460, 46), (470, 1200, 50), (330, 1330, 50), (360, 1780, 60), (1820, 1730, 60)]
LIGHTS = [(1040, 150), (1810, 680), (200, 1140), (1510, 1640), (10, 880)]
WRECKS = [(1490, 940, 0.7, 1.1), (600, 1050, 2.4, 1.0), (1150, 1360, 1.2, 1.0), (890, 730, 5.4, 1.0), (160, 940, 0.3, 1.2)]
FORTS = [
    dict(name="Pearl Fortress", style="coral", great=True, floor=8.0, corners=[(924, 926), (932, 872), (988, 846), (1052, 840), (1096, 886), (1080, 946), (1026, 992), (960, 980)], gates=[(1, 0.5), (4, 0.5), (7, 0.5)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=13, seed=4, free=[(1006, 926, 13)]),
    dict(name="Heron Battery", style="coral", kind="battery", to=(740, 840), great=False, floor=5.4, corners=[(596, 668), (640, 632), (692, 658), (688, 716), (626, 734)], gates=[(0, 0.5)], breaches=[(680, 712)], skirt=11, seed=2, free=[(648, 688, 17)]),
    dict(name="Lantern Tower", style="coral", kind="tower", great=False, floor=6.6, corners=[(1306, 600), (1340, 576), (1380, 610), (1350, 652), (1310, 644)], gates=[(1370, 590)], breaches=[(1320, 650)], skirt=10, seed=6, free=[(1342, 614, 13)]),
    dict(name="Clove Fort", style="coral", great=False, floor=5.8, corners=[(1372, 1200), (1416, 1178), (1452, 1212), (1438, 1258), (1386, 1258)], gates=[(2, 0.5)], breaches=[(4, 0.5)], skirt=11, seed=3, free=[(1412, 1220, 13)]),
    dict(name="Old Spice Fort", style="coral", kind="ruin", great=False, floor=5.0, corners=[(628, 1310), (652, 1272), (694, 1280), (708, 1330), (672, 1362), (634, 1352)], gates=[(4, 0.5)], breaches=[(1, 0.5)], skirt=11, seed=5, free=[(666, 1318, 13)]),
]


def build():
    w = World(WIDE, HIGH)
    c = Coarse(w)
    x, z = w.x, w.z
    r = {}

    def bent(g, seed, *steps):
        bx, bz = g.x, g.z
        for n, (size, far) in enumerate(steps):
            bx, bz = bx + far * noise(g.x, g.z, size, seed + 2 * n), bz + far * noise(g.x, g.z, size, seed + 2 * n + 1)
        return bx, bz

    # ---- Hills, on the coarse grid, and the rain on them ----
    bx, bz = bent(c, SEED + 10, (170, 34), (62, 22), (24, 9))
    coast = np.full(c.shape, -9999, np.float32)
    for line in COASTS:
        coast = np.maximum(coast, area(bx, bz, line))
    keep = np.full(c.shape, 9999, np.float32)                       # metres to the nearest road, base or fort
    for line in ROADS:
        keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 20)
    for s in STARTS:
        keep = np.minimum(keep, np.hypot(c.x - s["land"][0], c.z - s["land"][1]) - 134)
        for line in s["ramps"]:
            keep = np.minimum(keep, near_line(c.x, c.z, curve(line, 8))[0] - 40)
        keep = np.minimum(keep, near_line(c.x, c.z, curve([s["harbour"], *s["channel"]], 8))[0] - 52)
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
        top, rock = np.maximum(top, along(cv, at, 2) * (0.45 * up + 0.55 * up ** 1.5) * step(0, 4, inside)), np.maximum(rock, inside)
    top = top * (0.86 + 0.3 * ridges(*bent(c, SEED + 40, (50, 14)), 38, SEED + 41, octaves=3))
    base = np.interp(coast, [-10, 0, 12, 26, 60, 120], [-1, 0.3, 1.5, 3.0, 4.1, 4.9]) + 0.55 * noise(c.x, c.z, 80, SEED + 33, 3) * step(14, 50, coast)
    worn = erode(np.where(coast > 0, base + top, np.maximum(0.05 * coast, -5)), times=18, strong=0.006, soft=np.where(rock > 0, 1.0, 0.15), creep=0.01, fill=np.where(rock > 2, 0.0, 0.9), rise=0.35 * top)
    lines = streams(c, worn, 11000, wander=8, seed=SEED + 34)

    # ---- The same on the fine grid ----
    bx, bz = bend(w, SEED + 10, (170, 34), (62, 22), (24, 9), (9, 3))
    coast = np.full(w.shape, -9999, np.float32)
    for line in COASTS:
        coast = np.maximum(coast, area(bx, bz, line))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    height, rock = finer(w, worn, 1.6), finer(w, rock, 1.0)
    height = height + step(2, 12, rock) * (1.9 * (ridges(x, z, 22, SEED + 35, octaves=3) - 0.6) + 0.3 * small)
    # Beaches of coral sand: wide on the lee side, narrow under hills.
    flatter = np.clip(1.0 + 0.5 * large + 0.5 * middle, 0.5, 1.9)
    shore = np.interp(coast / flatter, [-26, -12, -4, 4, 12, 20, 30, 42], [-1.5, -0.7, -0.1, 0.5, 1.3, 2.3, 3.2, 3.8]) + 0.10 * small
    height = np.where(coast < 50, mix(shore, height, np.maximum(step(24, 50, coast), step(0, 9, rock) * step(2, 12, coast))), height)

    # ---- The sea: deep outside, a reef along the outer shore, and the coral of the inner sea ----
    outer = -area(*bent(w, SEED + 42, (150, 24), (50, 10)), INNER)
    away = -coast
    deep = np.interp(away, [0, 40, 70, 110, 190, 320], [-0.8, -1.4, -2.6, -4.6, -6.6, -8.5]) - 0.9 * large
    lagoon = -1.75 - 0.75 * large - 0.55 * middle - 0.5 * step(20, 90, away)
    bed = mix(lagoon, deep, step(-30, 50, outer + 14 * middle))
    height = np.where(coast < -10, mix(height, bed, step(-10, -28, coast)), height)
    # The fringing reef: a crest that the swell built some way off the shore, broken here and there.
    way_out = 40 + 20 * noise(x, z, 170, SEED + 43, 2) + 6 * middle
    crest = step(17, 5, np.abs(away - way_out) + 5 * noise(x, z, 15, SEED + 44, 3)) * step(-20, 20, outer) * step(-0.38, -0.12, noise(x, z, 105, SEED + 45, 2))
    behind = step(way_out + 4, way_out - 10, away) * step(8, 20, away) * step(-20, 20, outer)
    height = np.where(coast < -8, mix(height, np.maximum(height, -0.95 + 0.25 * small), behind), height)
    height = np.maximum(height, mix(height, -0.12 + 0.42 * noise(x, z, 24, SEED + 46, 3) + 0.15 * small, crest))
    # Patch reefs in the inner sea: heads of coral with sand between them, all sizes, drawn out by the currents.
    knobs = noise(x, z, 62, SEED + 47, 4, stretch=1.5, turn=35) + 0.35 * noise(x, z, 200, SEED + 48)
    patch = step(0.10, 0.42, knobs) * step(8, 24, away) * step(20, -20, outer)
    height = np.maximum(height, mix(height, 0.15 + 0.42 * noise(x, z, 28, SEED + 49, 3) + 0.14 * small, patch))
    cay = step(0.62, 0.85, knobs) * patch
    height = np.maximum(height, mix(height, 1.15 + 0.2 * small, cay))
    pool = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 50, (70, 20), (28, 11), (11, 4))
    for px, pz, radius, down in POOLS:
        k = radius - np.hypot(bx - px, bz - pz)
        height = np.where(coast < -4, mix(height, np.minimum(height, -down * np.interp(k, [-12, 0, 12, 30], [0.0, 0.14, 0.34, 1.0]) + 0.35 * middle), step(-14, 0, k) * step(-4, -16, coast)), height)
        pool = np.maximum(pool, k)
    flat = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 60, (64, 13), (24, 8), (9, 3))
    for line in FLATS:
        cv = curve(line)
        far, at, _ = near_line(bx, bz, cv)
        flat = np.maximum(flat, along(cv, at, 2) - far)
    sill = 0.72 + 0.20 * large + 0.26 * middle + 0.10 * small + 0.3 * step(12, 30, flat)
    height = np.where(coast < 12, np.maximum(height, mix(height, sill, step(-13, 5, flat))), height)
    # The reefs around these ways are broad platforms with ragged edges, cut by winding gullies and holes, so nobody sees a line drawn by hand.
    wild = 0.62 * noise(x, z, 150, SEED + 51, 3) + 0.62 * noise(x, z, 52, SEED + 52, 4, rough=0.6) + 0.20 + 0.75 * step(-70, -8, flat) - 0.95 * step(-26, 6, pool) - 0.8 * step(-10, 60, outer)
    gully = step(0.10, 0.03, np.abs(noise(x, z, 88, SEED + 53, 3))) * step(-6, -16, flat)
    platform = step(0.18, 0.46, wild) * (1 - gully) * step(6, 22, away) * step(-3, -13, pool)
    height = np.maximum(height, mix(height, 0.34 + 0.30 * noise(x, z, 34, SEED + 54, 3) + 0.16 * large + 0.12 * small, platform)).astype(np.float32)
    patch = np.maximum(patch, platform)

    # ---- Brooks, towers, mangrove ----
    dry = height
    height, river = carve_streams(w, height, lines, wide=0.016, least=1.2, most=7, deep=0.7, bank=6, mouth=2.2, below=-0.3)
    height = mix(height, dry, np.maximum(step(-2, 6, rock), step(-2, 8, flat)))
    grown = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 70, (60, 20), (22, 9), (9, 3))
    for px, pz, radius in MANGROVES:
        grown = np.maximum(grown, radius - np.hypot(bx - px, bz - pz))
    road = np.full(w.shape, 999, np.float32)
    bx, bz = bend(w, SEED + 200, (70, 8), (24, 2.5), (9, 0.7))
    for line in ROADS:
        road = np.minimum(road, near_line(bx, bz, curve(line))[0])
    ramp = np.full(w.shape, 999, np.float32)
    for s in STARTS:
        for line in s["ramps"]:
            ramp = np.minimum(ramp, near_line(x, z, curve(line, 5))[0])
    lane = np.minimum.reduce([near_line(x, z, curve([s_["harbour"], *s_["channel"]]))[0] for s_ in STARTS])
    fringe = step(0, 8, grown) * step(44, 56, lane) * step(-36, -28, coast + 5 * middle) * step(46, 36, coast + 8 * middle) * step(16, 24, road) * step(32, 42, ramp) * step(6, -8, flat) * step(-2, -8, pool) * step(2, -4, rock)
    height = mix(height, 0.75 + 0.022 * np.clip(coast + 30, 0, 80) + 0.12 * middle + 0.10 * small, fringe)
    water = creeks(w, fringe > 0.4, (fringe <= 0.4) & (height < 0.2), SEED + 71, wild=1.9, size=15)
    cut = carve(water, 190, 1.9, 1.4, power=0.38, most=5, soft=0.7) * fringe
    height = height - cut
    foot = to_edge((rock + 1.2 * small + 1.5 * middle > 0) & (coast > 3))
    height = height + (3.8 + large) * step(-0.4, 2.6 + small, foot) * step(60, 18, foot)
    tower = np.zeros(w.shape, np.float32)
    bx, bz = bend(w, SEED + 72, (30, 9), (12, 4.5), (5, 1.6))
    for px, pz, radius, high in TOWERS:
        far = np.hypot(bx - px, (bz - pz) * 1.15)
        tower = np.maximum(tower, high * step(radius * 1.05, radius * 0.55, far) ** 0.7 * (1 + 0.12 * noise(x, z, 7, SEED + 73, 2)))
    height = np.where((tower > 0.15) & (road > 14), np.maximum(height, np.maximum(height * 0.4, 0.2) + tower), height)
    tower = np.where(road > 14, tower, 0)
    height = np.where(height > 20, 20 + 6.5 * np.tanh((height - 20) / 7), height)

    # ---- Bases, second bases, roads and forts ----
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    tower = tower * (1 - r["top"]) * (1 - r["ramp"]) * (1 - r["basin"])
    for px, pz, radius in HEADS:
        k = step(radius + 18, radius, np.hypot(x - px, z - pz) + 9 * noise(x, z, 60, SEED + 182, 3)) * (1 - r["ramp"]) * (1 - r["basin"]) * step(9, 0, tower)
        height = np.maximum(height, mix(height, 3.9 + 0.15 * middle, k)).astype(np.float32)
    meadow = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in MEADOWS])
    height = np.maximum(height, mix(height, 3.8 + 0.25 * middle + 0.15 * large, step(9, 24, coast + 4 * middle) * step(12, -12, meadow) * step(0, -3, foot) * step(2, 0, tower))).astype(np.float32)
    even, on = blur(height, 8), step(6, 3.4, road) * (coast > 3) * step(0, -3, foot)
    height = mix(height, even, on * (1 - r["ramp"]) * (1 - r["top"]))
    keep = np.full(w.shape, 999, np.float32)
    for f in FORTS:
        keep = np.minimum(keep, -area(x, z, f["corners"], soft=False))
    clear = step(20, 32, coast) * (r["basin"] < 0.02) * step(-7, -14, r["base"]) * step(0.3, 0.02, r["ramp"]) * step(8, 15, road) * step(12, 22, keep) * step(-3, -8, river) * step(0.5, 0.1, fringe) * (tower < 0.1)
    near = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    heads = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in HEADS])
    grove = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (50, 9), (18, 3))
    for px, pz, radius in GROVES:
        grove = np.maximum(grove, radius - np.hypot((bx - px) * 0.9, (bz - pz) * 1.12))
    grove = np.where((clear > 0.6) & (foot < -3) & (near + 6 * middle > 140) & (heads > 4), grove, -99)
    wood = noise(x, z, 74, SEED + 204, 3) + 0.25 * noise(x, z, 19, SEED + 205, 2) + 0.34 * step(-46, -8, foot)
    jungle = step(-0.06, 0.04, wood) * clear * (foot < 1) * (grove < -6) * (near + 6 * middle > 140) * (heads > 10) * ((meadow > 0) | (foot > -9))
    r["built"], r["way"], r["level"], r["court"], r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        for k in ("built", "way", "level"):
            r[k] = np.maximum(r[k], out[k])
        r["court"] |= out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    r.update(height=np.minimum(height, 26.5).astype(np.float32), coast=coast, rock=rock, foot=foot, outer=outer, large=large, middle=middle, small=small, flat=flat, patch=np.maximum(patch, crest), pool=pool, cay=cay, river=river, tower=tower,
             mangrove=(fringe * step(0.5, 0.2, cut) * (r["level"] < 0.05)).astype(np.float32), cut=cut, jungle=jungle.astype(np.float32), grove=grove, road=road, clear=clear, near=near)
    return w, r


# The ground of each base: trodden earth, grass, sand and laterite, each start in its own mixture.
GROUNDS = [("8a7450", "a08a62", "66703c"), ("8f5a3c", "a06e4a", "5f6c36"), ("6e6a44", "8c8456", "9a6446"), ("b0a58c", "c4baa0", "7c7c50"), ("9c5c3a", "b0764e", "6c6a38"), ("c8b88e", "d6c8a2", "8a8a54"), ("d0c096", "bba878", "76803e"), ("6c5a3e", "84704c", "56642f")]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    lean = slope(blur(h, 1.0))
    # White sand of broken coral, ripples, seagrass in meadows, and living coral in brown, olive and rose.
    pic = lerp(c3("8d8a70") * np.ones((*h.shape, 1), np.float32), c3("cdbf9c"), step(-3.6, 0.5, h + 0.5 * middle))
    pic = pic * (1 + 0.05 * noise(x, z, 5, SEED + 121, 2, stretch=3, turn=35) * step(-0.6, 0.4, h))[..., None]
    pic = lerp(pic, c3("5b6c44"), 0.72 * some(30, 122, 0.12, 0.45) * step(0.55, -0.4, h))
    pic = lerp(pic, c3("7c7f4e"), 0.78 * some(23, 150, 0.06, 0.40) * step(1.15, 0.7, h + 0.2 * small) * step(-0.6, 0.1, h))          # seagrass that lies flat at Ebb
    pattern = noise(x, z, 6, SEED + 123, 4, rough=0.65)
    coral = np.clip(r["patch"] * some(40, 148, -0.35, 0.10) * (1 - 0.35 * step(-4, 12, r["flat"]) * some(20, 149, -0.2, 0.3)) + 0.6 * step(-8, 4, r["flat"]) * some(17, 124, 0.0, 0.4), 0, 1) * step(1.05, 0.45, h) * step(-2.6, -1.0, h)
    reef = lerp(c3("6b5a40") * np.ones_like(pic), c3("9a8458"), step(-0.5, 0.6, pattern))
    reef = lerp(reef, c3("9a6a58"), 0.6 * some(14, 125, 0.18, 0.5))
    reef = lerp(reef, c3("56583e"), 0.6 * some(9, 126, 0.2, 0.55))
    pic = lerp(pic, reef, 0.95 * coral * some(8, 127, -0.6, -0.1))
    pic = lerp(pic, c3("a89a7a"), 0.55 * some(46, 147, -0.05, 0.45) * step(1.2, 0.3, h))                                        # wet sand, darker
    pic = lerp(pic, c3("e6dabc"), step(0.9, 1.6, h + 0.2 * middle) * step(3.0, 2.0, h))
    pic = lerp(pic, c3("8c7a54"), 0.5 * step(0.35, 0.05, np.abs(h - 1.9 - 0.25 * small)) * some(9, 128, -0.2, 0.4))          # wrack of the last Flood
    # Mangrove mud with its creeks.
    mud = step(0.02, 0.3, blur(r["mangrove"], 4) + 0.8 * (r["cut"] > 0.2))
    pic = lerp(pic, lerp(c3("6a5c44") * np.ones_like(pic), c3("8a7856"), 0.5 + pattern), 0.9 * mud)
    pic = lerp(pic, c3("3f3d2c"), 0.7 * step(0.3, 0.9, r["cut"]))
    pic = lerp(pic, c3("35421f"), 0.6 * r["mangrove"])
    # Inland: grass and ferns, red earth, jungle.
    cover = step(2.2, 3.1, h + 0.45 * small + 0.25 * fine) * (1 - mud)
    g = lerp(c3("56702f") * np.ones_like(pic), c3("8a9448"), step(-0.5, 0.7, middle + 0.4 * small))
    g = lerp(g, c3("a08a56"), 0.55 * some(34, 129, 0.15, 0.6))
    g = lerp(g, c3("96583a"), 0.5 * some(24, 130, 0.36, 0.66))
    g = g * (1 + 0.20 * noise(x, z, 4.5, SEED + 131, 3))[..., None]
    pic = lerp(pic, g, cover)
    hill = step(-2, 3, r["foot"])
    pic = lerp(pic, lerp(c3("2c3f1c") * np.ones_like(pic), c3("4a6128"), 0.5 + 0.7 * small), 0.88 * np.maximum(r["jungle"], hill * step(1.5, 0.9, lean)))
    grove = step(-1, 4, r["grove"])
    e = lerp(c3("74833e") * np.ones_like(pic), c3("9a9552"), 0.5 + middle)
    e = lerp(e, c3("b89a68"), 0.6 * step(2.0, 1.0, np.abs(np.mod(x * 0.94 + z * 0.34, 46) - 23)))
    pic = lerp(pic, e, 0.9 * grove)
    # Limestone: grey and white with ochre streaks and black hollows; the walls of the hills show red rock.
    tall = step(0.8, 2.0, r["tower"])
    stone = lerp(c3("a39d8e") * np.ones_like(pic), c3("cfc9b8"), some(7, 132, -0.3, 0.5))
    stone = lerp(stone, c3("a5764a"), 0.5 * some(12, 133, 0.2, 0.6))
    stone = lerp(stone, c3("4d4b42"), 0.6 * some(5, 134, 0.25, 0.6))
    pic = lerp(pic, stone, tall * step(0.7, 1.3, lean))
    pic = lerp(pic, c3("2f431f"), 0.9 * tall * step(1.3, 0.7, lean))
    bare = step(0.85, 1.35, lean + 0.2 * fine) * (h > 1) * (1 - tall) * (1 - step(0.1, 0.5, r["ramp"]))
    pic = lerp(pic, lerp(c3("6f5642") * np.ones_like(pic), c3("8f735a"), 0.5 + pattern), 0.8 * bare)
    # Bases.
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.4, 6.0, h)
    t = np.zeros_like(pic)
    who = np.stack([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]).argmin(0)
    for n, (one, two, three) in enumerate(GROUNDS):
        k = who == n
        t[k] = lerp(lerp(c3(one)[0, 0] * np.ones((int(k.sum()), 3), np.float32), c3(two)[0, 0], some(24, 138, -0.3, 0.3)[k]), c3(three)[0, 0], 0.8 * some(17, 139, 0.08, 0.40)[k])
    pic = lerp(pic, t, (0.15 + 0.66 * some(42, 143, -0.30, 0.30) * (0.6 + 0.4 * some(15, 145, -0.3, 0.2))) * yard)
    slab = lerp(c3("b8ad94") * np.ones_like(pic), c3("d2c8ae"), some(9, 141, -0.4, 0.4))
    paved = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"])
    pic = lerp(pic, slab, (0.6 + 0.3 * r["court"]) * paved * step(1.0, 0.6, lean) * (1 - 0.35 * some(6, 146, 0.1, 0.5)))
    # Tracks of sand and laterite with two ruts.
    fade = step(20, -4, r["base"] + 9 * middle + 3 * small)
    way = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * step(1.6, 2.4, h) * fade, r["way"] * step(0.8, 1.4, h))
    pic = lerp(pic, lerp(c3("a07650") * np.ones_like(pic), c3("c2a478"), 0.5 + 0.5 * large), 0.9 * way)
    pic = lerp(pic, c3("7c5a3e"), 0.5 * way * step(0.8, 0.2, np.abs(r["road"] - 1.6)))
    pic = lerp(pic, c3("a98a60"), 0.55 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.06 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(coral=coral, cover=cover, mud=mud, hill=hill, tall=tall, bare=np.maximum(bare, tall), way=way, yard=yard, grove=grove, paved=paved)
    return np.clip(pic, 0, 0.92).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    is_("reef", (share(more["coral"]) > 0.45) & (h < 0.9))
    is_("mud", share(more["mud"]) > 0.5)
    is_("grass", (h > 2.6) & (share(more["cover"]) > 0.5))
    is_("rock", (share(more["bare"]) > 0.55) & (h > 1))
    is_("packed", (share(more["yard"]) > 0.5) | (share(r["court"]) > 0.5))
    is_("grove", share(more["grove"]) > 0.5)
    is_("jungle", share(r["jungle"]) > 0.5)
    is_("mangrove", share(r["mangrove"]) > 0.5)
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("block", (share(r["foot"]) > 4) | (share(r["tower"]) > 4))
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, px, pz, size, turn, _ in houses(w, r):
        if min(px, pz) > 8 and px < WIDE - 8 and pz < HIGH - 8:
            row, column = int(pz // 2), int(px // 2)
            deep, wide = (3, 4) if name == "delta-store" else (2, 2)
            kind[row - deep:row + deep, column - wide:column + wide] = KINDS.index("house" if name == "fishing-hut" else "block")
    return h, kind


def houses(w, r):
    """Huts of fishermen near the shore, some on its very edge, with a store and a water tower among them."""
    if "houses" in r:
        return r["houses"]
    dice, out, h = np.random.default_rng(SEED + 300), [], r["height"]
    lean, soft = slope(blur(h, 2)), blur(h, 6)
    dz, dx = np.gradient(soft, land.GRID)
    free = lambda px, pz: pick(r["road"], px, pz) > 7 and pick(r["base"], px, pz) < -9 and pick(r["ramp"], px, pz) < 0.02 and pick(r["level"], px, pz) < 0.02 and pick(r["jungle"], px, pz) < 0.1 and pick(r["mangrove"], px, pz) < 0.1 and pick(r["grove"], px, pz) < -5 and pick(r["foot"], px, pz) < -4 and pick(r["tower"], px, pz) < 0.1
    for hx, hz, count, spread in VILLAGES:
        got = 0
        for _ in range(1500):
            if got == count:
                break
            px, pz = (2 * round((v + dice.normal(0, spread * 0.7)) / 2) for v in (hx, hz))
            if 3.05 < pick(h, px, pz) < 5.8 and pick(lean, px, pz) < 0.24 and free(px, pz) and all(math.hypot(px - q[1], pz - q[2]) > 11.5 for q in out):
                turn = math.atan2(-pick(dx, px, pz), -pick(dz, px, pz)) + dice.choice([0, 0, math.pi / 2]) + dice.uniform(-0.12, 0.12)
                out.append(("fishing-hut" if got % 5 != 3 else "delta-house", float(px), float(pz), dice.uniform(0.95, 1.2), turn, 0.15))
                got += 1
    for hx, hz in LIGHTS:
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 40 // land.GRID
        part = h[row - k:row + k, column - k:column + k]
        a, b = np.unravel_index(np.argmax(np.where((slope(part) < 0.4) & (part < 9), part, 0)), part.shape)
        out.append(("lighthouse", 2.0 * round((column - k + b) * land.GRID / 2) - BEYOND, 2.0 * round((row - k + a) * land.GRID / 2) - BEYOND, 1.3, 0.4, 0.3))
    r["houses"] = out
    return out


# Vents that belong to nobody: name, the two starts between them, kind of ground; and those at places drawn by hand.
BETWEEN = [("Reef Road Vent", 0, 1, "any"), ("Mirror Reef Vent", 1, 2, "any"), ("Lantern Gap Vent", 2, 3, "any"), ("Karst Vent", 3, 4, "any"), ("Clove Gap Vent", 4, 5, "any"), ("Turtle Bar Vent", 5, 6, "any"), ("Palm Bar Vent", 6, 7, "any"), ("Mangrove Bar Vent", 7, 0, "any")]
MIDDLE = [("Pearl Vent", (1006, 926), "yard"), ("Battery Vent", (648, 688), "yard"), ("Tower Vent", (1342, 614), "yard"), ("Fort Vent", (1412, 1220), "yard"), ("Spice Vent", (666, 1318), "yard"), ("Blue Hole Vent", (940, 1280), "sea"), ("Coral Garden Vent", (1370, 1040), "sea"), ("Northern Pool Vent", (840, 660), "sea")]
WEAK = ["The wall fell towards the reef in the south-east. At Ebb a bar leads up to it; at Flood it is a shore for hovercraft.", "The gap looks at the reef, dry at Ebb.", "The gap looks at the reef, dry at Ebb.", "The gap looks at the pools, and only the Ebb opens the way to it.", "The gap looks at the reef in the north, dry at Ebb."]


def plan(w, r, h, kind):
    out = {"title": "Coral Isles", "about": "Green islands around a coral sea. At low water tanks cross on the reefs.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["Coral reef", "Dry at low water, slow for tanks. Ships only at high water."], ["Deep pools", "They never dry out. Ships in them wait for high water."], ["Mangrove", "Hides units. No tanks and no ships."], ["Jungle", "Hides units. Very slow, and no hovercraft."], ["Hills and limestone", "Nobody can climb them."], ["Fortresses", "Each has a gap in its wall that opens at low water."]]}
    find = Finder(w, r, h, kind, out, STARTS, soft=("mangrove", "jungle"))
    find.vents("home", "Home", 9, 36)
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.70)
    find.vents("field", "Garden", 27, 40, within=0.05)
    find.vents("flats", "Shore", 43, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((40, 46, 52), ((940, 740), (1100, 1040), (1220, 680), (820, 1040)))
    return find.finish()


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.7 * step(1.0, 0.4, r["height"]))
    lay("rock", 0.8 * more["coral"])
    lay("mud", more["mud"])
    lay("grass", more["cover"])
    lay("soil", np.maximum(0.55 * more["yard"], 0.8 * more["way"]) * more["cover"])
    lay("jungle", 0.85 * np.maximum(r["jungle"], more["hill"]))
    lay("rock", more["bare"])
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
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 8 // land.GRID
        near[row - k:row + k, column - k:column + k] = False
    open_ &= near
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    hill = (r["foot"] > 0) & (lean < 1.3)
    add("jungle", np.where(open_, 0.85 * r["jungle"], 0) + np.where(hill, 0.62, 0) + np.where((r["tower"] > 5) & (lean < 1.4), 0.7, 0), 330000, (0.7, 1.35), 0.25, gap=5.4)
    add("mangrove", np.where(near, 0.9 * r["mangrove"], 0), 420000, (0.7, 1.35), 0.15, gap=3.9)
    add("palm", np.where(open_ & (r["grove"] > 1), 0.9, 0), 160000, (0.8, 1.15), 0.12, gap=7.5)
    beach = open_ & (h > 2.1) & (h < 4.6) & (r["coast"] < 48) & (r["mangrove"] < 0.05)
    add("palm", np.where(beach, 0.05 + 0.4 * step(0.0, 0.5, noise(x, z, 36, SEED + 302, 3)), 0) + np.where(open_ & (h > 3), 0.02, 0), 130000, (0.7, 1.2), 0.12, gap=4.5)
    add("shrub", np.where(open_ & (h > 2.6) & (r["jungle"] < 0.3), 0.05 + 0.4 * step(0.05, 0.5, noise(x, z, 30, SEED + 303, 3)), 0), 150000, (0.3, 0.8), 0.05, power=1.4, gap=2.4)
    add("coral", np.where((h < 0.5) & (h > -2.0) & near, 0.62 * r["more"]["coral"], 0), 260000, (0.4, 1.5), 0.15, power=1.5, gap=2.4)
    steep = (r["tower"] > 0.05) & (r["tower"] < 2.5) & (h > -0.6)
    add("boulder", np.where(steep, 0.12, 0) + np.where((r["foot"] > -5) & (r["foot"] < 1) & open_, 0.08, 0), 160000, (0.35, 1.0), 0.35, power=2, gap=2.6)
    put = lambda name, px, pz, size=1.0, turn=0.0, sink=0.1: all_.append((name, px, pz, size, turn, sink))
    for hx, hz, count, spread in VILLAGES:
        got = 0
        for _ in range(500):
            px, pz = hx + dice.normal(0, spread * 1.2), hz + dice.normal(0, spread * 1.2)
            if got < max(2, count // 2) and -3.5 < pick(h, px, pz) < -0.2 and pick(r["basin"], px, pz) < 0.05 and all(math.hypot(px - t[1], pz - t[2]) > 14 for t in all_[-6:]):
                put(dice.choice(["felucca", "trawler", "felucca"]), px, pz, dice.uniform(0.7, 0.95), dice.uniform(0, 6.28))
                got += 1
    for name, hx, hz, *_ in houses(w, r):
        if name == "fishing-hut" and dice.random() < 0.4:
            put(dice.choice(["crates", "drums"]), hx + dice.uniform(5, 7), hz + dice.uniform(-5, 5), dice.uniform(0.6, 0.9), dice.uniform(0, 6.28), 0.05)
    for px, pz, turn, size in WRECKS:
        put("shipwreck", px, pz, size, turn, 0.8)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
