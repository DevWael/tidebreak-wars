using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>The wild land: what each place does to the ground, and matches of computers with it and without it.</summary>
internal static class WildCheck
{
    public static int Show(string map, int matches, BotLevel level, string teams, SeaSpeed sea, ulong from, bool pictures, ParallelOptions parallel)
    {
        int faults = 0;
        string id = MapFile.Plan(map).Id;
        if (WildPlan.Of(id) is not { } plan) { Console.WriteLine($"{map} has no wild land"); return 1; }
        for (int n = 0; n < plan.Places.Length; n++) faults += Place(map, id, n, pictures);
        if (matches == 0) return faults;
        var seeds = Enumerable.Range(0, matches).Select(n => from + (ulong)n).ToArray();
        var with = new Played[matches];
        var without = new Played[matches];
        Parallel.For(0, matches * 2, parallel, n => (n % 2 == 0 ? with : without)[n / 2] = Play(MatchSetup.Teams(seeds[n / 2], map, teams, level) with { Sea = sea, Landmarks = true, Wild = n % 2 == 0 }));
        for (int n = 0; n < matches; n++) Console.WriteLine($"seed {seeds[n]}: {string.Join(", ", with[n].Match.Wild.All.Select(w => $"place {w.Place + 1} at {w.From / 1200.0:F1}"))}; with {with[n].Minutes:F0} min side {with[n].Match.Winner}, without {without[n].Minutes:F0} min side {without[n].Match.Winner}; land took {with[n].Units} units and {with[n].Buildings} buildings of {with[n].All} units lost; gold taken {with[n].Gold}; worst tick {with[n].Worst:F0} ms, without {without[n].Worst:F0}; {with[n].Average:F2} and {without[n].Average:F2} ms a tick");
        foreach ((string name, Played[] all) in ((string, Played[])[])[("with", with), ("without", without)])
        {
            int places = MapFile.Plan(map).Starts.Length;
            var won = new int[places];
            var played = new int[places];
            foreach (Played p in all) for (int q = 0; q < p.Match.Players.Length; q++) { played[p.Match.World.StartOf(q)]++; if (p.Match.Winner == p.Match.World.SideOf(q)) won[p.Match.World.StartOf(q)]++; }
            Console.WriteLine($"{name}: {all.Average(p => p.Minutes):F1} min, finished {all.Count(p => p.Match.Winner >= 0)}/{matches}, sides {string.Join(":", Enumerable.Range(0, all[0].Match.World.Sides).Select(s => all.Count(p => p.Match.Winner == s)))}, wins from each start place {string.Join(" ", won.Select((w, n) => $"{w}/{played[n]}"))}, units lost {all.Average(p => p.All):F0}, to the land {all.Average(p => p.Units):F2}, its buildings {all.Average(p => p.Buildings):F2}");
        }
        return faults;
    }

    private sealed record Played(Match Match, double Minutes, int Units, int Buildings, int All, int Gold, double Worst, double Average);

    private static Played Play(MatchSetup setup)
    {
        var match = new Match(setup);
        World world = match.World;
        world.KeepEvents = true;
        int units = 0, buildings = 0, all = 0, gold = 0;
        double worst = 0, total = 0;
        while (match.Winner < 0 && world.Tick < 45 * 1200)
        {
            int[] left = [.. match.Gold.TakeLast(match.Wild.All.Length).Select(g => g.Left)];
            long start = Stopwatch.GetTimestamp();
            match.Step();
            double time = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            (worst, total) = (Math.Max(worst, time), total + time);
            int k = 0;
            foreach (GoldField field in match.Gold.TakeLast(match.Wild.All.Length)) gold += Math.Max(0, left[k++] - field.Left);
            bool wild = match.Wild.Known(world.Tick) != null;
            foreach (Event e in world.Events)
            {
                if (e.Kind is not (EventKind.Destroyed or EventKind.Drowned)) continue;
                bool building = world.Kind[e.Unit] == Mover.Fixed;
                if (!building) all++;
                if (wild && e.Kind == EventKind.Destroyed && e.Other == -1) { if (building) buildings++; else units++; }
            }
            world.Events.Clear();
        }
        return new Played(match, world.Tick / 1200.0, units, buildings, all, gold, worst, total / world.Tick);
    }

