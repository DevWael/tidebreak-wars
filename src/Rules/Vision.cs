using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace TidebreakWars.Rules;

/// <summary>
/// What blocks a view, on a grid of 4 m. There is one rule, and a player can learn it: from an eye you see all ground
/// up to 3 m above that eye. Higher ground is a wall: you see neither what is on it nor what is behind it.
/// </summary>
public sealed class Sightlines
{
    public const int CellSize = 4000;               // mm
    /// <summary>The grid: a cell is y * Wide + x.</summary>
    public readonly int Wide, High, Cells;
    public readonly int Words;                      // a row of the grid, as bits
    public const int Farthest = 200_000;            // mm; nobody sees further
    public const int SeesUp = 3000;                 // mm above the eye
    /// <summary>The part of the grid that this map uses.</summary>
    public readonly int UsedWide, UsedHigh;
    internal const int Border = Farthest / CellSize;
    private readonly int _across;
    private const int Wall = int.MaxValue;

    // The cells around an eye, the nearest first. Each knows the one before it on the way out from the eye: when that one is closed, this one is too.
    internal static readonly (sbyte X, sbyte Y, ushort Before)[] Around;
    private readonly int[] _way; // for each of them, how far it is from the eye in Ground
    /// <summary>
    /// The same cells in the order in which a view goes out from the eye: behind each cell come all whose way leads over it, and Next is
    /// the first that comes after those. So when a cell is closed the view goes on there. Rank: its number among the nearest.
    /// </summary>
    internal static readonly (sbyte X, sbyte Y, ushort Rank, ushort Next)[] Tree;
    /// <summary>For each cell of the tree, how far it is from the eye in Ground.</summary>
    internal readonly int[] Way;
    private static readonly int[] _within = new int[Border + 1]; // how many of them lie within a number of cells

    /// <summary>Heights in mm with a border of walls, so that a view never has to ask where the map ends.</summary>
    internal readonly int[] Ground;
    /// <summary>The same without the trees. One sees into the edge of a wood, but not through it.</summary>
    internal readonly int[] Low;
    internal bool Wooded { get; private set; }
    private readonly int[] _smoke, _bare;
    /// <summary>Goes up when smoke comes or goes: every view that reaches there must be looked at again.</summary>
    internal int Version { get; private set; }
    private readonly (int X, int Y, int Far)[] _puffs = new (int, int, int)[64]; // where that was, the last ones
    private int _top;
    private int _smokes;

    static Sightlines()
    {
        var cells = new List<(int X, int Y)>();
        for (int y = -Border; y <= Border; y++)
            for (int x = -Border; x <= Border; x++)
                if (x * x + y * y <= Border * Border) cells.Add((x, y));
        cells = [.. cells.OrderBy(c => c.X * c.X + c.Y * c.Y).ThenBy(c => c.Y).ThenBy(c => c.X)];
        var place = new Dictionary<(int, int), int>();
        for (int n = 0; n < cells.Count; n++) place[cells[n]] = n;
        Around = [.. cells.Select(c => ((sbyte)c.X, (sbyte)c.Y, (ushort)place[Before(c.X, c.Y)]))];
        ILookup<int, int> behind = Enumerable.Range(1, cells.Count - 1).ToLookup(n => (int)Around[n].Before);
        Tree = new (sbyte, sbyte, ushort, ushort)[cells.Count];
        int next = 0;
        Grow(0);
        void Grow(int n)
        {
            int own = next++;
            foreach (int further in behind[n]) Grow(further);
            Tree[own] = (Around[n].X, Around[n].Y, (ushort)n, (ushort)next);
        }
        for (int reach = 0; reach <= Border; reach++) _within[reach] = cells.Count(c => c.X * c.X + c.Y * c.Y <= reach * reach);
    }

