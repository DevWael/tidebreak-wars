using TidebreakWars.Rules;

/// <summary>
/// How both sides grow, minute by minute, on average over many matches between equal computers. When one side wins too
/// often on a map, this shows where it gets ahead: at which vent, in money or in the fights.
/// </summary>
internal static class Growth
{
    private static readonly int[] _minutes = [2, 4, 6, 8, 10, 12, 14, 16];

    public static int Show(string map, int count)
    {
        var land = new Map(map);
        int vents = land.Vents.Length;
        var sum = new double[_minutes.Length, 2, 6 + vents];
        var matches = new int[_minutes.Length];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, seed =>
        {
            var match = new Match(MatchSetup.Bases((ulong)seed + 1, BotLevel.Medium, BotLevel.Medium) with { Map = map });
            World world = match.World;
            for (int k = 0; k < _minutes.Length; k++)
            {
                while (match.Winner < 0 && world.Tick < _minutes[k] * 60 * Tide.TicksPerSecond) match.Step();
                if (match.Winner >= 0) return;
                lock (sum)
                {
                    matches[k]++;
                    for (int side = 0; side < 2; side++)
                    {
                        int[] units = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == side)];
                        double Worth(Func<UnitType, bool> like) => units.Select(world.TypeOf).Where(t => !t.IsBuilding && like(t)).Sum(t => (double)t.Cost);
                        double[] values = [match.Players[side].Earned, units.Count(i => world.TypeOf(i).IsBuilding), Worth(_ => true), Worth(t => t.Mover == Mover.Air), Worth(t => t.Mover == Mover.Ship), world.LostInBattle[side],
                            // Its own vents first, in the same order for both sides.
                            .. Enumerable.Range(0, vents).Select(v => match.Extractors[side == 0 ? v : vents - 1 - v] is >= 0 and var pump && world.Team[pump] == side ? 1.0 : 0)];
                        for (int n = 0; n < values.Length; n++) sum[k, side, n] += values[n];
                    }
                }
            }
        });
        Console.WriteLine($"{map}, {count} matches with bases. Vents: {string.Join(", ", land.Vents.Select(v => v.Name))}");
        for (int k = 0; k < _minutes.Length; k++)
            for (int side = 0; side < 2 && matches[k] > 0; side++)
            {
                double Mean(int n) => sum[k, side, n] / matches[k];
                Console.WriteLine($"  {_minutes[k],2} min, {(side == 0 ? "first " : "second")} earned {Mean(0),6:F0}  buildings {Mean(1),4:F1}  army {Mean(2),6:F0} (air {Mean(3),5:F0}, ships {Mean(4),5:F0})  lost {Mean(5),4:F1}  extractors on its vents and theirs {string.Join(" ", Enumerable.Range(6, vents).Select(n => $"{100 * Mean(n),3:F0}%"))}");
            }
        return 0;
    }
}
