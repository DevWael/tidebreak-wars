using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What a player gets who changes nothing: the game and the match tool both take it from UsualMatch.</summary>
public class UsualMatchTests
{
    [Theory]
    [InlineData("Wadden Sea", BotLevel.Medium, TidePhase.Falling, 2, false)]
    [InlineData("Wadden Sea", BotLevel.Easy, TidePhase.Flood, 6, false)]
    [InlineData("Storm Coast", BotLevel.Hard, TidePhase.Flood, 6, true)]
    public void The_low_ground_opens_when_the_first_armies_are_ready(string map, BotLevel level, TidePhase first, int open, bool places)
    {
        MatchSetup setup = UsualMatch.Of(MatchSetup.Teams(1, map, "1v1", level));
        var clock = new Match(setup).World.Map.Clock;
        Assert.Equal(places, setup.Landmarks);
        Assert.Equal(first, clock.Phase(0));
        Assert.Equal(TidePhase.Falling, clock.Phase((open * 60 - 1) * Tide.TicksPerSecond));
        Assert.Equal(TidePhase.Ebb, clock.Phase((open * 60 + 1) * Tide.TicksPerSecond));
    }

    [Fact]
    public void Two_matches_of_a_turn_have_the_same_neighbours()
    {
        foreach (string map in UsualSeats.Pairs.Keys)
            for (ulong turn = 0; turn < 8; turn++)
            {
                int places = MapFile.PlacesOf(map);
                int[] Of(string teams, ulong seed) => [.. UsualSeats.InTurn(MatchSetup.Teams(seed, map, teams), turn).Players.Select(p => p.Start!.Value)];
                int[] two = Of("1v1", 1), four = Of("2v2", 1);
                Assert.Equal(two, Of("1v1", 2));
                Assert.Equal(4, four.Distinct().Count());
                Assert.All(four, start => Assert.InRange(start, 0, places - 1));
                Assert.Contains((two[0] + 1, two[1] + 1), UsualSeats.Pairs[map]);
                Assert.Equal((four[0] + 1) % places, four[1]);
            }
        Assert.All(UsualSeats.InTurn(MatchSetup.Teams(1, "Wadden Sea", "1v1"), 3).Players, p => Assert.Null(p.Start)); // two places: nothing to choose
        Assert.All(UsualSeats.InTurn(MatchSetup.Teams(1, "Storm Coast", "1v1v1"), 3).Players, p => Assert.Null(p.Start));
    }

    [Theory]
    [InlineData("1v1")]
    [InlineData("2v2")]
    public void The_match_tool_plays_it_when_nobody_says_otherwise(string teams)
    {
        foreach (string map in UsualSeats.Pairs.Keys.Append("Wadden Sea"))
            foreach (BotLevel level in Enum.GetValues<BotLevel>())
                for (ulong seed = 1; seed < 9; seed++)
                {
                    MatchSetup asked = MatchSetup.Teams(seed, map, teams, level), wanted = UsualMatch.Counted(asked), got = Usual.Of(asked);
                    Assert.Equal(UsualMatch.Said(wanted), UsualMatch.Said(got));
                    Assert.Equal(wanted.Players, got.Players);
                    Assert.StartsWith("The usual match", Usual.Say(map, level, teams));
                }
    }

    [Fact]
    public void Another_speed_of_the_sea_begins_at_low_water() => Assert.All(new[] { "Wadden Sea", "Storm Coast" }, map => Assert.Equal(0, UsualMatch.BeginsAt(SeaSpeed.Normal, MatchSetup.Teams(1, map, "1v1"))));
}