    // One step back towards the eye. It is the same for opposite directions, so both sides of a map see equally well.
    private static (int, int) Before(int x, int y)
    {
        int steps = Math.Max(Math.Abs(x), Math.Abs(y));
        return steps == 0 ? (0, 0) : (Nearest(x * (steps - 1), steps), Nearest(y * (steps - 1), steps));
        static int Nearest(int a, int b) => Math.Sign(a) * ((2 * Math.Abs(a) + b) / (2 * b));
    }

    public Sightlines(Map map)
    {
        (Wide, High) = (map.Width * Map.CellSize / CellSize, map.Height * Map.CellSize / CellSize);
        (Cells, Words, _across) = (Wide * High, (Wide + 63) / 64, Wide + 2 * Border);
        _way = [.. Around.Select(c => c.Y * _across + c.X)];
        Way = [.. Tree.Select(c => c.Y * _across + c.X)];
        int size = _across * (High + 2 * Border);
        (Ground, Low, _smoke) = (new int[size], new int[size], new int[size]);
        Array.Fill(Ground, Wall);
        Array.Fill(Low, Wall);
        _top = int.MinValue;
        const int fine = CellSize / Map.CellSize;
        (UsedWide, UsedHigh) = (map.Wide * Map.CellSize / CellSize, map.High * Map.CellSize / CellSize);
        for (int y = 0; y < UsedHigh; y++)
            for (int x = 0; x < UsedWide; x++)
            {
                long sum = 0, trees = 0;
                for (int n = 0; n < fine * fine; n++) {
                    int cell = (y * fine + n / fine) * map.Width + x * fine + n % fine;
                    sum += map.Floor[cell];
                    trees += GroundKind.All[map.Kind[cell]].Tall;
                }
                int height = HalfMetres((int)(sum / (fine * fine))), tall = HalfMetres((int)((sum + trees) / (fine * fine)));
                Low[At(x, y)] = height;
                Ground[At(x, y)] = tall;
                Wooded |= tall > height;
                _top = Math.Max(_top, tall);
            }
        _bare = [.. Ground];
        _highest = new int[((Wide >> Part) + 1) * ((High >> Part) + 1)];
    }

    /// <summary>Heights count in half metres, so that a small bump never decides who sees whom.</summary>
    internal static int HalfMetres(int height) => height < 0 ? (height - 499) / 500 * 500 : height / 500 * 500;

    internal int At(int x, int y) => (y + Border) * _across + x + Border;
    public int CellAt(int x, int y) => Math.Clamp(y / CellSize, 0, High - 1) * Wide + Math.Clamp(x / CellSize, 0, Wide - 1);
    internal static int Within(int reach) => _within[Math.Min(reach / CellSize, Border)];

    internal bool IsSmoke(int at) => _smoke[at] > 0;

    /// <summary>True when an eye that sees ground up to this height sees everything within its reach.</summary>
    internal bool IsOpen(int limit) => limit >= _top && _smokes == 0;

    // What somebody saw from a place. In a column the next one comes over the same cells, just as tall and with the same eyes, so he need not look again.
    internal struct Past { public int Cell, Limit, Reach, Version; public ulong[]? View; }
    private const int Pasts = 15; // as a power of two: an army that goes side by side steps on many places, and with an eighth of it most views were made anew. All together about 27 MB
    private readonly Past[] _past = new Past[1 << Pasts];
    internal ref Past PastAt(int cell, int limit, int reach) => ref _past[(uint)(cell * 73856093 ^ limit * 19349663 ^ reach * 83492791) * 2654435769u >> 32 - Pasts];

    private const int Part = 4; // 16 x 16 cells
    private readonly int[] _highest; // of each part of the grid, trees and smoke included. Found when it is first asked for, so also after loading
    private bool _highestIsKnown;

