namespace TidebreakWars.Rules;

// Orders, parking places and routes.
public sealed partial class World
{
    private void Obey(Command command)
    {
        int[] units = [.. command.Units.Select(SlotOf).Where(i => i >= 0 && Player[i] == command.Player && !IsYoung(i) && !IsLifted(i) && !TypeOf(i).IsSnare && !IsFalling(i))];
        if (command.Kind == OrderKind.SetRally) { foreach (int i in units) if (TypeOf(i).IsBuilding) Rally[i] = command.Cell; return; }
        // A building only turns its weapon.
        if (command.Kind is not (OrderKind.None or OrderKind.Attack or OrderKind.ForceFire or OrderKind.SetStance)) units = [.. units.Where(i => Kind[i] != Mover.Fixed)];
        if (units.Length == 0) return;
        if (command.Kind != OrderKind.Ability) units = WithCopies(units);
        if (command.Kind == OrderKind.SetStance) 
        {
            foreach (int i in units)
            {
                Stances[i] = (Stance)Math.Clamp(command.Cell, 0, 3);
                if (Stances[i] is not (Stance.HoldGround or Stance.HoldFire)) continue;
                _mendFrom[i] = _sally[i] = 0;
                _guard[i] = -1; // hold this place, not the one it guarded before
                if (_step[i] >= 0) StopStep(i);
            }
            return;
        }
        if (command.Kind == OrderKind.SetAuto) { foreach (int i in units) Auto[i] = command.Cell > 0; return; }
        if (command.Kind == OrderKind.SetCare) { foreach (int i in units) Cares[i] = command.Cell > 0; return; }
        if (command.Kind == OrderKind.Ability && !command.Queue) { UseInTurn(units); return; } // World.Turns.cs
        if (!command.Queue) foreach (int i in units) if (Order[i] == OrderKind.LayMines) _work[i] = 0; // what it did for a mine is not a start of the next work
        if (command.Kind == OrderKind.Leave && !command.Queue) { foreach (int i in units) if (TypeOf(i).Seats > 0) LetOut(i); else ComeOut(i); return; }
        if (command.Kind is OrderKind.Patrol or OrderKind.Escort) { ObeyStanding(command, units); return; }
        if (command.Kind == OrderKind.LayMines) { ObeyMines(command, units); return; }
        if (command.Queue && command.Kind != OrderKind.None) // to stop is always for now
        {
            // Everybody remembers it for later, and units that have nothing to do start at once.
            int[] idle = [.. units.Where(i => Order[i] == OrderKind.None && _plan[i].Count == 0 && !HasStanding(i) && !IsAwaited(i))];
            int pace = command.CellEnd < 0 ? 0 : units.Min(SpeedOf);
            foreach (int i in units) _mendFrom[i] = 0;
            if (command.CellEnd >= 0) units = AlongTheLine(units, command.Cell, command.CellEnd);
            foreach (IGrouping<int, int> group in units.GroupBy(i => command.CellEnd < 0 || Has(i, Wit.Obeys) ? 0 : Type[i]))
            {
                int[] all = [.. group];
                for (int n = 0; n < all.Length; n++)
                {
                    bool place = command.Cell >= 0 && command.Kind is not (OrderKind.AwaitTide or OrderKind.ForceFire or OrderKind.Enter); // all shells go to one spot
                    _plan[all[n]].Add((command.Kind, !place ? command.Cell : command.CellEnd < 0 ? Slot(all, n, command.Cell) : OnLine(all.Length, n, command.Cell, command.CellEnd), command.Target, pace));
                }
            }
            foreach (int i in idle) { StartAfresh(i, command.Cautious); NextWaypoint(i); }
            if (command.Kind == OrderKind.AttackMove) Band(units, command.Cell);
            if (command.Kind is OrderKind.Move or OrderKind.AttackMove) Spread(units, command.Cell);
            return;
        }
        int again = IsSaidAgain(units, command) ? 1 : 0;
        foreach (int i in units) { _plan[i].Clear(); StartAfresh(i, command.Cautious); (_dares[i], _banks[i]) = (again, again != 0 ? 0 : _banks[i]); }
        switch (command.Kind)
        {
            case OrderKind.None:
                foreach (int i in units) { Halt(i); _letsOut[i] = 0; }
                break;
            case OrderKind.Retreat:
                if (command.Cell < 0) { foreach (int i in units) GoBack(i, -1); break; }
                foreach (IGrouping<int, int> group in units.GroupBy(i => Type[i]))
                {
                    int[] all = [.. group];
                    for (int n = 0; n < all.Length; n++) GoBack(all[n], Slot(all, n, command.Cell));
                }
                Spread(units, command.Cell);
                break;
            case OrderKind.Attack:
                foreach (int i in units) Attack(i, KnownSlot(i, command.Target));
                break;
            case OrderKind.ForceFire:
                foreach (int i in units) FireAtPlace(i, command.Cell);
                break;
            case OrderKind.Enter:
                if (command.Target >= 0) Board(units, SlotOf(command.Target)); else foreach (int i in units) GoInside(i, command.Cell);
                break;
            case OrderKind.Scatter:
                int middleX = (int)(units.Sum(i => (long)X[i]) / units.Length), middleY = (int)(units.Sum(i => (long)Y[i]) / units.Length);
                foreach (int i in units)
                {
                    long dx = X[i] - middleX + (i % 3 - 1) * 900, dy = Y[i] - middleY + (i % 2 * 2 - 1) * 700;
                    int away = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
                    Go(i, OrderKind.Move, Map.CellAt((int)(X[i] + dx * 12_000 / away), (int)(Y[i] + dy * 12_000 / away)));
                }
                break;
            case OrderKind.AwaitTide:
                foreach (int i in units) { Halt(i); Order[i] = OrderKind.AwaitTide; _until[i] = command.Cell; }
                break;
            default:
                if (command.CellEnd >= 0) units = AlongTheLine(units, command.Cell, command.CellEnd);
                foreach (IGrouping<int, int> group in units.GroupBy(i => command.CellEnd >= 0 && Has(i, Wit.Obeys) ? 0 : Type[i])) Send([.. group], command.Kind, command.CellEnd < 0 && command.Kind == OrderKind.AttackMove ? PlaceOfRank(units, group.First(), command.Cell) : command.Cell, command.CellEnd);
                if (command.Kind == OrderKind.AttackMove) Band(units, command.Cell);
                if (command.Kind is OrderKind.Move or OrderKind.AttackMove) Spread(units, command.Cell);
                if (command.CellEnd < 0) break;
                int slowest = units.Min(DrySpeed);
                foreach (int i in units) _pace[i] = slowest;
                break;
        }
    }

