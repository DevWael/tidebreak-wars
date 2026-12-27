namespace TidebreakWars.Rules;

// Jamming makes drones fall and spoils the aim of missiles. Lasers that shoot them down are in World.Shots.cs.
public sealed partial class World
{
    private const int JammedPace = 40;              // percent of its speed that a jammed drone still has
    private const int JammedLoss = 7;               // percent of its health that it loses in a second
    private const int JammedAim = 50;               // percent of the hit chance that is left to a missile

    private readonly List<int>[] _jammers; // of each side, found anew in every tick

    private void FindJammers()
    {
        foreach (List<int> jammers in _jammers) jammers.Clear();
        for (int i = 0; i < Count; i++) if (Alive[i] && TypeOf(i).Jams > 0 && Tick >= _blindUntil[i] && !_stunned[i] && !IsLifted(i)) _jammers[Team[i]].Add(i);
    }

    /// <summary>How far a jammer works now.</summary>
    public int JamsWithin(int i) => IsActive(i) ? TypeOf(i).Jams * TypeOf(i).Ability.Range / 100 : TypeOf(i).Jams;

    /// <summary>Whether a jammer would reach enemy drones with full power that it does not reach now.</summary>
    private bool WouldCatch(int i)
    {
        long far = (long)TypeOf(i).Jams * TypeOf(i).Ability.Range / 100, near = TypeOf(i).Jams;
        for (int other = 0; other < Count; other++)
            if (Alive[other] && Team[other] != Team[i] && TypeOf(other).IsDrone && Shows(i, other) && DistanceBetween(i, other) is var square && square < far * far && square >= near * near) return true;
        return false;
    }

    private bool IsCovered(int side, int x, int y) => JammerAt(side, x, y) >= 0;

    /// <summary>The first jammer of a side that covers a place, or -1.</summary>
    private int JammerAt(int side, int x, int y)
    {
        foreach (int jammer in _jammers[side])
        {
            long dx = X[jammer] - x, dy = Y[jammer] - y, reach = JamsWithin(jammer);
            if (dx * dx + dy * dy < reach * reach) return jammer;
        }
        return -1;
    }

    /// <summary>Whether an enemy jammer is so near to a drone that it does not obey any more.</summary>
    public bool IsJammed(int i) => JammerOf(i) >= 0;

    private int JammerOf(int i)
    {
        if (!TypeOf(i).IsDrone) return -1;
        for (int side = 0; side < _jammers.Length; side++) if (side != Team[i] && _jammers[side].Count > 0 && JammerAt(side, X[i], Y[i]) is >= 0 and var jammer) return jammer;
        return -1;
    }

    /// <summary>Whether missiles at a unit lose their way, because a friend of it jams them.</summary>
    private bool SpoilsAim(int target) => _jammers[Team[target]].Count > 0 && IsCovered(Team[target], X[target], Y[target]);

    /// <summary>A jammed drone sinks. It is lost when it does not come out in time.</summary>
    private void SinkDrones()
    {
        if (Tick % WorkEvery != 0 || _jammers.All(j => j.Count == 0)) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || JammerOf(i) is not (>= 0 and var jammer)) continue;
            Health[i] -= TypeOf(i).Health * JammedLoss * WorkEvery / Tide.TicksPerSecond;
            _lastHit[i] = Tick;
            if (Health[i] > 0) continue;
            CountLoss(LostInBattle, i);
            Destroy(i, EventKind.Destroyed, Player[jammer]);
        }
    }
}
