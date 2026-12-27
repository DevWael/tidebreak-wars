using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>What computers do with mines: how many they lay, what becomes of them, and whether whoever uses them wins more often.</summary>
internal static class MineCheck
{
    private sealed record Result(int Winner, bool FirstLays, int Minutes, int Laid, int AtSea, int Hits, int Kills, int Worth, int Washed, int Cleared, int Old, int Shot, int Again, double Average, double Late);

    /// <param name="who">half: every second side lays none. other: the same matches with the sides changed. all: everybody may. none: nobody.</param>
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, string who, ulong from, int threads, SeaSpeed sea, bool story)
    {
        var results = new Result[matches];
        Builder.WithoutMines = (match, player) => who == "none" || who is "half" or "other" && match.Setup.Players[player].Side % 2 == (int)((match.Setup.Seed + (who == "other" ? 1UL : 0)) % 2);
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(from + (ulong)n));
        int[] ended = [.. Enumerable.Range(0, matches).Where(n => results[n].Winner >= 0)];
        Console.WriteLine($"{map}, {teams}, {level}, sea {sea}, {who} of them lay mines: {matches} matches, {ended.Length} ended, {(ended.Length == 0 ? 0 : ended.Average(n => results[n].Minutes)):F0} minutes");
        if (who is "half" or "other") Console.WriteLine($"  those with mines won {ended.Count(n => results[n].Winner % 2 == 0 == results[n].FirstLays)} of {ended.Length}");
        Console.WriteLine($"  a match: laid {results.Average(r => r.Laid):F1} ({results.Average(r => r.AtSea):F1} at sea), hit {results.Average(r => r.Hits):F1}, killed {results.Average(r => r.Kills):F1} worth {results.Average(r => r.Worth):F0}, washed {results.Average(r => r.Washed):F1}, cleared {results.Average(r => r.Cleared):F1}, too old {results.Average(r => r.Old):F1}, shot {results.Average(r => r.Shot):F1}");
        Console.WriteLine($"  hits within 25 m of one that the same side had taken in the 3 minutes before, but not in the last 10 seconds: {results.Average(r => r.Again):F1}");
        Console.WriteLine($"  a tick: {results.Average(r => r.Average):F2} ms, 99% below {results.Average(r => r.Late):F2} ms");
        return 0;

        Result Play(ulong seed)
        {
            MatchSetup setup = MatchSetup.Teams(seed, map, teams, level);
            var match = new Match(setup with { Sea = sea, Mode = MatchMode.Bases, Landmarks = true });
            World world = match.World;
            world.KeepEvents = true;
            int laid = 0, water = 0, hits = 0, kills = 0, worth = 0, again = 0;
            var ends = new int[4];
            var old = new List<(int Tick, int Side, int X, int Y)>();
            var times = new List<double>();
            while (match.Winner < 0 && world.Tick < minutes * 60 * Tide.TicksPerSecond)
            {
                long start = Stopwatch.GetTimestamp();
                match.Step();
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                int mined = -1;
                foreach (Event e in world.Events)
                {
                    if (e.Kind == EventKind.MineLaid) { laid++; if (world.TypeOf(e.Unit).Mover == Mover.Ship) water++; if (story) Console.WriteLine($"{world.Tick / 1200}:{world.Tick / 20 % 60:00} player {e.Other} lays at {e.X / 1000},{e.Y / 1000}"); }
                    if (e.Kind == EventKind.MineGone) ends[e.Unit]++;
                    if (e.Kind == EventKind.MineHit)
                    {
                        hits++;
                        int side = world.Team[e.Unit];
                        if (old.Exists(o => o.Side == side && world.Tick - o.Tick is > 200 and < 3600 && Math.Abs(o.X - e.X) < 25_000 && Math.Abs(o.Y - e.Y) < 25_000)) again++;
                        old.Add((world.Tick, side, e.X, e.Y));
                        if (story) Console.WriteLine($"{world.Tick / 1200}:{world.Tick / 20 % 60:00} player {world.Player[e.Unit]}: {world.TypeOf(e.Unit).Name} hits one of player {e.Other} at {e.X / 1000},{e.Y / 1000}");
                    }
                    if (e.Kind == EventKind.Impact && world.Types.Weapons[e.Unit].Id.EndsWith("-mine")) mined = e.Other;
                    if (e.Kind == EventKind.Destroyed && mined == e.Unit && mined >= 0) { kills++; worth += world.TypeOf(e.Unit).Cost; }
                }
                world.Events.Clear();
            }
            times.Sort();
            return new Result(match.Winner, setup.Seed % 2 == 1 != (who == "other"), world.Tick / 1200, laid, water, hits, kills, worth, ends[0], ends[1], ends[2], ends[3], again, times.Average(), times[times.Count * 99 / 100]);
        }
    }
}
