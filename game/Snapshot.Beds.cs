using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What a building stands on is the ground at 26 points. A building stays where it is, so that is looked for once and again only when the ground itself has changed.
/// </summary>
public sealed class Beds
{
    private readonly (UnitType? Type, int X, int Y, float Floor, float Low)[] _beds = new (UnitType?, int, int, float, float)[Snapshot.Capacity];
    private (Landscape? Land, int Changes, object? Isle, int Bridges) _on;

    /// <summary>Before all are asked for: lava, a bridge or the isle may have changed the ground since the last time.</summary>
    public void Look(Map map)
    {
        int bridges = 17;
        foreach (var bridge in map.Bridges) bridges = unchecked(bridges * 31 + (bridge.Stands ? 1 : 0));
        Landscape land = Landscape.Of(map);
        (Landscape?, int, object?, int) now = (land, land.Changes, map.OnIsle, bridges);
        if (now == _on) return;
        _on = now;
        Array.Clear(_beds);
    }

    /// <summary>The same as <see cref="Snapshot.BedOf"/> for the building in this slot.</summary>
    public (float Floor, float Low) Of(Map map, UnitType type, int i, int x, int y)
    {
        ref var bed = ref _beds[i];
        if (bed.Type != type || bed.X != x || bed.Y != y) { var found = Snapshot.BedOf(map, type, x, y); bed = (type, x, y, found.Floor, found.Low); }
        return (bed.Floor, bed.Low);
    }

    /// <summary>For the self-test: how many floors are remembered, and how many of them are not what the ground says now.</summary>
    internal (int All, int Wrong) Count(Map map) => (_beds.Count(b => b.Type != null), _beds.Count(b => b.Type is { } type && Snapshot.BedOf(map, type, b.X, b.Y) != (b.Floor, b.Low)));
}

public sealed partial class Snapshot
{
    private readonly Beds _beds = new();
    private float FloorOf(Map map, UnitType type, int i, int x, int y) => _beds.Of(map, type, i, x, y).Floor;
    /// <summary>For the self-test: see <see cref="Beds.Count"/>.</summary>
    internal (int All, int Wrong) CountBeds(Map map) => _beds.Count(map);
}
