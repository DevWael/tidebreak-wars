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
WIDE, HIGH = 1920, 1800
SEED = 5113
LOOK = {"sun": [-56, -64], "sun_colour": "fff2d8", "sun_energy": 2.05, "sky_top": "4a86b8", "sky_horizon": "d6e6e4", "exposure": 0.90, "saturation": 1.05, "water": [1.12, 1.26, 1.14]}

# ---- The plan, drawn by hand, in metres ----

COASTS = [
    # Heron Island, for start 1
    [(170, 440), (250, 404), (330, 440), (420, 420), (486, 480), (470, 540), (512, 610), (450, 660), (430, 740), (350, 780), (280, 736), (186, 770), (150, 680), (190, 600), (136, 520)],
    # Green Mountain Island, for starts 2 and 3
    [(500, 250), (536, 176), (640, 140), (720, 166), (790, 116), (900, 140), (980, 92), (1080, 136), (1180, 120), (1290, 150), (1348, 220), (1306, 300), (1340, 384), (1262, 450), (1180, 420), (1130, 484), (1050, 440), (1004, 396), (930, 446), (876, 392), (800, 420), (768, 500), (690, 486), (620, 520), (556, 460), (504, 410), (536, 320)],
    # Lantern Island, limestone, for start 4
    [(1420, 420), (1490, 366), (1580, 392), (1660, 346), (1746, 396), (1726, 480), (1786, 560), (1722, 630), (1650, 650), (1570, 712), (1480, 664), (1500, 590), (1420, 560), (1392, 490)],
    # Clove Island, for start 5
    [(1490, 890), (1580, 842), (1650, 884), (1740, 850), (1796, 930), (1762, 1010), (1810, 1110), (1756, 1190), (1690, 1210), (1660, 1310), (1560, 1300), (1520, 1200), (1452, 1130), (1500, 1040), (1440, 960)],
    # Turtle Island, for start 6
    [(1120, 1400), (1172, 1330), (1270, 1318), (1340, 1350), (1420, 1306), (1490, 1390), (1452, 1470), (1480, 1570), (1390, 1630), (1300, 1610), (1230, 1640), (1150, 1570), (1170, 1490)],
    # Palm Island, for start 7
    [(616, 1450), (660, 1366), (760, 1384), (830, 1340), (930, 1360), (976, 1430), (930, 1500), (966, 1590), (890, 1660), (800, 1630), (710, 1690), (620, 1640), (650, 1540)],
    # Mangrove Island, for start 8
    [(150, 1080), (210, 1014), (290, 1040), (366, 996), (450, 1040), (500, 1120), (456, 1200), (510, 1290), (430, 1370), (350, 1330), (270, 1390), (170, 1340), (190, 1250), (134, 1170)],
    # The rock of the great fortress
    [(846, 880), (868, 806), (950, 772), (1036, 794), (1082, 866), (1050, 936), (996, 1000), (908, 984), (856, 940)],
    # The islands of the small forts
    [(522, 640), (570, 572), (660, 580), (690, 650), (640, 720), (556, 716)], [(1232, 560), (1284, 508), (1352, 530), (1370, 596), (1310, 640), (1246, 624)], [(1300, 1170), (1350, 1110), (1424, 1146), (1434, 1214), (1370, 1246), (1310, 1230)], [(560, 1270), (590, 1206), (660, 1220), (690, 1290), (640, 1344), (574, 1330)],
    # Small islands in the inner sea
    [(856, 600), (900, 560), (966, 548), (1020, 566), (1044, 610), (1000, 628), (952, 612), (906, 640), (868, 640)], [(690, 800), (730, 752), (770, 776), (752, 824), (716, 856)], [(664, 1060), (720, 1030), (790, 1050), (838, 1090), (826, 1140), (770, 1132), (740, 1176), (696, 1150)], [(1140, 1050), (1180, 1000), (1226, 1016), (1222, 1080), (1250, 1140), (1214, 1172), (1176, 1130)], [(1010, 1230), (1052, 1186), (1104, 1206), (1096, 1262), (1130, 1310), (1080, 1330), (1040, 1290)], [(1190, 760), (1236, 716), (1300, 730), (1290, 790), (1236, 820)],
    [(330, 880), (386, 856), (412, 900), (372, 960), (336, 940)], [(1556, 756), (1602, 736), (1634, 776), (1590, 812)], [(1040, 1496), (1070, 1466), (1092, 1514), (1056, 1546)],
    # Far out: a chain of hills in the west, the coast of a large land in the north-east, and two low islands
    [(-150, 30), (-70, -20), (-30, 60), (-60, 170), (-20, 290), (-90, 380), (-70, 480), (-150, 520), (-230, 420), (-190, 260), (-240, 130)], [(-120, 640), (-76, 610), (-50, 670), (-96, 720)], [(-50, 850), (0, 826), (14, 890), (-34, 950), (-80, 920)],
    [(1620, -400), (1660, -190), (1740, -130), (1800, -160), (1880, -60), (1990, -30), (2010, 70), (2100, 130), (2060, 240), (2150, 330), (2400, 360), (2400, -400)], [(1860, 716), (1936, 690), (1984, 764), (1910, 830), (1862, 782)],
    [(1730, 1650), (1790, 1596), (1880, 1610), (1960, 1700), (2060, 1720), (2040, 1790), (1930, 1770), (1850, 1700), (1780, 1712)], [(250, 1710), (320, 1660), (392, 1700), (420, 1790), (350, 1820), (300, 1770)], [(-240, 1560), (-160, 1500), (-110, 1580), (-150, 1700), (-250, 1710)],
]
# The crests of the hills: x, z, height, half the width. Nobody drives over them.
CRESTS = [
    [(206, 700, 10, 26), (250, 680, 17, 40), (320, 720, 14, 34), (372, 744, 9, 20)], [(420, 460, 10, 22), (446, 520, 14, 28), (462, 606, 10, 22)],
    [(770, 160, 10, 26), (840, 190, 20, 44), (900, 240, 24, 56), (970, 230, 25, 60), (1020, 180, 18, 42), (1046, 150, 10, 24)], [(900, 240, 22, 50), (880, 310, 18, 42), (850, 350, 10, 24)], [(970, 230, 22, 48), (990, 310, 17, 38), (980, 352, 10, 22)],
    [(1286, 180, 9, 20), (1310, 210, 12, 24)], [(520, 380, 9, 20), (560, 420, 13, 26)],
    [(1470, 400, 10, 22), (1500, 420, 15, 28)], [(1740, 440, 9, 18)] * 2, [(1700, 600, 14, 26), (1746, 566, 10, 22)],
    [(1500, 920, 10, 22), (1540, 890, 13, 26)], [(1720, 930, 15, 32), (1746, 960, 11, 26)], [(1590, 1250, 11, 28), (1620, 1200, 17, 38), (1690, 1170, 13, 30)],
    [(1180, 1390, 9, 22), (1200, 1360, 12, 26)], [(1420, 1580, 9, 22), (1440, 1540, 11, 24)], [(900, 1600, 9, 24), (926, 1560, 10, 22)],
    [(200, 1290, 10, 24), (260, 1330, 13, 28)], [(420, 1300, 12, 28), (460, 1270, 9, 22)],
    [(-150, 80, 14, 50), (-120, 170, 22, 66), (-140, 280, 17, 56), (-150, 400, 23, 70), (-150, 470, 13, 44)], [(1700, -260, 18, 80), (1840, -210, 24, 100), (1980, -120, 20, 80), (2100, 0, 25, 100), (2160, 150, 21, 80), (2200, 280, 17, 60)], [(-180, 1580, 19, 60), (-170, 1660, 14, 50)],
    [(1190, 1050, 9, 22), (1206, 1140, 11, 24)], [(740, 1070, 8, 22), (790, 1100, 10, 24)], [(886, 596, 8, 20), (916, 588, 9, 20)],
]
# Limestone towers, worn hollow at the foot, a cap of jungle on top: x, z, radius, height.
TOWERS = [(1446, 530, 15, 17), (1590, 672, 17, 20), (1690, 396, 16, 19), (1560, 420, 12, 14), (1520, 740, 14, 18), (1652, 730, 11, 14), (1790, 640, 13, 17), (1386, 660, 12, 16), (1420, 720, 9, 12), (1600, 770, 13, 15), (1236, 776, 13, 17), (1310, 716, 9, 12), (1180, 700, 12, 15), (1196, 1016, 13, 16), (1262, 1130, 9, 12), (1130, 1020, 9, 11),
          (966, 580, 13, 16), (1060, 566, 9, 12), (1010, 596, 10, 13), (700, 1090, 12, 15), (700, 1040, 9, 12), (840, 1160, 10, 13), (734, 806, 12, 15), (664, 860, 9, 11), (1062, 1230, 13, 16), (1092, 1300, 10, 13), (1120, 1180, 8, 11), (1000, 1180, 8, 10), (368, 896, 10, 13), (1890, 756, 20, 22), (1816, 800, 10, 13), (-40, 884, 18, 20), (1056, 1504, 9, 12), (1846, 480, 10, 14), (1400, 330, 10, 14), (1440, 780, 9, 13)]