    /// <summary>Somebody builds where a unit stands: it steps out, whatever it was told to do here. An order to go somewhere it keeps.</summary>
    internal void MakeRoom(int i)
    {
        if (IsMoving(i) || _queued[i] || IsGiant(i) || OfIsle(i) || _searching[Team[i]].Unit == IdOf(i)) return; // also while its way is just being looked for
        Unlock(i);
        if (Order[i] is OrderKind.ForceFire or OrderKind.Attack) Halt(i);
        _guard[i] = -1;
        int place = FreePlace(i, Player[i], Kind[i], CellOf(i), Map.Region(Kind[i], CellOf(i)));
        if (place >= 0) Step(i, place);
    }

    private void StartAfresh(int i, bool cautious)
    {
        Release(i);
        EndStanding(i);
        _breach[i] = 0;
        _boards[i] = 0;
        _later[i] = _target[i] = _guard[i] = _fireAt[i] = -1;
        _idle[i] = 0;
        _pace[i] = 0;
        _cautious[i] = cautious;
        ForgetPlans(i);
        if (_landsAt[i] != 0) CutShort(i);
        if (_holdsUntil[i] > Tick) LetDrop(i); // it cannot drive while its magnet holds somebody
        if (_load[i] != 0 && !Carries(i)) (_load[i], _hook[i]) = (0, 0);
        if (Order[i] == OrderKind.ForceFire) Halt(i); // it has no place to fire at any more, even if the new order comes to nothing
    }

    private void Attack(int i, int target)
    {
        if (target < 0 || target == i || !Knows(i, target) || Blow(i, target) == 0 && !SendsAt(i, target) && !CanBeLifted(i, target) && !HasWorkAt(i, target) && !IsPrey(i, target) && !(TypeOf(i).Guns.Length == 0 && CanBeCharmed(i, target))) return;
        if (Carries(i) && Blow(i, target) == 0 && CanBeLifted(i, target)) Drop(i); // one at a time
        Halt(i); // forget where it was going
        Order[i] = OrderKind.Attack;
        _target[i] = target;
        if (!Shows(i, target) || !InRange(i, target)) Follow(i);
    }

    private void FireAtPlace(int i, int cell)
    {
        if (cell < 0 || TypeOf(i).Damage == 0 || Kind[i] == Mover.Fixed && !Near(i, cell, RangeOf(i)) || TypeOf(i).OnlySinks && !Map.EverOpen(Mover.Ship, cell)) return;
        Halt(i);
        Order[i] = OrderKind.ForceFire;
        _fireAt[i] = cell;
        _firing[i] = 0;
        if (Near(i, cell, RangeOf(i))) return;
        if (_ownLock[i]) Unlock(i);
        if (TypeOf(i).Jet) { Become(i, Air[i] == AirState.Landed ? AirState.Landed : AirState.Flying); return; }
        int place = OwnFiringPlace(i, cell);
        if (place < 0) return;
        _goal[i] = place;
        Request(i);
    }

