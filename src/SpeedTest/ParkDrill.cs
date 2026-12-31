namespace TidebreakWars.Rules;

/// <summary>How units stand when they have come to rest.</summary>
/// <param name="Inside">How many of them have a hull inside the hull of another one.</param>
/// <param name="Tight">How many have less than a metre of air, those with a hull inside another one too.</param>
/// <param name="Air">Metres to the nearest hull, on average.</param>
/// <param name="Along">Of 100: how much all look the same way or right against it. 100: all bows in one line.</param>
/// <param name="Kinds">Percent of them with one of their own kind as the nearest.</param>
/// <param name="Free">Percent of them that could drive off without pushing anybody.</param>
/// <param name="Lost">Drowned, or never settled.</param>
internal sealed record ParkResult(string Drill, string Who, int Count, int Inside, int Tight, double Air, double Along, double Kinds, double Free, int Lost, double Wide)
{
    /// <summary>What a player frowns at, in points for a hundred units. In a yard also that kinds are mixed and nobody gets out, in a fleet that the bows look everywhere.</summary>
    public double Silly => (100.0 * Inside + 40.0 * (Tight - Inside) + 300.0 * Lost) / Count + (Who == "fleet" ? 0.2 * (100 - Along) : Drill.StartsWith("yard") ? 0.3 * (100 - Kinds) + 0.3 * (100 - Free) : 0);
    public override string ToString() => $"{Drill,-12} {Who,-16} {Count,3} | {Silly,6:F1} | {Inside,4} {Tight,5} {Air,5:F1} {Along,5:F0} {Kinds,5:F0} {Free,5:F0} {Lost,4} {Wide,5:F0}";
    public const string Head = "drill        who              how |  silly | inside tight  air along kinds  free lost  wide";
}

/// <summary>Drills for standing: ships in a bay, a yard in front of a factory, a shoal when the sea comes. docs/drills.md</summary>
internal static class ParkDrill
{
    private const int Second = Tide.TicksPerSecond;
    private static readonly string[] _fleet = ["lamplighter", "groundswell", "coxswain", "moray", "lamplighter", "oxcart"], _made = ["halberd", "gun-truck", "halberd", "mule", "skiff-lancer", "halberd"], _wet = ["halberd", "gun-truck"], _pier = ["lamplighter", "skiff-lancer", "groundswell", "skiff-lancer", "coxswain", "skiff-lancer"];

    public static readonly (string Name, string What)[] All =
    [
        ("open", "A fleet to one place on the open sea, in one order"),
        ("attack", "The same fleet with an attack-move: it arrives close together, and finds room when all is quiet"),
        ("trickle", "The same fleet, each ship by its own order to the same place, as when they come from a dock"),
        ("bay", "Into a bay of 78 by 74 m, each by its own order"),
        ("dock", "Twelve new ships from a dock in the bay, one every eight seconds, all to one gathering point"),
        ("pier", "The same with a hovercraft after each ship"),
        ("yard", "New vehicles from a factory, one every four seconds, no gathering point"),
        ("yard-point", "The same with a gathering point 60 m away"),
        ("field", "Mixed vehicles to one place on land, each by its own order"),
        ("shoal", "On the flats around a small dry top when the sea comes"),
    ];
    private static readonly int[] _counts = [12, 30];

    public static List<ParkResult> RunAll(Func<string, bool>? only = null, Wit without = Wit.None)
    {
        var jobs = (from d in All from n in d.Name == "shoal" ? [12, 20, 30, 45] : d.Name == "dock" ? [12, 30, 60] : _counts where only == null || only(d.Name) select (d.Name, n)).ToList();
        var results = new ParkResult[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => results[n] = Run(jobs[n].Name, jobs[n].n, without));
        return [.. results.OrderByDescending(r => r.Silly)];
    }

    public static ParkResult Run(string name, int count, Wit without = Wit.None, Action<World>? watch = null)
    {
        bool sea = name is "open" or "attack" or "trickle" or "bay" or "dock" or "pier", shoal = name == "shoal";
        var world = new World(3, 200, WorldSettings.WithBases, map: DrillGround.New(shoal ? SeaSpeed.Normal : SeaSpeed.LowWater));
        world.OpenEyes(mapKnown: true, light: true);
        for (int p = 0; p < world.Wits.Length; p++) world.Wits[p] &= ~without;
        string[] kinds = name == "pier" ? _pier : sea ? _fleet : shoal ? _wet : _made;
        var units = new List<int>();
        int factory = -1;
        (int X, int Y) goal = name switch { "open" or "attack" or "trickle" => (60, 240), "bay" or "dock" or "pier" => (231, 240), "field" => (90, 48), "yard-point" => (75, 60), "shoal" => (DrillGround.ShoalX, DrillGround.ShoalY), _ => (45, 42) };
        void Run_(int ticks) { for (int n = 0; n < ticks; n++) { world.Step(); watch?.Invoke(world); } }
        int Add(int n, int x, int y) { int i = world.Add(world.Types.Find(kinds[n % kinds.Length]), 0, DrillGround.At(x, y), quietly: true); units.Add(i); return i; }
        void Send(params int[] who) => world.Give(new Command(0, name == "attack" ? OrderKind.AttackMove : OrderKind.Move, DrillGround.At(goal.X, goal.Y), -1, [.. who.Select(world.IdOf)]));
        if (name is "yard" or "yard-point" or "dock" or "pier")
        {
            string house = sea ? "naval-yard" : "war-hangar";
            (int X, int Y) at = sea ? (218, 240) : (45, 24);
            factory = world.Add(world.Types.Find(house), 0, DrillGround.At(at.X, at.Y), quietly: true);
            Run_(2);
            for (int n = 0; n < count; n++)
            {
                int i = world.AddInside(world.Types.Find(kinds[n % kinds.Length]), factory);
                units.Add(i);
                if (name == "yard") goal = (at.X, at.Y + world.TypeOf(factory).Deep / 2 + 6);
                world.ComesOutOf(i, factory);
                Send(i);
                Run_(sea ? 8 * Second : 4 * Second);
            }
        }
        else if (shoal)
        {
            // At the ebb, and there until the sea is high.
            SeaClock sea_ = world.Map.Clock;
            while (sea_.Phase(world.Tick) != TidePhase.Ebb) world.Step();
            for (int n = 0; n < count; n++) { double turn = n * 2.399963, far = 11 + 3 * Math.Sqrt((n + 0.5) / count); Add(n, goal.X + (int)(far * Math.Cos(turn)), goal.Y + (int)(far * Math.Sin(turn))); }
            while (sea_.Phase(world.Tick) != TidePhase.Flood) Run_(1);
        }
        else
        {
            for (int n = 0; n < count; n++) Add(n, name == "bay" ? 290 + n % 4 * 7 : 22 + n % 3 * 8, sea ? 215 + n / 4 * 6 : 20 + n * 2);
            Run_(5 * Second);
            if (name is "open" or "attack") Send([.. units]); else foreach (int i in units) { Send(i); Run_(Second); }
        }
        Run_((shoal ? 40 : 90) * Second);
        return Measure(world, name, units, goal, factory);
    }

