using TidebreakWars.Rules;

/// <summary>
/// Whom computers attack when they stand against a team: how much of the time two of them have the same enemy, how often each changes, how one-sided the losses of
/// two friends are, and when the first player is out.
/// </summary>
internal static class Targets
{
    private const int Second = Tide.TicksPerSecond;

    public static int Run(string map, int matches, int from, BotLevel level, int with, ParallelOptions parallel)
    {
        if (with >= 0) Builder.ThinksOf = (_, _) => (Thought)with;
        var all = new (int Same, int Looks, int Changes, double Uneven, double FirstOut, int Winner, double Minutes, bool Always)[matches];
        Parallel.For(0, matches, parallel, n =>
        {
            var match = new Match(Usual.Of(MatchSetup.Teams((ulong)(from + n), map, "2v2", level)));
            World world = match.World;
            int same = 0, looks = 0, changes = 0;
            double first = 0;
            int[] was = [-1, -1, -1, -1], aimed = new int[4];
            while (match.Winner < 0 && world.Tick < 60 * 60 * Second)
            {
                match.Step();
                if (first == 0 && match.Players.Any(p => p.Out)) first = world.Tick / 1200.0;
                if (world.Tick % (10 * Second) != 0 || world.Tick < 120 * Second || match.Players.Any(p => p.Out)) continue;
                for (int side = 0; side < 2; side++)
                {
                    int[] pair = [.. Enumerable.Range(0, 4).Where(p => world.SideOf(p) == side && match.RivalOf(p) >= 0)];
                    if (pair.Length < 2) continue;
                    looks++;
                    if (match.RivalOf(pair[0]) == match.RivalOf(pair[1])) same++;
                    foreach (int p in pair)
                    {
                        int rival = match.RivalOf(p);
                        if (was[p] >= 0 && was[p] != rival) changes++;
                        was[p] = rival;
                        aimed[rival]++;
                    }
                }
            }
            // Of all that is aimed at two friends, how much is aimed at the one who gets more of it.
            double uneven = Enumerable.Range(0, 2).Average(side => { int[] two = [.. Enumerable.Range(0, 4).Where(p => world.SideOf(p) == side).Select(p => aimed[p])]; return two.Sum() == 0 ? 0.5 : two.Max() / (double)two.Sum(); });
            all[n] = (same, looks, changes, uneven, first, match.Winner, world.Tick / 1200.0, uneven > 0.95);
        });
        var fell = all.Where(m => m.FirstOut > 0).Select(m => m.FirstOut).Order().ToArray();
        Console.WriteLine($"{map} 2v2 {level} with={with} from={from}, {matches} matches: the same enemy {100.0 * all.Sum(m => m.Same) / Math.Max(1, all.Sum(m => m.Looks)):F0} % of the time, changes {all.Average(m => m.Changes):F1} a match, the one attacked more gets {100 * all.Average(m => m.Uneven):F0} %, only he in {all.Count(m => m.Always)} matches, " +
            $"first one out after {(fell.Length == 0 ? 0 : fell[fell.Length / 2]):F1} min (a tenth before {(fell.Length == 0 ? 0 : fell[fell.Length / 10]):F1}), open {all.Count(m => m.Winner < 0)}, {all.Average(m => m.Minutes):F1} min, side 0 won {all.Count(m => m.Winner == 0)}, side 1 {all.Count(m => m.Winner == 1)}");
        return 0;
    }
}