    private void UseAbility(int i)
    {
        if (Tick < AbilityReady[i]) return;
        Ability ability = TypeOf(i).Ability;
        if (ability.Holds)
        {
            if (_within[i] != 0) return; // walls are better than a trench
            // For example Lock Down: 2 seconds to lock or unlock, no movement, 40% more range.
            if (IsCaught(i) || IsSwimming(i)) return;
            if (FliesToLand(i)) return;
            Halt(i);
            _boards[i] = 0; // no transport that called him before counts any more
            _later[i] = -1;
            _mendFrom[i] = _sally[i] = 0;
            // Staying here is the order now. A tank that gets free goes on with what was planned behind the lock.
            if (Locked[i]) { Unlock(i); NextWaypoint(i); } else { _plan[i].Clear(); EndStanding(i); LockDown(i); }
            _ownLock[i] = false;
        }
        else if (ability.Use == AbilityUse.Burst)
        {
            if (IsGiant(i) && !HasMight(i)) return;
            if (IsSwimming(i) || _landsAt[i] != 0 || IsCopy(i) || ability.Effect == Effect.Dive && !IsDeep(CellOf(i), Tick)) return;
            if (IsWasted(i)) return;
            if (ability.Effect == Effect.Raise && !RaiseBuilding(i)) return; // no ground for it here
            if (ability.Effect == Effect.LetGo) { if (!Carries(i)) return; Drop(i); }
            if (ability.Effect == Effect.Crate) DropCrate(i, ability);
            if (ability.Effect == Effect.Dive) _upUntil[i] = Math.Min(_upUntil[i], Tick + DiveTicks); // the gun is silent from now on
            // For example Surge Boost: 60% faster for 4 seconds.
            _boostUntil[i] = Tick + ability.Lasts;
            AbilityReady[i] = Tick + ability.Rest;
            if (IsGiant(i)) BeginMight(i);
            if (ability.Effect == Effect.Decoys) MakeCopies(i, ability);
            if (ability.Effect == Effect.Magazine) _reload[i] = 0;
            if (ability.Effect == Effect.Storm) RaiseStorm(i, ability);
            if (ability.Effect == Effect.Flare) RaiseFlare(i, ability);
            if (ability.Effect == Effect.FireWall) RaiseWall(i);
            Note(EventKind.Used, i, -1);
        }
    }

    private void LockDown(int i)
    {
        if (_within[i] != 0) return; // walls are better than a trench
        StopStep(i);
        Locked[i] = true;
        _busyUntil[i] = Tick + TypeOf(i).Ability.Setup;
        AbilityReady[i] = Tick + TypeOf(i).Ability.Rest;
    }

    private void Unlock(int i)
    {
        if (!Locked[i]) return;
        Locked[i] = false;
        _busyUntil[i] = Tick + TypeOf(i).Ability.Setup;
        AbilityReady[i] = Tick + TypeOf(i).Ability.Rest;
    }

    /// <summary>Starts the next waypoint. Returns false when there is none.</summary>
    private bool NextWaypoint(int i)
    {
        _later[i] = -1; // what waited for the tide is over
        if (_ward[i] != 0 || IsOnPatrol(i) && TakeNextLeg(i)) return true;
        if (_plan[i].Count == 0 || IsAwaited(i)) return false;
        (OrderKind kind, int cell, int target, int pace) = _plan[i][0];
        _plan[i].RemoveAt(0);
        _boards[i] = 0; // whoever ran from the sea on his way into a transport has something newer to do
        Release(i);
        if (kind == OrderKind.Attack) { Attack(i, KnownSlot(i, target)); return Order[i] == OrderKind.Attack || NextWaypoint(i); }
        if (kind == OrderKind.Retreat) { GoBack(i, cell); return true; }
        if (kind == OrderKind.Leave) return BeginLetOut(i) || NextWaypoint(i);
        if (kind == OrderKind.Escort) return BeginEscort(i, target) || NextWaypoint(i);
        if (kind == OrderKind.LayMines) return BeginMine(i, cell) || NextWaypoint(i);
        if (kind == OrderKind.Patrol) { BeginPatrol(i, cell, pace); return NextWaypoint(i); }
        if (kind == OrderKind.Scatter) { kind = OrderKind.Move; cell = Map.CellAt(X[i] + WayX[i * 5 & 15] * 12, Y[i] + WayY[i * 5 & 15] * 12); }
        if (kind is OrderKind.Ability or OrderKind.AwaitTide) { Halt(i); Order[i] = kind; _until[i] = cell; TakeUp(i); return true; }
        if (kind == OrderKind.ForceFire) FireAtPlace(i, cell); else if (kind == OrderKind.Enter && target >= 0) Board([i], SlotOf(target)); else if (kind == OrderKind.Enter) GoInside(i, cell); else Go(i, kind, cell);
        if (Order[i] == OrderKind.None) return NextWaypoint(i); // it can never get there, or has no weapon
        _pace[i] = pace;
        return true;
    }

    /// <summary>A step that takes no way: use the ability, or wait for the sea. Asked every tick until it is done.</summary>
    private void TakeUp(int i)
    {
        if (Order[i] == OrderKind.AwaitTide)
        {
            if (!Map.Clock.Still && Map.Clock.Phase(Tick) != (TidePhase)_until[i]) return; // nobody waits for a sea that stands still
        }
        else if (TypeOf(i).Ability.Holds && !Locked[i] && !IsCaught(i) && !IsSwimming(i) && _within[i] == 0)
        {
            if (Tick < AbilityReady[i]) return; // it has just let go of the ground
            if (FliesToLand(i, queued: true)) return;
            LockDown(i);
            _ownLock[i] = false;
            Order[i] = OrderKind.None;
            return; // what comes after it waits until the player lets the tank go
        }
        else if (TypeOf(i).Ability.Use == AbilityUse.Burst) UseAbility(i);
        Order[i] = OrderKind.None;
        NextWaypoint(i);
    }

    /// <summary>In the order in which they stand along a line already, so that nobody crosses the way of another. All kinds share one line.</summary>
    private int[] AlongTheLine(int[] units, int start, int end)
    {
        if (!Has(units[0], Wit.Obeys)) return units;
        long dx = Map.CentreX(end) - Map.CentreX(start), dy = Map.CentreY(end) - Map.CentreY(start);
        return [.. units.OrderBy(i => X[i] * dx + Y[i] * dy).ThenBy(IdOf)];
    }

