using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TidebreakWars.Rules;

// The search on large maps. A way of two kilometres would open some hundred thousand cells. So it is looked for twice: first
// over the blocks of the map, with the tide, which takes a thousandth of the work. Then cell by cell with all the rules of
// the search above, but only in the blocks along that way, and with a good idea of how long the rest will take.
// When that gives no way, or one that comes much later than it looked from afar, it looks at all cells, led by what the
// blocks say about the rest of the way. So it never misses a way that is there. And a unit that follows another one of its
// group looks only beside the way of that one.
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
                int page = _page[(uint)state / Page];
                if (page == 0) page = Open(state / Page);
                return ref _nodes[(page - 1) * Page + (int)((uint)state % Page)];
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

    private const int FarWindows = 6;
    /// <summary>The longest way on a large map: slow units need more than two tides for two kilometres.</summary>
    private readonly int _farthest = (FarWindows - 1) * map.Clock.Cycle - 1;

    private readonly Notes _notes = new(map.Blocks == null ? 0 : map.Cells * FarWindows);
    private readonly Notes _entry = new(map.Blocks == null ? 0 : map.Blocks.Count * Blocks.Most * FarWindows); // as Time: the cell in which the rough search came into a part

    // The way over the blocks. Leg n goes from point n to point n + 1.
    private readonly List<int> _point = [], _part = [], _at = [], _opens = [];
    private readonly List<Blocks.Link> _over = [];
    private int _legs;
    private long[] _slow = [];                      // 1/16 ticks for each mm, times 2^20
    private int[] _pointX = [], _pointY = [], _after = [], _gate = []; // _after: how long the rest takes from a point. _gate: nobody arrives before
    private readonly ushort[] _leg = new ushort[map.Blocks == null ? 0 : map.Blocks.Count * Blocks.Most]; // for each part: its leg plus one, 0 beside the way
    private readonly List<int> _strip = [];         // the blocks beside the way
    private Blocks.Block[] _blocks = [];

    // How long it takes to the goal from each part, when no tide is in the way: from its last cell, and the pace up to there.
    private (int Left, int Last, int Slow)[] _field = [];
    private List<int>? _measured; // which parts have a distance there. Null: nobody knows, as after loading

    private enum Look : byte { Follow, Strip, Careful, Stay, Field, Plain, Safety }
    private Look _look;
    private bool _followed;                         // the way is the one of somebody else, a little to the side
    private bool _otherKind;                        // somebody else is of another kind: the next of the own kind follow this one, who knows how long it takes them
    private bool _cut;                              // Strip has stopped because the tide was faster; Stay is the same strip to its end
    private int _limit, _best, _late;               // _best: when it arrives on a way that it has already. _late: later than this it is worth another look
    private readonly List<Stop> _bestPath = [];

    // The last long way: the next unit of a group goes nearly the same one.
    private (int Team, Tread Tread, int Speed, bool Wades, int Start, int Goal, int Tick, int Duration) _lead;
    private readonly List<(int Cell, int Time, bool Waited)> _leadWay = [];
    private List<(int Cell, int Time, bool Waited)> _trail = [], _bestTrail = [];

    /// <summary>A number for what the last search has left behind for the next one.</summary>
    internal long Memory => _leadWay.Count == 0 ? 0 : ((((long)_lead.Start << 40 ^ (long)_lead.Goal << 20 ^ _leadUntil) * 31 + _lead.Duration) * 31 + _lead.Tick) * 31 + ((int)_lead.Tread << 20 | _lead.Speed);

    /// <summary>For measuring: what the search over the blocks expected, in ticks, and how often it had to look at all cells.</summary>
    internal int Expected { get; private set; }
    internal int Lost { get; private set; }
    internal int Again { get; private set; }
    /// <summary>For tests: looks everywhere, as on a small map.</summary>
    internal bool Everywhere { get; init; }

    /// <summary>The units of a side stand in a queue: it takes the first good answer and says when it is Unsure. BeginAgain on another one then takes its time.</summary>
    internal bool Hasty { get; init; }
    /// <summary>There may be a better way than the one it found, or one although it found none.</summary>
    internal bool Unsure { get; private set; }
    private int _leadUntil;                         // the tick up to which others follow the last way

    private const int Better = 3 * Sub;             // the way over the blocks is no exact measure: a cell counts again when somebody gets there so much earlier
    private const int Rough = 3;                    // a part is as much work as so many cells
    private const int SecondLook = 200_000;          // cells it looks at to find a better way than the one it has
    private const int LeadHolds = 5 * Tide.TicksPerSecond, LeadFrom = 80, LeadBeside = 40; // cells

    /// <summary>The way it has found is long enough for others to follow.</summary>
    internal bool Leads { get; private set; }
    /// <summary>The ground has changed since the search began, so what it knows of the blocks is not true any more.</summary>
    internal bool IsStale => !_hopeless && map.Blocks is { } blocks && blocks.VersionFor(_task.Mover) != _version;
    private int _version;

    /// <summary>Whether nothing stands in a way that it has found: somebody may have built there, or a bridge may have fallen, while it searched.</summary>
    internal bool CanDrive(List<Stop> path)
    {
        int before = _task.Start;
        foreach (Stop stop in path)
        {
            int way = Array.IndexOf(_offset, stop.Cell - before);
            if (way < 0 || (map.StepsFrom(_task.Mover, before) >> way & 1) == 0) return false;
            before = stop.Cell;
        }
        return true;
    }

    private void BeginFar(int known)
    {
        StopMeasuring();
        (Leads, _version) = (false, map.Blocks!.VersionFor(_task.Mover));
        _notes.Clear();
        _best = _late = _limit = int.MaxValue;
        Unsure = _cut = false;
        ClearStrip();
        if (_task.Goal <= Safety) Open(Look.Safety);
        else if (Everywhere) Open(Look.Plain);
        else
        {
            _blocks = map.Blocks!.For(_task.Mover);
            if (known >= 0) { _best = known; _bestPath.Clear(); LookEverywhere(); }
            else if (!TryFollow() && !TryStrip(Look.Strip) && !TryStrip(Look.Careful)) LookEverywhere();
        }
    }

    /// <summary>Starts a search over all cells, when the quick one is not sure.</summary>
    /// <param name="known">The ticks that the way takes which the unit has. Only one that is better counts. int.MaxValue: it has none.</param>
    internal void BeginAgain(int team, Tread tread, int speed, int start, int goal, int tick, bool wades, bool turned, int known)
    {
        Begin(team, tread, speed, start, goal, tick, wades, turned, known);
    }

    /// <summary>Takes over the way that another one has found, for those who follow.</summary>
    internal void Learn(PathFinder other, int tick)
    {
        (_lead, _leadUntil, _leadBreaks) = (other._lead, tick + LeadHolds, other._leadBreaks);
        _mayJoin = _wayIsKnown = false; // who is on its way there now has begun beside another one
        _leadWay.Clear();
        _leadWay.AddRange(other._leadWay);
    }

    private void Open(Look look)
    {
        _look = look;
        _joined = false;
        _notes.Clear();
        _heapSize = 0;
        ref Node first = ref _notes[_task.Start];
        (first.Time, first.Parent) = (0, _task.Start);
        Push(0, _task.Start);
    }

    private void ClearStrip()
    {
        foreach (int block in _strip) Array.Clear(_leg, block * Blocks.Most, Blocks.Most);
        _strip.Clear();
    }

    /// <summary>Looks for a way over the blocks, and gets the search along it ready.</summary>
    private bool TryStrip(Look look)
    {
        ClearStrip();
        _notes.Clear();
        if (!Plan(look == Look.Careful)) return false;
        Straighten();
        if (Expected >= _best - _best / 16) return false;
        MarkStrip(n => _part[n] / Blocks.Most);
        for (int leg = 0; leg < _legs; leg++) _leg[_part[leg]] = (ushort)(leg + 1);
        _late = Math.Min(_late, Expected + Expected / 7 + 100);
        Open(look);
        return true;
    }

    /// <summary>Gets a search ready along the way that somebody else has just found from about here to about there.</summary>
    private bool TryFollow()
    {
        (int team, Tread tread, Mover mover, int speed, int start, int goal, int tick, _, _) = _task;
        if (_leadWay.Count == 0 || _lead.Team != team || MoverOf(_lead.Tread) != mover || tick > _leadUntil || Apart(start, _lead.Start) > LeadBeside || Apart(goal, _lead.Goal) > LeadBeside) return false;
        // Tanks of two kinds with one order go one way too, when it is not much longer for the second kind than the best that it would find alone.
        _otherKind = (_lead.Tread, _lead.Speed, _lead.Wades) != (tread, speed, _wades) || map.HasWalls && _leadBreaks != Breaks;
        int alone = 0;
        if (_otherKind)
        {
            if (!Plan(false)) return false;
            alone = Expected;
            _notes.Clear();
        }
        // A point every few cells, and at each place where it waits.
        _legs = 0;
        Room(_leadWay.Count + 2);
        int width = map.Width, late = _lead.Tick - tick, since = 0, mine = 0, before = 0; // it has left some ticks ago
        for (int n = 0; n < _leadWay.Count; n++)
        {
            (int cell, int time, bool waited) = _leadWay[n];
            if (_otherKind)
            {
                // Its own speed, and at a place that the sea has to leave first it waits just as long.
                mine = waited ? Math.Max(mine + 2000 * Sub / speed, time) : mine + (int)((long)(time - before) * _lead.Speed / speed);
                (before, time) = (time, mine);
            }
            if (n > 0 && n < _leadWay.Count - 1 && !waited && !_leadWay[n + 1].Waited && n - since < 10) continue;
            since = n;
            (_pointX[_legs], _pointY[_legs], _after[_legs], _gate[_legs]) = (cell % width, cell / width, time, waited ? time : 0);
            _legs++;
        }
        _legs--;
        int aside = (Way(start % width - _lead.Start % width, start / width - _lead.Start / width) + Way(goal % width - _lead.Goal % width, goal / width - _lead.Goal / width)) * 2 / speed;
        int end = _after[_legs], gate = 0;
        (_pointX[_legs], _pointY[_legs]) = (goal % width, goal / width);
        for (int n = _legs; n >= 0; n--)
        {
            int time = _after[n], opens = _gate[n];
            _gate[n] = gate;
            if (opens > 0) gate = Math.Max(gate, end + (late + aside) * Sub);
            _after[n] = end - time;
            if (n == _legs) continue;
            int far = Way(_pointX[n] - _pointX[n + 1], _pointY[n] - _pointY[n + 1]);
            _slow[n] = Math.Min(((long)(_after[n] - _after[n + 1]) << 20) / Math.Max(1, far), ((long)Sub << 20) * 4 / speed);
        }
        MarkStrip(n => map.Blocks!.BlockAt(_pointX[n], _pointY[n]));
        // From its own place to that way, and from there to its own goal.
        MarkCorner(start, Math.Min(3, _legs - 1), 0);
        MarkCorner(goal, Math.Max(0, _legs - 3), _legs - 1);
        Expected = _otherKind ? end / Sub : _lead.Duration;
        _late = _otherKind ? alone + alone / 4 + 10 * Tide.TicksPerSecond : _lead.Duration + aside + _lead.Duration / 20 + 100;
        Open(Look.Follow);
        _mayJoin = true;
        return true;

        void MarkCorner(int cell, int point, int leg)
        {
            Blocks blocks = map.Blocks!;
            int x = cell % width / Blocks.Size, y = cell / width / Blocks.Size, toX = _pointX[point] / Blocks.Size, toY = _pointY[point] / Blocks.Size;
            for (int by = Math.Max(0, Math.Min(y, toY) - 1); by <= Math.Min(blocks.High - 1, Math.Max(y, toY) + 1); by++)
                for (int bx = Math.Max(0, Math.Min(x, toX) - 1); bx <= Math.Min(blocks.Wide - 1, Math.Max(x, toX) + 1); bx++)
                {
                    int block = by * blocks.Wide + bx;
                    if (_leg[block * Blocks.Most] != 0) continue;
                    _strip.Add(block);
                    _leg.AsSpan(block * Blocks.Most, Blocks.Most).Fill((ushort)(leg + 1));
                }
        }

        int Apart(int a, int b) => Math.Max(Math.Abs(a % map.Width - b % map.Width), Math.Abs(a / map.Width - b / map.Width));
    }

    /// <summary>All cells, those first from which the goal looks near over the blocks.</summary>
    private void LookEverywhere()
    {
        ClearStrip();
        if (Hasty && _best < int.MaxValue) { Unsure = true; _look = Look.Plain; _heapSize = 0; return; }
        if (_best < int.MaxValue) { Again++; _limit = SecondLook; Open(Look.Plain); return; }
        Lost++;
        // Whether there is a way at all is known without measuring, and somebody in a hurry wants to know no more.
        int from = PartAt(_task.Start), to = PartAt(_task.Goal);
        int all = 0;
        bool any = to >= 0 && map.Blocks!.Joins(_task.Mover, to, from, out all);
        if (any && !Hasty) Measure(all); else if (to >= 0) Opened += all * Rough;
        Open(Look.Field);
        if (any && Hasty) Unsure = true;
        if (!any || Hasty) _heapSize = 0; // nothing joins the two, or it is for somebody with more time
    }

    /// <summary>
    /// How far it is to the goal from every part, from the goal outwards. Most searches ask for an eighth of the map only, so whoever is Unhurried
    /// measures no further than somebody asks: see Settle. What he finds is the same. Before the ground or the sea changes, all is measured: Map.EndMeasuring.
    /// </summary>
    private void Measure(int all)
    {
        (_, _, _, int speed, _, int goal, int tick, _, _) = _task;
        int to = PartAt(goal), span = Math.Min(_best / 3, _cycle / 4);
        if (_field.Length == 0) (_field, _measured) = (new (int, int, int)[map.Blocks!.Count * Blocks.Most], null);
        // The table has room for the most parts that every block can have, so it is some megabytes, and nearly all of it stays as it is.
        if (_measured == null) { Array.Fill(_field, (int.MaxValue, 0, 0)); _measured = []; }
        foreach (int part in _measured) _field[part] = (int.MaxValue, 0, 0);
        _measured.Clear();
        _farSize = 0;
        // A ship is as quick at every tide, so for the same goal nothing changes until somebody builds.
        bool same = _task.Tread == Tread.Keel;
        if (same && map.Blocks!.Known(goal, speed) is { } known)
        {
            foreach ((int part, int left, int last, int slow) in known.Rows) { _field[part] = (left, last, slow); _measured.Add(part); }
            Opened += known.Rows.Length * Rough;
            return;
        }
        (_far, _levels, _moments) = (_far ?? new long[1024], _levels ?? new int[4], _moments ?? new int[4]);
        for (int n = 0; n < _levels.Length; n++) (_moments[n], _levels[n]) = (tick + n * span, map.Clock.Level(tick + n * span));
        _field[to] = (0, goal, 0);
        _measured.Add(to);
        _far[_farSize++] = (uint)to;
        if (Unhurried && !same)
        {
            // Somebody may build while it measures, and it goes by what stood there when it began.
            if (_plan?.Length != _blocks.Length) _plan = new Blocks.Block[_blocks.Length];
            Array.Copy(_blocks, _plan, _plan.Length);
            Opened += all * Rough; // as much as all of it, so that everything else happens in the same tick as if it had measured all
            map.Measuring.Add(this);
            return;
        }
        Settle(-1, _blocks);
        Opened += _measured.Count * Rough;
        if (same) map.Blocks!.Keep(goal, speed, [.. _measured.Select(part => (part, _field[part].Left, _field[part].Last, _field[part].Slow))]);
    }

    /// <summary>It measures the way to the goal only as far as its search asks. Only for searches in the rules, which hear of it when something changes.</summary>
    internal bool Unhurried { get; init; }
    // After loading a finder has none of these lists, see LeftOut.cs, so Measure makes them.
    private long[]? _far;                           // a heap of (distance, part): those that it has reached and whose turn has not come
    private int _farSize;
    private int[]? _levels, _moments;               // the sea when it began, and later while it is on its way
    private Blocks.Block[]? _plan;

    /// <summary>Measures the rest: something is about to change, or somebody wants to save.</summary>
    public void EndMeasuring()
    {
        if (_farSize > 0) Settle(-1, _plan!);
        map.Measuring.Remove(this);
    }

    /// <summary>The search is over, and nobody asks for the rest.</summary>
    private void StopMeasuring()
    {
        if (_farSize == 0) return;
        _farSize = 0;
        map.Measuring.Remove(this);
    }

    /// <summary>Goes on from the goal outwards until the distance of a part is known, or of all. The order is always the same, and so is what it finds.</summary>
    private void Settle(int until, Blocks.Block[] plan)
    {
        (_, _, _, int speed, _, _, _, _, _) = _task;
        Blocks blocks = map.Blocks!;
        int width = map.Width, lane = Blocks.Lane(_task.Mover);
        var paces = new Map.Paces(map, _task.Tread, speed, _wades, _paces ??= new int[Map.Paces.Size]);
        ref var field = ref MemoryMarshal.GetArrayDataReference(_field);
        // The heap of the search itself waits meanwhile.
        (_heap, _far, int waiting, _heapSize) = (_far!, _heap, _heapSize, _farSize);
        while (_heapSize > 0)
        {
            int cost = (int)(_heap[0] >> 32), part = Pop(false);
            ref var own = ref Unsafe.Add(ref field, part);
            if (cost != own.Left) continue;
            int lastY = own.Last / width, lastX = own.Last - lastY * width, number = part % Blocks.Most;
            Blocks.Block here = plan[part / Blocks.Most];
            if (number >= here.Parts.Length) continue;
            // Asked for once, when its turn comes, and not for each way that leads to it. It also tells that its distance is known.
            long slow = own.Slow = Slow(here.Parts[number], paces);
            foreach (ref readonly Blocks.Near link in blocks.NearOf(lane, part / Blocks.Most, here).AsSpan(here.First[number]..here.First[number + 1]))
            {
                if (_task.Mover == Mover.Land && map.IsShut(_task.Team, link.Cell)) continue;
                int other = link.Part, far = cost + (int)(Way(link.X - lastX, link.Y - lastY) * slow >> 20);
                ref var next = ref Unsafe.Add(ref field, other);
                if (far >= next.Left) continue;
                if (next.Left == int.MaxValue) _measured!.Add(other);
                (next.Left, next.Last) = (far, link.Cell);
                Push(far, other, false);
            }
            if (part == until) break;
        }
        (_heap, _far, _heapSize, _farSize) = (_far, _heap, waiting, _heapSize);

        // The best pace while it is on its way, or in the whole tide.
        int Slow(Blocks.Part of, in Map.Paces paces)
        {
            int pace = 1;
            bool two = of.Longest != of.Cell;
            int most = two ? Math.Max(paces.Most(of.One), paces.Most(of.Two)) : paces.Most(of.One);
            for (int n = 0; n < _levels!.Length && pace < most; n++) // most ground is dry at once, and then it does not get better
            {
                pace = Math.Max(pace, paces.Speed(of.One, of.Cell, _moments![n], _levels[n]));
                if (two) pace = Math.Max(pace, paces.Speed(of.Two, of.Longest, _moments![n], _levels[n]));
            }
            return (int)(((long)Sub << 20) / (pace + pace / 16));
        }
    }

    /// <summary>For the tests and the watch: begins to measure from a goal, as a search does that finds no way over the blocks.</summary>
    internal void MeasureFrom(Tread tread, int speed, int goal, int tick)
    {
        StopMeasuring();
        Mover mover = tread switch { Tread.Hover => Mover.Hover, Tread.Keel => Mover.Ship, Tread.Foot => Mover.Foot, _ => Mover.Land };
        _task = (0, tread, mover, speed, goal, goal, tick, 0, false);
        (_blocks, _best) = (map.Blocks!.For(mover), int.MaxValue);
        map.Blocks.Joins(mover, PartAt(goal), -1, out int all);
        Opened = 0;
        Measure(all);
    }

    /// <summary>For the same: how far it is to that goal from the part of a cell, asked as the search asks.</summary>
    internal (int Left, int Last, int Slow) DistanceFrom(int cell) => PartAt(cell) is >= 0 and var part ? Known(part) : (int.MaxValue, 0, 0);

    /// <summary>The distance of a part, measured now if it is not known yet.</summary>
    private (int Left, int Last, int Slow) Known(int part)
    {
        if (_farSize > 0 && _field[part].Slow == 0 && part % Blocks.Most < _plan![part / Blocks.Most].Parts.Length)
        {
            Settle(part, _plan!);
            if (_farSize == 0) map.Measuring.Remove(this);
        }
        return _field[part];
    }

    private int PartAt(int cell)
    {
        int x = cell % map.Width, y = cell / map.Width, block = map.Blocks!.BlockAt(x, y), of = _blocks[block].Of[Blocks.Inside(x, y)];
        return of < Blocks.Most ? block * Blocks.Most + of : -1;
    }

    /// <summary>The first look: over the parts of the blocks, with the same rules for the tide.</summary>
    /// <param name="careful">With the worst that can be true of each part, when it comes to getting through before the sea does. Otherwise with the best.</param>
    private bool Plan(bool careful)
    {
        (_, _, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        Blocks blocks = map.Blocks!;
        int width = map.Width, from = PartAt(start), to = PartAt(goal), parts = blocks.Count * Blocks.Most, goalX = goal % width, goalY = goal / width, looked = 0;
        if (from < 0) from = PartNear(mover, start, out start);
        if (from < 0 || to < 0) return false;
        _entry.Clear();
        _heapSize = 0;
        ref Node first = ref _notes[from];
        (first.Time, first.Parent) = (0, from);
        _entry[from].Time = start;
        Push(0, from, false);
        int found = -1;
        var shore = new Map.Shores(map, mover);
        var paces = new Map.Paces(map, _task.Tread, speed, _wades, _paces ??= new int[Map.Paces.Size]);
        int begins = shore.Moment(tick);
        while (_heapSize > 0)
        {
            int state = Pop(false);
            ref Node node = ref _notes[state];
            if ((node.Parent & Done) != 0) continue;
            node.Parent |= Done;
            looked++;
            int part = CellOf(state, parts), block = part / Blocks.Most, number = part % Blocks.Most, time = node.Time, now = tick + time / Sub, entry = _entry[state].Time, y = entry / width, x = entry - y * width, moment = shore.Moment(now);
            if (part == to) { found = state; break; }
            Blocks.Block here = _blocks[block];
            if (number >= here.Parts.Length) continue;
            ref readonly Blocks.Part me = ref here.Parts[number];
            int speaker = careful ? me.Shortest : me.Longest;
            Map.Shut mine = careful ? me.Short : me.Long;
            bool caught = shore.IsClosed(mine, speaker, now, moment);
            if (caught && mover == Mover.Ship) continue;
            int mustLeave = caught ? 0 : shore.UntilClosed(mine, speaker, now, moment), level = map.Clock.Level(now), pace = Math.Max(paces.Speed(me.One, me.Cell, now, level), paces.Speed(me.Two, me.Longest, now, level));
            if (!careful) pace += pace >> 5;
            for (int n = here.First[number]; n < here.First[number + 1]; n++)
            {
                ref readonly Blocks.Link link = ref here.Links[n];
                if (mover == Mover.Land && map.IsShut(_task.Team, link.Cell)) continue; // the crane of somebody else
                int next = link.Block * Blocks.Most + link.To, cell = careful ? link.Next.Shortest : link.Next.Longest, linkX = link.X, linkY = link.Y;
                Map.Shut shut = careful ? link.Next.Short : link.Next.Long;
                int arrive = time + Way(linkX - x, linkY - y) * Sub / pace;
                if (shut.Never) { Enter(next, arrive, 0, link.Cell); continue; }
                int at = tick + arrive / Sub, then = shore.Moment(at), opens = shore.UntilOpen(shut, cell, tick, begins);
                if (opens == 0) opens = _cycle;
                bool closed = shore.IsClosed(shut, cell, at, then);
                if (!closed && shore.UntilClosed(shut, cell, at, then) >= margin || closed && crawl) Enter(WindowOf(arrive, opens) * parts + next, arrive, 0, link.Cell);
                int wait = shore.UntilOpen(shut, cell, at, then) + 1;
                if (mustLeave == int.MaxValue || mustLeave >= wait + margin) Enter(WindowOf(arrive + wait * Sub, opens) * parts + next, arrive + wait * Sub, Waited, link.Cell);

                void Enter(int reached, int when, int waited, int by)
                {
                    if (when / Sub > _farthest) return;
                    ref Node note = ref _notes[reached];
                    if (note.Time <= when || note.Time != int.MaxValue && (note.Parent & Done) != 0) return;
                    (note.Time, note.Parent) = (when, state | waited);
                    _entry[reached].Time = by;
                    Push(when + Way(linkX - goalX, linkY - goalY) * Sub / speed, reached, false);
                }
            }
        }
        Opened += looked * Rough;
        _heapSize = 0;
        if (found < 0) return false;
        // The way back.
        _point.Clear(); _part.Clear(); _at.Clear(); _opens.Clear(); _over.Clear();
        for (int state = found; ; )
        {
            Node node = _notes[state];
            _point.Add(_entry[state].Time);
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Way(int dx, int dy) { dx = Math.Abs(dx); dy = Math.Abs(dy); return Math.Max(dx, dy) * 2000 + Math.Min(dx, dy) * 828; }

    private void Room(int points)
    {
        if (_pointX.Length < points) (_pointX, _pointY, _after, _gate, _slow) = (new int[points * 2], new int[points * 2], new int[points * 2], new int[points * 2], new long[points * 2]);
    }

    /// <summary>Pulls the way over the blocks tight, and works out for each leg how long the rest takes.</summary>
    private void Straighten()
    {
        (_, _, _, _, _, int goal, int tick, _, _) = _task;
        int legs = _legs = _point.Count, width = map.Width;
        Room(legs + 1);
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
            if (_opens[n] > 0) gate = Math.Max(gate, _opens[n] + Blocks.Slack * map.Clock.Slower * Sub + _after[n]);
        }
        Expected = Math.Max(gate, _after[0]) / Sub;
    }

    /// <summary>Marks the blocks along the way, and beside it, with the leg that they belong to.</summary>
    private void MarkStrip(Func<int, int> blockOf)
    {
        ClearStrip();
        Blocks blocks = map.Blocks!;
        for (int leg = 0; leg < _legs; leg++)
        {
            int block = blockOf(leg), x = block % blocks.Wide, y = block / blocks.Wide;
            for (int by = Math.Max(0, y - 1); by <= Math.Min(blocks.High - 1, y + 1); by++)
                for (int bx = Math.Max(0, x - 1); bx <= Math.Min(blocks.Wide - 1, x + 1); bx++)
                {
                    int near = by * blocks.Wide + bx;
                    Span<ushort> parts = _leg.AsSpan(near * Blocks.Most, Blocks.Most);
                    if (parts[0] == 0) _strip.Add(near);
                    else if (parts[0] + 8 <= leg) continue; // another bend of the way comes by here
                    parts.Fill((ushort)(leg + 1));
                }
        }
        for (int leg = _legs - 1; leg >= 0; leg--) _leg.AsSpan(blockOf(leg) * Blocks.Most, Blocks.Most).Fill((ushort)(leg + 1));
    }

    private bool? GoFar(int cells, List<Stop> path)
    {
        (int team, Tread tread, Mover mover, int speed, int start, int goal, int tick, int margin, bool crawl) = _task;
        int all = map.Cells, width = map.Width, goalX = goal <= Safety ? 0 : goal % width, goalY = goal <= Safety ? 0 : goal / width;
        Blocks blocks = map.Blocks!;
        ushort[]? mines = map.MineCost(team, mover);
        var shore = new Map.Shores(map, mover);
        var paces = new Map.Paces(map, tread, speed, _wades, _paces ??= new int[Map.Paces.Size]);
        int begins = shore.Moment(tick);
        bool walls = map.HasWalls || map.HasCranes;
        int straight = (int)(((long)Sub << 20) / Math.Max(1, (speed * blocks.Best[(int)tread] + 99) / 100));
        while (true)
        {
            while (_heapSize > 0 && _limit > 0)
            {
                if (cells-- <= 0) return null;
                if (_look == Look.Strip && (_heap[0] >> 32) / Sub > _late + (_late >> 2)) { _cut = true; break; }
                if (_joined && _heap[0] >> 32 > _detour) { Open(Look.Follow); continue; }
                int state = Pop();
                ref Node here = ref _notes[state];
                if ((here.Parent & Done) != 0) continue;
                here.Parent |= Done;
                Opened++;
                _limit--;
                int cell = CellOf(state, all), time = here.Time, now = time / Sub, moment = shore.Moment(tick + now);
                if (goal <= Safety ? IsHaven(team, mover, cell, goal, tick) : cell == goal)
                {
                    Trace(state, path);
                    Duration = now;
                    if (now <= _late || _look >= Look.Field) { _followed = _look == Look.Follow; return Finish(); }
                    // Much later than it looked from afar: the tide was faster. Perhaps there is a way that does not cut it so fine.
                    _best = now;
                    _followed = _look == Look.Follow;
                    _bestPath.Clear();
                    _bestPath.AddRange(path);
                    (_trail, _bestTrail) = (_bestTrail, _trail);
                    break;
                }
                if (_mayJoin && _look == Look.Follow && Join(state, time, shore, paces, mines, begins, straight)) continue;
                bool caught = shore.IsClosed(cell, tick + now, moment);
                if (caught && mover == Mover.Ship) continue;
                int mustLeave = caught ? 0 : shore.UntilClosed(cell, tick + now, moment), steps = map.StepsFrom(mover, cell), y = cell / width, x = cell - y * width, level = map.Clock.Level(tick + now);
                for (int n = 0; n < 8; n++)
                {
                    int way = !_mirror ? n : map.Plan.Facing ? _leftRight[n] : 7 - n;
                    if ((steps >> way & 1) == 0) continue;
                    int next = cell + _offset[way], nextX = x + _across[way], nextY = y + _down[way];
                    // How long the rest takes, and the time before which nobody gets there.
                    int rest, least = 0;
                    if (_look < Look.Field)
                    {
                        int leg = _leg[PartOf(nextX, nextY)] - 1;
                        if (leg < 0) continue;
                        if (_joined) leg = _legs - 1;
                        long slow = _joined ? straight : _slow[leg];
                        rest = (int)(Way(nextX - _pointX[leg + 1], nextY - _pointY[leg + 1]) * slow >> 20) + _after[leg + 1];
                        if (leg + 2 <= _legs) rest = Math.Min(rest, (int)(Way(nextX - _pointX[leg + 2], nextY - _pointY[leg + 2]) * slow >> 20) + _after[leg + 2]);
                        rest += rest * 10 >> 6; // better quickly than to the last second
                        least = _gate[leg];
                    }
                    else if (_look == Look.Field)
                    {
                        (int after, int last, int slow) = Known(PartOf(nextX, nextY));
                        if (after == int.MaxValue) continue;
                        int lastY = last / width;
                        rest = after + (int)(Way(nextX - last + lastY * width, nextY - lastY) * (long)slow >> 20);
                    }
                    else if (_look == Look.Plain) rest = (int)(Way(nextX - goalX, nextY - goalY) * (long)straight >> 20);
                    else if (map.RetreatTime(team, mover, speed, next) is < int.MaxValue and var retreat) rest = retreat * Sub;
                    else continue;
                    bool always = shore.NeverCloses(next);
                    if (always && _look != Look.Field && (_notes[next].Parent & Done) != 0) continue;
                    int arrive = time + paces.Step(next, IsAcross(way), tick + now, level);
                    if (walls) { int wall = WallTime(team, mover, cell, next, arrive - time); if (wall < 0) continue; arrive += wall; }
                    if (mines != null) arrive += mines[next] * Sub;
                    if (always) { ReachFar(state, next, arrive, 0, rest, least); continue; }
                    int at = tick + arrive / Sub, then = shore.Moment(at), opens = shore.UntilOpen(next, tick, begins);
                    if (opens == 0) opens = _cycle;
                    bool closed = shore.IsClosed(next, at, then);
                    if ((!closed && shore.UntilClosed(next, at, then) >= margin) || (closed && crawl)) ReachFar(state, WindowOf(arrive, opens) * all + next, arrive, 0, rest, least);
                    // Or stay here and enter when the neighbour next opens.
                    int wait = shore.UntilOpen(next, at, then) + 1;
                    if (mustLeave == int.MaxValue || mustLeave >= wait + margin) ReachFar(state, WindowOf(arrive + wait * Sub, opens) * all + next, arrive + wait * Sub, Waited, rest, least);
                }
            }
            // No way, or a late one. After the way of somebody else its own, and then everywhere.
            if (_look == Look.Follow && TryStrip(Look.Strip) || _look < Look.Careful && TryStrip(Look.Careful) || _look < Look.Stay && _cut && TryStrip(Look.Stay)) continue;
            if (_look < Look.Field) { LookEverywhere(); continue; }
            if (_best == int.MaxValue || _bestPath.Count == 0) { path.Clear(); return false; }
            Duration = _best;
            path.Clear();
            path.AddRange(_bestPath);
            (_trail, _bestTrail) = (_bestTrail, _trail);
            return Finish();
        }

        int PartOf(int x, int y)
        {
            int block = blocks.BlockAt(x, y);
            return block * Blocks.Most + Math.Min(Blocks.Most - 1, (int)_blocks[block].Of[Blocks.Inside(x, y)]);
        }

        bool Finish()
        {
            if ((!_followed || _otherKind) && _look != Look.Safety && path.Count > LeadFrom)
            {
                _lead = (team, tread, speed, _wades, start, goal, tick, Duration);
                _leadUntil = tick + LeadHolds;
                _leadBreaks = Breaks;
                Leads = true;
                _wayIsKnown = false;
                _leadWay.Clear();
                _leadWay.AddRange(_trail);
            }
            WaitOnSafeGround(team, mover, speed, start, tick, path);
            return true;
        }
    }

    private void ReachFar(int from, int state, int when, int waited, int rest, int least)
    {
        if (when / Sub > _farthest || _best < int.MaxValue && (when + rest) / Sub >= _best - _best / 16) return;
        ref Node note = ref _notes[state];
        if (note.Time <= when || (note.Parent & Done) != 0 && (_look != Look.Field || note.Time - when < Better)) return;
        (note.Time, note.Parent) = (when, from | waited);
        Push(Math.Max(when + rest, least + (rest >> 4)), state);
    }

    /// <summary>The way that led to a state.</summary>
    private void Trace(int state, List<Stop> path)
    {
        path.Clear();
        _trail.Clear();
        while (true)
        {
            Node node = _notes[state];
            int before = node.Parent & State, cell = state % map.Cells;
            bool waited = (node.Parent & Waited) != 0;
            _trail.Add((cell, node.Time, waited));
            if (before == state) break;
            path.Add(new Stop(cell, waited ? _task.Tick + node.Time / Sub : 0));
            state = before;
        }
        path.Reverse();
        _trail.Reverse();
    }

    private static readonly int[] _across = [-1, 0, 1, -1, 1, -1, 0, 1], _down = [-1, -1, -1, 0, 0, 1, 1, 1];
}
