namespace TidebreakWars.Rules;

// The search on large maps. A way of two kilometres would open some hundred thousand cells. So it is looked for twice: first
// over the blocks of the map, with the tide, which takes a thousandth of the work. Then cell by cell with all the rules of
// the search above, but only in the blocks along that way, and with a good idea of how long the rest will take.
public sealed partial class PathFinder
{
    private struct Node { public int Time, Parent; }  // Parent: a state, and the two marks below
    private const int Waited = 1 << 30, Done = 1 << 29, State = Done - 1;

    /// <summary>Notes for those states that a search has touched, on pages of 64. So the memory goes with the length of the ways and not with the map.</summary>
    private sealed class Notes(int states)
    {
        private const int Page = 64, Kept = 1 << 18;
        private readonly int[] _page = new int[(states + Page - 1) / Page];
        private readonly List<int> _used = [];
        private Node[] _nodes = new Node[Page * 64];

        public void Clear()
        {
            foreach (int page in _used) _page[page] = 0;
            _used.Clear();
            if (_nodes.Length > Kept) _nodes = new Node[Page * 64]; // one search that went everywhere is no reason to keep so much
        }

        /// <summary>The note of a state. It is only good until the next one is asked for.</summary>
        public ref Node this[int state]
        {
            get
            {
                int page = _page[state / Page];
                if (page == 0) page = Open(state / Page);
                return ref _nodes[(page - 1) * Page + state % Page];
            }
        }

        private int Open(int page)
        {
            _used.Add(page);
            int at = (_used.Count - 1) * Page;
            if (at == _nodes.Length) Array.Resize(ref _nodes, at * 2);
            Array.Fill(_nodes, new Node { Time = int.MaxValue }, at, Page);
            return _page[page] = _used.Count;
        }
    }

    private readonly Notes _notes = new(map.Blocks == null ? 0 : map.Cells * Windows);
    private readonly Dictionary<int, int> _entry = []; // only asked, never gone through: the cell in which the rough search came into a part

    // The way over the blocks. Leg n goes from Point[n] to Point[n + 1].
    private readonly List<int> _point = [], _part = [], _at = [], _opens = [];
    private readonly List<Blocks.Link> _over = [];
    private long[] _slow = [];                      // 1/16 ticks for each mm, times 2^20
    private int[] _pointX = [], _pointY = [], _after = [], _gate = [];
    private readonly ushort[] _leg = new ushort[map.Blocks == null ? 0 : map.Blocks.Count * Blocks.Most]; // for each part: its leg plus one, 0 beside the way
    private readonly List<int> _strip = [];         // the blocks beside the way
    private Blocks.Block[] _blocks = [];
    private int _limit, _round, _best;              // _best: when it arrives on a way that it has already
    private readonly List<Stop> _bestPath = [];

    /// <summary>For measuring: what the search over the blocks expects, in ticks, and how often it did not lead to a way.</summary>
    internal int Expected { get; private set; }
    internal int Lost { get; private set; }
    internal int Again { get; private set; }
    /// <summary>For tests: looks everywhere, as on a small map.</summary>
    internal bool Everywhere { get; init; }

    private const int Rough = 4;                    // so many parts are as much work as this many cells... 
    internal static int Hope = int.Parse(Environment.GetEnvironmentVariable("HOPE") ?? "4"), Zeal = int.Parse(Environment.GetEnvironmentVariable("ZEAL") ?? "6"), Ahead = int.Parse(Environment.GetEnvironmentVariable("AHEAD") ?? "2"), Beside = int.Parse(Environment.GetEnvironmentVariable("BESIDE") ?? "1"); internal long Looked;
    private const int Trapped = 60_000;             // cells it looks at when the blocks show no way, or to get to safety
    private const int Stubborn = 400_000;           // and when all else fails

    private void BeginFar()
    {
        _notes.Clear();
        _round = 0;
        _best = int.MaxValue;
        _limit = int.MaxValue;
        ClearStrip();
        if (_task.Goal == Safety || Everywhere) { Open(); if (!Everywhere) _limit = Trapped; return; }
        if (!Try(hopeful: true) && !Try(hopeful: false)) { _limit = Trapped; Open(); }
    }

