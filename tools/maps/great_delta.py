"""
Great Delta, a land of rivers in the monsoon. One broad river comes out of low hills in the north, breaks against the walls of an
old city and splits again and again, until its arms meet the sea between mud, mangrove and barrier beaches. Rice grows in
long strips at right angles to the water, villages stand on the banks that the river itself has built. At Ebb everybody drives
over flats and fords; at Flood the fields are a sea, and only banks, dyke roads and bridges carry tanks.
"""
import big
import check_big
import forts
from big import *
from land import *
from pack import KINDS, ROOT

NAME = "great-delta"
WIDE, HIGH = 2000, 1840
SEED = 907
LOOK = {"sun": [-52, -58], "sun_colour": "fff0d2", "sun_energy": 2.0, "sky_top": "5d89a6", "sky_horizon": "d9ddd0", "exposure": 0.92, "saturation": 1.02, "water": [1.45, 1.12, 0.84]}
# Start 1 earned a fifth more than the others by minute 10, starts 5, 7 and 8 the least. Three vents that hardly anybody used and
# some salvage lie near the weak starts now. docs/maps.md, "Fair starts in matches of four".
FAIRER = {
    "vents": {
        "Fish Pond Vent": (1649, 1179),
        "Palm Vent": (599, 259),
        "Marsh Vent": ("Village Vent", (739, 1539)),
        "North Ferry Vent": ("Estate Vent", (299, 1151)),
    },
    "salvage": [(1689, 1263), (1723, 905), (509, 351), (765, 427), (361, 939), (533, 1385), (637, 1665), (169, 1195), (1751, 365), (1557, 451), (1183, 1393), (1405, 1677)],
}
DECK, ROAD = 3.72, 3.66
DEEP_FORD, LOW = -1.15, 1.85        # at -1.15 m tanks still wade at Ebb and ships just pass; at 1.85 m the same is true at Flood, so there a dyke road crosses a canal

# ---- The water. Each arm: x, z and half its width, down to the sea ----
ARMS = {
    "main": [(700, -360, 62), (640, -230, 60), (690, -100, 54), (790, -20, 38), (826, 72, 23), (808, 150, 38), (742, 230, 50), (690, 320, 56), (700, 420, 58), (770, 505, 60), (862, 566, 60)],
    "great": [(862, 566, 60), (960, 598, 50), (1070, 606, 49), (1176, 652, 50), (1236, 750, 48), (1244, 860, 46), (1196, 965, 45), (1172, 1065, 46), (1216, 1160, 46), (1310, 1210, 45), (1400, 1232, 45), (1484, 1290, 44), (1580, 1366, 42), (1690, 1430, 44), (1772, 1520, 48), (1840, 1620, 58), (1950, 1710, 78), (2120, 1830, 120)],
    "south": [(1430, 1250, 28), (1452, 1330, 27), (1412, 1420, 27), (1402, 1510, 28), (1448, 1600, 30), (1440, 1700, 38), (1384, 1800, 54), (1350, 1960, 84)],
    "pass": [(1760, 1500, 26), (1830, 1482, 24), (1900, 1440, 28), (1990, 1426, 40), (2120, 1390, 70)],
    "east": [(1190, 672, 34), (1262, 640, 26), (1330, 640, 24), (1396, 690, 25), (1448, 772, 27), (1532, 806, 28), (1604, 750, 28), (1668, 672, 30), (1756, 650, 32), (1836, 716, 34), (1902, 796, 42), (2010, 830, 62), (2160, 840, 100)],
    "stone": [(1500, -350, 11), (1510, -200, 12), (1446, -80, 13), (1402, 40, 14), (1424, 140, 16), (1386, 240, 20), (1392, 340, 20), (1452, 430, 20), (1440, 530, 21), (1392, 610, 22), (1412, 712, 24)],
    "hill": [(-350, 470, 11), (-200, 524, 13), (-70, 482, 14), (28, 529, 16), (90, 598, 17), (140, 636, 20), (216, 640, 22), (310, 604, 21), (396, 650, 23), (440, 746, 24), (520, 800, 25), (566, 890, 26)],
    "west": [(850, 580, 44), (786, 664, 34), (762, 806, 23), (680, 858, 31), (570, 890, 34), (500, 976, 34), (524, 1080, 34), (470, 1172, 34), (364, 1204, 34), (290, 1280, 35), (306, 1384, 37), (256, 1476, 42), (150, 1540, 54), (40, 1620, 78), (-90, 1740, 120)],
    "middle": [(516, 1070, 22), (590, 1112, 19), (650, 1106, 18), (712, 1102, 19), (771, 1151, 19), (808, 1244, 22), (752, 1336, 22), (764, 1432, 24), (850, 1500, 24), (912, 1586, 27), (886, 1690, 36), (900, 1810, 54), (950, 1980, 90)],
    "tide": [(1618, 962, 6), (1680, 950, 8), (1752, 944, 11), (1816, 990, 17), (1824, 1060, 24), (1846, 1112, 30), (1930, 1122, 36), (2060, 1142, 60)],
    "creek": [(1284, 1196, 12), (1220, 1262, 11), (1146, 1254, 10), (1096, 1318, 11), (1136, 1400, 12), (1112, 1486, 13), (1052, 1560, 15), (1076, 1650, 20), (1120, 1750, 34), (1130, 1900, 60)],
}
DEEP = {"main": 4.6, "great": 4.6, "south": 3.2, "pass": 3.0, "east": 3.4, "stone": 2.3, "hill": 2.4, "west": 3.8, "middle": 2.7, "creek": 0.7, "tide": 2.4}
# Old beds that the river has left: x, z, half the width.
BEDS = [[(1010, 260, 9), (1080, 300, 15), (1132, 372, 16), (1100, 448, 12), (1020, 470, 9)]]
REEDBEDS = [[(1606, 966, 9), (1530, 1010, 13), (1478, 990, 16), (1462, 930, 14), (1500, 880, 11), (1560, 866, 8)]]         # an older one, full of mud and reeds
# Lines that lie dry as low ground; the fields follow them too. The river ran here long ago.
GHOSTS = [[(330, 700), (380, 800), (340, 900), (240, 1000), (160, 1040), (100, 1140), (0, 1200), (-200, 1220)], [(1120, 180), (1180, 300), (1240, 400), (1200, 500), (1130, 560)], [(1560, 460), (1620, 560), (1560, 640)],
          [(900, 960), (880, 1040)], [(1330, 900), (1400, 960), (1420, 1060), (1360, 1140)], [(600, 1230), (560, 1300), (600, 1380), (660, 1370)]]
RIDGES = [[(20, 690), (96, 748), (120, 840), (84, 930), (10, 970), (-120, 940)], [(1640, 1290), (1700, 1330), (1790, 1340)], [(1580, 130), (1690, 150), (1800, 200), (1850, 290)]]        # banks of arms that are gone, still above the Flood
MOUNDS = [(58, 880, 30, 20, 0.6), (36, 1090, 26, 18, 2.0), (150, 700, 24, 16, 0.2), (424, 846, 26, 18, 1.2), (900, 440, 28, 18, 0.4), (1850, 236, 28, 20, 0.7), (1764, 1290, 28, 18, 0.4), (1000, 1552, 22, 15, 1.4), (1400, 880, 24, 16, 0.8), (1570, 330, 18, 13, 0.2), (1640, 1520, 26, 16, 0.6), (250, 800, 20, 14, 0.4), (960, 1010, 22, 14, 0.1)]       # villages on heaps of earth: x, z, half long, half wide, turn
PONDS = [[(436, 484), (500, 462), (556, 492), (566, 570), (556, 640), (506, 652), (466, 604)], [(1584, 1440), (1650, 1462), (1712, 1512), (1700, 1552), (1610, 1526)]]          # fish ponds
MARSH = [(104, 716), (170, 704), (226, 752), (300, 764), (358, 806), (346, 850), (276, 852), (250, 900), (272, 962), (214, 1000), (176, 930), (186, 866), (128, 812)]
ORCHARD = [(1034, 984), (1092, 992), (1100, 1066), (1046, 1086), (1010, 1040)]
SCOUR = [(1288, 1346, 30, 21, 0.7), (1262, 1322, 13, 9, 0.2)]           # here a dyke once broke, and the water dug itself a hole
ISLES = [(706, 372, 60, 15, 1.45, 2.6), (1146, 634, 54, 13, 0.45, 1.1), (1184, 1016, 62, 14, 1.75, 2.9), (70, 1606, 62, 13, 2.45, 0.5), (1890, 1662, 66, 17, 0.8, 0.6), (1404, 1770, 36, 9, 1.9, 0.4), (904, 1770, 38, 10, 1.5, 0.4), (1964, 1431, 34, 9, 2.95, 0.4), (1936, 815, 40, 10, 0.2, 0.4), (1796, 1558, 60, 16, 0.95, 1.4), (672, -160, 80, 20, 1.3, 3.0)]     # x, z, half long, half wide, turn, height

COAST = [(-340, 1330), (-220, 1376), (-110, 1350), (0, 1400), (70, 1440), (150, 1430), (214, 1500), (200, 1590), (250, 1640), (330, 1590), (420, 1580), (490, 1630), (580, 1606), (660, 1650), (750, 1630), (830, 1690), (920, 1700), (980, 1606), (1050, 1596), (1120, 1610), (1190, 1640),
         (1262, 1684), (1340, 1700), (1430, 1690), (1500, 1600), (1580, 1540), (1660, 1540), (1740, 1590), (1800, 1560), (1830, 1470), (1800, 1380), (1840, 1290), (1880, 1210), (1850, 1110), (1866, 1004), (1850, 920), (1900, 830), (1930, 730), (1890, 640), (1920, 540), (1890, 430), (1930, 320), (2010, 240), (2080, 120), (2060, 0), (2120, -120), (2260, -200), (2400, -190)]
# How far the banks of an arm run out into the sea: name, half the width of the land beside the water at the coast and at its end, x and z of the end.
TROUGH = [(-420, 1840, 50), (-220, 1752, 45), (-60, 1690, 40), (110, 1712, 26), (230, 1776, 20), (380, 1800, 17), (560, 1776, 18), (700, 1800, 18), (830, 1822, 20), (960, 1816, 22), (1090, 1827, 18), (1220, 1824, 17), (1310, 1816, 18), (1390, 1822, 22), (1500, 1792, 18), (1610, 1752, 18), (1740, 1778, 18), (1860, 1812, 22), (1960, 1760, 26), (1984, 1640, 20), (1940, 1560, 18), (1950, 1480, 20), (1984, 1400, 20), (1950, 1310, 18), (1908, 1220, 18), (1950, 1120, 20), (1984, 1010, 17), (1904, 928, 20), (1960, 836, 24), (2060, 760, 40), (2330, 700, 60)]      # deep at every tide: the way of the fleets around the delta
BAY = [(920, 1812, 26), (944, 1756, 26), (984, 1694, 27), (1048, 1656, 24), (1130, 1654, 17)]          # a deep bay, and a long spit of sand that nearly closes it
SPIT = [(1336, 1692, 10), (1262, 1706, 14), (1192, 1727, 15), (1124, 1752, 13), (1064, 1776, 11), (1020, 1786, 6)]
TOES = [("west", 40, 14, (90, 1580)), ("middle", 44, 14, (886, 1770)), ("south", 46, 12, (1402, 1790)), ("great", 60, 16, (1920, 1690)), ("pass", 46, 12, (1960, 1428)), ("east", 40, 12, (1960, 820)), ("creek", 34, 12, (1058, 1590))]
BARS = [[(430, 1734, 11), (520, 1712, 19), (610, 1734, 17), (680, 1758, 9)], [(1540, 1690, 10), (1610, 1664, 20), (1680, 1690, 17), (1720, 1730, 9)], [(1890, 1296, 8), (1904, 1344, 14), (1898, 1396, 9)],
        [(1960, 460, 10), (1986, 540, 20), (1976, 620, 16), (1994, 680, 8)], [(-120, 1490, 14), (-40, 1530, 16), (20, 1560, 10)], [(260, 1760, 8), (330, 1740, 13), (380, 1756, 8)]]
POLDER = [(858, 1096), (930, 1070), (1010, 1106), (1064, 1168), (1056, 1250), (1030, 1326), (960, 1372), (880, 1364), (842, 1290), (868, 1200)]
CITY = [(826, 760), (850, 702), (928, 684), (960, 664), (1082, 680), (1108, 718), (1152, 748), (1160, 850), (1118, 884), (1084, 922), (952, 934), (932, 912), (858, 900), (822, 842)]
STREETS = [[(824, 800), (880, 806), (930, 798), (984, 802), (1040, 792), (1100, 800), (1156, 798)], [(1018, 928), (1014, 880), (1022, 840), (1040, 792), (1032, 730), (1021, 672)], [(896, 906), (900, 868), (912, 800), (914, 742), (888, 706)],
           [(846, 846), (900, 868), (956, 874), (1014, 880), (1070, 884), (1114, 852)], [(860, 744), (914, 742), (966, 724), (1032, 730), (1088, 722), (1112, 752), (1108, 800), (1114, 852)], [(872, 746), (870, 806), (858, 852)]]
STAIR = [(428, 348), (441, 351), (455, 350)]
# Rows of houses outside the walls: along the roads to the gates, on heaps of earth, in the market town and at the ferry.
ROWS = [[(1012, 974), (1002, 1020), (1006, 1090)], [(878, 954), (790, 986), (720, 1012)], [(702, 640), (694, 730)], [(690, 790), (600, 778)], [(1292, 800), (1336, 780), (1332, 720)], [(1226, 1602), (1290, 1606), (1340, 1584)], [(1216, 1470), (1220, 1540)], [(1262, 1430), (1330, 1424)], [(1228, 1524), (1236, 1584)], [(1238, 1588), (1296, 1580)], [(1296, 1520), (1300, 1574)], [(590, 1440), (650, 1414), (716, 1430)], [(130, 470), (180, 434)], [(1756, 1622), (1700, 1560)], [(1560, 1470), (1640, 1500)], [(470, 1606), (560, 1622)]]
BAZAAR = [(1236, 1530), (1278, 1524), (1286, 1566), (1244, 1574)]           # the market of the market town
YARD = [(178, 592), (214, 570), (250, 572), (262, 562), (304, 566), (302, 594), (246, 606), (196, 614)]           # paved ground at the river landing
QUAYS = [[(808, 690), (794, 736), (784, 772)], [(1196, 842), (1186, 884)], [(256, 588), (292, 586)], [(1360, 1496), (1358, 1546)]]
SQUARES = [(976, 838, 20), (1072, 760, 16)]            # the market is a rectangle, see build(); by the eastern gate the garrison has its parade ground
ROCK = [(330, 304), (384, 276), (440, 292), (466, 340), (436, 382), (376, 388), (328, 354)]           # a limestone hill with a flat top
# Limestone: x, z, half long, half wide, turn, height
TOWERS = [(1536, 296, 40, 24, 0.5, 23), (1652, 196, 26, 18, 2.0, 19), (1652, 350, 15, 11, 0.3, 14), (1624, 1300, 18, 12, 1.2, 17), (298, 262, 20, 14, 0.8, 17), (110, 1010, 26, 16, 0.4, 20), (70, 1082, 13, 10, 1.0, 14), (640, 960, 18, 13, 2.2, 16), (1010, 1480, 17, 12, 0.9, 15),
          (-90, 940, 34, 22, 0.8, 24), (-160, 1080, 24, 16, 2.0, 19), (2080, 330, 26, 17, 0.4, 20), (2110, 440, 16, 11, 2.0, 15)]
