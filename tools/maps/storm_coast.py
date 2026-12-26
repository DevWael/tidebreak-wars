"""
Storm Coast, the end of a wild Atlantic land in autumn, for four. The great waves come from the south-west. There they have torn
the land into cliffs of folded rock, stacks and narrow coves; in the lee lie a beach with dunes, a salt marsh and a drowned
valley with oak woods. In the middle of the bay stands an old sea fort on a tidal island. Its causeway is dry at Ebb and for half
of Rising, and its wall is broken where the storms hit it.
"""
import big
import forts
from big import *
from land import *
from pack import KINDS, ROOT

NAME = "storm-coast"
WIDE, HIGH = 1500, 1300
SEED = 1211
LOOK = {"sun": [-40, -52], "sun_colour": "ffe9cc", "sun_energy": 1.75, "sky_top": "64809a", "sky_horizon": "ccd3d2", "exposure": 0.92, "saturation": 0.96, "water": [0.96, 1.0, 0.98]}

# The line of the Flood: x, z, how wild the shore is (0 marsh and mud, 0.3 beach, 0.6 low rocks, 1 high cliffs), how muddy. The land lies on the left hand of the way.
COAST = [(836, -420, .5, 0), (808, -300, .5, 0), (806, -190, .7, 0), (850, -130, .7, 0), (906, -84, .6, 0), (1000, -80, .4, .1), (1064, -20, .3, .1), (1056, 56, .3, .1), (1000, 104, .3, .1), (952, 100, .3, .2), (890, 76, .3, .4), (846, 74, .2, .6), (812, 82, .2, .8), (790, 104, .1, 1), (766, 150, .2, 1), (762, 200, .1, 1), (722, 226, .1, 1), (690, 236, .2, 1), (670, 262, .2, 1),
         (706, 280, 0, 1), (748, 290, 0, 1), (766, 306, 0, 1), (738, 318, 0, 1), (696, 316, 0, 1), (660, 334, 0, 1), (610, 334, 0, 1), (582, 350, 0, 1), (534, 344, 0, 1), (506, 322, 0, 1), (472, 316, 0, 1), (438, 284, 0, 1), (414, 268, 0, 1), (440, 252, 0, 1), (478, 262, 0, 1), (504, 242, 0, 1), (512, 206, 0, 1), (534, 232, 0, 1), (566, 254, .1, 1), (594, 236, .3, 1), (598, 210, .3, 1),
         (626, 178, .3, 1), (658, 150, .3, .9), (652, 114, .4, .6), (664, 88, .5, .3), (640, 66, .8, 0), (612, 76, .8, 0), (592, 104, .9, 0), (554, 106, .9, 0), (520, 120, .8, 0), (496, 88, .8, 0), (464, 78, .9, 0), (438, 104, .8, 0), (416, 148, .7, 0), (384, 158, .8, 0), (368, 192, .7, 0), (364, 246, .6, 0), (356, 300, .5, 0), (328, 338, .4, 0), (288, 340, .5, 0),
         (258, 312, .7, 0), (254, 262, .8, 0), (230, 226, .9, 0), (204, 236, 1, 0), (178, 214, 1, 0), (152, 232, 1, 0), (158, 262, 1, 0), (132, 284, 1, 0), (138, 318, 1, 0), (170, 332, 1, 0), (162, 356, 1, 0), (128, 372, 1, 0), (120, 408, 1, 0), (148, 432, 1, 0), (132, 462, 1, 0), (140, 498, 1, 0), (174, 508, 1, 0), (190, 484, 1, 0), (204, 512, 1, 0), (194, 548, 1, 0), (222, 574, 1, 0), (262, 566, 1, 0),
         (280, 540, .9, 0), (306, 552, .9, 0), (328, 530, 1, 0), (356, 500, 1, 0), (390, 494, 1, 0), (412, 496, .4, 0), (430, 500, .5, 0), (450, 478, .5, 0), (486, 446, .3, .1), (528, 430, .3, .2), (572, 402, .3, .2), (622, 387, .4, 0), (652, 400, .5, 0), (682, 384, .3, 0), (728, 380, .3, 0), (774, 400, .5, 0), (802, 420, .5, 0), (836, 418, .3, .2), (866, 440, .3, .2),
         (904, 468, .3, 0), (930, 516, .3, 0), (938, 574, .3, 0), (926, 632, .3, 0), (902, 684, .25, .2), (856, 716, 0, .8), (872, 742, 0, 1), (834, 752, 0, 1), (804, 782, 0, 1), (770, 768, 0, 1), (734, 784, 0, 1), (702, 772, .1, .7), (662, 788, .2, .3), (626, 776, .3, 0), (590, 794, .4, 0), (554, 790, .7, 0), (528, 806, .8, 0), (490, 796, .9, 0), (462, 816, 1, 0), (470, 842, 1, 0), (430, 852, 1, 0),
         (396, 838, 1, 0), (378, 862, 1, 0), (400, 888, 1, 0), (366, 906, 1, 0), (358, 930, .9, 0), (388, 932, .7, 0), (422, 920, .5, 0), (464, 944, .4, 0), (468, 984, .5, 0), (438, 1008, .7, 0), (390, 1006, .9, 0), (354, 1022, 1, 0), (354, 1062, 1, 0), (392, 1072, 1, 0), (400, 1106, 1, 0), (444, 1128, 1, 0), (466, 1092, .9, 0), (500, 1102, 1, 0), (540, 1146, 1, 0), (574, 1118, .9, 0), (626, 1138, .8, 0), (680, 1108, .8, 0), (690, 1062, .6, 0), (692, 1030, .4, 0),
         (704, 1004, .3, .2), (716, 982, .2, .4), (728, 958, .2, .6), (722, 926, 0, 1), (692, 900, 0, 1), (706, 868, 0, 1), (750, 860, 0, 1), (786, 838, 0, 1), (830, 846, 0, 1), (874, 834, 0, 1), (914, 850, 0, 1), (926, 890, 0, 1), (936, 930, .1, .8), (938, 966, .3, .4), (962, 984, .4, .3), (988, 958, .3, .5), (1004, 900, .1, .9), (1008, 850, .1, .8), (1006, 798, .1, .8),
         (1030, 762, .2, .4), (1076, 748, .2, .7), (1118, 738, .1, 1), (1160, 716, .1, 1), (1180, 676, 0, 1), (1134, 648, 0, 1), (1106, 612, 0, 1), (1152, 596, 0, 1), (1184, 640, 0, 1), (1216, 660, .1, 1), (1240, 658, .1, 1), (1260, 640, .1, 1), (1250, 594, .1, 1), (1258, 556, .2, 1), (1250, 520, .1, 1), (1210, 496, 0, 1), (1192, 462, 0, 1), (1216, 420, 0, 1), (1270, 396, 0, 1), (1290, 366, 0, 1), (1312, 340, 0, 1), (1306, 304, 0, 1), (1326, 266, 0, 1), (1384, 256, 0, 1),
         (1414, 274, 0, 1), (1426, 310, 0, 1), (1466, 326, 0, 1), (1494, 384, 0, 1), (1470, 442, 0, 1), (1412, 466, 0, 1), (1380, 496, 0, 1), (1332, 512, .1, 1), (1312, 540, .2, 1), (1320, 582, .1, 1), (1352, 610, .1, 1), (1406, 634, .1, 1), (1434, 690, .1, 1), (1412, 752, .1, 1), (1360, 792, .1, 1), (1326, 820, .1, 1), (1304, 862, .1, 1), (1268, 890, .1, 1), (1246, 926, .1, 1), (1254, 966, .1, .9),
         (1226, 1000, .2, .7), (1262, 1036, .3, .4), (1306, 1062, .3, .2), (1310, 1106, .6, 0), (1284, 1130, .9, 0), (1278, 1166, 1, 0), (1312, 1190, 1, 0), (1288, 1226, 1, 0), (1312, 1258, 1, 0), (1296, 1276, .9, 0), (1304, 1294, .9, 0), (1278, 1340, .9, 0), (1322, 1400, .8, 0), (1308, 1480, .7, 0), (1352, 1580, .7, 0), (1330, 1700, .7, 0), (1360, 1900, .7, 0)]
# The line of the Ebb, outside of it the sea is deep.
SHELF = [(756, -420), (716, -300), (726, -190), (750, -110), (716, -70), (712, -20), (676, 34), (640, 26), (596, 46), (552, 56), (510, 42), (450, 46), (400, 84), (334, 116), (294, 172), (226, 186), (174, 178), (120, 200), (110, 250), (88, 290), (100, 346), (82, 400), (92, 460), (100, 530), (146, 566), (162, 622), (124, 660), (128, 716), (184, 738), (242, 712), (302, 724), (366, 742),
         (438, 744), (470, 772), (438, 800), (392, 812), (364, 802), (346, 826), (312, 836), (330, 862), (306, 884), (322, 908), (296, 930), (300, 956), (306, 1010), (296, 1050), (312, 1092), (362, 1110), (374, 1144), (436, 1166), (500, 1150), (540, 1170), (620, 1142), (650, 1100), (690, 1076), (724, 1040), (762, 1018), (800, 1030), (836, 1010), (872, 1026), (896, 1016), (930, 1038), (984, 1042), (1016, 1080), (1078, 1092), (1140, 1108), (1196, 1146), (1190, 1194), (1212, 1230), (1206, 1276), (1240, 1310), (1234, 1350), (1250, 1480), (1280, 1700), (1290, 1900)]
FAR = [(2200, 1900), (2200, -420)]
# Rocks and sand in the southern sea that only Ebb shows. One gets there on foot from South Head.
REEF = [(684, 1060), (742, 1076), (762, 1112), (826, 1108), (878, 1146), (852, 1184), (890, 1230), (812, 1246), (770, 1222), (706, 1262), (664, 1224), (600, 1240), (572, 1190), (640, 1152), (654, 1110)]

