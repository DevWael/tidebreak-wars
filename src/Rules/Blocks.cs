namespace TidebreakWars.Rules;

/// <summary>
/// A large map in blocks of 16 x 16 cells, for the first and rough look for a way. A block falls into parts: cells that are
/// joined inside the block, and that the tide opens and closes at about the same time. Links say from which part one gets
/// into which other one. It follows from the map alone and is kept right when a building or a bridge comes or goes.
/// </summary>
internal sealed class Blocks
{
    public const int Shift = 4, Size = 1 << Shift;
    /// <summary>Parts of one block, at most. What is more goes into the last one: too many small holes to tell them apart.</summary>
    public const int Most = 32;
    private const int Bands = 6;                    // that ground which the tide closes is divided into, by when it does
    /// <summary>Ticks of the normal tide between the first and the last cell of a part to open.</summary>
    public const int Slack = (Tide.FloodAt - Tide.RisingAt) / Bands;
    private const byte None = 255;

    /// <param name="Cell">A cell that speaks for the part: how fast one gets on there.</param>
    /// <param name="Longest">The cell that the tide leaves open for the longest time.</param>
    /// <param name="Shortest">And the one for the shortest.</param>
    /// <param name="Long">When the sea closes those two. The searches ask for it some million times, and in the tables of the map each cell lies somewhere else.</param>
    /// <param name="One">The ground at the first two: one goes over whichever is quicker at the moment.</param>
    public readonly record struct Part(int Cell, int Longest, int Shortest, Map.Shut Long, Map.Shut Short, Map.Footground One = default, Map.Footground Two = default);

    /// <param name="From">The part of this block that it leaves.</param>
    /// <param name="Block">Where it leads to, and the part there.</param>
    /// <param name="Cell">The first cell on the other side, in the middle of all of them.</param>
    /// <param name="Left">The corners of the ground on which one can get across.</param>
    /// <param name="X">Where that cell is.</param>
    /// <param name="Next">The part it leads to, so that nobody has to go there for it.</param>
    public readonly record struct Link(byte From, byte To, int Block, int Cell, short Left, short Top, short Right, short Bottom, short X = 0, short Y = 0, Part Next = default);

    /// <summary>A block is never changed, only replaced: the screen asks for ways while a match goes on.</summary>
    /// <param name="Of">The part of each cell of the block, or None.</param>
    /// <param name="First">Where the links of each part begin in the list.</param>
    public sealed record Block(byte[] Of, Part[] Parts, Link[] Links, int[] First);

    private readonly Map _map;
    public readonly int Wide, High, Count;
    /// <summary>For each tread the best ground of this map, in percent.</summary>
    public readonly int[] Best = new int[5];
    private readonly Block[][] _blocks = new Block[4][]; // for each mover: land, hover, ship, foot
    private static readonly byte[] _open = new byte[Size * Size]; // most blocks are one part

    public Blocks(Map map)
    {
        _map = map;
        (Wide, High) = ((map.Width + Size - 1) >> Shift, (map.Height + Size - 1) >> Shift);
        Count = Wide * High;
        for (int tread = 0; tread < Best.Length; tread++)
        {
            Best[tread] = tread is (int)Tread.Keel or (int)Tread.Hover || map.Bridges.Length > 0 ? 100 : 0;
            foreach (byte kind in map.Kind.Distinct()) Best[tread] = Math.Max(Best[tread], Math.Min(100, GroundKind.All[kind].Speed[tread]));
        }
        // Each lane has lists for working of its own, so it does not matter which one is done first.
        Parallel.For(0, 4, lane =>
        {
            var worker = new Blocks(map, Wide, High, Count) { _blocks = { [lane] = _blocks[lane] = new Block[Count] } };
            for (int block = 0; block < Count; block++) worker.FindParts(lane, block);
            for (int block = 0; block < Count; block++) worker.FindLinks(lane, block);
        });
    }

