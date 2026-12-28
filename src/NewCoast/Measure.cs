namespace TidebreakWars.NewCoast;

/// <summary>
/// The land as the rules will see it, just enough of it to say who gets where and how soon, all in whole numbers: closed times, steps, speeds and level ground are those of
/// src/Rules/Map.cs. The speeds stand here once more on purpose. If data/game/ground.csv changes, the coasts that people have saved must not change with it.
/// </summary>
internal sealed class Measure
{
    public const int Tank = 0, Hover = 1, Ship = 2;
    public const int Ebb = 0, Rising = 1, High = 2;
    public const int Never = int.MaxValue;
    private static readonly int[] Best = [325, 650, 400]; // mm for each tick
    private const int FloodAt = 3000, Wade = 1200, Draft = 1100, MaxStep = 1400, IceTop = 200;
    // In the order of Soil: percent for tracks and for hovercraft. 0: nobody gets in.
    private static readonly int[] Tracks = [90, 95, 75, 80, 90, 95, 100, 75, 70, 70, 90, 85, 90, 50, 65, 0, 40, 0, 90, 85, 40, 75, 0, 60, 45, 0], Hovers = [100, 100, 100, 100, 95, 100, 100, 85, 85, 100, 100, 100, 90, 0, 100, 60, 0, 0, 100, 100, 80, 70, 0, 100, 0, 0];

    public readonly int Wide, High_, Count;
    public readonly int[] Ground, Floor;
    public readonly Soil[] Kind;
    public readonly bool[] Deck, Level, Slope;
    private readonly byte[][] _steps = new byte[3][];

    public Measure(Raise land)
    {
        Grid g = land.G;
        (Wide, High_) = (g.MapWide / 2, g.MapHigh / 2);
        Count = Wide * High_;
        (Ground, Floor, Kind, Deck, Level, Slope) = (new int[Count], new int[Count], new Soil[Count], new bool[Count], new bool[Count], new bool[Count]);
        for (int n = 0; n < Count; n++)
        {
            int at = (n / Wide + Grid.Edge) * g.Wide + n % Wide + Grid.Edge;
            (Ground[n], Kind[n]) = (Exact.Floor(land.Height[at] * 1000 + 0.5), land.Kind[at]);
            Floor[n] = Kind[n] == Soil.Ice ? IceTop : Ground[n];
        }
        foreach (Span b in land.Bridges)
        {
            // As Bridge.Lay does it: whole mm, and a cell belongs to the road when its middle lies on it.
            int fx = Mm(b.From.X), fz = Mm(b.From.Z), tx = Mm(b.To.X), tz = Mm(b.To.Z);
            long wx = tx - fx, wz = tz - fz;
            int length = Math.Max(1, Root(wx * wx + wz * wz));
            for (int n = 0; n < Count; n++)
            {
                long dx = CentreX(n) - (fx + tx) / 2, dz = CentreZ(n) - (fz + tz) / 2;
                if (Math.Abs(dx) > 80_000 || Math.Abs(dz) > 80_000) continue;
                int along = (int)((dx * wx + dz * wz) / length), across = (int)((dz * wx - dx * wz) / length);
                if (Math.Abs(along) <= length / 2 && Math.Abs(across) <= Mm(b.Wide) / 2) { Deck[n] = true; Floor[n] = Mm(b.Deck); }
            }
        }
        for (int r = 1; r < High_ - 1; r++)
            for (int n = r * Wide + 1; n < (r + 1) * Wide - 1; n++)
            {
                Level[n] = Math.Abs(Floor[n + 1] - Floor[n - 1]) < 450 && Math.Abs(Floor[n + Wide] - Floor[n - Wide]) < 450;
                Slope[n] = (Math.Abs(Ground[n + 1] - Ground[n - 1]) >= 450 || Math.Abs(Ground[n + Wide] - Ground[n - Wide]) >= 450) && Ground[n] >= 1750 || Deck[n];
            }
        Parallel.For(0, 3, FindSteps);
    }

