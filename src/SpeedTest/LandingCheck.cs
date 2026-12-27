using TidebreakWars.Rules;

/// <summary>Where landing ships reach the bases of others, on each map.</summary>
internal static class LandingCheck
{
    private sealed record Result(Match Match, int Landings, int In, int Out, int Lost, int Longest, int Bought, double Average, double Worst, long Won, long Paid);

    /// <summary>What landings are worth to the computer: in each match the sides with an even number land and the others do not, and in the next match it is the other way round.</summary>
    public static int Show(string map, int matches, BotLevel level, SeaSpeed sea, string[] args)
    {
        string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Said("from", "1"));
        int minutes = int.Parse(Said("minutes", "40"));
        Builder.Landless = (match, player) => args.Contains("nobody") || !args.Contains("all") && match.Setup.Players[player].Side % 2 != (int)(match.Setup.Seed % 2);
        var results = new Result[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "3")) }, n =>
        {
            MatchSetup setup = MatchSetup.Teams(from + (ulong)n, map, Said("teams", "1v1"), level) with { Landmarks = !args.Contains("bare"), Sea = sea };
            int soviet = (int)((from + (ulong)n) / 2 % 2);
            results[n] = Play(setup with { Players = [.. setup.Players.Select((p, i) => p with { Army = i % 2 == soviet ? Union.Soviet : Union.Nato })] }, args.Contains("story"), minutes);
        });
        int with = results.Count(r => r.Match.Winner >= 0 && r.Match.Winner % 2 == (int)(r.Match.Setup.Seed % 2)), open = results.Count(r => r.Match.Winner < 0);
        Console.WriteLine($"{map}, {Said("teams", "1v1")}, {level}, {sea}: with landings {with}, without {matches - with - open}, open {open}; {results.Average(r => r.Match.World.Tick / 1200.0):F1} min");
        Console.WriteLine($"in each match: transports {results.Average(r => r.Bought):F1}, landings {results.Average(r => r.Landings):F1}, went in {results.Average(r => r.In):F1}, came out {results.Average(r => r.Out):F1}, transports lost {results.Average(r => r.Lost):F1}, longest anybody stood ashore idle {results.Max(r => r.Longest)} s; ms a tick {results.Average(r => r.Average):F2}, worst {results.Max(r => r.Worst):F0}; near those ashore fell {results.Average(r => r.Won):F0}, of the landings {results.Average(r => r.Paid):F0} money");
        return 0;

        static Result Play(MatchSetup setup, bool story, int minutes)
        {
            var match = new Match(setup);
            World world = match.World;
            world.KeepEvents = true;
            int went = 0, came = 0, lost = 0, bought = 0, longest = 0;
            long won = 0, paid = 0;
            var stood = new int[world.X.Length];
            double all = 0, worst = 0;
            void Tell(string what) { if (story) lock (Console.Out) Console.WriteLine($"  seed {setup.Seed} {world.Tick / 1200}:{world.Tick / 20 % 60:00} {world.Map.Clock.Phase(world.Tick),-7} {what}"); }
            var parties = new HashSet<int>();
            var ashore = new HashSet<int>();
            var stages = new string[setup.Players.Length];
            while (match.Winner < 0 && world.Tick < minutes * 1200)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                world.Events.Clear();
                match.Step();
                double ms = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                (all, worst) = (all + ms, Math.Max(worst, world.Tick > 200 ? ms : 0));
                foreach (Event e in world.Events)
                {
                    if (e.Kind is EventKind.Destroyed or EventKind.Drowned && !world.TypeOf(e.Unit).IsOfPlace)
                    {
                        // What the landings cost, and what falls near those who are ashore.
                        int owner = world.Player[e.Unit];
                        if (parties.Contains(e.Unit)) paid += world.TypeOf(e.Unit).Cost;
                        else if (e.Kind == EventKind.Destroyed && ashore.Any(a => world.Player[a] % 2 != owner % 2 && world.Map.Between(world.CellOf(a), world.CellOf(e.Unit)) < 70_000L * 70_000)) won += world.TypeOf(e.Unit).Cost;
                    }
                    if (e.Kind == EventKind.Boarded) went++;
                    else if (e.Kind == EventKind.WentOut) came++;
                    else if (e.Kind == EventKind.Arrived && world.TypeOf(e.Unit).Seats > 0) bought++;
                    else if (e.Kind == EventKind.Destroyed && world.TypeOf(e.Unit).Seats > 0) { lost++; Tell($"{world.TypeOf(e.Unit).Name} of {world.Player[e.Unit]} is lost"); }
                }
                if (world.Tick % 20 != 0) continue;
                parties.Clear();
                ashore.Clear();
                for (int p = 0; p < setup.Players.Length; p++)
                    if (match.BuilderOf(p) is { } builder)
                    {
                        parties.UnionWith(builder.OnLanding);
                        ashore.UnionWith(builder.Ashore);
                        string now = builder.LandingNow;
                        if (now[..4] != (stages[p] ?? "None")[..4]) Tell($"player {p}: {now}");
                        stages[p] = now;
                        foreach (int i in builder.Ashore)
                        {
                            stood[i] = world.Order[i] == OrderKind.None && world.Aim[i] < 0 ? stood[i] + 1 : 0;
                            longest = Math.Max(longest, stood[i]);
                        }
                    }
            }
            int landings = Enumerable.Range(0, setup.Players.Length).Sum(p => match.BuilderOf(p)?.Landings ?? 0);
            Tell($"destroyed for {won}, lost for {paid}");
            Tell($"over: winner {match.Winner}, {landings} landings, {match.Fingerprint():X16}");
            return new Result(match, landings, went, came, lost, longest, bought, all / Math.Max(1, world.Tick), worst, won, paid);
        }
    }

    public static int Shores()
    {
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Title.Contains("ractice")))
        {
            var map = new Map(plan.Title, 1, MatchMode.Bases);
            var world = new World(1, 10, WorldSettings.WithBases, map: map, sides: [.. plan.Starts.Select((_, n) => (byte)n)]);
            var rows = new List<string>();
            for (int to = 0; to < plan.Starts.Length; to++)
            {
                int home = map.Home(to, Mover.Land), from = (to + 1) % plan.Starts.Length;
                long t = System.Diagnostics.Stopwatch.GetTimestamp();
                (int water, int shore) = world.LandingAt(home, map.Harbour(from), Mover.Land, 300_000);
                double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                (_, int side) = world.LandingAt(home, map.Harbour(from), Mover.Land, 300_000, 110_000);
                double Metres(int cell) => cell < 0 ? -1 : Math.Sqrt(map.Between(home, cell)) / 1000;
                rows.Add($"{Metres(shore):F0}/{Metres(side):F0} m, harbour {Metres(map.Harbour(to)):F0}, front {Metres(map.Front(to)):F0} ({ms:F0} ms)");
            }
            Console.WriteLine($"{plan.Title,-18} {map.Wide}x{map.High}  {string.Join(" | ", rows)}");
        }
        return 0;
    }
}
