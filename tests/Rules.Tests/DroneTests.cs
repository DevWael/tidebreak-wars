using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Attack drones, the laser that shoots them and missiles down, and the jammer.</summary>
public class DroneTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private readonly World _world = new(1, 60, WorldSettings.WithBases);

    private int Add(string id, byte player, int cell, Stance stance = Stance.Guard)
    {
        int unit = _world.Add(_world.Types.Find(id), player, cell);
        _world.Stances[unit] = stance;
        return unit;
    }

    private void Run(int seconds, Action? each = null)
    {
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _world.Step(); each?.Invoke(); }
    }

    [Fact]
    public void A_tank_cannot_answer_an_attack_drone()
    {
        int drone = Add("shrike", 0, Home), tank = Add("halberd", 1, Home + 20);
        _world.Stances[tank] = Stance.HoldGround; // else it drives out of reach
        Run(60);
        Assert.False(_world.Alive[tank]);
        Assert.Equal(_world.TypeOf(drone).Health * 100, _world.Health[drone]);
    }

    [Fact]
    public void Riflemen_beat_attack_drones_for_less_money()
    {
        for (int n = 0; n < 2; n++) Add("shrike", 0, Home + n * 4 * Grid.Width);
        int[] squads = [.. Enumerable.Range(0, 4).Select(n => Add("riflemen", 1, Home + 20 + (n - 1) * 3 * Grid.Width))];
        Assert.True(4 * _world.Types[_world.Types.Find("riflemen")].Cost < 2 * _world.Types[_world.Types.Find("shrike")].Cost);
        // Left alone they would fly away, so somebody sends them in again and again.
        for (int n = 0; n < 8; n++) { _world.Give(new Command(0, OrderKind.AttackMove, Home + 20, -1, [0, 1])); Run(5); }
        Assert.False(_world.Alive[0] && _world.Alive[1]);
        Assert.True(_world.Health[0] + _world.Health[1] < _world.TypeOf(0).Health * 100); // together less than one of them had
        Assert.True(squads.Sum(i => _world.Health[i]) > squads.Sum(i => _world.TypeOf(i).Health * 60));
    }

    /// <summary>Teams of rockets shoot at a tank that does not move. Returns what it has lost.</summary>
    private static int LostTo(int teams, bool laser, bool jammer = false)
    {
        var world = new World(3, 40, WorldSettings.WithBases);
        int tank = world.Add(world.Types.Find("halberd"), 0, Home);
        world.Stances[tank] = Stance.HoldFire;
        if (laser) world.Add(world.Types.Find("lightkeeper"), 0, Home - 8);
        if (jammer) world.Add(world.Types.Find("hush"), 0, Home - 5);
        for (int n = 0; n < teams; n++) world.Stances[world.Add(world.Types.Find("missile-team"), 1, Home + 27 + (n - teams / 2) * 3 * Grid.Width)] = Stance.HoldGround;
        for (int t = 0; t < 9 * Tide.TicksPerSecond && world.Alive[tank]; t++) world.Step();
        return world.TypeOf(tank).Health * 100 - world.Health[tank];
    }

    [Fact]
    public void A_laser_stops_missiles_one_after_another_so_many_come_through()
    {
        Assert.True(LostTo(1, false) > 0);
        Assert.Equal(0, LostTo(1, true));
        int few = LostTo(3, true), open = LostTo(3, false);
        Assert.InRange(few, 1, open - 1);
    }

    [Fact]
    public void Missiles_lose_their_way_near_a_jammer() => Assert.InRange(LostTo(2, false, true), 1, LostTo(2, false) * 8 / 10);

    [Fact]
    public void A_jammed_drone_does_not_shoot_and_falls()
    {
        int drone = Add("shrike", 0, Home), tank = Add("halberd", 1, Home + 18);
        Add("hush", 1, Home + 20, Stance.HoldFire);
        _world.Give(new Command(0, OrderKind.Attack, -1, tank, [drone]));
        _world.Step();
        Assert.True(_world.IsJammed(drone));
        Run(20);
        Assert.False(_world.Alive[drone]);
        Assert.Equal(_world.TypeOf(tank).Health * 100, _world.Health[tank]);
    }

    [Fact]
    public void Jets_do_not_care_about_jamming_and_lasers()
    {
        int jet = Add("kestrel", 0, Home);
        Add("hush", 1, Home + 10, Stance.HoldFire);
        int laser = Add("lightkeeper", 1, Home + 15, Stance.HoldFire);
        _world.Step();
        Assert.False(_world.IsJammed(jet));
        Assert.Null(_world.Types.GunFor(_world.Type[laser], _world.Type[jet])); // it flies too high for the laser
    }

    [Fact]
    public void Whoever_has_a_radar_sees_a_jammer_from_afar()
    {
        Add("harbour-command", 0, Home);
        int far = Add("hush", 1, Today.Home(1, Mover.Land)), tank = Add("halberd", 1, Today.Home(1, Mover.Land) - 20);
        _world.OpenEyes(light: false);
        Run(1);
        Assert.False(_world.Views[0].CanSee(far));
        Add("radar-uplink", 0, Home + 20 * Grid.Width);
        Run(1);
        Assert.True(_world.Views[0].CanSee(far));
        Assert.False(_world.Views[0].CanSee(tank));
    }

    [Fact]
    public void Drones_stay_out_of_reach_of_a_jammer_that_they_see()
    {
        int drone = Add("shrike", 0, Home - 20);
        Add("hush", 1, Home + 15, Stance.HoldFire);
        Run(25);
        Assert.True(_world.Alive[drone]);
        Assert.False(_world.IsJammed(drone));
    }

    [Fact]
    public void A_laser_truck_follows_the_tanks_but_does_not_drive_into_the_enemy()
    {
        // Sent along with two tanks, and faster than they are.
        int truck = Add("lightkeeper", 0, Home - 35);
        int[] tanks = [Add("halberd", 0, Home - 30), Add("halberd", 0, Home - 30 + 5 * Grid.Width)], teams = [.. Enumerable.Range(0, 4).Select(n => Add("missile-team", 1, Home + 25 + (n - 1) * 3 * Grid.Width, Stance.HoldGround))];
        _world.Give(new Command(0, OrderKind.AttackMove, Home + 30, -1, [truck, .. tanks]));
        long nearest = long.MaxValue;
        Run(20, () => { foreach (int team in teams) if (_world.Alive[team]) nearest = Math.Min(nearest, _world.DistanceBetween(truck, team)); });
        Assert.True(nearest > 40_000L * 40_000, $"it came as near as {Numbers.Sqrt(nearest) / 1000} m");
        Assert.True(_world.Alive[truck]);
        Assert.True(_world.X[truck] > Grid.CentreX(Home - 35) + 20_000, "it should come along"); 
    }
}
