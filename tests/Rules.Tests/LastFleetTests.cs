using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using Xunit;
using CoastWar = TidebreakWars.Conquest.War;

namespace TidebreakWars.Rules.Tests;

/// <summary>In the last battle a few ships come first, and the fleet at the second high water at the earliest: src/Rules/Builder.Leader.cs.</summary>
public sealed class LastFleetTests
{
    private static MatchSetup Last(BotLevel level, ulong from = 0)
    {
        for (ulong seed = from; ; seed++)
        {
            CoastWar war = CoastWar.Begin(seed, "egypt", level);
            for (int n = 0; n < 200 && !war.Over && !war.IsLast; n++) { war.Choose(Best(war)); war.Finish(n % 4 != 2); }
            if (war.Over || war.LevelNow != level) continue;
            war.Choose(Best(war));
            if (war.Setup() is { Sea: SeaSpeed.Normal } setup) return setup;
        }
        static int Best(CoastWar war) => Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null).MaxBy(r => war.Gains(r).Length);
    }

    [Theory]
    [InlineData(BotLevel.Easy, 3)]
    [InlineData(BotLevel.Medium, 3)]
    [InlineData(BotLevel.Hard, 6)]
    [InlineData(BotLevel.Admiral, int.MaxValue)]
    public void How_many_ships_he_may_have_at_first_goes_by_what_the_war_has_come_to(BotLevel level, int ships)
    {
        MatchSetup setup = Last(level);
        var match = new Match(setup);
        Assert.Equal(ships, Allowed(match, setup.Leader));
        // Nobody else is held back, and he is not when there is no person against him.
        for (byte p = 1; p < setup.Players.Length; p++) if (p != setup.Leader) Assert.Equal(int.MaxValue, Allowed(match, p));
        var alone = new Match(setup with { Players = [setup.Players[0] with { Computer = BotLevel.Medium }, .. setup.Players[1..]] });
        Assert.Equal(int.MaxValue, Allowed(alone, setup.Leader));
        Assert.Equal(int.MaxValue, Allowed(new Match(setup with { Leader = -1 }), setup.Leader));

        int Allowed(Match m, int who) => new Builder(m, (byte)who, setup.Players[who].Computer!.Value, 1).FleetAllowed.Ships;
    }

    [Theory]
    [InlineData(0)] // a rich one, who orders four ships in one moment
    [InlineData(100)]
    [InlineData(200)]
    public void Until_the_second_high_water_on_Medium_he_has_three_ships_and_no_more(ulong from)
    {
        MatchSetup setup = Last(BotLevel.Medium, from);
        var match = new Match(setup);
        match.StandIn(0, BotLevel.Medium);
        World world = match.World;
        int most = 0, until = 11 * 60 * Tide.TicksPerSecond;
        while (match.Winner < 0 && world.Tick < until)
        {
            match.Step();
            world.Events.Clear();
            if (world.Tick % 100 == 0) most = Math.Max(most, Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == setup.Leader && world.Kind[i] == Mover.Ship && world.TypeOf(i) is { Dives: 0, Seats: 0, Tab: not Tab.None } type && type.Prefers[(int)Armour.Heavy] > 0));
        }
        Assert.InRange(most, 0, 3);
    }
}
