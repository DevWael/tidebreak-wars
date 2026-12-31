using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the Nile Delta brings: bridges that fall, houses that soldiers hold, and fields that stay muddy.</summary>
public class BridgeTests
{
    private readonly World _world = new(1, 20, WorldSettings.Match, map: new Map("Nile Delta"));
    private Map Land => _world.Map;
    private static readonly int Speed = Today.Unit(Mover.Tank).Speed;
    private static int At(int[] mm) => Grid.CellAt(mm[0], mm[1]);
    private static int Middle(Bridge bridge) => Grid.CellAt((bridge.Plan.From[0] + bridge.Plan.To[0]) / 2, (bridge.Plan.From[1] + bridge.Plan.To[1]) / 2);
    private void Run(double seconds) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) _world.Step(); }
    private int Kind(string id) => Array.FindIndex(GroundKind.All, g => g.Id == id);

    /// <summary>Seconds a tank needs from one base to the other, or -1.</summary>
    private int Way(int tick)
    {
        var finder = new PathFinder(Land) { Margin = 100 };
        return finder.Find(0, Tread.Tracks, Speed, Land.Home(0, Mover.Land), Land.Home(1, Mover.Land), tick, []) ? finder.Duration / Tide.TicksPerSecond : -1;
    }

    private void Break(int bridge) => _world.HurtBridges(Grid.CentreX(Middle(Land.Bridges[bridge])), Grid.CentreY(Middle(Land.Bridges[bridge])), 1, World.BridgeHealth * 100);

    /// <summary>A bridge that falls mends the times to safe ground only where they change. Between the bridges people build, a wood burns down, and new ground rises.</summary>
    [Theory]
    [InlineData("Nile Delta")]
    [InlineData("Great Delta")]
    public void The_times_to_safety_are_the_same_as_if_everything_were_measured_anew(string name)
    {
        var map = new Map(name);
        var dice = new Random64(7);
        UnitType[] buildings = [.. Catalogue.Standard.All.Where(t => t is { IsBuilding: true, OnVent: false })];
        int[] fields = [.. Enumerable.Range(0, map.Cells).Where(c => c % map.Width > 40 && c % map.Width < map.Wide - 40 && c / map.Width > 40 && c / map.Width < map.High - 40 && map.EverOpen(Mover.Hover, c) && map.BridgeAt(c) < 0)];
        Assert.True(map.Bridges.Length > 0);
        for (int round = 0; round < 14; round++)
        {
            for (int n = 0; n < 12; n++)
            {
                UnitType type = buildings[dice.Next(buildings.Length)];
                int cell = n < 6 ? map.Home(dice.Next(map.Plan.Starts.Length), Mover.Land) + (dice.Next(60) - 30) * map.Width + dice.Next(60) - 30 : fields[dice.Next(fields.Length)];
                if (map.SiteFor(type, cell, false, 0) == Site.Fine) map.Block(type, cell, true);
            }
            int[] patch = Patch(fields[dice.Next(fields.Length)], 6);
            if (round % 3 == 1) map.Scorch(patch);
            if (round % 5 == 3) map.Harden(patch, [.. patch.Select(c => 5000)]);
            int bridge = dice.Next(map.Bridges.Length);
            map.SetBridge(bridge, !map.Bridges[bridge].Stands);
            Assert.Null(map.WrongTime());
        }

        int[] Patch(int middle, int reach) => [.. from y in Enumerable.Range(-reach, 2 * reach) from x in Enumerable.Range(-reach, 2 * reach) select middle + y * map.Width + x];
    }

    [Fact]
    public void Bridges_carry_tanks_at_every_tide_and_stop_ships()
    {
        Assert.Equal(3, Land.Bridges.Length);
        foreach (Bridge bridge in Land.Bridges)
        {
            int middle = Middle(bridge);
            Assert.True(Land.IsDeck(middle) && Land.NeverCloses(Mover.Land, middle) && !Land.EverOpen(Mover.Ship, middle));
            Assert.False(Land.CanPark(Mover.Land, middle));
            Assert.True(Land.NeverCloses(Mover.Land, At(bridge.Plan.From)) && Land.NeverCloses(Mover.Land, At(bridge.Plan.To)));
        }
        Assert.InRange(Way(Tide.FloodAt), 45, 80); // no waiting for the Ebb
    }

    [Fact]
    public void Without_bridges_tanks_wait_for_the_Ebb_and_ships_sail_up_the_river()
    {
        int sea = Land.Home(0, Mover.Ship), river = Grid.CellAt(320_000, 560_000);
        Assert.NotEqual(Land.Region(Mover.Ship, sea), Land.Region(Mover.Ship, river));
        for (int n = 0; n < 3; n++) Break(n);
        Assert.All(Land.Bridges, b => Assert.False(b.Stands));
        Assert.Equal(Land.Region(Mover.Ship, sea), Land.Region(Mover.Ship, river));
        Assert.Equal(Land.Region(Mover.Land, Land.Home(0, Mover.Land)), Land.Region(Mover.Land, Land.Home(1, Mover.Land)));
        Assert.True(Way(Tide.FloodAt) > (Tide.FallingAt - Tide.FloodAt) / Tide.TicksPerSecond);
        Assert.InRange(Way(0), 45, 100); // through the fords
    }

    [Fact]
    public void Two_ways_lead_over_the_river_at_Flood()
    {
        Break(0);
        Assert.InRange(Way(Tide.FloodAt), 60, 150);
        Break(2);
        Assert.True(Way(Tide.FloodAt) > 90);
    }

    [Fact]
    public void Who_is_on_a_bridge_goes_down_with_it()
    {
        int middle = Middle(Land.Bridges[0]), on = _world.Add(Mover.Tank, 0, middle), beside = _world.Add(Mover.Tank, 0, At(Land.Bridges[0].Plan.From) - 8), ship = _world.Add(Mover.Ship, 1, Land.Home(1, Mover.Ship));
        _world.KeepEvents = true;
        (_world.X[on], _world.Y[on]) = (Grid.CentreX(middle), Grid.CentreY(middle)); // new units never appear on a bridge
        Break(0);
        Assert.Equal((false, true, true), (_world.Alive[on], _world.Alive[beside], _world.Alive[ship]));
        Assert.Contains(_world.Events, e => e.Kind == EventKind.BridgeDown && e.Other == 0);
        Assert.Equal(1, _world.LostToWater[0]);
    }

    [Fact]
    public void Tanks_break_a_bridge_when_they_are_told_to_fire_at_it()
    {
        int middle = Middle(Land.Bridges[0]);
        int[] tanks = [.. Enumerable.Range(0, 5).Select(n => _world.Add(Mover.Tank, 0, At(Land.Bridges[0].Plan.From) - 14 + (n - 2) * 3 * Grid.Width))];
        _world.Give(new Command(0, OrderKind.ForceFire, middle, -1, tanks));
        Run(8);
        Assert.True(Land.Bridges[0].Stands && _world.Bridges[0] < World.BridgeHealth * 100);
        Run(40);
        Assert.False(Land.Bridges[0].Stands);
    }

    [Fact]
    public void A_crew_builds_a_bridge_up_again()
    {
        Break(0);
        int crew = _world.Add(_world.Types.Find("engineers"), 0, At(Land.Bridges[0].Plan.From) - 10);
        Run(20);
        Assert.InRange(_world.Bridges[0], 1, World.BridgeHealth * World.BridgeCarries - 1);
        Assert.False(Land.Bridges[0].Stands);
        Run(40);
        Assert.True(Land.Bridges[0].Stands && _world.Alive[crew]);
        Assert.InRange(Way(Tide.FloodAt), 45, 80);
        Run(60);
        Assert.Equal(World.BridgeHealth * 100, _world.Bridges[0]);
    }

    [Fact]
    public void A_tank_on_its_way_finds_another_when_the_bridge_falls()
    {
        int tank = _world.Add(Mover.Tank, 0, Land.Front(0));
        _world.Give(new Command(0, OrderKind.Move, Grid.CellAt(320_000, 330_000), -1, [tank]));
        Run(3);
        Break(0);
        Run(110);
        Assert.True(_world.Alive[tank]);
        Assert.True(Grid.Between(_world.CellOf(tank), Grid.CellAt(320_000, 330_000)) < 20_000L * 20_000, $"it is at {_world.X[tank] / 1000} {_world.Y[tank] / 1000}");
    }

    [Fact]
    public void Houses_let_only_soldiers_in_and_protect_them()
    {
        int house = Enumerable.Range(0, Grid.Cells).First(c => Land.Kind[c] == Kind("house") && Land.Kind[c + 1] == Kind("house") && Land.Kind[c + Grid.Width] == Kind("house") && c % Grid.Width > 130);
        Assert.True(Land.IsBarred(Mover.Land, house) && Land.IsBarred(Mover.Hover, house) && !Land.IsBarred(Mover.Foot, house));
        int inside = _world.Add(_world.Types.Find("riflemen"), 0, house), outside = _world.Add(_world.Types.Find("riflemen"), 0, Grid.CellAt(320_000, 330_000));
        Assert.True(_world.Types[_world.Type[inside]].Mover == Mover.Foot && TeamView.EyeOf(_world, inside) > TeamView.EyeOf(_world, outside) + 5000);
        Assert.Equal(50, Land.CoverAt(house));
        Assert.Equal(0, Land.CoverAt(_world.CellOf(outside)));
    }

    [Fact]
    public void Fields_are_mud_for_a_minute_after_the_Flood()
    {
        int field = Enumerable.Range(0, Grid.Cells).First(c => Land.Kind[c] == Kind("farm") && Land.Ground[c] is > 900 and < 1500);
        int gone = Enumerable.Range(Tide.FallingAt, Tide.Cycle).First(t => Tide.Level(t) <= Land.Ground[field]);
        int dry = PathFinder.SpeedOn(Land, Tread.Tracks, Speed, field, 0), mud = PathFinder.SpeedOn(Land, Tread.Tracks, Speed, field, gone + 2);
        Assert.Equal(Speed * 90 / 100, dry);
        Assert.InRange(mud, dry * 48 / 100, dry * 52 / 100);
        Assert.Equal(dry, PathFinder.SpeedOn(Land, Tread.Tracks, Speed, field, gone + 61 * Tide.TicksPerSecond));
        Assert.Equal(Speed, PathFinder.SpeedOn(Land, Tread.Hover, Speed, field, gone + 2));
    }

    [Fact]
    public void The_other_side_is_left_and_right_exchanged()
    {
        int cell = Grid.CellAt(101_000, 331_000);
        Assert.Equal(Grid.CellAt(539_000, 331_000), Land.Mirror(cell));
        Assert.Equal(cell, Land.Mirror(Land.Mirror(cell)));
    }

    [Fact]
    public void Stray_fire_does_little_and_enough_harm_breaks_a_bridge()
    {
        _world.HurtBridge(1, World.BridgeHealth * 60);
        Assert.True(Land.Bridges[1].Stands);
        _world.HurtBridge(1, World.BridgeHealth * 40);
        Assert.False(Land.Bridges[1].Stands);
        _world.HurtBridge(1, 100); // nothing is left to break
        Assert.Equal(0, _world.Bridges[1]);
    }

    /// <summary>
    /// Found by the hunt: match 454 of kind=giants. When a bridge fell, the map was measured with the buildings on it. The inside of each factory was a piece of ground
    /// of its own from then on, so every new unit stayed inside and followed no order.
    /// </summary>
    [Fact]
    public void New_units_come_out_of_the_factory_after_a_bridge_has_fallen()
    {
        var world = new World(1, 20, WorldSettings.WithBases, map: new Map("Nile Delta"));
        Map map = world.Map;
        int hangar = world.Types.Find("war-hangar"), home = map.Home(0, Mover.Land);
        int factory = world.Add(hangar, 0, Enumerable.Range(0, map.Cells).Where(c => world.CanPlace(hangar, c)).MinBy(c => map.Between(c, home)));
        int bridge = Middle(map.Bridges[0]);
        world.HurtBridges(Grid.CentreX(bridge), Grid.CentreY(bridge), 1, World.BridgeHealth * 100);
        Assert.False(map.Bridges[0].Stands);
        int tank = world.AddInside(world.Types.Find("halberd"), factory);
        for (int t = 0; t < 15 * Tide.TicksPerSecond; t++) world.Step();
        Assert.False(map.IsBlocked(world.CellOf(tank)));
        world.Give(new Command(0, OrderKind.Move, map.Home(1, Mover.Land), -1, [world.IdOf(tank)]));
        world.Step();
        Assert.Equal(OrderKind.Move, world.Order[tank]);
    }
}
