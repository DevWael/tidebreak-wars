using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// A person sends everything he has across the coast with one attack-move, from all over his base. The enemy stands there with an army of the
/// same kinds. How far apart do they arrive, and do they win? Each march is made twice with the same dice: with new wits and with old ones.
/// See docs/arrive-together.md.
/// </summary>
internal static class Arrive
{
    private readonly record struct Result(double Score, double First, double Spread, double Straggle, double Together, int Drowned, bool Met, double Time);

    public static int Show(int units, int marches, string[] maps, SeaSpeed sea, Wit wits, Wit others, ulong from, int threads, string[] args)
    {
        int foe = Said(args, "foe", 80), apart = Said(args, "apart", 90), far = Said(args, "far", 600), late = Said(args, "late", 0);
        var rows = new (Result New, Result Old)?[marches];
        Parallel.For(0, marches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            string map = maps[n % maps.Length];
            ulong seed = from + (ulong)n;
            if (March(map, seed, units, foe, apart, far, late, sea, wits) is { } a && March(map, seed, units, foe, apart, far, late, sea, others) is { } b) rows[n] = (a, b);
        });
        Console.WriteLine($"{units} units from {apart} m around, {far} m and more to go, against {foe}% of them, {sea}, new without old: {wits & ~others}, old without new: {others & ~wits}");
        foreach (string map in (string[])[.. maps, "all"])
        {
            (Result New, Result Old)[] all = [.. rows.Where((r, n) => r != null && (map == "all" || maps[n % maps.Length] == map)).Select(r => r!.Value)];
            if (all.Length == 0) continue;
            double Mean(Func<Result, double> what, bool fresh) => all.Average(r => what(fresh ? r.New : r.Old));
            double[] gain = [.. all.Select(r => r.New.Score - r.Old.Score)];
            double mean = gain.Average(), error = Math.Sqrt(gain.Sum(g => (g - mean) * (g - mean)) / Math.Max(1, gain.Length - 1) / gain.Length);
            int better = all.Count(r => r.New.Score > 0 && r.Old.Score <= 0), worse = all.Count(r => r.New.Score <= 0 && r.Old.Score > 0);
            string Both(Func<Result, double> what, string form = "F0") => $"{Mean(what, true).ToString(form)}/{Mean(what, false).ToString(form)}";
            Console.WriteLine($"  {map,-12} {all.Length,4} marches: won new {all.Count(r => r.New.Score > 0),3} old {all.Count(r => r.Old.Score > 0),3} (only new {better}, only old {worse}); left, mine minus his {Both(r => r.Score)} gain {mean:F1} (+-{error:F1}); "
                + $"first there {Both(r => r.First)} s, from one of ten to nine of ten {Both(r => r.Spread)} s, to the last {Both(r => r.Straggle)} s; there 10 s after the first shot {Both(r => r.Together)}%; drowned {Both(r => r.Drowned, "F2")}; never met {all.Count(r => !r.New.Met)}/{all.Count(r => !r.Old.Met)}; {Both(r => r.Time, "F2")} ms a tick");
        }
        return 0;
    }

    private static int Said(string[] args, string name, int normal) => int.Parse(args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? $"{normal}");

    private static Result? March(string map, ulong seed, int units, int foe, int apart, int far, int late, SeaSpeed sea, Wit wits)
    {
        var dice = new Random64(seed * 7919 + 17);
        var land = new Map(map, seed, MatchMode.Vents, sea);
        int[]? starts = land.Plan.Starts.Length == 2 ? null : [0, land.Plan.Starts.Length / 2];
        var world = new World(seed, units * 4 + 40, WorldSettings.WithBases, map: land, starts: starts);
        if (!land.Clock.Still) land.Clock.Shift(dice.Next(land.Clock.Cycle)); // a person sends them at any time of the tide
        world.Wits[0] = wits;
        int[] army = Minds.Army(world.Types, dice.Next(2) == 0 ? "nato" : "soviet", units, dice, false);
        int home = -1, goal = -1;
        for (int tries = 0; tries < 300_000 && goal < 0; tries++)
        {
            int a = dice.Next(land.High) * land.Width + dice.Next(land.Wide), b = dice.Next(land.High) * land.Width + dice.Next(land.Wide);
            if (land.Between(a, b) is var way && (way < Square(far) || way > Square(far * 1.6)) || !Good(a) || !Good(b)) continue;
            if (land.Region(Mover.Land, a) != land.Region(Mover.Land, b) || land.Region(Mover.Foot, a) != land.Region(Mover.Foot, b)) continue;
            (home, goal) = (a, b);
        }
        if (goal < 0) return null;
        // Mine stand all over the base, his where they guard something.
        foreach (int type in army)
        {
            int cell = home;
            for (int tries = 0; tries < 200; tries++)
            {
                int c = home + dice.Next(2 * apart) * 1000 / Map.CellSize - apart * 1000 / Map.CellSize + (dice.Next(2 * apart) * 1000 / Map.CellSize - apart * 1000 / Map.CellSize) * land.Width;
                if (!land.InGrid(c) || land.Between(c, home) > Square(apart) || !Good(c) || land.Region(Mover.Land, c) != land.Region(Mover.Land, home) || land.Region(Mover.Foot, c) != land.Region(Mover.Foot, home)) continue;
                cell = c;
                break;
            }
            world.Add(type, 0, cell);
        }
        int mine = world.Count;
        for (int n = 0; n < army.Length * foe / 100; n++) world.Add(army[n * 100 / foe], 1, goal);
        for (int i = 0; i < world.Count; i++) world.Auto[i] = true;
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 40; t++) world.Step();
        double[] start = [Worth(0), Worth(1)];
        var arrived = new int[mine];
        Array.Fill(arrived, -1);
        int met = -1, ticks = 0, there = -1;
        long began = Stopwatch.GetTimestamp();
        double near = Square(170 + 2 * Math.Sqrt(units));
        for (int t = 0; t < 12 * 1200; t++, ticks++)
        {
            if (t == 0) Send([.. Enumerable.Range(0, mine).Where(i => world.Alive[i] && (late == 0 || i % 100 >= late))], goal);
            else if (t % 400 == 0)
            {
                if (Worth(0) < start[0] / 20 || Worth(1) < start[1] / 20) break;
                // Like a person who looks again when somebody has nothing to do near the place.
                int[] foes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 1)];
                int[] idle = [.. Enumerable.Range(0, mine).Where(i => world.Alive[i] && world.Player[i] == 0 && world.Order[i] == OrderKind.None)];
                if (foes.Length == 0) break;
                if (met >= 0 && idle.Length > 0) Send(idle, world.CellOf(foes.MinBy(f => land.Between(world.CellOf(f), world.CellOf(idle[0])))));
            }
            double before = Health(1);
            world.Step();
            if (met < 0 && Health(1) < before) met = t;
            if (met >= 0 && there < 0 && t == met + 200) there = Enumerable.Range(0, mine).Count(i => arrived[i] >= 0);
            for (int i = 0; i < mine; i++) if (arrived[i] < 0 && world.Alive[i] && land.Between(world.CellOf(i), goal) < near) arrived[i] = t;
        }
        int[] times = [.. arrived.Where(a => a >= 0).Order()];
        if (times.Length < 2) return new(100 * Worth(0) / start[0] - 100 * Worth(1) / start[1], 720, 720, 720, 0, world.LostToWater[0], false, 0);
        return new(100 * Worth(0) / start[0] - 100 * Worth(1) / start[1], times[0] / 20.0, (times[times.Length * 9 / 10] - times[times.Length / 10]) / 20.0, (times[^1] - times[0]) / 20.0,
            100.0 * Math.Max(0, there) / mine, world.LostToWater[0], met >= 0, Stopwatch.GetElapsedTime(began).TotalMilliseconds / Math.Max(1, ticks));

        void Send(int[] who, int where) => world.Give(new Command(0, OrderKind.AttackMove, where, -1, [.. who.Select(world.IdOf)]));
        bool Good(int cell) => land.NeverCloses(Mover.Land, cell) && land.CanPark(Mover.Land, cell);
        static long Square(double metres) => (long)(metres * metres * 1_000_000);
        double Health(int player) { long sum = 0; for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player) sum += world.Health[i]; return sum; }
        double Worth(int player)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.NativeOf(i) == player && !world.IsCopy(i)) sum += (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0);
            return sum;
        }
    }
}