    /// <summary>The place of one unit on a line between two places.</summary>
    private int OnLine(int count, int n, int start, int end)
    {
        int part = count == 1 ? 500 : n * 1000 / (count - 1);
        return (start / Map.Width * (1000 - part) + end / Map.Width * part) / 1000 * Map.Width + (start % Map.Width * (1000 - part) + end % Map.Width * part) / 1000;
    }

    private void Go(int i, OrderKind order, int cell)
    {
        if (IsGiant(i)) cell = InsideMap(cell); // it never stands at the very edge
        _berth[i] = 0;
        int place = Kind[i] == Mover.Air || IsGiant(i) ? cell : Kind[i] == Mover.Ship && order is OrderKind.Move or OrderKind.Retreat && _plan[i].Count == 0 && Has(i, Wit.Berths) && BerthFor(i, cell) is >= 0 and var berth ? berth : FreePlace(i, Player[i], Kind[i], cell, Map.Region(Kind[i], CellOf(i)));
        if (place < 0) return;
        if (_load[i] != 0) _delivers[i] = Carries(i);
        Unlock(i);
        Reserve(i, place, 60 * Tide.TicksPerSecond);
        Order[i] = order;
        _goal[i] = place;
        _step[i] = -1;
        _march[i] = order == OrderKind.AttackMove ? place : -1;
        if (_yard[i] < 0 && order == OrderKind.Move) GatherInRows(i, cell); else _yard[i] = 0;
        Request(i);
    }

    /// <summary>The place of one unit in a block around the target.</summary>
    private int Slot(int[] units, int n, int target)
    {
        int columns = Math.Max(1, Numbers.Sqrt(units.Length * 3 / 2)), rows = (units.Length + columns - 1) / columns;
        int gap = TypeOf(units[n]).Reach * 2 / Map.CellSize, side = IsTurned(units[n]) ? -1 : 1, down = Map.South(StartOf(Player[units[n]])); // two armies that face each other line up as mirror images
        int x = Math.Clamp(target % Map.Width + side * (n % columns * 2 - columns + 1) * gap / 2, 0, Map.Width - 1);
        int y = Math.Clamp(target / Map.Width + down * (n / columns * 2 - rows + 1) * gap / 2, 0, Map.Height - 1);
        return y * Map.Width + x;
    }

    /// <summary>Sends units of one type to a place, each to its own spot: a block, or a line between two places.</summary>
    private void Send(int[] units, OrderKind order, int target, int end)
    {
        if (target < 0) return;
        // On an attack the first ones do not drive on past the goal to make room: there they would meet the enemy alone.
        if (end < 0 && order != OrderKind.AttackMove && FarthestFirst(units, target) is { } places)
        {
            for (int n = 0; n < units.Length; n++) Go(places[n].Unit, order, OnThisSide(places[n].Unit, places[n].Cell, target));
            return;
        }
        for (int n = 0; n < units.Length; n++)
        {
            Go(units[n], order, end >= 0 ? OnLine(units.Length, n, target, end) : OnThisSide(units[n], Slot(units, n, target), target));
        }
    }

    private void Halt(int i)
    {
        Order[i] = OrderKind.None;
        _breach[i] = 0;
        StopWaiting(i);
        _path[i].Clear();
        _next[i] = 0;
        _goal[i] = _step[i] = _march[i] = -1;
        _pace[i] = 0;
    }

    /// <summary>First out of reach of the sea. Who is there already goes home, when the order names a home: a computer leaves it out.</summary>
    private void GoBack(int i, int home)
    {
        Unlock(i);
        Order[i] = OrderKind.None;
        if (home >= 0 && (Kind[i] is Mover.Land or Mover.Foot or Mover.Ship || Kind[i] == Mover.Hover && Has(i, Wit.Obeys)) && Map.NeverCloses(Map.Shore(Kind[i]), CellOf(i))) Go(i, OrderKind.Retreat, home);
        if (Order[i] == OrderKind.None) GoToSafety(i, OrderKind.Retreat);
    }

    /// <summary>The nearest place that stays dry, or for ships deep enough.</summary>
    private void GoToSafety(int i, OrderKind order)
    {
        Release(i);
        Order[i] = order;
        _step[i] = _march[i] = _guard[i] = -1;
        _pace[i] = _berth[i] = 0;
        // A submarine is safe where it can hide, and not where it lies in the shallows for everybody to see.
        _goal[i] = TypeOf(i).Dives > 0 && DeepPlace(i) is >= 0 and var deep ? deep : PathFinder.Safety;
        Request(i);
    }

    /// <summary>Whether the sea leaves it alone here, for one who flees from it.</summary>
    private bool IsHaven(int i, int cell) => Map.IsSafe(Team[i], Kind[i], cell) || _goal[i] <= PathFinder.Refuge && Map.NeverCloses(Map.Shore(Kind[i]), cell);