START = [
    dict(name="West Cape", land=(334, 408), harbour=(306, 302), sea=(160, 146), front=(386, 436), high=8.2, edge=8, channel=[(290, 236, 48), (288, 196, 64), (258, 158, 52), (212, 134, 76), (140, 110, 90)],
         water=[(258, 330), (282, 304), (266, 278), (282, 250), (302, 262), (330, 246), (344, 274), (334, 298), (354, 326), (336, 346), (302, 336), (280, 352)],
         shape=[(232, 440), (240, 388), (280, 352), (346, 344), (406, 328), (450, 342), (450, 388), (412, 430), (356, 456), (326, 498), (276, 506), (240, 480)],
         ramps=[[(420, 362), (472, 352), (528, 364)], [(392, 438), (424, 468), (464, 466)], [(384, 344), (386, 296), (396, 246)]]),
    dict(name="Oakwater", land=(842, 212), harbour=(730, 174), sea=(650, 14), front=(814, 252), high=7.2, edge=12, channel=[(736, 108, 72), (722, 70, 84), (688, 34, 70), (650, -6, 90), (600, -90, 90)],
         water=[(692, 212), (688, 172), (704, 130), (742, 118), (774, 144), (772, 190), (748, 218), (716, 228)],
         shape=[(780, 254), (772, 196), (800, 142), (850, 122), (886, 92), (940, 104), (946, 164), (918, 214), (928, 264), (884, 300), (826, 304)],
         ramps=[[(836, 290), (806, 330), (760, 356)], [(906, 260), (944, 296), (958, 346)], [(790, 246), (746, 250), (704, 254)]]),
    dict(name="Lee Farms", land=(1026, 676), harbour=(1054, 790), sea=(912, 1086), front=(978, 676), high=7.0, edge=15, channel=[(1080, 860, 58), (1098, 916, 74), (1074, 980, 60), (1036, 1040, 86), (1004, 1110, 90), (980, 1240, 100)],
         water=[(1026, 770), (1014, 784), (1014, 838), (1040, 854), (1088, 848), (1112, 812), (1100, 780), (1060, 764)],
         shape=[(952, 704), (944, 654), (972, 616), (978, 566), (1032, 548), (1086, 572), (1094, 640), (1126, 690), (1108, 720), (1060, 734), (1000, 740), (964, 734)],
         ramps=[[(996, 580), (986, 536), (980, 484)], [(976, 730), (944, 768), (908, 800)], [(960, 650), (926, 634), (892, 622)]]),
    dict(name="South Head", land=(552, 906), harbour=(438, 966), sea=(300, 1170), front=(583, 867), high=8.6, edge=8, channel=[(372, 978, 46), (336, 966, 64), (298, 988, 52), (250, 998, 78), (170, 1020, 90)],
         water=[(394, 1002), (408, 968), (392, 944), (420, 920), (452, 934), (482, 920), (492, 956), (476, 980), (490, 1006), (450, 1018), (424, 1002)],
         shape=[(460, 880), (490, 846), (546, 842), (596, 818), (650, 832), (676, 880), (656, 930), (614, 952), (586, 988), (526, 994), (482, 976), (456, 936)],
         ramps=[[(638, 842), (670, 814), (720, 806)], [(654, 916), (692, 936), (734, 962)], [(560, 852), (570, 812), (556, 770)]])]
# Hills that rain has not worn down yet: x, z, reach, height.
HILLS = [(176, 300, 90, 15), (176, 440, 80, 17), (236, 530, 70, 14), (486, 130, 100, 12), (586, 130, 70, 11), (626, 90, 60, 10), (396, 210, 70, 9), (436, 860, 60, 14), (420, 1070, 100, 17), (536, 1090, 90, 14), (396, 890, 60, 14), (466, 420, 60, 5.5),
         (1010, 40, 130, 15), (1140, 190, 130, 20), (1060, 400, 120, 21), (1000, 430, 70, 16), (1150, 470, 80, 15), (1170, 620, 60, 10), (746, 330, 60, 6), (706, 350, 60, 5.5), (866, 350, 60, 7), (626, 880, 60, 6), (1300, 110, 120, 17), (1480, 130, 120, 20), (1560, 420, 130, 21), (1500, 560, 80, 15),
         (1540, 760, 130, 20), (1474, 892, 105, 21), (1300, 930, 50, 9), (1330, 1130, 90, 16), (1410, 1240, 110, 18), (1560, 1100, 150, 20), (1270, 1210, 60, 14)]
ISLAND = [(548, 596), (560, 564), (584, 552), (582, 516), (604, 498), (640, 502), (668, 478), (706, 472), (736, 488), (770, 494), (800, 518), (796, 552), (806, 582), (788, 608), (752, 620), (736, 646), (700, 662), (664, 658), (640, 682), (608, 676), (590, 642), (560, 626)]
STACKS = [(410, 667, 54, 7.2), (158, 684, 26, 7.5), (98, 330, 9, 13), (94, 430, 11, 15), (110, 488, 8, 12), (164, 560, 10, 13), (178, 594, 7, 9), (240, 612, 12, 11), (256, 644, 7, 6), (328, 604, 9, 6), (342, 868, 9, 13), (332, 905, 7, 10), (328, 1046, 10, 14), (346, 1116, 8, 12), (504, 1148, 9, 13), (438, 786, 8, 8), (458, 760, 5, 5), (496, 52, 9, 11), (528, 74, 7, 7), (416, 92, 8, 9),
          (210, 640, 6, 5), (138, 726, 9, 5), (512, 704, 12, 4.4), (546, 724, 7, 3.6), (690, 726, 10, 3.8),
          (650, 1180, 12, 5), (700, 1170, 14, 6), (806, 1170, 13, 5.5), (836, 1204, 7, 4), (742, 1212, 8, 4), (1186, 1184, 9, 13), (1196, 1250, 10, 14), (1206, 1108, 7, 8), (420, 1152, 7, 9)]
# The sea works along the faults of the rock: narrow inlets with a beach at the end, and shafts through which it throws its spray.
GEOS = [([(112, 354), (166, 346), (206, 352)], 8), ([(118, 512), (168, 482), (204, 470)], 7), ([(246, 598), (262, 548), (258, 516)], 7), ([(474, 1140), (482, 1090), (504, 1056)], 8), ([(350, 846), (398, 862), (430, 872)], 6), ([(452, 60), (470, 100), (476, 128)], 7)]
BLOWHOLES = [(206, 398, 6), (226, 548, 5), (424, 1086, 6), (566, 1084, 5), (566, 88, 5)]
MARSH = [[(908, 690), (884, 712), (884, 752), (838, 764), (806, 794), (768, 780), (732, 794), (712, 772), (744, 744), (786, 736), (822, 716), (858, 704), (884, 680)], [(520, 340), (590, 346), (650, 326), (668, 290), (640, 300), (600, 318), (560, 322), (516, 312)], [(780, 126), (806, 74), (860, 48), (900, 46), (864, 76), (826, 98), (796, 140)], [(700, 276), (740, 286), (772, 306), (738, 322), (700, 318), (716, 302), (680, 296)], [(1186, 706), (1240, 690), (1266, 652), (1256, 606), (1284, 626), (1280, 680), (1230, 716)], [(1450, 320), (1500, 384), (1474, 446), (1412, 470), (1444, 420), (1456, 380)], [(1300, 850), (1256, 900), (1260, 970), (1222, 990), (1206, 930), (1240, 880)], [(1186, 650), (1150, 652), (1120, 600), (1162, 596), (1200, 646)],
         [(1410, 634), (1440, 690), (1414, 758), (1360, 796), (1380, 740), (1404, 690)], [(1206, 500), (1188, 462), (1216, 414), (1280, 388), (1240, 430), (1226, 470)]]
QUICK = [(748, 716, 24), (850, 660, 22), (556, 470, 20), (820, 450, 18), (610, 740, 16)]
# Deep ways of the water: x, z, half the width, depth.
CHANNELS = [[(-60, 840, 60, 6), (120, 812, 44, 5), (280, 794, 32, 4.4), (380, 782, 25, 3.6), (436, 770, 20, 3.0), (470, 760, 14, 2.2)], [(470, 758, 14, 1.8), (560, 756, 9, 1.0), (640, 736, 8, .8), (720, 740, 7, .7), (790, 716, 5, .5)], [(464, 756, 12, 1.4), (500, 690, 8, .9), (520, 610, 8, .8), (548, 520, 8, .8), (600, 460, 7, .7), (700, 440, 6, .6), (800, 460, 5, .5)],
            [(722, 172, 34, 2.6), (690, 206, 26, 2.8), (640, 230, 20, 3.0), (616, 262, 18, 2.6), (590, 292, 18, 1.9), (540, 304, 15, 1.0), (490, 296, 11, .8), (440, 276, 7, .6)],
            [(834, 910, 22, 3.0), (829, 964, 18, 3.4), (836, 1010, 24, 3.6), (858, 1052, 34, 4.4), (886, 1090, 50, 5)],
            [(1074, 806, 34, 2.6), (1124, 796, 38, 2.6), (1182, 758, 33, 2.4), (1240, 732, 47, 2.4), (1302, 700, 50, 2.3), (1332, 640, 38, 2.3), (1304, 592, 18, 2.6), (1285, 557, 17, 3.0), (1280, 516, 25, 2.6), (1296, 462, 48, 2.3), (1354, 410, 45, 2.0), (1394, 352, 32, 1.8), (1390, 310, 8, .6), (1386, 268, 5, .3)], [(640, 262, 12, .9), (690, 292, 7, .7), (740, 304, 4, .5)],
            [(1086, 890, 24, 2.4), (1140, 922, 34, 2.5), (1194, 966, 42, 2.7), (1200, 1024, 48, 3.2), (1150, 1090, 50, 4.4)],
            [(1240, 706, 9, .9), (1196, 676, 7, .8), (1160, 640, 5, .5), (1142, 614, 3, .3)], [(1360, 700, 9, .9), (1396, 690, 5, .6)], [(1176, 950, 10, 1.0), (1220, 930, 8, .9), (1250, 890, 5, .6)]]
DEEP = (0, 3, 4, 5, 7)         # these keep their water at Ebb
BASIN = [(808, 944), (800, 912), (782, 896), (776, 880), (800, 870), (826, 880), (850, 866), (884, 850), (902, 858), (892, 880), (866, 896), (860, 920), (856, 944)]
DYKE = [(716, 978), (758, 974), (800, 967), (856, 961), (904, 960), (950, 948)]
BRIDGES = [("Narrows Bridge", (602, 226), (656, 250)), ("Sluice", (801, 967), (855, 961)), ("Tin Bridge", (1258, 552), (1312, 562))]
QUAY = [(996, 780), (1013, 780), (1013, 838), (996, 838)]      # a wall of stone, the one straight line in this harbour
DECK, ROAD = 3.72, 3.66
CAUSEWAY = [(752, 506), (768, 484), (790, 474), (812, 484), (834, 496), (854, 482), (882, 474), (914, 456)]
BAR = [(404, 484), (420, 512), (446, 542), (466, 578), (472, 616), (464, 646), (452, 660)]      # shingle that the waves have piled up between the cape and Gun Rock. No tide covers it, so the west has a prize that it reaches at any time, as the others have
DYKE_ROADS = [[(714, 978), (758, 974), (799, 967)], [(857, 961), (904, 960), (952, 948)]]
ROADS = [[(334, 408), (400, 374), (470, 354), (528, 364), (596, 374), (664, 364), (730, 358), (790, 334), (830, 296), (866, 266), (904, 264), (940, 292), (958, 346), (950, 400), (962, 446), (980, 490), (992, 540), (1010, 596), (1012, 648), (998, 698), (972, 736), (938, 772), (900, 800), (846, 806), (790, 812), (724, 814), (676, 822), (640, 846), (606, 874), (560, 900)],
         [(962, 446), (988, 436), (1010, 428)], [(388, 366), (380, 330), (386, 290), (400, 240), (448, 200), (520, 184), (562, 206), (602, 226)], [(656, 250), (704, 256), (746, 250), (800, 232), (850, 232), (884, 250), (904, 264)], [(816, 312), (836, 366), (876, 408), (914, 450), (962, 446)], [(938, 772), (962, 836), (962, 900), (950, 948)], [(716, 978), (696, 944), (654, 918), (618, 886)],
         [(958, 346), (1030, 330), (1100, 346), (1180, 306), (1260, 280), (1332, 232), (1390, 216), (1450, 236), (1540, 246), (1660, 220), (1840, 230)], [(1010, 596), (1080, 556), (1150, 566), (1210, 550), (1258, 552)], [(1180, 306), (1178, 380), (1160, 460), (1210, 550)], [(904, 264), (960, 200), (1040, 130), (1090, 40), (1130, -80), (1120, -320)],
         [(1312, 562), (1360, 566), (1424, 580), (1470, 640), (1482, 730), (1446, 812), (1390, 884), (1352, 960), (1336, 1050), (1366, 1140), (1440, 1230), (1500, 1360), (1480, 1640)], [(1450, 236), (1514, 320), (1526, 430), (1470, 520), (1424, 580)], [(1390, 884), (1424, 898)], [(1482, 730), (1580, 700), (1840, 720)], [(448, 200), (470, 150)], [(560, 900), (546, 970), (518, 1016), (540, 1060)], [(1366, 1140), (1322, 1152)]]


