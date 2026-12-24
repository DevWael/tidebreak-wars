namespace TidebreakWars.Rules;

// The war of machines without a crew: lasers that shoot things out of the air, and jamming that makes drones fall.
public sealed partial class World
{
    private const int GuardEvery = 8;               // ticks a laser needs for one missile
    private const int JammedPace = 40;              // percent of its speed that a jammed drone still has
    private const int JammedLoss = 7;               // percent of its health that it loses in a second
    private const int JammedAim = 50;               // percent of the hit chance that is left to a missile

    private readonly int[] _guardReady;             // the tick from which a laser can stop the next one
    private readonly List<int>[] _jammers = [[], []]; // of each side, found anew in every tick

    private void FindJammers()
    {
        _jammers[0].Clear();
        _jammers[1].Clear();
        for (int i = 0; i < Count; i++) if (Alive[i] && TypeOf(i).Jams > 0 && Tick >= _blindUntil[i]) _jammers[Team[i]].Add(i);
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

    private bool IsCovered(int side, int x, int y)
    {
        foreach (int jammer in _jammers[side])
        {
            long dx = X[jammer] - x, dy = Y[jammer] - y, reach = JamsWithin(jammer);
            if (dx * dx + dy * dy < reach * reach) return true;
        }
        return false;
    }

    /// <summary>Whether an enemy jammer is so near to a drone that it does not obey any more.</summary>
    public bool IsJammed(int i) => TypeOf(i).IsDrone && _jammers[1 - Team[i]].Count > 0 && IsCovered(1 - Team[i], X[i], Y[i]);

    /// <summary>Whether missiles at a unit lose their way, because a friend of it jams them.</summary>
    private bool SpoilsAim(int target) => _jammers[Team[target]].Count > 0 && IsCovered(Team[target], X[target], Y[target]);

    /// <summary>A jammed drone sinks. It is lost when it does not come out in time.</summary>
    private void SinkDrones()
    {
        if (Tick % WorkEvery != 0 || _jammers[0].Count + _jammers[1].Count == 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || !IsJammed(i)) continue;
            Health[i] -= TypeOf(i).Health * JammedLoss * WorkEvery / Tide.TicksPerSecond;
            _lastHit[i] = Tick;
            if (Health[i] > 0) continue;
            LostInBattle[Team[i]]++;
            Destroy(i, EventKind.Destroyed);
        }
    }

    /// <summary>Lasers stop what flies slowly enough, the shot that lands first before the others. One laser stops one at a time, so many at once come through.</summary>
    private void StopShots()
    {
        if (Shots.Count == 0) return;
        for (int n = 0; n < Count; n++)
        {
            int i = Tick % 2 == 0 ? n : Count - 1 - n;
            if (!Alive[i] || TypeOf(i).Guards == 0 || Tick < _guardReady[i] || Offline[i] || NoPower[i] || Tick < _blindUntil[i] || IsCaught(i)) continue;
            long reach = TypeOf(i).Guards;
            int best = -1;
            for (int s = 0; s < Shots.Count; s++)
            {
                Shot shot = Shots[s];
                if (shot.Team == Team[i] || shot.Start > Tick || !Types.Weapons[shot.Gun].CanBeStopped || best >= 0 && shot.Land >= Shots[best].Land) continue;
                (int x, int y) = shot.At(Tick);
                long dx = x - X[i], dy = y - Y[i];
                if (dx * dx + dy * dy < reach * reach) best = s;
            }
            if (best < 0) continue;
            (int atX, int atY) = Shots[best].At(Tick);
            if (KeepEvents) Events.Add(new Event(EventKind.Stopped, i, Shots[best].Gun, atX, atY));
            Shots.RemoveAt(best);
            _guardReady[i] = Tick + (IsActive(i) ? GuardEvery * TypeOf(i).Ability.Reload / 100 : GuardEvery);
        }
    }
}