HILLS = [[(-340, -340), (560, -340), (520, -160), (560, -20), (540, 60), (440, 110), (330, 120), (250, 190), (150, 260), (60, 300), (-20, 390), (-130, 420), (-340, 400)], [(800, -340), (850, -120), (900, 10), (900, 90), (980, 130), (1080, 90), (1180, 60), (1300, 30), (1370, -60), (1420, -160), (1440, -340)],
         [(1560, -340), (1560, -160), (1500, -20), (1540, 70), (1640, 100), (1750, 80), (1830, 110), (1900, 40), (1960, -60), (2020, -160), (2200, -340)]]

# Clockwise around the city, from the north-west.
STARTS = [
    dict(land=(630, 182), harbour=(738, 236), water=[(716, 196), (744, 190), (772, 214), (764, 262), (738, 286), (712, 270), (710, 232)], sea=(764, 494), front=(660, 132), ramps=[[(664, 150), (712, 122), (772, 96)], [(590, 250), (566, 304), (556, 366)], [(546, 180), (490, 172), (430, 196)]], shape=[(486, 116), (570, 60), (662, 64), (741, 95), (757, 174), (727, 247), (670, 322), (591, 360), (533, 318), (526, 243), (467, 193)], edge=26, high=4.8),
    dict(land=(1276, 186), harbour=(1380, 247), water=[(1360, 211), (1394, 203), (1406, 247), (1402, 289), (1368, 293), (1356, 251)], sea=(1392, 304), front=(1216, 214), ramps=[[(1330, 150), (1366, 110), (1404, 74)], [(1220, 200), (1160, 214), (1090, 222)], [(1300, 250), (1318, 310), (1320, 380)]], shape=[(1131, 154), (1225, 101), (1313, 81), (1383, 119), (1396, 196), (1363, 284), (1300, 275), (1232, 302), (1169, 331), (1119, 284), (1149, 214)], edge=30, high=6.0),
    dict(land=(1694, 536), harbour=(1716, 650), water=[(1678, 640), (1712, 622), (1756, 624), (1772, 656), (1734, 684), (1688, 680)], sea=(1776, 662), front=(1650, 510), ramps=[[(1690, 494), (1650, 458), (1610, 412)], [(1770, 480), (1784, 420), (1776, 350)], [(1680, 560), (1620, 582), (1556, 590)]], shape=[(1564, 504), (1655, 437), (1746, 443), (1836, 382), (1922, 430), (1926, 548), (1852, 635), (1720, 662), (1619, 636), (1556, 581)], edge=28, high=5.2),
    dict(land=(1690, 1076), harbour=(1806, 1096), water=[(1788, 1060), (1816, 1046), (1848, 1072), (1852, 1122), (1816, 1138), (1784, 1124)], sea=(1896, 1251), front=(1640, 1100), ramps=[[(1640, 1040), (1590, 1010), (1540, 984)], [(1650, 1130), (1606, 1158), (1552, 1164)], [(1740, 1020), (1752, 960), (1744, 884)]], shape=[(1538, 1028), (1614, 968), (1706, 987), (1773, 916), (1833, 959), (1838, 1080), (1791, 1187), (1706, 1189), (1630, 1249), (1560, 1201), (1576, 1111)], edge=22, high=5.6),
    dict(land=(1294, 1492), harbour=(1398, 1520), water=[(1374, 1488), (1400, 1476), (1426, 1500), (1426, 1550), (1398, 1564), (1372, 1546)], sea=(1440, 1676), front=(1250, 1460), ramps=[[(1240, 1480), (1200, 1440), (1160, 1396)], [(1310, 1440), (1332, 1380), (1336, 1320)], [(1260, 1580), (1210, 1596), (1150, 1600)]], shape=[(1225, 1379), (1324, 1348), (1404, 1384), (1416, 1477), (1395, 1591), (1337, 1688), (1244, 1675), (1209, 1585), (1138, 1549), (1156, 1446)], edge=20, high=4.7),
    dict(land=(668, 1496), harbour=(770, 1456), water=[(746, 1424), (776, 1416), (802, 1446), (798, 1486), (768, 1498), (744, 1482)], sea=(889, 1652), front=(616, 1470), ramps=[[(616, 1450), (586, 1404), (556, 1352)], [(690, 1430), (700, 1370), (692, 1300)], [(604, 1530), (550, 1546), (490, 1530)]], shape=[(532, 1425), (619, 1375), (703, 1388), (760, 1425), (755, 1499), (788, 1573), (730, 1615), (649, 1585), (582, 1617), (525, 1556), (553, 1486)], edge=24, high=5.0),
    dict(land=(300, 1086), harbour=(372, 1184), water=[(323, 1194), (357, 1162), (406, 1147), (428, 1179), (394, 1216), (340, 1225)], sea=(312, 1288), front=(350, 1040), ramps=[[(350, 1060), (396, 1026), (440, 990)], [(250, 1050), (222, 1000), (206, 940)], [(240, 1130), (184, 1160), (120, 1190)]], shape=[(164, 1057), (239, 998), (312, 1013), (378, 975), (423, 1029), (415, 1114), (360, 1164), (289, 1157), (228, 1193), (159, 1152)], edge=26, high=5.4),
    dict(land=(196, 512), harbour=(212, 622), water=[(174, 616), (204, 598), (244, 604), (254, 636), (214, 652), (176, 644)], sea=(290, 616), front=(240, 490), ramps=[[(244, 480), (290, 464), (344, 452)], [(150, 460), (134, 400), (150, 336)], [(130, 520), (84, 512), (40, 498)]], shape=[(52, 465), (141, 390), (229, 415), (316, 383), (346, 463), (313, 574), (244, 623), (163, 615), (103, 580), (54, 539)], edge=24, high=4.6),
]
# Banks of silt that only the Flood covers, for starts whose rivers have steep banks: a vent there is for tanks and for ships.
BANKS = [(638, 340, 18), (52, 540, 18), (1590, 650, 20)]
TIDAL = [(1590, 650), (638, 340), (52, 540), (1216, 350), (1156, 1592)]        # the few places where such a vent fits for starts 3, 1, 8, 2 and 5: no salvage there
# Old village mounds that no sea covers, for a second base: starts 4 and 6 have no other place for one. And two small ones for vents near start 3. x, z, radius
RISES = [(1535, 1135, 50), (687, 1326, 50), (1680, 262, 20), (1846, 300, 20)]
OPEN = 114       # m around each command where neither woods nor villages stand, so that the base can grow
# What each base stands on, and the lanes that people use there.
GROUND = ["gardens", "tea", "dune", "clearing", "town", "bricks", "orchard", "landing"]
LANES = [[[(430, 196), (490, 172), (546, 180), (562, 138), (620, 116), (664, 150), (712, 122), (772, 96)], [(546, 180), (560, 240), (566, 304), (556, 366)], [(664, 150), (704, 190), (716, 226)]], [[(1090, 222), (1160, 214), (1206, 252), (1270, 258), (1312, 300), (1320, 380)], [(1270, 258), (1334, 226), (1350, 176), (1334, 150), (1404, 74)]],
         [[(1610, 412), (1650, 458), (1640, 520), (1676, 566), (1620, 582), (1556, 590)], [(1640, 520), (1700, 478), (1762, 470), (1784, 420), (1776, 350)], [(1676, 566), (1720, 612)]], [[(1540, 984), (1590, 1010), (1640, 1030), (1696, 1024), (1740, 1020), (1752, 960), (1744, 884)], [(1640, 1030), (1626, 1096), (1650, 1130), (1606, 1158), (1552, 1164)], [(1650, 1130), (1716, 1134), (1780, 1104)]],
         [[(1160, 1396), (1200, 1440), (1242, 1476), (1292, 1446), (1332, 1380), (1336, 1320)], [(1242, 1476), (1234, 1540), (1260, 1580), (1210, 1596), (1150, 1600)], [(1260, 1580), (1330, 1572), (1378, 1526)]], [[(556, 1352), (586, 1404), (610, 1446), (676, 1438), (700, 1370), (692, 1300)], [(610, 1446), (592, 1496), (604, 1530), (550, 1546), (490, 1530)], [(676, 1438), (752, 1456)]],
         [[(440, 990), (396, 1026), (350, 1046), (288, 1034), (250, 1050), (222, 1000), (206, 940)], [(250, 1050), (214, 1100), (240, 1130), (184, 1160), (120, 1190)], [(350, 1046), (388, 1092), (374, 1168)]], [[(344, 452), (290, 464), (244, 462), (190, 444), (150, 460), (134, 400), (150, 336)], [(150, 460), (112, 502), (40, 498)], [(244, 462), (282, 520), (250, 572), (216, 600)]]]
BRIDGES = [("North Bridge", (798, 82), (854, 62)), ("West Gate Bridge", (736, 792), (788, 820)), ("Weir Bridge", (1318, 612), (1330, 668)), ("Rice Bridge", (642, 1080), (656, 1132)), ("Heron Bridge", (753, 1170), (789, 1132)), ("Creek Bridge", (1084, 1356), (1130, 1334)),
           ("Stone Bridge", (1376, 66), (1424, 54)), ("Hill Bridge", (46, 506), (10, 552)), ("Long Sluice", (862, 1208), (847, 1260))]
# Fords for tanks and ships alike, from bank to bank.
FORDS = [((650, 356), (784, 420)), ((1066, 540), (1022, 656)), ((1408, 486), (1506, 446)), ((1478, 700), (1424, 834)), ((1506, 744), (1580, 866)), ((1300, 770), (1180, 812)), ((1432, 1170), (1352, 1296)), ((446, 984), (560, 1002)), ((1742, 924), (1746, 968)), ((1368, 1396), (1474, 1446)), ((702, 1306), (812, 1362)),
         ((446, 1132), (474, 1240)), ((240, 1366), (370, 1312)), ((312, 556), (346, 668)), ((526, 906), (640, 940))]
# Canals, dug by hand: nearly straight, 10 m wide, tanks wade through them at Ebb.
CANALS = [[(424, 690), (590, 706), (738, 750)], [(768, 214), (890, 250), (1012, 262)], [(1022, 470), (990, 600)], [(1394, 350), (1272, 410), (1250, 520), (1258, 636)], [(1446, 520), (1548, 640), (1608, 748)], [(1244, 850), (1360, 880), (1474, 962)], [(690, 440), (640, 484), (622, 556), (600, 640), (556, 704)],
          [(1500, 1300), (1570, 1206), (1740, 1236), (1890, 1236)], [(846, 1498), (960, 1446), (1130, 1446)], [(356, 1206), (220, 1250), (60, 1330), (0, 1420)], [(316, 1410), (400, 1470), (540, 1620)], [(200, 640), (190, 760)], [(630, 880), (760, 990), (900, 1000), (1172, 1040)]]
MOAT = [(744, 850), (806, 912), (930, 964), (1086, 950), (1200, 896)]
# Low ground behind the banks, wet for most of the year: x, z, half long, half wide, turn.
SWAMPS = [(1330, 330, 26, 16, 0.3), (330, 380, 44, 26, 0.9), (486, 262, 54, 34, 2.4), (506, 346, 38, 24, 0.5), (1236, 372, 56, 34, 1.2), (1190, 452, 46, 30, 0.9), (1052, 168, 40, 24, 0.5), (66, 412, 40, 26, 0.3), (1120, 420, 60, 34, 1.2), (1590, 330, 50, 34, 0.6), (1404, 990, 56, 28, 0.3), (1600, 1290, 50, 26, 0.7), (1190, 1340, 40, 26, 1.4), (500, 1500, 46, 30, 0.6), (190, 1010, 50, 28, 2.8), (270, 380, 52, 30, 2.6), (640, 330, 40, 24, 1.3), (330, 900, 56, 34, 1.1), (900, 1010, 50, 24, 0.2)]
KEYS = [(1720, 1660, 44, 20, 0.9), (1880, 1540, 46, 18, 0.3), (1770, 1712, 48, 18, 0.8), (1520, 1756, 46, 18, 0.3), (780, 1740, 38, 17, 1.5), (180, 1630, 40, 14, 2.6), (60, 1520, 50, 16, 2.6), (330, 1680, 40, 15, 0.2)]
LAGOONS = [(470, 1590, 105, 30, 0.1), (1560, 1580, 86, 32, 2.8), (1836, 1262, 88, 26, 1.7), (1880, 990, 78, 24, 1.4), (40, 1372, 90, 26, 0.35), (1200, 1640, 66, 24, 0.1), (1892, 560, 84, 24, 1.7), (760, 1640, 50, 20, 0.5)]
LAKE = [(872, 1236, 15), (906, 1226, 16), (950, 1244, 30), (984, 1220, 26), (1004, 1180, 13)]
# Roads on dykes, dry at every tide, and tracks that only follow the ground.
DYKES = [[(740, 112), (770, 94), (798, 82)], [(854, 62), (930, 110), (1010, 190), (1090, 222)], [(556, 366), (566, 410), (626, 470), (668, 560), (706, 640), (694, 730), (736, 792)], [(344, 452), (400, 440), (470, 420), (556, 366)], [(788, 820), (803, 813), (812, 801)], [(46, 506), (60, 502)],
         [(900, 916), (880, 950), (790, 984), (700, 1016), (642, 1080)], [(656, 1132), (664, 1210), (690, 1280), (694, 1330)], [(1020, 938), (1014, 962), (1002, 1020), (1010, 1106)], [(1168, 802), (1150, 910), (1118, 990), (1110, 1080), (1150, 1180), (1230, 1222), (1330, 1290), (1336, 1370)], [(1318, 612), (1240, 560), (1160, 470), (1136, 340), (1090, 222)], [(1330, 668), (1330, 780), (1310, 900), (1262, 1010), (1290, 1096), (1340, 1040), (1420, 1014), (1492, 1040), (1522, 1110), (1552, 1164)],
         [(1376, 66), (1370, 100)], [(1424, 54), (1470, 110), (1474, 200), (1474, 300), (1488, 356), (1546, 396), (1612, 412)]]
