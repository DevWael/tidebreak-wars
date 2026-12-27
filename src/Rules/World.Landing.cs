namespace TidebreakWars.Rules;

// Aircraft that land anywhere. On the ground they are another body (UnitType.Grounded): everybody there can shoot at them,
// and what only reaches aircraft cannot. One repairs itself there, another one repairs everybody around it.
public sealed partial class World
{
    /// <summary>How long it needs to come down or to rise, in ticks.</summary>
    public const int SitTicks = 24;
    private const int NearGround = 14;                      // cells: how far away it looks for a place to land
    private readonly int[] _sits;                           // how far down it is, from 0 to SitTicks
    private bool _hasLanders;

    /// <summary>It stands on the ground, or floats.</summary>
    public bool IsGrounded(int i) => _sits[i] >= SitTicks;
    /// <summary>How far down it is, from 0 to 1000.</summary>
    public int SittingOf(int i) => _sits[i] * 1000 / SitTicks;

    private bool LandsToMend(int i) => TypeOf(i).Ability.Effect == Effect.SetDown;

    /// <summary>Whether it could land on a cell now. Who serves others has floats and lands on water as well.</summary>
    private bool CanSit(int i, int cell) => !Map.IsBlocked(cell) && (TypeOf(i).Serves > 0 || Map.CanPark(Mover.Land, cell) && Map.EverOpen(Mover.Land, cell) && !Map.IsClosed(Mover.Land, cell, Tick));

    /// <summary>The nearest place where it can land, also when it comes down one cell beside it, or -1.</summary>
    private int SitPlace(int i)
    {
        int here = CellOf(i), x = here % Map.Width, y = here / Map.Width, best = -1, least = int.MaxValue;
        for (int dy = -NearGround; dy <= NearGround; dy++)
            for (int dx = -NearGround; dx <= NearGround; dx++)
                if (dx * dx + dy * dy is var far && far < least && (uint)(x + dx - 1) < Map.Width - 2 && (uint)(y + dy - 1) < Map.Height - 2 && FitsAround(here + dx + dy * Map.Width)) (least, best) = (far, here + dx + dy * Map.Width);
        return best;

        bool FitsAround(int at) => CanSit(i, at) && CanSit(i, at - 1) && CanSit(i, at + 1) && CanSit(i, at - Map.Width) && CanSit(i, at + Map.Width);
    }

    /// <summary>The player wants it on the ground: here, or where there is ground near it.</summary>
    /// <returns>True when it has to fly there first.</returns>
    private bool FliesToLand(int i, bool queued = false)
    {
        if (!LandsToMend(i) || Locked[i] || CanSit(i, CellOf(i))) return false;
        if (SitPlace(i) is not (>= 0 and var place))
        {
            if (queued) { Order[i] = OrderKind.None; NextWaypoint(i); } // no ground anywhere near: it goes on
            return true;
        }
        if (!queued) _plan[i].Clear();
        Go(i, OrderKind.Move, place);
        _plan[i].Insert(0, (OrderKind.Ability, -1, -1, 0));
        return true;
    }

    private void RunLandings()
    {
        if (!_hasLanders) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || TypeOf(i).Grounded < 0) continue;
            bool sits = LandsToMend(i) ? Locked[i] : !IsMoving(i);
            // The sea comes, or somebody has built here.
            if (sits && !CanSit(i, CellOf(i))) { sits = false; if (LandsToMend(i)) Unlock(i); }
            _sits[i] = Math.Clamp(_sits[i] + (sits ? 1 : -1), 0, SitTicks);
            if (Tick % WorkEvery != 0 || !IsGrounded(i) || _stunned[i]) continue;
            if (LandsToMend(i) && Quiet(i) > Tide.TicksPerSecond) Mend(i, TypeOf(i).Ability.Amount * WorkEvery / Tide.TicksPerSecond);
            if (TypeOf(i).Serves is > 0 and var reach)
                for (int other = 0; other < Count; other++)
                    if (Alive[other] && Team[other] == Team[i] && other != i && Kind[other] != Mover.Fixed && Health[other] < TypeOf(other).Health * 100 && FarFrom(other, X[i], Y[i], reach) < reach) Mend(other, Serving * WorkEvery / Tide.TicksPerSecond);
        }
    }

    /// <summary>What it repairs of its friends in a second, in 1/10000 of their health.</summary>
    public const int Serving = 250;
    private const int HurtBelow = 45, WholeAbove = 95;      // percent of its health

    /// <summary>A crew that is hurt gets out of the fight, lands and repairs, and rises again. True: it is busy with that.</summary>
    private bool CareForItself(int i)
    {
        if (!LandsToMend(i) || Locked[i] && !_ownLock[i]) return false;
        bool danger = Judge(X[i], Y[i]).Loss > 0;
        if (Locked[i])
        {
            if (danger && Quiet(i) < 5 * Tide.TicksPerSecond || Health[i] >= TypeOf(i).Health * WholeAbove) { Unlock(i); return false; }
            return true;
        }
        if (!Auto[i] || Health[i] >= TypeOf(i).Health * HurtBelow || Stances[i] == Stance.HoldGround || Tick < AbilityReady[i] || Tick < _busyUntil[i]) return false;
        if (!danger && Quiet(i) > 3 * Tide.TicksPerSecond)
        {
            if (CanSit(i, CellOf(i))) { LockDown(i); _ownLock[i] = true; return true; }
            if (_step[i] >= 0 && IsMoving(i)) return true;
            if (SitPlace(i) is >= 0 and var ground) { Leave(i, ground); return true; }
        }
        if (_step[i] >= 0 && IsMoving(i)) return true;
        int home = HomeOf(i);
        long dx = Map.CentreX(home) - X[i], dy = Map.CentreY(home) - Y[i], all = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), way = Math.Min(all, 40_000);
        if (all < 5000) return false;
        Leave(i, Map.CellAt((int)(X[i] + dx * way / all), (int)(Y[i] + dy * way / all)));
        return true;

        void Leave(int unit, int place)
        {
            if (Order[unit] == OrderKind.None && _guard[unit] < 0) _guard[unit] = CellOf(unit);
            Step(unit, place);
        }
    }
}