    private Blocks(Map map, int wide, int high, int count) => (_map, Wide, High, Count) = (map, wide, high, count);

    /// <summary>The same for another match on the same land. A block is only replaced and never changed, so both can use it.</summary>
    public Blocks(Map map, Blocks like)
    {
        (_map, Wide, High, Count, Best) = (map, like.Wide, like.High, like.Count, [.. like.Best]);
        for (int lane = 0; lane < 4; lane++) _blocks[lane] = [.. like._blocks[lane]];
    }

    public static int Lane(Mover mover) => mover switch { Mover.Land => 0, Mover.Hover => 1, Mover.Ship => 2, _ => 3 };
    private static Mover MoverOf(int lane) => lane switch { 0 => Mover.Land, 1 => Mover.Hover, 2 => Mover.Ship, _ => Mover.Foot };

    public Block[] For(Mover mover) => _blocks[Lane(mover)];
    public int BlockAt(int x, int y) => (y >> Shift) * Wide + (x >> Shift);
    public static int Inside(int x, int y) => (y & Size - 1) << Shift | x & Size - 1;

    /// <summary>A link with only what PathFinder.Measure reads. The links themselves are six times as large, and it goes through all of the map.</summary>
    public readonly record struct Near(int Part, int Cell, short X, short Y);
    /// <summary>The same for a block. It is made when somebody first asks, and again when the block was replaced.</summary>
    private sealed record Sketch(Block Of, Near[] Near);
    private readonly Sketch?[][] _sketches = new Sketch?[4][];

    /// <summary>The links of a block in the same order, short.</summary>
    public Near[] NearOf(int lane, int block, Block now)
    {
        Sketch?[] all = Volatile.Read(ref _sketches[lane]) ?? (_sketches[lane] = new Sketch?[Count]);
        if (all[block] is { } known && ReferenceEquals(known.Of, now)) return known.Near;
        var near = new Near[now.Links.Length];
        for (int n = 0; n < near.Length; n++) if (now.Links[n] is var link) near[n] = new Near(link.Block * Most + link.To, link.Cell, link.X, link.Y);
        all[block] = new Sketch(now, near);
        return near;
    }

    /// <summary>How far each part is from a goal, as PathFinder.Measure has found it: its number and the row of the table.</summary>
    public sealed record Distances(int Version, (int Part, int Left, int Last, int Slow)[] Rows);
    // For ships, which are as quick at every tide: by the goal and the speed.
    private readonly Dictionary<(int Goal, int Speed), Distances> _measured = [];

    public Distances? Known(int goal, int speed)
    {
        lock (_measured) return _measured.TryGetValue((goal, speed), out Distances? known) && known.Version == _version[ShipLane] ? known : null;
    }

    public void Keep(int goal, int speed, (int, int, int, int)[] rows)
    {
        lock (_measured)
        {
            if (_measured.Count >= 64) _measured.Clear();
            _measured[(goal, speed)] = new Distances(_version[ShipLane], rows);
        }
    }

    /// <summary>Which parts of a lane hang together.</summary>
    /// <param name="Version">Of the blocks for which it is true.</param>
    /// <param name="Of">For each part the number of those that it belongs to.</param>
    /// <param name="Size">And how many parts those are.</param>
    private sealed record Joined(int Version, int[] Of, int[] Size);
    private readonly Joined?[] _joined = new Joined?[4];

    /// <summary>Whether one can get from one part to another when the sea lets him.</summary>
    /// <param name="all">How many parts one can get to from there, with itself.</param>
    public bool Joins(Mover mover, int from, int to, out int all)
    {
        int lane = Lane(mover);
        if (_joined[lane] is not { } joined || joined.Version != _version[lane]) _joined[lane] = joined = Join(lane);
        int mine = joined.Of[from];
        all = joined.Size[mine];
        return to < 0 || joined.Of[to] == mine;
    }

