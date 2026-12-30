using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What a player gets who changes nothing: the game and the match tool both take it from UsualMatch.</summary>
public class UsualMatchTests
{
    [Theory]
    [InlineData("Wadden Sea", TidePhase.Falling, 2, false)]
    [InlineData("Storm Coast", TidePhase.Flood, 6, true)]
    public void The_low_ground_opens_when_the_first_armies_are_ready(string map, TidePhase first, int open, bool places)
    {
        MatchSetup setup = UsualMatch.Of(MatchSetup.Teams(1, map, "1v1"));
        var clock = new Match(setup).World.Map.Clock;
        Assert.Equal(places, setup.Landmarks);
        Assert.Equal(first, clock.Phase(0));
        Assert.Equal(TidePhase.Falling, clock.Phase((open * 60 - 1) * Tide.TicksPerSecond));
        Assert.Equal(TidePhase.Ebb, clock.Phase((open * 60 + 1) * Tide.TicksPerSecond));
    }

    [Fact]
    public void Another_speed_of_the_sea_begins_at_low_water() => Assert.All(new[] { "Wadden Sea", "Storm Coast" }, map => Assert.Equal(0, UsualMatch.BeginsAt(SeaSpeed.Normal, map)));
}