LANE_DYKES = [[(486, 1352), (520, 1358), (556, 1352)], [(344, 452), (386, 540), (450, 620), (490, 720), (560, 776), (650, 770), (736, 792)], [(10, 552), (12, 640), (44, 800), (110, 940), (206, 940)], [(753, 1170), (720, 1230), (690, 1290)], [(789, 1132), (830, 1110), (858, 1096)], [(1056, 1290), (1060, 1334), (1084, 1356)],
         [(1130, 1334), (1166, 1352), (1160, 1396)], [(1110, 1080), (1064, 1168)], [(1318, 612), (1296, 550), (1304, 480), (1306, 416), (1320, 380)], [(1330, 700), (1400, 800), (1520, 870), (1640, 830), (1744, 884)], [(1612, 412), (1640, 470), (1606, 530), (1556, 590)], [(1474, 200), (1560, 180), (1680, 280), (1776, 350)],
         [(858, 1096), (930, 1070), (1010, 1106), (1064, 1168), (1056, 1250), (1056, 1290), (1010, 1340), (960, 1372), (880, 1364), (838, 1300), (847, 1260)], [(862, 1208), (866, 1150), (858, 1096)], [(556, 1352), (616, 1318), (690, 1290)]]          # narrow ones, with a road of earth
TRACKS = [[(200, 950), (300, 800), (330, 668)], [(330, 556), (300, 480)], [(446, 1132), (410, 1030)], [(440, 990), (446, 984)], [(560, 1002), (640, 990), (700, 1016)], [(456, 1246), (540, 1330)], [(1066, 540), (1090, 480), (1160, 440)], [(612, 956), (700, 940), (842, 900)], [(369, 372), (346, 410), (344, 452)], [(1508, 464), (1580, 440), (1612, 412)], [(1300, 770), (1400, 940), (1540, 984)], [(1200, 1440), (1000, 1420), (812, 1344)], [(456, 1246), (430, 1296)],
          [(650, 356), (566, 380)], [(784, 420), (860, 390), (900, 436), (980, 420)], [(140, 1190), (20, 1240), (-200, 1290)], [(500, 1530), (400, 1480), (330, 1400)], [(1466, 1362), (1490, 1420), (1472, 1430)], [(1370, 1412), (1350, 1400)]]


def lengths(c):
    return np.concatenate([[0], np.cumsum(np.hypot(*np.diff(c[:, :2], axis=0).T))])


def wander(points, seed, calm, gap=5.0, far=9.0):
    """A line drawn by hand gets the small turns of a real river. calm: places where it stays as drawn. More columns: metres along it and how it bends (-1 to 1, above 0 to the right)."""
    c = curve(points, gap)
    s = lengths(c)
    n = np.gradient(c[:, :2], axis=0)
    n = n[:, ::-1] * [-1, 1] / np.maximum(np.hypot(*n.T), 1e-6)[:, None]
    u = s[None].astype(np.float32)
    push = far * noise(u, u * 0 + seed * 3.7, 150, seed, 1)[0] + 0.5 * far * noise(u, u * 0 + 9.1, 52, seed + 3, 2)[0]
    quiet = np.min([np.hypot(c[:, 0] - a, c[:, 1] - b) for a, b in calm], axis=0) if calm else np.full(len(c), 999.0)
    push *= step(30, 110, quiet) * step(0, 60, s) * step(0, 60, s[-1] - s)
    c[:, :2] += n * push[:, None]
    t = np.unwrap(np.arctan2(np.gradient(c[:, 1]), np.gradient(c[:, 0])))
    turn = nd.gaussian_filter1d(np.gradient(t) / np.gradient(s), 7)
    c[:, 2] *= 1 + 0.13 * noise(u, u * 0 + 4.4, 120, seed + 5, 2)[0] * step(20, 60, quiet)
    return np.column_stack([c[:, :3], s, np.clip(turn * 130, -1, 1)])


