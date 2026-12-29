namespace TidebreakWars.Rules;

/// <summary>A bridge as the map file describes it. All numbers are in mm.</summary>
/// <param name="From">The middle of the road where the bridge begins, on the land of side 0.</param>
/// <param name="To">Where it ends.</param>
/// <param name="Wide">How wide it is.</param>
/// <param name="Deck">How high the road lies. The land at both ends has the same height.</param>
public sealed record BridgePlan(string Name, int[] From, int[] To, int Wide, int Deck);

/// <summary>A bridge in a match. While it stands it carries whoever drives or walks, at every tide, and no ship gets past it.</summary>
public sealed class Bridge(BridgePlan plan, int[] cells)
{
    public readonly BridgePlan Plan = plan;
    /// <summary>The cells under its road.</summary>
    public readonly int[] Cells = cells;
    public string Name => Plan.Name;
    public bool Stands { get; internal set; } = true;

    /// <summary>The distance from a place to the road, in mm. 0: on it.</summary>
    public int FarFrom(int x, int y)
    {
        (int along, int across, int half) = At(x, y);
        long a = Math.Max(0, Math.Abs(along) - half), b = Math.Max(0, Math.Abs(across) - Plan.Wide / 2);
        return Numbers.Sqrt(a * a + b * b);
    }

    /// <summary>A place as it lies to the bridge: along it and across it from its middle, and half the length of the bridge.</summary>
    private (int Along, int Across, int Half) At(int x, int y)
    {
        long wayX = Plan.To[0] - Plan.From[0], wayY = Plan.To[1] - Plan.From[1];
        int length = Math.Max(1, Numbers.Sqrt(wayX * wayX + wayY * wayY));
        long dx = x - (Plan.From[0] + Plan.To[0]) / 2, dy = y - (Plan.From[1] + Plan.To[1]) / 2;
        return ((int)((dx * wayX + dy * wayY) / length), (int)((dy * wayX - dx * wayY) / length), length / 2);
    }

    internal static Bridge Lay(BridgePlan plan, Map map)
    {
        var bridge = new Bridge(plan, []);
        // Row by row, but only as far as the bridge can reach whatever its direction is.
        int reach = plan.Wide / 2 + Map.CellSize, x0 = Math.Min(plan.From[0], plan.To[0]) - reach, x1 = Math.Max(plan.From[0], plan.To[0]) + reach, y0 = Math.Min(plan.From[1], plan.To[1]) - reach, y1 = Math.Max(plan.From[1], plan.To[1]) + reach;
        var cells = new List<int>();
        for (int row = map.CellAt(x0, y0) / map.Width; row <= map.CellAt(x0, y1) / map.Width; row++)
            for (int cell = row * map.Width + map.CellAt(x0, 0); cell <= row * map.Width + map.CellAt(x1, 0); cell++) if (bridge.FarFrom(map.CentreX(cell), map.CentreY(cell)) == 0) cells.Add(cell);
        return new Bridge(plan, [.. cells]);
    }
}

// Bridges change where one can go in the middle of a match.
public sealed partial class Map
{
    /// <summary>The bridges of this map. They are in the order of the file, not in pairs.</summary>
    public readonly Bridge[] Bridges;
    private readonly byte[] _deck;    // the number of the bridge over a cell, plus one

    /// <summary>The road of a bridge that stands.</summary>
    public bool IsDeck(int cell) => _deck[cell] > 0 && Bridges[_deck[cell] - 1].Stands;

    /// <summary>The bridge over a cell, standing or broken, or -1.</summary>
    public int BridgeAt(int cell) => _deck[cell] - 1;

    /// <summary>Breaks a bridge, or makes it whole again. Ways, regions and the way to safety are measured anew.</summary>
    internal void SetBridge(int number, bool stands)
    {
        Bridge bridge = Bridges[number];
        if (bridge.Stands == stands) return;
        bridge.Stands = stands;
        _changed = true;
        foreach (int cell in bridge.Cells)
        {
            Floor[cell] = FloorOf(cell);
            for (int m = 0; m < 4; m++) CloseTimes((Mover)m, cell);
        }
        foreach (Mover mover in _movers)
        {
            foreach (int cell in bridge.Cells)
                for (int n = 0; n < 9; n++) FindSteps(mover, cell + (n / 3 - 1) * Width + n % 3 - 1);
            FindRegions(mover);
            FindRetreatTimes(mover);
        }
        Blocks?.Renew(bridge.Cells.Min(c => c % Width) - 1, bridge.Cells.Min() / Width - 1, bridge.Cells.Max(c => c % Width) + 1, bridge.Cells.Max() / Width + 1);
    }
}
