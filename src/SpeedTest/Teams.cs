using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whole matches with more than two teams: who goes out when, who wins, how long a tick takes, and what each start place is worth.</summary>
internal static class Teams
{
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, MatchMode mode, bool story, ulong from, int threads, SeaSpeed sea)
    {
        var lines = new string[matches];
        var results = new (Match Match, double[] Times)[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(MatchSetup.Teams(from + (ulong)n, map, teams, level, mode: mode) with { Sea = sea }, minutes, story && n == 0));
        int places = results[0].Match.World.Map.Plan.Starts.Length;
        int[] played = new int[places], won = new int[places], sideWon = new int[results[0].Match.World.Sides];
        foreach ((Match match, double[] times) in results)
        {
            World world = match.World;
            double[] sorted = [.. times.Order()];
            Console.WriteLine($"seed {match.Setup.Seed}: {(match.Winner < 0 ? "open" : $"side {match.Winner} wins")} after {world.Tick / 1200.0:F1} min; ms a tick: average {times.Average():F2}, 99% {sorted[(int)(times.Length * 0.99)]:F2}, worst {sorted[^1]:F1}; starts {string.Join(" ", match.Players.Select((_, p) => world.StartOf(p)))}; fingerprint {match.Fingerprint():X16}");
            if (match.Winner >= 0) sideWon[match.Winner]++;
            for (int p = 0; p < match.Players.Length; p++)
            {
                played[world.StartOf(p)]++;
                if (match.Winner == world.SideOf(p)) won[world.StartOf(p)]++;
            }
        }
        Console.WriteLine($"wins of each side: {string.Join(" ", sideWon)}");
        Console.WriteLine($"wins from each start place: {string.Join(" ", won.Select((w, n) => $"{w}/{played[n]}"))}");
        return 0;
    }

    private static (Match, double[]) Play(MatchSetup setup, int minutes, bool story)
    {
        var match = new Match(setup);
        var times = new List<double>();
        var outs = new HashSet<int>();
        if (story) match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (!story) continue;
            for (int side = 0; side < match.World.Sides; side++) if (match.HasBases && match.IsOut(side) && outs.Add(side)) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: side {side} is out");
            match.World.Events.Clear();
            if (match.World.Tick % 2400 != 0) continue;
            int units = Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]);
            Console.WriteLine($"  {match.World.Tick / 1200,3} min, {units,4} units and buildings, {times.TakeLast(2400).Average():F2} ms a tick, queue {match.World.Waiting}; " +
                (match.HasBases ? "army and income: " + string.Join("  ", match.Players.Select((p, n) => $"{match.ArmySize(n)}/{p.Income}")) : "points: " + string.Join(" ", match.Points.Select(p => p / 20))));
        }
        return (match, [.. times]);
    }
}