# Reef and sand that carry tanks at Ebb: x, z, half the width.
FLATS = [
    [(470, 520, 40), (520, 500, 44), (580, 470, 40)], [(1310, 370, 40), (1366, 430, 40), (1430, 480, 40)], [(1590, 670, 36), (1540, 760, 34), (1570, 880, 40)], [(1590, 1270, 40), (1520, 1330, 44), (1440, 1370, 40)], [(1150, 1500, 40), (1090, 1440, 36), (1010, 1460, 32), (940, 1450, 40)], [(660, 1500, 40), (590, 1420, 36), (540, 1380, 32), (450, 1330, 40)], [(300, 1040, 40), (270, 960, 34), (330, 850, 32), (330, 750, 40)],
    [(480, 580, 34), (550, 640, 38)], [(650, 490, 34), (640, 550, 32), (620, 600, 36)], [(650, 670, 32), (710, 720, 28), (790, 780, 26), (880, 850, 36)],
    [(1230, 420, 34), (1260, 480, 32), (1290, 540, 36)], [(1440, 550, 34), (1390, 570, 32), (1330, 580, 36)], [(1270, 610, 32), (1200, 660, 26), (1130, 740, 28), (1040, 830, 36)],
    [(1480, 1090, 34), (1440, 1140, 32), (1400, 1180, 36)], [(1330, 1350, 34), (1350, 1290, 30), (1370, 1220, 36)], [(1330, 1170, 30), (1270, 1070, 26), (1160, 970, 28), (1040, 920, 36)],
    [(480, 1220, 34), (530, 1250, 30), (590, 1270, 36)], [(720, 1390, 34), (690, 1350, 30), (650, 1310, 36)], [(660, 1240, 30), (680, 1150, 26), (800, 1020, 28), (900, 950, 36)],
    [(980, 430, 34), (1000, 500, 24), (950, 560, 28), (900, 660, 24), (940, 790, 34)], [(1010, 1470, 30), (1020, 1380, 24), (1060, 1300, 28), (980, 1120, 24), (960, 980, 34)], [(400, 700, 34), (470, 800, 26), (430, 910, 26), (420, 1040, 34)], [(1510, 920, 34), (1440, 850, 24), (1380, 760, 24), (1350, 640, 30)],
    [(610, 700, 26), (560, 800, 22), (590, 920, 24), (640, 1080, 22), (640, 1210, 26)], [(1420, 840, 22), (1330, 900, 22), (1220, 880, 20), (1070, 880, 28)], [(430, 910, 22), (560, 920, 20), (700, 930, 22), (870, 910, 28)],
]
# Deep blue pools that no Ebb empties: x, z, radius, depth.
POOLS = [(800, 620, 70, 7), (1090, 640, 62, 6), (760, 930, 58, 7), (1200, 940, 52, 5), (900, 1240, 86, 8), (1200, 1240, 72, 6), (520, 1080, 56, 6), (1330, 1000, 66, 7), (480, 700, 40, 5), (780, 1260, 58, 6), (1400, 960, 46, 5), (840, 560, 46, 6), (1290, 850, 40, 5), (640, 800, 38, 5), (530, 870, 36, 4), (1140, 560, 46, 5), (860, 1080, 34, 5), (1090, 1090, 44, 5), (820, 720, 34, 5), (1440, 1040, 40, 5), (690, 1000, 30, 4)]
# The line inside which the sea is shallow. Outside it falls away to the deep.
INNER = [(330, 560), (640, 330), (960, 260), (1240, 300), (1560, 480), (1650, 700), (1640, 860), (1620, 1130), (1480, 1330), (1290, 1470), (1050, 1530), (800, 1520), (560, 1440), (330, 1240), (240, 1010), (270, 820)]
# Where mangrove grows on the shore, and how wide: x, z, radius.
MANGROVES = [(450, 1080, 86), (250, 1040, 74), (490, 1290, 66), (180, 1130, 64), (640, 1420, 60), (790, 440, 70), (930, 420, 56), (1070, 430, 50), (510, 330, 54), (200, 620, 60), (460, 720, 60), (1480, 1010, 66), (1550, 1290, 50), (1160, 1480, 60), (880, 1370, 50), (730, 1110, 44), (1760, 1010, 56)]
STARTS = [
    dict(name="Heron Island", high=6.8, edge=8, land=(312, 584), harbour=(214, 530), sea=(58, 440), front=(372, 590), channel=[(150, 500), (70, 470), (-60, 440)], ramps=[[(360, 560), (412, 520), (474, 516)], [(340, 630), (372, 690), (384, 744)], [(380, 590), (430, 600), (484, 590)]]),
    dict(name="Sunbird", high=7.2, edge=7, land=(672, 320), harbour=(612, 220), sea=(540, 56), front=(660, 380), channel=[(590, 130), (560, 50), (520, -80)], ramps=[[(640, 370), (620, 420), (590, 470)], [(700, 340), (740, 380), (700, 450), (670, 480)]]),
    dict(name="Green Mountain", high=7.6, edge=7, land=(1146, 296), harbour=(1196, 200), sea=(1250, 46), front=(1150, 350), channel=[(1206, 120), (1240, 40), (1270, -80)], ramps=[[(1190, 320), (1240, 360), (1310, 372)], [(1120, 340), (1090, 390), (1060, 430)]]),
    dict(name="Lantern Island", high=7.0, edge=5, land=(1574, 530), harbour=(1676, 496), sea=(1864, 420), front=(1530, 540), channel=[(1760, 470), (1840, 440), (1980, 420)], ramps=[[(1530, 510), (1480, 490), (1430, 484)], [(1560, 580), (1540, 630), (1540, 700)]]),
    dict(name="Clove Island", high=7.4, edge=8, land=(1620, 1050), harbour=(1722, 1082), sea=(1872, 1100), front=(1580, 1060), channel=[(1800, 1070), (1870, 1080), (1990, 1100)], ramps=[[(1600, 1000), (1586, 950), (1566, 880)], [(1580, 1080), (1530, 1100), (1480, 1100)], [(1590, 1100), (1560, 1170), (1560, 1240)]]),
    dict(name="Turtle Island", high=6.4, edge=11, land=(1306, 1462), harbour=(1346, 1566), sea=(1410, 1744), front=(1310, 1410), channel=[(1370, 1650), (1410, 1730), (1440, 1860)], ramps=[[(1340, 1420), (1390, 1390), (1440, 1370)], [(1260, 1450), (1210, 1460), (1160, 1494)], [(1300, 1410), (1310, 1370), (1330, 1330)]]),
    dict(name="Palm Island", high=6.2, edge=13, land=(776, 1496), harbour=(738, 1600), sea=(680, 1752), front=(800, 1450), channel=[(700, 1680), (680, 1750), (650, 1880)], ramps=[[(840, 1480), (890, 1460), (940, 1450)], [(750, 1480), (700, 1480), (640, 1490)], [(780, 1450), (750, 1410), (710, 1384)]]),
    dict(name="Mangrove Island", high=6.6, edge=9, land=(340, 1168), harbour=(236, 1210), sea=(58, 1290), front=(384, 1170), channel=[(150, 1230), (70, 1270), (-60, 1300)], ramps=[[(320, 1120), (300, 1080), (296, 1030)], [(380, 1190), (430, 1210), (480, 1216)], [(360, 1230), (390, 1280), (440, 1330)]]),
]
# Places for a second base: x, z, radius.
HEADS = [(420, 680, 40), (760, 440, 40), (1000, 390, 34), (1270, 400, 44), (1650, 590, 40), (1540, 950, 42), (1600, 1180, 30), (1420, 1430, 40), (900, 1420, 44), (440, 1140, 44)]


