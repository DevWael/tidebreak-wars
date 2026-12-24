namespace TidebreakWars.Rules;

// Orders, parking places and routes.
public sealed partial class World
{
    private void Obey(Command command)
    {
        int[] units = [.. command.Units.Select(SlotOf).Where(i => i >= 0 && Player[i] == command.Player)];
        if (command.Kind == OrderKind.SetRally) { foreach (int i in units) if (TypeOf(i).IsBuilding) Rally[i] = command.Cell; return; }
        // A building only turns its weapon.
        if (command.Kind is not (OrderKind.None or OrderKind.Attack or OrderKind.ForceFire or OrderKind.SetStance)) units = [.. units.Where(i => Kind[i] != Mover.Fixed)];
        if (units.Length == 0) return;
        if (command.Kind == OrderKind.SetStance) 
        {
            foreach (int i in units)
            {
                Stances[i] = (Stance)Math.Clamp(command.Cell, 0, 3);
                if (Stances[i] is not (Stance.HoldGround or Stance.HoldFire)) continue;
                _guard[i] = -1; // hold this place, not the one it guarded before
                if (_step[i] >= 0) StopStep(i);
            }
            return;
        }
        if (command.Kind == OrderKind.SetAuto) { foreach (int i in units) Auto[i] = command.Cell > 0; return; }
        if (command.Kind == OrderKind.Ability && !command.Queue) { foreach (int i in units) UseAbility(i); return; }
        if (command.Queue && command.Kind != OrderKind.None) // to stop is always for now
        {
            // Everybody remembers it for later, and units that have nothing to do start at once.
            int[] idle = [.. units.Where(i => Order[i] == OrderKind.None && _plan[i].Count == 0)];
            int pace = command.CellEnd < 0 ? 0 : units.Min(i => SpeedOf(i));
            foreach (IGrouping<int, int> group in units.GroupBy(i => command.CellEnd < 0 ? 0 : Type[i]))
            {
                int[] all = [.. group];
                for (int n = 0; n < all.Length; n++)
                {
                    bool place = command.Cell >= 0 && command.Kind is not (OrderKind.AwaitTide or OrderKind.ForceFire); // all shells go to one spot
                    _plan[all[n]].Add((command.Kind, !place ? command.Cell : command.CellEnd < 0 ? Slot(all, n, command.Cell) : OnLine(all.Length, n, command.Cell, command.CellEnd), command.Target, pace));
                }
            }
            foreach (int i in idle) { StartAfresh(i, command.Cautious); NextWaypoint(i); }
            return;
        }
        foreach (int i in units) { _plan[i].Clear(); StartAfresh(i, command.Cautious); }
        switch (command.Kind)
        {
            case OrderKind.None:
                foreach (int i in units) Halt(i);
                break;
            case OrderKind.Retreat:
                foreach (int i in units) { Unlock(i); GoToSafety(i, OrderKind.Retreat); }
                break;
            case OrderKind.Attack:
                foreach (int i in units) Attack(i, KnownSlot(i, command.Target));
                break;
            case OrderKind.ForceFire:
                foreach (int i in units) FireAtPlace(i, command.Cell);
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
                foreach (IGrouping<int, int> group in units.GroupBy(i => Type[i])) Send([.. group], command.Kind, command.Cell, command.CellEnd);
                if (command.CellEnd < 0) break;
                int slowest = units.Min(i => SpeedOf(i));
                foreach (int i in units) _pace[i] = slowest;
                break;
        }
    }

    /// <summary>Somebody builds where a unit stands: it steps out, whatever it was told to do here. An order to go somewhere it keeps.</summary>
    private void MakeRoom(int i)
    {
        if (IsMoving(i) || _queued[i]) return;
        Unlock(i);
        if (Order[i] is OrderKind.ForceFire or OrderKind.Attack) Halt(i);
        _guard[i] = -1;
        int place = FreePlace(i, Team[i], Kind[i], CellOf(i), Map.Region(Kind[i], CellOf(i)));
        if (place >= 0) Step(i, place);
    }

    private void StartAfresh(int i, bool cautious)
    {
        Release(i);
        _later[i] = _target[i] = _guard[i] = _fireAt[i] = -1;
        _idle[i] = 0;
        _pace[i] = 0;
        _cautious[i] = cautious;
        if (Order[i] == OrderKind.ForceFire) Halt(i); // it has no place to fire at any more, even if the new order comes to nothing
    }

