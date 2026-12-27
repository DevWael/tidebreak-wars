using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>What the players of whole matches earn, from what, and what becomes of their base vehicles.</summary>
internal static class Economy
{
    private const int Minute = 60 * Tide.TicksPerSecond;

    private sealed class Result
    {
        public ulong Seed;
        public int Winner = -1, Ticks, Made, Settled, Lost, Fallen;
        public int Trucks, TrucksLost, Trips;
        public double Time, Worst;
        public readonly List<double[]> From = [];   // the same for each source
        public readonly List<long> Earned = [];     // of all players who are still there, for each minute, on average
        public readonly List<string> Story = [];
    }

    public static int Show(string map, string teams, int matches, BotLevel level, string[] args)
    {
        string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        int minutes = int.Parse(Said("minutes", "30"));
        ulong from = ulong.Parse(Said("from", "1"));
        string[] without = Said("without", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var results = new Result[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "3")) }, n =>
        {
            MatchSetup setup = MatchSetup.Teams(from + (ulong)n, map, teams, level) with { UnlimitedMoney = args.Contains("rich"), Landmarks = args.Contains("places") };
            if (without.Length > 0) setup = setup with { Forbidden = without };
            results[n] = Play(setup, minutes);
        });
        foreach (Result r in results)
        {
            Console.WriteLine($"seed {r.Seed}: {(r.Winner < 0 ? "open" : $"side {r.Winner} wins")} after {r.Ticks / (double)Minute:F1} min, {r.Time:F2} ms a tick, worst {r.Worst:F0}; base vehicles made {r.Made}, unfolded {r.Settled}, lost on the way {r.Lost}, second bases fallen {r.Fallen}");
            if (args.Contains("story")) foreach (string line in r.Story) Console.WriteLine("  " + line);
        }
        Console.WriteLine("earned so far by each player, on average of those who are there:");
        foreach (int minute in (int[])[5, 10, 15, 20, 25, 30, 40]) if (results.Where(r => r.Earned.Count >= minute).ToArray() is { Length: > 0 } there) Console.WriteLine($"  after {minute} min ({there.Length} matches): {there.Average(r => r.Earned[minute - 1]):F0}");
        Console.WriteLine("from: " + string.Join(", ", Enum.GetNames<Source>()));
        foreach (int minute in (int[])[5, 10, 20, 30, 40]) if (results.Where(r => r.From.Count >= minute).ToArray() is { Length: > 0 } there) Console.WriteLine($"  after {minute} min: {string.Join(" ", Enumerable.Range(0, Enum.GetNames<Source>().Length).Select(s => $"{there.Average(r => r.From[minute - 1][s]),7:F0}"))}");
        Console.WriteLine($"trucks {results.Sum(r => r.Trucks)}, lost {results.Sum(r => r.TrucksLost)}, loads brought {results.Sum(r => r.Trips)}");
        Console.WriteLine($"finished {results.Count(r => r.Winner >= 0)} of {matches}, {results.Average(r => r.Ticks) / Minute:F1} min on average; first side won {results.Count(r => r.Winner == 0)}; made {results.Sum(r => r.Made)}, unfolded {results.Sum(r => r.Settled)}, lost on the way {results.Sum(r => r.Lost)}, second bases fallen {results.Sum(r => r.Fallen)}; {results.Average(r => r.Time):F2} ms a tick");
        return 0;
    }

    private static Result Play(MatchSetup setup, int minutes)
    {
        var result = new Result { Seed = setup.Seed };
        var match = new Match(setup);
        World world = match.World;
        world.KeepEvents = true;
        long all = 0;
        while (match.Winner < 0 && world.Tick < minutes * Minute)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            all += (long)(ms * 1000);
            result.Worst = Math.Max(result.Worst, ms);
            foreach (Event e in world.Events)
            {
                string at = $"{world.Tick / (double)Minute:F1} min: player ", place = $"({e.X / 1000},{e.Y / 1000})";
                bool vehicle = e.Unit >= 0 && e.Unit < world.Count && world.TypeOf(e.Unit).Role == Role.BaseVehicle, command = e.Unit >= 0 && e.Unit < world.Count && world.TypeOf(e.Unit).Role == Role.Command;
                bool truck = e.Unit >= 0 && e.Unit < world.Count && world.TypeOf(e.Unit).Role == Role.GoldTruck;
                if (e.Kind == EventKind.Arrived && truck) result.Trucks++;
                if (e.Kind is EventKind.Destroyed or EventKind.Drowned && truck) { result.TrucksLost++; result.Story.Add($"{at}{world.Player[e.Unit]} loses a truck at {place}: {e.Kind}"); }
                if (e.Kind == EventKind.GoldBrought) result.Trips++;
                if (e.Kind == EventKind.Arrived && vehicle) { result.Made++; result.Story.Add($"{at}{world.Player[e.Unit]} has a base vehicle, start {world.StartOf(world.Player[e.Unit]) + 1}"); }
                else if (e.Kind == EventKind.Unfolded) { result.Settled++; result.Story.Add($"{at}{e.Other} has unfolded at {place}"); }
                else if (e.Kind is EventKind.Destroyed or EventKind.Drowned && vehicle) { result.Lost++; result.Story.Add($"{at}{world.Player[e.Unit]} loses his vehicle at {place}: {e.Kind}"); }
                else if (e.Kind == EventKind.Destroyed && command) { result.Fallen++; result.Story.Add($"{at}{world.Player[e.Unit]} loses a base at {place}"); }
                else if (e.Kind == EventKind.Refused && world.Types[e.Other].Role == Role.Command) result.Story.Add($"{at}{e.Unit} is refused a place for a base");
                else if (e.Kind == EventKind.PlayerOut || e.Kind == EventKind.SideOut) result.Story.Add($"{at}{e.Unit} is out");
            }
            world.Events.Clear();
            if (world.Tick % Minute == 0) result.Earned.Add((long)match.Players.Where(p => !p.Out).Average(p => p.Earned));
            if (world.Tick % Minute == 0) result.From.Add([.. Enum.GetValues<Source>().Select(s => match.Players.Where(p => !p.Out).Average(p => (double)p.EarnedFrom(s)))]);
        }
        (result.Winner, result.Ticks, result.Time) = (match.Winner, world.Tick, all / 1000.0 / Math.Max(1, world.Tick));
        return result;
    }
}
