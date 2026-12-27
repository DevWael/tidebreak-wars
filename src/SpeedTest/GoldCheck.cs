using TidebreakWars.Rules;

/// <summary>Where the gold of a match lies: how far each player has it to his small fields, to his share of the large ones and to the nearest very large one.</summary>
internal static class GoldCheck
{
    public static int Show(string? only, int seeds, bool story)
    {
        bool wrong = false;
        foreach (MapPlan plan in MapFile.All.Where(p => p.Starts.Length > 2 && (only == null || p.Title == only)))
            foreach (string teams in plan.Starts.Length > 4 ? (string[])["1v1", "1v1v1v1", "1v1v1v1v1", "1v1v1v1v1v1v1v1"] : ["1v1", "1v1v1", "1v1v1v1"])
            {
                var spread = new List<double>();
                int flats = 0, large = 0, missing = 0;
                long nearest = 0, count = 0;
                double worst = 0;
                for (ulong seed = 1; seed <= (ulong)seeds; seed++)
                {
                    var match = new Match(MatchSetup.Teams(seed, plan.Title, teams) with { Landmarks = seed % 2 == 0 }, replay: true);
                    Map map = match.World.Map;
                    int[][] ways = GoldPlan.Ways(map, [.. match.Gold.Select(g => g.Cell)]);
                    int players = match.Players.Length;
                    var sums = new double[players];
                    for (int p = 0; p < players; p++)
                    {
                        int start = match.World.StartOf(p);
                        int[] Of(GoldSize size) => [.. Enumerable.Range(0, ways.Length).Where(f => match.Gold[f].Size == size).Select(f => ways[f][start]).Order()];
                        int[] small = Of(GoldSize.Small), wide = Of(GoldSize.Large), great = Of(GoldSize.Great);
                        if (small.Length < 2 * plan.Starts.Length || wide.Length < (players == 2 ? 2 : players) || great.Length < (players > 4 ? 2 : 1)) missing++;
                        if (small.Length > 1) { nearest += small[0] + small[1]; count += 2; }
                        // What a truck earns there in the same time counts: gold for the way, as far as two trips a minute.
                        sums[p] = small.Take(2).Sum(w => 1000.0 / (100 + w)) * 1 + wide.Take(2).Sum(w => 1000.0 / (100 + w)) * 1.5 + great.Take(1).Sum(w => 1000.0 / (100 + w)) * 1.5;
                        if (story) Console.WriteLine($"  seed {seed}, start {start + 1}: small {string.Join(" ", small.Take(2))} m, large {string.Join(" ", wide.Take(2))} m, great {string.Join(" ", great)} m");
                    }
                    double off = (sums.Max() - sums.Min()) / sums.Average();
                    spread.Add(off);
                    worst = Math.Max(worst, off);
                    foreach (GoldField g in match.Gold.Where(g => g.Size == GoldSize.Large)) { large++; if (!map.NeverCloses(Mover.Land, g.Cell)) flats++; }
                }
                wrong |= missing > 0;
                Console.WriteLine($"{plan.Title}, {teams}: small fields {nearest / Math.Max(1, count)} m away on average, {large / seeds} large ones, {100 * flats / Math.Max(1, large)}% of them on the flats; the worth of what lies around the best and the worst player differs by {100 * spread.Average():F0}% on average and {100 * worst:F0}% at most{(missing > 0 ? $"; WRONG: something is missing for {missing} players" : "")}");
            }
        return wrong ? 1 : 0;
    }
}