    private void FindHighest(int left, int top, int right, int bottom)
    {
        int wide = (Wide >> Part) + 1;
        for (int py = top >> Part; py <= bottom >> Part; py++)
            for (int px = left >> Part; px <= right >> Part; px++)
            {
                int most = int.MinValue;
                for (int y = py << Part; y < Math.Min(UsedHigh, py + 1 << Part); y++)
                    for (int x = px << Part; x < Math.Min(UsedWide, px + 1 << Part); x++) most = Math.Max(most, Ground[At(x, y)]);
                _highest[py * wide + px] = most;
            }
    }

    /// <summary>The same for an eye at a place: nothing is as high within so many cells around it.</summary>
    internal bool IsOpen(int limit, int cx, int cy, int cells)
    {
        if (!_highestIsKnown) FindHighest(0, 0, UsedWide - 1, UsedHigh - 1);
        _highestIsKnown = true;
        int wide = (Wide >> Part) + 1, right = Math.Min(UsedWide - 1, cx + cells) >> Part, bottom = Math.Min(UsedHigh - 1, cy + cells) >> Part;
        for (int y = Math.Max(0, cy - cells) >> Part; y <= bottom; y++)
            for (int x = Math.Max(0, cx - cells) >> Part; x <= right; x++) if (_highest[y * wide + x] > limit) return false;
        return true;
    }

    /// <summary>Whether no smoke has come or gone within so many cells around an eye since an earlier version: then it still sees the same.</summary>
    internal bool IsAsBefore(int version, int cell, int cells)
    {
        if (version == Version) return true;
        if (Version - version > _puffs.Length) return false;
        int cx = cell % Wide, cy = cell / Wide;
        for (int n = version; n < Version; n++)
        {
            (int x, int y, int far) = _puffs[n % _puffs.Length];
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= (cells + far) * (cells + far)) return false;
        }
        return true;
    }

    /// <summary>The ground of some cells of the map has another height now: a dune has come or gone. Everybody near it looks again.</summary>
    internal void Renew(Map map, IEnumerable<int> cells)
    {
        const int fine = CellSize / Map.CellSize;
        int[] changed = [.. cells.Select(c => c / map.Width / fine * Wide + c % map.Width / fine).Distinct()];
        if (changed.Length == 0) return;
        foreach (int place in changed)
        {
            (int x, int y) = (place % Wide, place / Wide);
            long sum = 0, trees = 0;
            for (int n = 0; n < fine * fine; n++)
            {
                int cell = (y * fine + n / fine) * map.Width + x * fine + n % fine;
                (sum, trees) = (sum + map.Floor[cell], trees + GroundKind.All[map.Kind[cell]].Tall);
            }
            int at = At(x, y);
            (Low[at], _bare[at]) = (HalfMetres((int)(sum / (fine * fine))), HalfMetres((int)((sum + trees) / (fine * fine))));
            Ground[at] = _smoke[at] > 0 ? Wall : _bare[at];
            _top = Math.Max(_top, _bare[at]);
        }
        foreach (IGrouping<(int, int), int> patch in changed.GroupBy(p => (p % Wide / 16, p / Wide / 16)))
        {
            int left = patch.Min(p => p % Wide), right = patch.Max(p => p % Wide), up = patch.Min(p => p / Wide), down = patch.Max(p => p / Wide);
            _puffs[Version++ % _puffs.Length] = ((left + right) / 2, (up + down) / 2, (right - left + down - up) / 2 + 1);
            if (_highestIsKnown) FindHighest(left, up, right, down);
        }
    }

    /// <summary>Smoke and fog banks: nobody sees into or through them. Take them away again with the same numbers.</summary>
    /// <param name="x">The middle, in mm.</param>
    public void Smoke(int x, int y, int radius, bool on)
    {
        int cell = CellAt(x, y), cx = cell % Wide, cy = cell / Wide, count = Within(radius);
        for (int n = 0; n < count; n++)
        {
            int at = At(cx, cy) + _way[n];
            _smoke[at] += on ? 1 : -1;
            Ground[at] = _smoke[at] > 0 ? Wall : _bare[at];
        }
        _smokes += on ? 1 : -1;
        int far = Math.Min(radius / CellSize, Border);
        _puffs[Version++ % _puffs.Length] = (cx, cy, far);
        if (_highestIsKnown) FindHighest(Math.Max(0, cx - far), Math.Max(0, cy - far), Math.Min(UsedWide - 1, cx + far), Math.Min(UsedHigh - 1, cy + far));
    }
}

