using System.Diagnostics;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using CoastWar = TidebreakWars.Conquest.War;

/// <summary>How strong the enemy of a war together is: rounds of such wars, with computers in the place of the friends. docs/war-together.md</summary>
internal static class WarTogether
{
    // together MATCHES [friends=2] [level=Medium] [armies=2] [threads=3] [minutes=60] [from=1] [seats=near]
    public static int Show(string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        int matches = args.Length > 1 && int.TryParse(args[1], out int asked) ? asked : 12, friends = int.Parse(Word("friends", "2")), armies = int.Parse(Word("armies", $"{Alliance.ArmiesAgainst(friends)}")), minutes = int.Parse(Word("minutes", "60")), from = int.Parse(Word("from", "1"));
        BotLevel level = Enum.Parse<BotLevel>(Word("level", "Medium"), true);
        var results = new (bool? Won, double Minutes, int Ours, int Theirs, int Down)[matches];
        long begun = Stopwatch.GetTimestamp();
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "3")) }, n =>
        {
            // A war of some rounds, three of four won, and any fight that is open then. The level of the coast is that of the friends.
            var dice = new Random(from + n);
            string[] countries = [.. Country.All.Select(c => c.Id).OrderBy(_ => dice.Next())];
            Alliance war = Alliance.Begin((ulong)(from + n) * 7919, countries[0], level);
            Friend[] here = [.. Enumerable.Range(0, friends).Select(f => new Friend((ulong)f + 1, $"P{f}", countries[f], f))];
            for (int round = (from + n) % 8; round > 0 && !war.War.Over; round--) { war.Choose(Any(war.War, dice), here); war.Finish(war.War.Mark, dice.Next(4) > 0, []); }
            if (war.War.Over) return;
            war.War.Skill = (int)level * 100;
            // The last region of a power is a level higher: that is another question.
            int region = Any(war.War, dice);
            for (int t = 0; t < 40 && war.War.IsCapital(region); t++) region = Any(war.War, dice);
            war.Choose(region, here);
            MatchSetup setup = war.Setup();
            Aid[][] theirs = war.EnemyGifts(war.War.Fight!, armies);
            setup = setup with { Players = [.. setup.Players.Take(friends).Select(p => p with { Computer = level, Colour = null }), .. Enumerable.Range(0, armies).Select(a => setup.Players[friends] with { Colour = null, Aids = theirs[a] })] };
            setup = Seats(setup, dice);
            var match = new Match(setup);
            while (match.Winner < 0 && match.World.Tick < minutes * 1200) { match.Step(); match.World.Events.Clear(); }
            results[n] = (match.Winner < 0 ? null : match.Winner == 0, match.World.Tick / 1200.0, setup.Players.Take(friends).Sum(p => p.Aids!.Length), theirs.Sum(t => t.Length), Enumerable.Range(0, friends).Count(p => match.Players[p].Out));
            Console.WriteLine($"  {n + from}: {setup.Map}, {friends} against {armies}, gifts {results[n].Ours} to {results[n].Theirs}, {(match.Winner < 0 ? "open" : match.Winner == 0 ? "won" : "LOST")} after {results[n].Minutes:F0} min, {results[n].Down} friends out");
        });
        int won = results.Count(r => r.Won == true), lost = results.Count(r => r.Won == false);
        double share = won / (double)Math.Max(1, won + lost);
        Console.WriteLine($"{friends} friends against {armies} armies, {level}, {matches} matches from {from}: won {won}, lost {lost}, open {matches - won - lost}: {100 * share:F0}% (error {100 * Math.Sqrt(share * (1 - share) / Math.Max(1, won + lost)):F0}), {results.Average(r => r.Minutes):F0} min on average, gifts {results.Average(r => r.Ours):F1} to {results.Average(r => r.Theirs):F1}, {Stopwatch.GetElapsedTime(begun).TotalSeconds:F0} s");
        return 0;
    }

    private static int Any(CoastWar war, Random dice) { int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)]; return open[dice.Next(open.Length)]; }

    // The pairs and rows of MatchChoice.Starts.cs, numbers from 1 on.
    private static readonly Dictionary<string, ((int, int)[] Pairs, int[] Rows)> _near = new()
    {
        ["Storm Coast"] = ([(2, 3), (3, 4), (4, 5), (5, 6)], [2, 4]), ["Salt Coast"] = ([(4, 5), (6, 7)], [3, 6, 8]), ["Great Delta"] = ([(3, 4), (5, 6), (7, 8)], [2, 8]),
        ["Northern Fjords"] = ([(3, 4), (6, 7)], [4]), ["Coral Isles"] = ([(1, 2), (2, 3), (3, 4), (1, 8)], [1, 2, 7]),
    };

    private static MatchSetup Seats(MatchSetup setup, Random dice)
    {
        int half = setup.Players.Count(p => p.Side == 0), others = setup.Players.Length - half;
        if (half >= 3 && half == others) return Alliance.Seats(setup);
        int[] row;
        if (half == 1 && others == 1) { (int one, int other) = _near[setup.Map].Pairs[dice.Next(_near[setup.Map].Pairs.Length)]; row = [one, other]; }
        else { int first = half + others == 4 ? _near[setup.Map].Rows[dice.Next(_near[setup.Map].Rows.Length)] : dice.Next(8) + 1; row = [.. Enumerable.Range(0, half + others).Select(n => (first - 1 + n) % 8 + 1)]; }
        if (dice.Next(2) == 1) row = [.. row[^half..], .. row[..others]];
        return setup with { Players = [.. setup.Players.Select((p, n) => p with { Start = row[n] - 1 })] };
    }
}