    public static int Mm(float metres) => Exact.Floor(metres * 1000 + 0.5);
    public static int CentreX(int n, int wide) => n % wide * 2000 + 1000;
    private int CentreX(int n) => n % Wide * 2000 + 1000;
    private int CentreZ(int n) => n / Wide * 2000 + 1000;
    public static int Root(long v) { long r = (long)Math.Sqrt(v); while (r * r > v) r--; while ((r + 1) * (r + 1) <= v) r++; return (int)r; }
    public int Cell(P p) => Math.Clamp(Exact.Floor(p.Z / 2), 0, High_ - 1) * Wide + Math.Clamp(Exact.Floor(p.X / 2), 0, Wide - 1);
    public P Place(int n) => new(n % Wide * 2 + 1, n / Wide * 2 + 1);
    /// <summary>The distance between two cells in m, rounded down.</summary>
    public int Apart(int a, int b) { int x = a % Wide - b % Wide, z = a / Wide - b / Wide; return Root(4L * (x * x + z * z)); }

    private static int Percent(int mover, Soil kind) => mover == Tank ? Tracks[(int)kind] : mover == Hover ? Hovers[(int)kind] : kind is Soil.House or Soil.Wall or Soil.Hedge or Soil.Mangrove or Soil.Reeds ? 0 : 100;
    public bool Barred(int mover, int n) => Percent(mover, Kind[n]) == 0;
    private bool EverOpen(int mover, int n) => mover == Hover || (mover == Tank ? Ground[n] >= -Wade || Kind[n] == Soil.Ice || Deck[n] : Ground[n] + Draft - 1 < FloodAt && !Deck[n]);
    /// <summary>Never under water that stops a tank.</summary>
    public bool Safe(int n) => Ground[n] + Wade >= FloodAt && Kind[n] != Soil.Ice || Deck[n];
    /// <summary>Always deep enough for a ship.</summary>
    public bool Deep(int n) => Ground[n] + Draft - 1 < 0 && Kind[n] != Soil.Ice && !Deck[n];

    /// <summary>What the sea closes at Ebb, in the middle of Rising, or at Flood.</summary>
    private bool Closed(int mover, int phase, int n)
    {
        int level = phase == Ebb ? 0 : phase == Rising ? FloodAt / 2 : FloodAt;
        bool frozen = Kind[n] == Soil.Ice && phase == Ebb;
        return mover switch { Hover => false, Tank => !Deck[n] && (Kind[n] == Soil.Ice ? !frozen : level - Ground[n] > Wade), _ => Deck[n] || frozen || level < Ground[n] + Draft };
    }

    /// <summary>Ticks to cross one cell, in sixteenths, straight.</summary>
    private int Cost(int mover, int phase, int n)
    {
        int best = Best[mover], percent = Math.Max(20, Percent(mover, Kind[n])), depth = (phase == Ebb ? 0 : phase == Rising ? FloodAt / 2 : FloodAt) - Ground[n], dry = best * percent / 100;
        bool frozen = Kind[n] == Soil.Ice && phase == Ebb;
        int speed = mover == Ship || Deck[n] ? best : mover == Hover ? depth > 0 && !frozen ? best : dry : frozen || depth <= 0 ? dry : depth <= Wade ? best * Math.Min(70, percent) / 100 : best / 4;
        return 32000 / speed;
    }

    private bool Can(int mover, bool ice, int a, int b)
    {
        if (Barred(mover, b) && !Barred(mover, a)) return false;
        return mover == Ship || Math.Abs(Floor[a] - Floor[b]) <= MaxStep || ice && mover != Tank && Math.Abs(Math.Max(0, Floor[a]) - Math.Max(0, Floor[b])) <= MaxStep;
    }

    private void FindSteps(int mover)
    {
        byte[] steps = _steps[mover] = new byte[Count];
        bool ice = Array.IndexOf(Kind, Soil.Ice) >= 0;
        var plain = new bool[Count];
        for (int n = 0; n < Count; n++) plain[n] = EverOpen(mover, n) && !Barred(mover, n);
        for (int r = 1; r < High_ - 1; r++)
            for (int n = r * Wide + 1; n < (r + 1) * Wide - 1; n++)
            {
                bool open = true;
                int least = int.MaxValue, most = int.MinValue;
                for (int row = n - Wide - 1; row < n + 2 * Wide - 1; row += Wide)
                    for (int k = row; k < row + 3; k++) { open &= plain[k]; least = Math.Min(least, Floor[k]); most = Math.Max(most, Floor[k]); }
                if (open && (mover == Ship || most - least <= MaxStep)) { steps[n] = 255; continue; }
                int bits = 0;
                for (int k = 0, bit = 1; k < 9; k++)
                {
                    if (k == 4) continue;
                    int dz = (k / 3 - 1) * Wide, dx = k % 3 - 1, to = n + dz + dx, a = n + dx, b = n + dz;
                    if (EverOpen(mover, to) && Can(mover, ice, n, to) && (dx == 0 || dz == 0 || Can(mover, ice, n, a) && Can(mover, ice, n, b) && Can(mover, ice, a, to) && Can(mover, ice, b, to))) bits |= bit;
                    bit <<= 1;
                }
                steps[n] = (byte)bits;
            }
    }