    private static ParkResult Measure(World world, string name, List<int> all, (int X, int Y) goal, int factory)
    {
        int[] here = [.. all.Where(i => world.Alive[i])];
        int inside = 0, tight = 0, same = 0;
        double air = 0, cos = 0, sin = 0, wide = 0;
        foreach (int i in here)
        {
            double best = 1e9;
            int who = -1;
            foreach (int other in here) if (other != i && Gap(world, i, other) is var gap && gap < best) (best, who) = (gap, other);
            if (best < -250) inside++;
            if (best < 1000) tight++;
            air += Math.Clamp(best, 0, 30_000) / 1000;
            if (who >= 0 && world.Type[who] == world.Type[i]) same++;
            double turn = 2 * Math.Atan2(world.FaceY[i], world.FaceX[i]); // bow and stern count alike
            (cos, sin) = (cos + Math.Cos(turn), sin + Math.Sin(turn));
            wide = Math.Max(wide, Math.Sqrt(Math.Pow(world.X[i] - goal.X * Map.CellSize, 2) + Math.Pow(world.Y[i] - goal.Y * Map.CellSize, 2)) / 1000);
        }
        double n = Math.Max(1, here.Length);
        return new ParkResult(name, name is "open" or "attack" or "trickle" or "bay" or "dock" or "pier" ? "fleet" : "vehicles", all.Count, inside, tight, air / n, 100 * Math.Sqrt(cos * cos + sin * sin) / n, 100 * same / n, Reached(world, here, goal, factory), all.Count - here.Length, wide);
    }

    /// <summary>Millimetres between two hulls, below zero when one is inside the other.</summary>
    internal static double Gap(World world, int a, int b)
    {
        UnitType one = world.TypeOf(a), two = world.TypeOf(b);
        double best = 1e9;
        foreach (int mine in one.Hull)
            foreach (int theirs in two.Hull)
            {
                double dx = world.X[a] + world.FaceX[a] * (double)mine / 1000 - world.X[b] - world.FaceX[b] * (double)theirs / 1000, dy = world.Y[a] + world.FaceY[a] * (double)mine / 1000 - world.Y[b] - world.FaceY[b] * (double)theirs / 1000;
                best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy) - one.Radius - two.Radius);
            }
        return best;
    }

    /// <summary>Percent of those who stand here that could drive off without pushing anybody: a hull of 4 m finds a way from its place to 80 m away.</summary>
    private static double Reached(World world, int[] here, (int X, int Y) goal, int factory)
    {
        const int Half = 60;
        Map land = world.Map;
        int free = 0;
        foreach (int start in here)
        {
            var seen = new HashSet<(int, int)>();
            var next = new Queue<(int X, int Y)>();
            next.Enqueue((world.X[start] / Map.CellSize, world.Y[start] / Map.CellSize));
            bool out_ = false;
            while (next.TryDequeue(out var at) && !out_)
            {
                if (!seen.Add(at)) continue;
                if (Math.Abs(at.X - goal.X) > Half / 2 + 10 || Math.Abs(at.Y - goal.Y) > Half / 2 + 10) { out_ = true; break; }
                foreach ((int dx, int dy) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
                {
                    (int x, int y) = (at.X + dx, at.Y + dy);
                    int cell = DrillGround.At(x, y);
                    if (seen.Contains((x, y)) || !land.InGrid(cell) || !land.CanPark(world.Kind[start], cell) || land.IsBlocked(cell) && world.Kind[start] != Mover.Ship) continue;
                    if (here.Any(o => o != start && Blocks(world, o, x * Map.CellSize + 1000, y * Map.CellSize + 1000))) continue;
                    next.Enqueue((x, y));
                }
            }
            if (out_) free++;
        }
        return 100.0 * free / Math.Max(1, here.Length);
    }

    private static bool Blocks(World world, int o, int x, int y)
    {
        if (Math.Abs(world.X[o] - x) > 25_000 || Math.Abs(world.Y[o] - y) > 25_000) return false;
        foreach (int part in world.TypeOf(o).Hull)
        {
            double dx = world.X[o] + world.FaceX[o] * (double)part / 1000 - x, dy = world.Y[o] + world.FaceY[o] * (double)part / 1000 - y;
            if (dx * dx + dy * dy < Math.Pow(world.TypeOf(o).Radius + 2000, 2)) return true;
        }
        return false;
    }
}