    // Every step can be taken in both directions, see Map.CanStep. So whoever can be reached can also get back, and one walk through all finds them.
    private Joined Join(int lane)
    {
        Block[] blocks = _blocks[lane];
        var of = new int[Count * Most];
        List<int> size = [0], row = [];
        for (int start = 0; start < of.Length; start++)
        {
            if (of[start] != 0 || start % Most >= blocks[start / Most].Parts.Length) continue;
            row.Clear();
            row.Add(start);
            of[start] = size.Count;
            for (int n = 0; n < row.Count; n++)
            {
                Block here = blocks[row[n] / Most];
                int number = row[n] % Most;
                foreach (ref readonly Link link in here.Links.AsSpan(here.First[number]..here.First[number + 1]))
                {
                    int next = link.Block * Most + link.To;
                    if (of[next] != 0) continue;
                    of[next] = size.Count;
                    row.Add(next);
                }
            }
            size.Add(row.Count);
        }
        return new Joined(_version[lane], of, [.. size]);
    }

    private const int ShipLane = 2;
    private readonly int[] _version = new int[4]; // for each lane

    /// <summary>Goes up when the ground changes for those who move like this. Whoever searches meanwhile has to begin again. A house on land is nothing to a ship.</summary>
    public int VersionFor(Mover mover) => _version[Lane(mover)];

    /// <summary>The ground of these cells has changed.</summary>
    /// <param name="steps">For each lane whether a step has changed. Where none has, and the blocks come out as they were, nothing has changed for it.</param>
    public void Renew(int left, int top, int right, int bottom, ReadOnlySpan<bool> steps)
    {
        (left, top, right, bottom) = (Math.Max(0, left) >> Shift, Math.Max(0, top) >> Shift, Math.Min(_map.Width - 1, right) >> Shift, Math.Min(_map.Height - 1, bottom) >> Shift);
        (int west, int north, int east, int south) = (Math.Max(0, left - 1), Math.Max(0, top - 1), Math.Min(Wide - 1, right + 1), Math.Min(High - 1, bottom + 1));
        for (int lane = 0; lane < 4; lane++)
        {
            Block[] blocks = _blocks[lane];
            _before.Clear();
            for (int y = north; y <= south; y++) for (int x = west; x <= east; x++) _before.Add(blocks[y * Wide + x]);
            for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++) FindParts(lane, y * Wide + x);
            for (int y = north; y <= south; y++) for (int x = west; x <= east; x++) FindLinks(lane, y * Wide + x);
            bool changed = steps[lane];
            int at = 0;
            for (int y = north; y <= south && !changed; y++) for (int x = west; x <= east && !changed; x++) changed = !IsSame(_before[at++], blocks[y * Wide + x]);
            if (changed) _version[lane]++;
        }
        _before.Clear();

