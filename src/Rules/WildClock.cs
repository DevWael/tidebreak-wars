namespace TidebreakWars.Rules;

/// <summary>What the land does once in a match: when, where, and what is left of it. All of it is known when the match begins, and nothing in here changes.</summary>
public sealed class Upheaval
{
    public required WildKind Kind { get; init; }
    /// <summary>The number of its place in the plan of the map.</summary>
    public required int Place { get; init; }
    /// <summary>The tick from which everybody is told, the one in which it begins, and the one in which it is over and the ground carries again.</summary>
    public required int Told { get; init; }
    public required int From { get; init; }
    public required int Until { get; init; }
    /// <summary>Until when it is dangerous there.</summary>
    public required int DangerUntil { get; init; }
    /// <summary>Until when the worst of it lasts: until a volcano throws no more rocks.</summary>
    public int WorstUntil => Kind == WildKind.Volcano ? From + WildPlan.Rocks * Tide.TicksPerSecond : DangerUntil;
    /// <summary>The middle of it, in mm.</summary>
    public required int X { get; init; }
    public required int Y { get; init; }
    public required int Reach { get; init; }
    /// <summary>How far beside Line it is dangerous, in mm.</summary>
    public required int Beside { get; init; }
    /// <summary>The way of what moves: x and y in mm, and the tick after From in which it is there.</summary>
    public (int X, int Y, int Tick)[] Way { get; init; } = [];
    /// <summary>The line beside which it is dangerous too, in mm: x, y, x, y...</summary>
    public required int[] Line { get; init; }
    /// <summary>The cells whose ground changes, in the order in which that happens; when, in ticks after From; and how high they are afterwards, in mm.</summary>
    public required int[] Cells { get; init; }
    public required int[] When { get; init; }
    public required int[] Tops { get; init; }
    /// <summary>Where rocks come down and when, in the order of the ticks.</summary>
    public required Hit[] Rocks { get; init; }

    /// <summary>When a cell is reached, in ticks after From.</summary>
    public IReadOnlyDictionary<int, int> Reached => _reached ??= Enumerable.Range(0, Cells.Length).ToDictionary(n => Cells[n], n => When[n]);
    private Dictionary<int, int>? _reached;

    /// <summary>How far a place is from the danger, in mm. 0 or less: in it.</summary>
    public int FromDanger(int x, int y) => FromDanger(x, y, X, Y, Reach, Line, Beside);

    internal static int FromDanger(int x, int y, int middleX, int middleY, int reach, int[] line, int beside)
    {
        long least = Numbers.Sqrt((long)(x - middleX) * (x - middleX) + (long)(y - middleY) * (y - middleY)) - reach;
        for (int n = 0; n + 3 < line.Length; n += 2) least = Math.Min(least, WildClock.FromLine(x, y, line[n], line[n + 1], line[n + 2], line[n + 3]).Far - (long)beside);
        return (int)least;
    }

    /// <summary>Where that which moves is at a tick, in mm.</summary>
    public (int X, int Y) At(int tick)
    {
        int since = Math.Clamp(tick - From, 0, Way[^1].Tick), n = 0;
        while (n + 2 < Way.Length && Way[n + 1].Tick < since) n++;
        long part = since - Way[n].Tick, all = Math.Max(1, Way[n + 1].Tick - Way[n].Tick);
        return ((int)(Way[n].X + (Way[n + 1].X - Way[n].X) * part / all), (int)(Way[n].Y + (Way[n + 1].Y - Way[n].Y) * part / all));
    }

