using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A match in which nobody runs out of money.</summary>
public class UnlimitedMoneyTests
{
    private const int Minute = 60 * Tide.TicksPerSecond;

    [Fact]
    public void Money_never_runs_out_for_anybody()
    {
        var match = new Match(Today.Bases(1) with { UnlimitedMoney = true, StartMoney = 0 });
        World world = match.World;
        int plant = world.Types.Find("fusion-plant");
        for (byte player = 0; player < 2; player++)
            match.Give(new Command(player, OrderKind.Build, -1, -1, [world.IdOf(Enumerable.Range(0, world.Count).First(i => world.Player[i] == player && world.TypeOf(i).IsCore))], Type: plant));
        for (int t = 0; t <= world.Types[plant].BuildTicks; t++)
        {
            Assert.All(match.Players, p => Assert.Equal(Match.Plenty, p.Money));
            match.Step();
        }
        Assert.All(match.Players, p => Assert.Equal((JobState.Ready, match.PriceOf(0, plant)), (p.Queue[0].State, p.Spent)));
    }

    [Fact]
    public void It_is_off_unless_chosen_and_means_nothing_without_bases()
    {
        Assert.False(new Match(Today.Bases(1)).UnlimitedMoney);
        Match plain = new(Today.Duel(1)), chosen = new(Today.Duel(1) with { UnlimitedMoney = true });
        for (int t = 0; t < 100; t++) { plain.Step(); chosen.Step(); }
        Assert.False(chosen.UnlimitedMoney);
        Assert.Equal(plain.Fingerprint(), chosen.Fingerprint());
    }

    [Fact]
    public void The_computer_uses_it_and_the_match_can_be_played_again()
    {
        Match Play(bool unlimited)
        {
            var match = new Match(Today.Bases(5, BotLevel.Medium, BotLevel.Hard) with { UnlimitedMoney = unlimited });
            while (match.World.Tick < 6 * Minute && match.Winner < 0) match.Step();
            return match;
        }
        Match rich = Play(true), poor = Play(false);
        for (int p = 0; p < 2; p++) Assert.True(rich.Players[p].Spent > poor.Players[p].Spent, $"{rich.Players[p].Spent} against {poor.Players[p].Spent}");

        var again = new Match(rich.Setup, replay: true);
        int next = 0;
        while (again.World.Tick < rich.World.Tick)
        {
            while (next < rich.Log.Count && rich.Log[next].Tick == again.World.Tick) again.Give(rich.Log[next++].Command);
            again.Step();
        }
        Assert.Equal(rich.Fingerprint(), again.Fingerprint());
    }
}
