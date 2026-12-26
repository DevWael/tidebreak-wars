using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whole matches with more than two teams: who goes out when, who wins, how long a tick takes, and what each start place is worth.</summary>
internal static class Teams
{
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, MatchMode mode, bool story, ulong from, int threads, SeaSpeed sea)
    {
        var lines = new string[matches];
        var results = new (Match Match, double[] Times, int[] Fell)[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(MatchSetup.Teams(from + (ulong)n, map, teams, level, mode: mode) with { Sea = sea }, minutes, story && n == 0));
        int places = results[0].Match.World.Map.Plan.Starts.Length;
        int[] played = new int[places], won = new int[places], place = new int[places], sideWon = new int[results[0].Match.World.Sides];
        foreach ((Match match, double[] times, int[] fell) in results)
        {
            World world = match.World;
            double[] sorted = [.. times.Order()];
            Console.WriteLine($"seed {match.Setup.Seed}: {(match.Winner < 0 ? "open" : $"side {match.Winner} wins")} after {world.Tick / 1200.0:F1} min; ms a tick: average {times.Average():F2}, 99% {sorted[(int)(times.Length * 0.99)]:F2}, worst {sorted[^1]:F1}; starts {string.Join(" ", match.Players.Select((_, p) => world.StartOf(p)))}; fingerprint {match.Fingerprint():X16}");
            if (match.Winner >= 0) sideWon[match.Winner]++;
            for (int p = 0; p < match.Players.Length; p++)
            {
                played[world.StartOf(p)]++;
                if (match.Winner == world.SideOf(p)) won[world.StartOf(p)]++;
                // Who is still there comes before who fell, and the larger army first.
                (int, int) Strength(int side) => (fell[side], Enumerable.Range(0, match.Players.Length).Where(q => world.SideOf(q) == side).Sum(match.ArmySize));
                place[world.StartOf(p)] += 1 + Enumerable.Range(0, world.Sides).Count(side => side != world.SideOf(p) && Strength(side).CompareTo(Strength(world.SideOf(p))) > 0);
            }
        }
        Console.WriteLine($"wins of each side: {string.Join(" ", sideWon)}");
        Console.WriteLine($"wins from each start place: {string.Join(" ", won.Select((w, n) => $"{w}/{played[n]}"))}");
        Console.WriteLine($"place at the end from each start place, on average: {string.Join(" ", place.Select((sum, n) => $"{(double)sum / Math.Max(1, played[n]):F1}"))}");
        return 0;
    }

    /// <summary>Every start place against every other, half of the matches with the two players changed: shows which place is too strong, and against whom.</summary>
    /// <param name="only">Just some of them, counted from 1, like "1-2,3-4".</param>
    public static int Pairs(string map, int each, BotLevel level, ulong from, bool known, string? only, SeaSpeed sea)
    {
        int starts = MapFile.Plan(map).Starts.Length, open = 0;
        var jobs = (from a in Enumerable.Range(0, starts) from b in Enumerable.Range(a + 1, starts - a - 1) where only == null || only.Split(',').Contains($"{a + 1}-{b + 1}") from n in Enumerable.Range(0, each) select (a, b, n)).ToArray();
        if (jobs.Length == 0) throw new ArgumentException($"no pair of the {starts} start places is in '{only}': write the smaller number first, like 1-2");
        var won = new int[starts, starts];
        Parallel.ForEach(jobs, job =>
        {
            int[] seats = job.n % 2 == 0 ? [job.a, job.b] : [job.b, job.a];
            MatchSetup setup = MatchSetup.Teams(from + (ulong)job.n / 2, map, "1v1", level) with { Sea = sea, MapKnown = known };
            var match = new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Start = seats[n] })] });
            while (match.Winner < 0 && match.World.Tick < 45 * 60 * Tide.TicksPerSecond) match.Step();
            if (match.Winner < 0) Interlocked.Increment(ref open);
            else Interlocked.Increment(ref won[seats[match.Winner], seats[1 - match.Winner]]);
        });
        foreach ((int a, int b) in jobs.Select(j => (j.a, j.b)).Distinct()) Console.WriteLine($"start place {a + 1} against {b + 1}: {won[a, b]}:{won[b, a]}");
        Console.WriteLine($"not finished: {open}");
        return 0;
    }

    private static (Match, double[], int[]) Play(MatchSetup setup, int minutes, bool story)
    {
        var match = new Match(setup);
        var times = new List<double>();
        int[] fell = [.. Enumerable.Repeat(int.MaxValue, match.World.Sides)]; // when each side went out
        if (story) match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            for (int side = 0; side < match.World.Sides && match.HasBases; side++)
            {
                if (fell[side] < int.MaxValue || !match.IsOut(side)) continue;
                fell[side] = match.World.Tick;
                if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: side {side} is out");
            }
            if (!story) continue;
            match.World.Events.Clear();
            if (match.World.Tick % 2400 != 0) continue;
            int units = Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]);
            Console.WriteLine($"  {match.World.Tick / 1200,3} min, {units,4} units and buildings, {times.TakeLast(2400).Average():F2} ms a tick, queue {match.World.Waiting}; " +
                (match.HasBases ? "army and income: " + string.Join("  ", match.Players.Select((p, n) => $"{match.ArmySize(n)}/{p.Income}")) : "points: " + string.Join(" ", match.Points.Select(p => p / 20))));
        }
        return (match, [.. times], fell);
    }
}
