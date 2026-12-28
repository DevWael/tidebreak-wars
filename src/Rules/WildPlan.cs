namespace TidebreakWars.Rules;

/// <summary>What the land of a map does once or twice in a match.</summary>
public enum WildKind : byte { Volcano, Slide, Whirl, Sand }

/// <summary>A point of a stream of lava or of falling rock, or of the way of a whirlwind.</summary>
/// <param name="X">In m, like all numbers here but Second.</param>
/// <param name="Half">Half of its width, without the slope at its side.</param>
/// <param name="Top">How high the lava stands above low water, in cm. Below the ground there is none.</param>
/// <param name="Second">When it gets there, in seconds after the land wakes.</param>
public readonly record struct Bend(int X, int Z, int Half, int Top, int Second);

/// <summary>A place where it can happen.</summary>
/// <param name="Peak">The middle of it, in m.</param>
/// <param name="Reach">How far around the peak it is dangerous, in m.</param>
/// <param name="Streams">What flows, each from its beginning to its end.</param>
/// <param name="Shore">The number of the first bend of the first stream that lies where somebody can drive. From there on it is dangerous beside it too.</param>
/// <param name="Gift">Where gold lies afterwards, in m.</param>
/// <param name="Wind">Where the smoke goes, for the eye: over the mountains, where nobody fights under it.</param>
public sealed record WildPlace(int[] Peak, int Reach, Bend[][] Streams, int Shore, int[] Gift, int[] Wind);

/// <summary>What each map can do, and where. docs/wild.md says why there.</summary>
public sealed record WildPlan(WildKind Kind, WildPlace[] Places)
{
    /// <summary>How long everybody knows it before it begins, in seconds.</summary>
    public const int Told = 75;
    /// <summary>How long it is dangerous after it has begun, and when all is over, in seconds.</summary>
    public (int Danger, int Lasts) Pace => Kind switch { WildKind.Volcano => (130, 230), WildKind.Slide => (22, 45), WildKind.Whirl => (96, 100), _ => (0, 145) };
    /// <summary>How far beside a stream or a way it is dangerous, in m.</summary>
    public int Beside => Kind == WildKind.Whirl ? 46 : 58;

    public static WildPlan? Of(string map) => map switch { "ember" => _ember, "fjords" => _fjords, "coral" => _coral, "salt-coast" => _salt, _ => null };

    // The side of a mountain breaks off and fills a sound between two neighbours. What was a way for ships is one for tanks then,
    // and it stays dry when the sea rises and the ice is gone.
    private static readonly WildPlan _fjords = new(WildKind.Slide,
    [
        new WildPlace([620, 484], 160,
        [
            [new(680, 497, 10, 1350, 0), new(664, 490, 17, 900, 2), new(640, 484, 21, 620, 4), new(600, 480, 21, 540, 7), new(560, 478, 18, 530, 9), new(538, 480, 13, 480, 11)],
            [new(606, 484, 18, 560, 6), new(604, 522, 15, 500, 10)],
        ], 2, [604, 518], [1, 0]),
        new WildPlace([420, 690], 160,
        [
            [new(436, 776, 11, 2050, 0), new(430, 748, 17, 1150, 2), new(424, 710, 22, 660, 4), new(415, 660, 23, 560, 7), new(408, 615, 21, 530, 9), new(401, 578, 14, 490, 11)],
            [new(416, 670, 20, 570, 7), new(458, 662, 16, 500, 11)],
        ], 2, [455, 662], [1, 0]),
        new WildPlace([1511, 950], 160,
        [
            [new(1500, 834, 14, 2150, 0), new(1503, 862, 18, 1450, 1), new(1506, 896, 22, 880, 3), new(1511, 940, 26, 660, 5), new(1514, 980, 24, 590, 7), new(1518, 1012, 15, 600, 9)],
            [new(1512, 952, 20, 620, 6), new(1556, 950, 17, 520, 10)],
        ], 2, [1552, 951], [1, 0]),
    ]);

    // Each whirlwind is born over deep water inside the ring of islands and goes out between two neighbours. It dies on the
    // reef between them, and what it has torn out of the bottom lies there.
    private static readonly WildPlan _coral = new(WildKind.Whirl,
    [
        new WildPlace([820, 640], 46, [[new(820, 640, 12, 0, 0), new(800, 740, 12, 0, 18), new(700, 810, 12, 0, 40), new(620, 880, 12, 0, 59), new(540, 945, 12, 0, 78), new(500, 930, 12, 0, 92)]], 5, [500, 930], [1, 0]),
        new WildPlace([1120, 660], 46, [[new(1120, 660, 12, 0, 0), new(1040, 725, 12, 0, 19), new(900, 700, 12, 0, 45), new(850, 610, 12, 0, 64), new(890, 510, 12, 0, 80), new(950, 450, 12, 0, 92)]], 5, [950, 450], [1, 0]),
        new WildPlace([1390, 1080], 46, [[new(1390, 1080, 12, 0, 0), new(1340, 990, 12, 0, 19), new(1390, 890, 12, 0, 42), new(1460, 905, 12, 0, 60), new(1530, 830, 12, 0, 88)]], 4, [1530, 830], [1, 0]),
        new WildPlace([880, 1260], 46, [[new(880, 1260, 12, 0, 0), new(960, 1310, 12, 0, 18), new(1030, 1290, 12, 0, 34), new(1050, 1390, 12, 0, 56), new(1090, 1500, 12, 0, 86)]], 4, [1090, 1500], [1, 0]),
    ]);