        static bool IsSame(Block a, Block b) => a.Of.AsSpan().SequenceEqual(b.Of) && a.Parts.AsSpan().SequenceEqual(b.Parts) && a.Links.AsSpan().SequenceEqual(b.Links) && a.First.AsSpan().SequenceEqual(b.First);
    }
    private readonly List<Block> _before = [];

    /// <summary>Cells of one part have the same number: when the tide closes them, or how wet they are for those whom it does not stop.</summary>
    private int BandOf(int lane, int cell)
    {
        Mover mover = lane == 2 ? Mover.Ship : Mover.Land;
        if (_map.NeverCloses(mover, cell)) return 0;
        if (!_map.EverOpen(mover, cell)) return 1;
        if (lane is 1 or 3) return 2;
        int turn = (lane == 0 ? _map.UntilClosed(mover, cell, 0) : _map.UntilOpen(mover, cell, 0)) / _map.Clock.Slower;
        return 3 + Math.Clamp((turn - Tide.RisingAt) / Slack, 0, Bands - 1) + (_map.IsIce(cell) ? Bands : 0);
    }

    private readonly int[] _band = new int[Size * Size];
    private readonly List<int> _cells = [];
    private readonly int[] _kinds = new int[256];

    private void FindParts(int lane, int block)
    {
        Mover mover = MoverOf(lane);
        int left = block % Wide * Size, top = block / Wide * Size, wide = _map.Width;
        bool even = true;
        for (int n = 0; n < _band.Length; n++)
        {
            int x = left + (n & Size - 1), y = top + (n >> Shift), cell = y * wide + x;
            _band[n] = x >= wide || y >= _map.Height || !_map.EverOpen(mover, cell) || _map.IsBlocked(cell) || _map.IsBarred(mover, cell) ? -1 : BandOf(lane, cell);
            even &= _band[n] >= 0 && _band[n] == _band[0] && _map.StepsFrom(mover, cell) == 0xFF;
        }
        var parts = new List<Part>();
        byte[] of = _open;
        if (even)
        {
            _cells.Clear();
            for (int n = 0; n < _band.Length; n++) _cells.Add((top + (n >> Shift)) * wide + left + (n & Size - 1));
            parts.Add(Speaker(mover));
        }
        else
        {
            of = new byte[Size * Size];
            Array.Fill(of, None);
            for (int start = 0; start < _band.Length; start++)
            {
                if (_band[start] < 0 || of[start] != None) continue;
                byte part = (byte)Math.Min(parts.Count, Most - 1);
                _cells.Clear();
                of[start] = part;
                _cells.Add((top + (start >> Shift)) * wide + left + (start & Size - 1));
                for (int next = 0; next < _cells.Count; next++)
                {
                    int cell = _cells[next], steps = _map.StepsFrom(mover, cell), x = cell % wide - left, y = cell / wide - top;
                    if ((steps & 1 << 1) != 0) Visit(x, y - 1);
                    if ((steps & 1 << 3) != 0) Visit(x - 1, y);
                    if ((steps & 1 << 4) != 0) Visit(x + 1, y);
                    if ((steps & 1 << 6) != 0) Visit(x, y + 1);
                }
                if (parts.Count < Most) parts.Add(Speaker(mover));
                void Visit(int x, int y)
                {
                    if ((x | y) < 0 || x >= Size || y >= Size) return;
                    int n = y << Shift | x;
                    if (of[n] != None || _band[n] != _band[start]) return;
                    of[n] = part;
                    _cells.Add((top + y) * wide + left + x);
                }
            }
        }
        _blocks[lane][block] = new Block(of, [.. parts], [], []);
    }

    /// <summary>Of the ground that there is most of, the cell of middle height.</summary>
    private Part Speaker(Mover mover)
    {
        Array.Clear(_kinds);
        foreach (int cell in _cells) _kinds[_map.Kind[cell]]++;
        int most = 0;
        for (int kind = 1; kind < _kinds.Length; kind++) if (_kinds[kind] > _kinds[most]) most = kind;
        // The middle one without sorting: the cell nearest to the mean.
        long sum = 0;
        foreach (int cell in _cells) if (_map.Kind[cell] == most) sum += _map.Ground[cell];
        int mean = (int)(sum / _kinds[most]), best = -1;
        foreach (int cell in _cells) if (_map.Kind[cell] == most && (best < 0 || Math.Abs(_map.Ground[cell] - mean) < Math.Abs(_map.Ground[best] - mean))) best = cell;
        (int longest, int shortest) = (_cells[0], _cells[0]);
        if (_band[(best / _map.Width & Size - 1) << Shift | best % _map.Width & Size - 1] > 1)
            foreach (int cell in _cells)
            {
                int shut = Shut(cell);
                if (shut < Shut(longest)) longest = cell;
                if (shut > Shut(shortest)) shortest = cell;
            }
        return new Part(best, longest, shortest, _map.ShutAt(mover, longest), _map.ShutAt(mover, shortest), _map.GroundAt(best), _map.GroundAt(longest));

        int Shut(int cell) => _map.NeverCloses(mover, cell) ? 0 : (_map.UntilOpen(mover, cell, 0) - _map.UntilClosed(mover, cell, 0) + _map.Clock.Cycle) % _map.Clock.Cycle;
    }

    private readonly List<Link> _links = [];
    private readonly Link[] _whole = new Link[1];

    private void FindLinks(int lane, int block)
    {
        Mover mover = MoverOf(lane);
        Block here = _blocks[lane][block];
        int left = block % Wide * Size, top = block / Wide * Size, wide = _map.Width;
        _links.Clear();
        bool one = here.Parts.Length == 1;
        for (int n = 0; n < Size * Size; n++)
        {
            byte from = here.Of[n];
            int inX = n & Size - 1, inY = n >> Shift;
            if (from == None || one && inX > 0 && inX < Size - 1 && inY > 0 && inY < Size - 1) continue;
            int x = left + inX, y = top + inY, steps = _map.StepsFrom(mover, y * wide + x);
            if ((steps & 1 << 1) != 0) Meet(from, x, y - 1);
            if ((steps & 1 << 3) != 0) Meet(from, x - 1, y);
            if ((steps & 1 << 4) != 0) Meet(from, x + 1, y);
            if ((steps & 1 << 6) != 0) Meet(from, x, y + 1);
        }
        // For each of them the crossing that is nearest to the middle.
        var links = new Link[_links.Count];
        var first = new int[here.Parts.Length + 1];
        int at = 0;
        for (int part = 0; part < here.Parts.Length; part++)
        {
            first[part] = at;
            foreach (Link link in _links) if (link.From == part)
                {
                    int cell = Middle(lane, mover, block, link);
                    Part[] there = _blocks[lane][link.Block].Parts;
                    links[at++] = link with { Cell = cell, X = (short)(cell % wide), Y = (short)(cell / wide), Next = link.To < there.Length ? there[link.To] : default };
                }
        }
        first[^1] = at;
        _blocks[lane][block] = here with { Links = links, First = first };

        void Meet(byte from, int x, int y)
        {
            int there = BlockAt(x, y);
            byte to = _blocks[lane][there].Of[Inside(x, y)];
            if (to == None || there == block && to == from) return;
            for (int n = 0; n < _links.Count; n++)
            {
                Link link = _links[n];
                if (link.From != from || link.To != to || link.Block != there) continue;
                _links[n] = link with { Left = (short)Math.Min(link.Left, x), Top = (short)Math.Min(link.Top, y), Right = (short)Math.Max(link.Right, x), Bottom = (short)Math.Max(link.Bottom, y) };
                return;
            }
            _links.Add(new Link(from, to, there, y * wide + x, (short)x, (short)y, (short)x, (short)y));
        }
    }

    private int Middle(int lane, Mover mover, int block, Link link)
    {
        int x = (link.Left + link.Right) / 2, y = (link.Top + link.Bottom) / 2, best = link.Cell, least = int.MaxValue;
        for (int cy = link.Top; cy <= link.Bottom; cy++)
            for (int cx = link.Left; cx <= link.Right; cx++)
            {
                int far = Math.Abs(cx - x) + Math.Abs(cy - y);
                if (far >= least || _blocks[lane][link.Block].Of[Inside(cx, cy)] != link.To) continue;
                int cell = cy * _map.Width + cx, steps = _map.StepsFrom(mover, cell);
                if ((steps & 1 << 1) != 0 && Is(cx, cy - 1) || (steps & 1 << 3) != 0 && Is(cx - 1, cy) || (steps & 1 << 4) != 0 && Is(cx + 1, cy) || (steps & 1 << 6) != 0 && Is(cx, cy + 1)) (best, least) = (cell, far);
            }
        return best;
        bool Is(int cx, int cy) => BlockAt(cx, cy) == block && _blocks[lane][block].Of[Inside(cx, cy)] == link.From;
    }
}
