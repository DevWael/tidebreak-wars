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
    [(960, 90), (1030, 92), (1058, 140), (1012, 232), (1010, 300), (996, 346), (1012, 400), (962, 462), (880, 474), (842, 530), (762, 560), (702, 604), (648, 580), (670, 500), (612, 452), (654, 400), (640, 336), (680, 286), (674, 212), (758, 170), (798, 120), (880, 130)],
    # Whaleback Island, for start 8
    [(104, 900), (130, 806), (220, 772), (290, 748), (370, 770), (430, 736), (484, 780), (470, 850), (532, 900), (592, 980), (572, 1056), (470, 1078), (392, 1122), (312, 1108), (250, 1142), (140, 1140), (80, 1080), (60, 980)],
    # The Anvil
    [(560, 690), (612, 640), (684, 652), (700, 722), (660, 792), (602, 834), (544, 802), (528, 740)],
    # Birch Island, for start 7
    [(420, 1270), (480, 1220), (560, 1230), (620, 1190), (702, 1210), (742, 1280), (720, 1350), (764, 1410), (730, 1490), (762, 1560), (692, 1622), (602, 1600), (540, 1652), (450, 1640), (388, 1592), (412, 1510), (358, 1462), (380, 1400), (350, 1330)],
    # Kelp Island
    [(822, 1262), (880, 1284), (900, 1370), (852, 1424), (796, 1384), (790, 1310)],
    # The rock at the end of the North Sound
    [(958, 506), (1010, 488), (1054, 512), (1050, 562), (1004, 584), (956, 558)],
    # Islands far out
    [(-14, 130), (30, 96), (52, 150), (24, 214), (-16, 200)], [(-50, 700), (-16, 640), (0, 700), (-26, 772), (-60, 760)], [(596, 36), (690, 20), (720, 60), (640, 82)], [(180, 1660), (260, 1610), (300, 1660), (230, 1730), (170, 1720)], [(780, 1722), (860, 1700), (890, 1740), (820, 1790)],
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
    [(1640, 130, 12, 28), (1720, 112, 20, 42), (1820, 92, 24, 50), (1930, 60, 25, 58), (2030, 80, 20, 48), (2130, 40, 25, 60), (2260, 30, 23, 60)], [(1930, 60, 25, 58), (1990, -30, 20, 48), (2100, -70, 24, 58), (2260, -110, 21, 60)], [(1870, 180, 13, 34), (1960, 170, 20, 44), (2060, 200, 23, 50), (2180, 170, 19, 46), (2290, 200, 24, 56)], [(1680, 380, 12, 28), (1740, 368, 20, 40), (1820, 400, 25, 54), (1870, 480, 21, 54), (1850, 560, 19, 46), (1870, 640, 23, 50), (1900, 700, 17, 44)],
    [(1870, 480, 21, 54), (1950, 440, 24, 56), (2040, 470, 19, 48), (2130, 420, 25, 60), (2230, 440, 22, 56)], [(1850, 560, 19, 46), (1960, 560, 23, 50), (2060, 600, 25, 60), (2170, 560, 20, 50), (2280, 590, 24, 60)], [(1900, 700, 20, 48), (1990, 690, 25, 56), (2080, 720, 19, 46), (2190, 680, 24, 56), (2290, 710, 20, 50)],
    [(1290, 862, 12, 28), (1350, 830, 21, 44), (1430, 800, 25, 50), (1500, 838, 18, 40), (1552, 872, 12, 28)], [(1430, 800, 22, 44), (1420, 884, 14, 34)], [(1440, 1102, 14, 30), (1510, 1080, 22, 40), (1590, 1088, 15, 32)],
    [(1856, 900, 14, 38), (1900, 980, 22, 54), (1880, 1080, 20, 48), (1850, 1180, 24, 50), (1876, 1300, 20, 46), (1842, 1420, 23, 50), (1880, 1560, 25, 66), (1860, 1700, 20, 54), (1900, 1900, 25, 90)], [(1900, 980, 22, 54), (1970, 920, 24, 56), (2070, 930, 20, 50), (2160, 880, 25, 60), (2280, 890, 22, 60)],
    [(1880, 1080, 20, 46), (1960, 1060, 25, 56), (2060, 1090, 21, 50), (2150, 1030, 25, 58), (2290, 1050, 22, 60)], [(1876, 1300, 22, 50), (1960, 1240, 25, 58), (2050, 1230, 19, 48), (2150, 1180, 25, 60), (2290, 1190, 23, 60)], [(1960, 1240, 24, 50), (1990, 1340, 19, 44), (2090, 1370, 24, 56), (2200, 1320, 21, 50), (2300, 1350, 24, 60)],
    [(1880, 1560, 25, 60), (1970, 1500, 21, 50), (2060, 1520, 25, 60), (2170, 1470, 20, 50), (2290, 1500, 25, 60)], [(1860, 1700, 20, 50), (1950, 1690, 24, 56), (2050, 1680, 20, 48), (2140, 1640, 25, 60), (2290, 1660, 22, 60)], [(1900, 1900, 25, 80), (2010, 1840, 22, 56), (2110, 1850, 25, 64), (2220, 1800, 21, 54), (2300, 1830, 24, 60)], [(1880, 2060, 20, 54), (2040, 2020, 25, 64), (2240, 1990, 23, 64)],
    [(1480, 1560, 12, 28), (1530, 1480, 23, 42), (1600, 1430, 20, 42), (1682, 1450, 16, 34), (1764, 1436, 19, 40), (1842, 1420, 22, 46)], [(1530, 1480, 22, 42), (1562, 1580, 21, 40), (1540, 1680, 18, 36), (1570, 1800, 22, 46), (1600, 1960, 24, 60)],
    [(1700, 1636, 14, 30), (1770, 1650, 21, 42), (1850, 1664, 22, 46)],
    [(1000, 1282, 12, 28), (1050, 1232, 22, 42), (1120, 1220, 17, 36), (1180, 1190, 24, 42), (1212, 1132, 12, 28)], [(1240, 1622, 13, 30), (1270, 1532, 23, 40), (1300, 1450, 19, 36), (1322, 1370, 12, 28)],
    [(420, 1302, 12, 26), (490, 1270, 20, 36), (560, 1262, 14, 30)], [(690, 1230, 12, 26), (716, 1292, 14, 26)], [(450, 1592, 14, 30), (520, 1552, 22, 40), (600, 1540, 17, 34), (662, 1582, 20, 36)],
    [(130, 902, 12, 24), (170, 842, 18, 32), (240, 816, 15, 28), (302, 790, 11, 24)], [(390, 1084, 12, 28), (450, 1050, 21, 38), (492, 1000, 15, 30)], [(390, 790, 11, 24), (442, 776, 14, 28)], [(572, 780, 12, 28), (620, 734, 21, 42), (662, 690, 13, 28)],
]
# Water that never freezes and never falls dry: x, z, half the width, depth.
LANES = {
    "Kettle Fjord": [(60, -330, 66, 7), (110, -60, 52, 7), (134, 60, 42, 7), (186, 150, 36, 7), (236, 240, 31, 5.5), (298, 324, 30, 4)],
    "North Sound": [(1330, -330, 80, 7), (1250, -80, 66, 7), (1180, 60, 54, 7), (1118, 170, 47, 7), (1086, 290, 42, 6.5), (1062, 390, 36, 6), (1046, 446, 22, 4.5)],
    "Gull Harbour": [(1110, 180, 34, 6), (1010, 176, 31, 5), (895, 210, 30, 4)],
    "Three Sisters Harbour": [(1078, 320, 34, 6), (1150, 372, 31, 5), (1225, 388, 30, 4)],
    "Troll Fjord": [(1540, -330, 70, 7), (1584, -100, 60, 7), (1540, 40, 50, 7), (1566, 150, 42, 7), (1524, 260, 38, 7), (1556, 360, 34, 6.5), (1592, 460, 31, 5.5), (1624, 565, 30, 4)],
    "Troll Fjord, eastern arm": [(1550, 190, 30, 6), (1640, 246, 34, 6), (1730, 226, 30, 5), (1840, 268, 28, 5), (1930, 300, 20, 4)],
    "Whale Sound": [(-330, 1300, 80, 7), (-60, 1276, 66, 7), (80, 1244, 52, 7), (180, 1190, 44, 7), (300, 1196, 42, 6.5), (400, 1164, 38, 6), (480, 1174, 28, 5), (530, 1150, 20, 4)],
    "Whale Harbour": [(196, 1190, 34, 6), (178, 1120, 31, 5), (204, 1053, 30, 4)],
    "Birch Fjord": [(-330, 1650, 70, 7), (-30, 1604, 56, 7), (120, 1550, 44, 7), (226, 1480, 38, 6), (340, 1428, 32, 5), (448, 1386, 30, 4)],
    "Copper Fjord": [(1290, 2090, 76, 7), (1340, 1900, 62, 7), (1326, 1780, 52, 7), (1376, 1670, 44, 7), (1350, 1580, 40, 7), (1402, 1490, 36, 6.5), (1448, 1400, 33, 5.5), (1506, 1323, 30, 4)],
    "Cod Harbour": [(960, 1830, 44, 7), (984, 1710, 38, 6), (1026, 1644, 32, 5), (1062, 1586, 30, 4)],
    "Long Fjord": [(1066, 964, 24, 4.5), (1120, 1002, 32, 6), (1210, 988, 36, 7), (1300, 1032, 40, 7), (1400, 1010, 38, 7), (1490, 958, 34, 7), (1570, 966, 28, 6), (1614, 944, 18, 4)],
    "Long Fjord, southern arm": [(1300, 1032, 30, 6), (1330, 1100, 26, 5.5), (1306, 1170, 18, 4)],
}
# Inside of this line the sounds freeze, as long as they are no lane.
FROZEN = [(130, 690), (190, 660), (330, 560), (480, 400), (560, 260), (610, 150), (700, 150), (720, 300), (700, 560), (850, 480), (930, 440), (1010, 462), (1090, 500), (1150, 560), (1250, 900), (1150, 1080), (1020, 1120), (970, 1250), (1000, 1400), (950, 1560), (890, 1640), (770, 1650), (700, 1540), (690, 1380), (650, 1220), (540, 1190), (480, 1060), (420, 800), (300, 800), (170, 820), (124, 770)]
# Gravel that falls dry: x, z, half the width.
BARS = [[(958, 930, 20), (984, 980, 17), (972, 1040, 20), (1010, 1106, 22)], [(1040, 810, 14), (1090, 770, 20), (1140, 760, 22)], [(760, 690, 16), (800, 700, 26), (840, 670, 14)], [(740, 830, 22), (786, 838, 28), (810, 872, 18)], [(690, 1000, 16), (740, 1030, 30), (756, 1090, 16)], [(850, 1050, 14), (880, 1100, 22), (860, 1160, 14)],
        [(210, 730, 14), (290, 700, 22), (400, 680, 16)], [(610, 400, 12), (606, 470, 20), (590, 560, 14)], [(740, 1290, 14), (790, 1330, 26), (850, 1330, 18), (930, 1360, 16)], [(790, 1480, 16), (830, 1540, 24), (900, 1550, 12)], [(880, 610, 18), (940, 640, 26), (1000, 626, 16)], [(1046, 536, 14), (1090, 552, 18)], [(930, 470, 14), (980, 500, 16)], [(640, 260, 14), (634, 310, 20), (620, 360, 14)], [(560, 890, 16), (620, 930, 24), (640, 980, 14)], [(480, 1100, 14), (560, 1100, 20), (620, 1130, 16)], [(500, 620, 20), (470, 680, 14)]]