    /// <summary>Looks for a way over the blocks, and gets the search along it ready.</summary>
    private bool Try(bool hopeful)
    {
        int[] before = hopeful ? [] : [.. _part];
        ClearStrip();
        _notes.Clear();
        bool found = Plan(hopeful);
        _notes.Clear();
        if (!found || !hopeful && before.AsSpan().SequenceEqual(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_part))) return false;
        Straighten();
        if (Expected >= _best) return false;
        MarkStrip(Beside);
        Open();
        return true;
    }

    private void Open()
    {
        _heapSize = 0;
        ref Node first = ref _notes[_task.Start];
        first.Time = 0;
        first.Parent = _task.Start;
        PushFar(0, _task.Start);
    }

    private void ClearStrip()
    {
        foreach (int block in _strip) Array.Clear(_leg, block * Blocks.Most, Blocks.Most);
        _strip.Clear();
    }

    /// <summary>The first look: over the parts of the blocks, with the same rules for the tide.</summary>
    /// <param name="hopeful">With the best that can be true of each part, when it comes to getting through before the sea does. Otherwise with the worst.</param>
    private bool Plan(bool hopeful)
    {
        (_, _, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        Blocks blocks = map.Blocks!;
        _blocks = blocks.For(mover);
        int width = map.Width, from = PartAt(start), to = PartAt(goal), parts = blocks.Count * Blocks.Most, goalX = goal % width, goalY = goal / width, looked = 0;
        if (from < 0) from = PartNear(mover, start, out start);
        if (from < 0 || to < 0) return false;
        _entry.Clear();
        _heapSize = 0;
        ref Node first = ref _notes[from];
        (first.Time, first.Parent) = (0, from);
        _entry[from] = start;
        Push(0, from, false);
        int found = -1;
        while (_heapSize > 0)
        {
            int state = Pop(false);
            Node node = _notes[state];
            if ((node.Parent & Done) != 0) continue;
            _notes[state].Parent |= Done;
            looked++;
            int part = state % parts, block = part / Blocks.Most, number = part % Blocks.Most, time = node.Time, now = tick + time / Sub, entry = _entry[state], x = entry % width, y = entry / width;
            if (part == to) { found = state; break; }
            Blocks.Block here = _blocks[block];
            if (number >= here.Parts.Length) continue;
            Blocks.Part me = here.Parts[number];
            int speaker = hopeful ? me.Longest : me.Shortest;
            bool caught = map.IsClosed(mover, speaker, now);
            if (caught && mover == Mover.Ship) continue;
            int mustLeave = caught ? 0 : map.UntilClosed(mover, speaker, now), pace = PaceIn(me, now);
            if (hopeful) pace += pace * Hope >> 5;
            for (int n = here.First[number]; n < here.First[number + 1]; n++)
            {
                Blocks.Link link = here.Links[n];
                Blocks.Block there = _blocks[link.Block];
                if (link.To >= there.Parts.Length) continue;
                int next = link.Block * Blocks.Most + link.To, cell = hopeful ? there.Parts[link.To].Longest : there.Parts[link.To].Shortest, linkX = link.Cell % width, linkY = link.Cell / width;
                int arrive = time + Way(linkX - x, linkY - y) * Sub / pace, at = tick + arrive / Sub;
                bool closed = map.IsClosed(mover, cell, at);
                if (!closed && map.UntilClosed(mover, cell, at) >= margin || closed && crawl) Enter(arrive, 0);
                if (map.NeverCloses(mover, cell)) continue;
                int wait = map.UntilOpen(mover, cell, at) + 1;
                if (mustLeave == int.MaxValue || mustLeave >= wait + margin) Enter(arrive + wait * Sub, Waited);

                void Enter(int when, int waited)
                {
                    int ticks = when / Sub, window = 0;
                    if (ticks > Longest) return;
                    if (!map.NeverCloses(mover, cell))
                    {
                        int opens = map.UntilOpen(mover, cell, tick);
                        if (opens == 0) opens = Tide.Cycle;
                        if (ticks >= opens) window = 1 + (ticks - opens) / Tide.Cycle;
                    }
                    int reached = window * parts + next;
                    ref Node note = ref _notes[reached];
                    if (note.Time <= when || note.Time != int.MaxValue && (note.Parent & Done) != 0) return;
                    (note.Time, note.Parent) = (when, state | waited);
                    _entry[reached] = link.Cell;
                    Push(when + Way(linkX - goalX, linkY - goalY) * Sub / speed, reached, false);
                }
            }
        }
        Opened += looked * Rough; Looked += looked;
        _heapSize = 0;
        if (found < 0) return false;
        // The way back.
        _point.Clear(); _part.Clear(); _at.Clear(); _opens.Clear(); _over.Clear();
        for (int state = found; ; )
        {
            Node node = _notes[state];
            _point.Add(_entry[state]);
            _part.Add(state % parts);
            _at.Add(node.Time);
            _opens.Add((node.Parent & Waited) != 0 ? node.Time : 0);
            int before = node.Parent & State;
            if (before == state) { _over.Add(default); break; }
            Blocks.Block block = _blocks[before % parts / Blocks.Most];
            Blocks.Link over = default;
            foreach (Blocks.Link link in block.Links) if (link.From == before % Blocks.Most && link.To == state % Blocks.Most && link.Block == state % parts / Blocks.Most) over = link;
            _over.Add(over);
            state = before;
        }
        _point.Reverse(); _part.Reverse(); _at.Reverse(); _opens.Reverse(); _over.Reverse();
        _point[0] = _task.Start;
        return true;

        int PartAt(int cell)
        {
            int block = blocks.BlockAt(cell % width, cell / width), of = _blocks[block].Of[Blocks.Inside(cell % width, cell / width)];
            return of < Blocks.Most ? block * Blocks.Most + of : -1;
        }

        // In a building that has just made it, in the sea, or in a wood: the way begins at the nearest ground.
        int PartNear(Mover mover, int cell, out int place)
        {
            int cx = cell % width, cy = cell / width;
            for (int ring = 1; ring <= 12; ring++)
                for (int y = Math.Max(0, cy - ring); y <= Math.Min(map.Height - 1, cy + ring); y++)
                    for (int x = cx - ring, across = Math.Abs(y - cy) == ring ? 1 : 2 * ring; x <= cx + ring; x += across)
                        if ((uint)x < (uint)width && map.Region(mover, y * width + x) == map.Region(mover, goal) && PartAt(y * width + x) is >= 0 and var part) { place = y * width + x; return part; }
            place = cell;
            return -1;
        }
    }

    /// <summary>How fast one gets on in a part. While its low ground is under water already one goes over the high.</summary>
    private int PaceIn(Blocks.Part part, int tick) => Math.Max(SpeedOn(map, _task.Tread, _task.Speed, part.Cell, tick, _wades), SpeedOn(map, _task.Tread, _task.Speed, part.Longest, tick, _wades));

    private static int Way(int dx, int dy) { dx = Math.Abs(dx); dy = Math.Abs(dy); return Math.Max(dx, dy) * 2000 + Math.Min(dx, dy) * 828; }

    /// <summary>Pulls the way over the blocks tight, and works out for each leg how long the rest takes.</summary>
    private void Straighten()
    {
        (_, _, _, _, _, int goal, int tick, _, _) = _task;
        int legs = _point.Count, width = map.Width;
        if (_pointX.Length < legs + 1) (_pointX, _pointY, _after, _gate, _slow) = (new int[legs * 2], new int[legs * 2], new int[legs * 2], new int[legs * 2], new long[legs * 2]);
        for (int n = 0; n < legs; n++) (_pointX[n], _pointY[n]) = (_point[n] % width, _point[n] / width);
        (_pointX[legs], _pointY[legs]) = (goal % width, goal / width);
        foreach (int stride in (ReadOnlySpan<int>)[16, 8, 4, 2, 1, 1, 1])
            for (int n = 1; n < legs; n++)
            {
                int before = Math.Max(0, n - stride), behind = Math.Min(legs, n + stride);
                Blocks.Link over = _over[n];
                int ax = _pointX[before], ay = _pointY[before], bx = _pointX[behind], by = _pointY[behind], part, whole;
                if (over.Left == over.Right && ax != bx) (part, whole) = (Math.Abs(over.Left - ax), Math.Abs(bx - ax));
                else if (over.Top == over.Bottom && ay != by) (part, whole) = (Math.Abs(over.Top - ay), Math.Abs(by - ay));
                else { part = Way(_pointX[n] - ax, _pointY[n] - ay) / 100; whole = part + Way(_pointX[n] - bx, _pointY[n] - by) / 100; }
                if (whole == 0) continue;
                part = Math.Min(part, whole);
                _pointX[n] = Math.Clamp(ax + (int)((long)(bx - ax) * part / whole), over.Left, over.Right);
                _pointY[n] = Math.Clamp(ay + (int)((long)(by - ay) * part / whole), over.Top, over.Bottom);
            }
        _after[legs] = 0;
        int gate = 0;
        for (int n = legs - 1; n >= 0; n--)
        {
            _slow[n] = ((long)Sub << 20) / PaceIn(_blocks[_part[n] / Blocks.Most].Parts[_part[n] % Blocks.Most], tick + _at[n] / Sub);
            _after[n] = _after[n + 1] + (int)(Way(_pointX[n] - _pointX[n + 1], _pointY[n] - _pointY[n + 1]) * _slow[n] >> 20);
            _gate[n] = gate;
            if (_opens[n] > 0) gate = Math.Max(gate, _opens[n] + Blocks.Slack * Sub + _after[n]);
        }
        Expected = Math.Max(gate, _after[0]) / Sub;
    }

    /// <summary>Marks the blocks along the way, and beside it, with the leg that they belong to.</summary>
    private void MarkStrip(int beside)
    {
        ClearStrip();
        Blocks blocks = map.Blocks!;
        for (int leg = 0; leg < _part.Count; leg++)
        {
            int block = _part[leg] / Blocks.Most, x = block % blocks.Wide, y = block / blocks.Wide;
            for (int by = Math.Max(0, y - beside); by <= Math.Min(blocks.High - 1, y + beside); by++)
                for (int bx = Math.Max(0, x - beside); bx <= Math.Min(blocks.Wide - 1, x + beside); bx++)
                {
                    int near = by * blocks.Wide + bx;
                    Span<ushort> parts = _leg.AsSpan(near * Blocks.Most, Blocks.Most);
                    if (parts[0] == 0) { _strip.Add(near); parts.Fill((ushort)(leg + 1)); }
                    else if (parts[0] + 8 > leg) parts.Fill((ushort)(leg + 1)); // still the same bend
                }
        }
        for (int leg = 0; leg < _part.Count; leg++) _leg[_part[leg]] = (ushort)(leg + 1);
    }

    private bool? GoFar(int cells, List<Stop> path)
    {
        (int team, Tread tread, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        int all = map.Cells, width = map.Width, goalX = goal == Safety ? 0 : goal % width, goalY = goal == Safety ? 0 : goal / width;
        bool strip = _strip.Count > 0;
        Blocks blocks = map.Blocks!;
        Again:
        while (_heapSize > 0 && _limit > 0)
        {
            if (cells-- <= 0) return null;
            int state = Pop(true);
            ref Node here = ref _notes[state];
            if ((here.Parent & Done) != 0) continue;
            here.Parent |= Done;
            Opened++;
            _limit--;
            int cell = state % all, time = here.Time, now = time / Sub;
            if (goal == Safety ? map.IsSafe(team, mover, cell) && ReservedUntil[team][cell] <= tick : cell == goal)
            {
                Duration = now;
                path.Clear();
                while (state != start)
                {
                    Node node = _notes[state];
                    path.Add(new Stop(state % all, (node.Parent & Waited) != 0 ? tick + node.Time / Sub : 0));
                    state = node.Parent & State;
                }
                path.Reverse();
                // Much later than it looked from afar: the tide was faster. Perhaps there is a way that does not cut it so fine.
                if (strip && _round == 0 && now > Expected + Expected / 8 + 200)
                {
                    _round = 1;
                    _best = now;
                    _bestPath.Clear();
                    _bestPath.AddRange(path);
                    if (Try(hopeful: false)) { Again++; goto Again; }
                }
                if (_best <= now) TakeBest();
                WaitOnSafeGround(team, mover, speed, start, tick, path);
                return true;
            }
            bool caught = map.IsClosed(mover, cell, tick + now);
            if (caught && mover == Mover.Ship) continue;
            int mustLeave = caught ? 0 : map.UntilClosed(mover, cell, tick + now), steps = map.StepsFrom(mover, cell), x = cell % width, y = cell / width;
            for (int n = 0; n < 8; n++)
            {
                int way = !_mirror ? n : map.Plan.Facing ? _leftRight[n] : 7 - n;
                if ((steps >> way & 1) == 0) continue;
                int next = cell + _offset[way], nextX = x + _across[way], nextY = y + _down[way];
                bool always = map.NeverCloses(mover, next);
                if (always && (_notes[next].Parent & Done) != 0) continue;
                // How long the rest takes, and the time before which nobody gets there.
                int rest, least = 0;
                if (strip)
                {
                    int block = blocks.BlockAt(nextX, nextY), leg = _leg[block * Blocks.Most + Math.Min(Blocks.Most - 1, (int)_blocks[block].Of[Blocks.Inside(nextX, nextY)])] - 1;
                    if (leg < 0) continue;
                    long slow = _slow[leg];
                    rest = (int)(Way(nextX - _pointX[leg + 1], nextY - _pointY[leg + 1]) * slow >> 20) + _after[leg + 1];
                    if (Ahead > 1 && leg + 2 <= _part.Count) rest = Math.Min(rest, (int)(Way(nextX - _pointX[leg + 2], nextY - _pointY[leg + 2]) * slow >> 20) + _after[leg + 2]);
                    rest += rest * Zeal >> 6;
                    least = _gate[leg];
                }
                else if (goal != Safety) rest = Way(nextX - goalX, nextY - goalY) * Sub / speed;
                else rest = map.RetreatTime(team, mover, speed, next) is < Longest and var retreat ? retreat * Sub : 0;
                int arrive = time + Length[way] * Sub / SpeedOn(map, tread, speed, next, tick + now, _wades);
                if (always) { Reach(arrive, 0); continue; }
                int at = tick + arrive / Sub;
                bool closed = map.IsClosed(mover, next, at);
                if ((!closed && map.UntilClosed(mover, next, at) >= margin) || (closed && crawl)) Reach(arrive, 0);
                // Or stay here and enter when the neighbour next opens.
                int wait = map.UntilOpen(mover, next, at) + 1;
                if (mustLeave == int.MaxValue || mustLeave >= wait + margin) Reach(arrive + wait * Sub, Waited);

                void Reach(int when, int waited)
                {
                    int ticks = when / Sub, window = 0;
                    if (ticks > Longest || ticks >= _best) return;
                    if (!always)
                    {
                        int opens = map.UntilOpen(mover, next, tick);
                        if (opens == 0) opens = Tide.Cycle;
                        if (ticks >= opens) window = 1 + (ticks - opens) / Tide.Cycle;
                    }
                    int reached = window * all + next;
                    ref Node note = ref _notes[reached];
                    if (note.Time <= when || (note.Parent & Done) != 0) return;
                    (note.Time, note.Parent) = (when, state | waited);
                    PushFar(Math.Max(when + rest, least + (rest >> 4)), reached);
                }
            }
        }
        // Nothing along that way: a wider strip, and then everywhere.
        if (_best < int.MaxValue) { TakeBest(); WaitOnSafeGround(team, mover, speed, start, tick, path); return true; }
        if (strip)
        {
            Lost++;
            if (_round++ == 0 && Try(hopeful: false)) goto Again;
            _notes.Clear();
            ClearStrip();
            if (_round == 1) _round = 2;
            if (_round == 2) MarkStrip(4); else { strip = false; _limit = Stubborn; }
            Open();
            goto Again;
        }
        path.Clear();
        return false;

        void TakeBest() { Duration = _best; path.Clear(); path.AddRange(_bestPath); }
    }

    private static readonly int[] _across = [-1, 0, 1, -1, 1, -1, 0, 1], _down = [-1, -1, -1, 0, 0, 1, 1, 1];

    private void PushFar(int cost, int state) => Push(cost, state, true);
}
