using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>An airship bombs what is near it without being told, one target after the other.</summary>
public class AirshipTests
{
    private const int Minute = 60 * Tide.TicksPerSecond;
    private readonly World _world = new(1, 60, WorldSettings.WithBases);
    private static readonly int Home = Today.Home(1, Mover.Land);

    private int Put(string id, byte player, int x, int y) => _world.Add(_world.Types.Find(id), player, Home + x / 2 + y / 2 * _world.Map.Width);
    private int Airship(int x, int y, Stance stance = Stance.Guard)
    {
        int i = Put("zeppelin", 0, x, y);
        _world.Stances[i] = stance;
        return i;
    }

    private void Run(int ticks, Action? each = null) { for (int t = 0; t < ticks; t++) { _world.Step(); each?.Invoke(); } }
    private long Away(int i, int cell) => Numbers.Sqrt(_world.Map.Between(_world.CellOf(i), cell)) / 1000;

    [Fact]
    public void It_destroys_everything_near_it_by_itself_and_goes_back()
    {
        int[] base_ = [Put("fusion-plant", 1, 45, 0), Put("barracks", 1, 20, 40), Put("halberd", 1, 30, -30)];
        int airship = Airship(0, 0), post = _world.CellOf(airship);
        _world.Stances[base_[2]] = Stance.HoldGround;
        _world.OpenEyes(mapKnown: true, light: false);
        Run(6 * Minute, () => Assert.True(Away(airship, post) < 90));
        Assert.All(base_, i => Assert.False(_world.Alive[i]));
        Assert.True(_world.Alive[airship] && Away(airship, post) < 10, $"{Away(airship, post)} m");
    }

    [Fact]
    public void It_does_not_go_after_what_is_far_away()
    {
        int far = Put("barracks", 1, 140, 0), airship = Airship(0, 0), post = _world.CellOf(airship);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(Minute);
        Assert.True(_world.Alive[far] && Away(airship, post) < 5);
    }

    [Theory]
    [InlineData(Stance.HoldFire)]
    [InlineData(Stance.HoldGround)]
    public void It_stays_when_it_was_told_to(Stance stance)
    {
        Put("barracks", 1, 45, 0);
        int airship = Airship(0, 0, stance), post = _world.CellOf(airship);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(Minute);
        Assert.True(Away(airship, post) < 5);
    }

    [Fact]
    public void Guns_against_aircraft_do_not_scare_it_and_go_first()
    {
        int plant = Put("fusion-plant", 1, 40, 20), guard = Put("skyguard", 1, 40, -20), airship = Airship(0, 0);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(2 * Minute, () => { if (_world.Alive[guard]) Assert.Equal(_world.Types[_world.Type[plant]].Health * 100, _world.Health[plant]); });
        Assert.False(_world.Alive[guard]);
        Assert.True(_world.Alive[airship]);
    }

    [Fact]
    public void Two_of_them_take_two_targets()
    {
        Put("barracks", 1, 40, -30);
        Put("barracks", 1, 40, 30);
        int one = Airship(0, -3), two = Airship(0, 3);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(8 * Tide.TicksPerSecond);
        Assert.True(Math.Abs(_world.Y[one] - _world.Y[two]) > 40_000, $"{_world.Y[one]} {_world.Y[two]}");
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)1)]
    public void It_falls_on_what_is_below_and_burns_it_whoever_it_belongs_to(byte whose)
    {
        int airship = Airship(0, 0), below = Put("barracks", whose, 4, 0), beside = Put("barracks", whose, 70, 0), men = Put("riflemen", whose, -8, 4);
        foreach (int i in new[] { airship, men }) _world.Stances[i] = Stance.HoldFire;
        (_world.X[airship], _world.Y[airship]) = (_world.X[below], _world.Y[below]);
        _world.OpenEyes(mapKnown: true, light: false);
        int full = _world.Health[below];
        _world.Remove(airship, EventKind.Destroyed);
        Run(World.FallsFor(_world.TypeOf(airship)) - 5);
        Assert.Equal(full, _world.Health[below]); // it is still in the air
        Run(10);
        int hit = _world.Health[below];
        Assert.True(hit < full * 3 / 4, $"{hit} of {full}");
        Run(10 * Tide.TicksPerSecond);
        Assert.True(_world.Health[below] < hit, "nothing burns");
        Assert.False(_world.Alive[men]);
        Assert.Equal(_world.TypeOf(beside).Health * 100, _world.Health[beside]);
        Assert.Empty(_world.Shots);
    }

    [Fact]
    public void An_order_of_the_player_comes_first()
    {
        Put("barracks", 1, 40, 0);
        int airship = Airship(0, 0), goal = Home - 30;
        _world.OpenEyes(mapKnown: true, light: false);
        Run(2 * Tide.TicksPerSecond);
        _world.Give(new Command(0, OrderKind.Move, goal, -1, [_world.IdOf(airship)]));
        Run(13 * Tide.TicksPerSecond);
        Assert.True(Away(airship, goal) < 25, $"{Away(airship, goal)} m");
    }
}
