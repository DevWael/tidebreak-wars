using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the screen says about a patrol before it goes: one leg for each point, no false alarm, and nothing about hidden ground.</summary>
public class PatrolForecastTests
{
    private static readonly int Home = Today.Home(0, Mover.Land), A = Home + 24, B = A - 22 * Grid.Width;

    private static List<RouteLeg> Plan(int tick, Round? round, Func<int, bool>? knows, params (OrderKind, int)[] steps) =>
        new RouteForecast(new World(1, 2, WorldSettings.Match)).Plan(0, Today.Unit(Mover.Land), Home, tick, steps, round, knows);

    [Fact]
    public void A_circle_has_a_way_back_to_the_start_and_what_follows_begins_there()
    {
        List<RouteLeg> legs = Plan(0, null, null, (OrderKind.Patrol, A), (OrderKind.Patrol, B), (OrderKind.Patrol, -1), (OrderKind.Move, A));
        Assert.Equal(4, legs.Count);
        Assert.All(legs, leg => Assert.NotEmpty(leg.Points));
        Assert.True(Grid.Between(legs[2].Points[^1].Cell, Home) < 6000L * 6000);
        Assert.Equal(Home, legs[3].From);
        Assert.True(legs[0].Arrive < legs[1].Arrive && legs[1].Arrive < legs[2].Arrive && legs[2].Arrive < legs[3].Arrive);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void A_patrol_on_its_way_keeps_all_its_ways(int next, bool back)
    {
        List<RouteLeg> legs = Plan(0, new Round(Home, next, back), null, (OrderKind.Patrol, A), (OrderKind.Patrol, B));
        Assert.True(Grid.Between(legs[0].From, Home) < 6000L * 6000 && Grid.Between(legs[0].Points[^1].Cell, A) < 6000L * 6000);
        Assert.True(Grid.Between(legs[1].From, A) < 6000L * 6000 && Grid.Between(legs[1].Points[^1].Cell, B) < 6000L * 6000);
    }

    [Fact]
    public void A_point_under_water_is_left_out_and_is_no_danger_and_unknown_ground_tells_nothing()
    {
        int vent = Today.Vent(1), flood = Tide.FloodAt + 100;
        List<RouteLeg> legs = Plan(flood, null, null, (OrderKind.Patrol, vent), (OrderKind.Patrol, A));
        Assert.True(legs[0].LeftOut);
        Assert.False(legs[1].LeftOut);
        Assert.All(legs, leg => Assert.Equal(Risk.None, leg.Risk));
        legs = Plan(flood, null, cell => Grid.Between(cell, Home) < 60_000L * 60_000, (OrderKind.Patrol, vent), (OrderKind.Patrol, A));
        Assert.True(legs[0].Blind && legs[1].Blind);
        Assert.All(legs, leg => Assert.False(leg.LeftOut));
    }
}