    private readonly Dictionary<(int, int), int[]> _costs = [];

    /// <summary>Gets the costs of a mover in a phase ready, 0 where it is closed. Before several searches ask for them side by side.</summary>
    public int[] Costs(int mover, int phase)
    {
        lock (_costs)
        {
            if (_costs.TryGetValue((mover, phase), out int[]? known)) return known;
            var cost = new int[Count];
            Parallel.For(0, High_, r => { for (int n = r * Wide; n < (r + 1) * Wide; n++) cost[n] = Closed(mover, phase, n) ? 0 : Cost(mover, phase, n); });
            return _costs[(mover, phase)] = cost;
        }
    }

    /// <summary>Sixteenths of a tick from a place to every cell, or Never. before: from where each cell was reached, for a trail.</summary>
    public int[] Drive(int mover, int phase, int from, int[]? before = null, int stop = -1, Func<int, bool>? shut = null)
    {
        int[] cost = Costs(mover, phase), time = new int[Count];
        byte[] steps = _steps[mover];
        Array.Fill(time, Never);
        if (before != null) Array.Fill(before, -1);
        const int ring = 1024;
        var first = new int[ring];
        Array.Fill(first, -1);
        int[] after = new int[8192], cell = new int[8192];
        int used = 1, free = -1, waiting = 1;
        (time[from], cell[0], after[0], first[0]) = (0, from, -1, 0);
        ReadOnlySpan<int> move = [-Wide - 1, -Wide, -Wide + 1, -1, 1, Wide - 1, Wide, Wide + 1];
        for (int now = 0; waiting > 0; now++)
        {
            int item = first[now & (ring - 1)];
            first[now & (ring - 1)] = -1;
            while (item >= 0)
            {
                int n = cell[item], next = after[item];
                (after[item], free) = (free, item);
                waiting--;
                item = next;
                if (time[n] != now) continue;
                if (n == stop) return time;
                int bits = steps[n];
                for (int k = 0; k < 8; k++)
                {
                    if ((bits >> k & 1) == 0) continue;
                    int to = n + move[k], price = cost[to];
                    if (price == 0) continue;
                    int then = now + (k is 1 or 3 or 4 or 6 ? price : price * 1414 / 1000);
                    if (then >= time[to] || shut != null && shut(to)) continue;
                    time[to] = then;
                    if (before != null) before[to] = n;
                    int place;
                    if (free >= 0) (place, free) = (free, after[free]);
                    else
                    {
                        if (used == after.Length) { Array.Resize(ref after, used * 2); Array.Resize(ref cell, used * 2); }
                        place = used++;
                    }
                    (cell[place], after[place], first[then & (ring - 1)]) = (to, first[then & (ring - 1)], place);
                    waiting++;
                }
            }
        }
        return time;
    }

    /// <summary>Seconds, for a time of Drive.</summary>
    public static float Seconds(int time) => time == Never ? float.PositiveInfinity : time / 320f;

    /// <summary>Where a square of `size` cells around a cell is good everywhere.</summary>
    public bool[] Whole(Func<int, bool> good, int size)
    {
        int[] sum = new int[(Wide + 1) * (High_ + 1)];
        for (int r = 0; r < High_; r++)
            for (int c = 0, line = 0; c < Wide; c++) { if (good(r * Wide + c)) line++; sum[(r + 1) * (Wide + 1) + c + 1] = sum[r * (Wide + 1) + c + 1] + line; }
        var whole = new bool[Count];
        int half = size / 2;
        for (int r = half; r + size - half <= High_; r++)
            for (int c = half; c + size - half <= Wide; c++)
            {
                int top = (r - half) * (Wide + 1), low = (r - half + size) * (Wide + 1), left = c - half, right = left + size;
                whole[r * Wide + c] = sum[low + right] - sum[low + left] - sum[top + right] + sum[top + left] == size * size;
            }
        return whole;
    }
}