    /// <summary>Heads for a place from which the attack target is in range.</summary>
    private void Follow(int i)
    {
        if (Kind[i] == Mover.Fixed) { Halt(i); return; }
        if (Locked[i] && !_ownLock[i]) return; // a tank that the player locked waits for the target to come
        Unlock(i);
        bool seen = Shows(i, _target[i]);
        if (!seen && WaitsForLight(i)) { _path[i].Clear(); (_next[i], _goal[i]) = (0, -1); return; }
        int there = KnownPlace(i, _target[i]), place = seen ? WorksAtWalls(i, _target[i]) ? WorkPlace(i, _target[i]) : PlaceInReach(i, there) : FreePlace(i, Player[i], Kind[i], there, Map.Region(Kind[i], CellOf(i)));
        // Out of sight it goes to where the target was last seen. When it is as near as it can get, it gives up.
        if (place < 0 || !seen && Near(i, place, 4000)) { _target[i] = -1; return; }
        _goal[i] = place;
        Request(i);
    }

    /// <summary>From where it reaches its target. In a crowd each takes a place of its own, or the last ones would stand behind the others and never shoot.</summary>
    private int PlaceInReach(int i, int there)
    {
        int reach = ReachAt(i, _target[i]);
        if (TypeOf(i).Repairs && Kind[i] != Mover.Air && Has(i, Wit.Obeys) && Team[_target[i]] == Team[i] && MendPlace(i, _target[i]) is >= 0 and var beside) return beside;
        return OwnFiringPlace(i, there, reach);
    }

    /// <summary>A place from where it reaches another one, and where nobody of its side stands or is going to stand. Without such a place the nearest one.</summary>
    private int OwnFiringPlace(int i, int cell, int reach = 0)
    {
        if (Kind[i] == Mover.Air || IsGiant(i) || !Has(i, Wit.Obeys)) return FiringPlace(i, cell, reach: reach);
        int own = FiringPlace(i, cell, reach: reach, free: true);
        if (own < 0) return FiringPlace(i, cell, reach: reach);
        Release(i);
        Reserve(i, own, 20 * Tide.TicksPerSecond);
        return own;
    }

    /// <summary>How near a unit has to be to what it was sent to, in mm.</summary>
    private int ReachAt(int i, int target) => IsGiant(i) ? TypeOf(target).Reach + 4000 : IsPrey(i, target) ? TypeOf(i).Hacks * 97 / 100 : TypeOf(i).Brood >= 0 ? TypeOf(i).BroodReach * 85 / 100 : TypeOf(i).Lifts > 0 && Blow(i, target) == 0 ? HookWithin / 2 : TypeOf(i).Charms > 0 && TypeOf(i).Guns.Length == 0 ? TypeOf(i).Charms * 9 / 10 : HasWorkAt(i, target) ? TypeOf(target).Reach + 3500 : ReachOf(i, target) * 8 / 10;

