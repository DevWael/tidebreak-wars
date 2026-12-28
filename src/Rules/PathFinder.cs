namespace TidebreakWars.Rules;

/// <summary>
/// Finds the route with the earliest arrival, with the tide as part of the search. A cell counts once for
/// each stretch of time it is open ("window"), because reaching a cell before a flood and after it are
/// different things: a unit may wait inside a window, but never through the time the cell is closed.
/// </summary>
public sealed partial class PathFinder(Map map)
{
    /// <summary>A cell of a route. The unit must not enter it before the given tick (0: go when ready).</summary>
    public readonly record struct Stop(int Cell, int NotBefore);

    public const int Safety = -2;           // goal: the nearest free place that is safe all cycle
    private const int Sub = 16;             // search time is in 1/16 ticks
    private const int Windows = 3;
    private readonly int _cycle = map.Clock.Cycle, _longest = 2 * map.Clock.Cycle - 1; // ticks

    // The eight neighbours, row by row, and the way to each in mm.
    private readonly int[] _offset = [-map.Width - 1, -map.Width, -map.Width + 1, -1, 1, map.Width - 1, map.Width, map.Width + 1];
    private static readonly int[] _leftRight = [2, 1, 0, 4, 3, 7, 6, 5]; // the same neighbours with left and right exchanged
    private static readonly int[] Length = [2828, 2000, 2828, 2000, 2000, 2828, 2000, 2828];

    // One entry for each cell and window. On a large map there are too many of them: see PathFinder.Far.cs.
    private readonly int[] _time = new int[map.Blocks == null ? map.Cells * Windows : 0];
    private readonly int[] _parent = new int[map.Blocks == null ? map.Cells * Windows : 0];
    private readonly int[] _seen = new int[map.Blocks == null ? map.Cells * Windows : 0];
    private readonly int[] _done = new int[map.Blocks == null ? map.Cells * Windows : 0];
    private readonly bool[] _waited = new bool[map.Blocks == null ? map.Cells * Windows : 0];
    private long[] _heap = new long[4096];
    private int _heapSize, _search;
    private bool _wades;                    // shallow water does not slow the unit down
    private bool _mirror;                   // who starts in the south looks at the map from the other side, so equal routes are chosen alike

    /// <summary>Ticks a cell must stay open after arrival: room for traffic jams.</summary>
    public int Margin { get; set; } = 400;

    /// <summary>For each side and cell, the tick until which a unit has reserved it as a place to stand.</summary>
    public int[][] ReservedUntil { get; init; } = [new int[map.Cells], new int[map.Cells]];

    /// <summary>Cells opened by the last search. The world uses it as a time budget that every computer agrees on.</summary>
    public int Opened { get; private set; }

    /// <summary>Ticks the last route takes, waiting included.</summary>
    public int Duration { get; private set; }

    /// <summary>True when the route has a long wait with no safe place to spend it.</summary>
    public bool WaitsInTheOpen { get; private set; }

    public bool Find(int team, Tread tread, int speed, int start, int goal, int tick, List<Stop> path, bool wades = false, bool? turned = null)
    {
        Begin(team, tread, speed, start, goal, tick, wades, turned);
        return Go(int.MaxValue, path) == true;
    }

    // What the search that is under way looks for.
    private (int Team, Tread Tread, Mover Mover, int Speed, int Start, int Goal, int Tick, int Margin, bool Crawl) _task;
    private bool _hopeless;

    /// <summary>Starts a search that Go carries on, so that a long one can be spread over several ticks.</summary>
    /// <param name="turned">Whether the player starts at a place that is turned half around (Map.IsTurned). Left out: whether it is side 1.</param>
    public void Begin(int team, Tread tread, int speed, int start, int goal, int tick, bool wades = false, bool? turned = null) => Begin(team, tread, speed, start, goal, tick, wades, turned, known: -1);

