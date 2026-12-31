namespace TidebreakWars.Rules;

// The aircraft of the big arsenal, first part: who flies low and hides behind a cliff, who circles over a place and fires all
// the time, who is too fast to hit, and who comes gliding without a sound. Those that land are in World.Landing.cs, those
// that carry small ones in World.Broods.cs, those that lift others in World.Lifts.cs. All of it hangs on traits.
public sealed partial class World
{
    // ---- Who can be hit by what ----

    /// <summary>What a unit is for a weapon: its type, and on the ground another one that tanks and rifles can hit.</summary>
    private int Body(int i) => _sits[i] < SitTicks ? Type[i] : TypeOf(i).Grounded;

    /// <summary>It is in the air and passes over everything on the ground.</summary>
    private bool IsUp(int i) => Kind[i] == Mover.Air && _sits[i] < SitTicks;

    /// <summary>What its fire gains or loses by where it hangs: some draw their strength from water.</summary>
    private int OverWater(int i) => TypeOf(i).OverWater != 100 && Map.Clock.Level(Tick) > Map.Ground[CellOf(i)] ? TypeOf(i).OverWater : 100;

    // ---- Low, behind a cliff ----

    private const int RiseTicks = 14, StaysUp = Tide.TicksPerSecond;      // it comes up, shoots, and is gone again
    private const int LowEye = 5000, FoeEye = 3000;         // mm over the ground
    private readonly int[] _risen;                          // the tick until which it is up

    /// <summary>It has come up from behind its cliff.</summary>
    public bool IsRisen(int i) => TypeOf(i).Pops && Tick < _risen[i];
    /// <summary>The ground hides it like a tank: it flies low, or stands on it.</summary>
    internal bool HugsGround(int i) => _sits[i] >= SitTicks || TypeOf(i).Low && Tick >= _risen[i];

    /// <summary>Whether it has to come up first. The shot leaves when it is there.</summary>
    private bool PopsUp(int i)
    {
        if (!TypeOf(i).Pops || Tick < _risen[i]) return false;
        _risen[i] = Tick + RiseTicks + StaysUp;
        _reload[i] = RiseTicks;
        return true;
    }

    private int TopOf(int cell) => Math.Max(Map.Ground[cell], Map.Clock.Level(Tick));

    /// <summary>Whether a cliff or a hill close by stands between a place and somebody.</summary>
    private bool IsBehind(int x, int y, int foeX, int foeY)
    {
        long dx = foeX - x, dy = foeY - y;
        int far = Numbers.Sqrt(dx * dx + dy * dy), here = TopOf(Map.CellAt(x, y)) + LowEye, there = TopOf(Map.CellAt(foeX, foeY)) + FoeEye;
        for (int step = 4000; step <= 40_000 && step < far; step += 4000)
            if (Map.Ground[Map.CellAt((int)(x + dx * step / far), (int)(y + dy * step / far))] > here + (long)(there - here) * step / far) return true;
        return false;
    }

    /// <summary>The nearest place behind a cliff from which it reaches somebody, or -1.</summary>
    /// <param name="reach">How far from him it may be, in mm.</param>
    private int CoverFrom(int i, int foeX, int foeY, int reach)
    {
        int best = -1, side = 0;
        long most = 0, least = long.MaxValue;
        for (int way = 0; way < 16; way++)
            if ((long)WayX[way] * (X[i] - foeX) + (long)WayY[way] * (Y[i] - foeY) is var along && (way == 0 || along > most)) (most, side) = (along, way);
        int post = Order[i] == OrderKind.None ? _guard[i] : -1;
        for (int turn = -3; turn <= 3; turn++)
            for (int part = 95; part >= 50; part -= 15)
            {
                int way = side + turn & 15, x = foeX + WayX[way] * (reach / 1000) * part / 100, y = foeY + WayY[way] * (reach / 1000) * part / 100;
                if (x < 2000 || y < 2000 || x >= (Map.Wide - 1) * Map.CellSize || y >= (Map.High - 1) * Map.CellSize || post >= 0 && Beyond(post, x, y, Roams)) continue;
                long dx = x - X[i], dy = y - Y[i], far = dx * dx + dy * dy;
                if (far < least && IsBehind(x, y, foeX, foeY) && !IsTakenInAir(i, x, y)) (least, best) = (far, Map.CellAt(x, y));
            }
        return best;
    }

