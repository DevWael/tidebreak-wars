using TidebreakWars.Conquest;
using CoastWar = TidebreakWars.Conquest.War; // Program.cs has a War of its own
using TidebreakWars.Rules;


/// <summary>
/// wars [wars]: whole wars for the coast in which dice stand for the matches. How long they are, how often the player
/// wins, and that none gets stuck. A player has a skill of his own; whether he wins depends on it, on the level that
/// the war has reached, and on what both sides bring.
/// </summary>
internal static class WarCheck
{
    /// <summary>How somebody chooses: the most regions at once, by chance, or always defending first.</summary>
    private enum Way { Clever, Chance, Careful }

    /// <param name="skill">0 plays like Easy, 3 like Admiral. Even against his own level he wins more than half: a person thinks further than a computer.</param>
    private static double Chance(CoastWar war, Fight fight, double skill)
    {
        double level = (double)war.LevelOf(fight), aids = war.AidsOf(CoastWar.Player, fight.Region).Length - war.EnemyAids(fight).Length;
        return 1 / (1 + Math.Exp(-(1.3 * (skill - level) + 0.12 * Math.Clamp(aids, -4, 8) + 0.6)));
    }

    public static void Run(int wars)
    {
        Console.WriteLine("start    player    way      matches: mean  10%  50%  90%  most   won   regions/win  others' fights  fallen by others  most held by one  not over in 60");
        foreach (BotLevel start in Enum.GetValues<BotLevel>())
            foreach (double off in (double[])[-1, 0, 1])
                foreach (Way way in Enum.GetValues<Way>())
                {
                    if (way != Way.Clever && off != 0) continue;
                    var lengths = new List<int>();
                    int won = 0, fought = 0, taken = 0, rivals = 0, swallowed = 0, largest = 0, stuck = 0;
                    for (int n = 0; n < wars; n++)
                    {
                        CoastWar war = CoastWar.Begin((ulong)n + 1, Country.All[n % Country.All.Count].Id, start);
                        var dice = new Random(n * 7 + (int)way);
                        double skill = (int)start + off;
                        while (!war.Over && war.Round <= 60)
                        {
                            int region = Choice(war, way, dice);
                            if (!war.Choose(region)) throw new InvalidOperationException($"war {n}, round {war.Round}: nothing can be done");
                            bool win = dice.NextDouble() < Chance(war, war.Fight!, skill);
                            int before = war.Holds(CoastWar.Player);
                            Move[] moves = war.Finish(win);
                            fought++;
                            if (win) { won++; taken += moves.Count(m => m is { Power: CoastWar.Player, Kind: MoveKind.Took or MoveKind.Follows }); }
                            rivals += moves.Count(m => m is { Kind: MoveKind.Took or MoveKind.Held, Power: not CoastWar.Player, Other: not CoastWar.Player });
                            swallowed += moves.Count(m => m is { Kind: MoveKind.Fell, Power: not CoastWar.Player });
                            largest = Math.Max(largest, Enumerable.Range(1, war.Powers.Length - 1).Max(war.Holds));
                            if (CoastWar.Read(war.Write())?.Write() != war.Write()) throw new InvalidOperationException($"war {n}, round {war.Round}: another one after reading");
                        }
                        if (war.Over) lengths.Add(war.Round - 1); else stuck++;
                    }
                    lengths.Sort();
                    int At(double part) => lengths.Count == 0 ? 0 : lengths[(int)(part * (lengths.Count - 1))];
                    Console.WriteLine($"{start,-8} {(off < 0 ? "weaker" : off > 0 ? "stronger" : "as good"),-9} {way,-8} {(lengths.Count == 0 ? 0 : lengths.Average()),13:F1} {At(0.1),4} {At(0.5),4} {At(0.9),4} {At(1),5} {100.0 * won / fought,4:F0}% {1.0 * taken / Math.Max(1, won),12:F2} {1.0 * rivals / wars,15:F1} {1.0 * swallowed / wars,17:F2} {largest,17} {stuck,15}");
                }
    }

    private static int Choice(CoastWar war, Way way, Random dice)
    {
        int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)];
        if (way == Way.Chance) return open[dice.Next(open.Length)];
        if (way == Way.Careful && war.Threat is { } threat) return threat.To;
        return open.MaxBy(r => war.FallAlong(r).Length * 4 + (war.CanDefend(r) ? 5 : 0) - 2 * (int)war.LevelOf(war.FightFor(r)!) - war.EnemyAids(war.FightFor(r)!).Length + dice.NextDouble());
    }
}
