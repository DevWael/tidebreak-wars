namespace TidebreakWars.Rules;

/// <summary>The ground of the drills: a field for each of them on one map, with nothing on it that is there by chance. docs/drills.md has a plan of it.</summary>
internal static class DrillGround
{
    public const string Title = "Drill ground";
    public const int Wide = 320, High = 288;
    private const int Up = 4500, Deep = -8000;      // mm: never under water, and always deep enough for every ship
    /// <summary>The edge of the slope of the hill, and the bottom of the tidal shore.</summary>
    public const int HillFrom = 30, HillTop = 50, HillTo = 74, ShoreFrom = 130, FlatsFrom = 148, SeaFrom = 160;

    /// <summary>The middle of the shoal in the open sea.</summary>
    public const int ShoalX = 160, ShoalY = 271;

    /// <summary>A place in cells.</summary>
    public static int At(int x, int y) => y * Wide + x;

    private static readonly Lazy<bool> _laid = new(Make);

    /// <summary>A map of its own for one drill.</summary>
    public static Map New(SeaSpeed sea = SeaSpeed.LowWater) => _laid.Value ? new Map(Title, null, MatchMode.Bases, sea) : throw new InvalidOperationException();

    private static bool Make()
    {
        var ground = new short[Wide * High];
        var kind = new byte[Wide * High];
        byte grass = Find("grass"), block = Find("block");
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++) (ground[At(x, y)], kind[At(x, y)]) = ((short)HeightAt(x, y), IsHedge(x, y) ? block : grass);
        StartPlace Start(int x, int y, int seaX, int seaY) => new(Mm(x, y), Mm(seaX, seaY), Mm(seaX, seaY), Mm(x + 1, y + 1), 4, 4);
        MapFile.Lay(new MapPlan(Title, "", true, false, [Start(8, 98 - 6, 8, 280), Start(311, 92, 311, 280)], [], [],
            Bridges: [new BridgePlan("Drill bridge", [109_000, 275_000], [109_000, 307_000], 16_000, Up)]), Wide, High, ground, kind);
        return true;

        static int[] Mm(int x, int y) => [x * Map.CellSize + 1000, y * Map.CellSize + 1000];
        static byte Find(string id) => (byte)Array.FindIndex(GroundKind.All, g => g.Id == id);
    }

    // Between two fields nobody gets through, so that no way leads around a drill.
    private static bool IsHedge(int x, int y) => y is 96 or 97 or 98 or 192 or 193 or 194 || y < 96 && x is 156 or 157 or 158 || y is > 98 and < 192 && x is 106 or 107 or 108 or 206 or 207 or 208 || y > 194 && x is 191 or 192 or 193;

    private static int HeightAt(int x, int y)
    {
        if (IsHedge(x, y)) return Up;
        if (y < 96) return x < 156 ? Up : Up + 400 * Math.Clamp(Math.Min(y - HillFrom, HillTo - y), 0, 20);     // plain | hill
        if (y < 192)
        {
            if (x < 106) return y is >= 140 and <= 151 ? Deep : Up;                                             // river
            if (x < 206) return y is >= 143 and <= 148 && x is not (157 or 158) ? 14_000 : Up;                  // cliff with a gap of two cells
            return y < ShoreFrom ? Up : y < FlatsFrom ? Up - 150 * (y - ShoreFrom) : y < SeaFrom ? 1800 - 110 * (y - FlatsFrom) : Math.Max(Deep, 480 - 1200 * (y + 1 - SeaFrom)); // shore, and a bottom without a step, which would stop a hovercraft
        }
        // A shoal: a dry top, a slope that everybody climbs, and a flat around it that the sea takes. Nothing else is near.
        if (Math.Abs(x - ShoalX) < 20 && Math.Abs(y - ShoalY) < 20 && Math.Sqrt((x - ShoalX) * (x - ShoalX) + (y - ShoalY) * (y - ShoalY)) is < 14.5 and var from) return from < 9.5 ? Math.Min(Up, Up - (int)((from - 6) * 1000)) : 600;
        if (x < 191) return x is >= 97 and <= 100 && y is < 233 or > 246 ? Up : Deep;                           // open sea, and a strait of 14 cells
        bool basin = x is >= 212 and <= 250 && y is >= 222 and <= 258, entrance = x is > 250 and < 264 && y is >= 234 and <= 245;
        return basin || entrance || x >= 264 ? Deep : Up;                                                       // harbour
    }
}
