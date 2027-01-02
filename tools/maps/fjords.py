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
from pack import KINDS

NAME = "fjords"
WIDE, HIGH = 1920, 1760
SEED = 2207
FABRIC = -42        # degrees: the grain of the old rock. Ridges, skerries and clefts all follow it
LOOK = {"sun": [-30, -122], "sun_colour": "ffe4c8", "sun_energy": 1.75, "sky_top": "5f80a4", "sky_horizon": "d3dbe1", "exposure": 0.84, "saturation": 0.97, "snow": 0.25, "water": [0.60, 0.80, 0.98]}
# Start 2 lies between two rivals in a match of four and was ground down. Vents that hardly anybody used lie near the weak starts now.
# docs/maps.md, "Fair starts in matches of four".
FAIRER = {
    "vents": {
        "Fell Vent": ("Headland Vent", (759, 195)),
        "Seal Island Vent": ("Cove Vent", (499, 1449)),
        "Glacier Vent": ("Village Vent", (975, 315)),
        "Valley Vent": (1219, 477),
        "Headland Vent": ("Fell Vent", (817, 353)),
    },
    "moved": [((37, 203), (925, 109))],
    "salvage": [(671, 251), (813, 111), (643, 331), (743, 563), (913, 463), (659, 405), (1439, 1289)],
}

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
    # The crag of the great fortress
    [(828, 896), (842, 818), (878, 770), (932, 738), (1010, 756), (1066, 800), (1076, 862), (1044, 912), (1004, 964), (938, 964), (878, 946)],
    # Islands far out
    [(-14, 130), (30, 96), (52, 150), (24, 214), (-16, 200)], [(-50, 700), (-16, 640), (0, 700), (-26, 772), (-60, 760)], [(596, 36), (690, 20), (720, 60), (640, 82)], [(180, 1660), (260, 1610), (300, 1660), (230, 1730), (170, 1720)], [(780, 1722), (860, 1700), (890, 1740), (820, 1790)],
    [(-210, 420), (-120, 360), (-90, 440), (-150, 560), (-230, 560)], [(-180, 960), (-100, 900), (-60, 980), (-130, 1100)], [(420, 1890), (560, 1840), (640, 1900), (520, 1990)], [(420, -190), (560, -240), (620, -180), (500, -120)], [(-160, -60), (-90, -140), (-40, -90), (-110, 0)],
    # The mainland
    [(1210, 140), (1262, 90), (1350, 112), (1420, 60), (1500, 82), (1570, 40), (1660, 52), (1750, -20), (1900, -90), (2100, -180), (2600, -260), (2600, 2500), (1480, 2500), (1440, 1960), (1452, 1840), (1420, 1760), (1370, 1700), (1300, 1704), (1230, 1660), (1160, 1692), (1090, 1650), (1010, 1652), (950, 1600),
     (962, 1530), (910, 1470), (950, 1390), (928, 1320), (972, 1260), (940, 1190), (1000, 1130), (1070, 1112), (1110, 1060), (1180, 1042), (1190, 970), (1232, 920), (1180, 870), (1202, 800), (1150, 752), (1100, 700), (1122, 622), (1080, 560), (1130, 490), (1108, 430), (1160, 350), (1130, 280), (1170, 210)],
]
# Everything that is far enough from the shore, the roads, the bases and these valleys is mountain, so the water and the valleys cut one massif into pieces
# instead of hills standing about: x, z, half the width of the floor.
VALLEYS = [
    [(370, 880, 22), (352, 830, 20), (346, 770, 22)], [(354, 560, 22), (346, 644, 22)],
    [(1400, 1256, 24), (1300, 1216, 22), (1246, 1140, 22), (1180, 1066, 26), (1110, 1086, 26)], [(960, 318, 24), (992, 380, 22), (968, 450, 20)], [(1716, 836, 30), (1650, 850, 26), (1590, 866, 18)], [(1700, 1262, 30), (1766, 1312, 38), (1860, 1306, 28), (1960, 1262, 22), (2040, 1170, 16), (2050, 1100, 6)],
    [(1700, 330, 26), (1830, 338, 32), (1960, 318, 26), (2080, 350, 24), (2180, 300, 20), (2330, 340, 26)], [(1722, 838, 30), (1800, 816, 32), (1940, 806, 30), (2040, 760, 24), (2150, 790, 26), (2330, 740, 30)], [(2040, 760, 20), (2070, 660, 16), (2030, 560, 8)], [(2150, 790, 22), (2210, 900, 18), (2180, 1010, 10)],
    [(1650, 2100, 60), (1700, 1960, 44), (1770, 1880, 30), (1900, 1850, 24), (2010, 1760, 24), (2060, 1620, 22), (2150, 1530, 20), (2330, 1500, 30)], [(2060, 1620, 18), (1980, 1540, 14), (1950, 1470, 6)], [(1760, 60, 40), (1900, 20, 40), (2060, -40, 40), (2330, -100, 60)], [(2060, -40, 26), (2120, 60, 18), (2180, 130, 8)],
    [(1790, 1560, 20), (1768, 1660, 18), (1790, 1760, 20), (1770, 1880, 22)], [(1470, 1310, 20), (1520, 1370, 20), (1476, 1440, 14)], [(1450, 1056, 20), (1560, 1046, 22), (1660, 1064, 26)], [(1424, 560, 30), (1400, 640, 44), (1500, 696, 40)], [(1790, 890, 26), (1780, 980, 28), (1740, 1050, 26), (1680, 1100, 24)],
    [(1390, 280, 22), (1412, 240, 18), (1500, 226, 14)], [(956, 1320, 26), (950, 1220, 24), (1010, 1130, 28)], [(1270, 1330, 28), (1240, 1290, 26)], [(1150, 1560, 26), (1200, 1640, 30)],
    [(1400, 1640, 22), (1480, 1626, 22), (1570, 1652, 26), (1650, 1610, 32), (1716, 1530, 18)],          # the valley of a glacier, open only to the Copper Fjord: who lands there has a vent for himself
]
# The crests of the mountains, along the grain of the rock: x, z, height, half the width. Between them stay passes and the level floors of the valleys.
CRESTS = [
    [(140, 640, 10, 24), (165, 560, 17, 36), (175, 470, 22, 42), (182, 380, 18, 34), (190, 312, 11, 24)], [(396, 216, 12, 28), (460, 236, 20, 38), (502, 290, 23, 40), (524, 352, 15, 30)], [(222, 632, 9, 22), (270, 602, 14, 30), (302, 566, 10, 22)],
    [(1012, 112, 9, 22), (955, 116, 17, 32), (890, 128, 12, 26)], [(944, 376, 12, 28), (890, 410, 20, 38), (832, 470, 23, 42), (780, 522, 14, 30)], [(690, 420, 10, 24), (676, 500, 16, 32), (690, 562, 10, 24)],
    [(1230, 172, 12, 28), (1300, 150, 20, 40), (1380, 152, 23, 42), (1452, 172, 16, 32)], [(1150, 664, 12, 28), (1198, 606, 23, 44), (1250, 572, 16, 34), (1300, 548, 24, 42), (1350, 520, 14, 30)], [(1480, 330, 14, 28), (1502, 400, 22, 38), (1532, 480, 23, 38), (1552, 556, 15, 30)],
    [(1640, 130, 12, 28), (1720, 112, 20, 42), (1820, 92, 24, 50), (1930, 60, 25, 58), (2030, 80, 20, 48), (2130, 40, 25, 60), (2260, 30, 23, 60)], [(1650, 420, 14, 26), (1668, 500, 14, 24)], [(1680, 380, 12, 28), (1740, 368, 20, 40), (1820, 400, 25, 54), (1870, 480, 21, 54), (1850, 560, 19, 46), (1870, 640, 23, 50), (1900, 700, 17, 44)],
    [(1290, 862, 12, 28), (1350, 830, 21, 44), (1430, 800, 25, 50), (1500, 838, 18, 40), (1552, 872, 12, 28)], [(1430, 800, 22, 44), (1420, 884, 14, 34)], [(1440, 1102, 14, 30), (1510, 1080, 22, 40), (1590, 1088, 15, 32)],
    [(1856, 900, 14, 38), (1900, 980, 22, 54), (1880, 1080, 20, 48), (1850, 1180, 24, 50), (1876, 1300, 20, 46), (1842, 1420, 23, 50), (1880, 1560, 25, 66), (1860, 1700, 20, 54), (1900, 1900, 25, 90)],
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
FROZEN = [(206, 668), (330, 560), (480, 400), (560, 260), (610, 150), (700, 150), (720, 300), (700, 560), (850, 480), (930, 440), (1010, 462), (1090, 500), (1150, 560), (1250, 900), (1150, 1080), (1020, 1120), (970, 1250), (1000, 1400), (950, 1560), (884, 1596), (858, 1640), (822, 1588), (780, 1616), (736, 1578), (700, 1540), (690, 1380), (650, 1220), (540, 1190), (480, 1060), (420, 800), (300, 800), (176, 812), (200, 780), (146, 748), (212, 722), (166, 694)]
# Cracks in the ice that stay open: x, z, half the width. Tanks go around them.
LEADS = [[(668, 930, 1), (702, 960, 5), (730, 950, 4), (770, 976, 6), (806, 966, 1)], [(700, 1140, 1), (740, 1160, 5), (790, 1150, 7), (830, 1180, 1)], [(740, 610, 1), (780, 624, 5), (830, 600, 4), (858, 570, 1)], [(1146, 652, 2), (1100, 668, 6), (1050, 670, 6), (1008, 656, 1)], [(740, 1440, 1), (756, 1480, 5), (740, 1540, 1)], [(430, 690, 1), (470, 720, 5), (500, 700, 1)], [(840, 960, 1), (856, 1010, 5), (900, 1040, 1)]]
# Gravel that falls dry: x, z, half the width.
BARS = [[(958, 930, 20), (984, 980, 17), (972, 1040, 20), (1010, 1106, 22)], [(1040, 810, 14), (1090, 770, 20), (1140, 760, 22)], [(748, 724, 10), (782, 708, 22), (820, 716, 17), (862, 700, 8)], [(806, 660, 7), (838, 646, 12)], [(740, 840, 22), (780, 850, 26), (806, 880, 18)], [(690, 1000, 16), (740, 1030, 30), (756, 1090, 16)], [(850, 1050, 14), (880, 1100, 22), (860, 1160, 14)],
        [(210, 730, 14), (290, 700, 22), (400, 680, 16)], [(610, 400, 12), (606, 470, 20), (590, 560, 14)], [(740, 1290, 14), (790, 1330, 26), (850, 1330, 18), (930, 1360, 16)], [(790, 1480, 16), (830, 1540, 24), (900, 1550, 12)], [(880, 610, 18), (940, 640, 26), (1000, 626, 16)], [(1046, 536, 14), (1090, 552, 18)], [(930, 470, 14), (980, 500, 16)], [(640, 260, 14), (634, 310, 20), (620, 360, 14)], [(560, 890, 16), (620, 930, 24), (640, 980, 14)], [(480, 1100, 14), (560, 1100, 20), (620, 1130, 16)], [(500, 616, 26), (470, 680, 16)]]
# Low ground that the Flood covers, where rivers bring gravel into the heads of the fjords: x, z, half the width. The second is the isthmus of the south:
# tanks cross it at Ebb, and at Flood ships sail over it from one fjord into the other.
FANS = [[(490, 846, 22), (520, 876, 18)], [(1138, 508, 18), (1160, 456, 25)], [(1120, 604, 22), (1146, 652, 20)], [(1462, 1296, 18), (1404, 1262, 24), (1344, 1222, 22), (1312, 1194, 16)], [(1576, 902, 14), (1640, 884, 24), (1700, 872, 22)], [(1600, 1014, 16), (1650, 1000, 24), (1702, 990, 22)], [(1650, 884, 20), (1652, 930, 18), (1652, 990, 20)]]
STARTS = [
    dict(name="Kettle Island", high=7.0, edge=5, land=(353, 414), harbour=(298, 324), sea=(72, 330), front=(385, 460), channel=[(236, 240), (186, 150), (134, 60)], shape=[(233, 385), (266, 347), (311, 310), (349, 300), (401, 295), (430, 324), (448, 341), (471, 384), (502, 422), (479, 462), (448, 490), (408, 520), (355, 539), (306, 525), (278, 499), (244, 470), (219, 426)],
         ramps=[[(395, 450), (450, 480), (505, 503)], [(345, 480), (345, 540), (365, 600)]]),
    dict(name="Gull Island", high=6.4, edge=9, land=(822, 276), harbour=(895, 210), sea=(770, 48), front=(800, 320), channel=[(1010, 176), (1110, 180)], shape=[(692, 227), (720, 186), (767, 169), (798, 157), (851, 153), (879, 192), (904, 230), (911, 270), (924, 309), (888, 334), (873, 348), (816, 372), (780, 379), (737, 367), (720, 329), (687, 295)],
         ramps=[[(755, 315), (735, 380), (729, 450)], [(850, 290), (910, 310), (965, 325)]]),
    dict(name="Three Sisters", high=8.2, edge=5, land=(1312, 362), harbour=(1225, 388), sea=(1064, 398), front=(1350, 400), channel=[(1150, 372), (1078, 320)], shape=[(1224, 359), (1230, 306), (1225, 278), (1268, 252), (1299, 234), (1336, 222), (1396, 194), (1445, 217), (1429, 257), (1455, 290), (1482, 330), (1480, 376), (1458, 396), (1427, 438), (1406, 454), (1363, 482), (1321, 467), (1290, 467), (1268, 442), (1259, 433), (1240, 407)],
         ramps=[[(1370, 395), (1405, 440), (1435, 490)], [(1300, 405), (1270, 455), (1220, 492)]]),
    dict(name="Troll Fjord", high=7.4, edge=12, land=(1682, 664), harbour=(1624, 565), sea=(1562, 170), front=(1636, 690), channel=[(1592, 460), (1556, 360), (1524, 260)], shape=[(1586, 613), (1624, 584), (1648, 570), (1690, 561), (1741, 571), (1769, 597), (1805, 624), (1816, 677), (1787, 710), (1766, 751), (1720, 769), (1678, 773), (1632, 758), (1593, 730), (1586, 689), (1570, 659)],
         ramps=[[(1640, 675), (1585, 690), (1530, 703)], [(1695, 715), (1702, 775), (1718, 832)]]),
    dict(name="Copper Fjord", high=6.8, edge=8, land=(1571, 1234), harbour=(1506, 1323), sea=(1366, 1650), front=(1556, 1264), channel=[(1448, 1400), (1402, 1490), (1350, 1580)], shape=[(1489, 1251), (1500, 1209), (1526, 1183), (1561, 1150), (1622, 1133), (1667, 1143), (1712, 1163), (1747, 1207), (1733, 1251), (1732, 1302), (1690, 1336), (1656, 1354), (1600, 1358), (1545, 1344), (1522, 1304)],
         ramps=[[(1540, 1225), (1490, 1214), (1440, 1218)], [(1640, 1190), (1655, 1130), (1664, 1060)]]),
    dict(name="Cod Harbour", high=6.2, edge=10, land=(1120, 1490), harbour=(1062, 1586), sea=(700, 1730), front=(1090, 1450), channel=[(1026, 1644), (984, 1710)], shape=[(1015, 1469), (1032, 1418), (1063, 1389), (1098, 1369), (1154, 1364), (1190, 1381), (1232, 1405), (1259, 1459), (1239, 1503), (1222, 1551), (1168, 1579), (1125, 1585), (1091, 1579), (1057, 1559), (1033, 1523)],
         ramps=[[(1150, 1440), (1190, 1400), (1232, 1362)], [(1060, 1460), (1010, 1425), (965, 1385)]]),
    dict(name="Birch Island", high=7.0, edge=7, land=(564, 1390), harbour=(448, 1386), sea=(166, 1486), front=(610, 1390), channel=[(340, 1428), (226, 1480), (120, 1550)], shape=[(465, 1359), (479, 1316), (519, 1289), (555, 1276), (613, 1273), (650, 1299), (687, 1322), (712, 1378), (691, 1411), (673, 1456), (625, 1494), (593, 1507), (530, 1511), (494, 1481), (481, 1455), (465, 1419)],
         ramps=[[(620, 1405), (680, 1420), (736, 1431)], [(610, 1350), (635, 1300), (640, 1240)]]),
    dict(name="Whaleback Island", high=7.8, edge=5, land=(260, 957), harbour=(204, 1053), sea=(36, 880), front=(300, 930), channel=[(178, 1120), (196, 1190)], shape=[(151, 889), (177, 845), (221, 828), (262, 819), (323, 825), (349, 856), (383, 889), (391, 954), (368, 991), (349, 1029), (294, 1050), (261, 1053), (221, 1045), (177, 1017), (157, 983), (135, 944)],
         ramps=[[(310, 920), (370, 880), (430, 860)], [(310, 985), (350, 1030), (352, 1085)]]),
]
# Banks of mud that only the Flood covers: a vent there is for tanks and for ships.
BANKS = [(1010, 262, 18)]
# Low headlands of gravel that no sea covers, for a second base: starts 1, 2, 6, 8 and 7 have no other place for one. x, z, radius
HEADS = [(505, 522, 50), (985, 368, 50), (976, 1386, 48), (424, 872, 50), (716, 1428, 46)]


def cove(n, s):
    """A harbour with the shape of a real cove: longer along its fjord than across, and no two alike."""
    dice, (hx, hz), (cx, cz) = np.random.default_rng(SEED + 500 + n), s["harbour"], s["channel"][0]
    lean, out = math.atan2(cz - hz, cx - hx), []
    for a in np.linspace(0, math.tau, 12, endpoint=False):
        u, v = 52 * math.cos(a) * dice.uniform(0.68, 1.22), 40 * math.sin(a) * dice.uniform(0.68, 1.30)
        out.append((hx + u * math.cos(lean) - v * math.sin(lean), hz + u * math.sin(lean) + v * math.cos(lean)))
    return out


for number, start in enumerate(STARTS):
    start["water"] = cove(number, start)
ROADS = [
    [(1415, 1245), (1300, 1216), (1246, 1140), (1180, 1066), (1110, 1086), (1010, 1116), (974, 1040), (984, 980), (990, 946)],
    [(395, 450), (450, 480), (505, 503), (548, 470), (584, 424)], [(345, 480), (345, 540), (354, 566)], [(755, 315), (735, 380), (729, 450), (738, 530), (716, 606)], [(850, 290), (910, 310), (965, 326), (990, 380), (968, 446)],
    [(1370, 395), (1405, 440), (1435, 490), (1424, 560), (1400, 640), (1330, 712), (1236, 742), (1150, 762)], [(1300, 405), (1270, 455), (1220, 492), (1160, 540), (1124, 576)], [(1640, 675), (1585, 690), (1530, 703), (1400, 690), (1330, 712)],
    [(1695, 715), (1702, 775), (1718, 832), (1770, 860), (1788, 892), (1785, 970), (1752, 1032), (1664, 1064), (1655, 1130), (1640, 1190)], [(1540, 1225), (1476, 1222), (1415, 1245), (1350, 1302), (1270, 1330), (1232, 1362), (1190, 1400), (1150, 1440)],
    [(1060, 1460), (1010, 1425), (965, 1385), (932, 1362), (896, 1348), (872, 1346)], [(965, 1385), (956, 1316), (956, 1220), (1010, 1124)], [(620, 1405), (680, 1420), (742, 1424), (782, 1402), (806, 1370)], [(610, 1350), (635, 1300), (640, 1240), (624, 1196)], [(310, 920), (370, 880), (430, 860), (474, 838)], [(310, 985), (350, 1030), (354, 1100)],
    [(1424, 560), (1470, 596), (1560, 640), (1600, 684)], [(1664, 1064), (1560, 1050), (1450, 1056), (1396, 1100), (1390, 1200), (1415, 1245)], [(1680, 1740), (1700, 1900), (1760, 2100)], [(1130, 1500), (1146, 1552), (1180, 1610), (1210, 1640)], [(1418, 1646), (1440, 1640), (1480, 1628), (1568, 1650), (1640, 1614)],
    [(1722, 838), (1796, 812), (1950, 800), (2150, 780), (2300, 760)], [(1700, 330), (1800, 330), (1960, 320), (2300, 340)], [(1390, 280), (1420, 240), (1500, 226)],
]
# Small places on the shore: x, z, how many huts, how far they spread.
HAMLETS = [(420, 332, 9, 26), (1530, 1196, 5, 20), (1032, 1540, 9, 26), (190, 1024, 6, 22), (218, 340, 6, 34), (556, 440, 7, 40), (935, 250, 6, 34), (700, 588, 5, 34), (1200, 330, 7, 34), (1150, 480, 5, 30), (1596, 600, 5, 30), (1700, 270, 7, 44), (1470, 1300, 6, 40), (1220, 1642, 8, 46), (1428, 1650, 5, 24), (1020, 1590, 5, 34), (438, 1444, 6, 36), (640, 1604, 6, 40), (156, 1080, 6, 40), (380, 1108, 5, 34), (474, 800, 6, 36),
           (1010, 1140, 5, 36), (1240, 880, 5, 34), (1420, 1080, 6, 34), (1660, 960, 4, 26), (640, 60, 4, 26), (240, 1690, 4, 30), (10, 160, 3, 24), (-150, 480, 6, 40), (500, 1900, 7, 50), (1500, 1900, 6, 50), (1800, -60, 7, 60)]
FARMS = [(1320, 1312, 40), (470, 440, 50), (1000, 270, 40), (1330, 690, 56), (1500, 660, 50), (1776, 1312, 46), (1840, 336, 40), (1000, 1180, 40), (1240, 1290, 50), (660, 1450, 46), (420, 900, 44), (1840, 320, 46), (1740, 860, 40), (2000, 310, 80), (2060, 800, 80), (1640, 2000, 70)]
LIGHTS = [(4, 190), (690, 34), (1030, 106), (1214, 150), (196, 1716), (836, 1716), (1392, 1712), (-206, 540)]
FORTS = [
    dict(name="Sound Fortress", style="north", great=True, floor=8.6, corners=[(872, 886), (886, 814), (946, 786), (1014, 820), (1020, 886), (958, 928)], gates=[(5, 0.5), (2, 0.5), (4, 0.5)], breaches=[(0, 0.5)], keep=None, inside=None, skirt=11, seed=3, free=[(980, 864, 13)]),
    dict(name="Frozen Sound Battery", style="north", kind="battery", to=(60, 640), great=False, floor=5.2, corners=[(252, 716), (280, 660), (348, 670), (330, 730)], gates=[(2, 0.5)], breaches=[(302, 730)], skirt=12, free=[(300, 700, 17)]),
    dict(name="Narrows Tower", style="north", kind="tower", great=False, floor=6.4, corners=[(980, 560), (978, 516), (1012, 500), (1044, 522), (1034, 566)], gates=[(978, 538)], breaches=[(1040, 544)], skirt=9, free=[(1006, 544, 13)]),
    dict(name="Pass Fort", style="north", great=False, floor=6.0, corners=[(1682, 972), (1670, 928), (1682, 886), (1724, 884), (1730, 966)], gates=[(3, 0.75)], breaches=[(0, 0.5)], skirt=12, free=[(1700, 942, 13)]),
    dict(name="Kelp Ruin", style="north", kind="ruin", great=False, floor=5.0, corners=[(818, 1374), (828, 1334), (812, 1300), (862, 1292), (894, 1326), (878, 1380)], gates=[(4, 0.5)], breaches=[(5, 0.5)], skirt=12, seed=2, free=[(854, 1348, 13)]),
]
PADS = [(1320, 1309), (1404, 632), (238, 1692), (656, 52), (22, 156), (1646, 1610)]         # level places on the outer islands
MOATS = [(1702, 880, 20), (1706, 976, 20)]        # beside the Pass Fort the sea comes up to the walls, so nobody walks around it at Flood


def alps(c, rock):
    """Mountains in a given outline, as metres above their foot: a sharp crest with peaks and saddles along the middle, and water cuts ribs and gullies into both sides. A very wide massif gets high valleys between several crests."""
    metres = lambda where: nd.distance_transform_edt(where) * COARSE
    bx, bz = c.x + 22 * noise(c.x, c.z, 70, SEED + 604, 2), c.z + 22 * noise(c.x, c.z, 70, SEED + 605, 2)
    edge, field = metres(rock > 0), noise(bx, bz, 240, SEED + 601, 2, rough=0.4, stretch=1.5, turn=FABRIC + 60)
    gz, gx = np.gradient(field, COARSE)
    trough = (edge > 84) & (np.abs(field) / np.maximum(np.hypot(gx, gz), 0.0025) < 5)
    d = metres((rock > 0) & ~trough)
    d = np.maximum(d + 9 * noise(c.x, c.z, 40, SEED + 600, 3) * step(4, 24, d), 0)
    wide = nd.gaussian_filter(nd.maximum_filter(d, 31), 7)          # half the width of the chain
    up = np.clip(d / np.maximum(wide, 8), 0, 1.15)                  # 0 at the foot, 1 on the crest
    peak = np.interp(wide, [6, 14, 25, 45, 80], [5, 10, 16, 20, 23]) * (0.82 + 0.75 * noise(c.x, c.z, 75, SEED + 602, 2))
    spurs = ridges(bx, bz, 74, SEED + 606, octaves=3, rough=0.4, stretch=1.3, turn=FABRIC + 60)          # broad mountains have side crests, with deep corries between them
    main = np.minimum.reduce([near_line(bx, bz, curve(line, 8))[0] for line in CRESTS])          # and one main crest, drawn by hand
    spurs = np.maximum(0.86 * spurs, step(30, 0, main) ** 0.8)
    peak = peak * (1.06 - 0.72 * step(26, 52, wide) * step(1.7, 0.9, up) * (1 - spurs) ** 0.8)
    high = peak * (0.26 * up + 0.74 * up ** 1.8) + 4 * step(60, 90, edge) * np.clip(1 - up, 0, 1) + 1.2 * noise(c.x, c.z, 20, SEED + 603, 3) * step(0, 12, d)
    high = erode(np.where(rock > 0, high + 5, 4), times=16, strong=0.006, soft=np.where(rock > 0, 1.0, 0.1), creep=0.004, fill=0.0, rise=0.30 * high) - 4
    high = np.where(high > 16, 16 + 6 * np.tanh((high - 16) / 9), high)
    return np.where(rock > 0, np.maximum(high, 0), 0)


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
    bx, bz = bent(c, SEED + 20, (110, 13), (40, 9), (17, 4))
    lanes = np.full(c.shape, -9999, np.float32)
    for line in LANES.values():
        cv = curve(line, 8)
        far, at, _ = near_line(bx, bz, cv)
        lanes = np.maximum(lanes, along(cv, at, 2) - far)
    sea = np.minimum(coast, -lanes)
    floor = np.full(c.shape, 9999, np.float32)                      # metres to the nearest floor of a valley, a road, a base or a fort
    for line in VALLEYS:
        cv = curve(line, 8)
        far, at, _ = near_line(bx, bz, cv)
        floor = np.minimum(floor, far - along(cv, at, 2))
    for line in FANS:
        cv = curve(line, 8)
        far, at, _ = near_line(bx, bz, cv)
        floor = np.minimum(floor, far - along(cv, at, 2) - 28)
    for line in ROADS:
        floor = np.minimum(floor, near_line(bx, bz, curve(line, 8))[0] - 23)
    for start in STARTS:
        floor = np.minimum(floor, -area(bx, bz, start["shape"]) - 26)
        for line in start["ramps"]:
            floor = np.minimum(floor, near_line(c.x, c.z, curve(line, 8))[0] - 44)
    for f in FORTS:
        floor = np.minimum(floor, -area(c.x, c.z, f["corners"], soft=False) - 24)
    for px, pz in PADS:
        floor = np.minimum(floor, np.hypot(c.x - px, c.z - pz) - 36)
    for px, pz, reach in FARMS:
        floor = np.minimum(floor, np.hypot(bx - px, bz - pz) - 0.72 * reach)
    spur = noise(c.x, c.z, 46, SEED + 31, 3)
    # The low shelf along the shore is wide here and narrow there, and in places the mountain stands in the sea.
    shelf = np.clip(40 + 42 * noise(c.x, c.z, 170, SEED + 37, 3), 8, 78)
    inland = np.minimum(sea - shelf, floor) + 9 * spur
    high = np.clip(17 + 5 * noise(c.x, c.z, 260, SEED + 38, 2), 13, 22)
    crest = np.full(c.shape, -9999, np.float32)
    for line in CRESTS:
        cv = curve(line, 6)
        far, at, _ = near_line(bx, bz, cv)
        m = along(cv, at, 3) * (1 + 0.30 * spur) - far
        high = np.where(m > crest, mix(high, along(cv, at, 2), step(-30, 5, m)), high)
        crest = np.maximum(crest, m)
    crest = np.minimum(crest, floor + 6 * spur + 6)
    rock = np.maximum(smooth_max(inland, crest, 14) - 3, np.minimum(inland, crest)) * 1.0
    top = alps(c, rock)
    coast_ = coast
    # At the foot lie rubble and moraine, and the shelf in front of it goes down to the shore in waves.
    base = np.interp(coast, [-10, 0, 14, 30, 48, 90, 200], [-1, 0.2, 1.2, 2.4, 3.5, 4.4, 5.6]) + (0.6 * noise(c.x, c.z, 90, SEED + 32, 3) + 1.8 * np.clip(1 + rock / 26, 0, 1) ** 1.7 - 0.8 * step(4, 50, rock)) * step(12, 50, coast)
    rough = np.where(coast > 0, base, np.maximum(0.05 * coast, -6))
    worn = erode(rough, times=24, strong=0.0050, soft=np.where(rock > 0, 0.22, 0.2), creep=0.012, fill=np.where(rock > 2, 0.1, 0.85), rise=0.0) + top * step(2, 22, coast)
    lines = streams(c, worn, 9000, wander=9, seed=SEED + 33)
    r["lines"] = lines

    # ---- The same on the fine grid ----
    bx, bz = bend(w, SEED + 10, (150, 24), (56, 13), (22, 6), (9, 2.6))
    coast = np.full(w.shape, -9999, np.float32)
    for line in COASTS:
        coast = np.maximum(coast, area(bx, bz, line))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    height = finer(w, worn, 1.6)
    rock, cliff = finer(w, rock, 1.0), step(-46, -22, finer(w, np.maximum(lanes, -coast_ - 6), 1.0))
    crag = step(0, 9, rock)
    # Clefts and slabs along the grain of the rock.
    gully = ridges(x, z, 26, SEED + 34, octaves=3, stretch=2.0, turn=FABRIC + 74)
    ribs = ridges(x + 9 * middle, z + 9 * noise(x, z, 42, SEED + 47, 3), 17, SEED + 46, octaves=3, stretch=1.5, turn=FABRIC + 60)
    height = height + step(2, 14, rock) * (2.6 * (gully - 0.62) + 1.6 * (ribs - 0.6) + 0.35 * small)
    # Beaches: narrow under rock, wide where it is flat.
    flatter = np.clip(1.0 + 0.55 * large + 0.45 * middle, 0.45, 1.9)
    shore = np.interp(coast / flatter, [-26, -12, -4, 4, 12, 22, 32, 44], [-2.2, -1.0, -0.25, 0.45, 1.15, 1.9, 2.9, 3.8]) + 0.12 * small
    height = np.where(coast < 50, mix(shore, height, np.maximum(step(24, 50, coast), crag * step(2, 12, coast))), height)

    # ---- The seabed: shelves in the sounds, deeper outside, and skerries along the grain ----
    bx, bz = bend(w, SEED + 40, (130, 22), (44, 10), (15, 4))
    outer = -area(bx, bz, FROZEN)
    away = -coast
    bed = -2.0 - 1.7 * step(14, 60, away) - 2.6 * step(0, 60, outer) * (1 - 0.75 * step(0.15, 0.6, noise(x, z, 210, SEED + 45, 3))) - 0.6 * large + 0.35 * middle
    height = np.where(coast < -12, mix(height, np.minimum(bed, -0.9), step(-12, -30, coast)), height)
    bar = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 50, (60, 12), (22, 8), (9, 3))
    for line in BARS:
        cv = curve(line)
        far, at, _ = near_line(bx, bz, cv)
        bar = np.maximum(bar, along(cv, at, 2) - far)
    height = np.where(coast < 12, np.maximum(height, mix(height, 1.05 + 0.30 * large + 0.45 * middle + 0.12 * small + 0.5 * step(8, 24, bar), step(-15, 6, bar))), height)
    knobs = mix(noise(x, z, 54, SEED + 41, 4, stretch=1.5, turn=FABRIC), noise(x, z, 44, SEED + 43, 4, stretch=1.3, turn=20), step(-0.3, 0.3, noise(x, z, 300, SEED + 44))) + 0.34 * noise(x, z, 240, SEED + 42) - 0.10 * step(60, 200, away)
    skerry = step(0.34, 0.80, knobs) * step(6, 24, away) * step(230, 120, away)
    height = np.where(skerry > 0, np.maximum(height, mix(height, 1.2 + 6.5 * step(0.30, 1.0, skerry) + 0.9 * small, step(0, 0.42, skerry))), height)

    # ---- Rivers, then the lanes of the ships ----
    dry = height
    height, river = carve_streams(w, height, lines, wide=0.017, least=1.3, most=9, deep=0.8, bank=7, mouth=2.0, below=-0.4)
    height = mix(height, dry, step(-2, 6, rock))
    # Nobody drives in the mountains. Where a fjord cut them, they begin with a steep wall, and the brooks fall over it. Everywhere else a slope of rubble leads up to ground that is closed.
    foot = to_edge((rock + 1.3 * small + 1.8 * middle > 0) & (coast > 3))
    wall, cliff = step(-0.4, 1.7, foot), cliff * step(-0.35, 0.25, middle + 0.5 * large + 0.6 * (cliff - 0.5))
    height = height + (5.5 + 1.2 * large) * cliff * step(-0.4, 3.0 + 1.5 * small, foot) * step(60, 20, foot)
    height = np.where(height > 20, 20 + 6.8 * np.tanh((height - 20) / 7), height)
    r["river"], r["wall"], r["foot"] = river, wall, foot
    lane = np.full(w.shape, -999, np.float32)
    for n, line in enumerate(LANES.values()):
        if tuple(line[-1][:2]) in [q["harbour"] for q in STARTS]:
            line = [*line[:-1], tuple(mix(np.array(line[-1], float), np.array(line[-2], float), 0.45))]         # the cove has its own shape, no round end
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
    height = mix(height, 0.80 + 0.15 * large + 0.20 * middle + 0.08 * small, step(-26, 2, fan) * step(-2, -9, lane))

    # ---- Bases and forts ----
    height, home = homes(w, height, STARTS, SEED + 100)
    r.update(home)
    pad = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) for q in PADS]) + 3 * noise(x, z, 14, SEED + 180)
    soft = blur(height, 10)
    for px, pz in PADS:
        height = mix(height, max(3.7, float(pick(soft, px, pz))), step(38, 23, np.hypot(x - px, z - pz) + 3 * noise(x, z, 14, SEED + 180)))
    for px, pz, radius in HEADS:
        k = step(radius + 18, radius, np.hypot(x - px, z - pz) + 9 * noise(x, z, 60, SEED + 182, 3)) * (1 - r["ramp"]) * (1 - r["basin"])
        height = np.maximum(height, mix(height, 4.0 + 0.15 * middle, k)).astype(np.float32)
    # ---- Small things on the low land: roads, hills of bare rock, ponds, woods and fields ----
    bx, bz = bend(w, SEED + 200, (70, 9), (24, 2.5), (9, 0.7))
    road = np.full(w.shape, 999, np.float32)
    for line in ROADS:
        road = np.minimum(road, near_line(bx, bz, curve(line))[0])
    keep = np.full(w.shape, 999, np.float32)
    for f in FORTS:
        keep = np.minimum(keep, -area(x, z, f["corners"], soft=False))
    clear = step(16, 30, coast) * (r["basin"] < 0.02) * step(-8, -16, fan) * step(28, 38, pad) * step(-9, -18, r["base"]) * step(0.3, 0.02, r["ramp"]) * step(9, 17, road) * step(14, 26, keep) * step(-6, -14, lane) * step(-3, -9, river)
    ponds = []
    dice = np.random.default_rng(SEED + 201)
    deep = nd.distance_transform_edt((clear > 0.9) & (rock < -4)) * land.GRID
    for px, pz in zip(dice.uniform(-300, WIDE + 300, 9000), dice.uniform(-300, HIGH + 300, 9000)):       # few, of all sizes, under the cliffs where the ice sheet dug them
        long_ = 6 + 34 * dice.random() ** 2.2
        if len(ponds) < 15 and pick(deep, px, pz) > 8 + long_ * 0.55 and -34 - long_ < pick(rock, px, pz) < -8 - long_ * 0.5 and all(math.hypot(px - q[0], pz - q[1]) > 210 for q in ponds):
            ponds.append((px, pz, long_, long_ * dice.uniform(0.38, 0.75), dice.uniform(0, math.pi)))
    pond = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 202, (40, 9), (15, 4), (6, 1.4))
    for px, pz, long_, wide_, lean in ponds:
        ca, sa = math.cos(lean), math.sin(lean)
        u, v = (bx - px) * ca + (bz - pz) * sa, (bz - pz) * ca - (bx - px) * sa
        pond = np.maximum(pond, wide_ * (1 - np.hypot(u / long_, v / wide_)))
    pond = np.where(clear > 0.5, pond, np.minimum(pond, -1))
    knob = noise(x, z, 44, SEED + 203, 4, stretch=2.1, turn=FABRIC)
    hill = step(0.26, 0.62, knob + 0.15 * large) * clear * step(-1, -9, pond) * step(-5, -16, rock)
    height = height + hill * (2.6 + 1.6 * large + 0.8 * middle + 0.35 * small)
    shelf = nd.maximum_filter(np.where(pond > -1, blur(height, 9), 0), int(26 / land.GRID))        # each pond has one level
    height = np.where(pond > -6, mix(height, blur(np.where(shelf > 0, shelf, height), 3) - 0.35, step(-6, 0, pond)), height)
    r.update(hill=hill, pond=pond, ponds=ponds)
    even = blur(height, 8)
    on = step(6, 3.4, road) * step(0.05, 0.01, blur(wall, 6)) * (coast > 3) * step(-2, -8, lane)
    height = mix(height, even, on * (1 - r["ramp"]) * (1 - r["top"]))
    grove = noise(x, z, 78, SEED + 204, 3) + 0.25 * noise(x, z, 20, SEED + 205, 2) + 0.22 * step(-55, -14, rock)
    glade = near_line(x, z, curve([(370, 880), (352, 830), (346, 770)]))[0] > 26             # hovercraft of start 8 need this valley open
    r["forest"] = (step(0.18, 0.28, grove) * glade * clear * (hill < 0.35) * (pond < -5) * (rock < 1) * (coast > 26)).astype(np.float32)
    farm = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 206, (50, 12), (18, 4))
    for px, pz, reach in FARMS:
        farm = np.maximum(farm, reach - np.hypot((bx - px) * 0.85, (bz - pz) * 1.2))
    border, who = parcels(bx, bz, 27, SEED + 207)
    farm = np.where((clear > 0.6) & (pond < -5) & (rock < -3) & (hill < 0.2) & (coast > 22), farm, -99)
    r["forest"] *= farm < -6
    r["forest"] *= np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]) + 6 * middle > 114          # room for the base to grow
    r["forest"] *= np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in HEADS]) > 12
    r.update(farm=farm, border=border, who=who, road=road, on_road=on, clear=clear)

    built, way, level, court, r["forts"], r["fort_things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), [], []
    before = height
    for f in FORTS:
        out = forts.raise_fort(w, height, f)
        height = out["height"]
        built, way, level, court = np.maximum(built, out["built"]), np.maximum(way, out["way"]), np.maximum(level, out["level"]), court | out["court"]
        r["forts"].append({**out["plan"], "breaches": out["breaches"]}), r["fort_things"].extend(out["things"])
    height = np.where((wall > 0.02) & (built == 0) & ~court, np.maximum(height, before), height)          # the road of a gate does not cut into a mountain
    r.update(built=built, way=way, level=level, court=court)
    for mx, mz, reach in MOATS:
        k = np.hypot(x - mx, z - mz) < reach
        height[k & (built == 0) & ~court & (way < 0.05)] = np.minimum(height, 0.9 + 0.2 * small)[k & (built == 0) & ~court & (way < 0.05)]
    height = benches(w, height, BANKS)
    # The ice hangs on the ground at the shore and breaks there at every tide: a crack of water runs around every island. Leads stay open too.
    ragged = 7 * noise(x, z, 34, SEED + 60, 3) + 5 * noise(x, z, 9, SEED + 61, 2)
    lead = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, SEED + 62, (40, 9), (12, 3.5))
    for line in LEADS:
        cv = curve(line)
        far, at, _ = near_line(bx, bz, cv)
        lead = np.maximum(lead, along(cv, at, 2) - far)
    ice = step(-0.45, -0.80, height + 0.12 * small) * step(-1, -8, lane + ragged) * step(-2, -9, outer + 1.6 * ragged) * step(0, -2, lead) * (1 - step(0.02, 0.3, home["basin"]))
    r.update(height=np.minimum(height, 27.6).astype(np.float32), ice=ice.astype(np.float32), coast=coast, rock=rock, bar=bar, skerry=skerry, outer=outer, large=large, middle=middle, small=small)
    return w, r


