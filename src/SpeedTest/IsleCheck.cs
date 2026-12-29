using System.Diagnostics;
using TidebreakWars.NewCoast;
using TidebreakWars.Rules;

/// <summary>Matches against the walking island with computers in place of the players. docs/walking-island.md has what came out.</summary>
internal static class IsleCheck
{
    private static bool args2;
    private sealed record Result(ulong Seed, bool Won, bool Open, int Seconds, int Act2, int Act3, int Gone, int Legs, int Lost, double Average, double Worst, string Ways);

    public static int Run(string[] args)
    {
        string? Word(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int count = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 4, players = int.Parse(Word("players") ?? "1"), threads = int.Parse(Word("threads") ?? "3");
        BotLevel level = args.Length > 1 && Enum.TryParse(args[1], true, out BotLevel l) ? l : BotLevel.Medium, own = Enum.TryParse(Word("of"), true, out BotLevel o) ? o : level;
        ulong from = ulong.Parse(Word("from") ?? "1");
        bool story = args.Contains("story") || args.Contains("units");
        args2 = args.Contains("units");
        _ = new Map(SkerryBay.Title);
        var results = new Result[count];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, k => results[k] = Play(from + (ulong)k, level, own, players, story));
        foreach (Result r in results)
            Console.WriteLine($"{r.Seed,4} {(r.Open ? "open" : r.Won ? "won " : "lost")} after {Time(r.Seconds)}, second act {Time(r.Act2)}, third {Time(r.Act3)}, {r.Gone} of 14 parts gone, {r.Legs} legs, {r.Lost} units lost, tick {r.Average:0.0} ms, worst {r.Worst:0}");
        double[] times = [.. results.Select(r => r.Seconds / 60.0).Order()];
        Console.WriteLine($"{level} island, {players} x {own}: won {results.Count(r => r.Won)} of {count}, {times.Average():0.0} minutes on average ({times[0]:0.0} to {times[^1]:0.0}), {results.Average(r => r.Gone):0.0} parts gone, heart open in {results.Count(r => r.Act3 > 0)}");
        return 0;
    }

    private static string Time(int seconds) => seconds <= 0 ? " - " : $"{seconds / 60}:{seconds % 60:00}";

    private static Result Play(ulong seed, BotLevel level, BotLevel own, int players, bool story)
    {
        string[] countries = [.. Country.All.Select(c => c.Id)];
        MatchSetup setup = MatchSetup.AgainstIsle(seed, SkerryBay.Title, level, [.. Enumerable.Repeat((BotLevel?)own, players)]);
        setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = countries[(int)((seed * 7 + (ulong)n * 3) % (ulong)countries.Length)] })] };
        var match = new Match(setup);
        World world = match.World;
        world.KeepEvents = true;
        Isle isle = match.Isle!;
        int act2 = 0, act3 = 0;
        double all = 0, worst = 0;
        var clock = new Stopwatch();
        var killers = new SortedDictionary<string, int>();
        while (match.Winner < 0 && world.Tick < 60 * 60 * Tide.TicksPerSecond)
        {
            world.Events.Clear();
            clock.Restart();
            match.Step();
            double ms = clock.Elapsed.TotalMilliseconds;
            all += ms;
            worst = Math.Max(worst, ms);
            if (isle.Act >= 2 && act2 == 0) act2 = world.Tick / Tide.TicksPerSecond;
            if (isle.Act == 3 && act3 == 0) act3 = world.Tick / Tide.TicksPerSecond;
            if (!story) continue;
            foreach (Event e in world.Events) if (e.Kind == EventKind.Destroyed && world.Player[e.Unit] < players && !world.TypeOf(e.Unit).IsBuilding) { string by = e.Other >= 0 && e.Other < world.Count ? world.TypeOf(e.Other).Name : "mark " + e.Other; killers[by] = killers.GetValueOrDefault(by) + 1; }

            foreach (Event e in world.Events) if (e.Kind == EventKind.Destroyed && world.Player[e.Unit] < players && world.TypeOf(e.Unit).IsBuilding) Console.WriteLine($"  {Time(world.Tick / Tide.TicksPerSecond)} loses {world.TypeOf(e.Unit).Name} at {e.X / 1000},{e.Y / 1000}");
            foreach (Event e in world.Events)
                if (e.Kind is EventKind.IsleTurns or EventKind.IslePartGone or EventKind.IsleFalls)
                    Console.WriteLine($"  {Time(world.Tick / Tide.TicksPerSecond)} {e.Kind} {(e.Kind == EventKind.IslePartGone ? IslePlan.Parts[e.Unit].Kind.ToString() + e.Unit : e.Kind == EventKind.IsleTurns && e.Unit >= 0 ? ((IsleState)e.Unit).ToString() : $"{e.Unit}")} {e.Other} at {e.X / 1000},{e.Y / 1000}");
            if (args2 && world.Tick % 200 == 0 && isle.State is IsleState.Kneels or IsleState.Sits or IsleState.Shakes && world.Tick % 200 == 0)
                Console.WriteLine($"    {Time(world.Tick / 20)} " + string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] < players && !world.TypeOf(i).IsBuilding && world.TypeOf(i).Damage > 0).Select(i => $"{world.TypeOf(i).Role.ToString()[..3]}{Numbers.Sqrt((long)(world.X[i] - isle.X) * (world.X[i] - isle.X) + (long)(world.Y[i] - isle.Y) * (world.Y[i] - isle.Y)) / 1000}{world.Order[i].ToString()[..2]}{world.Health[i] / world.TypeOf(i).Health}")));
            if (world.Tick % 600 == 0)
                Console.WriteLine($"  {Time(world.Tick / Tide.TicksPerSecond)} {match.World.Map.Clock.Phase(world.Tick),-8} {isle.State,-8} {isle.X / 1000},{isle.Y / 1000}  crews {match.IsleCrews.Count,3}, {string.Join(" | ", Enumerable.Range(0, players).Select(p => $"{match.ArmySize(p)} units, {match.Players[p].Money}, +{match.Players[p].Income}"))}  health {string.Join(" ", isle.Parts.Select(id => world.SlotOf(id) is >= 0 and var i ? world.Health[i] / world.TypeOf(i).Health : 0))}");
        }
        if (story) Console.WriteLine("  killed by: " + string.Join(", ", killers.Select(k => $"{k.Key} {k.Value}")));
        return new Result(seed, match.Winner == 0, match.Winner < 0, world.Tick / Tide.TicksPerSecond, act2, act3, isle.Gone, isle.LegsGone, world.Losses.Take(players).Sum(), all / Math.Max(1, world.Tick), worst, "");
    }
}