/// <summary>
/// What one side sees now, and what it has seen before. Every eye keeps its own view as bits and only looks again when
/// it has moved or the water has lifted it, so a unit that stands still costs almost nothing.
/// </summary>
public sealed class Vision(Sightlines land)
{
    private readonly int Words = land.Words, Wide = land.Wide, High = land.High;

    private sealed class Eye
    {
        public bool Open;
        public int Cell = -1, Limit, Reach, Version, Top, Rows, Left, Span; // the view begins at row Top and word Left, and is so many words wide
        public ulong[] View = [];
    }

    // Most eyes belong to buildings and to those who wait. What they see together is kept, so only those who move are put together in each tick.
    private const int RestsAfter = 2 * Tide.TicksPerSecond, MostHoles = 6;
    private readonly ulong[] _rest = new ulong[land.High * land.Words];
    private (int Since, bool Rests)[] _calm = []; // for each eye: the tick in which it last saw something else, and whether its view is in _rest
    private readonly List<(int Top, int Rows, int Left, int Span)> _holes = []; // where one of them has looked away since the last Combine

    private readonly List<Eye> _eyes = []; // not saved: whoever stands somewhere looks again in the next tick, and a large match has some ten thousand of them
    private readonly List<(int Number, Eye Eye)> _lamps = []; // those of them that shine where nobody stands, and look only once
    private readonly ulong[] _seen = new ulong[land.High * land.Words], _found = new ulong[land.High * land.Words];
    private readonly int[] _left = new int[land.Cells];
    private bool _changed = true;           // an eye has moved, opened or closed since the last Combine

    /// <summary>One bit for each cell in sight now. A row is Sightlines.Words long.</summary>
    public ReadOnlySpan<ulong> Seen => _seen;
    /// <summary>One bit for each cell that was in sight at some time.</summary>
    public ReadOnlySpan<ulong> Found => _found;
    /// <summary>How often an eye had to look again. For measuring.</summary>
    public long Looks { get; private set; }

    public bool Sees(int x, int y) => Has(_seen, x, y);
    public bool Knows(int x, int y) => Has(_found, x, y);
    public bool SeesCell(int cell) => Has(_seen, cell);
    public bool KnowsCell(int cell) => Has(_found, cell);
    /// <summary>The tick at which this side last lost sight of a cell. Only useful for a cell it knows and does not see.</summary>
    public int LostSightAt(int cell) => _left[cell];

    // The same as with Sightlines.CellAt, without going over the number of the cell.
    private bool Has(ulong[] bits, int x, int y)
    {
        int cx = Math.Clamp(x / Sightlines.CellSize, 0, Wide - 1), cy = Math.Clamp(y / Sightlines.CellSize, 0, High - 1);
        return (bits[cy * Words + (cx >> 6)] >> cx & 1) != 0;
    }

    private bool Has(ulong[] bits, int cell) => (bits[cell / Wide * Words + cell % Wide / 64] >> cell % Wide % 64 & 1) != 0;

