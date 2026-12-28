using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>How computers grow when nobody runs out of money: Builder.Growth.cs.</summary>
public class GrowthTests
{
    private static Match Play(BotLevel level, int minutes, bool rich = true, Func<Match, bool>? until = null)
    {
        var match = new Match(MatchSetup.Teams(3, Map.PracticeEight, "1v1", level) with { UnlimitedMoney = rich });
        while (match.Winner < 0 && match.World.Tick < minutes * 60 * Tide.TicksPerSecond && until?.Invoke(match) != true) match.Step();
        return match;
    }

    private static int Count(Match match, int player, Func<UnitType, bool> kind) =>
        Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.Player[i] == player && kind(match.World.TypeOf(i)));

    [Theory, InlineData(BotLevel.Easy), InlineData(BotLevel.Hard)]
    public void A_rich_computer_starts_another_base_far_from_the_first(BotLevel level)
    {
        Match match = Play(level, 25, until: m => m.World.Tick % 200 == 0 && Enumerable.Range(0, 2).Any(p => Count(m, p, t => t.Role == Role.Command) > 1));
        World world = match.World;
        int[] bases = [.. Enumerable.Range(0, 2).Select(p => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p && world.TypeOf(i).Role == Role.Command).ToArray()).First(b => b.Length > 1)];
        Assert.True(world.DistanceBetween(bases[0], bases[1]) > 100_000L * 100_000);
    }

    [Fact]
    public void One_who_earns_his_money_does_not_begin_with_another_base()
    {
        Match match = Play(BotLevel.Hard, 7, rich: false);
        Assert.All(Enumerable.Range(0, 2), p => Assert.True(Count(match, p, t => t.Role == Role.Command) <= 1));
    }

    [Fact]
    public void Even_Admirals_leave_room_for_a_smooth_match()
    {
        Match match = Play(BotLevel.Admiral, 9);
        Assert.All(Enumerable.Range(0, 2), p => Assert.InRange(Count(match, p, _ => true), 0, 1000));
    }

    /// <summary>It used to pay for every free vent first and stood there without an army until minute six, with the price of three factories in the bank.</summary>
    [Theory, InlineData(BotLevel.Easy, 6), InlineData(BotLevel.Medium, 5), InlineData(BotLevel.Hard, 4)]
    public void On_a_big_map_a_computer_builds_a_factory_before_it_takes_every_vent(BotLevel level, int minutes)
    {
        var match = new Match(MatchSetup.Teams(3, "Storm Coast", "1v1", level));
        while (match.World.Tick < minutes * 60 * Tide.TicksPerSecond) match.Step();
        Assert.All(Enumerable.Range(0, 2), p => Assert.True(Count(match, p, t => t.Role == Role.Factory) > 0));
    }

    [Fact]
    public void On_a_big_map_even_an_easy_computer_does_not_let_its_money_lie()
    {
        var match = new Match(MatchSetup.Teams(3, "Storm Coast", "1v1", BotLevel.Easy));
        while (match.World.Tick < 10 * 60 * Tide.TicksPerSecond) match.Step();
        Assert.All(Enumerable.Range(0, 2), p => Assert.InRange(match.Players[p].Money, 0, 6000));
    }
}