# Low ground that the Flood covers, where rivers bring gravel into the heads of the fjords: x, z, half the width. The second is the isthmus of the south:
# tanks cross it at Ebb, and at Flood ships sail over it from one fjord into the other.
FANS = [[(1138, 508, 18), (1160, 456, 25)], [(1120, 604, 22), (1146, 652, 20)], [(1462, 1296, 18), (1404, 1262, 24), (1344, 1222, 22), (1312, 1194, 16)], [(1576, 902, 14), (1640, 884, 24), (1700, 872, 22)], [(1600, 1014, 16), (1650, 1000, 24), (1702, 990, 22)], [(1650, 884, 20), (1652, 930, 18), (1652, 990, 20)]]
STARTS = [
    dict(name="Kettle Island", land=(350, 420), harbour=(298, 324), sea=(110, 220), front=(385, 460), channel=[(236, 240), (186, 150), (134, 60)], shape=[(268, 402), (300, 372), (352, 340), (396, 344), (430, 376), (446, 430), (420, 472), (356, 498), (300, 486), (264, 446)],
         ramps=[[(395, 450), (450, 480), (505, 503)], [(345, 480), (345, 540), (365, 600)]]),
    dict(name="Gull Island", land=(818, 274), harbour=(895, 210), sea=(770, 48), front=(800, 320), channel=[(1010, 176), (1110, 180)], shape=[(724, 250), (752, 214), (806, 196), (850, 212), (872, 262), (862, 312), (818, 346), (760, 350), (724, 310)],
         ramps=[[(755, 315), (735, 380), (729, 450)], [(850, 290), (910, 310), (965, 325)]]),
    dict(name="Three Sisters", land=(1320, 356), harbour=(1225, 388), sea=(1064, 398), front=(1350, 400), channel=[(1150, 372), (1078, 320)], shape=[(1256, 330), (1290, 280), (1350, 258), (1400, 280), (1424, 334), (1410, 392), (1362, 430), (1300, 440), (1262, 410), (1268, 370)],
         ramps=[[(1370, 395), (1405, 440), (1435, 490)], [(1300, 405), (1270, 455), (1220, 492)]]),
    dict(name="Troll Fjord", land=(1690, 660), harbour=(1624, 565), sea=(1562, 170), front=(1636, 690), channel=[(1592, 460), (1556, 360), (1524, 260)], shape=[(1606, 640), (1630, 606), (1684, 580), (1740, 590), (1776, 630), (1782, 690), (1746, 738), (1690, 752), (1630, 740), (1600, 694)],
         ramps=[[(1640, 675), (1585, 690), (1530, 703)], [(1695, 715), (1702, 775), (1718, 832)]]),
    dict(name="Copper Fjord", land=(1590, 1240), harbour=(1506, 1323), sea=(1366, 1650), front=(1556, 1264), channel=[(1448, 1400), (1402, 1490), (1350, 1580)], shape=[(1510, 1246), (1534, 1206), (1590, 1170), (1650, 1164), (1696, 1200), (1702, 1262), (1664, 1310), (1600, 1326), (1546, 1300), (1520, 1276)],
         ramps=[[(1540, 1225), (1490, 1214), (1440, 1218)], [(1640, 1190), (1655, 1130), (1664, 1060)]]),
    dict(name="Cod Harbour", land=(1120, 1490), harbour=(1062, 1586), sea=(700, 1730), front=(1090, 1450), channel=[(1026, 1644), (984, 1710)], shape=[(1040, 1462), (1070, 1414), (1130, 1396), (1190, 1420), (1216, 1470), (1200, 1524), (1150, 1562), (1086, 1550), (1046, 1512)],
         ramps=[[(1150, 1440), (1190, 1400), (1232, 1362)], [(1060, 1460), (1010, 1425), (965, 1385)]]),
    dict(name="Birch Island", land=(564, 1390), harbour=(448, 1386), sea=(166, 1486), front=(610, 1390), channel=[(340, 1428), (226, 1480), (120, 1550)], shape=[(486, 1350), (530, 1318), (590, 1312), (640, 1340), (662, 1396), (640, 1448), (580, 1474), (520, 1462), (484, 1420)],
         ramps=[[(620, 1405), (680, 1420), (736, 1431)], [(610, 1350), (635, 1300), (640, 1240)]]),
    dict(name="Whaleback Island", land=(262, 952), harbour=(204, 1053), sea=(36, 880), front=(300, 930), channel=[(178, 1120), (196, 1190)], shape=[(170, 910), (212, 872), (280, 866), (328, 896), (344, 950), (322, 1004), (268, 1026), (208, 1010), (170, 970)],
         ramps=[[(310, 920), (370, 880), (430, 860)], [(310, 985), (350, 1030), (352, 1085)]]),
]
ROADS = [
    [(395, 450), (450, 480), (505, 503), (548, 470), (584, 424)], [(345, 480), (345, 540), (365, 600), (346, 636)], [(755, 315), (735, 380), (729, 450), (738, 530), (716, 606)], [(850, 290), (910, 310), (965, 322)],
    [(1370, 395), (1405, 440), (1435, 490), (1424, 560), (1400, 640), (1330, 712), (1236, 742), (1150, 762)], [(1300, 405), (1270, 455), (1220, 492), (1160, 540), (1124, 576)], [(1640, 675), (1585, 690), (1530, 703), (1400, 690), (1330, 712)],
    [(1695, 715), (1702, 775), (1718, 832), (1770, 860), (1800, 890), (1796, 970), (1752, 1032), (1664, 1064), (1655, 1130), (1640, 1190)], [(1540, 1225), (1476, 1222), (1415, 1245), (1350, 1302), (1270, 1330), (1232, 1362), (1190, 1400), (1150, 1440)],
    [(1060, 1460), (1010, 1425), (965, 1385), (932, 1362)], [(965, 1385), (956, 1316), (956, 1220), (1010, 1124)], [(620, 1405), (680, 1420), (742, 1424)], [(610, 1350), (635, 1300), (640, 1240), (624, 1196)], [(310, 920), (370, 880), (430, 860), (474, 838)], [(310, 985), (350, 1030), (354, 1100)], [(370, 880), (352, 830), (346, 776)],
    [(1424, 560), (1470, 596), (1560, 640), (1600, 684)], [(1664, 1064), (1560, 1050), (1450, 1056), (1396, 1100), (1390, 1200), (1415, 1245)], [(1680, 1740), (1700, 1900), (1760, 2100)], [(1140, 1550), (1180, 1610), (1210, 1640)],
    [(1722, 838), (1796, 812), (1950, 800), (2150, 780), (2300, 760)], [(1700, 330), (1800, 330), (1960, 320), (2300, 340)], [(1390, 280), (1420, 240), (1500, 226)],
]
# Small places on the shore: x, z, how many huts, how far they spread.
HAMLETS = [(218, 340, 6, 34), (556, 440, 7, 40), (935, 250, 6, 34), (700, 588, 5, 34), (1200, 330, 7, 34), (1150, 480, 5, 30), (1596, 600, 5, 30), (1700, 270, 7, 44), (1470, 1300, 6, 40), (1220, 1642, 8, 46), (1020, 1590, 5, 34), (438, 1444, 6, 36), (640, 1604, 6, 40), (156, 1080, 6, 40), (380, 1108, 5, 34), (474, 800, 6, 36),
           (1010, 1140, 5, 36), (1240, 880, 5, 34), (1420, 1080, 6, 34), (1660, 960, 4, 26), (640, 60, 4, 26), (240, 1690, 4, 30), (10, 160, 3, 24), (-150, 480, 6, 40), (500, 1900, 7, 50), (1500, 1900, 6, 50), (1800, -60, 7, 60)]