    /// <summary>The ship without a crew: where its bow is at a tick, and its stern, in mm. Where the way turns it cuts the corner.</summary>
    public (int BowX, int BowY, int SternX, int SternY) Hull(int tick)
    {
        (int x, int y) = At(tick);
        const long whole = WildPlan.HullLong * 1000L;
        int since = Math.Clamp(tick - From, 0, Way[^1].Tick);
        // Back along its way until its length is used up. Before its first bend it lies straight behind it.
        long left = whole;
        (int bx, int by) = (x, y);
        for (int n = Way.Length - 2; n >= 0; n--)
        {
            if (Way[n].Tick >= since) continue;
            long far = Math.Max(1, Numbers.Sqrt((long)(bx - Way[n].X) * (bx - Way[n].X) + (long)(by - Way[n].Y) * (by - Way[n].Y)));
            if (far >= left) { (bx, by) = ((int)(bx + (Way[n].X - bx) * left / far), (int)(by + (Way[n].Y - by) * left / far)); left = 0; break; }
            (bx, by, left) = (Way[n].X, Way[n].Y, left - far);
        }
        if (left > 0)
        {
            long dx = Way[0].X - Way[1].X, dy = Way[0].Y - Way[1].Y, far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
            (bx, by) = ((int)(bx + dx * left / far), (int)(by + dy * left / far));
        }
        // It is stiff: as long as ever, from the bow towards there.
        long lx = bx - x, ly = by - y, length = Math.Max(1, Numbers.Sqrt(lx * lx + ly * ly));
        return (x, y, (int)(x + lx * whole / length), (int)(y + ly * whole / length));
    }

    /// <summary>A wall of sand goes over the land with it.</summary>
    public bool HasWall => Kind is WildKind.Sand or WildKind.Dunes;

    /// <summary>How deep a place is in the wall of sand, in mm behind its front. Below 0: it is not there yet.</summary>
    public int InSand(int x, int y, int tick)
    {
        (int fx, int fy) = At(tick);
        int run = tick - From - Way[^1].Tick; // the front has left the map, and the rest goes after it
        (int dx, int dy) = (Math.Sign(Way[^1].X - Way[0].X), Math.Sign(Way[^1].Y - Way[0].Y));
        return (fx - x) * dx + (fy - y) * dy + Math.Max(0, run) * SandSpeed;
    }
    /// <summary>How deep the wall of sand is, in mm, and how fast it goes, in mm a tick.</summary>
    public const int SandDeep = 900_000, SandSpeed = 1275;
}

/// <summary>
/// The wild land of one match. Like the tide and the weather it follows from the tick alone, with the seed, the map and who
/// sits where. Everybody is told at the same moment, so a computer may only ask for Known, never for what comes later.
/// </summary>
public sealed class WildClock
{
    private const int First = 8 * 60, FirstRoom = 4 * 60, Between = 5 * 60 + 20, SecondRoom = 3 * 60 + 40; // seconds: never before minute 8, never after minute 20
    private const int Uneven = 130;                 // percent: a place that is this much further for one side than for the other is even enough
    private const int LavaSlope = 420, RidgeSlope = 1300; // mm a m: how steep lava stands at its edge

    /// <summary>The cone of a volcano: half of its width in m, and how far its rim is from the middle and stands above the lava, in mm.</summary>
    internal const int ConeWide = 40, ConeRim = 9000, ConeHigh = 7000;

    public readonly Upheaval[] All;
    /// <summary>A match in which the land lies still.</summary>
    public static WildClock None => new();
    private WildClock() => All = [];