    /// <summary>Opens an eye, or moves it.</summary>
    /// <param name="eye">Any small number; the same one moves the same eye.</param>
    /// <param name="height">Height of the eye itself, in mm.</param>
    /// <param name="lamp">Nobody moves it again: it goes into a save as it is.</param>
    public void Look(int eye, int x, int y, int height, int reach, bool lamp = false)
    {
        while (_eyes.Count <= eye) _eyes.Add(new Eye());
        if (_calm.Length <= eye) Array.Resize(ref _calm, eye * 2 + 16);
        Eye e = _eyes[eye];
        if (lamp && !HasLamp(eye)) _lamps.Add((eye, e));
        int cell = land.CellAt(x, y), limit = Sightlines.HalfMetres(Math.Min(height, 1_000_000) + Sightlines.SeesUp);
        if (e.Cell == cell && e.Reach == reach && e.Version != land.Version && land.IsAsBefore(e.Version, cell, Math.Min(reach / Sightlines.CellSize, Sightlines.Border))) e.Version = land.Version;
        if (e.Open && e.Cell == cell && e.Limit == limit && e.Reach == reach && e.Version == land.Version) return;
        // Another height only matters when it lets the eye see over something, or no longer.
        bool same = e.Cell == cell && e.Reach == reach && e.Version == land.Version && land.IsOpen(e.Limit) && land.IsOpen(limit);
        _changed |= !same || !e.Open;
        (e.Open, e.Cell, e.Limit, e.Reach, e.Version) = (true, cell, limit, reach, land.Version);
        if (same) return;
        Wake(eye);
        LookAgain(e);
    }

    private bool HasLamp(int eye) { foreach ((int number, _) in _lamps) if (number == eye) return true; return false; }

    public void Close(int eye)
    {
        if (eye >= _eyes.Count || !_eyes[eye].Open) return;
        Wake(eye);
        _eyes[eye].Open = false;
        _changed = true;
    }

    private int _turns, _ownTurns; // how often all were put together, once saved and once not: they differ after loading

    /// <summary>After loading, the eyes are those of the fresh match into which it was loaded, and the lamps are not in their places. Call it before anything else in a tick.</summary>
    internal void FindLamps()
    {
        if (_turns != _ownTurns)
        {
            _ownTurns = _turns;
            _eyes.Clear();
            _holes.Clear();
            Array.Clear(_calm);
            Array.Clear(_rest);
            _changed = true;
        }
        foreach ((int number, Eye eye) in _lamps)
        {
            if (number < _eyes.Count && _eyes[number] == eye) continue;
            while (_eyes.Count <= number) _eyes.Add(new Eye());
            _eyes[number] = eye;
            _changed = true;
        }
    }

    private void Wake(int eye)
    {
        if (_calm.Length <= eye) return; // after loading nobody rests
        bool rested = _calm[eye].Rests;
        _calm[eye] = (int.MaxValue, false); // until Combine says which tick it is
        if (rested && _eyes[eye] is var e) _holes.Add((e.Top, e.Rows, e.Left, e.Span));
    }

    /// <summary>Finds out again what those who rest see together, where somebody has gone from them.</summary>
    private void FillHoles()
    {
        if (_holes.Count == 0) return;
        if (_holes.Count > MostHoles)
        {
            Array.Clear(_rest);
            for (int n = 0; n < _eyes.Count; n++) if (_calm[n].Rests) Add(_eyes[n], _rest);
        }
        else foreach ((int top, int rows, int left, int span) in _holes)
        {
            for (int row = top; row < top + rows; row++) Array.Clear(_rest, row * Words + left, span);
            for (int n = 0; n < _eyes.Count; n++)
            {
                if (!_calm[n].Rests) continue;
                Eye eye = _eyes[n];
                int first = Math.Max(top, eye.Top), last = Math.Min(top + rows, eye.Top + eye.Rows), from = Math.Max(left, eye.Left), to = Math.Min(left + span, eye.Left + eye.Span);
                for (int row = first; row < last && from < to; row++)
                    for (int word = from; word < to; word++) _rest[row * Words + word] |= eye.View[(row - eye.Top) * eye.Span + word - eye.Left];
            }
        }
        _holes.Clear();
    }