    // A wall of sand goes over the whole land. The two bends say from where to where its front goes. It harms nobody, and where
    // it goes away the wind has dug out old gold between two neighbours.
    private static readonly WildPlan _salt = new(WildKind.Sand,
    [
        new WildPlace([620, 1180], 0, [[new(-60, 960, 0, 0, 0), new(1980, 960, 0, 0, 80)]], 0, [620, 1180], [1, 0]),
        new WildPlace([1230, 480], 0, [[new(960, 1980, 0, 0, 0), new(960, -60, 0, 0, 80)]], 0, [1230, 480], [0, -1]),
        new WildPlace([1651, 1152], 0, [[new(960, 1980, 0, 0, 0), new(960, -60, 0, 0, 80)]], 0, [1651, 1152], [0, -1]),
        new WildPlace([717, 1434], 0, [[new(-60, 960, 0, 0, 0), new(1980, 960, 0, 0, 80)]], 0, [717, 1434], [1, 0]),
    ]);

    // Each stream runs down the back of a ridge that nobody can climb, over the beach and into the sea. At the foot two arms
    // reach the high ground of both neighbours. So the ridge that parted them has a way around it that no tide closes.
    private static readonly WildPlan _ember = new(WildKind.Volcano,
    [
        new WildPlace([872, 545], 105,
        [
            [new(872, 545, 8, 3100, 0), new(860, 505, 8, 2750, 10), new(848, 462, 8, 2500, 21), new(854, 425, 8, 2300, 30), new(886, 398, 8, 2050, 40), new(918, 376, 8, 1700, 49), new(927, 350, 16, 1050, 56), new(922, 322, 24, 560, 65), new(906, 285, 25, 520, 84), new(890, 240, 24, 480, 108), new(884, 195, 26, 440, 134), new(880, 150, 30, 400, 160), new(876, 122, 22, 330, 176)],
            [new(922, 330, 22, 560, 65), new(890, 330, 20, 540, 80), new(862, 338, 15, 520, 96)],
            [new(922, 328, 22, 560, 65), new(952, 330, 20, 540, 80), new(980, 344, 15, 520, 98)],
        ], 7, [906, 278], [-9, 5]),
        new WildPlace([1470, 1098], 100,
        [
            [new(1470, 1098, 8, 3000, 0), new(1510, 1100, 8, 2700, 10), new(1552, 1086, 8, 2450, 21), new(1586, 1062, 8, 2200, 31), new(1614, 1034, 8, 1800, 41), new(1636, 1012, 16, 1150, 49), new(1666, 1018, 24, 560, 60), new(1702, 1040, 25, 520, 80), new(1738, 1074, 24, 480, 104), new(1775, 1088, 26, 440, 126), new(1812, 1092, 30, 400, 150), new(1842, 1096, 22, 330, 168)],
            [new(1660, 1016, 22, 560, 60), new(1656, 988, 20, 540, 76), new(1636, 966, 15, 520, 94)],
            [new(1660, 1018, 22, 560, 60), new(1660, 1048, 20, 540, 76), new(1642, 1074, 15, 520, 94)],
        ], 6, [1706, 1042], [-10, -2]),
        new WildPlace([914, 1486], 100,
        [
            [new(914, 1486, 8, 3000, 0), new(938, 1522, 8, 2700, 11), new(960, 1562, 8, 2450, 22), new(984, 1600, 8, 2200, 33), new(1018, 1622, 8, 1950, 42), new(1046, 1634, 8, 1500, 49), new(1056, 1656, 18, 800, 56), new(1052, 1680, 24, 560, 66), new(1050, 1724, 25, 520, 88), new(1030, 1770, 24, 480, 114), new(985, 1800, 26, 440, 140), new(944, 1824, 30, 400, 162), new(916, 1840, 22, 330, 176)],
            [new(1050, 1676, 22, 560, 66), new(1014, 1660, 20, 540, 84), new(982, 1634, 18, 530, 102), new(966, 1606, 15, 520, 116)],
            [new(1054, 1676, 22, 560, 66), new(1084, 1664, 20, 540, 82), new(1104, 1642, 15, 520, 98)],
        ], 7, [1050, 1722], [5, -9]),
    ]);
}
