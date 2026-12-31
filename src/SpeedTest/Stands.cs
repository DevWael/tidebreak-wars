using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// Why a match does not end: the same matches with other thoughts for both sides, and every five minutes what the weaker and the stronger one have, build and lose.
/// "clever stands map=... with=255 matches=40 from=1".
/// </summary>
internal static class Stands
{
    private const int Second = Tide.TicksPerSecond, Step = 300 * Second, Steps = 12;

    /// <summary>What is told of one side. All but the first five count what happened in the five minutes before.</summary>
    private static readonly string[] Names = ["army k", "guns k", "cores", "money k", "earners", "army made k", "army lost k", "guns made k", "guns lost k", "cores made", "cores lost", "ending s"];

    public static int Run(string map, int matches, int from, BotLevel level, string teams, int thoughts, ParallelOptions parallel)
    {
        var all = new double[matches][,,];
        var ends = new double[matches];
        var open = new bool[matches];
        Parallel.For(0, matches, parallel, n =>
        {
            Builder.ThinksOf = (_, _) => (Thought)thoughts;
            var match = new Match(Usual.Of(MatchSetup.Teams((ulong)(from + n), map, teams, level)));
            World world = match.World;
            var told = all[n] = new double[Steps, 2, Names.Length];
            var there = new List<(bool Alive, int Type, int Player)>();
            var sums = new double[2, Names.Length];
            while (match.Winner < 0 && world.Tick < Steps * Step)
            {
                match.Step();
                if (world.Tick % Second != 0) continue;
                for (int i = 0; i < world.Count; i++)
                {
                    (bool Alive, int Type, int Player) now = (world.Alive[i], world.Type[i], world.Player[i]);
                    if (i == there.Count) there.Add(default);
                    if (now == there[i]) continue;
                    if (there[i].Alive) Count(there[i], 1);
                    if (now.Alive) Count(now, 0);
                    there[i] = now;
                }
                for (int p = 0; p < 2; p++) if (match.BuilderOf(p)?.IsEnding == true) sums[p, 11]++;
                if (world.Tick % Step != 0) continue;
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || world.Player[i] > 1) continue;
                    UnitType type = world.TypeOf(i);
                    int p = world.Player[i];
                    if (type.Damage > 0) sums[p, type.IsBuilding ? 1 : 0] += type.Cost / 1000.0;
                    if (type.IsCore) sums[p, 2]++;
                    if (type.Income > 0) sums[p, 4]++;
                }
                for (int p = 0; p < 2; p++) sums[p, 3] = match.Players[p].Money / 1000.0;
                int weak = sums[0, 0] < sums[1, 0] ? 0 : 1, at = world.Tick / Step - 1;
                for (int k = 0; k < Names.Length; k++) (told[at, 0, k], told[at, 1, k]) = (sums[weak, k], sums[1 - weak, k]);
                Array.Clear(sums);
            }
            (ends[n], open[n]) = (world.Tick / 1200.0, match.Winner < 0);

            void Count((bool Alive, int Type, int Player) one, int lost)
            {
                if (one.Player > 1) return;
                UnitType type = world.Types[one.Type];
                if (type.Damage > 0) sums[one.Player, (type.IsBuilding ? 7 : 5) + lost] += type.Cost / 1000.0;
                if (type.IsCore) sums[one.Player, 9 + lost]++;
            }
        });
        Console.WriteLine($"{map} {level} with={thoughts} from={from}: open {open.Count(o => o)} of {matches}, mean {ends.Average():F1} min");
        Console.WriteLine("min  n " + string.Join(" ", Names.Select(name => $"{name,14}")) + "   (weaker/stronger, matches that still run)");
        for (int s = 0; s < Steps; s++)
        {
            int[] still = [.. Enumerable.Range(0, matches).Where(n => ends[n] >= (s + 1) * 5)];
            if (still.Length == 0) break;
            Console.WriteLine($"{(s + 1) * 5,3} {still.Length,2} " + string.Join(" ", Enumerable.Range(0, Names.Length).Select(k =>
                string.Create(CultureInfo.InvariantCulture, $"{still.Average(n => all[n][s, 0, k]),7:F1}/{still.Average(n => all[n][s, 1, k]),6:F1}"))));
        }
        return 0;
    }
}