    private void Begin(int team, Tread tread, int speed, int start, int goal, int tick, bool wades, bool? turned, int known)
    {
        Mover mover = tread switch { Tread.Hover => Mover.Hover, Tread.Keel => Mover.Ship, Tread.Foot => Mover.Foot, _ => Mover.Land };
        _wades = wades;
        Opened = 0;
        Unsure = false;
        _hopeless = goal != Safety && map.Region(mover, start) != map.Region(mover, goal);
        if (_hopeless) return;
        _mirror = turned ?? team == 1;
        // A tank that is late or already caught crawls on through the water. A beached ship cannot move.
        bool crawl = mover == Mover.Land && (goal == Safety || map.IsClosed(mover, start, tick));
        _task = (team, tread, mover, speed, start, goal, tick, goal == Safety ? 0 : Margin, crawl);
        if (map.Blocks != null) { BeginFar(known); return; }
        _search++;
        _heapSize = 0;
        _time[start] = 0;
        _parent[start] = start;
        _seen[start] = _search;
        Push(Guess(start, goal, speed), start);
    }

    /// <summary>Searches on. True: the way is in path. False: there is none. Null: it has looked at so many cells and is not done.</summary>
    /// <param name="cells">How many more cells it may look at.</param>
    public bool? Go(int cells, List<Stop> path)
    {
        if (_hopeless) { path.Clear(); return false; }
        bool? found = map.Blocks != null ? GoFar(cells, path) : GoNear(cells, path);
        if (found != null) _heapSize = 0; // it is over, and what is left in the tables means nothing: see SearchPart in src/Saves/LeftOut.cs
        return found;
    }

