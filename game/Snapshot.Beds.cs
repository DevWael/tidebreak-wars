using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a building stands on is the ground at 26 points. A building stays where it is, so that is looked for once and again only when the ground itself has changed.
public sealed partial class Snapshot
{
    private readonly (UnitType? Type, int X, int Y, float Floor)[] _beds = new (UnitType?, int, int, float)[Capacity];
    private (Landscape? Land, int Changes, object? Isle, int Bridges) _bedsOn;

    /// <summary>Before all units are read: lava, a bridge or the isle may have changed the ground since the last time.</summary>
    private void ForgetBeds(Map map)
    {
        int bridges = 17;
        foreach (var bridge in map.Bridges) bridges = unchecked(bridges * 31 + (bridge.Stands ? 1 : 0));
        Landscape land = Landscape.Of(map);
        (Landscape?, int, object?, int) now = (land, land.Changes, map.OnIsle, bridges);
        if (now == _bedsOn) return;
        _bedsOn = now;
        Array.Clear(_beds);
    }

    private float FloorOf(Map map, UnitType type, int i, int x, int y)
    {
        ref var bed = ref _beds[i];
        if (bed.Type != type || bed.X != x || bed.Y != y) bed = (type, x, y, BedOf(map, type, x, y).Floor);
        return bed.Floor;
    }

    /// <summary>For the self-test: how many floors are remembered, and how many of them are not what the ground says now.</summary>
    internal (int All, int Wrong) CountBeds(Map map) => (_beds.Count(b => b.Type != null), _beds.Count(b => b.Type is { } type && BedOf(map, type, b.X, b.Y).Floor != b.Floor));
}
