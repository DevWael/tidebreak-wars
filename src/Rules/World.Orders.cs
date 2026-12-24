namespace TidebreakWars.Rules;

// Orders, parking places and routes.
public sealed partial class World
{
    private void Obey(Command command)
    {
        int[] units = [.. command.Units.Where(i => i >= 0 && i < Count && Alive[i] && Team[i] == command.Team)];
        foreach (int i in units)
        {
            Release(i);
            _later[i] = _target[i] = -1;
            _idle[i] = 0;
            _cautious[i] = command.Cautious;
        }
        switch (command.Kind)
        {
            case OrderKind.None:
                foreach (int i in units) Halt(i);
                break;
            case OrderKind.Retreat:
                foreach (int i in units) GoToSafety(i, OrderKind.Retreat);
                break;
            case OrderKind.Attack when command.Target >= 0 && command.Target < Count && Alive[command.Target]:
                foreach (int i in units)
                {
                    Order[i] = OrderKind.Attack;
                    _target[i] = command.Target;
                    Follow(i);
                }
                break;
            case OrderKind.Move or OrderKind.AttackMove:
                foreach (IGrouping<Mover, int> group in units.GroupBy(i => Kind[i]))
                    Send([.. group], command.Kind, command.Cell);
                break;
        }
    }

    /// <summary>Sends units of one kind to a place, each to its own spot in a block.</summary>
    private void Send(int[] units, OrderKind order, int target)
    {
        Mover kind = Kind[units[0]];
        int columns = Math.Max(1, Numbers.Sqrt(units.Length * 3 / 2)), rows = (units.Length + columns - 1) / columns;
        int gap = MoverData.Reach[(int)kind] * 2 / Map.CellSize;
        for (int n = 0; n < units.Length; n++)
        {
            int i = units[n], region = Map.Region(kind, CellOf(i));
            int side = Team[i] == 0 ? 1 : -1; // the two teams line up as mirror images
            int x = Math.Clamp(target % Map.Width + side * (n % columns * 2 - columns + 1) * gap / 2, 0, Map.Width - 1);
            int y = Math.Clamp(target / Map.Width + side * (n / columns * 2 - rows + 1) * gap / 2, 0, Map.Height - 1);
            int place = FreePlace(i, Team[i], kind, y * Map.Width + x, region);
            if (place < 0) continue;
            Reserve(i, kind, place, 60 * Tide.TicksPerSecond);
            Order[i] = order;
            _goal[i] = place;
            Request(i);
        }
    }

    private void Halt(int i)
    {
        Order[i] = OrderKind.None;
        _path[i].Clear();
        _next[i] = 0;
        _goal[i] = -1;
    }

    private void GoToSafety(int i, OrderKind order)
    {
        Release(i);
        Order[i] = order;
        _goal[i] = PathFinder.Safety;
        Request(i);
    }

    /// <summary>Heads for a place from which the attack target is in range.</summary>
    private void Follow(int i)
    {
        int place = FiringPlace(i, _target[i]);
        if (place < 0) { Halt(i); return; }
        _goal[i] = place;
        Request(i);
    }

    private int FiringPlace(int i, int enemy)
    {
        Mover kind = Kind[i];
        int region = Map.Region(kind, CellOf(i)), goal = CellOf(enemy), cx = goal % Map.Width, cy = goal / Map.Width;
        int reach = MoverData.Range[(int)kind] * 8 / 10 / Map.CellSize, best = -1;
        long nearest = long.MaxValue;
        for (int y = Math.Max(0, cy - reach); y <= Math.Min(Map.Height - 1, cy + reach); y += 2)
            for (int x = Math.Max(0, cx - reach); x <= Math.Min(Map.Width - 1, cx + reach); x += 2)
            {
                int cell = y * Map.Width + x;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach || Map.Region(kind, cell) != region) continue;
                if (Map.IsClosed(kind, cell, Tick) || !Map.CanPark(kind, cell) || Distance(i, cell) >= nearest) continue;
                nearest = Distance(i, cell);
                best = cell;
            }
        return best;
    }

    private void Reserve(int i, Mover kind, int cell, int ticks)
    {
        _spot[i] = cell;
        int reach = MoverData.Reach[(int)kind] * 7 / 5 / Map.CellSize, x = cell % Map.Width, y = cell / Map.Width;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach); nx++)
            {
                int place = ny * Map.Width + nx;
                if (_finder.ReservedUntil[place] > Tick + ticks) continue;
                _finder.ReservedUntil[place] = Tick + ticks;
                _reservedBy[place] = i;
            }
    }

    private void Release(int i)
    {
        if (_spot[i] < 0) return;
        int reach = MoverData.Reach[(int)Kind[i]] * 7 / 5 / Map.CellSize, x = _spot[i] % Map.Width, y = _spot[i] / Map.Width;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach); nx++)
                if (_reservedBy[ny * Map.Width + nx] == i) _finder.ReservedUntil[ny * Map.Width + nx] = 0;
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
                for (int x = Math.Max(0, cx - ring); x <= Math.Min(Map.Width - 1, cx + ring); x++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != ring) continue;
                    int place = team == 1 ? Map.Cells - 1 - (y * Map.Width + x) : y * Map.Width + x;
                    if (!Map.CanPark(kind, place) || Map.Region(kind, place) != region) continue;
                    if (fallback < 0) fallback = place;
                    if (_finder.ReservedUntil[place] <= Tick || _reservedBy[place] == unit) return place;
                }
        return fallback;
    }

    private void Request(int unit)
    {
        if (_queued[unit]) return;
        _queued[unit] = true;
        _requests.Enqueue(unit);
    }

    private void FindPaths()
    {
        while (CellsSearched < SearchBudget && _requests.TryDequeue(out int i))
        {
            _queued[i] = false;
            if (!Alive[i] || _goal[i] == -1) continue;
            FindPath(i);
            Searches++;
        }
    }

    private void FindPath(int i)
    {
        int start = CellOf(i), team = Team[i];
        Mover kind = Kind[i];
        List<PathFinder.Stop> path = _path[i];
        bool found = Find(_goal[i]);
        _next[i] = 0;
        if (_goal[i] == PathFinder.Safety)
        {
            if (found && path.Count > 0) Reserve(i, kind, path[^1].Cell, 60 * Tide.TicksPerSecond);
            return;
        }
        if (found && _cautious[i] && IsTrap(team, kind, _goal[i], Tick + _finder.Duration)) { found = false; path.Clear(); }
        if (found && _finder.WaitsInTheOpen && !Map.IsSafe(team, kind, start))
        {
            // Too long to wait out here: park on safe ground first and cross when the tide allows.
            _later[i] = _goal[i];
            _goal[i] = PathFinder.Safety;
            Find(PathFinder.Safety);
            return;
        }
        if (!found) Halt(i);

        bool Find(int goal)
        {
            bool result = _finder.Find(team, kind, MoverData.Speed[(int)kind], start, goal, Tick, path);
            CellsSearched += _finder.Opened;
            return result;
        }
    }
}