    /// <summary>Whether a friend hangs in the air there or is on his way to it. All look at the same enemy and find the same few places good: without this a whole swarm hung in one of them.</summary>
    private bool IsTakenInAir(int i, int x, int y)
    {
        // Up to twenty-eight places are asked about for one helicopter, and with a thousand units on the map most are none.
        if (_hoverersAt != Tick)
        {
            _hoverersAt = Tick;
            _hoverers.Clear();
            for (int other = 0; other < Count; other++) if (Alive[other] && Kind[other] == Mover.Air && !TypeOf(other).Jet) _hoverers.Add(other);
        }
        foreach (int other in _hoverers)
        {
            if (other == i || !Alive[other] || Team[other] != Team[i] || !IsUp(other)) continue;
            int there = _step[other] >= 0 ? _step[other] : Order[other] == OrderKind.Attack && _goal[other] >= 0 ? _goal[other] : -1;
            long dx = x - (there < 0 ? X[other] : Map.CentreX(there)), dy = y - (there < 0 ? Y[other] : Map.CentreY(there)), want = TypeOf(i).Reach + TypeOf(other).Reach;
            if (dx * dx + dy * dy < want * want) return true;
        }
        return false;
    }

    private readonly List<int> _hoverers = []; // all that can hang in the air, found when somebody first asks in a tick. Whoever comes later makes it be found again
    private int _hoverersAt = -1;

    /// <summary>Looks for a cliff between itself and the enemy worth most. False: there is none, and it fights like everybody else.</summary>
    private bool Lurk(int i)
    {
        if (Stances[i] is Stance.HoldGround or Stance.HoldFire) return false;
        int foe = -1;
        long most = 0;
        for (int n = 0; n < _seenCount; n++) if (_prize[n] * (_seen[n] == Aim[i] ? 2 : 1) is var worth && worth > most) (most, foe) = (worth, _seen[n]);
        if (foe < 0) return false;
        bool hidden = InRange(i, foe) && IsBehind(X[i], Y[i], X[foe], Y[foe]);
        if (hidden) { if (_step[i] >= 0 || Order[i] == OrderKind.AttackMove) StopStep(i); return true; }
        if (_step[i] >= 0 && IsMoving(i) && Tick % 40 >= MindEvery) return true;
        int place = CoverFrom(i, X[foe], Y[foe], ReachOf(i, foe) * 95 / 100);
        if (place < 0) return false;
        if (place == _step[i]) return true;
        if (Order[i] == OrderKind.None && _guard[i] < 0) _guard[i] = CellOf(i);
        Step(i, place);
        return true;
    }

    // ---- Round and round ----

    /// <summary>What it circles over: the target of an order, what it has found by itself, where it was sent, or its post.</summary>
    private (int X, int Y) MiddleOfRound(int i)
    {
        int prey = Order[i] == OrderKind.Attack ? _target[i] : Order[i] is OrderKind.None or OrderKind.AttackMove ? _work[i] - 1 : -1;
        if (prey >= 0 && Alive[prey] && Shows(i, prey)) return (X[prey], Y[prey]);
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        int cell = Order[i] == OrderKind.Attack && prey >= 0 ? KnownPlace(i, prey) : Order[i] == OrderKind.ForceFire && _fireAt[i] >= 0 ? _fireAt[i] : Order[i] != OrderKind.None && _goal[i] >= 0 ? _goal[i] : _guard[i];
        return (Map.CentreX(cell), Map.CentreY(cell));
    }

    /// <summary>What one that never lands does next.</summary>
    private void PilotRound(int i)
    {
        if (Order[i] == OrderKind.Attack && (_target[i] < 0 || !Knows(i, _target[i]) || Blow(i, _target[i]) == 0)) { _target[i] = -1; Halt(i); NextWaypoint(i); }
        if (Order[i] == OrderKind.Retreat) { Halt(i); _guard[i] = HomeOf(i); }
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        if ((Tick + _beat[i]) % MindEvery == 0)
        {
            _work[i] = 1 + PreyBelow(i);
            // Hurt, it goes home by itself: beside its field it is repaired.
            if (Order[i] == OrderKind.None && Health[i] < TypeOf(i).Health * 35) (_guard[i], _work[i]) = (HomeOf(i), 0);
        }
        if (Auto[i] && TypeOf(i).Ability is { Use: AbilityUse.Burst, Reload: < 100 } && Aim[i] >= 0 && Health[Aim[i]] > 3 * Blow(i, Aim[i])) UseAbility(i);
        if (Order[i] is not (OrderKind.Move or OrderKind.AttackMove or OrderKind.Scatter or OrderKind.Reverse) || _goal[i] < 0 || !Near(i, _goal[i], TypeOf(i).Circles + 10_000) || _work[i] > 0 && Order[i] == OrderKind.AttackMove) return;
        int there = _goal[i];
        Arrive(i);
        if (Order[i] == OrderKind.None) _guard[i] = there;
    }