# The ground of each base: trampled gravel and snow, heath, the light rock of a quarry, a farm, cinders of a yard, sand and planks, leaves of birches, snow.
GROUNDS = [("76705f", "8f8a7e", "b2bac0"), ("6c623f", "7d7350", "57603c"), ("777264", "8d877a", "5f5b4c"), ("77764a", "68713f", "5c4934"), ("4f4b45", "66594a", "5e5346"), ("8f8265", "a3967a", "6b6148"), ("6a5338", "7d6a44", "57603c"), ("93a0aa", "b9c4cb", "77705f")]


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
    inside = step(1, 20, r["rock"] + 9 * middle + 5 * small + 4 * noise(x, z, 24, SEED + 144, 3))          # grass climbs up between the tongues of rubble
    bare = np.maximum(bare * (1 - 0.35 * step(0, 6, r["rock"]) * (1 - inside)), inside)
    bare = bare * step(0.9, 1.7, h) * (1 - 0.8 * r["top"] * step(0.7, 0.4, lean)) * (1 - step(0.2, 0.6, r["ramp"]))
    s = lerp(c3("68656a") * np.ones_like(pic), c3("847a73"), 0.5 + 0.9 * noise(x, z, 24, SEED + 126, 3, stretch=3.4, turn=FABRIC))
    s = lerp(s, c3("43433f"), 0.65 * some(8, 127, 0.05, 0.55))
    s = lerp(s, c3("a9a298"), 0.45 * some(12, 135, 0.35, 0.6, stretch=5, turn=FABRIC))
    steep, ridge = slope(blur(h, 2.2)), blur(h, 1.5) - blur(h, 12)              # ridge: above 0 on crests and ribs
    mount = step(2, 9, r["rock"])
    s = lerp(s, c3("7f7a73"), 0.55 * mount * step(0.9, 0.5, steep) * step(12, 7, h + 2 * middle))              # rubble on the lower slopes
    s = lerp(s, c3("3e3d3f"), 0.75 * mount * np.maximum(step(0.9, 2.2, ridge + 0.3 * small), step(0.95, 1.5, steep)))          # crests and walls are dark
    pic = lerp(pic, s, bare)
    pic = lerp(pic, c3("77716a"), 0.6 * step(-22, -2, r["rock"]) * step(4, 0, r["rock"]) * some(12, 136, -0.1, 0.4) * cover * (1 - r["top"]))      # rubble at the foot of the cliffs
    # Snow: thick on the heights, in gullies and in the shade, in drifts behind every hill, and gone where the wind and the sun are.
    dz, dx = np.gradient(blur(h, 3), land.GRID)
    shade = np.clip((dx + dz) * -1.4, -0.7, 0.9)
    much = np.minimum((h - 4.2) / 11, 0.72) + (0.36 - 0.24 * step(0, 8, r["rock"])) * noise(x, z, 70, SEED + 128, 4) + (0.22 - 0.12 * step(0, 8, r["rock"])) * large + 0.55 * shade + 0.42 * np.clip(hollow, -1.0, 1.2) + 0.05 * small + 0.03 * fine + 0.20 * step(3, 9, r["rock"]) - 0.55 * step(0.7, 1.3, lean) - 0.70 * step(0.35, 0.9, h - blur(h, 4) + 0.12 * small) * step(3, 8, r["rock"]) - 0.75 * step(0.50, 0.85, slope(blur(h, 2.2)) + 0.10 * small) * step(3, 8, r["rock"]) - 0.30 * r["forest"]
    snow = step(0.34, 0.62, much) * step(2.6, 3.8, h + 0.3 * small) * (1 - 0.9 * step(-3, 5, r["base"])) * (1 - 0.7 * field)
    # In the mountains it begins half way up, stays longest in gullies and in the shade, and never on crests, walls and the slopes that the sun reaches.
    peaks = step(9, 17.5, h + 2.4 * middle + 0.8 * small + 1.2 * large) + 0.55 * shade + 0.30 * np.clip(hollow, -0.8, 1.6) + 0.06 * small + 0.05 * fine - 0.55 * step(0.75, 1.25, steep + 0.10 * small) - 0.55 * step(0.8, 2.0, ridge + 0.35 * small)
    snow = snow + (step(0.26, 0.60, peaks) - snow) * mount
    ripple = noise(x, z, 14, SEED + 129, 3, stretch=3, turn=20)
    white = lerp(c3("869cb3") * np.ones_like(pic), c3("cbd4da"), 0.62 + 0.45 * ripple - 0.75 * shade - 0.4 * np.clip(hollow, -0.6, 0.6) - 0.09 * np.clip(blur(h, 24) - h, -3, 4))
    pic = lerp(pic, white, 0.95 * snow)
    lake = step(-0.6, 0.8, r["pond"])
    pic = lerp(pic, lerp(c3("6f8c9c") * np.ones_like(pic), c3("c0ced6"), some(13, 137, -0.2, 0.4, stretch=3, turn=20)), 0.93 * lake)
    # The ground of the bases is trodden: earth, gravel and rests of snow.
    yard = step(-1, 11, r["base"] + 22 * noise(x, z, 46, SEED + 142, 4)) * step(5.6, 6.4, h) * (1 - step(6, 9, r["rock"]))
    t = np.zeros_like(pic)
    near = np.stack([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]).argmin(0)
    for n, (one, two, three) in enumerate(GROUNDS):                 # each start has a ground of its own
        k = near == n
        t[k] = lerp(lerp(c3(one)[0, 0] * np.ones((int(k.sum()), 3), np.float32), c3(two)[0, 0], some(24, 138, -0.3, 0.3)[k]), c3(three)[0, 0], 0.8 * some(17, 139, 0.08, 0.40)[k])
    pic = lerp(pic, t, (0.12 + 0.66 * some(42, 143, -0.30, 0.30) * (0.6 + 0.4 * some(15, 145, -0.3, 0.2))) * yard)
    # Pale stone around the fortresses and inside: they are the lightest places of the land, so everybody finds them on the small map too.
    stone = np.maximum(step(0.15, 0.7, r["level"] + 0.25 * small), r["court"])
    slab = lerp(c3("a49e90") * np.ones_like(pic), c3("c0b9a9"), some(9, 141, -0.4, 0.4))
    pic = lerp(pic, slab, (0.62 + 0.3 * r["court"]) * stone * step(1.0, 0.6, lean) * (1 - 0.35 * some(6, 146, 0.1, 0.5)))
    # Roads of gravel with two ruts and grass between them, white banks where the snow was cleared.
    lying = step(0.6, 1.2, h) * step(-1, -5, r["lane"])
    pic = lerp(pic, c3("b4bfc6"), 0.6 * step(4.2, 5.0, r["road"]) * step(7.6, 5.8, r["road"]) * snow * lying)
    fade = step(20, -4, r["base"] + 9 * middle + 3 * small)          # a road does not end with a round edge in a base: it is lost in the trodden ground
    way = np.maximum(step(4.4, 3.2, r["road"] + 0.7 * fine) * lying * fade, r["way"] * step(0.6, 1.2, h))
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
    is_("block", share(r["foot"]) > 4)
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
    free = lambda px, pz: min(math.hypot(px - q[0], pz - q[1]) for q in PADS) > 46 and pick(r["road"], px, pz) > 7 and pick(r["base"], px, pz) < -9 and pick(r["ramp"], px, pz) < 0.02 and pick(r["level"], px, pz) < 0.02 and pick(r["pond"], px, pz) < -6 and pick(r["forest"], px, pz) < 0.1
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
BETWEEN = [("Narrow Sound Vent", 0, 1, "flats"), ("Valley Vent", 2, 3, "field"), ("Isthmus Vent", 4, 5, "any"), ("Birch Sound Vent", 6, 7, "flats")]
MIDDLE = [("Long Fjord Vent", (1300, 1030), "sea"), ("Fortress Bar Vent", (980, 1010), "flats"), ("Ice Road Vent", (800, 700), "flats"), ("Fortress Vent", (980, 864), "court"), ("Battery Vent", (300, 700), "yard"), ("Tower Vent", (1006, 544), "yard"), ("Pass Fort Vent", (1700, 942), "yard"), ("Ruin Vent", (854, 1348), "yard"), ("Glacier Vent", (1646, 1610), "field"), ("Headland Vent", (505, 522), "field"), ("Fell Vent", (1830, 800), "field"), ("Seal Island Vent", (240, 1690), "field")]


