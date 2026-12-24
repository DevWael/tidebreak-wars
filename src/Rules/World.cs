namespace TidebreakWars.Rules;

/// <summary>One match: units, orders and movement. Same seed and same tick count always give the same result.</summary>
public sealed class World
{
    public const int SquadSize = 10;
    private const int SearchBudget = 15_000;    // map cells searched per tick, over all units
    private const int BucketSize = 12_000;      // mm
    private const int BucketsX = Map.Width * Map.CellSize / BucketSize + 1;
    private const int BucketsY = Map.Height * Map.CellSize / BucketSize + 1;
    private static int[] Speed => MoverData.Speed;
    private static int[] Radius => MoverData.Radius;

    public readonly Map Map = new();
    public readonly int Count;
    public readonly int[] X, Y;
    public readonly Mover[] Kind;
    public readonly byte[] Team;
    public int Tick { get; private set; }

    // What the speed test measures.
    public int Searches { get; private set; }
    public int CellsSearched { get; private set; }
    public int Waiting => _requests.Count;
    public long UnitTicks { get; private set; }
    public long CaughtByWater { get; private set; } // unit ticks spent on a closed cell
    public long Stuck { get; private set; }         // unit ticks spent wanting to move without getting anywhere
    public int OrdersGiven { get; private set; }
    public int OrdersDone { get; private set; }

    private readonly PathFinder _finder;
    private readonly List<PathFinder.Stop>[] _path;
    private readonly int[] _next, _goal, _later, _pushX, _pushY, _checkX, _checkY, _idle;
    private readonly bool[] _queued, _hasOrder;
    private readonly Queue<int> _requests = new();
    private readonly int[] _bucketHead = new int[BucketsX * BucketsY], _bucketNext;
    private readonly int[] _squadTimer;
    private Random64 _random;

    public World(int units, ulong seed)
    {
        Count = units / SquadSize * SquadSize;
        _finder = new PathFinder(Map);
        _random = new Random64(seed);
        X = new int[Count]; Y = new int[Count]; Kind = new Mover[Count]; Team = new byte[Count];
        _path = new List<PathFinder.Stop>[Count];
        _next = new int[Count]; _goal = new int[Count]; _later = new int[Count]; _pushX = new int[Count]; _pushY = new int[Count];
        _checkX = new int[Count]; _checkY = new int[Count]; _idle = new int[Count];
        _queued = new bool[Count]; _hasOrder = new bool[Count]; _bucketNext = new int[Count];
        _squadTimer = new int[Count / SquadSize];
        var taken = new HashSet<int>();
        for (int i = 0; i < Count; i++)
        {
            int squad = i / SquadSize;
            Team[i] = (byte)(squad % 2);
            Kind[i] = (squad / 2 % 5) switch { 3 => Mover.Hover, 4 => Mover.Ship, _ => Mover.Tank };
            _path[i] = [];
            _goal[i] = _later[i] = -1;
            int cell = StartCell(i, taken);
            X[i] = _checkX[i] = Map.CentreX(cell);
            Y[i] = _checkY[i] = Map.CentreY(cell);
        }
        for (int s = 0; s < _squadTimer.Length; s++) _squadTimer[s] = 1 + _random.Next(200);
    }

    public void Step()
    {
        Searches = CellsSearched = 0;
        GiveOrders();
        FillBuckets();
        for (int i = 0; i < Count; i++) if ((Tick + i) % 40 == 0) Think(i);
        FindPaths();
        Move();
        Tick++;
    }

    /// <summary>A fingerprint of the whole match state. Two computers in step always show the same one.</summary>
    public ulong Fingerprint()
    {
        ulong hash = 14695981039346656037UL;
        void Add(ulong value) { hash = (hash ^ value) * 1099511628211UL; hash ^= hash >> 29; }
        Add((ulong)Tick);
        Add(_random.State);
        for (int i = 0; i < Count; i++) { Add((uint)X[i]); Add((uint)Y[i]); Add((uint)_goal[i]); Add((uint)_next[i]); }
        return hash;
    }