    /// <summary>The enemy worth most near its post, or near its way on an attack-move.</summary>
    private int PreyBelow(int i)
    {
        if (TypeOf(i).Damage == 0 || Stances[i] is Stance.HoldFire || Order[i] is not (OrderKind.None or OrderKind.AttackMove)) return -1;
        int post = Order[i] == OrderKind.None && _guard[i] >= 0 ? _guard[i] : CellOf(i), best = -1;
        long roams = Stances[i] switch { Stance.HoldGround => TypeOf(i).Circles, Stance.Aggressive => RoamsFar, _ => Roams }, most = 0;
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (!Alive[enemy] || Team[enemy] == Team[i] || Beyond(post, X[enemy], Y[enemy], roams) || !Shows(i, enemy) || Blow(i, enemy) == 0) continue;
            long worth = Prize(i, enemy) * TypeOf(i).Prefers[(int)Types[Body(enemy)].Armour] * 10 / (40 + Numbers.Sqrt(DistanceBetween(i, enemy)) / 1000);
            if (_work[i] == enemy + 1) worth = worth * 3 / 2;
            if (worth > most) (most, best) = (worth, enemy);
        }
        return best;
    }

    /// <summary>One tick on its round.</summary>
    private void FlyRound(int i)
    {
        UnitTicks++;
        int oldX = X[i], oldY = Y[i], speed = IsActive(i) ? SpeedOf(i) * TypeOf(i).Ability.Speed / 100 : SpeedOf(i), wide = TypeOf(i).Circles;
        (int middleX, int middleY) = MiddleOfRound(i);
        long cx = X[i] - middleX, cy = Y[i] - middleY, far = Math.Max(1, Numbers.Sqrt(cx * cx + cy * cy));
        // A point of the circle a little further on. From far away that leads it to the edge, and never over the middle.
        long goalX = middleX + (cx * 800 - cy * 600) * wide / (far * 1000), goalY = middleY + (cy * 800 + cx * 600) * wide / (far * 1000);
        Bank(i, (int)(goalX - X[i]), (int)(goalY - Y[i]), TypeOf(i).Turn);
        (int driftX, int driftY) = Berths(i, speed);
        X[i] = Math.Clamp(X[i] + FaceX[i] * speed / 1000 + driftX, 0, Map.Wide * Map.CellSize - 1);
        Y[i] = Math.Clamp(Y[i] + FaceY[i] * speed / 1000 + driftY, 0, Map.High * Map.CellSize - 1);
        (_wayX[i], _wayY[i], _moved[i]) = (X[i] - oldX, Y[i] - oldY, true);
    }

    // ---- Too fast, and too quiet ----

    private const int PhotoEvery = 8, PhotoShows = 12 * Tide.TicksPerSecond, EngineOff = 260_000;

    /// <summary>What it has flown over stays in sight for a while.</summary>
    private void TakePhoto(int i)
    {
        if (TypeOf(i).Photo > 0 && Air[i] is AirState.Flying or AirState.Returning && (Tick + _beat[i]) % PhotoEvery == 0 && Views.Count > 0)
            Views[Team[i]].Light(-1, X[i], Y[i], TeamView.FromAbove, TypeOf(i).Photo, Tick + PhotoShows);
    }

    /// <summary>Its engine is off: it is on its way to a target and has dropped nothing yet.</summary>
    public bool IsGliding(int i)
    {
        if (TypeOf(i).Glides == 0 || Air[i] != AirState.Flying || Ammo[i] < TypeOf(i).Ammo) return false;
        int prey = Order[i] == OrderKind.Attack ? _target[i] : _work[i] - 1;
        if (Order[i] == OrderKind.ForceFire) return _fireAt[i] >= 0 && Near(i, _fireAt[i], EngineOff);
        return prey >= 0 && Near(i, KnownPlace(i, prey), EngineOff);
    }
}
