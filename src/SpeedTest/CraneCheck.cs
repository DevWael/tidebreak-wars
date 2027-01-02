using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whether the computers use the cranes of Crane Harbour: who holds them, how many units they lift and when. docs/more-coasts-one.md has what came out.</summary>
internal static class CraneCheck
{
    private sealed record Result(ulong Seed, int Winner, int Minutes, int First, int[] Lifts, int[] Parts, int Held, int Changed, int Wave);

    public static int Run(string[] args, string map, SeaSpeed sea)
    {
        string? Word(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int count = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 6, threads = int.Parse(Word("threads") ?? "3"), longest = int.Parse(Word("minutes") ?? "40");
        BotLevel level = args.Length > 1 && Enum.TryParse(args[1], true, out BotLevel l) ? l : BotLevel.Medium;
        ulong from = ulong.Parse(Word("from") ?? "1");
        string teams = Word("teams") ?? "1v1v1v1";
        _ = new Map(map);
        var results = new Result[count];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, k => results[k] = Play(from + (ulong)k, level, teams, map, sea, longest));
        foreach (Result r in results)
            Console.WriteLine($"{r.Seed,5}: {r.Minutes} min, won by {r.Winner + 1}, first crane taken at {r.First / 60}:{r.First % 60:00}, {r.Changed} changes of hands, {r.Held}% of the time a crane is held; lifted {r.Lifts.Sum()} units ({string.Join(" ", r.Lifts)} by crane), low {r.Parts[0]}, sea comes {r.Parts[1]}, high {r.Parts[2]}, sea leaves {r.Parts[3]}; most in one minute {r.Wave}");
        Console.WriteLine($"{map}, {teams}, {level}, {sea}: {results.Average(r => r.Lifts.Sum()):0} units lifted in a match, {results.Average(r => 100.0 * (r.Parts[1] + r.Parts[2]) / Math.Max(1, r.Lifts.Sum())):0}% of them while the docks are under water; {results.Count(r => r.Lifts.Sum() == 0)} of {count} matches without one");
        return 0;
    }

    private static Result Play(ulong seed, BotLevel level, string teams, string map, SeaSpeed sea, int longest)
    {
        var match = new Match(MatchSetup.Teams(seed, map, teams, level) with { Sea = sea, Landmarks = true });
        World world = match.World;
        Bridge[] cranes = [.. world.Map.Bridges.Where(b => b.Plan.Crane)];
        var on = new int[world.Alive.Length];
        int[] lifts = new int[cranes.Length], parts = new int[4];
        int first = 0, held = 0, looked = 0, changed = 0, wave = 0, minute = 0;
        int[] holders = [.. cranes.Select(c => c.Holder)];
        while (match.Winner < 0 && world.Tick < longest * 60 * Tide.TicksPerSecond)
        {
            match.Step();
            if (world.Tick % 5 != 0) continue;
            if (world.Tick % (60 * Tide.TicksPerSecond) == 0) { wave = Math.Max(wave, minute); minute = 0; }
            for (int i = 0; i < world.Count; i++)
            {
                int now = world.Alive[i] ? world.CraneOf(i) + 1 : 0;
                if (now > 0 && on[i] != now)
                {
                    int which = Array.FindIndex(cranes, c => c == world.Map.Bridges[now - 1]);
                    if (which >= 0) { lifts[which]++; parts[(int)world.Map.Clock.Phase(world.Tick)]++; minute++; }
                }
                on[i] = now;
            }
            for (int c = 0; c < cranes.Length; c++)
            {
                looked++;
                if (cranes[c].Holder >= 0) { held++; if (first == 0) first = world.Tick / Tide.TicksPerSecond; }
                if (cranes[c].Holder != holders[c]) { changed++; holders[c] = cranes[c].Holder; }
            }
        }
        return new(seed, match.Winner, world.Tick / Tide.TicksPerSecond / 60, first, lifts, parts, 100 * held / Math.Max(1, looked), changed, wave);
    }
}