    private int StartCell(int unit, HashSet<int> taken)
    {
        bool ship = Kind[unit] == Mover.Ship;
        int cx = ship ? 172 : 50, cy = ship ? 44 : 45, range = ship ? 34 : 37;
        while (true)
        {
            int x = cx - range + _random.Next(range * 2), y = cy - range + _random.Next(range * 2);
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > range * range) continue;
            if (Team[unit] == 1) { x = Map.Width - 1 - x; y = Map.Height - 1 - y; }
            int gap = ship ? 6 : 3;
            if (taken.Add(y / gap * Map.Width + x / gap + (ship ? Map.Cells : 0))) return y * Map.Width + x;
        }
    }

    /// <summary>Stands in for players: every squad gets a new place to go every 40 to 90 seconds.</summary>
    private void GiveOrders()
    {
        for (int squad = 0; squad < _squadTimer.Length; squad++)
        {
            if (--_squadTimer[squad] > 0) continue;
            _squadTimer[squad] = 800 + _random.Next(1000);
            int first = squad * SquadSize;
            Mover kind = Kind[first];
            int region = Map.Region(kind, Map.CellAt(X[first], Y[first]));
            int target = -1;
            for (int tries = 0; tries < 50 && target < 0; tries++)
            {
                int cell = _random.Next(Map.Cells);
                if (Map.Region(kind, cell) != region || !Map.CanPark(kind, cell)) continue;
                // A sensible player does not send units to ground that floods before they can use it and leave.
                int trip = Numbers.Sqrt(Distance(first, cell)) * 3 / 2 / Speed[(int)kind];
                int needed = trip + Map.RetreatTime(kind, cell) * 2 + 40 * Tide.TicksPerSecond;
                if (Map.NeverCloses(kind, cell) || !Map.IsClosed(kind, cell, Tick) && Map.UntilClosed(kind, cell, Tick) > needed) target = cell;
            }
            if (target < 0) continue;
            int spacing = (Radius[(int)kind] * 2 + 1500) / Map.CellSize + 1;
            for (int i = 0; i < SquadSize; i++)
            {
                int x = target % Map.Width + (i % 4 - 1) * spacing, y = target / Map.Width + (i / 4 - 1) * spacing;
                int cell = Math.Clamp(y, 0, Map.Height - 1) * Map.Width + Math.Clamp(x, 0, Map.Width - 1);
                if (Map.Region(kind, cell) != region || !Map.CanPark(kind, cell)) cell = target;
                int unit = first + i;
                cell = FreePlace(kind, cell, region);
                Reserve(unit, cell, 60 * Tide.TicksPerSecond);
                _goal[unit] = cell;
                _later[unit] = -1;
                _hasOrder[unit] = true;
                _idle[unit] = 0;
                OrdersGiven++;
                Request(unit);
            }
        }
    }

    /// <summary>The nearest place to a cell that nobody has reserved, so squads do not fight over a spot.</summary>
    private int FreePlace(Mover kind, int cell, int region)
    {
        int cx = cell % Map.Width, cy = cell / Map.Width;
        for (int ring = 0; ring <= 24; ring++)
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = Math.Max(0, cx - ring); x <= Math.Min(Map.Width - 1, cx + ring); x++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != ring) continue;
                    int place = y * Map.Width + x;
                    if (_finder.ReservedUntil[place] <= Tick && Map.CanPark(kind, place) && Map.Region(kind, place) == region &&
                        (Map.NeverCloses(kind, place) || Map.UntilClosed(kind, place, Tick) >= Map.UntilClosed(kind, cell, Tick) - 200)) return place;
                }
        return cell;
    }

    private void Request(int unit)
    {
        if (_queued[unit]) return;
        _queued[unit] = true;
        _requests.Enqueue(unit);
    }

    /// <summary>Every two seconds a unit checks that its route still works, that it is moving and that it is safe.</summary>
    private void Think(int i)
    {
        int cell = Map.CellAt(X[i], Y[i]);
        bool travelling = _next[i] < _path[i].Count;
        if (!travelling)
        {
            Reserve(i, cell, 60);
            if (_later[i] >= 0 && Map.IsSafe(Kind[i], cell))
            {
                _goal[i] = _later[i];
                _later[i] = -1;
                Request(i);
                return;
            }
            // Leave in time for the distance to safe ground, with room for traffic.
            if (!Map.CanPark(Kind[i], cell) || !Map.NeverCloses(Kind[i], cell) && (Map.IsClosed(Kind[i], cell, Tick) ||
                IsTrap(Kind[i], cell, Tick)))
            {
                _goal[i] = PathFinder.Safety;
                _hasOrder[i] = false;
                Request(i);
            }
            return;
        }
        long dx = X[i] - _checkX[i], dy = Y[i] - _checkY[i];
        bool still = dx * dx + dy * dy < 1000L * 1000;
        _checkX[i] = X[i];
        _checkY[i] = Y[i];
        if (still && !WaitingForTide(i))
        {
            _idle[i]++;
            if (_idle[i] >= 2) Request(i);
            // Close enough and blocked by friends: call it done.
            if (_idle[i] >= 3 && Near(i, _path[i][^1].Cell, 16_000) &&
                (_goal[i] != PathFinder.Safety || Map.IsSafe(Kind[i], cell))) Arrive(i);
            return;
        }
        _idle[i] = 0;
        if (!RouteStillWorks(i)) Request(i);
    }

    private void Reserve(int i, int cell, int ticks)
    {
        int reach = Radius[(int)Kind[i]] * 2 / Map.CellSize, x = cell % Map.Width, y = cell / Map.Width;
        for (int ny = Math.Max(0, y - reach); ny <= Math.Min(Map.Height - 1, y + reach); ny++)
            for (int nx = Math.Max(0, x - reach); nx <= Math.Min(Map.Width - 1, x + reach); nx++)
                _finder.ReservedUntil[ny * Map.Width + nx] = Math.Max(_finder.ReservedUntil[ny * Map.Width + nx], Tick + ticks);
    }

    private bool WaitingForTide(int i) => _next[i] < _path[i].Count &&
        (_path[i][_next[i]].NotBefore > Tick || Map.IsClosed(Kind[i], _path[i][_next[i]].Cell, Tick));

    private bool RouteStillWorks(int i)
    {
        // Look up to 200 cells ahead with the time the unit will really need.
        List<PathFinder.Stop> path = _path[i];
        int speed = Speed[(int)Kind[i]], last = Math.Min(path.Count, _next[i] + 200);
        long time = (long)Tick << 4;
        int previous = Map.CellAt(X[i], Y[i]);
        for (int n = _next[i]; n < last; n++)
        {
            int cell = path[n].Cell, at = (int)(time >> 4);
            time += 2400L * 16 / PathFinder.SpeedOn(Map, Kind[i], speed, cell, at);
            time = Math.Max(time, (long)path[n].NotBefore << 4);
            at = (int)(time >> 4);
            if (Map.IsClosed(Kind[i], cell, at))
            {
                int wait = Map.UntilOpen(Kind[i], cell, at);
                if (Map.IsClosed(Kind[i], previous, at) || Map.UntilClosed(Kind[i], previous, at) < wait) return false;
                time += (long)wait << 4;
            }
            else if (_goal[i] != PathFinder.Safety && Map.UntilClosed(Kind[i], cell, at) < 200) return false; // too little time left
            previous = cell;
        }
        return true;
    }

    private void FindPaths()
    {
        while (CellsSearched < SearchBudget && _requests.TryDequeue(out int i))
        {
            _queued[i] = false;
            int start = Map.CellAt(X[i], Y[i]);
            bool found = _finder.Find(Kind[i], Speed[(int)Kind[i]], start, _goal[i], Tick, _path[i]);
            if (found && _goal[i] != PathFinder.Safety && _finder.WaitsInTheOpen && !Map.IsSafe(Kind[i], start))
            {
                // Too long to wait out here: park on safe ground first and cross when the tide allows.
                _later[i] = _goal[i];
                _goal[i] = PathFinder.Safety;
                CellsSearched += _finder.Opened;
                found = _finder.Find(Kind[i], Speed[(int)Kind[i]], start, PathFinder.Safety, Tick, _path[i]);
            }
            if (found && _goal[i] != PathFinder.Safety && IsTrap(Kind[i], _goal[i], Tick + _finder.Duration)) { found = false; _path[i].Clear(); }
            _next[i] = 0;
            Searches++;
            CellsSearched += _finder.Opened;
            if (found && _goal[i] == PathFinder.Safety && _path[i].Count > 0) Reserve(i, _path[i][^1].Cell, 60 * Tide.TicksPerSecond);
            if (!found && _goal[i] != PathFinder.Safety) { _goal[i] = PathFinder.Safety; _hasOrder[i] = false; }
        }
    }

    /// <summary>True when a unit arriving at this tick could not leave again before the water does. The game will warn the player.</summary>
    private bool IsTrap(Mover kind, int cell, int arrival) =>
        !Map.NeverCloses(kind, cell) && Map.UntilClosed(kind, cell, arrival) < Map.RetreatTime(kind, cell) * 2 + 30 * Tide.TicksPerSecond;

    private bool Near(int i, int cell, long distance) => Distance(i, cell) < distance * distance;

    private void Arrive(int i)
    {
        _next[i] = _path[i].Count;
        if (_hasOrder[i]) OrdersDone++;
        _hasOrder[i] = false;
        _idle[i] = 0;
    }

    private void FillBuckets()
    {
        Array.Fill(_bucketHead, -1);
        for (int i = Count - 1; i >= 0; i--)
        {
            int bucket = Y[i] / BucketSize * BucketsX + X[i] / BucketSize;
            _bucketNext[i] = _bucketHead[bucket];
            _bucketHead[bucket] = i;
        }
    }

    private void Move()
    {
        // First every unit works out how its neighbours push it, using the positions from the start of the tick.
        for (int i = 0; i < Count; i++) Push(i);
        for (int i = 0; i < Count; i++)
        {
            UnitTicks++;
            Mover kind = Kind[i];
            int cell = Map.CellAt(X[i], Y[i]), moveX = 0, moveY = 0;
            if (Map.IsClosed(kind, cell, Tick)) CaughtByWater++;
            List<PathFinder.Stop> path = _path[i];
            SkipPassedCells(i, path);
            if (_next[i] < path.Count)
            {
                int target = path[_next[i]].Cell;
                if (_next[i] == path.Count - 1 && Near(i, target, 1500)) Arrive(i);
                else if (path[_next[i]].NotBefore > Tick && !Map.IsSafe(kind, cell) && _next[i] > 0)
                {
                    // Pushed off the waiting place: go back to it.
                    int hold = path[_next[i] - 1].Cell, distance = Math.Max(1, Numbers.Sqrt(Distance(i, hold)));
                    int step = Math.Min(distance, Speed[(int)kind] / 2);
                    moveX = (int)((long)(Map.CentreX(hold) - X[i]) * step / distance);
                    moveY = (int)((long)(Map.CentreY(hold) - Y[i]) * step / distance);
                }
                else if (path[_next[i]].NotBefore <= Tick && (!Map.IsClosed(kind, target, Tick) || (kind == Mover.Tank && (_goal[i] == PathFinder.Safety || Map.IsClosed(kind, cell, Tick)))))
                {
                    int dx = Map.CentreX(target) - X[i], dy = Map.CentreY(target) - Y[i];
                    int distance = Math.Max(1, Numbers.Sqrt((long)dx * dx + (long)dy * dy));
                    int step = Math.Min(distance, PathFinder.SpeedOn(Map, kind, Speed[(int)kind], cell, Tick));
                    moveX = (int)((long)dx * step / distance);
                    moveY = (int)((long)dy * step / distance);
                    if (_idle[i] > 0) Stuck++;
                }
            }
            moveX += _pushX[i];
            moveY += _pushY[i];
            if (moveX == 0 && moveY == 0) continue;
            if (!TryMove(i, cell, moveX, moveY) && !TryMove(i, cell, moveX, 0)) TryMove(i, cell, 0, moveY);
        }
    }

    /// <summary>Moves on along the route when a later cell is already nearer, for example after being pushed aside.</summary>
    private void SkipPassedCells(int i, List<PathFinder.Stop> path)
    {
        if (_next[i] >= path.Count - 1) return;
        if (path[_next[i]].NotBefore > Tick) return;
        long best = Distance(i, path[_next[i]].Cell);
        int from = _next[i];
        if (best < 1500L * 1500) _next[i] = from + 1;
        for (int n = from + 1; n <= Math.Min(from + 5, path.Count - 1); n++)
        {
            if (path[n].NotBefore > Tick) break; // never skip a wait
            long distance = Distance(i, path[n].Cell);
            if (distance > best) continue;
            best = distance;
            _next[i] = n;
        }
    }

    private long Distance(int i, int cell)
    {
        long dx = Map.CentreX(cell) - X[i], dy = Map.CentreY(cell) - Y[i];
        return dx * dx + dy * dy;
    }

    private void Push(int i)
    {
        int x = X[i], y = Y[i], radius = Radius[(int)Kind[i]], bx = x / BucketSize, by = y / BucketSize;
        long pushX = 0, pushY = 0;
        bool moving = _next[i] < _path[i].Count;
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                {
                    if (other == i) continue;
                    int dx = x - X[other], dy = y - Y[other], reach = radius + Radius[(int)Kind[other]];
                    long square = (long)dx * dx + (long)dy * dy;
                    if (square >= (long)reach * reach) continue;
                    if (square == 0) { dx = i < other ? -1 : 1; dy = 0; square = 1; }
                    int distance = Math.Max(1, Numbers.Sqrt(square)), overlap = (reach - distance) / 4;
                    // Parked units step aside for moving ones.
                    bool otherMoving = _next[other] < _path[other].Count;
                    if (moving != otherMoving) overlap = moving ? overlap / 2 : overlap * 2;
                    pushX += (long)dx * overlap / distance;
                    pushY += (long)dy * overlap / distance;
                    // Step to the right of a unit coming the other way, so two columns can pass.
                    pushX -= (long)dy * overlap / distance / 2;
                    pushY += (long)dx * overlap / distance / 2;
                }
        int limit = Speed[(int)Kind[i]];
        _pushX[i] = (int)Math.Clamp(pushX, -limit, limit);
        _pushY[i] = (int)Math.Clamp(pushY, -limit, limit);
    }

    /// <summary>Tanks on their way to safety may drive through water; it is that or drown.</summary>
    private bool MayWade(int i) => Kind[i] == Mover.Tank && _goal[i] == PathFinder.Safety && _next[i] < _path[i].Count;

    private bool TryMove(int i, int from, int dx, int dy)
    {
        if (dx == 0 && dy == 0) return false;
        int x = Math.Clamp(X[i] + dx, 0, Map.Width * Map.CellSize - 1), y = Math.Clamp(Y[i] + dy, 0, Map.Height * Map.CellSize - 1);
        int to = Map.CellAt(x, y);
        if (to != from)
        {
            Mover kind = Kind[i];
            if (!Map.CanStep(kind, from, to)) return false;
            // A unit never steps from safe ground onto a closed cell.
            if (Map.IsClosed(kind, to, Tick) && !Map.IsClosed(kind, from, Tick) && !MayWade(i)) return false;
        }
        X[i] = x;
        Y[i] = y;
        return true;
    }
}