    private void Attack(int i, int target)
    {
        if (target < 0 || target == i || !Knows(i, target) || Blow(i, target) == 0 && !HasWorkAt(i, target)) return;
        Halt(i); // forget where it was going
        Order[i] = OrderKind.Attack;
        _target[i] = target;
        if (!Shows(i, target) || !InRange(i, target)) Follow(i);
    }

    private void FireAtPlace(int i, int cell)
    {
        if (cell < 0 || TypeOf(i).Damage == 0 || Kind[i] == Mover.Fixed && !Near(i, cell, RangeOf(i))) return;
        Halt(i);
        Order[i] = OrderKind.ForceFire;
        _fireAt[i] = cell;
        _firing[i] = 0;
        if (Near(i, cell, RangeOf(i))) return;
        if (_ownLock[i]) Unlock(i);
        if (TypeOf(i).Jet) { Become(i, Air[i] == AirState.Landed ? AirState.Landed : AirState.Flying); return; }
        int place = FiringPlace(i, cell);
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
            // For example Lock Down: 2 seconds to lock or unlock, no movement, 40% more range.
            if (IsCaught(i) || IsSwimming(i)) return;
            Halt(i);
            _later[i] = -1;
            // Staying here is the order now. A tank that gets free goes on with what was planned behind the lock.
            if (Locked[i]) { Unlock(i); NextWaypoint(i); } else { _plan[i].Clear(); LockDown(i); }
            _ownLock[i] = false;
        }
        else if (ability.Use == AbilityUse.Burst)
        {
            if (IsSwimming(i)) return;
            // For example Surge Boost: 60% faster for 4 seconds.
            _boostUntil[i] = Tick + ability.Lasts;
            AbilityReady[i] = Tick + ability.Rest;
            Note(EventKind.Used, i, -1);
        }
    }

    private void LockDown(int i)
    {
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
        if (_plan[i].Count == 0) return false;
        (OrderKind kind, int cell, int target, int pace) = _plan[i][0];
        _plan[i].RemoveAt(0);
        Release(i);
        if (kind == OrderKind.Attack) { Attack(i, KnownSlot(i, target)); return Order[i] == OrderKind.Attack || NextWaypoint(i); }
        if (kind == OrderKind.Retreat) { Unlock(i); GoToSafety(i, kind); return true; }
        if (kind == OrderKind.Scatter) { kind = OrderKind.Move; cell = Map.CellAt(X[i] + WayX[i * 5 & 15] * 12, Y[i] + WayY[i * 5 & 15] * 12); }
        if (kind is OrderKind.Ability or OrderKind.AwaitTide) { Halt(i); Order[i] = kind; _until[i] = cell; TakeUp(i); return true; }
        if (kind == OrderKind.ForceFire) FireAtPlace(i, cell); else Go(i, kind, cell);
        if (Order[i] == OrderKind.None) return NextWaypoint(i); // it can never get there, or has no weapon
        _pace[i] = pace;
        return true;
    }

    /// <summary>A step that takes no way: use the ability, or wait for the sea. Asked every tick until it is done.</summary>
    private void TakeUp(int i)
    {
        if (Order[i] == OrderKind.AwaitTide)
        {
            if (Tide.Phase(Tick) != (TidePhase)_until[i]) return;
        }
        else if (TypeOf(i).Ability.Holds && !Locked[i] && !IsCaught(i) && !IsSwimming(i))
        {
            if (Tick < AbilityReady[i]) return; // it has just let go of the ground
            LockDown(i);
            _ownLock[i] = false;
            Order[i] = OrderKind.None;
            return; // what comes after it waits until the player lets the tank go
        }
        else if (TypeOf(i).Ability.Use == AbilityUse.Burst) UseAbility(i);
        Order[i] = OrderKind.None;
        NextWaypoint(i);
    }

    /// <summary>The place of one unit on a line between two places.</summary>
    private static int OnLine(int count, int n, int start, int end)
    {
        int part = count == 1 ? 500 : n * 1000 / (count - 1);
        return (start / Map.Width * (1000 - part) + end / Map.Width * part) / 1000 * Map.Width + (start % Map.Width * (1000 - part) + end % Map.Width * part) / 1000;
    }

    private void Go(int i, OrderKind order, int cell)
    {
        int place = Kind[i] == Mover.Air ? cell : FreePlace(i, Team[i], Kind[i], cell, Map.Region(Kind[i], CellOf(i)));
        if (place < 0) return;
        Unlock(i);
        Reserve(i, place, 60 * Tide.TicksPerSecond);
        Order[i] = order;
        _goal[i] = place;
        _step[i] = -1;
        _march[i] = order == OrderKind.AttackMove ? place : -1;
        Request(i);
    }

    /// <summary>The place of one unit in a block around the target.</summary>
    private int Slot(int[] units, int n, int target)
    {
        int columns = Math.Max(1, Numbers.Sqrt(units.Length * 3 / 2)), rows = (units.Length + columns - 1) / columns;
        int gap = TypeOf(units[n]).Reach * 2 / Map.CellSize, side = Team[units[n]] == 0 ? 1 : -1; // the two teams line up as mirror images
        int x = Math.Clamp(target % Map.Width + side * (n % columns * 2 - columns + 1) * gap / 2, 0, Map.Width - 1);
        int y = Math.Clamp(target / Map.Width + side * (n / columns * 2 - rows + 1) * gap / 2, 0, Map.Height - 1);
        return y * Map.Width + x;
    }

    /// <summary>Sends units of one type to a place, each to its own spot: a block, or a line between two places.</summary>
    private void Send(int[] units, OrderKind order, int target, int end)
    {
        if (target < 0) return;
        for (int n = 0; n < units.Length; n++)
        {
            Go(units[n], order, end >= 0 ? OnLine(units.Length, n, target, end) : Slot(units, n, target));
        }
    }

    private void Halt(int i)
    {
        Order[i] = OrderKind.None;
        _path[i].Clear();
        _next[i] = 0;
        _goal[i] = _step[i] = _march[i] = -1;
        _pace[i] = 0;
    }

    private void GoToSafety(int i, OrderKind order)
    {
        Release(i);
        Order[i] = order;
        _step[i] = _march[i] = _guard[i] = -1;
        _pace[i] = 0;
        _goal[i] = PathFinder.Safety;
        Request(i);
    }

    /// <summary>Heads for a place from which the attack target is in range.</summary>
    private void Follow(int i)
    {
        if (Kind[i] == Mover.Fixed) { Halt(i); return; }
        if (Locked[i] && !_ownLock[i]) return; // a tank that the player locked waits for the target to come
        Unlock(i);
        bool seen = Shows(i, _target[i]);
        int there = KnownPlace(i, _target[i]), place = seen ? FiringPlace(i, there, reach: ReachAt(i, _target[i])) : FreePlace(i, Team[i], Kind[i], there, Map.Region(Kind[i], CellOf(i)));
        // Out of sight it goes to where the target was last seen. When it is as near as it can get, it gives up.
        if (place < 0 || !seen && Near(i, place, 4000)) { _target[i] = -1; return; }
        _goal[i] = place;
        Request(i);
    }

    /// <summary>How near a unit has to be to what it was sent to, in mm.</summary>
    private int ReachAt(int i, int target) => HasWorkAt(i, target) ? TypeOf(target).Reach + 3500 : ReachOf(i, target) * 8 / 10;

    /// <param name="ever">Also places that the sea has closed now.</param>
    /// <param name="reach">How far from the goal it may be, in mm. Left out: where its first weapon reaches.</param>
    private int FiringPlace(int i, int goal, bool ever = false, int reach = 0)
    {
        Mover kind = Kind[i];
        int region = Map.Region(kind, CellOf(i)), cx = goal % Map.Width, cy = goal / Map.Width;
        if (kind == Mover.Air)
        {
            // Straight towards it until it is near enough.
            long dx = Map.CentreX(goal) - X[i], dy = Map.CentreY(goal) - Y[i], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), way = Math.Max(0, far - (reach > 0 ? reach : RangeOf(i) * 8 / 10));
            return Map.CellAt((int)(X[i] + dx * way / far), (int)(Y[i] + dy * way / far));
        }
        int best = -1;
        reach = Math.Max(2, (reach > 0 ? reach : RangeOf(i) * 8 / 10) / Map.CellSize);
        long nearest = long.MaxValue;
        for (int y = Math.Max(0, cy - reach); y <= Math.Min(Map.Height - 1, cy + reach); y += 2)
            for (int x = Math.Max(0, cx - reach); x <= Math.Min(Map.Width - 1, cx + reach); x += 2)
            {
                int cell = y * Map.Width + x;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach || Map.Region(kind, cell) != region) continue;
                if ((ever ? !Map.EverOpen(kind, cell) : Map.IsClosed(Map.Shore(kind), cell, Tick)) || !Map.CanPark(kind, cell) || Distance(i, cell) >= nearest) continue;
                nearest = Distance(i, cell);
                best = cell;
            }
        return best;
    }

    private void Reserve(int i, int cell, int ticks)
    {
        if (Kind[i] == Mover.Air) return;
        _spot[i] = cell;
        int reach = TypeOf(i).Reach * 7 / 5 / Map.CellSize, x = cell % Map.Width, y = cell / Map.Width;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach); nx++)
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
    private int FreePlace(int unit, int team, Mover kind, int cell, int region)
    {
        // Team 1 looks in the mirrored order, so neither side gets the better places.
        if (team == 1) cell = Map.Cells - 1 - cell;
        int cx = cell % Map.Width, cy = cell / Map.Width, fallback = -1;
        for (int ring = 0; ring <= 60; ring++)
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = cx - ring, across = ring == 0 || Math.Abs(y - cy) == ring ? 1 : 2 * ring; x <= cx + ring; x += across) // only the edge of the square
                {
                    if ((uint)x >= Map.Width) continue;
                    int place = team == 1 ? Map.Cells - 1 - (y * Map.Width + x) : y * Map.Width + x;
                    if (!Map.CanPark(kind, place) || Map.Region(kind, place) != region) continue;
                    if (fallback < 0) fallback = place;
                    if (_finder.ReservedUntil[team][place] <= Tick || _reservedBy[team][place] == unit) return place;
                }
        return fallback;
    }

    private void Request(int unit)
    {
        if (_queued[unit]) return;
        _queued[unit] = true;
        _requests[Team[unit]].Enqueue(unit);
    }

    private void FindPaths()
    {
        if (Views.Count > 0)
        {
            // Each side has its own share of the time. So nobody can tell from slow units that a hidden enemy is busy.
            for (int side = 0; side < 2; side++)
                for (int end = CellsSearched + SearchBudget * 2 / 3; CellsSearched < end && _requests[side].TryDequeue(out int i);) Search(i);
            return;
        }
        // The sides take turns. With one queue, the side that gives its orders first would always set off first.
        while (CellsSearched < SearchBudget && (_requests[_turn].TryDequeue(out int i) || _requests[1 - _turn].TryDequeue(out i)))
        {
            _turn = 1 - Team[i];
            Search(i);
        }

        void Search(int i)
        {
            _queued[i] = false;
            if (!Alive[i] || _goal[i] == -1) return;
            FindPath(i);
            Searches++;
        }
    }

    private void FindPath(int i)
    {
        int start = CellOf(i), team = Team[i];
        Mover kind = Kind[i];
        List<PathFinder.Stop> path = _path[i];
        if (kind == Mover.Air)
        {
            // Aircraft fly straight. Safe for them is home.
            path.Clear();
            _next[i] = 0;
            int home = _goal[i] == PathFinder.Safety ? HomeOf(i) : _goal[i];
            if (home != start) path.Add(new PathFinder.Stop(home, 0)); else Arrive(i);
            return;
        }
        if (_goal[i] >= 0 && _step[i] < 0 && Map.IsBlocked(_goal[i]) && FreePlace(i, team, kind, _goal[i], Map.Region(kind, start)) is >= 0 and var near)
        {
            // Somebody has built where it was going, so it goes beside that.
            if (_march[i] == _goal[i]) _march[i] = near;
            _goal[i] = near;
        }
        bool found = Find(_goal[i]);
        _next[i] = 0;
        if (!found && kind == Mover.Ship && Map.IsClosed(kind, start, Tick) && _step[i] < 0 && _goal[i] >= 0)
        {
            // Aground: the order waits for the water.
            _later[i] = _goal[i];
            _laterOrder[i] = Order[i];
            _goal[i] = -1;
            return;
        }
        if (_goal[i] == PathFinder.Safety)
        {
            if (found && path.Count > 0) Reserve(i, path[^1].Cell, 60 * Tide.TicksPerSecond);
            else if (found) Arrive(i); // it stands there already
            return;
        }
        if (_step[i] >= 0)
        {
            // A step of its own that turns out to be a detour is not worth it.
            if (!found || _finder.Duration > 12 * Tide.TicksPerSecond) StopStep(i);
            return;
        }
        if (found && _cautious[i] && IsTrap(team, Type[i], _goal[i], Tick + _finder.Duration)) { found = false; path.Clear(); }
        if (found && _finder.WaitsInTheOpen && !Map.IsSafe(team, kind, start))
        {
            // Too long to wait out here: park on safe ground first and cross when the tide allows.
            _later[i] = _goal[i];
            _laterOrder[i] = Order[i];
            _goal[i] = PathFinder.Safety;
            Find(PathFinder.Safety);
            return;
        }
        if (!found) Halt(i);
        else if (path.Count == 0) Arrive(i);

        bool Find(int goal)
        {
            bool result = _finder.Find(team, TypeOf(i).Tread, SpeedOf(i), start, goal, Tick, path);
            CellsSearched += _finder.Opened;
            return result;
        }
    }
}