def lens(x, z, px, pz, long, wide, turn):
    """1 in the middle of a drawn-out shape and 0 at its rim."""
    u, v = (x - px) * math.cos(turn) + (z - pz) * math.sin(turn), (z - pz) * math.cos(turn) - (x - px) * math.sin(turn)
    return 1 - np.hypot(u / long, v / (wide * (1 - 0.35 * np.clip(u / long, -1, 1))))


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    r = {}
    large, middle, small = noise(x, z, 170, SEED + 1, 3), noise(x, z, 46, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    quiet = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for _, a, b in BRIDGES] + [s["harbour"] for s in STARTS]
    arms = {k: wander(p, SEED + 11 * n, quiet, far=5 + p[len(p) // 2][2] * 0.12) for n, (k, p) in enumerate(ARMS.items())}
    fx, fz = bend(w, SEED + 20, (30, 3.0), (11, 1.6), (4, 0.7))

    # ---- The arms: deep at the outer bank of each bend, a bar of sand at the inner one ----
    river, bed, bars = np.full(w.shape, -999, np.float32), np.full(w.shape, 9, np.float32), np.zeros(w.shape, np.float32)
    guide, at, who, broad = np.full(w.shape, 9999, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    for n, (k, c) in enumerate(arms.items()):
        far, where, hand = near_line(fx, fz, c)
        half, long, turn = along(c, where, 2), along(c, where, 3), along(c, where, 4)
        inner = np.clip(hand * turn, -1, 1)
        half = half * (1 + 0.42 * np.clip(inner, 0, 1) - 0.06 * np.clip(-inner, 0, 1))
        t = far / np.maximum(half, 1)
        last = np.interp(long, [c[-1, 3] - 330, c[-1, 3] - 120], [1, 1 if k in ("main", "stone", "hill") else 0.45]) * np.clip(half / 15, 0.2, 1)      # it brings sand, and before the mouth it lies as high as the shelf
        deep = -DEEP[k] * last * step(1.0, 0.58, t) * (1 + 0.12 * middle)
        shoal = np.interp(t, [0, 0.34, 0.52, 0.62, 0.80, 1.0], [-9, -9, -1.5, -0.2, 0.75, 1.1]) + 0.22 * middle * step(0.5, 0.8, t)
        b = mix(deep, np.maximum(deep, shoal), np.clip(inner * 1.6 - 0.2, 0, 1)) if DEEP[k] > 1 else deep
        inside = half - far
        bars = np.maximum(bars, np.clip(inner * 1.6 - 0.2, 0, 1) * step(0.55, 0.75, t) * step(-3, 3, inside))
        bed = np.where(inside > -6, np.minimum(bed, b), bed)
        near = np.maximum(-inside, 0) + n * 0.01
        better = near < guide
        guide[better], at[better], who[better], broad[better] = near[better], long[better], (n + 0.5 * (hand > 0))[better], half[better]
        river = np.maximum(river, inside)
    r["bars"], r["lines"] = bars, arms
    old, oldbed = np.full(w.shape, -999, np.float32), np.zeros(w.shape, np.float32)
    for n, p in enumerate(BEDS + [[(*q, 5) for q in g] for g in GHOSTS]):
        c = wander(p, SEED + 300 + n, [], far=6)
        far, where, hand = near_line(fx, fz, c)
        inside = along(c, where, 2) * step(0, 8, where) * step(0, 8, len(c) - 1 - where) - far
        if n < len(BEDS):
            old = np.maximum(old, inside)
        else:
            oldbed = np.maximum(oldbed, step(-16, 5, inside))
        near = np.maximum(-inside, 0) + 14
        better = near < guide
        guide[better], at[better], who[better], broad[better] = near[better], along(c, where, 3)[better], (40 + n + 0.5 * (hand > 0))[better], 10
    reedbed = np.full(w.shape, -999, np.float32)
    for n, p in enumerate(REEDBEDS):
        c = wander(p, SEED + 340 + n, [], far=6)
        far, where, _ = near_line(fx, fz, c)
        reedbed = np.maximum(reedbed, along(c, where, 2) - far)
    ridge = np.minimum.reduce([near_line(fx + 14 * middle, fz + 14 * middle, curve(p, 5))[0] for p in RIDGES])
    mound = np.maximum.reduce([lens(fx + 5 * middle, fz + 5 * middle, *q) for q in MOUNDS])
    scour = np.maximum.reduce([lens(fx + 5 * middle, fz + 5 * middle, *q) for q in SCOUR])
    qx, qz = bend(w, SEED + 24, (60, 7), (20, 3))
    pond_ = np.maximum.reduce([area(qx, qz, p) for p in PONDS])
    marsh = area(qx + 12 * middle, qz + 12 * middle, MARSH)
    border, which = parcels(qx, qz * 1.35, 36, SEED + 25)
    r.update(river=river, old=np.maximum(old, scour * 20), guide=guide, at=at, who=who, reedbed=reedbed, ridge=ridge, mound=mound, ponds=pond_, marsh=marsh, border=border, which=which, orchard=area(qx, qz, ORCHARD))

    # ---- Land and sea ----
    bx, bz = bend(w, SEED + 30, (230, 46), (95, 26), (36, 11), (13, 4))
    land = area(bx, bz, COAST + [(2500, -600), (-600, -600)])
    for k, wide, thin, end in TOES:
        c = arms[k]
        stop = int(np.argmin(np.hypot(c[:, 0] - end[0], c[:, 1] - end[1])))
        far, where, _ = near_line(bx * 0.4 + x * 0.6, bz * 0.4 + z * 0.6, c[:stop + 1])
        half = along(c, where, 2) + np.interp(where, [stop - 60, stop - 6, stop], [wide, thin, thin * 0.4]) * (1 + 0.45 * noise(x, z, 60, SEED + 33, 2))
        land = np.maximum(land, half - far)
    away = -land
    shelf = np.clip(1 + 0.55 * noise(x, z, 260, SEED + 34, 2), 0.45, 2)
    height = np.interp(away / shelf, [-14, 0, 24, 62, 95, 150, 260], [1.3, 0.75, 0.36, -0.1, -0.9, -2.4, -4.6]) + (0.22 * middle + 0.10 * small) * step(4, 40, away) + 0.35 * large * step(30, 90, away)
    bar = np.full(w.shape, -999, np.float32)
    sx, sz = bend(w, SEED + 36, (60, 10), (20, 4), (7, 1.4))
    for p in BARS:
        c = curve(p)
        far, where, _ = near_line(sx, sz, c)
        bar = np.maximum(bar, along(c, where, 2) - far)
    dune = 2.4 + 1.5 * step(-0.2, 0.7, noise(x, z, 24, SEED + 37, 2)) + 0.15 * small
    height = np.maximum(height, np.interp(bar, [-60, -22, -4, 3, 11], [-9, -0.6, 0.7, 1.7, 0]) + step(3, 11, bar) * dune)

    # ---- The plain: each field at its own height, lower towards the sea ----
    inland = np.clip(land / 800, 0, 1) ** 0.8
    lots(w, r)
    low = mix(0.85, 2.15, inland) + 0.55 * (r["dice"] - 0.5) + 0.35 * large - 0.55 * oldbed
    levee = np.interp(guide / np.clip(broad / 34, 0.45, 1.35) / np.clip(1 + 0.75 * noise(x, z, 190, SEED + 44, 2), 0.45, 1.8), [0, 5, 14, 34, 62, 110], [0.75, 0.95, 1.0, 0.86, 0.42, 0])
    whole = step(0.62, 0.30, noise(x, z, 105, SEED + 40, 2) + 0.12 * middle)                    # here and there the river has broken through its bank
    crest = mix(1.9, 3.55, whole) + 0.22 * middle + 0.08 * small
    levee = levee * np.where(who < 40, 1, 0.55) * step(-6, 26, land)
    plain = mix(low, np.maximum(low, crest), levee)
    r["cut"] = r["cut"] * step(0.55, 0.3, levee) * step(14, 30, land)
    height = mix(height, plain - 0.8 * r["cut"], step(0, 34, land))
    height = mix(height, np.maximum(height, 3.45 + 0.25 * middle), step(17, 8, ridge) * step(0.42, 0.15, noise(x, z, 80, SEED + 45, 2)))
    pool = step(0.10, 0.35, noise(x, z, 32, SEED + 46, 3))
    height = mix(height, 0.75 + 0.35 * middle + 0.1 * small - 1.7 * pool, step(-6, 10, marsh))
    fish = (which < 0.8) * step(2.6, 5.0, border)
    height = mix(height, 2.0 - 2.5 * fish, step(-2, 3, pond_))
    height = mix(height, np.maximum(height, 3.75 + 0.1 * middle), step(-0.30, 0.22, mound))
    r["fish"], r["pool"] = fish * step(-2, 3, pond_), pool * step(-6, 10, marsh)
    fringe = np.clip(46 + 60 * noise(x, z, 150, SEED + 42, 2) + 24, 26, 150)
    swamp = np.maximum.reduce([lens(fx + 8 * middle, fz + 8 * middle, *q) for q in SWAMPS])
    height = mix(height, np.minimum(height, 1.05 + 0.25 * middle + 0.10 * small), step(-0.12, 0.25, swamp) * step(0.75, 0.55, levee))
    keys = np.maximum.reduce([lens(bx + 6 * small, bz + 6 * small, *q) for q in KEYS])
    height = np.maximum(height, mix(-3, 1.0 + 0.2 * middle, step(-0.5, 0.25, keys)))
    r.update(swamp=swamp, keys=keys)
    r.update(land=land, away=away, bar=bar, levee=levee, fringe=fringe, inland=inland)

    # ---- Hills in the north, cut by brooks; limestone that stands alone ----
    c = Coarse(w)
    hx, hz = c.x + 62 * noise(c.x, c.z, 210, SEED + 50, 3), c.z + 62 * noise(c.x, c.z, 210, SEED + 51, 3)
    hill = np.maximum.reduce([area(hx, hz, p) for p in HILLS])
    raw = np.interp(hill, [-60, 0, 60, 170, 300], [0, 2.5, 9, 16, 20]) + 5 * step(-10, 60, hill) * noise(c.x, c.z, 95, SEED + 52, 4)
    worn = erode(np.maximum(raw, 0.1), 34, strong=0.0034, creep=0.05, fill=0.6)
    hill, worn = finer(w, hill, 4), np.clip(finer(w, worn, 3), 0, 25)
    height = mix(height, smooth_max(height, 2.4 + worn * step(-70, 10, hill) + 0.12 * small, 1.2), step(-70, -30, hill))
    tower = np.zeros(w.shape, np.float32)
    tx, tz = bend(w, SEED + 60, (34, 9), (13, 4.4), (5, 1.6))
    for px, pz, long, wide, turn, top in TOWERS:
        q = lens(tx, tz, px, pz, long * 1.25, wide * 1.25, turn)
        tower = np.maximum(tower, 1.6 * step(-0.55, 0.05, q) * (0.6 + 0.8 * noise(x, z, 9, SEED + 67, 2)) + top * step(0.03, 0.34, q) ** 0.75 * (0.80 + 0.22 * noise(x, z, 15, SEED + 66, 2) + 0.16 * step(0.2, 0.8, q)))
    r.update(hill=hill, tower=tower)

    # ---- Water cuts into all of it ----
    wet = step(-4.5, 2.5, river + 1.2 * middle)
    height = mix(height, np.minimum(height, np.where(river > -6, bed, height)), wet)
    pond = step(-7, 4, old + middle)
    height = mix(height, np.minimum(height, -1.35 + 0.3 * middle), pond)
    height = mix(height, np.minimum(height, 0.35 + 0.45 * middle + 0.1 * small), step(-7, 5, reedbed))
    for px, pz, long, wide, turn, top in ISLES:
        q = lens(fx + 5 * middle, fz + 5 * small, px, pz, long, wide, turn)
        height = np.maximum(height, mix(-9, top, step(-0.25, 0.35, q)) + 0.25 * middle)
        r["bars"] = np.maximum(r["bars"], step(-0.2, 0.1, q) * (top < 2))
    height = np.where(tower > 0.15, np.maximum(height, np.maximum(height * 0.3, 0.2) + tower), height)
    # Lagoons behind the beaches and tidal creeks that drain flats and mangrove.
    lagoon = np.full(w.shape, -1, np.float32)
    lx, lz = bend(w, SEED + 90, (50, 13), (19, 6), (7, 2))
    for px, pz, long, wide, turn in LAGOONS:
        lagoon = np.maximum(lagoon, lens(lx, lz, px, pz, long, wide, turn))
    islets = step(0.25, 0.6, noise(x, z, 24, SEED + 92, 3))
    height = mix(height, np.minimum(height, mix(-1.5 + 0.3 * middle, 0.6, islets)), step(-0.15, 0.25, lagoon) * (1 - wet))
    open_ = (land > -90) & (land < fringe + 40) & (height > -0.6) & (river < -2) & (tower < 0.2) & (bar < -4)
    water = creeks(w, open_, (~open_) & (height < 0.1) & (land < 90), SEED + 8, wild=1.7, size=19)
    creek = carve(water, 260, 1.8, 1.0, power=0.40, most=7, soft=0.8) * step(-90, -40, land)
    height = height - 1.7 * creek * (height > -0.9)
    trough = curve(TROUGH)
    far, where, hand = near_line(fx + 16 * middle + 10 * large, fz + 16 * middle + 10 * large, trough)
    beyond = (hand > 0) & (where > 0.01) & (where < len(trough) - 1.01)                       # behind it the open sea begins
    height = mix(height, np.minimum(height, -2.3 + 0.2 * middle - 0.012 * np.minimum(far, 240) * beyond), np.where(beyond, step(0, 70, where) * step(len(trough), len(trough) - 40, where), step(2.4, 0.95, far / along(trough, where, 2))))
    far, where, _ = near_line(fx + 10 * middle, fz + 10 * middle, curve(BAY))
    height = mix(height, np.minimum(height, -2.2 + 0.2 * middle), step(2.0, 0.9, far / along(curve(BAY), where, 2)))
    c = curve(SPIT)
    far, where, _ = near_line(sx, sz, c)
    spit = along(c, where, 2) * (1 + 0.25 * middle) - far
    height = np.maximum(height, np.interp(spit, [-60, -20, -4, 3, 11], [-9, -0.8, 0.7, 1.7, 0]) + step(3, 11, spit) * dune)
    bar = np.maximum(bar, spit)
    r["bar"] = bar
    # What people have dug.
    jx, jz = bend(w, SEED + 35, (80, 2.0))
    dig = np.minimum.reduce([near_line(jx, jz, curve(p, 6))[0] for p in CANALS])
    moat = near_line(jx, jz, curve(MOAT, 6))[0]
    height = mix(height, np.minimum(height, -0.95 + 0.1 * small), step(7.5, 3.5, dig + 0.5 * small))
    height = mix(height, np.minimum(height, -1.8), step(14, 7.5, moat))
    ring = area(jx, jz, POLDER)
    lakes = curve(LAKE, 5)
    far, where, _ = near_line(fx + 4 * small, fz, lakes)
    mere = along(lakes, where, 2) + 3 * middle - far
    height = mix(height, np.where(ring > 0, 0.85 + 0.25 * (r["dice"] - 0.5) - 0.7 * r["cut"], height), step(2, 14, ring))
    height = mix(height, np.minimum(height, -1.75), step(-3, 4, mere))
    gate = near_line(x, z, np.array([(800, 1240), (880, 1236)], float))[0]
    height = mix(height, np.minimum(height, -1.9), step(19, 12, gate))
    r.update(dig=dig, moat=moat, ring=ring, mere=mere, lagoon=lagoon, creek=creek, gate=gate, outside=-w.outside + 300)
    rock = area(tx, tz, ROCK)
    height = np.where(rock > -9, np.maximum(height, mix(height, 9.8 + 0.2 * middle, step(-7, 1.5, rock + 6 * middle + 3 * small))), height)
    for way in ([(372, 352), (350, 392), (344, 452)], STAIR):
        c = curve(way, 2)
        far, where, _ = near_line(x, z, c)
        height = mix(height, mix(9.8, 3.0 if way is not STAIR else 1.2, step(0.12, 0.97, where / (len(c) - 1))), step(17, 9, far))
    r["rock"] = rock

    # ---- Bases, dyke roads, fords, bridges ----
    lines = lambda all_: np.minimum.reduce([near_line(jx, jz, curve(p, 5))[0] for p in all_])
    up = lambda p: next((line[1:2] for q in STARTS for line in q["ramps"] if math.dist(line[2], p) < 3), [])      # a road goes on up the ramp of a base
    broad_, thin_ = (lines([[*up(q[0]), *q, *up(q[-1])] for q in l]) for l in (DYKES, LANE_DYKES))
    r["dyke"], r["thin"], r["track"] = np.minimum(broad_, thin_ + 2.0), thin_ + 2.0 < broad_, np.minimum.reduce([near_line(qx + 12 * middle, qz + 12 * middle, curve(p, 5))[0] for p in TRACKS])
    quay = np.minimum.reduce([near_line(x, z, curve(p, 5))[0] for p in QUAYS])
    r["quay"], r["to_wall"] = quay, area(x, z, CITY, soft=False) * -1 + 20
    heap = step(13.5, 6.4, r["dyke"]) * step(1.5, -1.5, river) * step(20, 26, gate) * (rock < -4)
    raise_ = lambda height, on: mix(height, np.maximum(height * (r["dyke"] > 7) * (dig > 20), np.maximum(LOW + np.clip((dig - 9) * 0.16, 0, ROAD - LOW), blur(height, 9) * (r["hill"] > -20))), on)
    before = raise_(height, heap)
    height, b = homes(w, before, STARTS, SEED + 400)
    r.update(b)
    near = np.stack([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS])
    r["whose"] = np.where(near.min(0) < 190, near.argmin(0), -1).astype(np.int8)
    stairs = np.floor(height / 1.15) * 1.15 + 1.15 * step(0.62, 1.0, np.mod(height / 1.15, 1))
    height = np.where((r["whose"] == GROUND.index("tea")) & (b["top"] < 0.985) & (b["top"] > 0.01), mix(height, stairs, (1 - b["ramp"]) * step(1.0, 0.93, b["top"])), height)
    height = mix(height, np.minimum(height, before), np.maximum(step(0.5, -0.5, before) * (river > -7), step(0.2, -0.6, before) * (dig < 9)))         # the bank of the river stays where it is
    r["path"] = np.minimum.reduce([near_line(qx, qz, curve(p, 4))[0] for q in LANES for p in q])
    free = (1 - r["top"]) * (1 - r["ramp"]) * (1 - r["basin"])
    bank = heap * free
    height = raise_(height, bank)
    even = step(8, 4, r["track"]) * free * step(1.5, -1.5, river) * (1 - bank) * (height > 0.2) * (tower < 0.2) * (rock < -12)
    height = mix(height, blur(height, 6), even)
    height = np.where((quay < 11) & (r["to_wall"] > 8), mix(height, np.maximum(height, 3.4), step(10, 7, quay)), height)
    height = cross(w, r, height)
    r["rubble"], r["lawn"] = np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    built, walls, court, way, stone = np.zeros(w.shape, np.uint8), [], np.zeros(w.shape, bool), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    r["forts"], r["fort_rows"] = [], []
    for f in FORTS:
        got = forts.raise_fort(w, height, f)
        height = got["height"]
        built, court, way, stone = np.maximum(built, got["built"]), court | got["court"], np.maximum(way, got["way"]), np.maximum(stone, got["level"])
        r["forts"].append(got["plan"])
        r["fort_rows"] += got["things"]
        height = undercut(w, height, got, r["dyke"])
        r["rubble"], r["lawn"] = np.maximum(r["rubble"], got["rubble"]), np.maximum(r["lawn"], got["grass"])
        walls.append(got)
    height = benches(w, height, BANKS)
    for px, pz, radius in RISES:
        k = step(radius + 16, radius, np.hypot(x - px, z - pz) + 9 * noise(x, z, 60, SEED + 140, 3)) * step(-6, -14, river) * step(5, 11, dig) * (r["dyke"] > 7)
        height = np.maximum(height, mix(height, 4.0 + 0.15 * middle, k)).astype(np.float32)
    height = cross(w, r, height)
    r.update(to_fort=-to_edge(stone > 0.9), court_in=to_edge(court), way=way, stone=stone, breaches=[g["breaches"] for g in walls])
    lanes = np.minimum.reduce([near_line(jx, jz, curve(q, 3))[0] for q in STREETS])
    market = np.minimum(29 - np.abs(jx - 976 + 0.08 * (jz - 838)), 20 - np.abs(jz - 838 - 0.08 * (jx - 976)))
    parade = np.minimum(13 - np.abs(x - 1134), 30 - np.abs(z - 806))
    squares = np.maximum(market, 14 - np.maximum(np.abs(jx - 1072), np.abs(jz - 760)))
    r["street"] = np.minimum(lanes - 6, -squares)
    r["yard"] = np.minimum(np.minimum(r["street"], np.minimum(np.maximum(np.abs(x - 984), np.abs(z - 764)) - 17, -parade)), nd.distance_transform_edt(walls[0]["built"] == 0) * land_grid() - 7)      # where houses of the city may stand
    houses, more = village(w, r, height)
    more = more[:w.shape[0], :w.shape[1]]
    height = np.where(more > 0, nd.maximum_filter(np.where(more > 0, blur(np.maximum(height, 3.2), 3), -9), 3), height)
    r.update(houses=houses, built=np.maximum(built, more), near_house=blur((more > 0).astype(np.float32), 9))
    r.update(height=height.astype(np.float32), large=large, middle=middle, small=small, pond=pond, wet=wet, dyke_in=bank)
    plants(w, r)
    return w, r


def undercut(w, height, got, dyke):
    """Water has eaten the ground around the gap in a wall, so that tanks only come to its foot while the sea is out."""
    x, z = w.x, w.z
    (px, pz), (mx, mz) = got["breaches"][0], got["plan"]["middle"]
    wall = nd.distance_transform_edt(got["built"] == 0) * land_grid()
    # Which way the water comes from, how far behind the gap it still bites, and how far along the wall it goes.
    dx, dz, back, reach = {"Heron Rock": (px - mx, pz - mz, 34, 58), "Stone Ferry": (1.0, 0.2, 28, 118)}.get(got["plan"]["name"], (px - mx, pz - mz, 0, 38))
    outside = ~got["court"] & (got["built"] == 0) & (((x - px) * dx + (z - pz) * dz) / math.hypot(dx, dz) + 13 * noise(x, z, 24, SEED + 136, 3) + 5 * noise(x, z, 8, SEED + 137, 2) > -back) & (dyke > 14)
    far = np.hypot(x - px, z - pz) + 4 * noise(x, z, 20, SEED + 98, 2)
    if got["plan"]["name"] == "Heron Rock":                                          # there it is a stair of fallen stone, with cliffs right under the wall on both sides
        c = curve([(px, pz), *STAIR[1:]], 2)
        off, where, _ = near_line(x, z, c)
        height = np.where(outside & (far > 5), mix(height, np.minimum(height, 1.1), np.maximum(step(46, 34, off), step(reach + 8, reach, far))), height)
        return np.where(outside & (far > 5), mix(height, mix(9.6, 1.2, step(0.10, 0.95, where / (len(c) - 1))), step(12, 8, off)), height)
    return np.where(outside, mix(height, np.minimum(height, mix(4.3, 1.1, step(7, 21, far))), step(reach + 12, reach, far)), height)


def cross(w, r, height):
    """Fords and the ends of bridges, last of all, because a few centimetres count here."""
    x, z, r["ford"] = w.x, w.z, np.zeros(w.shape, np.float32)
    # Two bars of sand reach out from the banks. Between them stays a gap 36 m wide where ships pass and tanks wade.
    wx, wz = x + 6 * noise(x, z, 60, SEED + 95, 2) + 2 * noise(x, z, 17, SEED + 99, 2), z + 6 * noise(x, z, 60, SEED + 96, 2) + 2 * noise(x, z, 17, SEED + 94, 2)
    ragged, first = noise(x, z, 22, SEED + 97, 4), "gaps" not in r
    r["shoal"], r["rut"] = np.zeros(w.shape, np.float32), np.full(w.shape, 99, np.float32)
    if first:
        r["gaps"] = []
        for a, b in FORDS:                                                      # the gap lies where the river is deepest beside the ford
            long, t = math.dist(a, b), np.arange(0, math.dist(a, b), 1.0)
            c, s = (b[0] - a[0]) / long, (b[1] - a[1]) / long
            deep = np.max([pick(height, a[0] + c * t - s * q, a[1] + s * t + c * q) for q in (-34, -20, 20, 34)], axis=0)
            shore = pick(r["river"], a[0] + c * t, a[1] + s * t)                 # and never close to a bank
            r["gaps"].append(float(t[np.argmin(nd.uniform_filter1d(deep, 28, mode="nearest") + 0.0004 * np.abs(t - long / 2) + 0.2 * np.maximum(18 - shore, 0))]))
    for (a, b), gap in zip(FORDS, r["gaps"]):
        long = math.dist(a, b)
        c, s = (b[0] - a[0]) / long, (b[1] - a[1]) / long
        ends = step(0, 0.25, np.minimum(np.hypot(x - a[0], z - a[1]), np.hypot(x - b[0], z - b[1])) / long)
        ux, uz = mix(x, wx, ends) - a[0], mix(z, wz, ends) - a[1]
        u, v = ux * c + uz * s, uz * c - ux * s
        far, off = np.hypot(np.maximum(np.maximum(-u, u - long), 0), v), np.abs(u - gap)
        crest = np.interp(off, [18, 34, 62], [DEEP_FORD, 0.12, 0.38]) + 0.06 * np.sin(2 * np.pi * (u + 2.5 * ragged) / 5.5) * step(24, 30, off)
        out = np.maximum(-r["river"], 0)                                        # an easy way down to the water on both sides
        height = mix(height, np.minimum(height, 0.38 + 0.13 * out), step(24, 12, far) * (r["river"] > -26) * step(2, -1, r["river"]))
        wide = 24 + 24 * ragged + 9 * np.sign(v)                               # broad on the side from which the river brings the sand
        side = np.maximum(np.abs(v) - 11, 0)
        body = np.where(off > 20, crest - 0.05 * side + 0.28 * ragged * step(0, 8, side), -1.75)
        shoal = step(wide + 12, wide - 4, far)
        wet = r["river"] > -2
        height = np.where(wet, mix(height, np.maximum(height, body), shoal), height)
        height = np.where((np.abs(v) < 11) & (u > -4) & (u < long + 4) & (r["river"] > 1), crest, height)
        r["ford"], r["shoal"] = np.maximum(r["ford"], step(34, 20, far) * (r["river"] > -4)), np.maximum(r["shoal"], shoal * step(-3, 3, r["river"]))
        # Wheels have worn a way through both banks, about 45 m far.
        more = np.hypot(np.maximum(np.maximum(-45 - u, u - long - 45), 0), v + 3.5 * ragged)
        r["rut"] = np.minimum(r["rut"], more)
    for _, a, b in BRIDGES:
        long = math.hypot(b[0] - a[0], b[1] - a[1])
        c, s = (b[0] - a[0]) / long, (b[1] - a[1]) / long
        u, v = (x - (a[0] + b[0]) / 2) * c + (z - (a[1] + b[1]) / 2) * s, (z - (a[1] + b[1]) / 2) * c - (x - (a[0] + b[0]) / 2) * s
        over = np.abs(u) - long / 2
        land_ = step(-6, -1.5, over) * step(26, 10, over) * step(19, 10.5, np.abs(v))
        height = mix(height, ROAD, land_)
    return height


def lots(w, r):
    """
    Long strips at right angles to the nearest water, in rows one behind the other, with a ditch between the rows.
    dice: a number from 0 to 1 for each strip; block: one for each group of strips; seam and tier: metres to the border of the strip and of the row.
    """
    x, z = w.x, w.z
    who = r["who"]
    luck = lambda *v: np.mod(np.sin(sum(a * b for a, b in zip(v, (12.9898, 78.233, 37.719, 9.151)))) * 43758.5453, 1)
    scale = 0.62 + 1.0 * luck(np.floor(who * 2), np.floor(r["at"] / 420), 3.3)                       # long fields here, small ones there
    back = r["guide"] / scale + 9 * noise(x, z, 120, SEED + 70, 2) + 2.5 * noise(x, z, 30, SEED + 71, 2)
    rows = np.array([-99, 34, 112, 198, 282, 372, 470, 580, 720, 900, 5000], float)
    row = np.clip(np.searchsorted(rows, back), 1, len(rows) - 1)
    near = np.minimum(np.abs(back - rows[row - 1]), np.abs(back - rows[row]))
    block = np.floor(r["at"] / 118 + 0.37 * row + 0.21 * who)
    broad = (11 + 15 * luck(block, row, who) ** 1.5) * (0.5 + 0.5 * scale)
    u = r["at"] + 1.2 * noise(x, z, 24, SEED + 72, 2)
    strip = np.floor(u / broad)
    half = np.floor((back - rows[row - 1]) / (rows[row] - rows[row - 1]) * (1 + np.floor(2.4 * luck(strip, block, who, row))))
    r.update(dice=luck(strip, block + 7 * half, who, row).astype(np.float32), seam=np.minimum(np.mod(u, broad), broad - np.mod(u, broad)).astype(np.float32), block=luck(block, row * 3.1, who).astype(np.float32), tier=near.astype(np.float32),
             cut=step(3.4, 1.2, near).astype(np.float32))


# The city and five small forts. In "weak" stands how the tide helps.
FORTS = [
    dict(name="City of the Nine Arms", how="The river has undercut the northern wall. The foot of the gap lies dry at Ebb, right behind a ford.", style="delta", great=True, floor=4.5, corners=CITY, gates=[(13, 0.5), (9, 0.5), (6, 0.5), (11, 0.5)], breaches=[(3, 0.5)], inside=[], keep=(984, 764, 0.0), free=SQUARES, skirt=16, seed=5),
    dict(name="Heron Rock", kind="tower", how="A stair of fallen rock leads up from low fields that only the Ebb lays dry.", style="delta", great=False, floor=9.8, corners=[(352, 312), (398, 296), (440, 320), (436, 358), (390, 370), (348, 350)], gates=[(4, 0.5)], breaches=[(2, 0.4)], free=[(396, 334, 15)], keep=None, inside=None, skirt=5, seed=6),
    dict(name="Stone Ferry", kind="battery", to=(1470, 480), size=42, how="The wall by the ferry has slid down to the river, and the ford ends right before it.", style="delta", great=False, floor=4.3, corners=[(1346, 428), (1392, 424), (1402, 472), (1394, 524), (1348, 526)], gates=[(4, 0.5)], breaches=[(2, 0.5)], free=[(1370, 486, 15)], keep=None, inside=None, skirt=12, seed=7),
    dict(name="Fork Fort", kind="star", how="The river where its arms part has washed away the ground under the wall. At Ebb a ford ends there.", style="delta", great=False, floor=4.3, corners=[(1382, 1100), (1426, 1070), (1466, 1106), (1424, 1142)], gates=[(0, 0.5)], breaches=[(2, 0.6)], free=[(1424, 1106, 14)], keep=None, inside=None, skirt=12, seed=8),
    dict(name="Lotus Tower", kind="tower", how="The creek has taken the ground under the eastern wall. At Ebb one crosses its mud to the gap.", style="delta", great=False, floor=4.6, corners=[(946, 1486), (990, 1478), (1026, 1500), (1018, 1540), (975, 1550), (942, 1524)], gates=[(5, 0.5)], breaches=[(2, 0.5)], free=[(982, 1513, 15)], keep=None, inside=None, skirt=12, seed=9),
    dict(name="Mouth Fort", kind="ruin", how="The wall has slid towards the river. At Ebb the ford of the mouth ends before the gap.", style="delta", great=False, floor=4.3, corners=[(422, 1298), (464, 1292), (478, 1380), (434, 1390), (406, 1366), (400, 1322)], gates=[(1, 0.7), (0, 0.5)], breaches=[(4, 0.5)], free=[(440, 1340, 15)], keep=None, inside=None, skirt=12, seed=4),
]


def village(w, r, h):
    """
    Houses in bands on the banks of the arms, each with its face to the water, and rows of them along the streets of the city.
    Gives the rows for the view, and which cells they take: 2 nobody, 3 soldiers.
    """
    dice, out, built = np.random.default_rng(SEED + 5), [], np.zeros((HIGH // 2 + BEYOND, WIDE // 2 + BEYOND), np.uint8)
    cz, cx = np.mgrid[0:built.shape[0], 0:built.shape[1]] * 2 + 1.0 - BEYOND
    size = {k: forts.FOOT[k] for k in ("house-a", "house-b", "house-c", "farmhouse")}
    clear = np.minimum.reduce([r["rut"] - 9, -r["base"] - 10, r["dyke"] - 9, r["track"] - 5, -r["river"] - 9, r["dig"] - 9, r["moat"] - 16, -r["old"] - 8, (1 - r["ford"] - r["ramp"]) * 40 - 30, r["to_fort"] - 12, 60 - r["tower"] * 900, r["land"] - 45, r["outside"] - 0.0, (h - 1.7) * 30, r["gate"] - 30])
    near_ = np.minimum.reduce([r["rut"] - 9, r["dyke"] - 9, r["track"] - 5, r["path"] - 7, -r["river"] - 5, r["dig"] - 9, r["moat"] - 13, -r["old"] - 8, (1 - r["ford"] - r["ramp"]) * 40 - 14, r["to_fort"] - 10, (h - 2.6) * 30, r["gate"] - 24, r["quay"] - 11])
    town = np.minimum(r["court_in"] - 7, r["yard"] - 0.5)
    def put(name, px, pz, turn, inside, space=3.2):
        if min(math.dist((px, pz), q["land"]) for q in STARTS) < OPEN or min(math.dist((px, pz), q[:2]) - q[2] for q in RISES) < 10:
            return False
        u, v = forts.frame(turn, np.array([-8, 8, 8, -8, 0]) * 0.8 + px, np.array([-7, -7, 7, 7, 0]) * 0.8 + pz, 0, 0)
        if (pick(inside, np.array([-8, 8, 8, -8, 0]) * 0.8 + px, np.array([-7, -7, 7, 7, 0]) * 0.8 + pz) < 0).any():
            return False
        a, b = int((pz + BEYOND) // 2), int((px + BEYOND) // 2)
        part = np.s_[max(0, a - 10):a + 11, max(0, b - 10):b + 11]
        u, v = forts.frame(turn, cx[part], cz[part], px, pz)
        if name == "fishing-hut":
            mine, wide = (np.abs(u) < 4.4) & (np.abs(v) < 3.8), (np.abs(u) < 7.4) & (np.abs(v) < 6.8)
        else:
            mine, wide = forts.covers(name, u, v) > 0, forts.covers(name, u, v, more=space) > 0
        if (built[part][wide] > 0).any() or not mine.any():
            return False
        built[part][mine] = 2 if name in ("fishing-hut", "farmhouse", "water-tower") else 3
        out.append((name, px, pz, 1.25 if name == "fishing-hut" else 1.0, turn, 0.0))
        return True
    for name, c in r["lines"].items():
        n = np.gradient(c[:, :2], axis=0)
        n = n[:, ::-1] * [-1, 1] / np.maximum(np.hypot(*n.T), 1e-6)[:, None]
        for side in (-1, 1):
            s = dice.uniform(0, 80)
            while s < c[-1, 3]:
                end = s + dice.uniform(70, 230)
                rich = dice.random() < 0.62
                while s < end and s < c[-1, 3]:
                    k = min(len(c) - 1, int(np.searchsorted(c[:, 3], s)))
                    for row in range(3 if rich and dice.random() < 0.5 else 2):
                        off = c[k, 2] * (1 + 0.42 * np.clip(side * c[k, 4], 0, 1)) + 17 + row * 14 + dice.uniform(-2.5, 2.5)
                        px, pz = c[k, 0] + side * n[k, 0] * off, c[k, 1] + side * n[k, 1] * off
                        if rich and dice.random() < 0.8:
                            put(dice.choice(["fishing-hut", "farmhouse", "house-c", "house-a"], p=HOMES[quarter(px, pz)]), px, pz, math.atan2(-side * n[k, 0], -side * n[k, 1]) + dice.uniform(-0.2, 0.2), clear)
                    s += dice.uniform(11, 17)
                s += dice.uniform(30, 130) if rich else 0
    for line in ROWS:
        c = curve(line, 1.0)
        n = np.gradient(c[:, :2], axis=0)
        n = n[:, ::-1] * [-1, 1] / np.maximum(np.hypot(*n.T), 1e-6)[:, None]
        for side in (-1, 1):
            for row in range(2):
                k = int(dice.uniform(0, 9))
                while k < len(c):
                    off = 16 + row * 15 + dice.uniform(-1.5, 1.5)
                    if dice.random() < 0.8:
                        put(dice.choice(["house-a", "house-b", "house-c", "farmhouse", "fishing-hut"], p=[.18, .12, .22, .23, .25]), c[k, 0] + side * n[k, 0] * off, c[k, 1] + side * n[k, 1] * off, math.atan2(-side * n[k, 0], -side * n[k, 1]) + dice.uniform(-0.12, 0.12), near_)
                    k += int(dice.uniform(11, 19))
    for px, pz, long, wide, turn in MOUNDS:
        for _ in range(26):
            u, v = dice.uniform(-0.75, 0.75) * long, dice.uniform(-0.7, 0.7) * wide
            put(dice.choice(["fishing-hut", "farmhouse"], p=[.7, .3]), px + u * math.cos(turn) - v * math.sin(turn), pz + u * math.sin(turn) + v * math.cos(turn), turn + dice.uniform(-0.4, 0.4) + (math.pi if dice.random() < 0.5 else 0), near_)
    # The city: close together in the west, gardens in the north-east, long halls along the southern wall.
    for line in STREETS:
        c = curve(line, 1.0)
        n = np.gradient(c[:, :2], axis=0)
        n = n[:, ::-1] * [-1, 1] / np.maximum(np.hypot(*n.T), 1e-6)[:, None]
        for side in (-1, 1):
            for row in range(2):
                k = int(dice.uniform(0, 6))
                while k < len(c):
                    name = dice.choice(["house-a", "house-b", "house-c", "farmhouse"], p=[.27, .27, .36, .10])
                    off, wide = 12.8 + row * 13.4, {"house-a": 10, "house-b": 14, "house-c": 12, "farmhouse": 16}[name]
                    if dice.random() < 0.94 and put(name, c[k, 0] + side * n[k, 0] * off, c[k, 1] + side * n[k, 1] * off, math.atan2(-side * n[k, 0], -side * n[k, 1]), town, 0.6):
                        k += wide
                    else:
                        k += 1
    # Behind the rows the blocks fill up with more houses, wall to wall.
    for pz in np.arange(CITY[0][1] - 200, CITY[0][1] + 400, 3.0):
        for px in np.arange(780, 1190, 3.0):
            if pick(town, [px], [pz])[0] > 4 and pick(r["street"], [px], [pz])[0] < 46:
                put(dice.choice(["house-a", "house-b", "house-c", "farmhouse"], p=[.35, .2, .38, .07]), px, pz, 0.07 + math.pi / 2 * dice.integers(4), town, 0.6)
    return out, np.repeat(np.repeat(built, 2 // land_grid(), 0), 2 // land_grid(), 1)


def land_grid():
    return sys.modules["land"].GRID


def plants(w, r):
    """What grows where, each from 0 to 1, with room left for roads, bases, forts and houses."""
    x, z, h, land = w.x, w.z, r["height"], r["land"]
    middle, small = r["middle"], r["small"]
    clear = (r["rut"] > 9) & (r["base"] < -9) & (r["ramp"] < 0.05) & (r["dyke"] > 9.5) & (r["track"] > 5.5) & (r["to_fort"] > 15) & (r["built"] == 0) & (r["ford"] < 0.1) & (r["basin"] < 0.1) & (r["way"] < 0.05)
    dry = clear & (h > 1.6) & (r["river"] < -3) & (r["pond"] < 0.1) & (r["dig"] > 7) & (r["moat"] > 15)
    wood = np.maximum(step(-0.42, -0.22, noise(x, z, 95, SEED + 100, 3)) * step(-8, 14, r["hill"]), step(0.62, 0.70, noise(x, z, 105, SEED + 101, 3) + 0.25 * step(60, 10, nd.distance_transform_edt(r["tower"] < 0.3) * land_grid())) * (land > 90) * (r["ring"] < -6))
    foot = step(26, 9, nd.distance_transform_edt(r["tower"] < 1.0) * land_grid() + 9 * middle) * (r["tower"] < 1.0)                 # wood around the limestone
    ring = (r["whose"] == GROUND.index("clearing")) * (r["base"] > -30) * (r["base"] < 7) * step(-0.2, 0.0, noise(x, z, 40, SEED + 107, 2))        # and around the base that was cut out of it
    room = clear | (ring > 0) & (r["ramp"] < 0.05) & (r["dyke"] > 9.5) & (r["path"] > 9) & (r["built"] == 0) & (r["basin"] < 0.1) & (r["ford"] < 0.1) & (r["to_fort"] > 15)
    dry = dry & (r["fish"] < 0.01) & (r["ponds"] < -4) & (r["marsh"] < -3) & (r["quay"] > 12) & (r["orchard"] < 0)
    wood = np.maximum(wood * dry * (r["levee"] < 0.8), np.maximum(foot * dry, ring * room * (h > 1.9)))
    open_ = np.minimum.reduce([np.hypot(x - q["land"][0], z - q["land"][1]) for q in STARTS]) + 6 * middle > OPEN
    open_ &= np.minimum.reduce([np.hypot(x - a, z - b) - q for a, b, q in RISES]) > 12
    r["jungle"] = (wood * open_).astype(np.float32)
    grove = np.maximum.reduce([step(0.55, 0.75, r["levee"]) * step(0.02, 0.10, noise(x, z, 62, SEED + 102, 3)), step(0.012, 0.03, r["near_house"]), step(14, 11, r["ridge"]) * step(-0.1, 0.05, noise(x, z, 40, SEED + 108, 2)), step(-0.15, 0.1, r["mound"])])
    dry = dry | (r["orchard"] > 0) & clear & (h > 0.9)
    grove = np.maximum(grove, r["orchard"] > 0)
    r["grove"] = (grove * dry * open_ * (r["jungle"] < 0.2) * (r["hill"] < -6) * (r["court_in"] < -8) * step(10, 30, land)).astype(np.float32)
    grown = np.maximum(step(-20, -10, land) * step(r["fringe"] + 5, r["fringe"] - 4, land) * step(-0.30, -0.12, noise(x, z, 58, SEED + 103, 3)), step(-0.05, 0.1, r["keys"])) * (r["creek"] < 0.25) * (r["lagoon"] < -0.05)
    r["mangrove"] = (grown * clear * (h > -0.1) * (h < 2.0) * (r["river"] < -2) * (r["bar"] < -10) * (r["dig"] > 6)).astype(np.float32)
    edge = np.maximum.reduce([step(-9, -3, r["reedbed"]) * 1.0, step(-4, 6, r["marsh"]) * (r["pool"] < 0.5) * step(-0.2, 0.05, noise(x, z, 28, SEED + 109, 2)), step(-14, -7, r["old"]) * step(5, 0, r["old"]), step(-14, -5, r["mere"]) * step(5, 1, r["mere"]), step(-0.22, -0.02, r["lagoon"]) * (h > -0.5), step(-0.1, 0.05, r["swamp"]) * step(0.42, 0.25, r["swamp"]) * step(0.0, 0.25, noise(x, z, 30, SEED + 106, 2)), 0.8 * step(12, 8, r["dig"]) * step(4, 6, r["dig"]) * (noise(x, z, 40, SEED + 105, 1) > 0.15)])
    r["reeds"] = (edge * clear * (h > -0.8) * (h < 2.6) * (r["mangrove"] < 0.2) * (r["grove"] < 0.2) * step(-0.25, -0.05, noise(x, z, 17, SEED + 104, 2)) * (r["river"] < -4)).astype(np.float32)


# Each part of the delta lives on something else: middle, what it is. The nearest one counts.
QUARTERS = [(480, 560, "fish"), (640, 170, "garden"), (240, 300, "orchard"), (900, 330, "rice"), (1230, 400, "young"), (1580, 260, "palms"), (1730, 480, "palms"), (330, 640, "gold"), (90, 760, "rice"), (120, 1100, "rice"), (420, 880, "gold"), (560, 1270, "orchard"), (440, 1500, "young"), (960, 1220, "gold"), (700, 950, "garden"),
            (1040, 1010, "garden"), (1400, 900, "young"), (1600, 900, "palms"), (1680, 1260, "rice"), (1240, 1350, "gold"), (950, 1480, "palms"), (1600, 1480, "fish")]
CROPS = {"rice": ["66843a", "6f8c40", "5d7a38"], "young": ["75895a", "80935a", "6c7d62"], "gold": ["aa9e5a", "9c9654", "7e8e4a"], "garden": ["627c3c", "7c6c4c", "728a46"], "orchard": ["5f7438", "6a7c3e", "758246"], "palms": ["6c7e44", "7e8850", "8c8b58"], "fish": ["616f50", "6d7950", "7a8456"]}
HOMES = {"rice": [.35, .55, .10, 0], "young": [.55, .40, .05, 0], "gold": [.15, .70, .10, .05], "garden": [.15, .30, .30, .25], "orchard": [.35, .55, .05, .05], "palms": [.80, .20, 0, 0], "fish": [.95, .05, 0, 0]}          # fishing huts, farmhouses, two kinds of houses of brick


def quarter(px, pz):
    return min(QUARTERS, key=lambda q: math.dist(q[:2], (px, pz)))[2]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land, river = r["large"], r["middle"], r["small"], r["land"], r["river"]
    fine = noise(x, z, 3.6, SEED + 80, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    # Mud and silt that the river has brought: brown near the mouths, paler where waves have washed it.
    pic = lerp(c3("5b5340") * ones, c3("8f8262"), step(-3.0, 0.9, h + 0.7 * middle))
    pic = lerp(pic, c3("a89a76"), 0.55 * step(0.05, 0.55, noise(x, z, 70, SEED + 81, 4) + 0.3 * small) * step(-0.6, 0.3, h))
    pic = lerp(pic, c3("5f5a44"), 0.65 * step(0.15, 0.55, noise(x, z, 30, SEED + 82, 4)) * step(1.2, 0.2, h))
    pic = lerp(pic, c3("6d7446"), 0.35 * step(0.30, 0.60, noise(x, z, 48, SEED + 83, 4)) * step(0.2, 0.5, h))
    # Rice in every state: young, green, ripe, cut, under water, ploughed.
    names = list(CROPS)
    px, pz = x + 34 * noise(x, z, 130, SEED + 130, 2), z + 34 * noise(x, z, 130, SEED + 131, 2)
    where = np.argmin(np.stack([(px - a) ** 2 + (pz - b) ** 2 for a, b, _ in QUARTERS]), 0)
    r["quarter"] = np.array([names.index(q[2]) for q in QUARTERS], np.int8)[where]
    crops = np.stack([[colour(c) for c in CROPS[q]] for q in names])
    pick_ = np.where(r["block"] < 0.58, 0, np.where(r["block"] < 0.84, 1, 2))                                  # whole groups of strips stand alike
    crop = crops[r["quarter"], pick_] * (0.95 + 0.10 * r["dice"])[..., None]
    crop = crop * (1 + 0.06 * np.sin(r["at"] * 2 * np.pi / 2.2) + 0.09 * fine + 0.12 * middle + 0.10 * small + 0.12 * large)[..., None]
    crop = lerp(crop, c3("56602f"), 0.42 * step(1.3, 0.5, r["seam"]))
    crop = lerp(crop, c3("4d5a30"), 0.6 * step(6.0, 4.0, r["tier"]) * step(2.2, 3.4, r["tier"]))
    crop = lerp(crop, c3("353c26"), 0.85 * step(0.2, 0.7, r["cut"]))
    farm = step(10, 36, land + 8 * middle) * step(-0.35, 0.05, -r["hill"] / 60 + 0.0)
    pic = lerp(pic, crop, farm)
    marsh = lerp(c3("646b3c") * ones, c3("7f7b50"), 0.5 + 0.8 * middle)
    pic = lerp(pic, marsh, np.maximum(step(10, 36, land + 8 * middle) * step(76, 36, land + 34 * middle + 20 * large), step(-0.15, 0.15, r["swamp"]) * step(0.75, 0.55, r["levee"])) * 0.85)
    pic = lerp(pic, lerp(c3("566b32") * ones, c3("7b8546"), step(-0.5, 0.6, middle + 0.6 * small)), step(0.50, 0.75, r["levee"]) * step(5, 24, land) * 0.92)
    # Uplands: grass, tea and terraces that follow the slope.
    up = lerp(c3("5a7034") * ones, c3("8a8b4c"), step(-0.5, 0.7, middle + 0.5 * large))
    up = lerp(up, c3("4e6530"), 0.5 * step(0.35, 0.5, np.abs(np.mod(h * 0.9 + 0.2 * small, 1) - 0.5)) * step(3.5, 5, h))
    up = lerp(up, c3("96754c"), 0.5 * step(0.40, 0.62, noise(x, z, 38, SEED + 84, 4)))
    pic = lerp(pic, up * (1 + 0.10 * fine)[..., None], step(-22, 4, r["hill"] + 8 * middle))
    sand = lerp(c3("ad9d76") * ones, c3("cdbd94"), 0.5 + middle + 0.4 * small)
    pic = lerp(pic, sand, np.clip(r["bars"], 0, 1) * step(1.7, 0.9, h) * step(-1.0, 0.3, h))
    pic = lerp(pic, lerp(sand, c3("7f8650"), step(0.0, 0.5, middle + 0.5 * small) * step(5, 11, r["bar"])), step(-6, 3, r["bar"]))
    pic = lerp(pic, c3("454232"), 0.8 * step(0.15, 0.6, r["creek"]) * step(3.0, 2.0, h))
    banks = np.maximum(step(-6.5, -2.5, river + 0.8 * small) * step(3, 0, river), 0) * step(20, 40, land)
    pic = lerp(pic, c3("6b5c3f"), 0.75 * banks * (1 - np.clip(r["bars"], 0, 1)))
    water_side = np.maximum.reduce([step(-6, -1, r["old"]), step(8, 5, r["dig"]), step(15, 11, r["moat"]), step(-5, 0, r["mere"])])
    pic = lerp(pic, c3("564f38"), 0.8 * water_side * step(2.6, 1.4, h))
    # Ponds, marsh and orchard between the fields.
    green = lerp(c3("4f5a3c") * ones, c3("5f6b45"), 0.5 + middle + (r["which"] - 0.5)[...])
    pic = lerp(pic, lerp(c3("8a7a52") * ones, c3("6f7a42"), 0.5 + small + middle), step(-3, 2, r["ponds"]) * 0.9)
    pic = lerp(pic, green, 0.9 * r["fish"])
    wild = lerp(c3("5d6a35") * ones, c3("868250"), step(-0.5, 0.6, noise(x, z, 26, SEED + 86, 4)))
    pic = lerp(pic, lerp(wild, c3("4b4a34"), step(0.2, 0.7, r["pool"])), np.maximum(step(-9, 9, r["marsh"] + 10 * small), step(-8, 2, r["reedbed"] + 4 * small)) * 0.92)
    pic = lerp(pic, lerp(c3("5d7236") * ones, c3("83854a"), 0.5 + middle), step(-3, 2, r["orchard"]) * 0.8)
    # The ground of each base has its own use. It begins ragged, inside the slope, and the fields run up to it.
    # Its edge is the edge of fields that reach in more or less far, or it frays out like sand and grass do.
    whose, base = r["whose"], r["base"]
    lot = np.mod(r["dice"] * 7.31 + r["block"] * 3.7, 1)
    frayed = np.isin(whose, [GROUND.index("dune"), GROUND.index("clearing"), GROUND.index("tea")])
    wild_ = base - 20 + 34 * noise(x, z, 74, SEED + 132, 3) + 12 * noise(x, z, 19, SEED + 133, 3) + 3 * fine
    inner = np.where(frayed, step(-7, 9, wild_), step(-1.2, 1.2, base - 4 - 50 * lot ** 1.4 + 6 * middle + 1.5 * fine))
    grass = lerp(c3("5f7238") * ones, c3("8a8a4e"), step(-0.5, 0.7, large + 0.7 * middle))
    grass = grass * (0.93 + 0.14 * r["dice"])[..., None]
    grass = lerp(grass, c3("8f7c54"), 0.5 * step(0.12, 0.55, noise(x, z, 34, SEED + 85, 4) + 0.2 * small)) * (1 + 0.12 * fine + 0.08 * small)[..., None]
    worn = step(0.05, 0.45, noise(x, z, 52, SEED + 87, 4))
    soil = lerp(c3("8a6a49") * ones, c3("a3805a"), 0.5 + middle + 0.4 * small) * (1 + 0.10 * fine)[..., None]
    stripes = lambda size: 0.5 + 0.5 * np.sin(r["base"] * 2 * np.pi / size + 2.0 * middle)
    def use(name, look, how=1.0):
        nonlocal pic
        pic = lerp(pic, look, inner * how * (whose == GROUND.index(name)))
    use("gardens", crop, 0.55)                                                          # beds and orchards on the old bank go on over it
    use("gardens", grass, 0.55 * step(-0.1, 0.3, middle + 0.5 * large))
    rows_ = lerp(c3("3f5a2a") * ones, c3("7c8a4c"), step(0.55, 0.85, stripes(4.6)))
    pic = lerp(pic, rows_ * (1 + 0.1 * fine)[..., None], 0.9 * step(0.02, 0.10, r["top"]) * step(1.0, 0.85, r["ramp"] + 0.3) * (whose == GROUND.index("tea")) * step(34, 22, r["base"] + 10 * middle) * step(-0.35, -0.1, noise(x, z, 60, SEED + 134, 2)))
    use("tea", grass, step(20, 34, r["base"] + 10 * middle))
    crest = noise(x, z, 40, SEED + 88, 4, stretch=4.5, turn=64) + 0.25 * large                               # old beach ridges, one behind the other: sand on top, grass between
    dunes = lerp(lerp(c3("6f7d44") * ones, c3("87874f"), 0.5 + middle), lerp(c3("b0a176") * ones, c3("9b9164"), 0.5 + small), 0.85 * step(-0.06, 0.26, crest))
    use("dune", dunes * (1 + 0.07 * fine)[..., None])
    use("clearing", lerp(soil, grass, 1 - 0.75 * worn))
    trodden = lerp(c3("8d7d5e") * ones, c3("a4936e"), 0.5 + middle + 0.5 * small) * (1 + 0.10 * fine)[..., None]
    use("town", lerp(lerp(grass, crop, lot > 0.72), trodden, np.maximum((np.mod(lot * 5.3, 1) < 0.42) * 0.9, step(13, 6, r["path"] + 5 * middle + 3 * small))))
    bazaar = area(x + 1.5 * small, z + 1.5 * small, BAZAAR, soft=False)
    pic = lerp(pic, lerp(c3("857f70") * ones, c3("9c9482"), 0.5 + small + 0.4 * fine), 0.92 * step(-0.6, 0.6, bazaar))
    clay = lerp(c3("86604a") * ones, c3("a28662"), 0.5 + middle + 0.5 * small)
    drying = (np.mod(x * 0.94 + z * 0.34, 7.0) < 3.2) & (np.mod(z * 0.94 - x * 0.34, 26.0) < 20)
    use("bricks", lerp(lerp(grass, clay, 0.35 + 0.65 * worn), c3("7a5644"), 0.6 * drying * step(0.1, 0.3, noise(x, z, 60, SEED + 90, 1))))
    bed = (np.mod(x * 0.8 - z * 0.6, 8.0) < 2.2) * step(0.0, 0.15, noise(x, z, 60, SEED + 91, 2))
    use("orchard", lerp(grass, c3("46582a"), 0.55 * bed))
    hard = lerp(c3("8c8574") * ones, c3("a49b84"), 0.5 + middle + 0.4 * small)
    use("landing", lerp(grass, trodden, step(11, 4, r["path"] + 5 * middle + 3 * small)))
    yard = area(x + 1.5 * small, z + 1.5 * small, YARD, soft=False)
    pic = lerp(pic, hard, 0.92 * step(-0.6, 0.6, yard) * (h > 2.5))
    # Under the trees it is dark.
    pic = lerp(pic, c3("2b391d"), 0.80 * r["jungle"])
    pic = lerp(pic, c3("44512a"), 0.60 * r["grove"])
    pic = lerp(pic, c3("39402a"), 0.75 * r["mangrove"])
    pic = lerp(pic, c3("5b6334"), 0.75 * r["reeds"])
    # People: villages, streets, roads on the dykes, tracks.
    dust = lerp(c3("8c7a58") * ones, c3("a8946c"), step(-0.5, 0.6, middle + 0.6 * small))
    pic = lerp(pic, dust, 0.75 * step(0.05, 0.16, r["near_house"] + 0.02 * fine))
    court = step(-7, -3, r["court_in"]) * (r["to_fort"] < 8)
    pic = lerp(pic, lerp(c3("85806f") * ones, c3("a09884"), 0.5 + small), 0.92 * step(10.5, 8.5, r["quay"] + 0.4 * fine) * (h > 2.2))
    wave = 0.5 + 0.5 * np.sin(2 * np.pi * (x * 0.55 + z * 0.83 + 3.0 * middle + 1.2 * small) / 3.4)
    bar_ = lerp(lerp(c3("8f8058") * ones, c3("cabb90"), step(-0.7, 0.25, h + 0.15 * small)), c3("8a7a55"), 0.45 * wave * step(-0.9, -0.2, h))
    pic = lerp(pic, bar_, 0.95 * r["shoal"])
    lanes = step(6.5, 4.0, r["rut"] + 0.8 * fine) * (r["to_fort"] > 2) * (r["dyke"] > 6)                # the ways down to the fords, with two ruts
    pic = lerp(pic, lerp(c3("957a54") * ones, c3("b09a70"), 0.5 + small), 0.85 * lanes * step(-1.3, -0.9, h))
    pic = lerp(pic, c3("6a5439"), 0.6 * step(1.0, 0.4, np.abs(r["rut"] - 1.9 + 0.2 * fine)) * lanes * step(-0.6, -0.2, h))
    pic = lerp(pic, lerp(c3("8f8062") * ones, c3("ab9a76"), step(-0.5, 0.6, middle + 0.6 * small)), court)
    pic = lerp(pic, lerp(c3("7d7768") * ones, c3("979080"), 0.5 + small), 0.9 * step(1.0, -1.0, r["street"] + 0.5 * fine) * court)
    pic = lerp(pic, lerp(c3("5b6f38") * ones, c3("7d8449"), 0.5 + small + middle), 0.85 * r["lawn"])
    tar = step(4.6, 3.7, r["dyke"] + 0.35 * fine) * (river < -1) * (r["top"] < 0.9) * (r["ramp"] < 0.6) * (r["to_fort"] > 2)
    pic = lerp(pic, c3("8b7a55"), 0.8 * step(8.6, 6.2, r["dyke"]) * (river < -1) * (r["top"] < 0.9) * (r["to_fort"] > 2))
    way_ = lerp(lerp(c3("837c6c") * ones, c3("9c917a"), step(-0.4, 0.7, middle + 0.5 * small)), lerp(c3("8a6f4c") * ones, c3("a48a62"), 0.5 + small), r["thin"])
    way_ = lerp(way_, c3("74783f"), 0.55 * r["thin"] * step(3.0, 2.3, r["dyke"] + 0.5 * fine))                 # grass between the ruts of the narrow roads
    pic = lerp(pic, way_, 0.92 * tar)
    tar = tar * ~r["thin"]
    earth = np.maximum.reduce([step(3.8, 2.4, r["track"] + 0.8 * fine) * (h > 0.2) * (river < -1) * (r["to_fort"] > 4), 0.85 * step(5.6, 3.2, r["path"] + 1.2 * fine + 2.5 * middle) * (r["court_in"] < 4), r["way"] * ~((r["court_in"] > 3) & (np.abs(x - 990) < 180) & (np.abs(z - 806) < 130))])          # inside the city there are streets instead
    pic = lerp(pic, lerp(c3("957a54") * ones, c3("ae9468"), 0.5 + small), 0.85 * earth * (1 - tar))
    heap = step(0.25, 0.65, r["rubble"] + 0.25 * fine)                                    # bricks of the wall, dark red to pale
    pic = lerp(pic, lerp(lerp(c3("6e4333") * ones, c3("a98a74"), step(-0.4, 0.6, fine)), c3("8f5a44"), step(0.1, 0.5, small)), 0.9 * heap)
    # Limestone: grey and white with ochre streaks and a cap of jungle; red earth on steep banks.
    lean = slope(blur(h, 0.8))
    lime = np.maximum(step(0.4, 1.5, r["tower"]), step(-8, -3, r["rock"]))
    steep = step(0.55, 1.0, lean + 0.12 * fine) * step(0.8, 1.6, h) * (1 - 0.9 * r["jungle"])
    rock = lerp(c3("8d877b") * ones, c3("bdb6a6"), 0.5 + 0.8 * noise(x, z, 5, SEED + 28, 3))
    rock = lerp(rock, c3("94704c"), 0.5 * step(0.2, 0.6, noise(x, z, 9, SEED + 29, 2)))
    pic = lerp(pic, lerp(lerp(c3("8a6a48") * ones, c3("715c42"), 0.5 + middle), rock, lime), 0.92 * steep)
    pic = lerp(pic, c3("30431f"), step(0.4, 1.5, r["tower"]) * (1 - steep) * 0.9)
    grey = pic.mean(-1, keepdims=True)
    pic = (grey + 0.86 * (pic - grey)) * (0.96 + 0.05 * fine)[..., None]        # the monsoon air takes some of the colour
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep, farm=farm, tar=np.maximum(tar, step(1, -1, r["street"]) * court), dust=np.maximum(0.8 * step(0.05, 0.16, r["near_house"]), court), earth=earth, lime=lime)


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h, land = cells(r["height"], w), share(r["land"])
    kind = np.full(h.shape, KINDS.index("mud"), np.uint8)
    def lay(name, where):
        kind[where] = KINDS.index(name)
    lay("sand", (h < -1.0) | (share(r["bars"]) > 0.5) | (share(r["bar"]) > -8))
    lay("quicksand", (land < -26) & (h > -0.5) & (h < 0.6) & (share(noise(w.x, w.z, 34, SEED + 110, 2)) > 0.52) & (share(r["bar"]) < -20) & (share(r["creek"]) < 0.1))
    lay("farm", (land > 20) & (h > 0.1) & (share(r["river"]) < -5))
    lay("grass", ((share(r["levee"]) > 0.6) & (land > 14) & (h > 1.5)) | (share(r["hill"]) > -12) & (h > 1.0) | (share(r["top"]) > 0.5) | (share(r["rock"]) > -2))
    lay("sand", (share(r["top"]) > 0.6) & (cells(r["whose"].astype(np.float32), w, np.max) == GROUND.index("dune")))
    lay("mud", (share(r["marsh"]) > 0) | (share(r["reedbed"]) > -2) | (share(r["fish"]) > 0.5))
    for name in ("jungle", "grove", "mangrove", "reeds"):
        lay(name, share(r[name]) > 0.5)
    lay("road", ((share(r["dyke"]) < 6.2) & (share(r["river"]) < -1) & (h > 1.0)) | (np.minimum(share(r["track"]), share(r["rut"]) - 1.5) < 3.6) & (h > 0.42) & (share(r["to_fort"]) > 2) | (share(r["way"]) > 0.4) | (share(r["path"]) < 4.2))
    lay("plain", (share(r["court_in"]) > -1) & (share(r["stone"]) > 0.9))
    lay("road", (share(r["street"]) < 0) & (share(r["court_in"]) > 2))
    lay("rock", (share(r["tower"]) > 1.0) | (share(r["rock"]) > -9) & (share(r["rock"]) < -1) & (share(r["way"]) < 0.3) & (share(slope(r["height"])) > 0.5))
    lay("road", (share(r["quay"]) < 9) & (h > 2.2))
    lay("rock", share(r["rubble"]) > 0.5)
    built = cells(r["built"], w, np.max)
    for number, name in ((1, "wall"), (2, "block"), (3, "house")):
        lay(name, built == number)
    return h, kind


ABOUT = "A green delta in the monsoon. One river breaks on the walls of an old city and splits into a dozen arms between rice, mangrove and mud. At Ebb everybody fords; at Flood the fields are a sea, and only banks, dyke roads and nine bridges carry tanks."
LANDS = [["Rice fields", "Fast while they are dry. The Flood covers them and leaves mud for a minute; then ships sail over them."], ["Banks and dyke roads", "Dry at every tide. They carry tanks and stop ships."], ["Bridges and fords", "At Ebb tanks wade where the river is shallow. At Flood only bridges cross it, and fire breaks them."],
         ["The Long Sluice", "The bridge in the ring dyke. While it stands no ship gets into the polder."], ["Mangrove and reeds", "No tanks. Hovercraft and soldiers slip through and are hard to see."], ["City of the Nine Arms", "Walls that only soldiers climb. The river has broken the northern wall: at Ebb the way in lies dry."]]


def plan(w, r, h, kind):
    bridges = [{"name": n, "from": a, "to": b, "wide": 16, "deck": DECK} for n, a, b in BRIDGES]
    starts = [{**{k: s[k] for k in ("land", "sea", "harbour", "front")}, "landReach": 42, "seaReach": 24} for s in STARTS]
    rows = []
    for f, got, gaps in zip(FORTS, r["forts"], r["breaches"]):
        rows.append({**got, "weak": {"place": gaps[0], "opens": "Ebb", "how": f["how"]}})
    out = {"title": "Great Delta", "about": ABOUT, "starts": starts, "vents": [], "salvage": [], "forts": rows, "bridges": bridges, "lands": LANDS}
    out["vents"], out["salvage"] = riches(w, r, h, kind, out)
    guard_fronts(out, h, kind, least=34)
    fair_flats(out, h, kind, apart=0.045, wish={2: BANKS[2][:2]})
    return out


def riches(w, r, h, kind, plan_):
    """Places for vents and salvage that take every start equally long to reach, measured with the clock of the checker."""
    c = check_big
    m = c.Land(h, kind, plan_)
    lands, seas = [s["land"] for s in STARTS], [s["sea"] for s in STARTS]
    tank, ship = np.stack([m.drive(c.TANK, 0, p) for p in lands]), np.stack([m.drive(c.SHIP, 2, p) for p in seas])
    low, high = nd.minimum_filter(h, 7), nd.maximum_filter(h, 7)
    free = nd.minimum_filter((~m.barred[c.TANK] & ~m.barred[c.HOVER]).astype(np.uint8), 13) > 0
    level = nd.minimum_filter(m.level.astype(np.uint8), 7) > 0
    away = nd.minimum_filter((kind != KINDS.index("road")).astype(np.uint8), 9) > 0
    base = cells(r["base"], w)
    court = free & level & ~m.deck & (cells(r["court_in"], w) > 8)
    open_ = free & level & away & ~m.deck & (nd.maximum_filter(m.tall, 9) == 0) & (np.minimum(np.minimum(m.x, WIDE - m.x), np.minimum(m.z, HIGH - m.z)) > 26)
    calm = nd.maximum_filter(m.ramp.astype(np.uint8), 15) == 0
    rim = np.minimum(np.minimum(m.x, WIDE - m.x), np.minimum(m.z, HIGH - m.z)) > 24
    deep = rim & (nd.distance_transform_edt(m.never[c.SHIP]) * 2 > 13) & (nd.maximum_filter(m.barred[c.SHIP].astype(np.uint8), 15) == 0)
    yard = np.minimum.reduce([np.hypot(m.x - s["harbour"][0], m.z - s["harbour"][1]) for s in STARTS])
    ford = np.minimum.reduce([near_line(m.x, m.z, np.array(q, float))[0] for q in FORDS])      # an own vent of the ships at a ford belongs to whoever comes across
    fits = {"home": open_ & calm & (low > 3.1) & (base > 10), "field": open_ & (low > 0.95) & (base < -14), "flats": open_ & (low > -0.6) & (high < 1.75) & (base < -14), "sea": deep & (yard > 52) & (ford > 56)}
    # The site of an extractor lies on one side of the high water. A race for vents uses those that lie low, if they belong to nobody
    # or a whole group does: ships have to get there, and tanks at Ebb.
    dry_, low_lying = nd.minimum_filter(h, 7) > 1.95, nd.maximum_filter(h, 7) < 1.85
    tidal = low_lying & np.isfinite(tank.min(0)) & np.isfinite(ship.min(0))
    fits["field"] &= dry_ | low_lying
    grid = np.zeros(h.shape, bool)
    grid[1::3, 1::3] = True
    taken, vents, salvage = [s["front"] for s in STARTS], [], []
    def stands(ground, cell):
        footing = m.footing(c.EXTRACTOR, int(cell))
        return footing in {"home": ("Dry",), "sea": ("Deep",), "field": ("Dry", "Floods"), "flats": ("Floods",)}[ground] and m.site(c.EXTRACTOR, int(cell), [], water=footing == "Deep", legs=footing == "Floods") == "Fine"
    def choose(ground, name, low_, high_, many, gap, site=True):
        times = ship if ground == "sea" else tank
        found, rest = [], np.sort(times, axis=0)
        for n in range(len(STARTS)):
            ok = fits[ground] & grid & (times[n] >= low_) & (times[n] <= high_) & (rest[0] == times[n]) & (rest[1] > times[n] * {"sea": 1.05, "salvage": 1.12}.get(ground, 1.25))
            found.append(np.flatnonzero(ok))
        places = [[] for _ in STARTS]
        for turn in range(many):
            for q in taken:
                found = [f[np.hypot(m.x.flat[f] - q[0], m.z.flat[f] - q[1]) >= gap] for f in found]
            cost = lambda want: max(np.abs(times[n].flat[f] - want).min() if len(f) else 99 for n, f in enumerate(found)) + (0.02 * abs(want - (low_ + high_) / 2) if not turn else 0.02 * abs(want - high_))
            best = None
            for want in sorted(np.arange(low_, high_ + 0.1, 0.5), key=cost)[:40]:
                got = []
                for n, f in enumerate(found):
                    order = f[np.argsort(np.abs(times[n].flat[f] - want) + 0.004 * (np.arange(len(f)) * 37 % 101))][:160]
                    spot = next((q for q in order if all(math.dist((m.x.flat[q], m.z.flat[q]), (m.x.flat[o], m.z.flat[o])) >= gap for o in got) and (not site or stands(ground, q))), None)
                    if spot is None:
                        break
                    got.append(spot)
                if len(got) == len(found):
                    t = [times[n].flat[q] for n, q in enumerate(got)]
                    if best is None or max(t) - min(t) < best[0]:
                        best = max(t) - min(t), got
                    if best[0] < 1.2:
                        break
            if best is None or turn and best[0] > 3.5:              # a second choice that is less fair is none
                print(f"no fair place for {name} {turn + 1}")
                continue
            for n, q in enumerate(best[1]):
                places[n].append((float(m.x.flat[q]), float(m.z.flat[q])))
                taken.append(places[n][-1])
            print(f"{name} {turn + 1}: {' '.join(f'{times[n].flat[q]:.0f}' for n, q in enumerate(best[1]))} s")
        return places
    for ground, name, low_, high_, many in (("home", "Home Vent", 6, 11, 1), ("field", "Field Vent", 14, 30, 2), ("flats", "Mud Vent", 16, 40, 2), ("sea", "River Vent", 9, 26, 2)):
        for n, places in enumerate(choose(ground, name, low_, high_, many, 34 if ground == "flats" else 42)):
            vents.append({"name": f"{name} {n + 1}", "ground": ground, "start": n, "places": places})
    fits["salvage"] = nd.minimum_filter((~m.barred[c.TANK]).astype(np.uint8), 5) .astype(bool) & (low > -0.1) & (high < 1.8) & m.park & np.isfinite(tank.min(0)) & (rim) & (base < -20) & away & level
    for p in TIDAL:
        fits["salvage"] &= np.hypot(m.x - p[0], m.z - p[1]) > 48
    for name in ("first salvage", "second salvage"):
        for n, places in enumerate(choose("salvage", name, 22, 56, 2, 26, site=False)):
            salvage.append({"start": n, "places": places})
    for name, ground, *wanted in PRIZES:
        places = []
        for p in wanted:
            off = np.hypot(m.x - p[0], m.z - p[1])
            ok = fits[ground] & (dry_ | tidal) & (off < 110) if ground != "court" else court & (off < 60)
            for q in taken:
                ok &= np.hypot(m.x - q[0], m.z - q[1]) > 36
            order = np.flatnonzero(ok)
            for cell in order[np.argsort(off.flat[order])][:60]:
                if stands("field" if ground == "court" else ground, cell):
                    places.append((float(m.x.flat[cell]), float(m.z.flat[cell])))
                    taken.append(places[-1])
                    break
            else:
                print(f"no place for {name} near {p}")
        if places:
            vents.append({"name": name, "ground": "field" if ground == "court" else ground, "start": None, "places": places})
    return vents, salvage


# What belongs to nobody: name, kind of ground, places near which it lies.
PRIZES = [("Market Vent", "court", (1072, 760)), ("Citadel Vent", "court", (976, 838)), ("Polder Vent", "field", (940, 1130)), ("West Dyke Vent", "field", (110, 1290)), ("Heron Rock Vent", "court", (394, 334)), ("Stone Ferry Vent", "court", (1370, 486)), ("Fork Vent", "court", (1424, 1106)), ("Mouth Vent", "court", (440, 1340)),
          ("North Ferry Vent", "field", (890, 330)), ("East Arm Vent", "field", (1460, 880), (1400, 930)), ("Quarry Vent", "field", (1680, 262)), ("Fish Pond Vent", "field", (546, 444)), ("Lotus Vent", "court", (982, 1513)), ("Marsh Vent", "field", (130, 846)), ("Palm Vent", "field", (1846, 300)), ("Fish Station Vent", "flats", (1640, 1580), (1580, 1600))]


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("mud", step(-1.5, 0.2, r["height"]) * step(3, -8, r["bar"]) * (1 - 0.9 * np.clip(r["bars"], 0, 1)))
    lay("meadow", more["farm"])
    lay("soil", more["farm"] * np.maximum(step(0.3, 0.8, r["cut"]), 0.45 * (np.mod(r["dice"] * 7.7, 1) < 0.3)))
    lay("grass", np.maximum(step(0.5, 0.75, r["levee"]) * step(5, 24, r["land"]), np.maximum(step(-22, 4, r["hill"]), step(0.5, 0.8, r["top"]))))
    lay("jungle", 0.9 * np.maximum(r["jungle"], np.maximum(0.6 * r["mangrove"], more["lime"] * (r["tower"] > 0.4))))
    lay("soil", 0.8 * np.maximum(more["dust"], more["earth"]))
    lay("paving", more["tar"])
    lay("rock", np.maximum(more["steep"], step(0.25, 0.65, r["rubble"])))
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    all_ = [*r["fort_rows"], *r["houses"]]
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    lean = slope(blur(h, 1.5))
    inside, middle_ = w.outside < 10, r["middle"]
    add("jungle", np.where((lean < 0.9) & inside, 0.97 * (r["jungle"] > 0.5), 0), 200000, (0.8, 1.5), 0.5, gap=6.2)
    add("jungle", np.where((lean < 0.9) & ~inside & (w.outside < 318), 0.97 * (r["jungle"] > 0.5) * step(400, 60, w.outside), 0), 120000, (1.1, 1.8), 0.5, gap=9.5)
    add("mangrove", np.where((r["tower"] > 5) & (lean < 1.3), 0.9, 0), 160000, (0.6, 1.1), 0.9, gap=4.4)
    add("mangrove", np.where(w.outside < 160, 0.97 * (r["mangrove"] > 0.5), 0), 300000, (0.8, 1.5), 0.2, gap=4.6)
    add("palm", np.where(w.outside < 120, 0.85 * (r["grove"] > 0.5) * (r["orchard"] < 0), 0), 160000, (0.75, 1.25), 0.1, gap=6.0)
    add("jungle", np.where(w.outside < 120, 0.55 * (r["grove"] > 0.5) * step(0.0, 0.25, noise(x, z, 26, SEED + 120, 2)), 0), 90000, (0.55, 0.95), 0.4, gap=7.5)
    # Fallen stones around the gaps in the walls, quays with piers and goods, kilns, orchards.
    add("rocks", np.where(r["to_fort"] > 3, 0.5 * step(0.4, 0.7, r["rubble"]), 0), 200000, (0.18, 0.5), 0.3, power=2.0, gap=3.4)
    add("boulder", np.where(r["to_fort"] > 3, 0.7 * step(0.4, 0.7, r["rubble"]), 0), 200000, (0.25, 0.8), 0.3, power=2.0, gap=2.4)
    for (a, b), gap in zip(FORDS, r["gaps"]):
        long = math.dist(a, b)
        c, s = (b[0] - a[0]) / long, (b[1] - a[1]) / long
        for side in (-1, 1):
            for u in np.arange(-14, long + 15, 10.0):
                px, pz = a[0] + c * u - s * side * 12.5, a[1] + s * u + c * side * 12.5
                if abs(u - gap) > 17 and pick(r["dyke"], [px], [pz])[0] > 10 and pick(r["to_fort"], [px], [pz])[0] > 4:
                    put("mussel-poles", px, pz, 0.85, math.atan2(-s, c) + dice.uniform(-0.12, 0.12), 0.25)
                    if dice.random() < 0.6:
                        put("boulder", px - s * side * dice.uniform(2, 5), pz + c * side * dice.uniform(2, 5), dice.uniform(0.25, 0.5), dice.uniform(0, 6.28), 0.3)
    for line in QUAYS:
        c = curve(line, 1.0)
        for k in range(6, len(c) - 4, 15):
            tx, tz = c[min(k + 2, len(c) - 1), 0] - c[k - 2, 0], c[min(k + 2, len(c) - 1), 1] - c[k - 2, 1]
            side = max((1, -1), key=lambda q: -pick(h, [c[k, 0] - q * tz * 4], [c[k, 1] + q * tx * 4])[0])
            turn = math.atan2(-side * tz, side * tx)
            put("pier", c[k, 0] + math.sin(turn) * 17, c[k, 1] + math.cos(turn) * 17, 1.0, turn, 0.0)
            put("trawler" if k % 2 else "felucca", c[k, 0] + math.sin(turn) * 24 + math.cos(turn) * 7, c[k, 1] + math.cos(turn) * 24 - math.sin(turn) * 7, 0.9, turn + math.pi / 2, 0.0)
            put(dice.choice(["crates", "drums"]), c[k, 0] + math.sin(turn) * 3 + math.cos(turn) * 5, c[k, 1] + math.cos(turn) * 3 - math.sin(turn) * 5, 1.0, dice.uniform(0, 6.28), 0.0)
    yards = (r["base"] > 2) & (r["ramp"] < 0.1) & (r["path"] > 6) & (lean < 0.3) & (r["dyke"] > 9)
    whose = r["whose"]
    grid_ = (np.mod(x * 0.8 - z * 0.6, 8.0) < 2.2) & (np.mod(x * 0.6 + z * 0.8, 8.0) < 2.2) & (noise(x, z, 60, SEED + 91, 2) > 0.08)
    r["rim"] = rim_ = yards & (r["base"] < 16)
    add("palm", np.where(rim_ & grid_ & np.isin(whose, [GROUND.index("orchard"), GROUND.index("gardens")]), 0.9, 0) + np.where(grid_ & (r["orchard"] > 2) & (h > 0.9), 0.9, 0), 160000, (0.6, 0.85), 0.1, gap=6.5)
    add("shrub", np.where(rim_ & (whose == GROUND.index("dune")), 0.4 * step(0, 0.3, middle_), 0), 60000, (0.3, 0.6), 0.05, gap=4)
    add("stone", np.where(rim_ & np.isin(whose, [GROUND.index("clearing"), GROUND.index("bricks")]), 0.10, 0), 60000, (0.3, 0.8), 0.1, gap=5)
    for px, pz in ((596, 1560), (614, 1566), (562, 1464)):
        put("water-tower", px, pz, 0.8, 0.3, 0.0)
    garden = (r["court_in"] > 6) & (r["yard"] > 1.5) & (blur((r["built"] > 0).astype(np.float32), 1.5) < 0.02)
    add("palm", np.where(garden, 0.30, 0), 120000, (0.6, 0.95), 0.1, gap=6)
    add("jungle", np.where(garden, 0.12, 0), 120000, (0.45, 0.7), 0.4, gap=9)
    # Plantations: palms in the quarters of the palms, small round trees in the orchards, in rows and only on some of the fields.
    names, field = list(CROPS), (r["land"] > 60) & (h > 0.9) & (h < 3.0) & (r["levee"] < 0.55) & (r["hill"] < -12) & (r["ring"] < -8) & (r["to_fort"] > 14) & (r["base"] < -10) & (r["dyke"] > 9) & (r["track"] > 6) & (r["rut"] > 9) & (r["river"] < -6) & (r["dig"] > 7) & (r["marsh"] < -4) & (r["ponds"] < -4) & (r["swamp"] < -0.1) & (r["cut"] < 0.1) & (w.outside < 40)
    rows = lambda gap: (np.mod(r["at"], gap) < 2.4) & (np.mod(r["guide"] + 3 * middle_, gap) < 2.4)
    add("palm", np.where(field & rows(13.0) & (r["quarter"] == names.index("palms")) & (r["block"] < 0.7), 0.9, 0), 500000, (0.7, 1.0), 0.1, gap=8)
    add("jungle", np.where(field & rows(12.0) & (r["quarter"] == names.index("orchard")) & (r["block"] < 0.8), 0.9, 0), 500000, (0.36, 0.5), 0.25, gap=8)
    # Trees in rows on the borders of the fields, bushes on the rims of the bases, palms on the beaches.
    row = (np.abs(r["tier"] - 5.4) < 1.2) & (noise(x, z, 130, SEED + 121, 2) > 0.12) & (r["land"] > 60) & (r["levee"] < 0.5) & (r["hill"] < -12) & (r["ring"] < -8) & (r["to_fort"] > 14) & (r["base"] < -12) & (r["dyke"] > 9) & (r["track"] > 6) & (r["river"] < -6) & (r["dig"] > 7) & (w.outside < 60)
    r["row"] = row
    add("palm", np.where(row, 0.85, 0), 300000, (0.65, 1.05), 0.1, gap=9)
    rim = (r["base"] > 1) & (r["base"] < 9) & (r["ramp"] < 0.02) & (lean < 0.4) & (r["basin"] < 0.05) & (r["river"] < -4) & (r["dyke"] > 9) & (r["path"] > 6)
    add("shrub", np.where(rim, 0.35 * step(-0.1, 0.2, noise(x, z, 30, SEED + 122, 2)), 0), 90000, (0.3, 0.6), 0.05, gap=4)
    add("palm", np.where((r["bar"] > 7) & (h > 3.0), 0.35, 0), 60000, (0.7, 1.1), 0.1, gap=7)
    add("shrub", np.where((r["bar"] > 3) & (h > 2.2), 0.3, 0) + np.where((r["levee"] > 0.6) & (r["grove"] < 0.3) & (r["built"] == 0) & (r["dyke"] > 9) & (r["to_fort"] > 6) & (r["base"] < -8) & (r["river"] < -5) & (w.outside < 60), 0.05, 0), 110000, (0.2, 0.42), 0.03)
    add("reeds", np.where(w.outside < 40, 0.95 * (r["reeds"] > 0.5), 0), 420000, (0.9, 1.5), 0.15, gap=2.7)
    add("rocks", np.where((r["tower"] > 0.05) & (r["tower"] < 2) | (np.abs(r["rock"] + 7) < 2.5) & (r["way"] < 0.1) & (lean > 0.5), 0.5, 0), 90000, (0.3, 0.9), 0.2, power=2, gap=5)
    # Boats lie along the banks, piers before the villages.
    for name, c in r["lines"].items():
        n = np.gradient(c[:, :2], axis=0)
        n = n[:, ::-1] * [-1, 1] / np.maximum(np.hypot(*n.T), 1e-6)[:, None]
        for k in range(12, len(c) - 12, 13):
            side = dice.choice([-1, 1])
            px, pz = c[k, 0] + side * n[k, 0] * c[k, 2] * 0.55, c[k, 1] + side * n[k, 1] * c[k, 2] * 0.55
            if name != "creek" and dice.random() < 0.5 and pick(h, [px], [pz])[0] < -1.4 and pick(r["basin"], [px], [pz])[0] < 0.1 and pick(r["ford"], [px], [pz])[0] < 0.05 and min(math.dist((px, pz), a) for _, a, b in BRIDGES) > 60:
                put("felucca" if dice.random() < 0.6 else "trawler", px, pz, dice.uniform(0.7, 1.0), math.atan2(-n[k, 0], -n[k, 1]) + math.pi / 2 + dice.uniform(-0.2, 0.2), 0.0)
    put("shipwreck", 596, 1706, 1.4, 1.1, 1.0)
    put("shipwreck", 1640, 1700, 1.4, 1.1, 1.0)
    put("shipwreck", 180, 1690, 1.3, 2.4, 1.0)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
