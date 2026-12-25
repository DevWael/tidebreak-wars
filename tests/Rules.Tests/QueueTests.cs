using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Every kind of order can wait behind the others.</summary>
public class QueueTests
{
    private static readonly int Home = Today.Home(0, Mover.Land), Vent = Today.Vent(1);

    private static (World, int) One(Mover kind = Mover.Land, int cell = -1)
    {
        var world = new World(1, 20, WorldSettings.Match);
        return (world, world.Add(kind, 0, cell < 0 ? Today.Home(0, kind) : cell));
    }

    private static void Run(World world, int ticks) { for (int t = 0; t < ticks; t++) world.Step(); }
    private static void Queue(World world, OrderKind kind, int cell, params int[] units) => world.Give(new Command(0, kind, cell, -1, units, Queue: true));

    [Fact]
    public void A_tank_drives_there_first_and_then_locks_down()
    {
        (World world, int tank) = One();
        Queue(world, OrderKind.Move, Home + 14, tank);
        Queue(world, OrderKind.Ability, -1, tank);
        Queue(world, OrderKind.Move, Home - 14, tank);
        Run(world, 5);
        Assert.False(world.Locked[tank]);
        Run(world, 300);
        Assert.True(world.Locked[tank]);
        Assert.True(world.X[tank] > Grid.CentreX(Home) + 20_000);
        Assert.Single(world.PlanOf(tank)); // the rest waits until the player lets it go
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [tank]));
        Run(world, 400);
        Assert.False(world.Locked[tank]);
        Assert.True(world.X[tank] < Grid.CentreX(Home) - 20_000);
    }

    [Fact]
    public void Locking_down_again_right_after_a_lock_waits_for_the_ability()
    {
        (World world, int tank) = One();
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [tank]));
        Run(world, 50);
        world.Give(new Command(0, OrderKind.Move, Home + 1, -1, [tank]));
        Queue(world, OrderKind.Ability, -1, tank);
        Run(world, 150);
        Assert.True(world.Locked[tank]);
        Assert.Empty(world.PlanOf(tank));
    }

    [Fact]
    public void A_hovercraft_boosts_and_goes_on()
    {
        (World world, int skiff) = One(Mover.Hover);
        Queue(world, OrderKind.Move, Home + 5, skiff);
        Queue(world, OrderKind.Ability, -1, skiff);
        Queue(world, OrderKind.Move, Home + 30, skiff);
        Run(world, 200);
        Assert.True(world.AbilityReady[skiff] > 0);
        Assert.True(world.X[skiff] > Grid.CentreX(Home) + 50_000);
    }

    [Fact]
    public void A_queued_formation_keeps_its_line_and_its_pace()
    {
        var world = new World(1, 20, WorldSettings.Match);
        int[] tanks = [.. Enumerable.Range(0, 3).Select(_ => world.Add(Mover.Land, 0, Home))];
        world.Give(new Command(0, OrderKind.Move, Home - 5 * Grid.Width, -1, tanks));
        world.Give(new Command(0, OrderKind.Move, Home - 20, -1, tanks, CellEnd: Home + 20, Queue: true));
        Run(world, 700);
        Assert.True(tanks.Max(i => world.X[i]) - tanks.Min(i => world.X[i]) > 60_000);
        Assert.True(tanks.Max(i => world.Y[i]) - tanks.Min(i => world.Y[i]) < 8000);
    }

    [Fact]
    public void Force_fire_goes_on_after_ten_seconds_when_more_is_to_do()
    {
        (World world, int tank) = One();
        world.KeepEvents = true;
        Queue(world, OrderKind.ForceFire, Home + 10, tank);
        Run(world, RouteForecast.ForceFireTicks * 2);
        Assert.Equal(OrderKind.ForceFire, world.Order[tank]); // alone it never ends
        Queue(world, OrderKind.Move, Home - 14, tank);
        Run(world, 5);
        Assert.NotEqual(OrderKind.ForceFire, world.Order[tank]);
        Run(world, 300);
        Assert.True(world.X[tank] < Grid.CentreX(Home) - 20_000);
    }

    [Fact]
    public void All_shells_of_a_queued_force_fire_go_to_one_spot()
    {
        var world = new World(1, 20, WorldSettings.Match) { KeepEvents = true };
        int[] tanks = [.. Enumerable.Range(0, 6).Select(_ => world.Add(Mover.Land, 0, Home))];
        world.Give(new Command(0, OrderKind.Move, Home + 3, -1, tanks));
        world.Give(new Command(0, OrderKind.ForceFire, Home + 16, -1, tanks, Queue: true));
        var spots = new HashSet<(int, int)>();
        for (int t = 0; t < 400; t++) { world.Events.Clear(); world.Step(); foreach (Event e in world.Events) if (e.Kind == EventKind.GroundShot) spots.Add((e.X, e.Y)); }
        Assert.Equal((Grid.CentreX(Home + 16), Grid.CentreY(Home + 16)), Assert.Single(spots));
    }

    [Fact]
    public void Force_fire_waits_for_the_sea_and_is_not_forgotten()
    {
        // At Flood no tank can come near enough to the middle vent. At the next Ebb it can.
        var world = new World(1, 20, WorldSettings.Match) { KeepEvents = true };
        while (world.Tick < Tide.FloodAt) world.Step();
        int tank = world.Add(Mover.Land, 0, Home);
        Queue(world, OrderKind.ForceFire, Vent, tank);
        Queue(world, OrderKind.Move, Home, tank);
        Run(world, 600);
        Assert.Equal((OrderKind.ForceFire, 1), (world.Order[tank], world.PlanOf(tank).Length));
        world.Events.Clear();
        Run(world, Tide.Cycle - Tide.FloodAt + 1200);
        Assert.Contains(world.Events, e => e.Kind == EventKind.GroundShot);
        Run(world, 1200);
        Assert.Equal(OrderKind.None, world.Order[tank]); // and then it went home
        Assert.False(world.WaitsForTide(tank));
    }

    [Fact]
    public void A_unit_waits_for_the_tide_and_then_goes()
    {
        (World world, int ship) = One(Mover.Ship);
        int start = world.X[ship];
        Queue(world, OrderKind.AwaitTide, (int)TidePhase.Flood, ship);
        Queue(world, OrderKind.Move, Vent, ship);
        Run(world, Tide.FloodAt - 10);
        Assert.Equal(OrderKind.AwaitTide, world.Order[ship]);
        Assert.Equal(start, world.X[ship]);
        Run(world, 200);
        Assert.Equal(OrderKind.Move, world.Order[ship]);
        Assert.NotEqual(start, world.X[ship]);
    }

    [Fact]
    public void Waiting_for_the_tide_never_costs_a_tank()
    {
        (World world, int tank) = One(Mover.Land, Vent);
        Queue(world, OrderKind.AwaitTide, (int)TidePhase.Falling, tank);
        Queue(world, OrderKind.Move, Home, tank);
        Run(world, Tide.FloodAt);
        Assert.True(world.Alive[tank]);
        Assert.True(world.Map.IsSafe(0, Mover.Land, world.CellOf(tank)));
        Assert.Equal((OrderKind.AwaitTide, 1), (world.Order[tank], world.PlanOf(tank).Length)); // it still waits, up there
        Run(world, Tide.Cycle - Tide.FloodAt + 600);
        Assert.Equal(OrderKind.None, world.Order[tank]);
        Assert.Empty(world.PlanOf(tank));
    }

    [Theory]
    [InlineData(TidePhase.Flood, 0, Tide.FloodAt)]
    [InlineData(TidePhase.Ebb, Tide.FloodAt, Tide.Cycle - Tide.FloodAt)]
    [InlineData(TidePhase.Ebb, 100, 0)]
    public void The_forecast_knows_how_long_the_sea_takes(TidePhase phase, int tick, int ticks)
    {
        Assert.Equal(ticks, Tide.TicksUntil(phase, tick));
        List<RouteLeg> legs = new RouteForecast(new World(1, 2, WorldSettings.Match)).Plan(0, Today.Unit(Mover.Hover), Home, tick, [(OrderKind.AwaitTide, (int)phase), (OrderKind.Move, Home + 20)]);
        Assert.Equal(tick + ticks, legs[0].Done);
        Assert.True(legs[1].Points[0].Tick > tick + ticks);
    }
}