def plan(w, r, h, kind):
    """Finds the places. All starts get the same seconds to their things: one number for all, and near it the best place that each has."""
    import check_big
    out = {"title": "Northern Fjords", "about": "A sea map: islands and long fjords of the far north at the end of winter. At Ebb the sounds between the islands freeze and carry tanks up to the great fortress in the middle; at Flood ships sail there. The fjords never freeze.",
           "wet": True, "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in STARTS], "vents": [], "salvage": [], "bridges": [],
           "forts": [{k: v for k, v in f.items() if k != "breaches"} | {"breaches": f["breaches"], "weak": {"place": f["breaches"][0], "opens": "Ebb", "how": how}} for f, how in zip(r["forts"], WEAK)],
           "lands": [["Sea ice", "At low water it carries tanks over deep water. When the sea rises it breaks, and everybody on it sinks."], ["Fjords and outer sea", "They never freeze and never dry out: ships sail here at every tide."], ["Mountains", "Nobody drives over them. Tanks need the passes and the valleys."],
                     ["Heath and snow", "Heath is good ground. Deep snow makes everybody slow."], ["Woods", "Pine and birch in the valleys. Nobody sees far into them, and tanks are slow."], ["Fortresses", "The walls have one gap: the frozen sea leads up to it at Ebb."]]}
    land_ = check_big.Land(h, kind, out)
    tank = [land_.drive(check_big.TANK, 0, s["land"]).reshape(h.shape) for s in STARTS]
    ship = [land_.drive(check_big.SHIP, 2, s["sea"]).reshape(h.shape) for s in STARTS]
    hover = np.stack([land_.drive(check_big.HOVER, 1, s["land"]).reshape(h.shape) for s in STARTS])
    room = lambda fits: nd.distance_transform_edt(np.pad(fits, 1))[1:-1, 1:-1] * 2
    free = land_.park & (land_.tall == 0) & ~nd.binary_dilation(land_.ramp, np.ones((9, 9)))
    never, deep = land_.never[check_big.TANK] & (h > 3), land_.never[check_big.SHIP]
    base, harbour, court = cells(r["base"], w), cells(r["basin"], w), cells(r["court"].astype(np.float32), w) > 0.5
    fort = cells(r["level"], w) > 0.02
    frozen = kind == KINDS.index("ice")
    never_sea = [deep & (harbour < 0.05), free & never & (base < -3) & ~fort, free & (h < 1.6) & (h > 0.1) & ~frozen & ~fort, free & never & (base > 6), free & court]
    fits = {"sea": room(never_sea[0]) > 17, "field": room(never_sea[1]) > 14, "flats": room(never_sea[2]) > 9.5, "home": room(never_sea[3]) > 9, "court": room(never_sea[4]) > 11, "yard": nd.minimum_filter(never_sea[4], check_big.EXTRACTOR[0] + 6), "any": room(never_sea[1] | never_sea[2]) > 8.5}
    small_fits = room(never_sea[2]) > 5
    taken = [s[k] for s in STARTS for k in ("land", "harbour", "front")]
    middle = np.mean([s["land"] for s in STARTS], 0)
    apart = lambda gap: np.logical_and.reduce([np.hypot(land_.x - q[0], land_.z - q[1]) > gap for q in taken])
    spot = lambda n: [float(land_.x.flat[n]), float(land_.z.flat[n])]

    def own(ground, wanted, gap, within, lead=0.85, first=0.0, wide=8.5):
        """One place for each start, all about equally many seconds away. first: how much a place nearer to the middle of the map is liked."""
        times = ship if ground == "sea" else tank
        cand, best = [], None
        far = (small_fits if wide < 8 else fits[ground]) & apart(gap)
        for n in range(len(STARTS)):
            at = np.flatnonzero(far & (times[n] < wanted * 2) & (times[n] < np.minimum.reduce([times[m] for m in range(len(STARTS)) if m != n]) * lead))
            x, z = land_.x.flat[at], land_.z.flat[at]
            like = first * np.hypot(x - middle[0], z - middle[1]) / 1000 + 0.12 * np.sin(x / 17 + n) * np.cos(z / 13)
            if ground == "sea":        # hovercraft take the vents at sea before the first ship is built: better a place that those of the neighbours reach late
                like = like + np.clip(hover[n].flat[at] / np.min(np.delete(hover, n, 0), 0).flat[at] - 0.7, 0, 1.5)
            cand.append((at, times[n].flat[at], like))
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
    for ground, wanted, gap, within, choices in (("home", 9, 36, 0.05, 1), ("sea", 16, 50, 0.04, 2), ("field", 26, 40, 0.06, 1), ("flats", 43, 42, 0.05, 1)):
        got = [g for g in (own(ground, wanted * (1 + (0.05 if ground == "flats" else 0.25) * k), gap, within, 0.70 if ground == "sea" else 0.85) for k in range(choices)) if g]
        for n, s in enumerate(STARTS):
            if got:
                out["vents"].append({"name": f"{s['name']} {title[ground]} Vent", "ground": ground, "start": n, "places": [g[n] for g in got]})
    for name, a, b, ground in BETWEEN:
        late, early = np.maximum(tank[a], tank[b]), np.minimum(tank[a], tank[b])
        others = np.minimum.reduce([tank[m] for m in range(len(STARTS)) if m not in (a, b)])
        with np.errstate(invalid="ignore"):
            good = fits[ground] & apart(35) & (late < early * 1.12) & (others > late)
        if not good.any():
            print("no place for", name)
            continue
        p = spot(int(np.where(good, np.abs(late - 56) + 1.5 * (late - early), 1e9).argmin()))
        print(name, p, f"{late.flat[land_.cell(p)]:.0f} s")
        taken.append(p)
        out["vents"].append({"name": name, "ground": "field" if ground == "any" else ground, "start": None, "places": [p]})
    for k, wanted in enumerate((46, 52)):
        got = own("flats", wanted, 24, 0.09, 0.98, 0.25, 5)
        for n in range(len(STARTS)):
            if got:
                out["salvage"].append({"start": n, "places": [got[n]]})
    for name, place, ground in MIDDLE:
        good = fits[ground] & apart(36) & (np.hypot(land_.x - place[0], land_.z - place[1]) < 90)
        if not good.any():
            print("no place for", name)
            continue
        p = spot(int(np.where(good, np.hypot(land_.x - place[0], land_.z - place[1]), 1e9).argmin()))
        taken.append(p)
        out["vents"].append({"name": name, "ground": "field" if ground in ("court", "yard") else ground, "start": None, "places": [p]})
    for place in ((900, 960), (1060, 760), (780, 880), (960, 640), (24, 160), (836, 1716), (1130, 640)):
        found = []                                                          # two places where there is room for them: the seed takes one
        for px, pz in (place, (place[0] + 70, place[1] + 50)):
            good = small_fits & (np.hypot(land_.x - px, land_.z - pz) < 75) & apart(28)
            if good.any():
                found.append(spot(int(np.where(good, np.hypot(land_.x - px, land_.z - pz), 1e9).argmin())))
                taken.append(found[-1])
        if found:
            out["salvage"].append({"start": None, "places": found})
        else:
            print("no salvage at", place)
    guard_fronts(out, h, kind, least=34)
    fair_flats(out, h, kind, apart=0.045)
    return out


