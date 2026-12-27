namespace TidebreakWars.Rules;

// Lifting: an aircraft hangs a small vehicle under itself, carries it off and puts it down. A friend comes down softly. An
// enemy is let fall, best into the sea. It has to stay over him for a moment first, and everybody sees that; whoever shoots
// it down gets his vehicle back.
public sealed partial class World
{
    private const int HookTicks = 2 * Tide.TicksPerSecond, HookWithin = 8000;   // so long it hangs over somebody, and so near, in mm
    private const int LoadedPace = 70, FallHarm = 55, SoftHarm = 10;            // percent of its speed; of the health of who falls, and of who comes down with it
    private const int HoldsFor = 14 * Tide.TicksPerSecond, LiftRest = 15 * Tide.TicksPerSecond;
    private const int LiftSearch = 60_000, SeaSearch = 50;                      // mm around its post, and cells to the nearest water

    private readonly int[] _load, _hook;                    // of who lifts: the id of whom it has or works on, plus 1, or 0; and how long it hangs over him, HookTicks when it has him
    private readonly int[] _lifter, _liftFrom;              // of a vehicle: the id of who carries it, plus 1, or 0; and the tick from which it can be lifted again
    private readonly int[] _heldSince;                      // of who lifts: since when it has somebody and no order where to
    private readonly bool[] _delivers;                      // it was told where to put him
    private bool _hasLifters;

    /// <summary>It hangs under an aircraft: it does nothing, and nobody reaches it.</summary>
    public bool IsLifted(int i) => _lifter[i] != 0;
    public int LifterOf(int i) => _lifter[i] == 0 ? -1 : SlotOf(_lifter[i] - 1);
    /// <summary>Whom an aircraft carries or is about to lift, or -1, and how far it has come with that, from 0 to 1000.</summary>
    public int LoadOf(int i) => _load[i] == 0 ? -1 : SlotOf(_load[i] - 1);
    public int HookedOf(int i) => _hook[i] * 1000 / HookTicks;
    private bool Carries(int i) => _load[i] != 0 && _hook[i] >= HookTicks;

    /// <summary>Whether one type can lift another: a vehicle with thin armour that is not too heavy.</summary>
    public static bool IsLiftable(UnitType by, UnitType type) => type.Mover is Mover.Land or Mover.Hover && type.Armour == Armour.Light && type.Supply > 0 && type.Supply <= by.Lifts && !type.Loyal && !type.Single;
    public bool CanBeLifted(int by, int i) => TypeOf(by).Lifts > 0 && IsLiftable(TypeOf(by), TypeOf(i)) && _lifter[i] == 0 && _landsAt[i] == 0 && Player[by] == Player[i] | Team[by] != Team[i] && Tick >= (Team[by] == Team[i] ? 0 : _liftFrom[i]);

    private bool IsOverWater(int i, int cell) => Kind[i] == Mover.Land && Map.IsClosed(Mover.Land, cell, Tick);

