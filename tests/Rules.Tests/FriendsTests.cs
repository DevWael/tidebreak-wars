using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Xunit;
using static TidebreakWars.Rules.Tests.SharedSurvivalTests;

namespace TidebreakWars.Rules.Tests;

/// <summary>Several persons side by side in a usual match: Match.Friends.cs.</summary>
public class FriendsTests
{
    private static MatchSetup Two(ulong seed = 5, params BotLevel?[] ours) =>
        new(seed, [.. (ours.Length > 0 ? ours : [null, null]).Select(o => new PlayerSetup(0, o)), new(1, BotLevel.Easy), new(1, BotLevel.Easy)], Map: "Storm Coast", Mode: MatchMode.Bases);
    private static Match Start(params BotLevel?[] ours) => new(Two(5, ours).ForFriends());
    private static void Wait(Match match, int ticks) { for (int n = 0; n < ticks; n++) match.Step(); }

    [Fact]
    public void Only_matches_with_two_persons_on_one_side_are_for_friends()
    {
        Assert.True(Two().ForFriends().Shared);
        Assert.False(Two(5, null, BotLevel.Easy).ForFriends().Shared);
        Assert.False(new MatchSetup(5, [new(0), new(1)], Map: "Storm Coast", Mode: MatchMode.Bases).ForFriends().Shared); // against each other
        Assert.False((Two() with { Mode = MatchMode.Vents }).ForFriends().Shared);
    }

    [Fact]
    public void Such_a_match_reaches_the_computers_of_the_friends()
    {
        MatchSetup setup = Two().ForFriends() with { Players = [.. Two().Players.Select(p => p with { Country = "france" })] };
        var letter = new Unpacking(new Parcel().Put(setup).Written);
        Assert.True(Post.Setup(ref letter, true).Shared);
    }

    [Fact]
    public void As_long_as_nobody_falls_or_gives_the_match_is_the_one_of_before()
    {
        Match before = new(Two()), now = Start();
        Wait(before, 1200);
        Wait(now, 1200);
        Assert.Equal(before.Fingerprint(), now.Fingerprint());
    }

    [Fact]
    public void Who_falls_plays_on_while_a_friend_stands_and_a_base_vehicle_brings_him_back()
    {
        Match match = Start();
        Wait(match, 20);
        int army = Of(match, 1).Count(i => match.World.Kind[i] != Mover.Fixed);
        Raze(match, 1);
        Wait(match, 5);
        Assert.True(match.IsDown(1));
        Assert.False(match.Players[1].Out);
        Assert.Equal(army, Of(match, 1).Count(i => match.World.Kind[i] != Mover.Fixed));
        int money = match.Players[1].Money;
        Give(match, 0, OrderKind.GiveMoney, 500, type: 1);
        match.Step();
        Assert.InRange(match.Players[1].Money, money + 500, money + 520);
        int vehicle = match.World.Types.Kinds.ToList().FindIndex(t => t.Role == Role.BaseVehicle && match.IsFor(0, t.Index));
        int at = match.World.Add(match.World.Types[vehicle].Index, 0, match.World.Map.Front(match.World.StartOf(0)));
        Assert.True(at >= 0);
        Give(match, 0, OrderKind.GiveUnits, type: 1, units: match.World.IdOf(at));
        Wait(match, 3);
        Assert.False(match.IsDown(1));
    }

    [Fact]
    public void It_is_lost_when_no_friend_stands_any_more()
    {
        Match match = Start();
        Wait(match, 20);
        Raze(match, 1);
        Wait(match, 5);
        Assert.Equal(-1, match.Winner);
        Raze(match, 0);
        Wait(match, 2);
        Assert.Equal(1, match.Winner);
    }

    [Fact]
    public void With_only_a_computer_left_the_fallen_is_out_as_before()
    {
        Match match = Start(null, null, BotLevel.Easy);
        Wait(match, 20);
        Raze(match, 0);
        Raze(match, 1);
        Wait(match, 3);
        Assert.True(match.Players[0].Out && match.Players[1].Out);
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void Nobody_gives_to_an_enemy()
    {
        Match match = Start();
        Wait(match, 5);
        (int own, int his) = (match.Players[0].Money, match.Players[2].Money);
        Give(match, 0, OrderKind.GiveMoney, 500, type: 2);
        match.Step();
        Assert.InRange(match.Players[0].Money, own, own + 20);
        Assert.True(match.Players[2].Money <= his + 20);
    }

    [Fact]
    public void A_save_with_a_fallen_friend_goes_on_the_same_way()
    {
        MatchState state = MatchState.Begin(Start());
        Match match = state.Match;
        Wait(match, 40);
        Raze(match, 1);
        Wait(match, 10);
        Match again = MatchState.Load(state.Save()).Match;
        Wait(match, 400);
        Wait(again, 400);
        Assert.True(again.IsDown(1));
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }
}