    private void LookAgain(Eye eye)
    {
        Looks++;
        int cx = eye.Cell % Wide, cy = eye.Cell / Wide, cells = Math.Min(eye.Reach / Sightlines.CellSize, Sightlines.Border);
        eye.Top = Math.Max(0, cy - cells);
        eye.Rows = Math.Min(land.UsedHigh - 1, cy + cells) - eye.Top + 1;
        eye.Left = Math.Max(0, cx - cells) / 64;
        int words = eye.Span = Math.Min(land.UsedWide - 1, cx + cells) / 64 - eye.Left + 1;
        if (eye.View.Length < eye.Rows * words) eye.View = new ulong[(2 * cells + 1) * Math.Min(Words, 2 * cells / 64 + 2)];
        Array.Clear(eye.View, 0, eye.Rows * words);
        if (land.IsOpen(eye.Limit) || land.IsOpen(eye.Limit, cx, cy, cells) || eye.Limit > TeamView.Tower + Sightlines.SeesUp) { FillCircle(eye, cx, cy, cells); return; }
        ref Sightlines.Past past = ref land.PastAt(eye.Cell, eye.Limit, eye.Reach);
        if (past.View != null && (past.Cell, past.Limit, past.Reach) == (eye.Cell, eye.Limit, eye.Reach) && land.IsAsBefore(past.Version, eye.Cell, cells)) { past.Version = land.Version; past.View.AsSpan(0, eye.Rows * words).CopyTo(eye.View); return; }
        int from = land.At(cx, cy), count = Sightlines.Within(eye.Reach), limit = eye.Limit;
        int groping = land.IsSmoke(from) ? Sightlines.Within(TeamView.SmokeSight) : 0; // a unit in the middle of smoke still sees who stands beside it
        int first = -eye.Top * words - eye.Left;
        eye.View[first + cy * words + cx / 64] |= 1UL << cx % 64;
        // This is asked for some hundred million cells in a match, so nobody asks whether a list is long enough: they were all made for this one.
        ref var tree = ref MemoryMarshal.GetArrayDataReference(Sightlines.Tree);
        ref int ways = ref MemoryMarshal.GetArrayDataReference(land.Way), heights = ref MemoryMarshal.GetArrayDataReference(land.Ground), low = ref MemoryMarshal.GetArrayDataReference(land.Low);
        ref ulong bits = ref MemoryMarshal.GetArrayDataReference(eye.View);
        int all = Sightlines.Tree.Length, near = land.Wooded ? Sightlines.Within(TeamView.WoodSight) : 0;
        for (int n = 1; n < all;)
        {
            ref var next = ref Unsafe.Add(ref tree, n);
            int rank = next.Rank;
            if (rank >= count) { n = next.Next; continue; }
            int at = from + Unsafe.Add(ref ways, n);
            bool further = Unsafe.Add(ref heights, at) <= limit;
            if (!further)
            {
                // Smoke stops the view, and trees do like a wall. But the first trees are seen, and from inside a wood one sees a little way.
                if (Unsafe.Add(ref low, at) > limit || rank >= groping && (!land.Wooded || land.IsSmoke(at))) { n = next.Next; continue; }
                further = rank < near || !land.Wooded;
            }
            int x = cx + next.X;
            Unsafe.Add(ref bits, first + (cy + next.Y) * words + (x >> 6)) |= 1UL << x;
            n = further ? n + 1 : next.Next;
        }
        if (past.View == null || past.View.Length < eye.Rows * words) past.View = new ulong[eye.Rows * words];
        eye.View.AsSpan(0, eye.Rows * words).CopyTo(past.View);
        (past.Cell, past.Limit, past.Reach, past.Version) = (eye.Cell, eye.Limit, eye.Reach, land.Version);
    }

    private void FillCircle(Eye eye, int cx, int cy, int cells)
    {
        for (int row = 0; row < eye.Rows; row++)
        {
            int dy = eye.Top + row - cy, half = Numbers.Sqrt(cells * cells - dy * dy);
            int left = Math.Max(0, cx - half), right = Math.Min(land.UsedWide - 1, cx + half);
            for (int word = left / 64; word <= right / 64; word++)
            {
                int first = Math.Max(left - word * 64, 0), last = Math.Min(right - word * 64, 63);
                eye.View[row * eye.Span + word - eye.Left] = ulong.MaxValue << first & ulong.MaxValue >> 63 - last;
            }
        }
    }