def knoll(n, s):
    """High ground with the shape of a real one: longer one way, with bays and corners, and no two alike. Its short side looks at the harbour."""
    dice, (cx, cz) = np.random.default_rng(SEED + 500 + n), s["land"]
    lean, long, wide = math.atan2(s["harbour"][1] - cz, s["harbour"][0] - cx), dice.uniform(0.86, 0.96), dice.uniform(1.10, 1.24)
    out = []
    for a in np.linspace(0, math.tau, 13, endpoint=False):
        u, v = 92 * long * math.cos(a) * dice.uniform(0.86, 1.14), 92 * wide * math.sin(a) * dice.uniform(0.80, 1.18)
        out.append((cx + u * math.cos(lean) - v * math.sin(lean), cz + u * math.sin(lean) + v * math.cos(lean)))
    return out


for number, start in enumerate(STARTS):
    start["shape"] = knoll(number, start)
ROADS = [
    [(360, 560), (412, 520), (474, 516), (530, 496), (590, 470), (620, 420), (640, 370)], [(340, 630), (372, 690), (384, 744), (340, 850), (276, 950), (296, 1030), (300, 1080), (320, 1120)], [(380, 590), (430, 600), (484, 590), (560, 640)],
    [(700, 340), (740, 380), (700, 450), (650, 500), (630, 580)], [(740, 380), (820, 390), (900, 400), (1000, 400), (1090, 390)], [(1190, 320), (1240, 360), (1310, 372), (1366, 430), (1430, 484), (1480, 490), (1530, 510)], [(1240, 370), (1240, 430), (1270, 500), (1300, 560)],
    [(1560, 580), (1540, 630), (1540, 700), (1540, 790), (1566, 880), (1586, 950), (1600, 1000)], [(1580, 1080), (1530, 1100), (1480, 1100), (1420, 1160)], [(1590, 1100), (1560, 1170), (1560, 1240), (1520, 1330), (1440, 1370), (1390, 1390), (1340, 1420)], [(1300, 1410), (1310, 1370), (1340, 1300), (1370, 1220)],
    [(1260, 1450), (1210, 1460), (1160, 1494), (1090, 1440), (1010, 1460), (940, 1450), (890, 1460), (840, 1480)], [(780, 1450), (750, 1410), (710, 1384), (660, 1310)], [(750, 1480), (700, 1480), (640, 1490), (590, 1420), (510, 1370), (440, 1330), (390, 1280), (360, 1230)], [(380, 1190), (430, 1210), (480, 1216), (590, 1270)],
]
# Fishing villages on the shore: x, z, how many houses, how far they spread. And groves of palms in rows: x, z, radius.
VILLAGES = [(300, 460, 8, 34), (420, 640, 7, 30), (700, 200, 9, 34), (560, 300, 6, 28), (740, 460, 8, 34), (1090, 200, 7, 32), (1250, 260, 8, 34), (1060, 420, 6, 30), (1650, 420, 8, 32), (1500, 620, 7, 30), (1740, 540, 6, 28), (1690, 1000, 7, 30), (1540, 960, 7, 32), (1520, 1160, 6, 30), (1240, 1580, 8, 34), (1430, 1420, 7, 30), (1180, 1540, 6, 28),
            (680, 1600, 8, 34), (900, 1440, 8, 34), (840, 1620, 6, 30), (220, 1300, 6, 30), (440, 1110, 7, 32), (330, 1310, 6, 28), (770, 1090, 3, 26), (1060, 1240, 3, 24), (966, 620, 3, 26), (300, 1730, 6, 40), (1780, 1680, 6, 40), (-120, 300, 6, 40), (2080, 260, 6, 50)]