def ring(x, z, angles, reach):
    """Corners around a place: directions in degrees from east over south, and how far each lies."""
    return [(round(x + r * math.cos(math.radians(a)), 1), round(z + r * math.sin(math.radians(a)), 1)) for a, r in zip(angles, np.broadcast_to(reach, len(angles)))]


FORTS = [dict(name="Tempest Fort", style="storm", great=True, floor=6.2, corners=[(598, 570), (622, 528), (674, 510), (726, 506), (764, 530), (776, 576), (742, 612), (694, 632), (644, 648), (608, 618)], gates=[(3, .5)], breaches=[(8, .5)], keep=None, inside=None, skirt=16, open_edges=[], free=[(700, 572, 18)]),
         # A half moon with its guns to the sea, a round tower, and a low star of earth.
         dict(name="Gun Rock", style="storm", kind="battery", to=(200, 700), great=False, floor=7.0, corners=ring(420, 669, (78, 112, 146, 180, 214, 248, 282), 43), gates=[(6, .74)], breaches=[(6, .26)], skirt=12, batteries=[], keep=False, free=[(404, 668, 15)]),
         dict(name="Old Narrows Tower", style="storm", kind="tower", great=False, floor=9.0, corners=ring(566, 152, (62, 118, 150, 182, 214, 245, 295, 327, 0, 31), 39), gates=[(0, .5)], breaches=[(536, 130)], skirt=22, batteries=[], free=[(566, 158, 15)]),
         dict(name="Moor Redoubt", style="storm", kind="star", points=5, great=False, floor=15.0, corners=ring(1056, 410, (8, 44, 80, 116, 152, 188, 224, 260, 296, 332), (54, 31, 54, 31, 54, 31, 54, 31, 54, 31)), gates=[(4, .5), (9, .5)], breaches=[(2, .5)], skirt=40, batteries=[], free=[(1040, 402, 15)])]
WEAK = {"Tempest Fort": "The storms broke the wall. At Ebb tanks cross the rocks and drive over its stones.",
        "Old Narrows Tower": "The wall fell down to the beach in the north, which is dry only at Ebb."}      # Gun Rock and Moor Redoubt have a breach too, and no tide closes it: one lies above the bar of shingle, the other at the end of a sunken lane
QUARRY = [(1384, 868), (1398, 846), (1424, 840), (1442, 850), (1460, 838), (1488, 858), (1482, 888), (1498, 912), (1476, 944), (1444, 934), (1426, 950), (1398, 934), (1386, 906)]
SPOIL = [(1404, 812, 32, 13, 24, 4.5), (1424, 978, 36, 15, -28, 5.0)]          # tips of waste: x, z, half length, half width, turn, height
KNOLLS = [(372, 362, 16), (906, 224, 17), (976, 640, 16), (588, 948, 16)]
COPSES = [(396, 436, 10), (828, 282, 9), (1012, 600, 9), (618, 860, 9)]
VILLAGES = [(884, 402, 40), (1404, 212, 36)]
FARMS = [(470, 144, 16), (520, 1024, 14), (1130, 316, 18), (1096, 636, 14), (1300, 1000, 17), (1040, 110, 18), (704, 890, 12), (1340, 928, 15), (1330, 1150, 13), (1500, 480, 18), (1250, 200, 16), (1560, 330, 22), (1600, 640, 26), (1600, 980, 26), (1540, 1240, 24), (1240, -120, 24), (1520, 20, 24)]
SIZE = {"norman-a": (8, 8), "norman-b": (12, 8), "farmhouse": (16, 8), "fishing-hut": (8, 6), "lighthouse": (8, 8), "windmill": (8, 8), "storm-watch": (10, 10)}
DECK_UNDER = 2.4


def lined(x, z, rows, closing):
    """Metres inside a shore that carries values along: the values follow after it."""
    c = curve([*rows, *[(*p, *rows[-1][2:]) for p in closing[:1]], *[(*p, *rows[0][2:]) for p in closing[1:]], rows[0]])
    far, at, _ = near_line(x, z, c)
    return np.where(land._inside(x.astype(np.float32), z.astype(np.float32), c[:, :2].astype(np.float64).copy()), far, -far), [along(c, at, k).astype(np.float32) for k in range(2, c.shape[1])]


def farmland(x, z, size, seed):
    """Old fields: blocks cut into strips, some lying this way and some that. Metres to the nearest border, and a number from 0 to 1 for each field."""
    dice = np.random.default_rng(seed)
    n = int((max(WIDE, HIGH) + 4 * BEYOND) / size) + 8
    shift, off, turned, count, cuts, number = dice.uniform(0, 1, n), dice.uniform(-0.2, 0.2, (n, n)), dice.random((n, n)) < 0.5, dice.integers(1, 5, (n, n)), dice.uniform(-0.16, 0.16, (n, n, 6)), dice.random((n, n, 6))
    v = (z + 2 * BEYOND) / size
    j = np.clip(np.floor(v).astype(int), 0, n - 1)
    u = (x + 2 * BEYOND) / size + shift[j]
    i = np.clip(np.floor(u).astype(int), 0, n - 2)
    left, right = i + off[j, i], i + 1 + off[j, i + 1]
    i = np.where(u < left, np.maximum(i - 1, 0), np.where(u > right, i + 1, i)).clip(0, n - 2)
    left, right = i + off[j, i], i + 1 + off[j, i + 1]
    a, b = (u - left) / (right - left), v - j                       # 0 to 1 across the block, both ways
    border = np.minimum(np.minimum(u - left, right - u), np.minimum(b, 1 - b)) * size
    t, m = np.where(turned[j, i], a, b), count[j, i]
    k = np.zeros(t.shape, int)
    for q in range(1, 5):
        at = (q + cuts[j, i, q]) / m
        k += (q < m) & (t > at)
        border = np.where(q < m, np.minimum(border, np.abs(t - at) * size), border)
    return border.astype(np.float32), number[j, i, k].astype(np.float32)


def strata(x, z):
    """The folds of the rock: a number that grows by one with each bed."""
    u, v = x + 26 * noise(x, z, 170, SEED + 70, 2) + 7 * noise(x, z, 46, SEED + 71, 2), z + 26 * noise(x, z, 150, SEED + 72, 2)
    return (0.62 * u + 0.78 * v + 34 * np.sin((0.78 * u - 0.62 * v) / 62) + 5 * noise(x, z, 24, SEED + 73, 3)) / 10.0 + 0.9 * noise(x, z, 60, SEED + 74, 2)


def lay_road(w, height, line, half=4.0, top=None, soft=9):
    """Levels a road along a line. Where the land goes up and down in short waves, it cuts and fills. Returns the height and metres from the road."""
    c = curve(line, 2)
    jx, jz = bend(w, SEED + 90, (60, 3), (20, 1))
    far, at, _ = near_line(jx, jz, c)
    way = nd.gaussian_filter1d(pick(blur(height, 4), c[:, 0], c[:, 1]).astype(float), soft, mode="nearest") if top is None else np.full(len(c), float(top))
    level = np.interp(at, np.arange(len(c)), way)
    return mix(height, level, step(half + 7, half, far)).astype(np.float32), far


