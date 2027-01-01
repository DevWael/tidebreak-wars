using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A person gives up against other persons: Match.GiveUp.cs.</summary>
public class GiveUpTests
{
    private static Command GiveUp(int player) => new((byte)player, OrderKind.GiveUp, -1, -1, []);

    private static Match Of(MatchMode mode, string map, params (int Side, bool Computer)[] players) =>
        new(new MatchSetup(5, [.. players.Select(p => new PlayerSetup((byte)p.Side, p.Computer ? BotLevel.Easy : null))], Map: map, Mode: mode).ForFriends());

    private static void Play(Match match, int ticks, params Command[] orders)
    {
        new Turn(orders, []).Into(match);
        for (int n = 0; n < ticks; n++) match.Step();
    }

    [Theory]
    [InlineData(MatchMode.Bases), InlineData(MatchMode.Vents)]
    public void Of_two_persons_the_other_one_has_won_at_once(MatchMode mode)
    {
        Match match = Of(mode, mode == MatchMode.Bases ? Map.PracticeBases : Map.WaddenSea, (0, false), (1, false));
        Play(match, 100);
        Assert.True(match.CanGiveUp(0) && match.CanGiveUp(1));
        match.World.KeepEvents = true;
        ulong before = match.Fingerprint();
        Play(match, 1, GiveUp(0), GiveUp(1)); // the second one comes too late
        Assert.Equal(1, match.Winner);
        Assert.NotEqual(before, match.Fingerprint());
        Assert.True(match.Players[0].GaveUp && !match.Players[1].GaveUp);
        Assert.Contains(match.World.Events, e => e is { Kind: EventKind.GaveUp, Unit: 0, Other: 0 });
        Assert.False(match.CanGiveUp(1));
    }

    [Fact]
    public void In_teams_a_computer_leads_his_army_on_until_his_friend_gives_up_too()
    {
        Match match = Of(MatchMode.Bases, "Storm Coast", (0, false), (0, false), (1, false), (1, true));
        MatchState state = MatchState.Begin(match);
        Play(match, 200);
        Play(match, 400, GiveUp(0));
        Assert.Equal(-1, match.Winner);
        Assert.True(match.IsLed(0) && !match.IsLed(1) && !match.Players[0].Out);
        Assert.Contains(match.Log, l => l.Command.Player == 0 && l.Command.Kind != OrderKind.GiveUp); // it does something
        match.StandAside(0);
        Assert.True(match.IsLed(0)); // also when he leaves and comes back
        Assert.False(match.CanGiveUp(0));

        Match saved = MatchState.Load(state.Save()).Match;
        Assert.True(saved.Players[0].GaveUp && saved.IsLed(0));
        Assert.Equal(match.Fingerprint(), saved.Fingerprint());
        foreach (Match one in new[] { match, saved }) Play(one, 20, GiveUp(1));
        Assert.Equal((1, 1), (match.Winner, saved.Winner));
        Assert.Equal(match.Fingerprint(), saved.Fingerprint());
    }

    [Fact]
    public void Computers_do_not_go_on_for_the_last_person_of_their_side()
    {
        Match match = Of(MatchMode.Bases, "Storm Coast", (0, false), (0, true), (1, false), (1, true));
        Play(match, 100);
        Play(match, 1, GiveUp(2));
        Assert.Equal(0, match.Winner);
    }

    [Theory]
    [InlineData(MatchMode.Bases), InlineData(MatchMode.Vents)]
    public void With_three_sides_the_others_play_on_without_him(MatchMode mode)
    {
        Match match = Of(mode, "Storm Coast", (0, false), (1, false), (2, false));
        Play(match, 100);
        Play(match, 1, GiveUp(1));
        Assert.Equal(-1, match.Winner);
        Assert.True(match.IsOut(1));
        Play(match, 2000);
        Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Alive[i] && match.World.Team[i] == 1); // and gets nothing new
        Assert.Equal(-1, match.Winner);
        Play(match, 1, GiveUp(0));
        Assert.Equal(2, match.Winner);
    }

    [Fact]
    public void Nobody_gives_up_where_all_persons_are_friends()
    {
        Assert.False(Of(MatchMode.Bases, "Storm Coast", (0, false), (0, false), (1, true)).CanGiveUp(0));
        Assert.False(Of(MatchMode.Bases, Map.PracticeBases, (0, false), (1, true)).CanGiveUp(0));
        var survival = new Match(MatchSetup.SurviveTogether(5, "Storm Coast", BotLevel.Easy, null, null));
        Assert.False(survival.CanGiveUp(0));
        Play(survival, 10, GiveUp(0));
        Assert.False(survival.Players[0].GaveUp || survival.IsLed(0));
    }

    [Fact]
    public void A_replay_ends_in_the_same_way()
    {
        Match match = Of(MatchMode.Bases, "Storm Coast", (0, false), (0, false), (1, false));
        Play(match, 100);
        Play(match, 600, GiveUp(0));
        Play(match, 50, GiveUp(1));
        var again = new Match(match.Setup, replay: true);
        int next = 0;
        while (again.Winner < 0 && again.World.Tick < 5000)
        {
            for (; next < match.Log.Count && match.Log[next].Tick == again.World.Tick; next++) again.Give(match.Log[next].Command);
            again.Step();
        }
        Assert.Equal((1, match.World.Tick, match.Fingerprint()), (again.Winner, again.World.Tick, again.Fingerprint()));
    }
}