WEAK = ["A fallen piece of the western wall. At Ebb tanks drive up to it over the ice; at Flood it is a shore for hovercraft.", "The wall fell on the side of the island, where the sound freezes at Ebb.", "The wall towards the sound has a gap: the ice leads up to it at Ebb.", "The gap looks at the flats at the head of the Long Fjord, which fall dry at Ebb.", "The gap looks at the bar towards Birch Island, dry at Ebb."]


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
    open_ = flat & (np.minimum.reduce([np.hypot(x - q[0], z - q[1]) for q in PADS]) > 22) & (r["road"] > 6) & (r["base"] < -3) & (r["ramp"] < 0.05) & (r["level"] < 0.05) & (r["pond"] < -2)
    all_ = [*r["fort_things"], *houses(w, r)]
    near = np.full(w.shape, 99, np.float32)                         # nothing grows inside a house
    for _, hx, hz, *_ in houses(w, r):
        row, column, k = int((hz + BEYOND) / land.GRID), int((hx + BEYOND) / land.GRID), 12 // land.GRID
        near[row - k:row + k, column - k:column + k] = 0
    open_ &= near > 1
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("pine", np.where(open_, 0.95 * r["forest"], 0), 330000, (0.85, 1.7), 0.15, gap=4.8)
    lone = (r["coast"] > 24) & (h > 3) & (r["rock"] < 6) & open_ & (r["farm"] < -2)
    add("pine", np.where(lone, 0.035 + 0.16 * step(0.1, 0.5, noise(x, z, 60, SEED + 302, 3)), 0), 160000, (0.5, 1.2), 0.15, gap=5)
    add("shrub", np.where(lone & (r["forest"] < 0.2), 0.06 + 0.5 * step(0.05, 0.5, noise(x, z, 34, SEED + 303, 3)), 0), 260000, (0.3, 0.85), 0.05, power=1.4, gap=2.2)
    steep = (slope(blur(h, 1.2)) > 0.5) & (h > 0.6) & (r["ramp"] < 0.02) & (r["base"] < -2) & (r["level"] < 0.02)
    foot = (r["rock"] > -14) & (r["rock"] < 3) & open_
    add("boulder", np.where(steep, np.where(r["rock"] > 6, 0.035, 0.16), 0) + np.where(foot, 0.14, 0), 200000, (0.35, 1.1), 0.35, power=2, gap=2.4)
    add("rocks", np.where(steep & (r["rock"] > 1), 0.06, 0) + np.where((r["skerry"] > 0.4) & (h > 0.3), 0.2, 0), 60000, (0.5, 1.2), 0.3, power=1.5, gap=5)
    add("stone", np.where((h > -0.2) & (h < 2.2) & flat, 0.20 * step(-0.1, 0.4, noise(x, z, 11, SEED + 304, 2)), 0) + np.where(foot, 0.25, 0), 200000, (0.2, 0.7), 0.05, power=2.2)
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
big.light = lambda height, sun=(-0.55, 0.62, -0.56), strong=1.0: 0.20 + 0.64 * direct(height, sun, strong)