    /// <summary>Lets the land of one place wake, and looks at the ground before and after it.</summary>
    private static int Place(string map, string id, int place, bool pictures)
    {
        var match = new Match(MatchSetup.Teams(5, map, "1v1") with { Players = [new(0), new(1)] });
        match.WakeAt(place, 80 * Tide.TicksPerSecond);
        Upheaval one = match.Wild.All[0];
        Map land = match.World.Map;
        int[] before = [.. land.Ground];
        double worst = 0, last = 0;
        long gone = 0;
        while (match.World.Tick <= one.Until)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            last = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (match.World.Tick <= one.Until) worst = Math.Max(worst, last);
            gone++;
        }
        // From the arms at both sides: whether somebody gets across while the sea is high, and how far that is.
        WildPlace plan = WildPlan.Of(id)!.Places[place];
        long From(int[] p) => (long)(p[0] / 1000 - plan.Gift[0]) * (p[0] / 1000 - plan.Gift[0]) + (long)(p[1] / 1000 - plan.Gift[1]) * (p[1] / 1000 - plan.Gift[1]);
        int[][] near = [.. land.Plan.Starts.Select(s => s.Land).OrderBy(From).Take(2)];
        int high = land.Ground[land.CellAt(plan.Gift[0] * 1000, plan.Gift[1] * 1000)];
        Console.WriteLine($"place {place + 1}: {one.Kind}, gold on {high / 1000.0:F1} m, {Math.Sqrt(From(near[0])):F0} and {Math.Sqrt(From(near[1])):F0} m from the two next start places; steps at most {worst:F0} ms, the last one {last:F0} ms");
        if (one.Cells.Length == 0) return 0;
        int[] ends = one.Kind == WildKind.Volcano ? [.. plan.Streams.Skip(1).Select(s => land.CellAt(s[^1].X * 1000, s[^1].Z * 1000))] : [.. near.Select(n => land.CellAt(n[0], n[1]))];
        (int was, int now) = (Dry(land, before, ends[0], ends[1]), Dry(land, land.Ground, ends[0], ends[1]));
        int low = one.Tops.Count(t => t + Map.WadeDepth <= Tide.FloodLevel);
        Console.WriteLine($"place {place + 1}: {one.Cells.Length} cells, the last after {one.When[^1] / 20} s; {one.Rocks.Length} rocks; steps of the lava at most {worst:F0} ms, the last one {last:F0} ms; from side to side on dry ground: before {was} m, after {now} m; cells that still drown: {low}; gold on {(land.NeverCloses(Mover.Land, match.Gold[^1].Cell) ? "dry" : "WET")} ground");
        if (pictures) File.WriteAllLines($"wild-{id}-{place + 1}.csv", one.Cells.Select((c, n) => $"{c % land.Width * 2},{c / land.Width * 2},{one.When[n]},{one.Tops[n]},{before[c]}"));
        return now < 0 ? 1 : 0;
    }

    private static int Dry(Map land, int[] ground, int from, int to)
    {
        var far = new Dictionary<int, int> { [from] = 0 };
        var queue = new Queue<int>([from]);
        while (queue.TryDequeue(out int cell))
        {
            if (cell == to) return far[cell] * Map.CellSize / 1000;
            foreach (int step in (ReadOnlySpan<int>)[-1, 1, -land.Width, land.Width])
            {
                int next = cell + step;
                if (!land.InGrid(next) || far.ContainsKey(next) || ground[next] + Map.WadeDepth < Tide.FloodLevel || Math.Abs(ground[next] - ground[cell]) > Map.MaxStep) continue;
                far[next] = far[cell] + 1;
                queue.Enqueue(next);
            }
        }
        return -1;
    }
}