    private bool? GoNear(int cells, List<Stop> path)
    {
        (int team, Tread tread, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        ushort[]? mines = map.MineCost(team, mover);
        while (_heapSize > 0)
        {
            if (cells-- <= 0) return null;
            int state = Pop();
            if (_done[state] == _search) continue;
            _done[state] = _search;
            Opened++;
            int cell = state % map.Cells, now = _time[state] / Sub;
            if (goal == Safety ? map.IsSafe(team, mover, cell) && ReservedUntil[team][cell] <= tick : cell == goal)
            {
                Duration = now;
                path.Clear();
                for (; state != start; state = _parent[state]) path.Add(new Stop(state % map.Cells, _waited[state] ? tick + _time[state] / Sub : 0));
                path.Reverse();
                WaitOnSafeGround(team, mover, speed, start, tick, path);
                return true;
            }
            bool caught = map.IsClosed(mover, cell, tick + now);
            if (caught && mover == Mover.Ship) continue;
            int mustLeave = caught ? 0 : map.UntilClosed(mover, cell, tick + now); // ticks the unit may still wait here
            int steps = map.StepsFrom(mover, cell);
            for (int n = 0; n < 8; n++)
            {
                int way = !_mirror ? n : map.Plan.Facing ? _leftRight[n] : 7 - n;
                if ((steps >> way & 1) == 0) continue;
                int next = cell + _offset[way], length = Length[way];
                bool always = map.NeverCloses(mover, next);
                if (always && _done[next] == _search) continue;
                int arrive = _time[state] + length * Sub / SpeedOn(map, tread, speed, next, tick + now, _wades);
                if (map.HasWalls) { int wall = WallTime(team, mover, cell, next, arrive - _time[state]); if (wall < 0) continue; arrive += wall; }
                if (mines != null) arrive += mines[next] * Sub;
                if (always) { Reach(mover, state, next, arrive, false, goal, speed, tick); continue; }
                int at = tick + arrive / Sub;
                bool closed = map.IsClosed(mover, next, at);
                if ((!closed && map.UntilClosed(mover, next, at) >= margin) || (closed && crawl))
                    Reach(mover, state, next, arrive, false, goal, speed, tick);
                // Or stay here and enter when the neighbour next opens.
                int wait = map.UntilOpen(mover, next, at) + 1;
                if (mustLeave == int.MaxValue || mustLeave >= wait + margin)
                    Reach(mover, state, next, arrive + wait * Sub, true, goal, speed, tick);
            }
        }
        path.Clear();
        return false;
    }

    /// <summary>
    /// The search waits right at the water's edge. Units wait further back, on level safe ground,
    /// so a queue never blocks a ramp or gets pushed into the sea.
    /// </summary>
    private void WaitOnSafeGround(int team, Mover mover, int speed, int start, int tick, List<Stop> path)
    {
        WaitsInTheOpen = false;
        for (int gate = path.Count - 1; gate >= 0; gate--)
        {
            if (path[gate].NotBefore == 0) continue;
            int leave = gate, travel = 0;
            while (leave > 0 && !map.IsSafe(team, mover, path[leave - 1].Cell) && map.NeverCloses(mover, path[leave - 1].Cell) && path[leave - 1].NotBefore == 0)
            {
                leave--;
                travel += 2400 / (speed * 9 / 10);
            }
            if (!map.IsSafe(team, mover, leave > 0 ? path[leave - 1].Cell : start))
            {
                WaitsInTheOpen |= path[gate].NotBefore - tick > 30 * Tide.TicksPerSecond;
                continue;
            }
            if (leave == gate) continue;
            path[leave] = path[leave] with { NotBefore = path[gate].NotBefore - travel };
            path[gate] = path[gate] with { NotBefore = 0 };
        }
    }

    private void Reach(Mover mover, int from, int cell, int arrive, bool waited, int goal, int speed, int tick)
    {
        int ticks = arrive / Sub;
        if (ticks > _longest) return;
        int window = 0;
        if (!map.NeverCloses(mover, cell))
        {
            int opens = map.UntilOpen(mover, cell, tick);
            if (opens == 0) opens = _cycle;
            if (ticks >= opens) window = 1 + (ticks - opens) / _cycle;
        }
        int state = window * map.Cells + cell;
        if (_done[state] == _search || (_seen[state] == _search && _time[state] <= arrive)) return;
        _seen[state] = _search;
        _time[state] = arrive;
        _parent[state] = from;
        _waited[state] = waited;
        Push(arrive + Guess(cell, goal, speed), state);
    }

    /// <summary>Speed in mm per tick on a cell: by the kind of ground (data/game/ground.csv), and in water by its depth.</summary>
    /// <param name="wades">Shallow water does not slow it down. For a soldier: water freezes under his feet, so none does.</param>
    public static int SpeedOn(Map map, Tread tread, int speed, int cell, int tick, bool wades = false)
    {
        if (tread == Tread.Keel) return speed;
        if (map.IsFrozen(cell, tick)) return speed * map.SpeedAt(tread, cell) / 100;
        if (map.IsDeck(cell)) return speed;
        int depth = map.Clock.Level(tick) - map.Ground[cell];
        if (tread == Tread.Hover) return depth > 0 ? speed : speed * map.SpeedAt(tread, cell) / 100;
        if (depth <= 0 && map.KindAt(cell) is { Dries: > 0 } soft && map.Clock.SinceLeft(map.Ground[cell], tick) < soft.Dries) speed = speed * soft.Wet / 100;
        if (tread == Tread.Foot && depth > 0) return wades ? speed * 95 / 100 : depth <= Map.WadeDepth ? speed * Math.Min(70, map.SpeedAt(tread, cell)) / 100 : speed * 4 / 10; // it swims
        return depth <= 0 || wades && depth <= Map.WadeDepth ? speed * map.SpeedAt(tread, cell) / 100 : depth <= Map.WadeDepth ? speed * Math.Min(70, map.SpeedAt(tread, cell)) / 100 : speed / 4;
    }

    private int Guess(int cell, int goal, int speed)
    {
        if (goal == Safety) return 0;
        int dx = Math.Abs(cell % map.Width - goal % map.Width), dy = Math.Abs(cell / map.Width - goal / map.Width);
        return (Math.Max(dx, dy) * 2000 + Math.Min(dx, dy) * 828) * Sub / speed;
    }

    private int Mirror(int state) => _mirror ? state / map.Cells * map.Cells + map.Opposite(state % map.Cells) : state;

    // A binary heap of (cost, state). The state number breaks ties, so the order never varies.
    private void Push(int cost, int state, bool turned = true)
    {
        if (turned) state = Mirror(state);
        if (_heapSize == _heap.Length) Array.Resize(ref _heap, _heapSize * 2);
        long item = (long)cost << 32 | (uint)state;
        int i = _heapSize++;
        while (i > 0 && _heap[(i - 1) / 2] > item) { _heap[i] = _heap[(i - 1) / 2]; i = (i - 1) / 2; }
        _heap[i] = item;
    }

    private int Pop(bool turned = true)
    {
        int state = (int)(_heap[0] & 0xFFFFFFFF);
        long last = _heap[--_heapSize];
        int i = 0;
        while (true)
        {
            int child = i * 2 + 1;
            if (child >= _heapSize) break;
            if (child + 1 < _heapSize && _heap[child + 1] < _heap[child]) child++;
            if (_heap[child] >= last) break;
            _heap[i] = _heap[child];
            i = child;
        }
        _heap[i] = last;
        return turned ? Mirror(state) : state;
    }
}
