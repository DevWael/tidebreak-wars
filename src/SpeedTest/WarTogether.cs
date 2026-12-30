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
        if (args.Length > 1 && args[1] == "whole") return Whole(args);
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
            MatchSetup setup = Computers(war, friends, armies, level, dice);
            var match = new Match(setup);
            while (match.Winner < 0 && match.World.Tick < minutes * 1200) { match.Step(); match.World.Events.Clear(); }
            results[n] = (match.Winner < 0 ? null : match.Winner == 0, match.World.Tick / 1200.0, setup.Players.Take(friends).Sum(p => p.Aids!.Length), setup.Players.Skip(friends).Sum(p => p.Aids!.Length), Enumerable.Range(0, friends).Count(p => match.Players[p].Out));
            Console.WriteLine($"  {n + from}: {setup.Map}, {friends} against {armies}, gifts {results[n].Ours} to {results[n].Theirs}, {(match.Winner < 0 ? "open" : match.Winner == 0 ? "won" : "LOST")} after {results[n].Minutes:F0} min, {results[n].Down} friends out");
        });
        int won = results.Count(r => r.Won == true), lost = results.Count(r => r.Won == false);
        double share = won / (double)Math.Max(1, won + lost);
        Console.WriteLine($"{friends} friends against {armies} armies, {level}, {matches} matches from {from}: won {won}, lost {lost}, open {matches - won - lost}: {100 * share:F0}% (error {100 * Math.Sqrt(share * (1 - share) / Math.Max(1, won + lost)):F0}), {results.Average(r => r.Minutes):F0} min on average, gifts {results.Average(r => r.Ours):F1} to {results.Average(r => r.Theirs):F1}, {Stopwatch.GetElapsedTime(begun).TotalSeconds:F0} s");
        return 0;
    }

    /// <summary>The match of the chosen fight, with a computer of this level in the place of each friend.</summary>
    private static MatchSetup Computers(Alliance war, int friends, int armies, BotLevel level, Random dice)
    {
        MatchSetup setup = war.Setup();
        Aid[][] theirs = war.EnemyGifts(war.War.Fight!, armies);
        return Seats(setup with { Players = [.. setup.Players.Take(friends).Select(p => p with { Computer = level, Colour = null }), .. Enumerable.Range(0, armies).Select(a => setup.Players[friends] with { Colour = null, Aids = theirs[a] })] }, dice);
    }

    // together whole WARS [friends=4] [level=Hard] [threads=3] [minutes=90] [from=1] [rounds=60] [win=70]
    // Whole wars, from the first round to the last one. With win= nobody plays: so many of 100 rounds are won.
    private static int Whole(string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        int wars = args.Length > 2 && int.TryParse(args[2], out int asked) ? asked : 3, friends = int.Parse(Word("friends", "4")), minutes = int.Parse(Word("minutes", "90")), from = int.Parse(Word("from", "1")), most = int.Parse(Word("rounds", "60")), win = int.Parse(Word("win", "-1"));
        BotLevel level = Enum.Parse<BotLevel>(Word("level", "Hard"), true);
        var ends = new (bool Over, List<(bool Won, int Holds, double Minutes)> Rounds)[wars];
        Parallel.For(0, wars, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "3")) }, n =>
        {
            var dice = new Random(from + n);
            string[] countries = [.. Country.All.Select(c => c.Id).OrderBy(_ => dice.Next())];
            Alliance war = Alliance.Begin((ulong)(from + n) * 7919, countries[0], level);
            Friend[] here = [.. Enumerable.Range(0, friends).Select(f => new Friend((ulong)f + 1, $"P{f}", countries[f], f))];
            List<(bool, int, double)> rounds = [];
            while (!war.War.Over && rounds.Count < most)
            {
                // Friends who can count: where most falls with one win. Of equal ones chance takes one.
                int region = Coast.Regions.Select(r => r.Number).Where(r => war.War.FightFor(r) != null).MaxBy(r => war.War.FallAlong(r).Length + dice.NextDouble());
                int round = war.War.Round, held = war.War.Holds(CoastWar.Player), skill = war.War.Skill;
                bool defends = war.War.CanDefend(region);
                war.Choose(region, here);
                BotLevel enemy = war.War.LevelOf(war.War.Fight!);
                (bool won, double took, string how) = (dice.Next(100) < win, 0, "");
                Deed[] deeds = [];
                if (win < 0)
                {
                    MatchSetup setup = Computers(war, friends, Alliance.ArmiesAgainst(friends), level, dice);
                    var match = new Match(setup);
                    while (match.Winner < 0 && match.World.Tick < minutes * 1200) { match.Step(); match.World.Events.Clear(); }
                    deeds = war.DeedsOf(match);
                    // Too long: whoever has beaten more wins it, and the line says so.
                    won = match.Winner >= 0 ? match.Winner == 0 : deeds.Sum(d => d.Beaten) > deeds.Sum(d => d.Lost);
                    took = match.World.Tick / 1200.0;
                    how = $", {took:F0} min{(match.Winner < 0 ? " (OPEN)" : "")}, {Enumerable.Range(0, friends).Count(p => match.Players[p].Out)} friends out, gifts {setup.Players.Take(friends).Sum(p => p.Aids!.Length)} to {setup.Players.Skip(friends).Sum(p => p.Aids!.Length)}";
                }
                war.Finish(war.War.Mark, won, deeds);
                rounds.Add((won, war.War.Holds(CoastWar.Player), took));
                if (win < 0) Console.WriteLine($"  war {n + from}, round {round}: {(defends ? "defends" : "attacks")} {Coast.Regions[region].Map}, enemy {enemy} ({skill}), {(won ? "won" : "LOST")}{how}, regions {held} to {war.War.Holds(CoastWar.Player)} of {Coast.Regions.Length}, powers left {war.War.Powers.Skip(1).Count(p => p.Fell == 0)}");
            }
            ends[n] = (war.War.Over, rounds);
            if (win < 0) Console.WriteLine($"  war {n + from}: {(war.War.Over ? "the coast is theirs" : "not over")} after {rounds.Count} rounds, {rounds.Count(r => r.Item1)} won");
        });
        int[] lengths = [.. ends.Where(e => e.Over).Select(e => e.Rounds.Count).Order()];
        Console.WriteLine($"{friends} friends, {level}{(win < 0 ? "" : $", {win} of 100 rounds won")}: {wars} wars, {lengths.Length} over{(lengths.Length == 0 ? "" : $", after {lengths[0]} to {lengths[^1]} rounds, half of them after {lengths[lengths.Length / 2]}")}");
        foreach (int at in (int[])[5, 10, 15, 20, 30])
        {
            // A war that is over holds everything from then on.
            int[] holds = [.. ends.Where(e => e.Over || e.Rounds.Count >= at).Select(e => e.Rounds.Count >= at ? e.Rounds[at - 1].Holds : Coast.Regions.Length).Order()];
            if (holds.Length > 0) Console.WriteLine($"  after {at} rounds: {holds[holds.Length / 10]} / {holds[holds.Length / 2]} / {holds[holds.Length * 9 / 10]} regions (a tenth has fewer / the middle / a tenth has more), over {100 * ends.Count(e => e.Over && e.Rounds.Count <= at) / wars}%");
        }
        return 0;
    }

    private static int Any(CoastWar war, Random dice) { int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)]; return open[dice.Next(open.Length)]; }

    // The pairs and rows of MatchChoice.Starts.cs, numbers from 1 on.
    private static readonly Dictionary<string, ((int, int)[] Pairs, int[] Rows)> _near = new()
    {
        ["Storm Coast"] = ([(2, 3), (3, 4), (4, 5), (5, 6)], [2, 4]), ["Salt Coast"] = ([(4, 5), (6, 7)], [3, 6, 8]), ["Great Delta"] = ([(3, 4), (5, 6), (7, 8)], [2, 8]),
        ["Northern Fjords"] = ([(3, 4), (6, 7)], [4]), ["Coral Isles"] = ([(1, 2), (2, 3), (3, 4), (1, 8)], [1, 2, 7]),
    };

    internal static (int, int)[] PairsOf(string map) => _near[map].Pairs;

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