# The pictures from above show ice as one colour. Here it gets what the game draws: plates with cracks, old leads frozen again, drifts of snow.
plain = big.from_above


def with_ice(w, height, tones, things, level, ice=None, **more):
    out = plain(w, height, tones, things, level, None, **more)
    if ice is None or level > 0.5:
        return out
    x, z = bend(w, SEED + 210, (50, 7), (14, 2.5))
    big_, _ = parcels(x, z, 34, SEED + 211)
    small_, who = parcels(x, z, 13, SEED + 212)
    drift = noise(w.x, w.z, 30, SEED + 213, 4, stretch=3.2, turn=24)
    snow = np.clip(0.55 + 0.6 * drift + 0.25 * (who - 0.5), 0, 1)[..., None]
    pic = np.array([112, 148, 166], np.float32) * (1 - snow) + np.array([206, 218, 226], np.float32) * snow
    old = step(0.30, 0.42, noise(w.x, w.z, 130, SEED + 214, 3) + 0.2 * drift)
    pic = mix(pic, np.array([124, 160, 178], np.float32), (0.55 * old * step(0.8, 0.2, snow[..., 0]))[..., None])
    pic = pic * (1 - 0.42 * step(1.9, 0.5, big_) - 0.20 * step(1.2, 0.3, small_) * step(-0.2, 0.3, drift))[..., None]
    pic = pic + (22 * step(1.6, 2.4, big_) * step(4.2, 2.8, big_) * step(0.0, 0.5, noise(w.x, w.z, 70, SEED + 215, 2)))[..., None]     # ridges where plates press against each other
    return mix(out.astype(np.float32), pic, ((height < 0) * ice)[..., None]).clip(0, 255).astype(np.uint8)


big.from_above = with_ice

if __name__ == "__main__":
    big.main(sys.modules[__name__])