    internal WildClock(Map map, ulong seed, byte[] sides, int[] starts)
    {
        if (WildPlan.Of(map.Plan.Id) is not { } plan) { All = []; return; }
        var dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 4711); // its own, so that nothing else of the match changes
        for (int n = 0; n < 8; n++) dice.Next(2);
        (List<int> places, bool pair) = EvenPlaces(map.Plan, plan, sides, starts);
        int more = dice.Next(2), count = pair ? 2 : Math.Min(1 + more, places.Count), from = First + dice.Next(FirstRoom + 1);
        All = new Upheaval[count];
        for (int n = 0; n < count; n++)
        {
            int pick = dice.Next(places.Count);
            All[n] = Make(map, plan, places[pick], from * Tide.TicksPerSecond, ref dice);
            places.RemoveAt(pick);
            if (n + 1 < count) from += Between + dice.Next(SecondRoom - (from - First) / 2 + 1); // after the last one the room can be 0, and no dice has 0 sides
        }
    }

    /// <summary>For tests and pictures: at one place, at one moment.</summary>
    internal WildClock(Map map, int place, int from)
    {
        var dice = new Random64(77);
        if (map.Plan.Dunes != null)
        {
            Dunes = [.. map.Plan.Dunes.Select((gate, n) => new Dune(map, gate, n))];
            Buried = [.. Enumerable.Range(0, Dunes.Length / 2).Select(n => n * 2 + (n == place / 2 ? 1 - place % 2 : 0))];
            All = [Make(map, DunePlan.Of(map.Plan), place, from, ref dice, Dunes[place])];
            return;
        }
        All = WildPlan.Of(map.Plan.Id) is { } plan ? [Make(map, plan, place % plan.Places.Length, from, ref dice)] : [];
    }

    /// <summary>The upheaval that everybody knows of at a tick: told, or not over yet. Null: none.</summary>
    public Upheaval? Known(int tick)
    {
        foreach (Upheaval one in All) if (tick >= one.Told && tick < one.Until) return one;
        return null;
    }

    /// <summary>
    /// The places that are about as far from the two sides nearest to them. Two sides that sit far from each other may have none:
    /// then two places that make up for each other, one nearer to each side, and both happen.
    /// </summary>
    internal static (List<int> Places, bool Pair) EvenPlaces(MapPlan map, WildPlan plan, byte[] sides, int[] starts)
    {
        byte[] all = [.. sides.Distinct().Order()];
        var far = new long[plan.Places.Length][];
        for (int n = 0; n < far.Length; n++)
        {
            (int x, int z) = FootOf(plan, plan.Places[n]);
            far[n] = [.. all.Select(side => Enumerable.Range(0, sides.Length).Where(p => sides[p] == side).Min(p =>
            {
                int[] home = map.Starts[starts[p]].Land;
                long dx = home[0] - x * 1000, dy = home[1] - z * 1000;
                return (long)Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)) / 100;
            }))];
        }
        var even = new List<int>();
        (int best, long least) = (0, long.MaxValue);
        for (int n = 0; n < far.Length; n++)
        {
            long[] near = [.. far[n].Order()];
            long uneven = near.Length < 2 ? 100 : near[1] * 100 / near[0];
            if (uneven <= Uneven) even.Add(n);
            if (uneven < least) (least, best) = (uneven, n);
        }
        if (even.Count > 0) return (even, false);
        if (all.Length != 2) return ([best], false);
        (int one, int two, long cost) = (best, -1, long.MaxValue);
        for (int p = 0; p < far.Length; p++)
            for (int q = p + 1; q < far.Length; q++)
            {
                // What both together leave uneven counts most, and how far each of them leans a little.
                long left = Ratio(far[p][0] * far[q][0], far[p][1] * far[q][1]), leans = Math.Max(Ratio(far[p][0], far[p][1]), Ratio(far[q][0], far[q][1]));
                if (left * 4 + leans < cost) (one, two, cost) = (p, q, left * 4 + leans);
            }
        return two < 0 ? ([one], false) : ([one, two], true);

        static long Ratio(long a, long b) => Math.Max(a, b) * 1000 / Math.Min(a, b);
    }

    /// <summary>How much two places together leave uneven between two start places, times 1000: 1000 is even.</summary>
    internal static long Leaning(MapPlan map, WildKind kind, WildPlace first, WildPlace second, int a, int b)
    {
        long Far(WildPlace place, int start)
        {
            (int x, int z) = FootOf(new WildPlan(kind, []), place);
            long dx = map.Starts[start].Land[0] / 1000 - x, dz = map.Starts[start].Land[1] / 1000 - z;
            return Math.Max(1, Numbers.Sqrt(dx * dx + dz * dz));
        }
        (long one, long two) = (Far(first, a) * Far(second, a), Far(first, b) * Far(second, b));
        return Math.Max(one, two) * 1000 / Math.Min(one, two);
    }

    /// <summary>Where one would go for it, in m: its first ground on the shore, or its gold.</summary>
    internal static (int X, int Z) FootOf(WildPlan plan, WildPlace place) =>
        plan.Kind is WildKind.Volcano or WildKind.Slide ? (place.Streams[0][place.Shore].X, place.Streams[0][place.Shore].Z) : (place.Gift[0], place.Gift[1]);

    /// <summary>The distance of a place from a piece of a line, in mm, and how far along it the nearest point lies, from 0 to 1000.</summary>
    internal static (int Far, int Along) FromLine(int x, int y, int ax, int ay, int bx, int by)
    {
        long lx = bx - ax, ly = by - ay, square = Math.Max(1, lx * lx + ly * ly), along = Math.Clamp(((x - ax) * lx + (y - ay) * ly) * 1000 / square, 0, 1000);
        long dx = x - ax - lx * along / 1000, dy = y - ay - ly * along / 1000;
        return (Numbers.Sqrt(dx * dx + dy * dy), (int)along);
    }

    /// <summary>The dunes of the gates of this map, each as it lies there. Empty on other maps.</summary>
    public readonly Dune[] Dunes = [];
    /// <summary>The gates that are buried when the match begins.</summary>
    public readonly int[] Buried = [];

    /// <summary>A map whose dunes walk: one storm after the other, through the whole match.</summary>
    internal static WildClock OfDunes(Map map, ulong seed) => new(map, seed);

    private WildClock(Map map, ulong seed)
    {
        var dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 5801);
        for (int n = 0; n < 8; n++) dice.Next(2);
        WildPlan plan = DunePlan.Of(map.Plan);
        Dunes = [.. map.Plan.Dunes!.Select((gate, n) => new Dune(map, gate, n))];
        (Buried, (int Gate, int From)[] storms) = DunePlan.Draw(Dunes.Length, ref dice);
        var all = new List<Upheaval>();
        foreach ((int gate, int from) in storms) all.Add(Make(map, plan, gate, from * Tide.TicksPerSecond, ref dice, Dunes[gate]));
        All = [.. all];
    }

    /// <summary>How much of a dune lies in a gate at a tick, from 0 to 1000. For the eye and the small map: the rules ask the ground.</summary>
    public int Lies(int gate, int tick)
    {
        bool lies = Buried.Contains(gate);
        foreach (Upheaval one in All)
        {
            if (tick < one.From) break;
            int since = (tick - one.From) * 1000 / Tide.TicksPerSecond;
            if (one.Place == gate) { if (since < DunePlan.Closed * 1000) return Math.Clamp((since - DunePlan.Closes * 1000) / (DunePlan.Closed - DunePlan.Closes), 0, 1000); lies = true; }
            if (one.Place == (gate ^ 1)) { if (since < DunePlan.Opens * 1000) return 1000 - Math.Clamp((since - DunePlan.Closes * 1000) / (DunePlan.Opens - DunePlan.Closes), 0, 1000); lies = false; }
        }
        return lies ? 1000 : 0;
    }

    private static Upheaval Make(Map map, WildPlan plan, int number, int from, ref Random64 dice, Dune? dune = null)
    {
        WildPlace place = plan.Places[number];
        const int second = Tide.TicksPerSecond;
        KeyValuePair<int, (int When, int Top)>[] order = plan.Kind is WildKind.Volcano or WildKind.Slide ? Ground(map, plan, place, ref dice) : plan.Kind == WildKind.Ship ? Berth(map, place) : plan.Kind == WildKind.Fire ? Wood(map, plan, place, ref dice) : dune != null ? Buries(dune) : [];
        // Beside a stream it is dangerous from its shore on, beside the way of a whirlwind everywhere.
        int[] line = LineOf(plan, place);
        if (plan.Kind == WildKind.Ship) line = [.. BehindOf(map, place.Streams[0]), .. line];
        return new Upheaval
        {
            Kind = plan.Kind, Place = number, Told = from - WildPlan.Told * second, From = from, DangerUntil = from + plan.Pace.Danger * second, Until = from + plan.Pace.Lasts * second,
            X = place.Peak[0] * 1000, Y = place.Peak[1] * 1000, Reach = place.Reach * 1000, Line = line, Beside = plan.Beside * 1000,
            Way = plan.Kind is WildKind.Whirl or WildKind.Sand or WildKind.Dunes or WildKind.Ship ? [.. place.Streams[0].Select(b => (b.X * 1000, b.Z * 1000, b.Second * second))] : [],
            Cells = [.. order.Select(o => o.Key)], When = [.. order.Select(o => o.Value.When)], Tops = [.. order.Select(o => o.Value.Top)],
            Rocks = plan.Kind == WildKind.Volcano ? RocksOf(map, plan, place, line, from, ref dice) : [],
        };
    }

    /// <summary>Beside this line it is dangerous: beside every stream from the shore on, one after the other, and beside the whole way of a whirlwind.</summary>
    private static int[] LineOf(WildPlan plan, WildPlace place) => plan.Kind is WildKind.Sand or WildKind.Dunes ? [] :
        [.. place.Streams.SelectMany((stream, n) => stream.Skip(n == 0 && plan.Kind is not (WildKind.Whirl or WildKind.Ship or WildKind.Fire) ? Math.Max(0, place.Shore - 1) : 0)).SelectMany(b => (int[])[b.X * 1000, b.Z * 1000])];

    /// <summary>When the sand comes to each cell of a gate: with the wind, and last behind the crest.</summary>
    private static KeyValuePair<int, (int When, int Top)>[] Buries(Dune dune)
    {
        const int second = Tide.TicksPerSecond;
        int most = Math.Max(1, dune.Cells.Select((_, n) => dune.Tops[n] - dune.Flat[n]).Max());
        return [.. dune.Cells.Select((cell, n) => (cell, n)).Where(c => dune.IsDeep[c.n])
            .Select(c => new KeyValuePair<int, (int When, int Top)>(c.cell, (DunePlan.Closes * second + (int)((long)(most - dune.Tops[c.n] + dune.Flat[c.n]) * (DunePlan.Closed - DunePlan.Closes) * second / most), dune.Tops[c.n])))
            .OrderBy(c => c.Value.When).ThenBy(c => c.Key)];
    }

    /// <summary>The trees that burn, and when the fire gets to each. It runs on from where it begins, and here and there a spark flies ahead.</summary>
    private static KeyValuePair<int, (int When, int Top)>[] Wood(Map map, WildPlan plan, WildPlace place, ref Random64 dice)
    {
        const int second = Tide.TicksPerSecond;
        uint grain = (uint)dice.Next(int.MaxValue);
        int[] line = LineOf(plan, place);
        var found = new List<(int Cell, int Far)>();
        for (int cell = 0; cell < map.Cells; cell++)
        {
            if (!map.Has(cell) || !GroundKind.All[map.Kind[cell]].Burns) continue;
            (int x, int y) = (map.CentreX(cell), map.CentreY(cell));
            if (Upheaval.FromDanger(x, y, place.Peak[0] * 1000, place.Peak[1] * 1000, place.Reach * 1000, line, plan.Beside * 1000) > -4000) continue;
            (int dx, int dy) = (x - place.Peak[0] * 1000, y - place.Peak[1] * 1000);
            found.Add((cell, Math.Max(0, Numbers.Sqrt((long)dx * dx + (long)dy * dy) + Noise(grain, x, y, 21_000) * 13 + Noise(grain + 5, x, y, 6000) * 5)));
        }
        int most = Math.Max(1, found.Count == 0 ? 1 : found.Max(f => f.Far));
        return [.. found.Select(f => new KeyValuePair<int, (int When, int Top)>(f.Cell, ((int)((long)f.Far * WildPlan.FireRuns * second / most), map.Ground[f.Cell]))).OrderBy(f => f.Value.When).ThenBy(f => f.Key)];
    }

    /// <summary>The cells on which the ship lies in the end. Its ground stays as it is, but nobody gets through.</summary>
    private static KeyValuePair<int, (int When, int Top)>[] Berth(Map map, WildPlace place)
    {
        (Bend a, Bend b) = (place.Streams[0][^2], place.Streams[0][^1]);
        long dx = a.X - b.X, dz = a.Z - b.Z, far = Math.Max(1, Numbers.Sqrt((dx * dx + dz * dz) * 1_000_000));
        (int sx, int sz) = ((int)(b.X * 1000 + dx * 1_000_000L * WildPlan.HullLong / far), (int)(b.Z * 1000 + dz * 1_000_000L * WildPlan.HullLong / far));
        var found = new List<KeyValuePair<int, (int, int)>>();
        for (int cell = 0; cell < map.Cells; cell++)
        {
            if (!map.Has(cell)) continue;
            (int off, int along) = FromLine(map.CentreX(cell), map.CentreY(cell), b.X * 1000, b.Z * 1000, sx, sz);
            // The bow is narrow.
            if (off <= WildPlan.HullHalf * Math.Min(1000, 350 + along * 4)) found.Add(new(cell, (WildPlan.HullSails * Tide.TicksPerSecond, map.Ground[cell])));
        }
        return [.. found];
    }

    /// <summary>When it begins a ship lies behind the first bend of its way with its whole length: from there on it is dangerous, as far as that is on the map.</summary>
    private static int[] BehindOf(Map map, Bend[] way)
    {
        long dx = way[0].X - way[1].X, dz = way[0].Z - way[1].Z, far = Math.Max(1, Numbers.Sqrt((dx * dx + dz * dz) * 1_000_000));
        int x = way[0].X * 1000, z = way[0].Z * 1000;
        for (int run = WildPlan.HullLong; run > 0; run -= 2)
        {
            (int bx, int bz) = ((int)(x + dx * 1_000_000 * run / far), (int)(z + dz * 1_000_000 * run / far));
            if (bx >= 0 && bz >= 0 && bx < map.Wide * Map.CellSize && bz < map.High * Map.CellSize) return [bx, bz];
        }
        return [];
    }

    /// <summary>The ground that a stream of lava or of rock leaves: when it comes to each cell, and how high it is then.</summary>
    private static KeyValuePair<int, (int When, int Top)>[] Ground(Map map, WildPlan plan, WildPlace place, ref Random64 dice)
    {
        bool slide = plan.Kind == WildKind.Slide;
        int[] line = LineOf(plan, place);
        const int second = Tide.TicksPerSecond;
        var found = new Dictionary<int, (int When, int Top)>();
        uint grain = (uint)dice.Next(int.MaxValue);
        for (int s = 0; s < place.Streams.Length; s++)
        {
            Bend[] stream = place.Streams[s];
            for (int n = 0; n + 1 < stream.Length; n++)
            {
                (Bend a, Bend b) = (stream[n], stream[n + 1]);
                bool ridge = s == 0 && n + 1 < place.Shore;
                int slope = ridge ? RidgeSlope : LavaSlope, reach = 34;
                for (int z = Math.Min(a.Z, b.Z) - reach - 14; z <= Math.Max(a.Z, b.Z) + reach + 14; z += 2)
                    for (int x = Math.Min(a.X, b.X) - reach - 14; x <= Math.Max(a.X, b.X) + reach + 14; x += 2)
                    {
                        int cell = map.CellAt(x * 1000, z * 1000), mx = map.CentreX(cell), my = map.CentreY(cell);
                        if (!map.Has(cell)) continue;
                        (int far, int along) = FromLine(mx, my, a.X * 1000, a.Z * 1000, b.X * 1000, b.Z * 1000);
                        // Its edge goes in and out as the ground and the crust let it, and its back is uneven.
                        int rough = Noise(grain, mx, my, 17_000) + Noise(grain + 9, mx, my, 7000) / 2, half = (a.Half * (1000 - along) + b.Half * along) + rough * 5;
                        // Over the sea its outline has bays and points, and single rocks stand before it.
                        if (!ridge) half += Noise(grain + 3, mx, my, 38_000) * (slide ? 5 : 19);
                        bool rock = !ridge && far > half + 5000 && Noise(grain + 13, mx, my, 9000) > 520;
                        int top = (a.Top * (1000 - along) + b.Top * along) / 100 + Noise(grain + 5, mx, my, 9000) * 28 / 100 - Math.Max(0, far - half) * slope / 1000;
                        if (rock) top = map.Ground[cell] < 3000 ? 2600 + Noise(grain + 5, mx, my, 5000) * 2 : 0;
                        if (ridge) top = Math.Min(top, map.Ground[cell] + 2400); // a tongue on the rock, no wall
                        if (!ridge && Upheaval.FromDanger(mx, my, place.Peak[0] * 1000, place.Peak[1] * 1000, 0, line, plan.Beside * 1000) >= -1000) continue;
                        if (map.Vents.Any(v => Math.Abs(map.CentreX(v.Cell) - mx) < 16_000 && Math.Abs(map.CentreY(v.Cell) - my) < 16_000)) continue;
                        if (far > half + (ridge ? 7000 : 24_000) || top < map.Ground[cell] + 120) continue;
                        // The front is a tongue: at its side the lava comes later.
                        int when = (a.Second * (1000 - along) + b.Second * along) * second / 1000 + (int)((long)far * far / 1_000_000 * second / (slide ? 600 : ridge ? 90 : 55)) + rough * second / (slide ? 1500 : ridge ? 220 : 400);
                        when = Math.Clamp(when, 0, (slide ? 20 : 205) * second);
                        found[cell] = found.TryGetValue(cell, out var old) ? (Math.Min(old.When, when), Math.Max(old.Top, top)) : (when, top);
                    }
            }
        }
        // A cone of cinders grows around the vent.
        if (!slide) for (int z = place.Peak[1] - ConeWide; z <= place.Peak[1] + ConeWide; z += 2)
            for (int x = place.Peak[0] - ConeWide; x <= place.Peak[0] + ConeWide; x += 2)
            {
                int cell = map.CellAt(x * 1000, z * 1000), far = Numbers.Sqrt((long)(map.CentreX(cell) - place.Peak[0] * 1000) * (map.CentreX(cell) - place.Peak[0] * 1000) + (long)(map.CentreY(cell) - place.Peak[1] * 1000) * (map.CentreY(cell) - place.Peak[1] * 1000));
                int top = place.Streams[0][0].Top * 10 + ConeHigh - (far < ConeRim ? (ConeRim - far) * 9 / 10 : (far - ConeRim) * 72 / 100) + Noise(grain + 5, map.CentreX(cell), map.CentreY(cell), 6000) * 6 / 10;
                if (map.Has(cell) && top > map.Ground[cell] + 120) found[cell] = found.TryGetValue(cell, out var old) ? (Math.Min(old.When, far / 1000 * 6), Math.Max(old.Top, top)) : (far / 1000 * 6, top);
            }
        return [.. found.OrderBy(f => f.Value.When).ThenBy(f => f.Key)];
    }

    /// <summary>Glowing rocks: most of them fall around the peak, the others beside the stream. None falls into a base.</summary>
    private static Hit[] RocksOf(Map map, WildPlan plan, WildPlace place, int[] line, int from, ref Random64 dice)
    {
        const int second = Tide.TicksPerSecond;
        var rocks = new List<Hit>();
        for (int tick = from + 2 * second; tick < from + WildPlan.Rocks * second; tick += 5 + dice.Next(9))
        {
            int x, y;
            if (dice.Next(100) < 55)
            {
                int far = (22 + dice.Next(place.Reach - 26)) * 1000, dx = dice.Next(2001) - 1000, dy = dice.Next(2001) - 1000, length = Math.Max(1, Numbers.Sqrt((long)dx * dx + (long)dy * dy));
                (x, y) = (place.Peak[0] * 1000 + (int)((long)dx * far / length), place.Peak[1] * 1000 + (int)((long)dy * far / length));
            }
            else
            {
                int piece = dice.Next(line.Length / 2 - 1) * 2, along = dice.Next(1001), wide = 2 * (plan.Beside - 6);
                (x, y) = (line[piece] + (line[piece + 2] - line[piece]) / 1000 * along + (dice.Next(wide + 1) - wide / 2) * 1000, line[piece + 1] + (line[piece + 3] - line[piece + 1]) / 1000 * along + (dice.Next(wide + 1) - wide / 2) * 1000);
            }
            int cell = map.CellAt(x, y);
            bool home = false;
            for (int start = 0; start < map.Plan.Starts.Length; start++) home |= map.IsAtStart(start, cell, 4);
            if (!home && Upheaval.FromDanger(x, y, place.Peak[0] * 1000, place.Peak[1] * 1000, place.Reach * 1000, line, plan.Beside * 1000) < -9000) rocks.Add(new Hit(tick, x, y));
        }
        return [.. rocks];
    }

    /// <summary>Soft hills from -1000 to 1000, the same on every computer.</summary>
    /// <param name="size">From one hill to the next, in mm.</param>
    internal static int Noise(uint seed, int x, int y, int size)
    {
        int cx = x / size, cy = y / size;
        long u = Soft((x % size) * 1000L / size), v = Soft((y % size) * 1000L / size);
        long top = At(cx, cy) * (1000 - u) + At(cx + 1, cy) * u, low = At(cx, cy + 1) * (1000 - u) + At(cx + 1, cy + 1) * u;
        return (int)((top * (1000 - v) + low * v) / 1_000_000);

        static long Soft(long t) => t * t * (3000 - 2 * t) / 1_000_000;
        long At(int px, int py)
        {
            uint h = seed ^ (uint)px * 374761393u ^ (uint)py * 668265263u;
            h = (h ^ h >> 13) * 1274126177u;
            return (h ^ h >> 16) % 2001 - 1000L;
        }
    }
}