def fort_far(built, court):
    """Metres to the nearest fort: below 0 inside its walls."""
    return -to_edge(court | (built > 0) & (blur(court.astype(np.float32), 8) > 0.02))


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    large, middle, small, fine = noise(x, z, 150, SEED + 1, 3), noise(x, z, 44, SEED + 2, 3), noise(x, z, 12, SEED + 3, 3), noise(x, z, 4.5, SEED + 4, 2)
    calm = np.minimum.reduce([np.hypot(x - (a[0] + b[0]) / 2, z - (a[1] + b[1]) / 2) for _, a, b in BRIDGES])
    k = step(30, 64, calm)
    bx, bz = bend(w, SEED + 10, (90, 10), (36, 7), (14, 3.6), (6, 1.6))
    shore, (wild, muddy) = lined(mix(x, bx, k), mix(z, bz, k), COAST, FAR)
    wild, muddy = blur(wild, 7), blur(muddy, 9)
    bx, bz = bend(w, SEED + 20, (120, 16), (44, 12), (19, 7), (8, 3))
    shelf = area(bx, bz, SHELF + FAR)
    beds = strata(x, z)
    # ---- Hills, worn by rain ----
    c = Coarse(w)
    cshore = area(c.x, c.z, [p[:2] for p in COAST] + FAR)
    hills = 4.6 + 1.6 * noise(c.x, c.z, 90, SEED + 5, 3)
    for hx, hz, reach, high in HILLS:
        far = np.hypot(c.x - hx, c.z - hz) + 0.45 * reach * noise(c.x, c.z, reach, SEED + int(hx), 3)
        hills = np.maximum(hills, hills + (high - hills) * step(reach * 1.25, reach * 0.15, far))
    away = c.outside + 70 * noise(c.x, c.z, 180, SEED + 9, 3)
    hills = mix(hills, np.maximum(hills, 13 + 9 * noise(c.x, c.z, 230, SEED + 6, 4)), step(-40, 190, away) * step(10, 120, cshore))
    hills = np.where(cshore > -8, hills, -1.0)
    worn = erode(hills, 34, strong=0.0038, soft=np.clip(1 - 0.04 * (hills - 8), 0.35, 1), creep=0.05, fill=0.9)
    worn = finer(w, np.where(cshore > -8, np.maximum(worn, 3.3), 4.0), 4) + 0.5 * middle + 0.12 * small
    # ---- Cliffs stand up at once, soft shores lean down to the water ----
    cliff = step(0.42, 0.75, wild)
    ledge = np.mod(beds, 1.0)
    broken = shore + cliff * (3.2 * noise(x, z, 11, SEED + 7, 3) + 2.2 * (ledge - 0.5))
    lean = np.minimum(worn, 2.7 + 0.05 * np.clip(shore, 0, 400) + 0.0011 * np.clip(shore - 6, 0, 400) ** 2)
    steep = worn * step(-1.0, 5.0, broken) ** 0.8
    dry = mix(lean, steep, cliff)
    # ---- Between the lines of the tide: sand, mud, and platforms that the waves have cut into the rock ----
    outside = np.maximum(-shore, 0)
    share = outside / np.maximum(outside + np.maximum(shelf, 0), 1)
    flats = mix(mix(mix(1.95, 1.5, muddy), 1.35, cliff), 0.05, share ** mix(0.75, 0.9, cliff)) + 0.22 * large + 0.20 * middle * (1 - cliff)
    bank = step(0.05, 0.75, noise(x + 9 * middle, z, 62, SEED + 8, 3, stretch=2.6, turn=20))
    flats += 0.55 * bank * step(0, 30, outside) * (1 - cliff) * (1 - muddy)
    rocky = np.maximum(cliff * step(110, 40, outside + 30 * middle), step(-22, 12, 112 - np.hypot((x - 582) * 0.86, (z - 676) * 1.05) + 44 * middle + 26 * large))
    rocky = rocky * step(4, 14, near_line(bx, bz, curve([(400, 470), (470, 520), (524, 590), (572, 662), (604, 664)]))[0])       # a lane of sand through the rocks
    relief = step(-0.35, 0.45, noise(x, z, 48, SEED + 18, 3))
    reef = area(bx, bz, REEF) + 4 + 17 * noise(x, z, 48, SEED + 94, 2) + 10 * noise(x, z, 18, SEED + 95, 3) + 5 * (ledge - 0.5)        # a torn rim
    gully = step(0.86, 0.97, ridges(x, z, 52, SEED + 96, octaves=2, stretch=2.0, turn=-52))
    rocky = np.maximum(rocky, step(-3, 5, reef) * step(-0.25, 0.15, noise(x, z, 58, SEED + 19, 3) + 0.1))
    # Halfway between two shores the rock of the one met the sand of the other in a straight line. It frays out instead.
    fx, fz = (x + BEYOND) / big.land.GRID + (24 * middle + 14 * noise(x, z, 27, SEED + 91, 3)) / big.land.GRID, (z + BEYOND) / big.land.GRID + (24 * noise(x, z, 60, SEED + 92, 3) + 14 * noise(x, z, 27, SEED + 93, 3)) / big.land.GRID
    frayed = blur(nd.map_coordinates(rocky, [fz, fx], order=1, mode="nearest"), 3)
    rocky = mix(rocky, frayed, step(-14, -34, shore) * (reef < -20) * step(625, 675, x))          # not in the west, where a lane of sand leads to the fort
    flats += rocky * (relief * (0.42 * np.abs(ledge - 0.5) * 2 - 0.15) + 0.28 * small + 0.12 * fine)
    deep = np.interp(-shelf, [-14, 0, 14, 40, 110, 260], [0.6, -0.1, -1.6, -3.4, -5.6, -7.2]) + 0.5 * middle * step(8, 40, -shelf) + 0.3 * large
    flats = np.where(reef > shelf, -0.35 + 1.25 * step(-2, 40, reef) + 0.55 * middle + 0.35 * large - 1.1 * gully * step(3, 10, reef) + rocky * (relief * (0.75 * np.abs(ledge - 0.5) * 2 - 0.25) + 0.38 * small + 0.14 * fine), flats)
    shelf = np.maximum(shelf, reef)
    tidal = np.where(shelf > 0, np.minimum(flats, np.maximum(deep, mix(0.0, 9.0, step(0, 14, shelf)))), deep)
    # Creeks drain the flats, and finer ones the salt marsh.
    wet = shore < 0
    water = creeks(w, wet & (shelf > -4), wet & (shelf <= -4), SEED + 12, wild=1.35, size=32)
    runnel = carve(water, 480, 2.3, 0.85, power=0.40, most=10) * step(1, -3, shore) * (1 - 0.75 * rocky)
    tidal = tidal - runnel
    mx, mz = bend(w, SEED + 14, (40, 11), (14, 5), (6, 1.6))
    marsh = np.maximum.reduce([step(-3, 3, area(mx, mz, m)) for m in MARSH])
    fringe = step(0.35, 0.7, muddy) * step(-4, 4, 15 + 26 * noise(x, z, 52, SEED + 15, 3) + shore)
    marsh = np.maximum(marsh, fringe) * step(5, 1, shore)
    mwater = creeks(w, marsh > 0.3, (marsh <= 0.3) & wet, SEED + 16, wild=1.7, size=12)
    mcut = carve(mwater, 130, 1.7, 1.15, power=0.38, most=3.6, soft=0.6) * marsh
    tidal = mix(tidal, 2.15 + 0.16 * large + 0.08 * small - mcut, marsh)
    quick = np.maximum.reduce([radius - np.hypot((bx - qx) * 0.8, bz - qz) for qx, qz, radius in QUICK])
    qin = step(0, 5, quick) * (1 - marsh) * wet * (1 - rocky)
    tidal = mix(tidal, np.minimum(tidal, 0.6 + 0.05 * small), qin)
    height = mix(tidal, dry, step(-2.0, 1.2, mix(shore, broken, cliff)))
    # ---- Inlets along the faults, and blowholes ----
    for line, half in GEOS:
        g = curve(line, 2)
        far, at, _ = near_line(*bend(w, SEED + 17, (26, 5), (9, 2)), g)
        at = at / (len(g) - 1)
        cut = step(1.5, -1.0, far - half * mix(1.15, 0.42, at)) * step(1.0, 0.97, at)
        height = mix(height, np.minimum(height, mix(0.2, 1.9, at) + 0.2 * small), cut)
    for hx, hz, radius in BLOWHOLES:
        height = mix(height, -0.6, step(1.2, -1.2, np.hypot(bx - hx, bz - hz) + 1.6 * small - radius))
    # ---- The island of the fort, and stacks that stand where the land once was ----
    bx, bz = bend(w, SEED + 30, (50, 9), (18, 6), (7, 2))
    isle = area(bx, bz, ISLAND)
    height = np.where(isle > -8, np.maximum(height, mix(height, 6.0 + 0.4 * middle, step(-3, 4, isle + 1.5 * small + 2 * (ledge - 0.5)))), height)
    stack = np.full(w.shape, -99, np.float32)
    for sx, sz, radius, high in STACKS:
        turn = SEED + sx * 1.3
        u, v = (bx - sx) * math.cos(turn) + (bz - sz) * math.sin(turn), (bz - sz) * math.cos(turn) - (bx - sx) * math.sin(turn)
        q = radius - np.hypot(u * 0.82, v * 1.25) + 0.22 * radius * noise(x, z, max(8, radius * 0.7), SEED + 31, 3)
        stack = np.maximum(stack, q)
        height = np.where(q > -10, np.maximum(height, mix(height, high * (1 + 0.12 * small) + 0.6 * ledge, step(-1.5, min(5, radius * 0.5), q))), height)
    height, b = homes(w, height.astype(np.float32), START, SEED + 40)
    for (hx, hz, radius), start in zip(KNOLLS, START):          # a knoll with trees beside one way into each base: who comes that way is not seen from the command
        height = np.maximum(height, mix(height, start["high"] + 3.9 + 0.2 * small, step(-9, 5, radius - np.hypot(x - hx, z - hz) + 2.5 * small))).astype(np.float32)
    # ---- The inlet that people have closed: a dyke, polders and a basin that keeps its water ----
    d, at, side = near_line(*bend(w, SEED + 50, (70, 1.5)), curve(DYKE, 2))
    part = (x > 680) & (x < 975) & (z > 800) & (z < 1000)
    polder = step(1.5, -1.5, shore) * step(6, 12, -side * d) * part
    border, who = parcels(*bend(w, SEED + 51, (90, 5)), 34, SEED + 52)
    ditch = step(2.0, 0.6, border)
    basin = area(*bend(w, SEED + 53, (40, 6), (14, 3)), BASIN)
    number = np.unique(who, return_inverse=True)[1].reshape(who.shape)       # the fields next to the basin lie lowest, so the water takes one row after the other
    far = np.bincount(number.ravel(), weights=np.where(part, -basin, 0).ravel()) / np.maximum(np.bincount(number.ravel(), weights=part.ravel()), 1)
    height = mix(height, np.interp(far[number], [6, 22, 34, 48], [1.15, 1.7, 2.3, 2.8]) + 0.06 * large + 0.03 * small - 0.4 * ditch, polder)
    height = mix(height, np.minimum(height, -2.3 + 0.3 * middle), step(-3, 5, basin))
    polder = polder * step(2, -3, basin)
    ends = step(0.5, 3, at) * step(len(curve(DYKE, 2)) - 1.5, len(curve(DYKE, 2)) - 4, at)
    top = 4.35
    dyke = step(14, 5.0, d) * np.maximum(ends, step(9, 6, d))
    height = np.where(d < 16, np.maximum(height, mix(height, top, dyke)), height)
    # ---- Channels ----
    bx, bz = bend(w, SEED + 60, (120, 8), (40, 6), (15, 3), (6, 1))
    k = step(26, 60, calm)
    river = np.full(w.shape, -999, np.float32)
    for m, line in enumerate(CHANNELS):
        g = curve(line)
        far, at, _ = near_line(mix(x, bx, k), mix(z, bz, k), g)
        wide = along(g, at, 2) * (1 + 0.16 * k * noise(x, z, 50, SEED + 61 + m))
        bed = -along(g, at, 3) if m in DEEP else None
        inside = step(1.05, 0.55, far / wide)
        height = mix(height, np.minimum(height, bed + 0.25 * middle) if bed is not None else np.maximum(height - along(g, at, 3), np.minimum(height, -1.3)), inside * (shore < 30))
        river = np.maximum(river, wide - far)
    # ---- Dunes behind the beach, blown up by the wind from the west ----
    crest = ridges(x + 9 * middle, z + 7 * small, 28, SEED + 63, octaves=3, stretch=2.0, turn=62)
    belt = np.where((x > 850) & (x < 1000) & (z > 440) & (z < 720), shore, -99) + 9 * middle
    dunes = step(2, 12, belt) * step(52, 38, belt) * step(456, 486, z) * step(700, 672, z) * (1 - b["ramp"]) * step(0, -12, b["base"])
    height += dunes * (0.6 + 4.6 * np.clip(crest - 0.32, 0, 1) ** 1.3 * 1.35)
    r = dict(shore=shore, wild=wild, muddy=muddy, shelf=shelf, beds=beds, cliff=cliff, rocky=rocky, large=large, middle=middle, small=small, fine=fine, bank=bank, runnel=runnel, marsh=marsh, mcut=mcut, quick=quick, quick_in=qin, isle=isle, stack=stack,
             dyke=-d, on_dyke=dyke, polder=polder, border=border, who=who, ditch=ditch, basin_in=basin, river=river, crest=crest, dunes=dunes, **b)
    pit = area(*bend(w, SEED + 65, (44, 9), (17, 5), (7, 2)), QUARRY)
    back = pit - 1.2 * np.clip(x - 1424, 0, 40) + 7 * middle + 3 * small           # it is cut into the slope in the east, in steps; in the west it opens to the road
    bench = (step(-20, -22, back) + step(-33, -35, back)) * (x > 1424)
    height = mix(height, np.minimum(height, 6.6 + 0.15 * small + 3.4 * bench), step(-1.5, 1.0, pit))
    tips = np.full(w.shape, -99, np.float32)
    for hx, hz, long, half, turn, high in SPOIL:
        c_, s_ = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        u, v = (bx - hx) * c_ + (bz - hz) * s_, (bz - hz) * c_ - (bx - hx) * s_
        q = 1 - np.hypot(u / long, v / half) + 0.35 * noise(x, z, 19, SEED + 66, 3)
        height = height + high * step(-0.05, 0.55, q) * (0.85 + 0.3 * middle) * (r["ramp"] < 0.1)
        tips = np.maximum(tips, 14 * q)
    r["pit"] = np.maximum(pit, tips)
    # ---- What people built: forts, the causeway, roads, bridges, houses ----
    r["mound"] = mound = np.full(w.shape, -999, np.float32)
    mx, mz = bend(w, SEED + 64, (40, 9), (14, 3))
    for vx, vz, radius in [*VILLAGES, *FARMS]:
        mound = np.maximum(mound, radius - np.hypot(mx - vx, mz - vz))
        near = np.hypot(x - vx, z - vz) < radius + 30
        level = float(np.median(height[near & (np.hypot(x - vx, z - vz) < radius)])) if near.any() else 4
        height = np.where(near, mix(height, max(level, 3.9) + 0.05 * small, step(-16, 0, radius - np.hypot(mx - vx, mz - vz))), height)
    r["mound"] = mound
    built, stones, court, gate_way, r["forts"], r["things"] = np.zeros(w.shape, np.uint8), np.zeros(w.shape, np.float32), np.zeros(w.shape, bool), np.zeros(w.shape, np.float32), [], []
    road, rubble, lawn = np.full(w.shape, 999, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    for line in ROADS + DYKE_ROADS:
        height, far = lay_road(w, height, line, top=4.35 if line in DYKE_ROADS else None)
        road = np.minimum(road, far)
    level = [p for q in OWN if q[0] == "field" for t in q[2] for p in t] + [p for name, g, t in SHARED if g == "field" and name not in COURTS for p in t]
    height = pads(w, height, level, 20, both=False)
    r["vents"] = np.minimum.reduce([np.hypot(x - p[0], z - p[1]) for p in level])
    height = np.maximum(height, mix(height, 3.4, step(26, 19, r["vents"]))).astype(np.float32)
    for fort in FORTS:
        out = forts.raise_fort(w, height, fort)
        height = out["height"]
        weak = fort["name"] in WEAK
        wx, wz = bend(w, SEED + 55, (30, 5), (12, 3), (5, 1.2))
        for kind, (px, pz) in [("breach", q) for q in out["breaches"]] + [("gate", q) for q in out["gates"]]:
            if not weak or kind == "gate" and fort["name"] == "Old Narrows Tower":
                continue
            turn = min(forts.plan_walls(forts.shape(fort, forts.STYLES["storm"]), forts.STYLES["storm"])[1], key=lambda q: math.dist(q[1:3], (px, pz)))[3]
            ox, oz = math.sin(turn), math.cos(turn)         # straight away from the wall
            ahead, aside = (x - px) * ox + (z - pz) * oz, np.abs((wx - px) * oz - (wz - pz) * ox + 10 * step(6, 26, (x - px) * ox + (z - pz) * oz) * noise(x, z, 38, SEED + 57, 2))
            if kind == "breach" or not fort["great"]:       # the stones of the wall lie in front of it as a slope that tanks can climb
                fan = step(15 + 0.35 * ahead, 8 + 0.2 * ahead, aside + 5 * middle + 2 * small) * step(4, 9, ahead) * step(54, 38, ahead)
                height = mix(height, np.maximum(fort["floor"] - 0.17 * np.maximum(ahead - 6, 0), 0.9) + 0.22 * small + 0.10 * fine, fan).astype(np.float32)
                rubble = np.maximum(rubble, (kind == "breach") * step(17 + 0.4 * ahead, 9 + 0.3 * ahead, aside + 6 * middle + 3 * small) * step(-2, 4, ahead) * step(50, 30, ahead + 8 * middle))
            if fort["name"] == "Gun Rock":                  # an island of its own at Flood
                continue
            # On both sides the sea has eaten the rock up to the wall, so nobody walks around the fort at Flood.
            bay = np.maximum(step(13.5 + 0.35 * ahead, 16 + 0.35 * ahead, aside + (5 * middle + 2 * small) * step(4, 14, ahead)), step(33, 37, ahead) * (kind == "breach")) * step(46, 36, aside + 9 * middle + 5 * large) * step(2.2, 3.2, ahead) * step(64, 46, ahead + 9 * middle)
            height = mix(height, np.minimum(height, 0.9 + 0.3 * small + 0.25 * middle), bay).astype(np.float32)
            if fort["name"] == "Old Narrows Tower":         # around its beach the rock is either above the Flood or below it, and steep between
                near = step(90, 74, np.hypot(x - px, z - pz)) * step(1.5, 2.4, ahead) * np.maximum(step(13 + 0.35 * ahead, 17 + 0.35 * ahead, aside), step(34, 38, ahead))
                height = mix(height, np.where(height < 3.3, np.minimum(height, 1.2 + 0.15 * small), np.maximum(height, 4.7)), near * (height > 1)).astype(np.float32)
        if fort["great"]:                                   # the rock of the fort falls straight into the sea, except where a way leads up
            lanes = step(16, 22, np.minimum.reduce([near_line(x, z, np.array([q, (2.2 * q[0] - 1.2 * out["plan"]["middle"][0], 2.2 * q[1] - 1.2 * out["plan"]["middle"][1])], float))[0] for q in out["gates"] + out["breaches"]]))
            foot = step(0.5, -0.8, isle + 1.5 * small) * step(-16, -9, isle) * lanes
            height = mix(height, np.minimum(height, 1.1 + 0.3 * small), foot).astype(np.float32)
        built = np.maximum(built, out["built"])
        court |= out["court"]
        rubble, lawn = np.maximum(rubble, out["rubble"]), np.maximum(lawn, out["grass"])
        gate_way, stones = np.maximum(gate_way, out["way"]), np.maximum(stones, out["level"])
        r["things"] += out["things"]
        row = {**out["plan"], "breaches": out["breaches"]}
        if fort["name"] in WEAK:
            row["breaches"] = []
            row["weak"] = {"place": out["breaches"][0], "opens": "Ebb", "how": WEAK[fort["name"]]}
        r["forts"].append(row)
    near = near_line(x, z, curve([(1140, 460), (1112, 452), (1088, 440)]))[0]                       # a sunken lane up the moor, to the breach of the redoubt
    height = height - 1.6 * step(9, 5, near) * (fort_far(built, court) > 5)
    r["lane"] = near
    quay = area(x, z, QUAY, soft=False)
    height = mix(height, 3.6, step(-1.2, 0.2, quay) * (x < 1014)).astype(np.float32)
    height = np.where((quay < 0) & (quay > -9) & (x >= 1014) & (np.abs(z - 809) < 26), np.minimum(height, -2.4), height)
    r["quay"] = quay
    height, cause = lay_road(w, height, CAUSEWAY, 4.5, top=1.62)
    far = near_line(wx, wz, curve(BAR))[0] + 3 * middle
    bank = np.interp(far, [0, 10, 20, 60], [3.75, 3.45, 2.0, -0.6]) + 0.10 * small
    height = np.where(fort_far(built, court) > 3, np.maximum(height, np.where(far < 60, bank, -99)), height).astype(np.float32)
    r["bar"] = far
    for _, a, q in BRIDGES:                                 # the road comes to the ends of the bridges at the height of the deck, and the water stays open between them
        long = math.dist(a, q)
        ux, uz = (q[0] - a[0]) / long, (q[1] - a[1]) / long
        u, v = np.abs((x - (a[0] + q[0]) / 2) * ux + (z - (a[1] + q[1]) / 2) * uz) - long / 2, np.abs((z - (a[1] + q[1]) / 2) * ux - (x - (a[0] + q[0]) / 2) * uz)
        height = np.where((u > -1.5) & (u < 40), mix(height, ROAD, step(16, 9.5, v) * step(34, 8, u)), height)
        height = np.where((u <= -1.5) & (v < 16), np.minimum(height, np.interp(u, [-long / 2, -14, -7, -1.5], [-3, -2.4, 0.8, 3.0])), height)
    fort = fort_far(built, court)
    r.update(fort=fort, rubble=rubble, lawn=lawn, height=height.astype(np.float32), road=road, cause=cause, court=court, gate_way=gate_way, stones=stones, built=built)
    clothe(w, r)
    settle(w, r)
    return w, r


def clothe(w, r):
    """What grows where: heath on the windy heads and the moor, woods on the banks of the ria and in the valleys, fields between."""
    x, z, h, shore, middle, large = w.x, w.z, r["height"], r["shore"], r["middle"], r["large"]
    lean = slope(blur(h, 2))
    dry = step(2, 6, shore) * (r["on_dyke"] < 0.1) * (r["dunes"] < 0.1) * (r["fort"] > 5)
    free = dry * step(-6, -10, r["quay"]) * step(20, 25, r["vents"]) * step(-2, -9, r["mound"]) * step(5, 8, r["road"])
    windy = np.maximum(step(640, 470, x + 50 * large + 30 * middle + 0.1 * (z - 560)), step(1000, 1090, z + 40 * middle) * step(1420, 1330, x + 40 * large))
    tongue = 2.6 * noise(x, z, 34, SEED + 86, 4, stretch=3.2, turn=52) + 2.2 * noise(x, z, 95, SEED + 87, 3)         # it runs down the slopes in tongues and breaks up into patches
    heath = np.maximum(windy * step(6.8, 10.4, h + 0.9 * tongue), step(10.4, 16.0, h + 1.3 * tongue)) * dry * step(9, -5, r["base"] + 16 * middle) * step(2, -3, r["pit"])
    oak = np.maximum(step(0.45, 0.8, r["muddy"]) * step(64, 40, shore + 34 * middle), step(0.10, 0.34, noise(x, z, 88, SEED + 80, 3) + 0.5 * step(0.12, 0.3, lean) - 0.16) * step(620, 720, x) * step(15, 12, h))
    copse = np.maximum.reduce([step(-3, 3, radius - np.hypot(x - px, z - pz) + 3 * r["small"]) for px, pz, radius in COPSES + KNOLLS])
    wood = oak * free * step(-6, -14, r["base"]) * step(1.0, 2.6, shore * 0.3) * (r["ramp"] < 0.02) * step(-0.24, -0.08, 0.7 * noise(x, z, 27, SEED + 81, 3) + 0.45 * noise(x, z, 75, SEED + 89, 2)) * step(12, 20, r["fort"]) * (r["pit"] < -4) * (r["rubble"] < 0.1) * (h > 3.05)
    r["heath"], r["wood"] = heath.astype(np.float32), np.maximum(wood * (1 - 0.8 * heath), copse * step(5, 8, r["road"]) * (shore > 4)).astype(np.float32)
    field = dry * step(-2, -8, r["pit"]) * (1 - heath) * step(12, 20, shore) * step(0.34, 0.2, lean) * (1 - step(0.3, 0.6, r["wood"]))
    fx, fz = bend(w, SEED + 82, (260, 60), (80, 12), (24, 2.5))
    line, plot = farmland(0.94 * fx + 0.34 * fz, 0.94 * fz - 0.34 * fx, 96, SEED + 83)
    r["field"], r["line"], r["plot"] = field.astype(np.float32), line, plot
    gap = noise(x, z, 34, SEED + 84, 2) < -0.42
    edge = (field > 0.5) & ~gap & (r["base"] < -7) & (r["ramp"] < 0.02) & (r["mound"] < -3) & (r["road"] > 8) & (h > 3.4) & (r["vents"] > 24)
    r["hedge"] = (edge & (line < 1.7) & (windy < 0.35)).astype(np.float32)
    r["walls"] = (edge & (windy >= 0.35)) * step(1.6, 0.5, line)
    r["height"] = (h + 0.85 * r["walls"]).astype(np.float32)
    r["windy"] = windy


def settle(w, r):
    """The fishing village, farms, the lighthouse, boats and the wreck."""
    dice = np.random.default_rng(SEED + 5)
    x, z = w.x, w.z
    houses, taken = [], []
    def put(name, hx, hz, turn, close=2.5):
        half = max(SIZE[name]) / 2 + close
        if any(np.hypot(hx - q[0], hz - q[1]) < half + q[2] for q in taken) or pick(r["road"], [hx], [hz])[0] < SIZE[name][1] / 2 + 5 or pick(r["built"], [hx], [hz])[0] or pick(r["height"], [hx], [hz])[0] < 3.3:
            return
        taken.append((hx, hz, half - close))
        houses.append((name, hx, hz, turn))
    gz, gx = np.gradient(blur(r["road"], 2), GRID)
    def beside(vx, vz, radius, names, share, tries):
        for _ in range(tries):
            hx, hz = vx + dice.uniform(-radius, radius), vz + dice.uniform(-radius, radius)
            if np.hypot(hx - vx, hz - vz) < radius:
                put(dice.choice(names, p=share), hx, hz, math.atan2(-float(pick(gx, [hx], [hz])[0]), -float(pick(gz, [hx], [hz])[0])) + dice.normal(0, 0.12))
    for v in VILLAGES:
        beside(*v, ["norman-a", "norman-b", "farmhouse", "fishing-hut"], [.36, .38, .10, .16], 260)
    for f in FARMS:
        beside(*f, ["farmhouse", "norman-b", "norman-a"], [.5, .25, .25], 16)
    houses += [("lighthouse", 158, 684, 0.4), ("storm-watch", 1374, 858, 0.3)]          # the tower with its chimney stands over the shaft of the old mine
    built = r["built"]
    for name, hx, hz, turn in houses:
        c, q = np.cos(turn), np.sin(turn)
        dx, dz = x + GRID / 2 - hx, z + GRID / 2 - hz
        inside = (np.abs(dx * c - dz * q) < SIZE[name][0] / 2) & (np.abs(dx * q + dz * c) < SIZE[name][1] / 2)
        built[inside & (built == 0)] = 2
    r["houses"] = houses


def paint(w, r):
    x, z, h, shore = w.x, w.z, r["height"], r["shore"]
    large, middle, small, fine = r["large"], r["middle"], r["small"], r["fine"]
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    ragged = 0.5 * middle + 0.3 * small + 0.25 * fine
    # ---- Sand and mud ----
    pic = lerp(c3("796f5b") * ones, c3("b7a886"), step(0.05, 1.5, h + 0.35 * middle + 0.12 * fine))
    runs = ridges(x, z, 9, SEED + 31, octaves=3, stretch=2.8, turn=70)
    pic = pic * (1 - 0.14 * step(0.80, 0.98, runs) * step(1.3, 0.6, h) + 0.07 * noise(x, z, 4.5, SEED + 32, 3, stretch=2.4, turn=20))[..., None]
    pic = lerp(pic, c3("c8b994"), 0.6 * step(0.40, 0.90, r["bank"] + 0.25 * middle) * step(0.4, 1.1, h))
    pic = lerp(pic, c3("8b8068"), 0.5 * step(0.05, 0.6, noise(x, z, 56, SEED + 30, 4, stretch=1.7, turn=20)) * step(1.7, 0.9, h))
    mud = r["muddy"] * step(2.4, 1.6, h)
    pic = lerp(pic, lerp(c3("5f5641") * ones, c3("82775c"), step(-0.3, 0.6, ragged + 0.3 * h)), 0.92 * step(0.3, 0.8, mud + 0.25 * middle))
    pic = lerp(pic, c3("59603a"), 0.5 * mud * step(0.2, 0.6, noise(x, z, 24, SEED + 33, 4)) * step(0.4, 1.0, h))         # sea grass
    pic = lerp(pic, c3("594f3d"), 0.65 * step(0.12, 0.7, r["runnel"]))
    q = step(0.15, 0.95, r["quick_in"] + 0.5 * noise(x, z, 13, SEED + 50, 4) - 0.1) * step(-0.05, 0.3, r["quick_in"])         # quicksand: dark, wet and shining in patches, with soft borders
    wet = lerp(c3("4c4536") * ones, c3("6e6a5c"), step(-0.3, 0.5, noise(x, z, 9, SEED + 51, 3, stretch=1.8, turn=20)))
    pic = lerp(pic, lerp(wet, c3("8f938c"), 0.5 * step(0.25, 0.6, noise(x, z, 15, SEED + 52, 3))), 0.88 * q)
    weed = step(0.30, 0.62, noise(x, z, 34, SEED + 34, 4)) * step(1.4, 0.4, h) * (1 - r["muddy"])
    pic = lerp(pic, c3("4a4a33"), 0.45 * weed)
    pic = lerp(pic, c3("55543f"), step(0.0, -1.6, h))
    # ---- Salt marsh ----
    m = lerp(c3("6a7341") * ones, c3("988f55"), step(-0.2, 0.6, large + ragged))
    m = lerp(m, c3("7e5a48"), 0.6 * step(0.1, 0.6, noise(x, z, 30, SEED + 24, 3)))
    m = m * (1 + 0.20 * noise(x, z, 5, SEED + 35, 3))[..., None]
    pic = lerp(pic, lerp(m, c3("4b4434"), step(0.2, 0.8, r["mcut"])), r["marsh"])
    # ---- Grass, then fields, heath and wood on it ----
    wander = noise(x, z, 9, SEED + 29, 4, rough=0.65)
    g = lerp(c3("5d7139") * ones, c3("8a8750"), step(-0.4, 0.8, 0.7 * large + 0.5 * middle + 0.5 * wander))
    g = lerp(g, c3("94794c"), 0.4 * step(0.35, 0.7, noise(x, z, 28, SEED + 25, 4) + 0.3 * wander))
    g = g * (1 + 0.18 * noise(x, z, 4.2, SEED + 37, 3) + 0.08 * fine)[..., None]
    pic = lerp(pic, g, step(2.3, 3.2, h + 0.3 * small) * np.maximum(step(-1, 3, shore), r["isle"] > -6))
    crops = np.stack([colour(t) for t in ("5a6a39", "667343", "525f34", "757a48", "857f50", "616f3e", "94855a", "6b5a44", "6c7646", "505f36", "7a6a4c", "5e6c3c")])
    who = r["plot"]
    f = crops[(who * 997).astype(int) % len(crops)]
    u = x * np.cos(6 * who) + z * np.sin(6 * who)
    f = f * (1 + 0.08 * np.sin(u * 2 * np.pi / 3.0) * (np.mod(who * 13, 1) > 0.5) + 0.12 * middle + 0.10 * wander)[..., None]
    f = lerp(f, g, 0.25 + 0.3 * step(0, 0.6, noise(x, z, 40, SEED + 36, 3)))
    f = lerp(f, c3("46562c"), 0.6 * step(3.4, 1.2, r["line"] + fine))
    pic = lerp(pic, f, r["field"])
    # Heath: brown heather, purple where it still flowers, rust of the bracken, gorse, and bare paths of the wind.
    e = lerp(c3("5b4a3c") * ones, c3("6d5560"), step(-0.05, 0.5, noise(x, z, 36, SEED + 26, 4) + 0.3 * wander))
    e = lerp(e, c3("7c5533"), 0.7 * step(0.1, 0.5, noise(x, z, 26, SEED + 27, 4) + 0.3 * middle))
    e = lerp(e, c3("66682f"), 0.7 * step(0.22, 0.5, noise(x, z, 17, SEED + 28, 3) + 0.2 * wander))
    e = lerp(e, c3("8b8258"), 0.55 * step(0.42, 0.7, noise(x, z, 21, SEED + 38, 3)))
    e = e * (1 + 0.24 * noise(x, z, 4.6, SEED + 39, 3) + 0.12 * fine)[..., None]
    pic = lerp(pic, e, 0.95 * step(0.12, 1.0, r["heath"] + 0.42 * noise(x, z, 21, SEED + 88, 4, rough=0.65, stretch=1.8, turn=52) + 0.22 * fine + 0.05))
    pic = lerp(pic, lerp(c3("4a4427") * ones, c3("6a5230"), 0.5 + ragged), 0.9 * step(0.25, 0.6, r["wood"]))
    pic = lerp(pic, c3("39421f"), 0.8 * blur(r["hedge"], 0.8))
    # The bases: grazed turf, worn where people walk, with the lines of old fields.
    top = step(0.4, 0.75, r["top"] + 0.2 * fine) * (r["shore"] > 0)
    t = lerp(g, f, 0.45)
    t = lerp(t, c3("8f7a52"), 0.5 * step(0.28, 0.66, noise(x, z, 30, SEED + 40, 4) + 0.3 * wander))
    pic = lerp(pic, t, top)
    # ---- Polders, dyke, dunes ----
    p = crops[(r["who"] * 991).astype(int) % len(crops)] * (1 + 0.1 * middle + 0.07 * fine)[..., None]
    p = lerp(p, c3("38402c"), 0.85 * step(0.3, 0.8, r["ditch"]))
    pic = lerp(pic, p, r["polder"])
    pic = lerp(pic, lerp(c3("5f7538") * ones, c3("7f8a4c"), 0.5 + middle), step(0.15, 0.4, r["on_dyke"]) * (h > 2.2))
    beach = step(-6, 1, shore) * step(24, 10, shore + 7 * middle) * (1 - r["cliff"]) * step(0.5, 0.2, r["muddy"]) * step(0.36, 0.28, r["wild"] - 0.02)
    bar = step(25, 17, r["bar"] + 3 * small) * step(0.7, 1.5, h) * (r["fort"] > 3)
    beach = np.maximum(beach, bar)
    sand = lerp(c3("c2b38d") * ones, c3("d3c5a0"), 0.5 + ragged)
    sand = lerp(sand, lerp(c3("9a958a") * ones, c3("b9b2a2"), 0.5 + 0.6 * fine + 0.5 * small), 0.75 * bar * step(18, 6, r["bar"] + 5 * middle))       # pebbles on its back
    pic = lerp(pic, sand, np.maximum(beach, r["dunes"]))
    pic = lerp(pic, lerp(c3("8f8b5c") * ones, c3("6f7648"), 0.5 + ragged), 0.9 * r["dunes"] * step(-0.12, 0.35, noise(x, z, 15, SEED + 41, 4) + 0.1 - 0.35 * step(0.72, 0.97, r["crest"])))
    # ---- Rock: beds of slate and sandstone, folded, with lichen above and weed below ----
    lean = slope(blur(h, 0.8))
    bed, part = np.floor(r["beds"]).astype(int), np.mod(r["beds"], 1.0)
    tones = np.stack([colour(t) for t in ("67635c", "716b61", "7b7263", "6b665e", "847967", "625f59", "766c60")])
    rock = tones[(bed * 5 + bed // 3) % len(tones)] * (0.92 + (0.16 * step(0.0, 0.45, part) - 0.14 * step(0.86, 1.0, part)) * step(-0.4, 0.4, noise(x, z, 48, SEED + 18, 3)) + 0.20 * noise(x, z, 5, SEED + 43, 3) + 0.14 * noise(x, z, 26, SEED + 42, 3))[..., None]
    cracks = step(0.90, 0.99, ridges(x, z, 22, SEED + 44, octaves=2, stretch=1.8, turn=-52))
    rock = rock * (1 - 0.35 * cracks)[..., None]
    rock = lerp(rock, c3("96854f"), 0.35 * step(0.2, 0.6, noise(x, z, 9, SEED + 45, 3)) * step(3.4, 4.6, h))
    rock = lerp(rock, c3("44452c"), 0.55 * step(2.6, 1.4, h + 0.7 * small) * step(-0.25, 0.35, noise(x, z, 13, SEED + 46, 3) + 0.15))
    pools = r["rocky"] * step(0.45, 0.6, noise(x, z, 11, SEED + 47, 2)) * (h < 1.4)
    rock = lerp(rock, c3("2c3f42"), 0.7 * pools)
    steep = np.maximum(step(0.55, 0.95, lean + 0.12 * fine) * (h > 0.7) * (r["on_dyke"] < 0.1) * (r["dunes"] < 0.2) * step(0.1, 0.3, np.maximum(r["cliff"], np.maximum(step(-12, -4, r["isle"]), np.maximum(step(-9, -2, r["stack"]), 0.6 * (r["ramp"] < 0.1))))), r["rocky"] * step(-0.9, 0.0, h) * step(2.6, 1.7, h))
    isle = step(-8, -3, r["isle"]) * (h > 1) * step(0.0, 0.5, 0.35 + 0.9 * noise(x, z, 26, SEED + 49, 4) + 0.5 * step(14, 2, r["isle"]) - 0.4 * step(16, 6, r["fort"]) * (r["isle"] > 10))
    steep = np.maximum(np.maximum(steep, isle), step(-3, 0, r["stack"]) * step(1.05, 0.6, 0.6 + 0.6 * middle - 0.2 * lean) * (h > 1))
    pic = lerp(pic, rock, 0.96 * np.clip(steep, 0, 1) * (r["fort"] > 3))
    # Broken walls, the quarry and its heaps.
    heap = lerp(c3("6f6a60") * ones, c3("9b9384"), step(-0.5, 0.6, noise(x, z, 4, SEED + 53, 3) + 0.3 * small))
    pic = lerp(pic, heap, 0.92 * step(0.25, 0.65, r["rubble"] + 0.25 * fine))
    mine = lerp(c3("625f59") * ones, c3("928d81"), 0.5 + 0.5 * middle + 0.6 * noise(x, z, 6, SEED + 54, 3))
    mine = lerp(mine, c3("6a7046"), 0.7 * step(0.05, 0.5, noise(x, z, 17, SEED + 56, 4)))                  # grass comes back on what they threw away
    pic = lerp(pic, mine, 0.9 * step(-4, 2, r["pit"] + 4 * small + 3 * fine) * (r["road"] > 3))
    pic = lerp(pic, c3("5c5238"), 0.6 * step(9, 6, r["lane"]) * (r["fort"] > 4))
    # ---- What people made ----
    stone = lerp(c3("6f6a60") * ones, c3("918976"), step(-0.4, 0.6, middle + 0.6 * small))
    pic = lerp(pic, c3("7c776b"), 0.85 * step(0.3, 0.8, r["walls"]))
    earth = r["ramp"] * step(0.02, 0.1, r["fall"]) * step(1.0, 0.9, r["fall"])
    pic = lerp(pic, lerp(c3("7f7450") * ones, c3("9a8a62"), 0.5 + ragged), 0.5 * earth)
    tracks = step(3.6, 2.4, r["road"] + 0.8 * fine) * (h > 2.6)
    pic = lerp(pic, c3("6d6a45"), 0.5 * step(7, 4, r["road"] + 1.5 * small) * (h > 2.6))
    pic = lerp(pic, lerp(c3("8f8468") * ones, c3("a89c7c"), 0.5 + ragged), 0.88 * tracks)
    pic = lerp(pic, c3("777a4a"), 0.45 * step(0.8, 0.2, r["road"] + 0.2 * fine) * tracks)                                        # grass in the middle of the track
    people = step(-7, 0, r["mound"])
    pic = lerp(pic, lerp(c3("8a7f63") * ones, c3("6f7a44"), step(-0.2, 0.4, middle + small)), 0.8 * people * (tracks < 0.3))
    cause = step(5.0, 3.6, r["cause"] + 0.7 * fine) * (h < 2.6)
    pic = lerp(pic, lerp(stone, c3("4b4b36"), 0.35 * step(0.0, 0.5, small)), 0.92 * cause)
    ragged_way = r["gate_way"] * step(17, 7, r["fort"] + 4 * middle + 3 * small) * (r["rubble"] < 0.3)
    paved = np.maximum(np.maximum(r["court"].astype(np.float32), step(0.2, 0.7, ragged_way)), step(-0.5, 0.5, r["quay"] + 0.3 * fine))
    yard = lerp(lerp(stone, c3("b3a688"), 0.55), c3("6c7446"), np.maximum(0.45 * step(0.05, 0.45, noise(x, z, 19, SEED + 48, 4) + 0.2 * small), 0.85 * r["lawn"]))
    pic = lerp(pic, yard, 0.95 * np.maximum(paved, step(4.5, 2.5, r["fort"] + fine)))
    pic *= (1 + 0.05 * fine + 0.05 * large)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=np.clip(steep, 0, 1), mud=mud, paved=np.maximum(np.maximum(paved, cause), 0), tracks=np.maximum(tracks, 0.4 * people), top=top, sandy=np.maximum(beach, r["dunes"]))


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    lay = lambda name, where: kind.__setitem__(where, KINDS.index(name))
    lay("mud", (share(r["muddy"]) > 0.5) | (h < -0.2))
    lay("rock", share(r["rocky"]) > 0.5)
    lay("quicksand", share(r["quick_in"]) > 0.5)
    lay("meadow", share(r["marsh"]) > 0.5)
    lay("grass", (h > 2.75) & (share(r["shore"]) > 1) | (share(r["isle"]) > 0) | (share(r["stack"]) > 2))
    lay("rock", share(r["rubble"]) > 0.5)
    lay("gravel", (share(r["pit"]) > 0) & (h > 3))
    lay("field", (share(r["field"]) > 0.5) | (share(r["polder"]) > 0.5))
    lay("dune", share(r["dunes"]) > 0.5)
    lay("grass", (share(r["top"]) > 0.6) | (share(r["on_dyke"]) > 0.4) & (h > 2))
    lay("forest", share(r["wood"]) > 0.5)
    lay("hedge", share(r["hedge"]) > 0.45)
    lay("grass", (share(r["ramp"]) > 0.5) & (h > 2.5))
    lay("road", (share(r["road"]) < 4) & (h > 2.4) | (share(r["cause"]) < 5) & (h < 2.6) | (share(r["gate_way"]) > 0.5) | (share(r["court"]) > 0.5) | (share(r["quay"]) > 0))
    built = r["built"]
    lay("wall", share(built == 1) >= 0.5)
    lay("block", share(built == 2) >= 0.5)
    lay("house", share(built == 3) >= 0.5)
    return h, kind


# Where vents and salvage should be, for each start in order. The search below takes the places near them that all starts reach equally soon.
OWN = [("home", "vent", [[(276, 462), (408, 372)], [(900, 160), (800, 200)], [(1080, 712), (1050, 600)], [(500, 952), (610, 870)]]),
       ("field", "vent", [[(428, 302), (236, 520)], [(968, 244), (900, 338)], [(976, 808), (1026, 522)], [(688, 850), (662, 982)]]),
       ("flats", "vent", [[(400, 575), (330, 620)], [(700, 430), (870, 20)], [(880, 610), (1110, 900)], [(600, 764), (640, 1050)]]),
       ("sea", "vent", [[(120, 170), (60, 360)], [(620, 20), (600, -20)], [(960, 1080), (1050, 1080)], [(220, 1130), (400, 1220)]]),
       ("flats", "salvage", [[(420, 560), (250, 640)], [(640, 460), (760, 450)], [(860, 520), (890, 660)], [(560, 750), (690, 740)]]),
       ("flats", "salvage", [[(500, 450), (390, 560)], [(830, 20), (580, 440)], [(1130, 890), (840, 560)], [(700, 1030), (480, 740)]])]
COURTS = ("Tempest Vent", "Gun Rock Vent", "Narrows Vent", "Moor Vent")          # these lie inside the forts
SHARED = [("Tempest Vent", "field", [(700, 572)]), ("Gun Rock Vent", "field", [(404, 668)]), ("Narrows Vent", "field", [(566, 158)]), ("Moor Vent", "field", [(1040, 402)]), ("Polder Vent", "field", [(788, 840)]),
          ("Riverhead Vent", "field", [(1450, 280), (1330, 180)]), ("Mine Vent", "field", [(1442, 896), (1450, 690)]), ("Reef Vent", "flats", [(700, 1150), (800, 1150)]), ("Lighthouse Vent", "sea", [(60, 760), (180, 790)]), ("South Sea Vent", "sea", [(630, 1272), (56, 930)])]
SHARED_SALVAGE = [(560, 560), (320, 730), (860, 460), (780, 700), (1200, 900), (1330, 720), (740, 1180), (518, 706)]
NAMES = {"home": ["Cape Vent", "Oakwater Vent", "Farm Vent", "Head Vent"], "field": ["West Field Vent", "Hill Vent", "Dune Vent", "Polder Side Vent"], "flats": ["Cape Sands Vent", "North Sands Vent", "Beach Vent", "South Sands Vent"], "sea": ["Stacks Vent", "Ria Mouth Vent", "Lee Sea Vent", "Cove Sea Vent"]}


def plan(w, r, h, kind):
    from check_big import SHIP, TANK, Land
    out = {"title": "Storm Coast", "about": "The end of a wild Atlantic land. Storms have torn its west into cliffs and stacks, the lee has beaches and woods. An old sea fort in the bay is an island at Flood.",
           "starts": [{k: s[k] for k in ("land", "sea", "harbour", "front")} | {"landReach": 42, "seaReach": 24} for s in START], "vents": [], "salvage": [], "forts": r["forts"],
           "bridges": [{"name": n, "from": a, "to": b, "wide": 16, "deck": DECK} for n, a, b in BRIDGES],
           "lands": [["Tidal bay", "At Ebb the fast way to everywhere, and to the fort. The Flood covers all of it."], ["Rock platforms", "Rough and slow, but the only way to the broken wall of the fort."], ["Heath and cliffs", "High ground sees far. Few ways lead up."],
                     ["Fields with walls and hedges", "Hedges stop wheels, slow tanks and hide soldiers."], ["Oak woods and mud flats", "The ria winds deep into the land. Its bridge keeps ships out until it falls."], ["Polders and the sluice", "Low fields behind a dyke, and the Flood takes one row after the other. Break the sluice and ships sail into the basin."],
                     ["The long ria", "A river that the sea has drowned. Its far bank has a village and an old mine, and the Tin Bridge is the short way there."]]}
    land_, count = Land(h, kind, out), len(START)
    ways = {"tank": [land_.drive(TANK, 0, s["land"]) for s in START], "ship": [land_.drive(SHIP, 2, s["sea"]) for s in START]}
    shape = lambda t: np.asarray(t).reshape(h.shape)
    ways = {k: np.stack([shape(t) for t in v]) for k, v in ways.items()}
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1.0
    even = nd.binary_erosion(land_.level & ~land_.barred[TANK] & (land_.tall == 0) & ~land_.ramp & ~land_.quick & ~land_.deck, np.ones((9, 9)))
    road = (cells(r["road"].astype(np.float32), w) > 12) & ~nd.binary_dilation(land_.ramp, np.ones((15, 15)))
    fits = {"home": even & (h > 3.2) & road & (cells(r["base"], w) > 8), "field": even & (h > 3.05) & road & (cells(r["base"], w) < 0) & (cells(r["fort"].astype(np.float32), w) > 8), "flats": even & (h > 0.15) & (h < 1.7) & ~nd.binary_dilation(land_.ramp, np.ones((15, 15))), "sea": nd.binary_erosion(land_.never[SHIP], np.ones((13, 13)))}
    taken = []
    def clear(gap):
        free = np.ones(h.shape, bool)
        for (px, pz), more in taken:
            free &= np.hypot(cx - px, cz - pz) > max(gap, more)
        return free
    def nearest(ground, hint, gap):
        ok = fits[ground] & clear(gap)
        n = np.where(ok, np.hypot(cx - hint[0], cz - hint[1]), 1e9).argmin()
        spot = (float(cx.flat[n]), float(cz.flat[n]))
        taken.append((spot, gap))
        return spot
    for s in START:
        taken += [(s["land"], 46), (s["harbour"], 52), (s["front"], 34)]
    court = even & (cells(r["fort"].astype(np.float32), w) < -5) & ~nd.binary_dilation(land_.ramp, np.ones((13, 13)))
    for name, ground, hints in SHARED:
        if name in COURTS:
            n = np.where(court, np.hypot(cx - hints[0][0], cz - hints[0][1]), 1e9).argmin()
            places = [(float(cx.flat[n]), float(cz.flat[n]))]
            assert math.dist(places[0], hints[0]) < 22, f"no room for {name} in its court"
            taken.append((places[0], 44))
        else:
            own = [(tuple(p), 46) for g, _, t in OWN if g == ground == "field" for q in t for p in q]      # those places are kept for their owners
            taken += own
            places = [nearest(ground, q, 44) for q in hints]
            taken = [q for q in taken if q not in own]
        out["vents"].append({"name": name, "ground": ground, "start": None, "places": places})
    found = [{} for _ in START]
    for group, (ground, what, hints) in enumerate(OWN):
        t, gap = ways["ship" if ground == "sea" else "tank"], 44 if what == "vent" else 34
        for choice in range(2):
            best = None
            free = clear(gap)
            sets = []
            for n in range(count):
                first = t[n] <= 0.86 * np.min(np.delete(t, n, 0), axis=0)
                ok = np.nonzero(fits[ground] & free & first & np.isfinite(t[n]))
                off = np.hypot(cx[ok] - hints[n][choice][0], cz[ok] - hints[n][choice][1])
                keep = np.argsort(off)[:6000]
                sets.append((t[n][ok][keep], off[keep], cx[ok][keep], cz[ok][keep]))
            assert all(len(q[0]) for q in sets), (ground, what, choice, [len(q[0]) for q in sets])
            for aim in np.arange(6, 90, 0.5):
                pick_, cost = [], 0
                for q in sets:
                    v = q[1] + 1e6 * (np.abs(q[0] - aim) > max(0.5, 0.025 * aim))
                    m = int(v.argmin())
                    pick_.append((float(q[2][m]), float(q[3][m])))
                    cost += min(v[m], 1e6) ** 1.3
                if min(math.dist(a, b) for i, a in enumerate(pick_) for b in pick_[:i]) > gap and (best is None or cost < best[0]):
                    best = cost, aim, pick_
            print(f"{what} {ground} {choice + 1}: {best[1]:.0f} s, from the wished places {' '.join(f'{math.dist(p, hints[n][choice]):.0f}' for n, p in enumerate(best[2]))} m")
            for n in range(count):
                found[n].setdefault(group, []).append(best[2][n])
                taken.append((best[2][n], gap))
    for group, (ground, what, _) in enumerate(OWN):
        for n in range(count):
            if what == "vent":
                out["vents"].append({"name": NAMES[ground][n], "ground": ground, "start": n, "places": found[n][group]})
            else:
                out["salvage"].append({"start": n, "places": found[n][group]})
    for q in SHARED_SALVAGE:
        out["salvage"].append({"start": None, "places": [nearest("flats", q, 30)]})
    out["first"] = 1            # the game counts from Oakwater: a duel uses the first two starts, and Oakwater against the farm is the most even pair (20 to 19)
    return out


def stuff(w, r, more):
    share, h, fine = {"sand": np.ones(w.shape, np.float32)}, r["height"], r["fine"]
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.8 * step(1.3, 0.6, h) * step(-1.5, 0, h) * (1 - r["muddy"]))
    lay("mud", np.maximum(np.maximum(0.9 * step(0.2, 0.8, more["mud"]), 0.8 * step(0.2, 0.7, r["runnel"])), 0.95 * r["quick_in"]))
    lay("grass", step(2.3, 3.2, h) * np.maximum(step(-1, 3, r["shore"]), r["isle"] > -6) * (1 - more["sandy"]))
    lay("meadow", np.maximum(np.maximum(r["marsh"], r["polder"]), np.maximum(0.8 * r["field"], r["heath"])) * (1 - more["top"]))
    lay("meadow", 0.5 * r["dunes"] * step(-0.12, 0.35, noise(w.x, w.z, 15, SEED + 41, 4)))
    lay("forest", step(0.25, 0.6, r["wood"]))
    lay("rock", np.maximum(more["steep"] * (r["fort"] > 3), np.maximum(step(0.25, 0.65, r["rubble"]), 0.8 * step(-3, 1, r["pit"]))))
    lay("mud", 0.75 * more["tracks"])
    lay("paving", np.maximum(more["paved"], step(0.3, 0.8, r["walls"])))
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    all_ = list(r["things"])
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.0: all_.append((name, x, z, size, turn, sink))
    lean, bare = slope(blur(h, 1.5)), (r["built"] == 0) & (r["road"] > 5) & (r["cause"] > 6) & (r["fort"] > 5)
    for name, hx, hz, turn in r["houses"]:
        put(name, hx, hz, 1.0, turn)
    add("jungle", np.where((r["wood"] > 0.4) & bare, 0.97, 0), 260000, (0.8, 1.35), 0.5, gap=5)
    gz, gx = np.gradient(blur(r["line"], 1.5), GRID)
    for name, hx, hz, size, _, sink in scatter(dice, "hedge", 0.95 * r["hedge"], 200000, (0.85, 1.15), 0.2, gap=4.4):
        put(name, hx, hz, size, np.arctan2(float(pick(gx, [hx], [hz])[0]), float(pick(gz, [hx], [hz])[0])), sink)
    rim = blur(r["wood"], 7) * (r["wood"] < 0.3) * bare * (h > 3.3) * (r["base"] < -6) * (r["ramp"] < 0.02) * (r["pit"] < -3) * (r["vents"] > 18)            # single trees around the woods
    add("jungle", 0.55 * rim, 120000, (0.5, 1.15), 0.4, gap=9)
    add("shrub", 0.5 * rim, 60000, (0.4, 0.8), 0.15, gap=5)
    add("jungle", 0.10 * r["hedge"], 200000, (0.5, 0.95), 0.4, gap=16)
    heath = step(0.4, 0.7, r["heath"]) * bare * (lean < 0.9)
    add("shrub", heath * step(0.05, 0.4, noise(x, z, 17, SEED + 28, 3)) * 0.5, 60000, (0.35, 0.8), 0.15, gap=4)
    add("shrub", 0.05 * (r["field"] > 0.5) * bare * step(5, 2, r["line"]) + 0.16 * (r["dunes"] > 0.6), 60000, (0.3, 0.7), 0.15, gap=5)
    add("reeds", 0.75 * r["marsh"] * step(0.7, 0.8, r["muddy"]) * step(-14, -2, r["shore"]) * step(0.0, 0.3, noise(x, z, 34, SEED + 85, 2)) + 0.5 * r["polder"] * step(0.3, 0.7, r["ditch"]), 60000, (0.7, 1.1), 0.1, gap=2.6)
    platform = r["rocky"] * (h > -1.2) * (h < 2.4) * bare
    foot = step(16, 3, -r["shore"]) * (r["shore"] < 0) * r["cliff"]
    calm = np.minimum.reduce([np.hypot(x - f["middle"][0], z - f["middle"][1]) - f["reach"] for f in r["forts"]]) > 22
    add("rocks", (0.05 * platform + 0.40 * foot * platform) * (h > 0) * calm, 60000, (0.35, 1.1), 0.5, power=2.0, gap=6)
    add("boulder", (0.04 * platform + 0.45 * foot * platform) * (h > 0) * calm, 60000, (0.25, 0.9), 0.3, power=2.0, gap=3)
    base = np.minimum.reduce([np.hypot(x - s["land"][0], z - s["land"][1]) for s in START])
    add("sheep", 0.10 * (r["field"] > 0.7) * bare * (lean < 0.25) * (np.mod(r["plot"] * 7, 1) < 0.22) * (r["mound"] < -6) * (r["line"] > 4) * (base > 70), 60000, (0.95, 1.1), 0.0, gap=6)
    for bx, bz, turn in ((1376, 268, 0.7), (1398, 290, 1.9), (1180, 800, 2.1), (858, 452, 0.5), (874, 470, 2.2), (842, 446, 1.2), (900, 478, 0.2), (786, 420, 1.8), (1012, 836, 1.4), (720, 268, 0.9), (508, 286, 2.7)):
        put("trawler", bx, bz, 1.0, turn, 0.1)
    put("pier", 872, 446, 1.0, 0.9), put("pier", 862, 460, 1.0, 0.9)
    add("boulder", 0.3 * step(3, 0, np.abs(r["pit"] - 2.5)) * (h > 5) * (x > 1385), 200000, (0.3, 0.9), 0.3, power=1.5, gap=3)
    put("crates", 1434, 878, 1.0, 0.5), put("drums", 1430, 884, 1.0, 0.2)
    put("shipwreck", 262, 690, 1.0, 0.7, 0.6), put("shipwreck", 756, 1150, 1.0, 2.3, 0.8)
    for n in range(4):
        put("pier", 1010, 768 + 18 * n, 1.0, math.pi / 2)          # the quay of Lee Farms
    put("pier", 1372, 250, 1.0, 0.4), put("crates", 1006, 790, 1.0, 0.3), put("crates", 1008, 812, 1.0, 1.3), put("drums", 1005, 800, 1.0, 0.8)
    add("rocks", 0.5 * step(0.4, 0.7, r["rubble"]) * (r["fort"] > 3), 120000, (0.18, 0.5), 0.3, power=2.0, gap=3.4)
    add("boulder", 0.7 * step(0.4, 0.7, r["rubble"]) * (r["fort"] > 3), 120000, (0.25, 0.8), 0.3, power=2.0, gap=2.4)
    beach = step(12, 3, -r["shore"]) * (r["shore"] < 2) * (x < 520) * (r["basin"] < 0.2) * (h > 0.2) * bare         # storms throw boulders into the ends of the gullies
    add("boulder", 0.45 * beach * step(90, 50, np.minimum(np.hypot(x - 306, z - 302), np.hypot(x - 438, z - 966))), 120000, (0.3, 0.9), 0.3, power=1.5, gap=2.6)
    for px, pz, turn, rows in ((800, 34, 0.5, 7), (620, 440, 0.15, 6)):
        for n in range(rows):
            for m in range(5):
                qx, qz = px + (n - rows / 2) * 6 * math.cos(turn) - (m - 2) * 8.4 * math.sin(turn), pz - (n - rows / 2) * 6 * math.sin(turn) - (m - 2) * 8.4 * math.cos(turn)
                if -0.7 < pick(h, [qx], [qz])[0] < 1.6 and pick(r["runnel"], [qx], [qz])[0] < 0.2:
                    put("mussel-poles", qx, qz, 1.0, turn + math.pi / 2, 0.2)
    return all_


if __name__ == "__main__":
    big.main(sys.modules[__name__])