    /// <param name="ever">Also places that the sea has closed now.</param>
    /// <param name="reach">How far from the goal it may be, in mm. Left out: where its first weapon reaches.</param>
    /// <param name="free">Only where nobody of its side stands or is going to stand.</param>
    private int FiringPlace(int i, int goal, bool ever = false, int reach = 0, bool free = false)
    {
        Mover kind = Kind[i];
        int region = Map.Region(kind, CellOf(i)), cx = goal % Map.Width, cy = goal / Map.Width;
        if (kind == Mover.Air || IsGiant(i))
        {
            if (TypeOf(i).Pops && !ever && CoverFrom(i, Map.CentreX(goal), Map.CentreY(goal), reach > 0 ? reach * 95 / 80 : RangeOf(i) * 95 / 100) is >= 0 and var hidden) return hidden;
            // Straight towards it until it is near enough.
            long dx = Map.CentreX(goal) - X[i], dy = Map.CentreY(goal) - Y[i], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), way = Math.Max(0, far - (reach > 0 ? reach : RangeOf(i) * 8 / 10));
            return Map.CellAt((int)(X[i] + dx * way / far), (int)(Y[i] + dy * way / far));
        }
        int best = -1;
        reach = Math.Max(2, (reach > 0 ? reach : RangeOf(i) * 8 / 10) / Map.CellSize);
        long nearest = long.MaxValue;
        int turn = IsTurned(i) && Has(i, Wit.Obeys) ? -1 : 1; // of two places that are equally near each side takes the mirrored one
        for (int down = -reach; down <= reach; down += 2)
            for (int across = -reach; across <= reach; across += 2)
            {
                (int x, int y) = (cx + turn * across, cy + turn * down);
                if ((uint)x >= Map.Width || (uint)y >= Map.Height) continue;
                int cell = y * Map.Width + x;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach || Map.Region(kind, cell) != region) continue;
                if ((ever ? !Map.EverOpen(kind, cell) : Map.IsClosed(Map.Shore(kind), cell, Tick)) || !Map.CanPark(kind, cell) || Distance(i, cell) >= nearest) continue;
                if (free && (Map.IsBlocked(cell) || _finder.ReservedUntil[Team[i]][cell] > Tick && _reservedBy[Team[i]][cell] != i)) continue;
                nearest = Distance(i, cell);
                best = cell;
            }
        return best;
    }

    private void Reserve(int i, int cell, int ticks)
    {
        if (Kind[i] == Mover.Air || IsGiant(i)) return;
        _spot[i] = cell;
        int reach = TypeOf(i).Reach * 7 / 5 / Map.CellSize, x = cell % Map.Width, y = cell / Map.Width;
        // The middle of a building with an even number of cells lies between two of them.
        int right = TypeOf(i).IsBuilding && TypeOf(i).Wide % 2 == 0 ? 1 : 0, below = TypeOf(i).IsBuilding && TypeOf(i).Deep % 2 == 0 ? 1 : 0;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach - below); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach - right); nx++)
            {
                int place = ny * Map.Width + nx;
                if (_finder.ReservedUntil[Team[i]][place] > Tick + ticks) continue;
                _finder.ReservedUntil[Team[i]][place] = Tick + ticks;
                _reservedBy[Team[i]][place] = i;
            }
    }

    private void Release(int i)
    {
        if (_spot[i] < 0 || Kind[i] == Mover.Fixed && Alive[i]) return; // the ground around a building stays free
        int reach = TypeOf(i).Reach * 7 / 5 / Map.CellSize, x = _spot[i] % Map.Width, y = _spot[i] / Map.Width;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach); nx++)
                if (_reservedBy[Team[i]][ny * Map.Width + nx] == i) _finder.ReservedUntil[Team[i]][ny * Map.Width + nx] = 0;
        _spot[i] = -1;
    }

    /// <summary>The free parking place nearest to a cell, so units do not fight over a spot.</summary>
    /// <param name="most">How many cells away it may be. Nearer than usual it is a free one or none, -1.</param>
    private int FreePlace(int unit, int player, Mover kind, int cell, int region, int most = Widest)
    {
        // Who starts in the south looks in the mirrored order, so neither side gets the better places.
        int team = _sides[player];
        bool turned = _turned[player];
        if (turned) cell = Map.Opposite(cell);
        int cx = cell % Map.Width, cy = cell / Map.Width, fallback = -1;
        for (int ring = 0; ring <= most; ring++)
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = cx - ring, across = ring == 0 || Math.Abs(y - cy) == ring ? 1 : 2 * ring; x <= cx + ring; x += across) // only the edge of the square
                {
                    if ((uint)x >= Map.Width) continue;
                    int place = turned ? Map.Opposite(y * Map.Width + x) : y * Map.Width + x;
                    if (!Map.CanPark(kind, place) || Map.Region(kind, place) != region) continue;
                    if (fallback < 0) fallback = place;
                    if (_finder.ReservedUntil[team][place] <= Tick || _reservedBy[team][place] == unit) return place;
                }
        return most == Widest ? fallback : -1;
    }
    private const int Widest = 60;

    private void Request(int unit)
    {
        if (TypeOf(unit).IsSnare) { Halt(unit); return; } // it has nowhere to go
        if (IsGiant(unit)) { WayOfGiant(unit); return; }
        if (Kind[unit] == Mover.Air)
        {
            // Aircraft fly straight, and need nobody to look for a way. Safe for them is home.
            _path[unit].Clear();
            _next[unit] = 0;
            _path[unit].Add(new PathFinder.Stop(_goal[unit] <= PathFinder.Safety ? HomeOf(unit) : _goal[unit], 0));
            return;
        }
        if (_waits[unit] > 0 && _waits[unit] != _goal[unit] + 3) StopWaiting(unit); // it wants to go somewhere else now
        if (_queued[unit] || _searching[Team[unit]] == (IdOf(unit), _goal[unit])) return;
        _queued[unit] = true;
        _requests[Team[unit]].Enqueue(unit);
    }

    /// <summary>A search that is not done goes on in the next tick. In the crowd on a small map each one is finished at once.</summary>
    private bool SearchesGoOn => Views.Count > 0 || Map.Blocks != null;

    private void FindPaths()
    {
        if (SearchesGoOn)
        {
            // Each side has its own share of the time. So nobody can tell from slow units that a hidden enemy is busy.
            for (int side = 0; side < Sides; side++)
            {
                int left = Map.Blocks == null ? SearchShare : Math.Min(SearchShare, SearchAll / Sides), before = 0;
                PathFinder finder = _finders[side];
                while (left > 0)
                {
                    before = finder.Opened;
                    if (_searching[side].Unit < 0)
                    {
                        if (!_requests[side].TryDequeue(out int next)) break;
                        _queued[next] = false;
                        if (!Alive[next] || _goal[next] == -1) continue;
                        if (TypeOf(next).IsSnare) { Halt(next); continue; } // it lies where it was laid
                        GoBeside(next);
                        finder.Breaks = BreakTime(next);
                        finder.Begin(side, TypeOf(next).Tread, TravelSpeed(next), CellOf(next), _goal[next], Tick, Wades(next), IsTurned(next));
                        before = 0; // on a large map it has looked at the blocks already
                        _searching[side] = (IdOf(next), _goal[next]);
                        Searches++;
                    }
                    int unit = SlotOf(_searching[side].Unit);
                    // Lost, or it wants to go somewhere else now.
                    if (unit < 0 || _goal[unit] != _searching[side].Goal) { _searching[side].Unit = -1; continue; }
                    if (finder.IsStale) { _searching[side].Unit = -1; Request(unit); continue; } // the ground has changed meanwhile
                    bool? found = finder.Go(left, _path[unit]);
                    CellsSearched += finder.Opened - before;
                    left -= finder.Opened - before + 1;
                    if (found == null) break;
                    _searching[side].Unit = -1;
                    if (finder.Unsure)
                    {
                        AskAgain(side, (IdOf(unit), _goal[unit], found.Value ? Tick + finder.Duration : int.MaxValue));
                        if (!found.Value) { _queued[unit] = true; _waits[unit] = _goal[unit] + 3; continue; }
                    }
                    TakeWay(unit, found.Value, finder);
                }
                if (Map.Blocks != null) LookAgain(side, Math.Max(left, SearchAll / Sides / 4));
            }
            return;
        }
        // The sides take turns. With one queue, the side that gives its orders first would always set off first.
        while (CellsSearched < SearchBudget)
        {
            int side = _turn, unit = -1;
            for (int n = 0; n < Sides; n++, side = (side + 1) % Sides) if (_requests[side].TryDequeue(out unit)) break; else unit = -1;
            if (unit < 0) break;
            _turn = (side + 1) % Sides;
            Search(unit);
        }

        void Search(int i)
        {
            _queued[i] = false;
            if (!Alive[i] || _goal[i] == -1) return;
            if (TypeOf(i).IsSnare) { Halt(i); return; }
            FindPath(i);
            Searches++;
        }
    }

    /// <summary>
    /// For those whose quick search was not sure, on a large map: a search over all cells, with what is left of the time. Who
    /// has a way already drives, and changes it when there is a better one. Who has none waits.
    /// </summary>
    private void LookAgain(int side, int left)
    {
        PathFinder finder = _patient[side] ??= new PathFinder(Map) { Unhurried = true, Margin = Settings.Margin, ReservedUntil = _finder.ReservedUntil, ReservedBy = _reservedBy, Spots = _spot };
        while (left > 0)
        {
            ref var now = ref _secondNow[side];
            int before = finder.Opened;
            if (now.Unit < 0)
            {
                if (!NextToLook(side, out now)) { now.Unit = -1; return; }
                if (!Holds(now)) { GiveUp(now.Unit); now.Unit = -1; continue; }
                int next = SlotOf(now.Unit);
                finder.Breaks = BreakTime(next);
                finder.BeginAgain(side, TypeOf(next).Tread, TravelSpeed(next), CellOf(next), now.Goal, Tick, Wades(next), IsTurned(next), now.Arrive == int.MaxValue ? int.MaxValue : Math.Max(0, now.Arrive - Tick));
                before = 0;
                Searches++;
            }
            if (!Holds(now)) { GiveUp(now.Unit); now.Unit = -1; continue; }
            int unit = SlotOf(now.Unit);
            // Somebody builds nearly always somewhere, and such a search takes many ticks: it goes on, and what it has found is looked at in the end.
            bool? found = finder.Go(left, _betterWay);
            CellsSearched += finder.Opened - before;
            left -= finder.Opened - before + 1;
            if (found == null) return;
            bool waited = now.Arrive == int.MaxValue;
            if (finder.IsStale && (found == true ? !finder.CanDrive(_betterWay) : waited)) { var again = now; now.Unit = -1; AskAgain(side, again); continue; }
            now.Unit = -1;
            if (found == false && !waited) continue; // it has the best already
            int goal = _goal[unit], here = CellOf(unit);
            bool leads = found == true && finder.Leads, safe = Map.IsSafe(side, Kind[unit], here);
            if (leads) _finders[side].Learn(finder, Tick);
            // The others of its group want the same. Where there is no way, only for those who stand on the same kind of ground: who is safe can wait for the tide.
            for (int i = 0; i < Count && (leads || found == false); i++)
            {
                if (i == unit || !Alive[i] || Team[i] != side || Type[i] != Type[unit] || _goal[i] < 0 || !IsBeside(_goal[i], goal) || !IsBeside(CellOf(i), here)) continue;
                if (_waits[i] > 0 && leads) { StopWaiting(i); Request(i); }
                else if (_waits[i] > 0) { if (Map.IsSafe(side, Kind[i], CellOf(i)) == safe) { StopWaiting(i); _path[i].Clear(); TakeWay(i, false, finder); } }
                else if (leads && IsMoving(i)) Request(i);
            }
            if (waited) StopWaiting(unit);
            else
            {
                // It has driven on since the search began, so it must not go back to where the new way begins. A new search from
                // here would find ways that are quicker but leave no time for a jam: of 540 tanks 21 drowned then, and not 13.
                int near = NearestStop(unit);
                if (near < 0) continue;
                _betterWay.RemoveRange(0, near);
            }
            _path[unit].Clear();
            _path[unit].AddRange(_betterWay);
            TakeWay(unit, found.Value, finder);
        }

        void GiveUp(int id) { if (SlotOf(id) is >= 0 and var i && _waits[i] != _goal[i] + 3) StopWaiting(i); }
        bool Holds((int Unit, int Goal, int Arrive) of) => SlotOf(of.Unit) is >= 0 and var i && _goal[i] == of.Goal && (of.Arrive == int.MaxValue ? _waits[i] > 0 : IsMoving(i));
        bool IsBeside(int a, int b) => Math.Abs(a % Map.Width - b % Map.Width) <= GroupReach && Math.Abs(a / Map.Width - b / Map.Width) <= GroupReach;
    }

    /// <summary>The stop of the better way that a unit stands at, or -1 when it is not on that way.</summary>
    private int NearestStop(int unit)
    {
        int here = CellOf(unit), best = -1, nearest = 3;
        for (int n = 0; n < _betterWay.Count; n++)
        {
            int cell = _betterWay[n].Cell, far = Math.Max(Math.Abs(cell % Map.Width - here % Map.Width), Math.Abs(cell / Map.Width - here / Map.Width));
            if (far < nearest) (nearest, best) = (far, n);
        }
        return best;
    }

    /// <summary>Puts a unit in the queue for a second look, once: who asks again keeps its place.</summary>
    private void AskAgain(int side, (int Unit, int Goal, int Arrive) ask)
    {
        if (_secondNow[side] is var now && now.Unit == ask.Unit && now.Goal == ask.Goal && now.Arrive == int.MaxValue == (ask.Arrive == int.MaxValue)) return;
        bool there = false;
        for (int n = _second[side].Count; n > 0; n--)
        {
            var next = _second[side].Dequeue();
            if (next.Unit == ask.Unit) { if (there) continue; (next, there) = (ask, true); }
            _second[side].Enqueue(next);
        }
        if (!there) _second[side].Enqueue(ask);
    }

    /// <summary>The next one for a second look: first those who have no way at all and stand.</summary>
    private bool NextToLook(int side, out (int Unit, int Goal, int Arrive) next)
    {
        next = (-1, 0, 0);
        for (int n = _second[side].Count; n > 0; n--)
        {
            var one = _second[side].Dequeue();
            if (next.Unit < 0 && one.Arrive == int.MaxValue) next = one; else _second[side].Enqueue(one);
        }
        return next.Unit >= 0 || _second[side].TryDequeue(out next);
    }

    private const int GroupReach = 40;              // cells
    private readonly List<PathFinder.Stop> _betterWay = [];

    private void StopWaiting(int i)
    {
        if (_waits[i] == 0) return;
        _waits[i] = 0;
        _queued[i] = false;
    }

    private void FindPath(int i)
    {
        GoBeside(i);
        _finder.Breaks = BreakTime(i);
        bool found = _finder.Find(Team[i], TypeOf(i).Tread, TravelSpeed(i), CellOf(i), _goal[i], Tick, _path[i], Wades(i), IsTurned(i));
        CellsSearched += _finder.Opened;
        TakeWay(i, found, _finder);
    }

    /// <summary>When somebody has built where a unit was going, it goes beside that. A wall of its own side is no better than a house: it would look for its way over the whole map again and again.</summary>
    private void GoBeside(int i)
    {
        if (_goal[i] < 0 || _step[i] >= 0 || !Map.IsBlocked(_goal[i]) && !(Kind[i] != Mover.Foot && Map.IsWalled(Team[i], _goal[i]) && !Map.IsEnemyWall(Team[i], _goal[i])) || FreePlace(i, Player[i], Kind[i], _goal[i], Map.Region(Kind[i], CellOf(i))) is not (>= 0 and var near)) return;
        if (_march[i] == _goal[i]) _march[i] = near;
        _goal[i] = near;
    }

    /// <summary>What a unit does with the way that was found for it, or without one.</summary>
    private void TakeWay(int i, bool found, PathFinder finder)
    {
        int start = CellOf(i), team = Team[i];
        Mover kind = Kind[i];
        List<PathFinder.Stop> path = _path[i];
        _next[i] = _neckSeen[i] = 0;
        if (!found && kind == Mover.Ship && Map.IsClosed(kind, start, Tick) && _step[i] < 0 && _goal[i] >= 0)
        {
            // Aground: the order waits for the water.
            _later[i] = _goal[i];
            _laterOrder[i] = Order[i];
            _goal[i] = -1;
            return;
        }
        if (!found && Order[i] == OrderKind.Retreat && _goal[i] >= 0 && _step[i] < 0) { _goal[i] = PathFinder.Safety; Request(i); return; } // it does not get to deep water in time
        if (_goal[i] <= PathFinder.Safety)
        {
            if (found && path.Count > 0) Reserve(i, path[^1].Cell, 60 * Tide.TicksPerSecond);
            else if (found) Arrive(i); // it stands there already
            else if (_goal[i] > PathFinder.LastRefuge && Has(i, Wit.Parks)) { _goal[i]--; Request(i); } // all level places are taken: better on a slope and close together than in the sea
            return;
        }
        if (_step[i] >= 0)
        {
            // A step of its own that turns out to be a detour is not worth it.
            if (!found || finder.Duration > (_onSally[i] || _step[i] == _guard[i] ? 40 : 12) * Tide.TicksPerSecond) StopStep(i);
            return;
        }
        if (Refuses(i, found, finder)) return;
        if (!found && KeepsOrder(i, start)) { path.Clear(); WaitsInSafety(i); return; }
        if (found && _cautious[i] && IsTrap(team, Type[i], _goal[i], Tick + finder.Duration)) { found = false; path.Clear(); }
        if (found && finder.WaitsInTheOpen && !Map.IsSafe(team, kind, start))
        {
            // Too long to wait out here: park on safe ground first and cross when the tide allows.
            _later[i] = _goal[i];
            _laterOrder[i] = Order[i];
            _goal[i] = PathFinder.Safety;
            if (Map.Blocks != null) { path.Clear(); Request(i); return; }
            finder.Find(team, TypeOf(i).Tread, SpeedOf(i), start, PathFinder.Safety, Tick, path, Wades(i), IsTurned(i));
            CellsSearched += finder.Opened;
            return;
        }
        if (!found) Halt(i);
        else if (path.Count == 0) Arrive(i);
        else
        {
            if (Has(i, Wit.Shelters)) WaitInShelter(team, Type[i], TravelSpeed(i), start, Tick, path);
            if (Has(i, Wit.LeavesFire)) LeaveFire(i, path);
            Shorten(i);
            FindNeck(i);
        }
    }
}
