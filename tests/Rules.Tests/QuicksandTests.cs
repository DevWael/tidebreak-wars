using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the Bay of the Mount brings: quicksand, and a walled town that is an island at Flood.</summary>
public class QuicksandTests
{
    private readonly World _world = new(1, 20, WorldSettings.Match, map: new Map("Bay of the Mount"));
    private Map Land => _world.Map;
    private void Run(double seconds) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) _world.Step(); }
    private static int Kind(string id) => Array.FindIndex(GroundKind.All, g => g.Id == id);
    /// <summary>A place with quicksand all around it.</summary>
    private int Middle => Enumerable.Range(0, Grid.Cells).First(c => c % Grid.Width is > 10 and < 310 && c / Grid.Width > 10 && Enumerable.Range(-3, 7).All(d => Land.IsQuicksand(c + d) && Land.IsQuicksand(c + d * Grid.Width)));

    private int Put(string type, int cell, Stance stance = Stance.HoldGround)
    {
        int unit = _world.Add(_world.Types.Find(type), 0, cell);
        (_world.X[unit], _world.Y[unit], _world.Stances[unit]) = (Grid.CentreX(cell), Grid.CentreY(cell), stance);
        return unit;
    }

    [Theory]
    [InlineData("halberd")]
    [InlineData("riflemen")]
    public void Who_stands_still_sinks_after_three_seconds(string type)
    {
        int unit = Put(type, Middle);
        Run(2.5);
        Assert.Equal((true, _world.TypeOf(unit).Health * 100, 0), (_world.Alive[unit], _world.Health[unit], _world.SinkingOf(unit)));
        Run(4);
        Assert.True(_world.Health[unit] < _world.TypeOf(unit).Health * 100 && _world.SinkingOf(unit) > 0);
        Run(12);
        Assert.False(_world.Alive[unit]);
        Assert.Equal(1, _world.LostToWater[0]);
    }

    [Fact]
    public void Soldiers_swim_over_it_at_Flood()
    {
        while (_world.Tick < Tide.FloodAt) _world.Step();
        int squad = Put("riflemen", Middle);
        Run(15);
        Assert.True(_world.Alive[squad] && _world.Health[squad] == _world.TypeOf(squad).Health * 100);
    }

    [Fact]
    public void Hovercraft_do_not_sink()
    {
        int skiff = Put("skiff-lancer", Middle);
        Run(15);
        Assert.True(_world.Alive[skiff] && _world.Health[skiff] == _world.TypeOf(skiff).Health * 100);
    }

    [Fact]
    public void Who_drives_on_gets_through_and_nobody_stops_there()
    {
        int from = Enumerable.Range(1, 60).Select(d => Middle - d).First(c => !Land.IsQuicksand(c) && Land.CanPark(Mover.Land, c)), to = Enumerable.Range(1, 60).Select(d => Middle + d).First(c => !Land.IsQuicksand(c) && Land.CanPark(Mover.Land, c));
        int tank = Put("halberd", from, Stance.HoldFire);
        _world.Give(new Command(0, OrderKind.Move, to, -1, [tank]));
        Run(30);
        Assert.True(_world.Alive[tank]);
        Assert.Equal(_world.TypeOf(tank).Health * 100, _world.Health[tank]);
        Assert.False(Land.IsQuicksand(_world.CellOf(tank)));
        // An order to stop in it ends beside it.
        _world.Give(new Command(0, OrderKind.Move, Middle, -1, [tank]));
        Run(20);
        Assert.False(Land.IsQuicksand(_world.CellOf(tank)));
        Assert.False(Land.CanPark(Mover.Land, Middle) || Land.CanPark(Mover.Foot, Middle));
    }

    [Fact]
    public void Tanks_reach_the_town_through_the_gate_at_Ebb_only()
    {
        int square = Land.Vents.Single(v => v.Name == "Mount Vent").Cell, home = Land.Home(0, Mover.Land), speed = Today.Unit(Mover.Tank).Speed;
        var finder = new PathFinder(Land) { Margin = 100 };
        Assert.True(finder.Find(0, Tread.Tracks, speed, home, square, 0, []));
        Assert.InRange(finder.Duration / Tide.TicksPerSecond, 25, 80);
        Assert.True(!finder.Find(0, Tread.Tracks, speed, home, square, Tide.FloodAt, []) || finder.Duration > Tide.FallingAt - Tide.FloodAt);
        Assert.True(Land.NeverCloses(Mover.Land, square));
    }

    [Fact]
    public void Soldiers_hold_the_town_wall()
    {
        int wall = Enumerable.Range(0, Grid.Cells).First(c => Land.Kind[c] == Kind("wall"));
        Assert.True(Land.IsBarred(Mover.Land, wall) && !Land.IsBarred(Mover.Foot, wall) && Land.KindAt(wall).IsRoof);
        Assert.Equal(60, Land.CoverAt(wall));
        int region = Land.Region(Mover.Foot, Land.Home(0, Mover.Land));
        int all = Enumerable.Range(0, Grid.Cells).Count(c => Land.Kind[c] == Kind("wall")), reached = Enumerable.Range(0, Grid.Cells).Count(c => Land.Kind[c] == Kind("wall") && Land.Region(Mover.Foot, c) == region);
        Assert.True(reached > all * 8 / 10, $"soldiers reach {reached} of {all} cells of the wall");
    }
}
