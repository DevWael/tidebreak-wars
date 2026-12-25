using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The computer gives the orders Patrol and Escort like a player, from Medium on.</summary>
public class BuilderPatrolTests
{
    private static Match Play(BotLevel level, int minutes, SeaSpeed sea = SeaSpeed.Normal, Action<Match>? each = null, ulong seed = 7)
    {
        var match = new Match(Today.Bases(seed, level, level) with { StartMoney = 20_000, Sea = sea });
        for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0; t++) { match.Step(); each?.Invoke(match); }
        return match;
    }

    private static int Count(Match match, OrderKind kind) => match.Log.Count(l => l.Command.Kind == kind);

    [Theory]
    [InlineData(BotLevel.Medium, SeaSpeed.Normal)]
    [InlineData(BotLevel.Hard, SeaSpeed.Slow)]
    [InlineData(BotLevel.Medium, SeaSpeed.LowWater)]
    [InlineData(BotLevel.Medium, SeaSpeed.HighWater)]
    public void From_medium_on_it_patrols_with_scouts_and_armed_units(BotLevel level, SeaSpeed sea)
    {
        var watchmen = new HashSet<string>();
        Play(level, 12, sea, m =>
        {
            if (m.World.Tick % 100 != 0) return;
            for (int i = 0; i < m.World.Count; i++) if (m.World.Alive[i] && m.World.IsOnPatrol(i)) watchmen.Add(m.World.TypeOf(i).Role.ToString());
        });
        Assert.Contains("Scout", watchmen);
        Assert.True(watchmen.Count > 1, string.Join(" ", watchmen)); // and somebody armed between the extractors
    }

    /// <summary>Not in every match has it something to escort, but in most.</summary>
    [Fact]
    public void From_medium_on_it_sends_escorts_along()
    {
        int escorts = 0;
        for (ulong seed = 7; seed < 12 && escorts == 0; seed++) escorts = Count(Play(BotLevel.Medium, 12, seed: seed), OrderKind.Escort);
        Assert.True(escorts > 0);
    }

    [Fact]
    public void Easy_does_neither()
    {
        Match match = Play(BotLevel.Easy, 10);
        Assert.Equal((0, 0), (Count(match, OrderKind.Patrol), Count(match, OrderKind.Escort)));
    }

    [Fact]
    public void The_same_match_can_be_played_again_from_its_orders()
    {
        Match match = Play(BotLevel.Medium, 8);
        var again = new Match(match.Setup, replay: true);
        int next = 0;
        while (again.World.Tick < match.World.Tick)
        {
            for (; next < match.Log.Count && match.Log[next].Tick == again.World.Tick; next++) again.Give(match.Log[next].Command);
            again.Step();
        }
        Assert.True(Count(match, OrderKind.Patrol) > 0);
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }
}