    private void RunLifts()
    {
        if (!_hasLifters) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || TypeOf(i).Lifts == 0) continue;
            int load = LoadOf(i);
            if (Carries(i))
            {
                if (load < 0) { Forget(i); continue; }
                if (_delivers[i] && Order[i] == OrderKind.None && !IsMoving(i)) Drop(i);
                continue;
            }
            int wanted = Order[i] == OrderKind.Attack && _target[i] >= 0 && CanBeLifted(i, _target[i]) ? _target[i] : load >= 0 && Order[i] is OrderKind.None or OrderKind.AttackMove ? load : -1;
            if (wanted < 0 || !Shows(i, wanted) || !CanBeLifted(i, wanted) || _stunned[i]) { Forget(i); continue; }
            if (wanted != load) (_load[i], _hook[i]) = (IdOf(wanted) + 1, 0);
            if ((Tick + _beat[i]) % 6 == 0) { _goal[i] = CellOf(wanted); if (Order[i] != OrderKind.Attack) _step[i] = _goal[i]; Request(i); }
            if (DistanceBetween(i, wanted) > Square(HookWithin)) { _hook[i] = 0; continue; }
            if (_hook[i]++ == 0) Note(EventKind.Lifting, wanted, i);
            if (_hook[i] < HookTicks) continue;
            if (IsCopy(wanted)) { Forget(i); Fade(wanted); continue; }
            Hoist(i, wanted);
        }

        void Forget(int i) => (_load[i], _hook[i], _delivers[i], _heldSince[i]) = (0, 0, false, 0);
    }

    private void Hoist(int i, int load)
    {
        if (LureOf(load) >= 0) (_lure[load], _lured[load]) = (0, 0);
        Unlock(load);
        Release(load);
        _plan[load].Clear();
        EndStanding(load);
        Halt(load);
        (_later[load], _guard[load], _target[load], Aim[load]) = (-1, -1, -1, -1);
        (_lifter[load], _landsAt[load], _setOffAt[load]) = (IdOf(i) + 1, int.MaxValue / 2, Tick);
        _downAt[load] = CellOf(i);
        (_hook[i], _delivers[i], _heldSince[i]) = (HookTicks, false, Tick);
        bool ordered = Order[i] == OrderKind.Attack;
        if (ordered) { _target[i] = -1; Halt(i); }
        else StopStep(i);
        Note(EventKind.Lifted, load, i);
        if (ordered && _plan[i].Count > 0) NextWaypoint(i);
    }

    /// <summary>One tick under the aircraft.</summary>
    private void Dangle(int i)
    {
        int by = LifterOf(i);
        if (by < 0) return;                                 // it is let go in this tick: see LoseLoad
        int oldX = X[i], oldY = Y[i];
        (X[i], Y[i]) = (_checkX[i], _checkY[i]) = (X[by], Y[by]);
        _downAt[i] = Map.CellAt(X[i], Y[i]);
        FaceTowards(i, FaceX[by], FaceY[by]);
        (_wayX[i], _wayY[i], _moved[i], _idle[i]) = (X[i] - oldX, Y[i] - oldY, true, 0);
    }

    /// <summary>Puts down what it carries: a friend beside the place where there is room, and an enemy right here.</summary>
    private void Drop(int i)
    {
        int load = LoadOf(i);
        if (load < 0 || !Carries(i)) return;
        (_load[i], _hook[i], _delivers[i]) = (0, 0, false);
        PutDown(load, i, Team[load] == Team[i] ? 0 : FallHarm);
    }

    /// <summary>Whoever carried it is gone: it comes down with some bruises.</summary>
    private void LoseLoad(int i)
    {
        if (!Carries(i) || LoadOf(i) is not (>= 0 and var load)) return;
        _load[i] = 0;
        PutDown(load, i, SoftHarm);
    }

    private void PutDown(int load, int by, int harm)
    {
        int cell = Map.CellAt(X[load], Y[load]);
        bool soft = harm < FallHarm;
        // Nobody can stand on a wall or a roof. A friend is not put into the water either.
        if (soft && (!Map.CanPark(Kind[load], cell) || Map.IsBlocked(cell) || IsOverWater(load, cell))) cell = Ground(load, cell);
        else if (Map.IsBlocked(cell) || !Map.EverOpen(Kind[load], cell) && !IsOverWater(load, cell)) cell = Ground(load, cell);
        (_lifter[load], _landsAt[load], _liftFrom[load]) = (0, 0, Tick + LiftRest);
        (X[load], Y[load]) = (_checkX[load], _checkY[load]) = (Map.CentreX(cell), Map.CentreY(cell));
        Reserve(load, cell, 60);
        Note(EventKind.Dropped, load, by);
        if (IsOverWater(load, cell) && !soft && Map.Clock.Level(Tick) - Map.Ground[cell] > 2500)
        {
            // Deep water: it is gone.
            CountLoss(LostToWater, load);
            Destroy(load, EventKind.Drowned);
        }
        else if (harm > 0) Harm(load, TypeOf(load).Health * (long)harm, soft ? -1 : Player[by]);

        int Ground(int unit, int from)
        {
            int x = from % Map.Width, y = from / Map.Width, best = from;
            long least = long.MaxValue;
            for (int dy = -30; dy <= 30; dy++)
                for (int dx = -30; dx <= 30; dx++)
                {
                    int at = from + dx + dy * Map.Width;
                    if (dx * dx + dy * dy >= least || (uint)(x + dx) >= Map.Width || (uint)(y + dy) >= Map.Height || !Map.CanPark(Kind[unit], at) || Map.IsBlocked(at) || Map.IsClosed(Map.Shore(Kind[unit]), at, Tick) || !Map.EverOpen(Kind[unit], at) || _finder.ReservedUntil[Team[unit]][at] > Tick) continue;
                    (least, best) = (dx * dx + dy * dy, at);
                }
            return best;
        }
    }

    /// <summary>What a crew does by itself: it goes for a small enemy near it, and carries him to the water. True: it is busy with that.</summary>
    private bool MindLift(int i)
    {
        if (Order[i] is not (OrderKind.None or OrderKind.AttackMove)) return false;
        if (Carries(i))
        {
            int load = LoadOf(i);
            if (load < 0 || _delivers[i]) return _delivers[i];
            if (Team[load] == Team[i] || _heldSince[i] > 0 && Tick - _heldSince[i] < HoldsFor && Order[i] == OrderKind.None && _guard[i] < 0) return true; // the player says where
            if (_step[i] >= 0 && IsMoving(i)) return true;
            if (IsOverWater(load, CellOf(i)) || _hook[i] > HookTicks) { Drop(i); StopStep(i); return false; }
            _hook[i] = HookTicks + 1;                       // the next time it is there
            Step(i, WhereToDrop(i, load));
            return true;
        }
        if (LoadOf(i) >= 0) return true;
        if (Stances[i] is Stance.HoldFire or Stance.HoldGround || Aim[i] >= 0 || Health[i] < TypeOf(i).Health * 40) return false;
        int best = -1, post = Order[i] == OrderKind.None && _guard[i] >= 0 ? _guard[i] : CellOf(i);
        long most = 0;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || Team[other] == Team[i] || !CanBeLifted(i, other) || !Shows(i, other) || Beyond(post, X[other], Y[other], LiftSearch)) continue;
            long worth = TypeOf(other).Cost * 1000L / (20_000 + Numbers.Sqrt(DistanceBetween(i, other)));
            for (int friend = 0; friend < Count; friend++) if (_load[friend] == IdOf(other) + 1 && Alive[friend]) worth = 0;
            if (worth > most) (most, best) = (worth, other);
        }
        if (best < 0) return false;
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        (_load[i], _hook[i]) = (IdOf(best) + 1, 0);
        Step(i, CellOf(best));
        return true;
    }

    /// <summary>The nearest water for who cannot swim, or else some way towards its own home.</summary>
    private int WhereToDrop(int i, int load)
    {
        int here = CellOf(i), x = here % Map.Width, y = here / Map.Width, best = -1, least = int.MaxValue;
        for (int dy = -SeaSearch; dy <= SeaSearch; dy += 2)
            for (int dx = -SeaSearch; dx <= SeaSearch; dx += 2)
                if (dx * dx + dy * dy is var far && far < least && (uint)(x + dx) < Map.Width && (uint)(y + dy) < Map.Height && IsOverWater(load, here + dx + dy * Map.Width)) (least, best) = (far, here + dx + dy * Map.Width);
        if (best >= 0) return best;
        int home = HomeOf(i);
        long hx = Map.CentreX(home) - X[i], hy = Map.CentreY(home) - Y[i], all = Math.Max(1, Numbers.Sqrt(hx * hx + hy * hy)), way = Math.Min(all, 45_000);
        return Map.CellAt((int)(X[i] + hx * way / all), (int)(Y[i] + hy * way / all));
    }
}
