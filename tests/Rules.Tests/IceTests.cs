using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the ground of White Sea does: ice that carries and breaks, and woods that hide.</summary>
public class IceTests
{
    private static readonly Map Ground = new("White Sea");
    private static IEnumerable<int> Cells => Enumerable.Range(0, Grid.Cells).Where(Ground.Has);
    // Ice over deep water with nothing but ice around it.
    private static readonly int Ice = Cells.First(c => Deep(c) && Enumerable.Range(-6, 13).All(d => Ground.IsIce(c + d) && Ground.Ground[c + d] < -3000 && Ground.IsIce(c + d * Grid.Width)));
    private static bool Deep(int cell) => cell % Grid.Width is > 8 and < 310 && cell / Grid.Width is > 8 and < 278;
    private const int Broken = Map.IceBreaks + 1;

    [Fact]
    public void The_ice_carries_tanks_at_Ebb_and_holds_ships()
    {
        Assert.False(Ground.IsClosed(Mover.Land, Ice, 0) || Ground.IsClosed(Mover.Land, Ice, Map.IceBreaks - 1));
        Assert.True(Ground.IsClosed(Mover.Land, Ice, Broken) && Ground.IsClosed(Mover.Land, Ice, Tide.Cycle - 1));
        Assert.True(Ground.IsClosed(Mover.Ship, Ice, 0) && Ground.IsClosed(Mover.Ship, Ice, Map.IceBreaks - 1));
        Assert.False(Ground.IsClosed(Mover.Ship, Ice, Broken) || Ground.IsClosed(Mover.Ship, Ice, Tide.Cycle - 1));
        Assert.Equal(Site.OnIce, Ground.SiteFor(Catalogue.Standard[Catalogue.Standard.Find("fusion-plant")], Ice, true, 0));
    }

    [Fact]
    public void The_way_over_the_ice_is_open_at_Ebb_only()
    {
        var finder = new PathFinder(Ground) { Margin = 100 };
        var path = new List<PathFinder.Stop>();
        int from = Ground.Home(0, Mover.Land), to = Ground.Home(1, Mover.Land), speed = Today.Unit(Mover.Tank).Speed;
        Assert.True(finder.Find(0, Tread.Tracks, speed, from, to, 0, path));
        Assert.True(finder.Duration < Map.IceBreaks);
        Assert.True(finder.Find(0, Tread.Tracks, speed, from, to, Broken, path));
        Assert.True(finder.Duration > Tide.FallingAt - Broken);
    }

    [Fact]
    public void Who_stays_on_the_ice_sinks_in_seconds()
    {
        var world = new World(1, 10, WorldSettings.Match, map: Ground);
        int tank = world.Add(Mover.Tank, 0, Ice);
        world.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [tank]));
        while (world.Tick < Map.IceBreaks - 5) world.Step();
        Assert.Equal(world.TypeOf(tank).Health * 100, world.Health[tank]);
        while (world.Tick < Map.IceBreaks + 10 * Tide.TicksPerSecond) world.Step();
        Assert.False(world.Alive[tank]);
    }

    [Fact]
    public void Left_alone_a_tank_leaves_the_ice_in_time()
    {
        var world = new World(1, 10, WorldSettings.Match, map: Ground);
        int tank = world.Add(Mover.Tank, 0, Ice);
        while (world.Tick < Tide.FloodAt) world.Step();
        Assert.True(world.Alive[tank] && Ground.NeverCloses(Mover.Land, world.CellOf(tank)));
    }

    [Fact]
    public void A_wood_hides_who_stands_in_it()
    {
        // A tank in a wood, and an enemy in the open 40 m away.
        int wood = Cells.First(c => Deep(c) && Ground.Hides(c) && Enumerable.Range(-4, 9).All(d => Ground.Hides(c + d) && Ground.Hides(c + d * Grid.Width)));
        var world = new World(1, 10, WorldSettings.Match, map: Ground);
        int hidden = world.Add(Mover.Tank, 1, wood), scout = world.Add(Mover.Tank, 0, Ground.Home(0, Mover.Land));
        world.OpenEyes(light: false);
        world.X[scout] = world.X[hidden] + 40_000;
        world.Y[scout] = world.Y[hidden];
        world.Views[0].Look();
        Assert.False(world.Views[0].CanSee(hidden));
        world.X[scout] = world.X[hidden] + 12_000;
        world.Views[0].Look();
        Assert.True(world.Views[0].CanSee(hidden));
    }

    [Fact]
    public void Hovercraft_stay_out_of_the_wood()
    {
        int wood = Cells.First(Ground.Hides);
        Assert.True(Ground.IsBarred(Mover.Hover, wood) && !Ground.IsBarred(Mover.Land, wood) && !Ground.IsBarred(Mover.Foot, wood));
        Assert.NotEqual(Ground.Region(Mover.Hover, wood), Ground.Region(Mover.Hover, Ground.Home(0, Mover.Land)));
        Assert.Equal(Ground.Region(Mover.Foot, wood), Ground.Region(Mover.Foot, Ground.Home(0, Mover.Land)));
        Assert.True(PathFinder.SpeedOn(Ground, Tread.Tracks, 1000, wood, 0) <= 500);
    }
}
