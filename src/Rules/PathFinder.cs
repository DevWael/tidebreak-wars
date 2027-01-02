using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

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
    /// <summary>Goal: any place that the sea never takes, a slope too, with nobody right there. For those who find no free level place.</summary>
    public const int Refuge = -3, LastRefuge = -4; // the last one: closer still
    private const int Sub = 16;             // search time is in 1/16 ticks
    private const int Windows = 3;
    private readonly int _cycle = map.Clock.Cycle, _longest = 2 * map.Clock.Cycle - 1; // ticks

    // The eight neighbours, row by row, and the way to each in mm.
    private readonly int[] _offset = [-map.Width - 1, -map.Width, -map.Width + 1, -1, 1, map.Width - 1, map.Width, map.Width + 1];
    private static readonly int[] _leftRight = [2, 1, 0, 4, 3, 7, 6, 5]; // the same neighbours with left and right exchanged
    private static readonly int[] Length = [2828, 2000, 2828, 2000, 2000, 2828, 2000, 2828];

    // Four numbers for each cell and window: when it gets there, the state before (and the mark Waited), the search that has seen it, and the one
    // that is done with it. They lie together because a search asks for all of them at once. On a large map there are too many: see PathFinder.Far.cs.
    private readonly int[] _near = new int[map.Blocks == null ? map.Cells * Windows * Entry : 0];
    private const int Entry = 4, Time = 0, Parent = 1, Seen = 2, Over = 3;
    private long[] _heap = new long[4096];
    private int[]? _paces;                  // for Map.Paces, which fills it each time. On the stack it would keep the runtime from making these long methods quick
    private int _heapSize, _search;
    private bool _wades;                    // shallow water does not slow the unit down
    private bool _mirror;                   // who starts in the south looks at the map from the other side, so equal routes are chosen alike

    /// <summary>Ticks a cell must stay open after arrival: room for traffic jams.</summary>
    public int Margin { get; set; } = 400;

    /// <summary>For each side and cell, the tick until which a unit has reserved it as a place to stand.</summary>
    public int[][] ReservedUntil { get; init; } = [new int[map.Cells], new int[map.Cells]];

    /// <summary>For each side and cell who has reserved it, and for each unit the middle of what it has.</summary>
    public int[][] ReservedBy { get; set; } = [];
    public int[] Spots { get; set; } = [];

    private bool IsHaven(int team, Mover mover, int cell, int goal, int tick)
    {
        bool free = ReservedUntil[team][cell] <= tick;
        if (goal == Safety) return free && map.IsSafe(team, mover, cell);
        if (!map.NeverCloses(Map.Shore(mover), cell) || map.InEnemyBase(team, cell, 14)) return false;
        if (free) return true;
        int there = Spots[ReservedBy[team][cell]];
        if (there < 0) return true;
        int x = cell % map.Width - there % map.Width, y = cell / map.Width - there / map.Width;
        return x * x + y * y >= (goal == Refuge ? Elbow : Squeezed);
    }
    private const int Elbow = 10, Squeezed = 4; // square cells: hull beside hull, and as they stand when it is that or drown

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

    private static Mover MoverOf(Tread tread) => tread switch { Tread.Hover => Mover.Hover, Tread.Keel => Mover.Ship, Tread.Foot => Mover.Foot, _ => Mover.Land };

    /// <summary>Starts a search that Go carries on, so that a long one can be spread over several ticks.</summary>
    /// <param name="turned">Whether the player starts at a place that is turned half around (Map.IsTurned). Left out: whether it is side 1.</param>
    public void Begin(int team, Tread tread, int speed, int start, int goal, int tick, bool wades = false, bool? turned = null) => Begin(team, tread, speed, start, goal, tick, wades, turned, known: -1);

    private void Begin(int team, Tread tread, int speed, int start, int goal, int tick, bool wades, bool? turned, int known)
    {
        Mover mover = MoverOf(tread);
        _wades = wades;
        Opened = 0;
        Unsure = false;
        // Another ground, or a ship that sits aground: it goes nowhere before the water is back, so nobody has to measure the map for it.
        _hopeless = goal > Safety && (map.Region(mover, start) != map.Region(mover, goal) || mover == Mover.Ship && start != goal && map.IsClosed(mover, start, tick));
        if (_hopeless) return;
        _mirror = turned ?? team == 1;
        // A tank that is late or already caught crawls on through the water. A beached ship cannot move.
        bool crawl = mover == Mover.Land && (goal <= Safety || map.IsClosed(mover, start, tick));
        _task = (team, tread, mover, speed, start, goal, tick, goal <= Safety ? 0 : Margin, crawl);
        if (map.Blocks != null) { BeginFar(known); return; }
        _search++;
        _heapSize = 0;
        (_near[start * Entry + Time], _near[start * Entry + Parent], _near[start * Entry + Seen]) = (0, start, _search);
        Push(Guess(start, goal, speed), start);
    }

    /// <summary>Searches on. True: the way is in path. False: there is none. Null: it has looked at so many cells and is not done.</summary>
    /// <param name="cells">How many more cells it may look at.</param>
    public bool? Go(int cells, List<Stop> path)
    {
        if (_hopeless) { path.Clear(); return false; }
        bool? found = map.Blocks != null ? GoFar(cells, path) : GoNear(cells, path);
        if (found != null) StopMeasuring();
        if (found != null) _heapSize = 0; // it is over, and what is left in the tables means nothing: see SearchPart in src/Saves/LeftOut.cs
        return found;
    }

    private bool? GoNear(int cells, List<Stop> path)
    {
        (int team, Tread tread, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        ushort[]? mines = map.MineCost(team, mover);
        var shore = new Map.Shores(map, mover);
        var paces = new Map.Paces(map, tread, speed, _wades, _paces ??= new int[Map.Paces.Size]);
        int all = map.Cells, width = map.Width, goalX = goal <= Safety ? 0 : goal % width, goalY = goal <= Safety ? 0 : goal / width, begins = shore.Moment(tick);
        bool walls = map.HasWalls || map.HasCranes;
        int[] near = _near;
        while (_heapSize > 0)
        {
            if (cells-- <= 0) return null;
            int state = Pop();
            ref int here = ref near[state * Entry];
            if (Unsafe.Add(ref here, Over) == _search) continue;
            Unsafe.Add(ref here, Over) = _search;
            Opened++;
            int cell = CellOf(state, all), time = here, now = time / Sub, moment = shore.Moment(tick + now);
            if (goal <= Safety ? IsHaven(team, mover, cell, goal, tick) : cell == goal)
            {
                Duration = now;
                path.Clear();
                for (; state != start; state = near[state * Entry + Parent] & ~Waited) path.Add(new Stop(state % all, (near[state * Entry + Parent] & Waited) != 0 ? tick + near[state * Entry + Time] / Sub : 0));
                path.Reverse();
                WaitOnSafeGround(team, mover, speed, start, tick, path);
                return true;
            }
            bool caught = shore.IsClosed(cell, tick + now, moment);
            if (caught && mover == Mover.Ship) continue;
            int mustLeave = caught ? 0 : shore.UntilClosed(cell, tick + now, moment); // ticks the unit may still wait here
            int steps = map.StepsFrom(mover, cell), level = map.Clock.Level(tick + now), y = cell / width, x = cell - y * width;
            for (int n = 0; n < 8; n++)
            {
                int way = !_mirror ? n : map.Plan.Facing ? _leftRight[n] : 7 - n;
                if ((steps >> way & 1) == 0) continue;
                int next = cell + _offset[way];
                bool always = shore.NeverCloses(next);
                if (always && near[next * Entry + Over] == _search) continue;
                int arrive = time + paces.Step(next, IsAcross(way), tick + now, level);
                if (walls) { int wall = WallTime(team, mover, cell, next, arrive - time); if (wall < 0) continue; arrive += wall; }
                if (mines != null) arrive += mines[next] * Sub;
                int rest = goal <= Safety ? 0 : Way(x + _across[way] - goalX, y + _down[way] - goalY) * Sub / speed;
                if (always) { Reach(state, next, arrive, 0, rest); continue; }
                int at = tick + arrive / Sub, then = shore.Moment(at), opens = shore.UntilOpen(next, tick, begins);
                if (opens == 0) opens = _cycle;
                bool closed = shore.IsClosed(next, at, then);
                if ((!closed && shore.UntilClosed(next, at, then) >= margin) || (closed && crawl))
                    Reach(state, WindowOf(arrive, opens) * all + next, arrive, 0, rest);
                // Or stay here and enter when the neighbour next opens.
                int wait = shore.UntilOpen(next, at, then) + 1;
                if (mustLeave == int.MaxValue || mustLeave >= wait + margin)
                    Reach(state, WindowOf(arrive + wait * Sub, opens) * all + next, arrive + wait * Sub, Waited, rest);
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

    /// <summary>The stretch of time in which a cell is open that somebody comes into, when it opens for the first time after so many ticks.</summary>
    private int WindowOf(int arrive, int opens)
    {
        int ticks = arrive / Sub - opens, window = 0;
        for (; ticks >= 0; ticks -= _cycle) window++;
        return window;
    }

    private void Reach(int from, int state, int arrive, int waited, int rest)
    {
        if (arrive / Sub > _longest) return;
        ref int note = ref _near[state * Entry];
        if (Unsafe.Add(ref note, Over) == _search || Unsafe.Add(ref note, Seen) == _search && note <= arrive) return;
        note = arrive;
        Unsafe.Add(ref note, Parent) = from | waited;
        Unsafe.Add(ref note, Seen) = _search;
        Push(arrive + rest, state);
    }

    private static bool IsAcross(int way) => (0b10100101 >> way & 1) != 0;

    /// <summary>The cell of a state. A division takes longer than all else here, and nearly always it is the first window.</summary>
    private static int CellOf(int state, int cells)
    {
        while (state >= cells) state -= cells;
        return state;
    }

    /// <summary>Speed in mm per tick on a cell: by the kind of ground (data/game/ground.csv), and in water by its depth.</summary>
    /// <param name="wades">Shallow water does not slow it down. For a soldier: water freezes under his feet, so none does.</param>
    public static int SpeedOn(Map map, Tread tread, int speed, int cell, int tick, bool wades = false)
    {
        if (tread == Tread.Keel) return speed;
        if (map.IsFrozen(cell, tick)) return speed * map.SpeedAt(tread, cell) / 100;
        if (map.IsDeck(cell))
        {
            if (map.CraneAt(cell) >= 0) { if (tread is Tread.Tracks or Tread.Wheels) return World.LiftPace; }
            else if (tread != Tread.Hover || !map.HasHigh) return speed;
        }
        int depth = map.Clock.Level(tick) - map.Ground[cell];
        if (tread == Tread.Hover) return depth > 0 ? speed : speed * map.SpeedAt(tread, cell) / 100;
        if (depth <= 0 && map.KindAt(cell) is { Dries: > 0 } soft && map.Clock.SinceLeft(map.Ground[cell], tick) < soft.Dries) speed = speed * soft.Wet / 100;
        if (tread == Tread.Foot && depth > 0) return wades ? speed * 95 / 100 : depth <= Map.WadeDepth ? speed * Math.Min(70, map.SpeedAt(tread, cell)) / 100 : speed * 4 / 10; // it swims
        return depth <= 0 || wades && depth <= Map.WadeDepth ? speed * map.SpeedAt(tread, cell) / 100 : depth <= Map.WadeDepth ? speed * Math.Min(70, map.SpeedAt(tread, cell)) / 100 : speed / 4;
    }

    private int Guess(int cell, int goal, int speed)
    {
        if (goal <= Safety) return 0;
        int dx = Math.Abs(cell % map.Width - goal % map.Width), dy = Math.Abs(cell / map.Width - goal / map.Width);
        return (Math.Max(dx, dy) * 2000 + Math.Min(dx, dy) * 828) * Sub / speed;
    }

    private int Mirror(int state)
    {
        if (!_mirror) return state;
        int cell = CellOf(state, map.Cells);
        return state - cell + map.Opposite(cell);
    }

    // A binary heap of (cost, state). The state number breaks ties, so the order never varies.
    private void Push(int cost, int state, bool turned = true)
    {
        if (turned) state = Mirror(state);
        if (_heapSize == _heap.Length) Array.Resize(ref _heap, _heapSize * 2);
        ref long heap = ref MemoryMarshal.GetArrayDataReference(_heap);
        long item = (long)cost << 32 | (uint)state;
        int i = _heapSize++;
        while (i > 0)
        {
            int above = (i - 1) >> 1;
            long other = Unsafe.Add(ref heap, above);
            if (other <= item) break;
            Unsafe.Add(ref heap, i) = other;
            i = above;
        }
        Unsafe.Add(ref heap, i) = item;
    }

    // The gap goes down to the end along the smaller ones, and the last item comes up from there: it nearly always belongs near the end. The
    // heap is the same as when it is looked for from above, and the processor never has to guess which way the gap goes.
    private int Pop(bool turned = true)
    {
        ref long heap = ref MemoryMarshal.GetArrayDataReference(_heap);
        int state = (int)(heap & 0xFFFFFFFF), size = --_heapSize, i = 0;
        long last = Unsafe.Add(ref heap, size);
        while (i * 2 + 2 < size)
        {
            int child = i * 2 + 1;
            child += Unsafe.Add(ref heap, child + 1) < Unsafe.Add(ref heap, child) ? 1 : 0;
            Unsafe.Add(ref heap, i) = Unsafe.Add(ref heap, child);
            i = child;
        }
        if (i * 2 + 1 < size) { Unsafe.Add(ref heap, i) = Unsafe.Add(ref heap, i * 2 + 1); i = i * 2 + 1; }
        while (i > 0)
        {
            int above = (i - 1) >> 1;
            long other = Unsafe.Add(ref heap, above);
            if (other <= last) break;
            Unsafe.Add(ref heap, i) = other;
            i = above;
        }
        Unsafe.Add(ref heap, i) = last;
        return turned ? Mirror(state) : state;
    }
}
