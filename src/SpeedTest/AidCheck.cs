using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>What the aids of the conquest are worth: two equal computers, one of them with an aid, each match twice with the sides changed. And where they stand on each start place.</summary>
internal static class AidCheck
{
    // The pairs of MatchChoice.Neighbours, numbers from 1 on.
    private static readonly (string Map, (int One, int Other)[] Pairs)[] _neighbours =
    [
        ("Storm Coast", [(1, 8), (5, 6)]),
        ("Salt Coast", [(3, 4), (6, 7), (7, 8)]),
        ("Great Delta", [(1, 2), (4, 5), (5, 6), (6, 7)]),
        ("Northern Fjords", [(6, 7), (1, 8)]),
        ("Coral Isles", [(1, 2), (2, 3), (3, 4), (1, 8)]),
    ];

    public static int Show(string? map, SeaSpeed sea, string[] args)
    {
        if (args.Contains("where")) return Where(map, sea);
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        int matches = args.Length > 1 && int.TryParse(args[1], out int asked) ? asked : 6, minutes = int.Parse(Word("minutes", "45")), times = int.Parse(Word("times", "1"));
        BotLevel level = args.Skip(1).Select(a => Enum.TryParse(a, true, out BotLevel known) && !int.TryParse(a, out _) ? known : (BotLevel?)null).FirstOrDefault(l => l != null) ?? BotLevel.Medium;
        ulong from = ulong.Parse(Word("from", "1"));
        // Each line of the table: a name, and what one side starts with.
        (string Name, Aid[] Aids)[] kinds = [.. Enum.GetValues<Aid>().Select(a => ($"{a}", Enumerable.Repeat(a, times).ToArray())), ("All", [.. Enum.GetValues<Aid>().SelectMany(a => Enumerable.Repeat(a, Match.MostAids))])];
        if (Word("only", "") is { Length: > 0 } only) kinds = [.. kinds.Where(k => only.Split(',').Contains(k.Name, StringComparer.OrdinalIgnoreCase))];
        // A set of several against another one, or against nothing.
        Aid[] Set(string name) => [.. Word(name, "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(a => Enum.Parse<Aid>(a, true))];
        if (Set("set") is { Length: > 0 } set) kinds = [("Set", set)];
        Aid[] against = Set("against");
        var places = _neighbours.Where(n => map == null || n.Map == map).ToArray();
        // How the two grow, to find out what an aid is good for.
        bool why = args.Contains("why");
        var results = new (bool? Won, double Minutes, ulong Print, int Side)[kinds.Length, matches];
        var seen = new double[kinds.Length, 40, 2, 4];
        var count = new int[kinds.Length, 40];
        long begun = Stopwatch.GetTimestamp();
        Parallel.For(0, kinds.Length * matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "3")) }, job =>
        {
            (int kind, int n) = (job % kinds.Length, job / kinds.Length);
            int pair = n / 2 + (int)from - 1, side = n % 2;
            (string name, (int One, int Other)[] pairs) = places[pair % places.Length];
            (int one, int other) = pairs[pair / places.Length % pairs.Length];
            Union union = pair / places.Length % 2 == pair % 2 ? Union.Nato : Union.Soviet; // both have the same one
            string? country = args.Contains("countries") ? Country.All.Where(c => c.Union == union).ElementAt(pair / places.Length / 2 % 5).Id : null;
            var match = new Match(new MatchSetup(from + (ulong)(n / 2), [.. new[] { one, other }.Select((start, p) => new PlayerSetup((byte)p, level, Country: country, Army: union, Start: start - 1, Aids: p == side ? kinds[kind].Aids : against.Length > 0 ? against : null))], Map: name, Mode: MatchMode.Bases, Sea: sea));
            while (match.Winner < 0 && match.World.Tick < minutes * 1200)
            {
                match.Step();
                if (!why || match.World.Tick % 2400 != 0) continue;
                lock (seen)
                {
                    int m = match.World.Tick / 2400 - 1;
                    count[kind, m]++;
                    for (int p = 0; p < 2; p++)
                    {
                        int who = p == side ? 0 : 1;
                        seen[kind, m, who, 0] += match.Players[p].Income;
                        seen[kind, m, who, 1] += match.ArmySize(p);
                        seen[kind, m, who, 2] += match.Players[p].Spent;
                        seen[kind, m, who, 3] += match.World.LostInBattle[p];
                    }
                }
            }
            results[kind, n] = (match.Winner < 0 ? null : match.Winner == side, match.World.Tick / 1200.0, match.Fingerprint(), side);
            if (args.Contains("story")) Console.WriteLine($"{kinds[kind].Name,-8} seed {match.Setup.Seed} {name} {one}-{other} {union} {country} side {side}: {(match.Winner < 0 ? "open" : match.Winner == side ? "won" : "LOST")} after {match.World.Tick / 1200.0:F1} min, {match.Fingerprint():X16}");
        });
        Console.WriteLine($"{level} against {level}, {sea}, {matches} matches each from seed {from}, one side with the aid{(times > 1 ? $" {times} times" : "")}, {Stopwatch.GetElapsedTime(begun).TotalSeconds:F0} s");
        for (int k = 0; k < kinds.Length; k++)
        {
            var all = Enumerable.Range(0, matches).Select(n => results[k, n]).ToArray();
            int won = all.Count(r => r.Won == true), lost = all.Count(r => r.Won == false);
            double share = (won + (matches - won - lost) / 2.0) / matches;
            Console.WriteLine($"  {kinds[k].Name,-9} won {won,3} lost {lost,3} open {matches - won - lost,2}: {100 * share,3:F0}% (error {100 * Math.Sqrt(share * (1 - share) / matches):F0}), {all.Average(r => r.Minutes):F1} min on average, the shortest {all.Min(r => r.Minutes):F1}");
            for (int m = 0; why && m < 40 && count[k, m] > 0; m++)
                Console.WriteLine($"    {2 * m + 2,2} min, {count[k, m],3} matches, with and without: income {seen[k, m, 0, 0] / count[k, m]:F0} {seen[k, m, 1, 0] / count[k, m]:F0}, army {seen[k, m, 0, 1] / count[k, m]:F1} {seen[k, m, 1, 1] / count[k, m]:F1}, spent {seen[k, m, 0, 2] / count[k, m]:F0} {seen[k, m, 1, 2] / count[k, m]:F0}, lost {seen[k, m, 0, 3] / count[k, m]:F1} {seen[k, m, 1, 3] / count[k, m]:F1}");
        }
        return 0;
    }

    /// <summary>What stands where at the start with three of each: in m from the middle of the base, and what found no place.</summary>
    private static int Where(string? only, SeaSpeed sea)
    {
        Aid[] all = [.. Enum.GetValues<Aid>().SelectMany(a => Enumerable.Repeat(a, Match.MostAids))];
        foreach (MapPlan plan in MapFile.All.Where(m => only == null ? !m.Practice : m.Title == only))
            foreach (Union union in Enum.GetValues<Union>())
            {
                long begun = Stopwatch.GetTimestamp();
                var match = new Match(new MatchSetup(3, [.. Enumerable.Range(0, plan.Starts.Length).Select(n => new PlayerSetup((byte)n, null, Army: union, Start: plan.Starts.Length == 2 ? null : n, Aids: all))], Map: plan.Title, Mode: MatchMode.Bases, Sea: sea));
                World world = match.World;
                Console.WriteLine($"{plan.Title}, {union}, {Stopwatch.GetElapsedTime(begun).TotalMilliseconds:F0} ms");
                for (int p = 0; p < match.Players.Length; p++)
                {
                    int home = world.Map.Home(world.StartOf(p), Mover.Land), front = world.Map.Front(world.StartOf(p));
                    string Place(int cell) => $"{(cell % world.Map.Width - home % world.Map.Width) * 2},{(cell / world.Map.Width - home / world.Map.Width) * 2}";
                    Console.WriteLine($"  start {world.StartOf(p) + 1}, front {Place(front)}, money {match.Players[p].Money}: " + string.Join("  ", Enumerable.Range(0, world.Count).Where(i => world.Player[i] == p).Select(i => $"{world.TypeOf(i).Id} {Place(world.CellOf(i))}"))
                        + "  walls " + string.Join(" ", world.Walls.Where(w => w.Player == p).GroupBy(w => w.Line).Select(l => $"{Place(l.First().Cell)} to {Place(l.Last().Cell)} ({l.Count()})")));
                }
            }
        return 0;
    }
}