    /// <summary>A view is only a few words wide. It lies on the map as a whole: see LookAgain.</summary>
    private void Add(Eye eye, Span<ulong> map)
    {
        ref ulong from = ref MemoryMarshal.GetArrayDataReference(eye.View);
        ref ulong to = ref Unsafe.Add(ref MemoryMarshal.GetReference(map), eye.Top * Words + eye.Left);
        int rows = eye.Rows, span = eye.Span, words = Words;
        if (span == 2)
        {
            // Nearly all of them. Both words of a row at once.
            for (int row = 0; row < rows; row++)
            {
                (Vector128.LoadUnsafe(ref to) | Vector128.LoadUnsafe(ref from)).StoreUnsafe(ref to);
                from = ref Unsafe.Add(ref from, 2);
                to = ref Unsafe.Add(ref to, words);
            }
            return;
        }
        for (int row = 0; row < rows; row++)
        {
            Unsafe.Add(ref to, 0) |= from;
            if (span > 1) Unsafe.Add(ref to, 1) |= Unsafe.Add(ref from, 1);
            for (int n = 2; n < span; n++) Unsafe.Add(ref to, n) |= Unsafe.Add(ref from, n);
            from = ref Unsafe.Add(ref from, span);
            to = ref Unsafe.Add(ref to, words);
        }
    }

    /// <summary>Puts all open eyes together. Call it once after the eyes have moved.</summary>
    [SkipLocalsInit] // the list on the stack is filled once and not twice: 128 kB on a large map, for each team
    public void Combine(int tick)
    {
        _turns++;
        _ownTurns++;
        if (!_changed) return;
        _changed = false;
        if (_calm.Length < _eyes.Count) Array.Resize(ref _calm, _eyes.Count);
        FillHoles();
        for (int n = 0; n < _eyes.Count; n++)
        {
            if (_calm[n].Rests || !_eyes[n].Open) continue;
            if (_calm[n].Since > tick) _calm[n].Since = tick;
            else if (tick - _calm[n].Since >= RestsAfter) { _calm[n].Rests = true; Add(_eyes[n], _rest); }
        }
        Span<ulong> now = stackalloc ulong[High * Words];
        _rest.CopyTo(now);
        for (int n = 0; n < _eyes.Count; n++) if (_eyes[n].Open && !_calm[n].Rests) Add(_eyes[n], now);
        // Most rows are as they were, and what is seen was found before.
        for (int row = 0; row < now.Length; row += Words)
        {
            if (now.Slice(row, Words).SequenceEqual(_seen.AsSpan(row, Words))) continue;
            for (int n = row; n < row + Words; n++)
            {
                for (ulong lost = _seen[n] & ~now[n]; lost != 0; lost &= lost - 1)
                    _left[n / Words * Wide + n % Words * 64 + System.Numerics.BitOperations.TrailingZeroCount(lost)] = tick;
                _seen[n] = now[n];
                _found[n] |= now[n];
            }
        }
    }

    /// <summary>The whole map counts as seen before, for a match with a known map.</summary>
    public void KnowAll()
    {
        for (int cell = 0; cell < land.Cells; cell++) _found[cell / Wide * Words + cell % Wide / 64] |= 1UL << cell % Wide % 64;
    }

    /// <summary>The share of the map that was ever seen, in percent.</summary>
    public int KnownPercent
    {
        get
        {
            int count = 0;
            foreach (ulong part in _found) count += System.Numerics.BitOperations.PopCount(part);
            return Math.Min(100, count * 100 / (land.UsedWide * land.UsedHigh));
        }
    }
}
