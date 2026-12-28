namespace TidebreakWars.Rules;

/// <summary>What the land of a map does once or twice in a match.</summary>
public enum WildKind : byte { Volcano }

/// <summary>A point of a stream of lava.</summary>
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
    /// <summary>How long everybody knows it before it begins, how long rocks fall, and when all is over, in seconds.</summary>
    public const int Told = 75, Rocks = 130, Lasts = 230;
    /// <summary>How far beside a stream it is dangerous, in m.</summary>
    public const int Beside = 58;

    public static WildPlan? Of(string map) => map switch { "ember" => _ember, _ => null };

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
