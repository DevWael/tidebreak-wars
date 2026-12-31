namespace TidebreakWars.Rules;

// Roads of ice that somebody freezes over the flats. They only lie where the ground is dry or nearly dry at Ebb, so they
// change when a tank can go somewhere and never where: regions, steps and retreat times stay as they are.
public sealed partial class Map
{
    private readonly int[] _road;               // the tick until which a road of ice lies on a cell
    private readonly List<int> _roads = [];
    /// <summary>The cells with a road now. Only for the eye and for those who count them.</summary>
    public IReadOnlyList<int> Roads => _roads;
    /// <summary>Whether there is any. Most matches ask no further.</summary>
    public bool HasRoads => _roads.Count > 0;
    /// <summary>How long a road lasts when nobody renews it, in ticks.</summary>
    public const int RoadLasts = 50 * Tide.TicksPerSecond;

    /// <summary>Ticks until the road on a cell melts, or 0.</summary>
    public int RoadLeft(int cell, int tick) => Math.Max(0, _road[cell] - tick);

    /// <summary>Whether a road can lie on a cell: the sea covers it, but not always.</summary>
    public bool CanPave(int cell) => Has(cell) && !_ice[cell] && _deck[cell] == 0 && !_blocked[cell] && !NeverCloses(Mover.Land, cell) && EverOpen(Mover.Land, cell);

    /// <summary>Freezes a circle, or makes the road that is there last longer.</summary>
    internal void Pave(int x, int y, int radius, int tick)
    {
        EndMeasuring();
        foreach (int cell in Circle(x, y, radius))
        {
            if (!CanPave(cell)) continue;
            if (_road[cell] == 0) _roads.Add(cell);
            _road[cell] = tick + RoadLasts;
        }
    }

    /// <summary>The ice in a circle is gone: fire, or a ship that breaks through.</summary>
    internal void Melt(int x, int y, int radius)
    {
        if (HasRoads) EndMeasuring();
        foreach (int cell in Circle(x, y, radius)) if (_road[cell] != 0) { _road[cell] = 0; _roads.Remove(cell); }
    }

    internal void MeltOld(int tick)
    {
        if (HasRoads) EndMeasuring();
        _roads.RemoveAll(cell => { if (_road[cell] > tick) return false; _road[cell] = 0; return true; });
    }

    private IEnumerable<int> Circle(int x, int y, int radius)
    {
        for (int cy = Math.Max(0, (y - radius) / CellSize); cy <= Math.Min(High - 1, (y + radius) / CellSize); cy++)
            for (int cx = Math.Max(0, (x - radius) / CellSize); cx <= Math.Min(Wide - 1, (x + radius) / CellSize); cx++)
            {
                long dx = cx * CellSize + CellSize / 2 - x, dy = cy * CellSize + CellSize / 2 - y;
                if (dx * dx + dy * dy <= (long)radius * radius) yield return cy * Width + cx;
            }
    }
}
