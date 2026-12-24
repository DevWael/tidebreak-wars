using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class RouteForecastTests
{
    private static readonly int Home = Today.Home(0, Mover.Land), Vent = Today.Vent(1);

    private static (World, RouteForecast) New()
    {
        var world = new World(1, 20, WorldSettings.Match);
        return (world, new RouteForecast(world));
    }

    [Theory]
    [InlineData(Mover.Land, 0)]
    [InlineData(Mover.Hover, 0)]
    [InlineData(Mover.Ship, Tide.FloodAt)]
    public void It_tells_when_a_unit_arrives(Mover kind, int start)
    {
        (World world, RouteForecast forecast) = New();
        while (world.Tick < start) world.Step();
        int unit = world.Add(kind, 0, Today.Home(0, kind));
        RouteLeg leg = Assert.Single(forecast.Plan(0, Today.Unit(kind), world.CellOf(unit), world.Tick, [(OrderKind.Move, Vent)]));
        Assert.True(leg.Found);
        int left = world.Tick;
        world.Give(new Command(0, OrderKind.Move, Vent, -1, [unit]));
        do world.Step(); while (world.Order[unit] != OrderKind.None && world.Tick < left + 3000);
        int real = world.Tick - left, told = leg.Arrive - left;
        Assert.InRange(told, real * 80 / 100, real * 110 / 100);
    }

    [Fact]
    public void Steps_follow_each_other_in_time()
    {
        (_, RouteForecast forecast) = New();
        List<RouteLeg> legs = forecast.Plan(0, Today.Unit(Mover.Land), Home, 0, [(OrderKind.Move, Vent), (OrderKind.ForceFire, Vent + 20), (OrderKind.Retreat, -1)]);
        Assert.Equal(3, legs.Count);
        Assert.True(legs[0].Arrive > 0);
        Assert.Equal(legs[1].Arrive + RouteForecast.ForceFireTicks, legs[1].Done);
        Assert.True(legs[2].Points[0].Tick > legs[1].Done);
        Assert.Equal(legs[2].Arrive, legs[2].Points[^1].Tick);
    }

    [Fact]
    public void A_tank_that_is_too_late_sees_the_sea_first_and_waits()
    {
        (World world, RouteForecast forecast) = New();
        RouteLeg early = forecast.Plan(0, Today.Unit(Mover.Land), Home, 0, [(OrderKind.Move, Vent)])[0];
        Assert.DoesNotContain(early.Points, p => p.Risk == Risk.SeaFirst);
        Assert.Equal(0, early.Wait);
        RouteLeg late = forecast.Plan(0, Today.Unit(Mover.Land), Home, Tide.FloodAt - 200, [(OrderKind.Move, Vent)])[0];
        Assert.Equal(Risk.SeaFirst, late.Risk);
        Assert.True(late.Wait > 60 * Tide.TicksPerSecond);
        Assert.InRange(late.WaitAt, 0, late.Points.Count - 1);
        // It is never told to enter a place while the sea is on it.
        Assert.All(late.Points, p => Assert.False(world.Map.IsClosed(Mover.Land, p.Cell, p.Tick)));
    }

    [Fact]
    public void The_end_is_a_risk_when_there_is_no_time_to_come_back()
    {
        (World world, RouteForecast forecast) = New();
        UnitType tank = Today.Unit(Mover.Land);
        int needs = forecast.Plan(0, tank, Home, 0, [(OrderKind.Move, Vent)])[0].Arrive;
        int closes = world.Map.UntilClosed(Mover.Land, Vent, 0);
        int leaves = closes - needs - 200; // it arrives ten seconds before the water
        Assert.Equal(Risk.NoWayBack, forecast.Plan(0, tank, Home, leaves, [(OrderKind.Move, Vent)])[0].Risk);
        // With an order to go home behind it, there is no such risk at the vent.
        List<RouteLeg> back = forecast.Plan(0, tank, Home, 0, [(OrderKind.Move, Vent), (OrderKind.Retreat, -1)]);
        Assert.All(back, l => Assert.Equal(Risk.None, l.Risk));
    }

    [Fact]
    public void An_attack_ends_where_the_target_is_in_range()
    {
        (_, RouteForecast forecast) = New();
        UnitType tank = Today.Unit(Mover.Land);
        RouteLeg move = forecast.Plan(0, tank, Home, 0, [(OrderKind.Move, Vent)])[0], attack = forecast.Plan(0, tank, Home, 0, [(OrderKind.Attack, Vent)])[0];
        Assert.True(attack.Points.Count < move.Points.Count - 15);
        Assert.Equal(Vent, attack.Goal);
    }

    [Fact]
    public void A_place_that_cannot_be_reached_ends_at_the_nearest_one()
    {
        (World world, RouteForecast forecast) = New();
        RouteLeg leg = forecast.Plan(0, Today.Unit(Mover.Ship), Today.Home(0, Mover.Ship), 0, [(OrderKind.Move, Home)])[0];
        Assert.False(world.Map.EverOpen(Mover.Ship, Home));
        Assert.True(!leg.Found || world.Map.EverOpen(Mover.Ship, leg.Points[^1].Cell));
    }
}
