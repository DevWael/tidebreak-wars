using System.Globalization;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

/// <summary>The last battle of friends, with a computer in the place of each. docs/whole-war.md</summary>
internal static class LastTogether
{
    // lasttogether N FRIENDS LEVEL [player] [seed]: N wars that have come to their last battle, one battle each
    public static int Run(string[] args)
    {
        (int count, int people, BotLevel start) = (int.Parse(args[0]), int.Parse(args[1]), Enum.Parse<BotLevel>(args[2], true));
        BotLevel player = args.Length > 3 ? Enum.Parse<BotLevel>(args[3], true) : BotLevel.Medium;
        ulong seed = args.Length > 4 ? ulong.Parse(args[4]) : 1;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string[] countries = ["egypt", "germany", "iran", "france"];
        for (int done = 0; done < count; seed++)
        {
            Alliance war = Alliance.Begin(seed * 7919, "egypt", start);
            Friend[] here = [.. Enumerable.Range(0, people).Select(n => new Friend((uint)n + 1, $"P{n}", countries[n], Enumerable.Range(0, World.MostPlayers).Where(c => !war.IsTaken(c)).ElementAt(n)))];
            var dice = new Random((int)seed);
            while (!war.War.Over && !war.War.IsLast) { war.Choose(Best(), here); war.Finish(war.War.Mark, dice.NextDouble() < 0.75, []); }
            if (war.War.Over) continue;
            done++;
            war.Choose(Best(), here);
            MatchSetup setup = Alliance.Seats(war.Setup());
            var match = new Match(setup);
            for (byte n = 0; n < people; n++) match.StandIn(n, player);
            while (match.Winner < 0 && match.World.Tick < 45 * 60 * Tide.TicksPerSecond) { match.Step(); match.World.Events.Clear(); }
            Console.WriteLine($"L seed={seed} start={start} skill={war.War.Skill} friends={people} player={player} against={string.Join('/', setup.Players.Where(p => p.Side == 1).Select(p => p.Computer))} winner={match.Winner} minutes={match.World.Tick / 60.0 / Tide.TicksPerSecond:F1}");

            int Best() => Coast.Regions.Select(r => r.Number).Where(r => war.War.FightFor(r) != null).MaxBy(r => war.War.Gains(r).Length);
        }
        return 0;
    }
}