FARMS = [(470, 440, 50), (1000, 270, 40), (1330, 690, 56), (1500, 660, 50), (1766, 1310, 44), (1000, 1180, 40), (1240, 1290, 50), (660, 1450, 46), (420, 900, 44), (1840, 320, 46), (1740, 860, 40), (2000, 310, 80), (2060, 800, 80), (1640, 2000, 70)]
LIGHTS = [(4, 190), (690, 34), (1030, 106), (1214, 150), (196, 1716), (836, 1716), (1392, 1712), (-206, 540)]
FORTS = [
    dict(name="Sound Fortress", style="north", great=True, floor=8.0, corners=[(872, 872), (886, 800), (946, 772), (1014, 806), (1020, 872), (958, 914)], gates=[(5, 0.5), (2, 0.5), (4, 0.5)], breaches=[(0, 0.5)], keep=None, inside=None, skirt=22, seed=3, free=[(980, 850, 13)]),
    dict(name="Frozen Sound Fort", style="north", great=False, floor=5.0, corners=[(286, 728), (280, 680), (326, 668), (340, 718)], gates=[(1, 0.5)], breaches=[(3, 0.5)], skirt=14),
    dict(name="Narrows Fort", style="north", great=False, floor=5.5, corners=[(980, 560), (976, 512), (1026, 506), (1032, 556)], gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=14),
    dict(name="Pass Fort", style="north", great=False, floor=6.0, corners=[(1678, 960), (1672, 908), (1722, 902), (1730, 954)], gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=14),
    dict(name="Kelp Fort", style="north", great=False, floor=5.5, corners=[(822, 1366), (818, 1314), (868, 1310), (874, 1362)], gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=14),
]
MOATS = [(1690, 902, 20), (1698, 960, 20)]        # beside the Pass Fort the sea comes up to the walls, so nobody walks around it at Flood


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
    broad = ridges(c.x, c.z, 150, SEED + 36, octaves=3, stretch=1.4, turn=FABRIC)
    spur = noise(c.x, c.z, 46, SEED + 31, 3)
    for line in CRESTS:
        cv = curve(line, 6)
        far, at, _ = near_line(bx, bz, cv)
        high, half = along(cv, at, 2), along(cv, at, 3) * (1 + 0.30 * spur)
        q = np.clip(1 - far / half, 0, 1)
        top = np.maximum(top, high * (0.40 * step(0, 0.24, q) + 0.66 * q ** 1.15) * np.clip(0.62 + 0.48 * grain ** 1.5, 0.5, 1.1) * mix(1.0, 0.42 + 0.72 * broad ** 1.3, step(54, 90, half)))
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
    gully = ridges(x, z, 26, SEED + 34, octaves=3, stretch=2.0, turn=FABRIC + 74)
    height = height + crag * (2.8 * (gully - 0.62) + 1.1 * noise(x, z, 24, SEED + 35, 3, stretch=2.4, turn=FABRIC) + 0.45 * small)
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

    fan = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 170, (60, 9), (22, 6), (9, 2))
    for line in FANS:
        cv = curve(line)
        far, at, _ = near_line(bx, bz, cv)
        fan = np.maximum(fan, along(cv, at, 2) - far)
    height = mix(height, 0.80 + 0.15 * large + 0.20 * middle + 0.08 * small, step(-13, 2, fan) * step(-2, -9, lane))

    # ---- Bases and forts ----
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    # ---- Small things on the low land: roads, hills of bare rock, ponds, woods and fields ----
    bx, bz = bend(w, SEED + 200, (70, 9), (24, 2.5), (9, 0.7))
    road = np.full(w.shape, 999, np.float32)
    for line in ROADS:
        road = np.minimum(road, near_line(bx, bz, curve(line))[0])
    keep = np.full(w.shape, 999, np.float32)
    for f in FORTS:
        keep = np.minimum(keep, -area(x, z, f["corners"], soft=False))
    clear = step(16, 30, coast) * step(-8, -16, fan) * step(-9, -18, r["base"]) * step(0.3, 0.02, r["ramp"]) * step(9, 17, road) * step(14, 26, keep) * step(-6, -14, lane) * step(-3, -9, river)
    ponds = []
    dice = np.random.default_rng(SEED + 201)
    deep = nd.distance_transform_edt((clear > 0.9) & (rock < -4)) * land.GRID
    for px, pz in zip(dice.uniform(-300, WIDE + 300, 6000), dice.uniform(-300, HIGH + 300, 6000)):
        if len(ponds) < 34 and pick(deep, px, pz) > 17 and all(math.hypot(px - q[0], pz - q[1]) > 105 for q in ponds):
            ponds.append((px, pz, dice.uniform(14, 34), dice.uniform(7, 14)))
    pond = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 202, (40, 9), (15, 4), (6, 1.4))
    ca, sa = math.cos(math.radians(FABRIC)), math.sin(math.radians(FABRIC))
    for px, pz, long_, wide_ in ponds:
        u, v = (bx - px) * ca + (bz - pz) * sa, (bz - pz) * ca - (bx - px) * sa
        pond = np.maximum(pond, wide_ * (1 - np.hypot(u / long_, v / wide_)))
    pond = np.where(clear > 0.5, pond, np.minimum(pond, -1))
    knob = noise(x, z, 44, SEED + 203, 4, stretch=2.1, turn=FABRIC)
    hill = step(0.26, 0.62, knob + 0.15 * large) * clear * step(-1, -9, pond) * step(8, -6, rock)
    height = height + hill * (2.6 + 1.6 * large + 0.8 * middle + 0.35 * small)
    shelf = nd.maximum_filter(np.where(pond > -1, blur(height, 9), 0), int(26 / land.GRID))        # each pond has one level
    height = np.where(pond > -6, mix(height, blur(np.where(shelf > 0, shelf, height), 3) - 0.35, step(-6, 0, pond)), height)
    r.update(hill=hill, pond=pond, ponds=ponds)
    even = blur(height, 8)
    on = step(6, 3.4, road) * (coast > 3) * step(-2, -8, lane)
    height = mix(height, even, on * (1 - r["ramp"]) * (1 - r["top"]))
    grove = noise(x, z, 78, SEED + 204, 3) + 0.25 * noise(x, z, 20, SEED + 205, 2) + 0.22 * step(-55, -14, rock)
    r["forest"] = (step(0.26, 0.36, grove) * clear * (hill < 0.35) * (pond < -5) * (rock < 1) * (coast > 26)).astype(np.float32)
    farm = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (50, 12), (18, 4))
    for px, pz, reach in FARMS:
        farm = np.maximum(farm, reach - np.hypot((bx - px) * 0.85, (bz - pz) * 1.2))
    border, who = parcels(bx, bz, 27, SEED + 207)
    farm = np.where((clear > 0.6) & (pond < -5) & (rock < -3) & (hill < 0.2) & (coast > 22), farm, -99)
    r["forest"] *= farm < -6
    r.update(farm=farm, border=border, who=who, road=road, on_road=on, clear=clear)

    built, way, level, court, r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        built, way, level, court = np.maximum(built, out["built"]), np.maximum(way, out["way"]), np.maximum(level, out["level"]), court | out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    r.update(built=built, way=way, level=level, court=court)
    for mx, mz, reach in MOATS:
        k = np.hypot(x - mx, z - mz) < reach
        height[k & (built == 0) & ~court & (way < 0.05)] = np.minimum(height, 0.9 + 0.2 * small)[k & (built == 0) & ~court & (way < 0.05)]
    ice = step(0.0, -0.4, height) * step(-1, -8, lane) * step(-2, -10, outer) * (1 - step(0.02, 0.3, home["basin"]))
    r.update(height=np.minimum(height, 25.8).astype(np.float32), ice=ice.astype(np.float32), coast=coast, rock=rock, bar=bar, skerry=skerry, outer=outer, large=large, middle=middle, small=small)
    return w, r


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 120, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    some = lambda size, seed, low, high, **k: step(low, high, noise(x, z, size, SEED + seed, 4, **k))
    lean = slope(blur(h, 1.0))
    hollow = blur(h, 7) - h                                         # above 0 in gullies, below 0 on crests
    # The bed of the sea: dark weed on stones, and here and there white sand of broken shells.
    pic = lerp(c3("3f423d") * np.ones((*h.shape, 1), np.float32), c3("7d776d"), step(-0.8, 1.2, h + 0.3 * middle + 0.2 * fine))
    shell = some(120, 130, 0.12, 0.40) * step(-0.4, 0.3, middle + 0.5) * step(2.6, 1.6, h)
    pic = lerp(pic, c3("b9ae98"), 0.8 * shell * step(0.6, 0.3, lean))
    pic = lerp(pic, c3("a39a8a"), 0.5 * some(7, 131, 0.0, 0.5) * step(0.3, 1.2, h))
    pic = lerp(pic, c3("4c4027"), 0.80 * some(13, 121, -0.15, 0.45) * step(-1.6, 0.0, h) * step(1.75, 1.0, h) * (1 - 0.6 * shell))        # wrack
    pic = lerp(pic, c3("2f2d22"), 0.55 * step(0.30, 0.05, np.abs(h - 1.75 - 0.25 * small)) * some(9, 132, -0.3, 0.3))          # the line of the last Flood
    # Heath, last year's grass, juniper, and bogs where water stands.
    g = lerp(c3("6d6242") * np.ones_like(pic), c3("847a58"), 0.5 + 0.8 * noise(x, z, 60, SEED + 122, 3))
    g = lerp(g, c3("5a4632"), 0.85 * some(33, 123, 0.0, 0.45))
    g = lerp(g, c3("4e5637"), 0.75 * some(44, 124, 0.10, 0.5))
    g = lerp(g, c3("9a8d63"), 0.5 * some(9, 125, 0.1, 0.6))
    wet = np.maximum(step(-16, -2, r["river"]), step(-14, -2, r["pond"])) * some(16, 133, -0.4, 0.3)
    g = lerp(g, c3("453a26"), 0.7 * wet)
    cover = step(1.8, 2.7, h + 0.45 * small + 0.25 * fine)
    pic = lerp(pic, g, cover)
    # Fields around the farms, with walls of stones between them.
    field = step(-1, 3, r["farm"])
    f = lerp(c3("88835c") * np.ones_like(pic), c3("667046"), step(0.35, 0.4, r["who"]))
    f = lerp(f, c3("5e4a37"), step(0.74, 0.76, r["who"]))
    f = f * (1 + 0.10 * np.sin((x * np.cos(r["who"] * 9) + z * np.sin(r["who"] * 9)) * 1.7) * step(0.70, 0.74, r["who"]))[..., None]
    pic = lerp(pic, f, 0.9 * field)
    pic = lerp(pic, c3("8c877d"), 0.75 * field * step(1.3, 0.6, r["border"]))
    pic = lerp(pic, c3("3d3a28"), 0.75 * r["forest"])
    # Rock: grey and rose gneiss in bands, dark with lichen, white streaks of quartz.
    bare = np.maximum(step(0.42, 0.80, lean + 0.15 * fine + 0.12 * small), 0.95 * step(0.3, 0.7, r["skerry"]))
    bare = np.maximum(bare, step(0.35, 0.8, r["hill"]) * some(11, 134, -0.35, 0.15))
    bare = np.maximum(bare, step(2, 9, r["rock"]) * step(-0.1, 0.6, -hollow + 0.5 * small))
    bare = bare * step(0.9, 1.7, h) * (1 - 0.8 * r["top"] * step(0.7, 0.4, lean)) * (1 - step(0.2, 0.6, r["ramp"]))
    s = lerp(c3("68656a") * np.ones_like(pic), c3("8b7c74"), 0.5 + 0.9 * noise(x, z, 24, SEED + 126, 3, stretch=3.4, turn=FABRIC))
    s = lerp(s, c3("43433f"), 0.65 * some(8, 127, 0.05, 0.55))
    s = lerp(s, c3("a9a298"), 0.45 * some(12, 135, 0.35, 0.6, stretch=5, turn=FABRIC))
    pic = lerp(pic, s, bare)
    pic = lerp(pic, c3("77716a"), 0.6 * step(-22, -2, r["rock"]) * step(4, 0, r["rock"]) * some(12, 136, -0.1, 0.4) * cover * (1 - r["top"]))      # rubble at the foot of the cliffs
    # Snow: thick on the heights, in gullies and in the shade, in drifts behind every hill, and gone where the wind and the sun are.
    dz, dx = np.gradient(blur(h, 3), land.GRID)
    shade = np.clip((dx + dz) * -1.4, -0.7, 0.9)
    much = np.minimum((h - 4.2) / 11, 0.72) + (0.36 - 0.14 * step(0, 8, r["rock"])) * noise(x, z, 70, SEED + 128, 4) + 0.22 * large + 0.55 * shade + 0.42 * np.clip(hollow, -1.0, 1.2) + 0.14 * small + 0.08 * fine - 0.55 * step(0.7, 1.3, lean) - 0.55 * step(0.1, 0.7, blur(h, 3.2) * -1 + h + 0.25 * fine) * step(1, 6, r["rock"]) * some(18, 144, -0.6, 0.2, stretch=1.8, turn=FABRIC + 74) - 0.30 * r["forest"]
    snow = step(0.34, 0.62, much) * step(2.6, 3.8, h + 0.3 * small) * (1 - 0.9 * step(-3, 5, r["base"])) * (1 - 0.7 * field)
    ripple = noise(x, z, 14, SEED + 129, 3, stretch=3, turn=20)
    white = lerp(c3("90a5bb") * np.ones_like(pic), c3("cbd4da"), 0.62 + 0.55 * ripple - 0.5 * np.clip(hollow, -0.6, 0.6))
    pic = lerp(pic, white, 0.95 * snow)
    lake = step(-0.6, 0.8, r["pond"])
    pic = lerp(pic, lerp(c3("6f8c9c") * np.ones_like(pic), c3("c0ced6"), some(13, 137, -0.2, 0.4, stretch=3, turn=20)), 0.93 * lake)
    # The ground of the bases is trodden: earth, gravel and rests of snow.
    yard = step(-1, 11, r["base"] + 9 * noise(x, z, 30, SEED + 142, 3)) * step(5.6, 6.4, h) * (1 - step(6, 9, r["rock"]))
    t = lerp(c3("736a58") * np.ones_like(pic), c3("8d8574"), some(24, 138, -0.3, 0.3))
    t = lerp(t, c3("a9b0b3"), 0.75 * some(20, 139, 0.12, 0.42) * step(-0.4, 0.4, small + 0.3))
    t = lerp(t, c3("5b5139"), 0.6 * some(15, 140, 0.1, 0.4))
    pic = lerp(pic, t, (0.50 + 0.38 * some(38, 143, -0.4, 0.2)) * yard)
    stone = np.maximum(step(0.55, 0.9, r["level"]), 0)
    pic = lerp(pic, lerp(c3("6e6a63") * np.ones_like(pic), c3("8b867c"), some(10, 141, -0.4, 0.4)), 0.85 * stone * step(0.9, 0.5, lean))
    # Roads of gravel with two ruts and grass between them, white banks where the snow was cleared.
    lying = step(0.6, 1.2, h) * step(-1, -5, r["lane"])
    pic = lerp(pic, c3("b4bfc6"), 0.6 * step(4.2, 5.0, r["road"]) * step(7.6, 5.8, r["road"]) * snow * lying)
    way = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * lying, r["way"] * step(0.6, 1.2, h))
    pic = lerp(pic, c3("867d6e"), 0.9 * way)
    pic = lerp(pic, c3("5d5546"), 0.6 * way * step(0.8, 0.2, np.abs(r["road"] - 1.6)))
    pic = lerp(pic, c3("7d7564"), 0.50 * step(0.45, 1.0, r["ramp"] + 0.35 * middle + 0.2 * small) * step(0.01, 0.06, r["fall"]) * step(1.0, 0.7, r["fall"]))
    pic *= (1 + 0.06 * middle + 0.05 * fine)[..., None]
    r["more"] = dict(rock=bare, cover=cover, snow=snow, way=way, yard=yard, lake=lake, field=field)
    return np.clip(pic, 0, 0.92).astype(np.float32), r["more"]


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, more = cells(r["height"], w), r["more"]
    is_ = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    kind = np.full(h.shape, KINDS.index("gravel"), np.uint8)
    is_("mud", (h < 0.9) & (noise(w.x, w.z, 60, SEED + 150, 2)[BEYOND // land.GRID:-(BEYOND // land.GRID), BEYOND // land.GRID:-(BEYOND // land.GRID)][::2 // land.GRID, ::2 // land.GRID] > 0.15))
    is_("grass", h > 2.3)
    is_("snow", (share(more["snow"]) > 0.6) & (h > 2.3))
    is_("field", share(more["field"]) > 0.5)
    is_("rock", (share(more["rock"]) > 0.55) & (h > 1))
    is_("rock", share(r["rock"]) > 2)
    is_("packed", (share(more["yard"]) > 0.5) | (share(more["lake"]) > 0.5) | (share(r["court"]) > 0.5))
    is_("forest", share(r["forest"]) > 0.5)
    is_("road", (share(more["way"]) > 0.45) | (share(r["ramp"]) > 0.5) & (share(r["fall"]) > 0.05) & (share(r["fall"]) < 0.97))
    is_("ice", share(r["ice"]) > 0.5)
    for code, name in ((1, "wall"), (2, "block"), (3, "house")):
        is_(name, cells(r["built"], w, np.max) == code)
    for name, px, pz, size, turn, _ in houses(w, r):
        wide, deep = SIZE[name]
        if min(px, pz) > 6 and px < WIDE - 6 and pz < HIGH - 6 and name != "pier":
            row, column = int(pz // 2), int(px // 2)
            kind[row - 2:row + 2, column - 2:column + 2] = KINDS.index("house" if name == "fishing-hut" else "block")
    return h, kind


SIZE = {"fishing-hut": (8, 8), "farmhouse": (16, 8), "lighthouse": (8, 8), "pier": (18, 4)}


def houses(w, r):
    """Huts of the fishermen look at the sea, farmhouses at their fields. They stand on even metres, because a cell of the rules has 2."""
    if "houses" in r:
        return r["houses"]
    dice, out, h = np.random.default_rng(SEED + 300), [], r["height"]
    lean, soft = slope(blur(h, 2)), blur(h, 6)
    dz, dx = np.gradient(soft, land.GRID)
    free = lambda px, pz: pick(r["road"], px, pz) > 7 and pick(r["base"], px, pz) < -9 and pick(r["ramp"], px, pz) < 0.02 and pick(r["level"], px, pz) < 0.02 and pick(r["pond"], px, pz) < -6 and pick(r["forest"], px, pz) < 0.1
    for hx, hz, count, spread in HAMLETS:
        got = 0
        for _ in range(900):
            if got == count:
                break
            px, pz = (2 * round((v + dice.normal(0, spread * 0.7)) / 2) for v in (hx, hz))
            if 3.05 < pick(h, px, pz) < 5.6 and pick(lean, px, pz) < 0.24 and pick(r["coast"], px, pz) < 46 and free(px, pz) and all(math.hypot(px - q[1], pz - q[2]) > 11 for q in out):
                turn = math.atan2(-pick(dx, px, pz), -pick(dz, px, pz)) + dice.choice([0, 0, math.pi / 2]) + dice.uniform(-0.15, 0.15)
                out.append(("fishing-hut", float(px), float(pz), dice.uniform(0.95, 1.2), turn, 0.15))
                got += 1
    for hx, hz, reach in FARMS:
        for _ in range(300):
            px, pz = (2 * round((v + dice.normal(0, reach * 0.5)) / 2) for v in (hx, hz))
            if pick(r["farm"], px, pz) > 0 and pick(lean, px, pz) < 0.12 and pick(r["border"], px, pz) > 5 and free(px, pz):
                out.append(("farmhouse", float(px), float(pz), 0.8, dice.uniform(0, 6.28), 0.15))
                break
    for hx, hz in LIGHTS:
        row, column = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID)
        k = 34 // land.GRID
        part = h[row - k:row + k, column - k:column + k]
        a, b = np.unravel_index(np.argmax(np.where(slope(part) < 0.4, part, 0)), part.shape)
        out.append(("lighthouse", 2.0 * round((column - k + b) * land.GRID / 2) - BEYOND, 2.0 * round((row - k + a) * land.GRID / 2) - BEYOND, 1.3, 0.4, 0.3))
    r["houses"] = out
    return out


# Vents that belong to nobody: name, the two starts between them (the way there is equally long) or a place, kind of ground.
BETWEEN = [("Narrow Sound Vent", 0, 1, "flats"), ("Cape Vent", 1, 2, "flats"), ("Valley Vent", 2, 3, "field"), ("Pass Vent", 3, 4, "field"), ("Isthmus Vent", 4, 5, "flats"), ("Kelp Vent", 5, 6, "flats"), ("Birch Sound Vent", 6, 7, "flats"), ("Frozen Sound Vent", 7, 0, "flats")]
MIDDLE = [("Long Fjord Vent", (1300, 1030), "sea"), ("Fortress Bar Vent", (980, 1010), "flats"), ("Ice Road Vent", (800, 700), "flats"), ("Fortress Vent", (950, 850), "court")]


def plan(w, r, h, kind):
    """Finds the places. All starts get the same seconds to their things: one number for all, and near it the best place that each has."""
    import check_big
    out = {"title": "Northern Fjords", "about": "A sea map: islands and long fjords of the far north at the end of winter. At Ebb the sounds between the islands freeze and carry tanks up to the great fortress in the middle; at Flood ships sail there. The fjords never freeze.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["Sea ice", "At Ebb it carries tanks over deep water. When the sea rises it breaks, and who is on it sinks."], ["Fjords and outer sea", "They never freeze and never fall dry: ships sail here at every tide."], ["Mountains", "Nobody drives over them. Tanks need the passes and the valleys."],
                     ["Heath and snow", "Heath is good ground. Deep snow makes everybody slow."], ["Woods", "Pine and birch in the valleys. Nobody sees far into them, and tanks are slow."], ["Fortresses", "The walls have one gap: the frozen sea leads up to it at Ebb."]]}
    land_ = check_big.Land(h, kind, out)
    tank = [land_.drive(check_big.TANK, 0, s["land"]).reshape(h.shape) for s in STARTS]
    ship = [land_.drive(check_big.SHIP, 2, s["sea"]).reshape(h.shape) for s in STARTS]
    room = lambda fits: nd.distance_transform_edt(np.pad(fits, 1))[1:-1, 1:-1] * 2
    free = land_.park & (land_.tall == 0) & ~nd.binary_dilation(land_.ramp, np.ones((9, 9)))
    never, deep = land_.never[check_big.TANK] & (h > 3), land_.never[check_big.SHIP]
    base, harbour, court = cells(r["base"], w), cells(r["basin"], w), cells(r["court"].astype(np.float32), w) > 0.5
    fort = cells(r["level"], w) > 0.02
    frozen = kind == KINDS.index("ice")
    never_sea = [deep & (harbour < 0.05), free & never & (base < -14) & ~fort, free & (h < 1.6) & ~frozen & ~fort, free & never & (base > 6), free & court]
    fits = {"sea": room(never_sea[0]) > 17, "field": room(never_sea[1]) > 8.5, "flats": room(never_sea[2]) > 8.5, "home": room(never_sea[3]) > 9, "court": room(never_sea[4]) > 11}
    taken = [s[k] for s in STARTS for k in ("land", "harbour", "front")]
    middle = np.mean([s["land"] for s in STARTS], 0)
    apart = lambda gap: np.logical_and.reduce([np.hypot(land_.x - q[0], land_.z - q[1]) > gap for q in taken])
    spot = lambda n: [float(land_.x.flat[n]), float(land_.z.flat[n])]

    def own(ground, wanted, gap, within, lead=0.85, first=0.0):
        """One place for each start, all about equally many seconds away. first: how much a place nearer to the middle of the map is liked."""
        times = ship if ground == "sea" else tank
        cand, best = [], None
        far = fits[ground] & apart(gap)
        for n in range(len(STARTS)):
            at = np.flatnonzero(far & (times[n] < wanted * 2) & (times[n] < np.minimum.reduce([times[m] for m in range(len(STARTS)) if m != n]) * lead))
            x, z = land_.x.flat[at], land_.z.flat[at]
            cand.append((at, times[n].flat[at], first * np.hypot(x - middle[0], z - middle[1]) / 1000 + 0.12 * np.sin(x / 17 + n) * np.cos(z / 13)))
        for t in np.arange(wanted * 0.7, wanted * 1.6, wanted * 0.02):
            places, wrong = [], abs(t - wanted) / wanted
            for n in range(len(STARTS)):
                at, seconds, like = cand[n]
                good = np.abs(seconds - t) < t * within
                if not good.any():
                    break
                places.append(int(at[np.where(good, np.abs(seconds - t) / t + like, 99).argmin()]))
            if len(places) == len(STARTS) and (best is None or wrong < best[0]):
                best = wrong, t, places
        if best is None:
            print(f"no {ground} for all starts near {wanted} s", [np.unique(np.rint(c[1] / 3) * 3).astype(int).tolist() for c in cand])
            return None
        print(f"{ground}: {best[1]:.0f} s for {wanted}")
        got = [spot(p) for p in best[2]]
        taken.extend(got)
        return got

    title = {"home": "Home", "field": "Heath", "flats": "Shore", "sea": "Sea"}
    for ground, wanted, gap, within, choices in (("home", 9, 36, 0.05, 1), ("sea", 16, 50, 0.04, 2), ("field", 26, 44, 0.04, 2), ("flats", 46, 44, 0.045, 2)):
        got = [g for g in (own(ground, wanted * (1 + 0.25 * k), gap, within) for k in range(choices)) if g]
        for n, s in enumerate(STARTS):
            if got:
                out["vents"].append({"name": f"{s['name']} {title[ground]} Vent", "ground": ground, "start": n, "places": [g[n] for g in got]})
    for k, wanted in enumerate((60, 72)):
        got = own("flats", wanted, 30, 0.07, 0.95, 0.25)
        for n in range(len(STARTS)):
            if got:
                out["salvage"].append({"start": n, "places": [got[n]]})
    far = apart(36)
    for name, a, b, ground in BETWEEN:
        late, early = np.maximum(tank[a], tank[b]), np.minimum(tank[a], tank[b])
        others = np.minimum.reduce([tank[m] for m in range(len(STARTS)) if m not in (a, b)])
        with np.errstate(invalid="ignore"):
            good = fits[ground] & apart(40) & (late < early * 1.08) & (others > late)
        if not good.any():
            print("no place for", name)
            continue
        p = spot(int(np.where(good, np.abs(late - 58) , 1e9).argmin()))
        print(name, p, f"{late.flat[land_.cell(p)]:.0f} s")
        taken.append(p)
        out["vents"].append({"name": name, "ground": ground, "start": None, "places": [p]})
    for name, place, ground in MIDDLE:
        good = fits[ground] & apart(36)
        p = spot(int(np.where(good, np.hypot(land_.x - place[0], land_.z - place[1]), 1e9).argmin()))
        taken.append(p)
        out["vents"].append({"name": name, "ground": "field" if ground == "court" else ground, "start": None, "places": [p]})
    for place in ((900, 960), (1060, 760), (780, 880), (960, 640)):
        good = fits["flats"] & apart(28)
        p = spot(int(np.where(good, np.hypot(land_.x - place[0], land_.z - place[1]), 1e9).argmin()))
        taken.append(p)
        out["salvage"].append({"start": None, "places": [p]})
    return out


WEAK = ["A fallen piece of the western wall. At Ebb tanks drive up to it over the ice; at Flood it is a shore for hovercraft.", "The wall fell on the side of the island, where the sound freezes at Ebb.", "The wall towards the sound has a gap: the ice leads up to it at Ebb.", "The wall towards the southern valley has fallen.", "The gap looks at the bar towards Birch Island, dry at Ebb."]


def ice(w, r):
    return r["ice"]


def stuff(w, r, more):
    share = {"gravel": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("mud", step(0.3, -0.5, r["height"]))
    lay("grass", more["cover"])
    lay("soil", np.maximum(0.5 * more["yard"], 0.4 * more["field"]))
    lay("forest", 0.8 * r["forest"])
    lay("rock", more["rock"])
    lay("snow", np.maximum(more["snow"], 0.6 * more["lake"]))
    lay("gravel", 0.85 * more["way"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 301)
    x, z, h = w.x, w.z, r["height"]
    flat = slope(blur(h, 1.5)) < 0.38
    open_ = flat & (r["road"] > 6) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["pond"] < -2)
    all_ = [*r["fort_things"], *houses(w, r)]
    near = np.full(w.shape, 99, np.float32)                         # nothing grows inside a house
    for _, hx, hz, *_ in houses(w, r):
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 12 // land.GRID
        near[row - k:row + k, column - k:column + k] = 0
    open_ &= near > 1
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("pine", np.where(open_, 0.95 * r["forest"], 0), 90000, (0.85, 1.7), 0.15, gap=4.8)
    lone = (r["coast"] > 24) & (h > 3) & (r["rock"] < 6) & open_ & (r["farm"] < -2)
    add("pine", np.where(lone, 0.035 + 0.16 * step(0.1, 0.5, noise(x, z, 60, SEED + 302, 3)), 0), 60000, (0.5, 1.2), 0.15, gap=5)
    add("shrub", np.where(lone & (r["forest"] < 0.2), 0.06 + 0.5 * step(0.05, 0.5, noise(x, z, 34, SEED + 303, 3)), 0), 90000, (0.3, 0.85), 0.05, power=1.4, gap=2.2)
    steep = (slope(blur(h, 1.2)) > 0.5) & (h > 0.6) & (r["ramp"] < 0.02) & (r["base"] < -2) & (r["level"] < 0.02)
    foot = (r["rock"] > -14) & (r["rock"] < 3) & open_
    add("boulder", np.where(steep, 0.16, 0) + np.where(foot, 0.10, 0), 90000, (0.35, 1.1), 0.35, power=2, gap=2.4)
    add("rocks", np.where(steep & (r["rock"] > 1), 0.10, 0) + np.where((r["skerry"] > 0.4) & (h > 0.3), 0.2, 0), 60000, (0.5, 1.2), 0.3, power=1.5, gap=5)
    add("stone", np.where((h > -0.2) & (h < 2.2) & flat, 0.20 * step(-0.1, 0.4, noise(x, z, 11, SEED + 304, 2)), 0) + np.where(foot, 0.25, 0), 90000, (0.2, 0.7), 0.05, power=2.2)
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    # Boats lie at anchor before the huts, and goods beside them.
    for hx, hz, count, spread in HAMLETS:
        got = 0
        for _ in range(400):
            px, pz = hx + dice.normal(0, spread), hz + dice.normal(0, spread)
            if got < max(2, count // 2) and pick(h, px, pz) < -1.5 and pick(r["ice"], px, pz) < 0.1 and pick(r["basin"], px, pz) < 0.05 and all(math.hypot(px - t[1], pz - t[2]) > 14 for t in all_[-6:]):
                put("trawler", px, pz, dice.uniform(0.8, 1.05), dice.uniform(0, 6.28))
                got += 1
    for name, hx, hz, *_ in houses(w, r):
        if name == "fishing-hut" and dice.random() < 0.5:
            put(dice.choice(["crates", "drums"]), hx + dice.uniform(5, 7), hz + dice.uniform(-5, 5), dice.uniform(0.6, 0.9), dice.uniform(0, 6.28), 0.05)
    return all_


# Snow throws light into every shadow. Without that the northern slopes would be black on the card of the map and in the pictures.
direct = big.light
big.light = lambda height, sun=(-0.55, 0.62, -0.56), strong=1.0: 0.30 + 0.72 * direct(height, sun, strong)

if __name__ == "__main__":
    big.main(sys.modules[__name__])