GROVES = [(420, 480, 46), (240, 470, 40), (760, 230, 56), (1230, 420, 50), (1060, 200, 44), (1660, 620, 50), (1560, 960, 60), (1660, 1240, 60), (1240, 1380, 54), (1400, 1500, 60), (1200, 1580, 50), (860, 1410, 60), (900, 1560, 60), (680, 1650, 50), (690, 1420, 46), (430, 1160, 50), (290, 1290, 50), (320, 1740, 60), (1780, 1690, 60)]
LIGHTS = [(1000, 110), (1770, 640), (160, 1100), (1470, 1600), (-30, 840)]
WRECKS = [(1450, 900, 0.7, 1.1), (560, 1010, 2.4, 1.0), (1110, 1320, 1.2, 1.0), (850, 690, 5.4, 1.0), (120, 900, 0.3, 1.2)]
FORTS = [
    dict(name="Pearl Fortress", style="coral", great=True, floor=8.0, corners=[(884, 886), (892, 832), (948, 806), (1012, 800), (1056, 846), (1040, 906), (986, 952), (920, 940)], gates=[(1, 0.5), (4, 0.5), (7, 0.5)], breaches=[(5, 0.5)], keep=None, inside=None, skirt=13, seed=4, free=[(966, 886, 13)]),
    dict(name="Heron Battery", style="coral", kind="battery", to=(700, 800), great=False, floor=5.4, corners=[(556, 628), (600, 592), (652, 618), (648, 676), (586, 694)], gates=[(0, 0.5)], breaches=[(640, 672)], skirt=11, seed=2, free=[(608, 648, 17)]),
    dict(name="Lantern Tower", style="coral", kind="tower", great=False, floor=6.6, corners=[(1266, 560), (1300, 536), (1340, 570), (1310, 612), (1270, 604)], gates=[(1330, 550)], breaches=[(1280, 610)], skirt=10, seed=6, free=[(1302, 574, 13)]),
    dict(name="Clove Fort", style="coral", great=False, floor=5.8, corners=[(1332, 1160), (1376, 1138), (1412, 1172), (1398, 1218), (1346, 1218)], gates=[(2, 0.5)], breaches=[(4, 0.5)], skirt=11, seed=3, free=[(1372, 1180, 13)]),
    dict(name="Old Spice Fort", style="coral", kind="ruin", great=False, floor=5.0, corners=[(588, 1270), (612, 1232), (654, 1240), (668, 1290), (632, 1322), (594, 1312)], gates=[(4, 0.5)], breaches=[(1, 0.5)], skirt=11, seed=5, free=[(626, 1278, 13)]),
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
        keep = np.minimum(keep, np.hypot(c.x - s["land"][0], c.z - s["land"][1]) - 112)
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
    fringe = step(0, 8, grown) * step(-36, -28, coast + 5 * middle) * step(46, 36, coast + 8 * middle) * step(16, 24, road) * step(32, 42, ramp) * step(6, -8, flat) * step(-2, -8, pool) * step(2, -4, rock)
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
    grove = np.where((clear > 0.6) & (foot < -3) & (near + 6 * middle > 112) & (heads > 4), grove, -99)
    wood = noise(x, z, 74, SEED + 204, 3) + 0.25 * noise(x, z, 19, SEED + 205, 2) + 0.34 * step(-46, -8, foot)
    jungle = step(-0.06, 0.04, wood) * clear * (foot < 1) * (grove < -6) * (near + 6 * middle > 114) * (heads > 10)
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
    pic = lerp(pic, c3("7c7f4e"), 0.62 * some(23, 150, 0.16, 0.50) * step(1.15, 0.7, h + 0.2 * small) * step(-0.6, 0.1, h))          # seagrass that lies flat at Ebb
    pattern = noise(x, z, 6, SEED + 123, 4, rough=0.65)
    coral = np.clip(r["patch"] * some(40, 148, -0.35, 0.10) * (1 - 0.35 * step(-4, 12, r["flat"]) * some(20, 149, -0.2, 0.3)) + 0.6 * step(-8, 4, r["flat"]) * some(17, 124, 0.0, 0.4), 0, 1) * step(1.05, 0.45, h) * step(-2.6, -1.0, h)
    reef = lerp(c3("7d6a4c") * np.ones_like(pic), c3("a89566"), step(-0.5, 0.6, pattern))
    reef = lerp(reef, c3("9a6a58"), 0.6 * some(14, 125, 0.18, 0.5))
    reef = lerp(reef, c3("56583e"), 0.6 * some(9, 126, 0.2, 0.55))
    pic = lerp(pic, reef, 0.86 * coral * some(8, 127, -0.45, 0.1))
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
MIDDLE = [("Pearl Vent", (966, 886), "yard"), ("Battery Vent", (608, 648), "yard"), ("Tower Vent", (1302, 574), "yard"), ("Fort Vent", (1372, 1180), "yard"), ("Spice Vent", (626, 1278), "yard"), ("Blue Hole Vent", (900, 1240), "sea"), ("Coral Garden Vent", (1330, 1000), "sea"), ("Northern Pool Vent", (800, 620), "sea")]
WEAK = ["The wall fell towards the reef in the south-east. At Ebb a bar leads up to it; at Flood it is a shore for hovercraft.", "The gap looks at the reef, dry at Ebb.", "The gap looks at the reef, dry at Ebb.", "The gap looks at the pools, and only the Ebb opens the way to it.", "The gap looks at the reef in the north, dry at Ebb."]


def plan(w, r, h, kind):
    out = {"title": "Coral Isles", "about": "Green islands around a coral sea. In low water tanks cross on the reefs.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["Coral reef", "Dry in low water, slow for tanks. Ships only in high water."], ["Deep pools", "They never fall dry. Ships in them wait for high water."], ["Mangrove", "Hides units. No tanks and no ships."], ["Jungle", "Hides units. Very slow, and no hovercraft."], ["Hills and limestone", "Nobody gets up there."], ["Fortresses", "Each has a gap in its wall that opens in low water."]]}
    find = Finder(w, r, h, kind, out, STARTS, soft=("mangrove", "jungle"))
    find.vents("home", "Home", 9, 36)
    find.vents("sea", "Sea", 16, 50, choices=2, lead=0.70)
    find.vents("field", "Garden", 26, 40, within=0.06)
    find.vents("flats", "Shore", 43, 42)
    find.between(BETWEEN)
    find.near(MIDDLE)
    find.salvage((46, 52), ((900, 700), (1060, 1000), (1180, 640), (780, 1000), (560, 880), (1400, 820), (1010, 1330)))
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
    add("coral", np.where((h < 0.5) & (h > -2.0) & near, 0.32 * r["more"]["coral"], 0), 200000, (0.4, 1.3), 0.15, power=1.6, gap=2.6)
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
