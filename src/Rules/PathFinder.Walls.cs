namespace TidebreakWars.Rules;

// Walls in the search. A side goes through its own gates and round its own walls. The wall of an enemy costs the time that it
// takes to break it, so whoever is quicker on the way round goes round. Soldiers climb over all of them.
public sealed partial class PathFinder
{
    /// <summary>How fast soldiers get over a wall, in percent.</summary>
    public const int Climbs = 14;
    /// <summary>Ticks in which the unit whose way comes next breaks a piece of a wall, together with its group. Set it before Begin.</summary>
    internal int Breaks { get; set; } = 15 * Tide.TicksPerSecond;
    private int _leadBreaks;                        // the same for the one whose way others may follow

    private const int PastPost = 8 * Sub;           // so vehicles keep to the middle of a gate

    /// <summary>What a wall adds to a step into a cell, in 1/16 ticks. -1: no way.</summary>
    private int WallTime(int side, Mover mover, int from, int to, int step)
    {
        if (map.HasCranes && mover == Mover.Land && map.CraneAt(to) >= 0) return map.IsShut(side, to) ? -1 : map.CraneAt(from) < 0 ? World.LiftWait * Sub : 0;
        if (map.WallAt(to) < 0) return 0;
        if (!map.IsWalled(side, to)) return map.IsGateEdge(side, to) ? PastPost : 0;
        if (mover == Mover.Foot) return step * (100 - Climbs) / Climbs;
        if (!map.IsEnemyWall(side, to)) return -1;
        return map.WallAt(from) == map.WallAt(to) ? 0 : Breaks * Sub;
    }
}
