using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What units do by themselves. Nobody gives them an order in most of these tests.</summary>
public class MindTests
{
    private static readonly int Home = Today.Home(0, Mover.Tank); // a dry plateau, 80 m around
    private static readonly int Sea = Today.Home(0, Mover.Ship);  // a deep basin
    private readonly World _world = new(1, 40, WorldSettings.Match);

    private void Run(int seconds, Action? each = null)
    {
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _world.Step(); each?.Invoke(); }
    }

    private int Add(Mover kind, int team, int cell, int healthPercent = 100, Stance stance = Stance.Guard)
    {
        int unit = _world.Add(kind, (byte)team, cell);
        _world.Health[unit] = Today.Unit(kind).Health * healthPercent;
        _world.Stances[unit] = stance;
        return unit;
    }

    private int Metres(int a, int b) => Numbers.Sqrt(_world.DistanceBetween(a, b)) / 1000;
    private int MetresFrom(int unit, int cell)
    {
        long dx = _world.X[unit] - Grid.CentreX(cell), dy = _world.Y[unit] - Grid.CentreY(cell);
        return Numbers.Sqrt(dx * dx + dy * dy) / 1000;
    }

    [Fact]
    public void A_unit_finishes_off_the_enemy_that_is_nearly_dead()
    {
        int tank = Add(Mover.Tank, 0, Home);
        Add(Mover.Tank, 1, Home + 15);
        int dying = Add(Mover.Tank, 1, Home - 20, 10);
        for (int t = 0; t < 20 && _world.Aim[tank] < 0; t++) _world.Step();
        Assert.Equal(dying, _world.Aim[tank]);
    }

    [Fact]
    public void A_group_does_not_waste_its_shots_on_one_dying_enemy()
    {
        for (int n = 0; n < 6; n++) Add(Mover.Tank, 0, Home + n * 6 * Grid.Width);
        int dying = Add(Mover.Tank, 1, Home + 18, 8), healthy = Add(Mover.Tank, 1, Home + 18 + 12 * Grid.Width);
        Run(1);
        Assert.False(_world.Alive[dying]);
        Assert.True(_world.Health[healthy] <= Today.Unit(Mover.Tank).Health * 100 - 3 * Today.Unit(Mover.Tank).Damage * 125, "most of the first shots should go to the other tank");
    }

    [Fact]
    public void A_ship_keeps_a_tank_at_a_distance_where_only_the_ship_can_fire()
    {
        // The tank stands on the shore of the basin.
        int ship = Add(Mover.Ship, 0, Sea);
        int tank = _world.Add(Mover.Tank, 1, Sea - 52);
        _world.Stances[tank] = Stance.HoldGround;
        Assert.True(Metres(ship, tank) > 90);
        _world.Give(new Command(0, OrderKind.AttackMove, Sea - 25, -1, [ship]));
        int nearest = 1000;
        for (int t = 0; t < 60 * Tide.TicksPerSecond && _world.Alive[tank]; t++) { _world.Step(); nearest = Math.Min(nearest, Metres(ship, tank)); }
        Assert.False(_world.Alive[tank]);
        Assert.True(nearest > 52, $"it came as near as {nearest} m");
        Assert.True(_world.Health[ship] > Today.Unit(Mover.Ship).Health * 80);
    }

    [Fact]
    public void A_badly_hurt_tank_pulls_back_while_its_friends_hold()
    {
        // Whether it gets away in time also depends on when it looks around, so one fight says nothing.
        const int fights = 24;
        int saved = 0;
        for (ulong seed = 1; seed <= fights; seed++)
        {
            var world = new World(seed, 40, WorldSettings.Match);
            int Tank(byte team, int cell, int healthPercent = 100, Stance stance = Stance.Guard)
            {
                int unit = world.Add(Mover.Tank, team, cell);
                world.Health[unit] = Today.Unit(Mover.Tank).Health * healthPercent;
                world.Stances[unit] = stance;
                return unit;
            }
            int[] healthy = [Tank(0, Home), Tank(0, Home + 8 * Grid.Width), Tank(0, Home - 8 * Grid.Width)];
            int hurt = Tank(0, Home + 3, 55), start = world.X[hurt];
            for (int n = 0; n < 2; n++) Tank(1, Home + 27 + (n * 2 - 1) * 8 * Grid.Width, 100, Stance.HoldGround);
            for (int t = 0; t < 8 * Tide.TicksPerSecond; t++) world.Step();
            if (world.Alive[hurt]) saved++;
            Assert.All(healthy, i => Assert.True(world.Alive[i] && world.X[i] > start - 16_000));
        }
        Assert.True(saved >= fights / 4, $"only {saved} of {fights} came away");
    }

    [Fact]
    public void Skiffs_avoid_a_tank_alone_and_attack_it_together()
    {
        int alone = Add(Mover.Hover, 0, Home);
        int tank = Add(Mover.Tank, 1, Home + 29, 100, Stance.HoldGround);
        int full = _world.Health[tank];
        Run(8);
        Assert.True(Metres(alone, tank) > 50, $"{Metres(alone, tank)} {_world.Health[alone]} {_world.Health[tank]}");
        Assert.True( _world.Health[alone] == Today.Unit(Mover.Hover).Health * 100, "alone it keeps away");
        Assert.Equal(full, _world.Health[tank]);
        for (int n = 0; n < 5; n++) Add(Mover.Hover, 0, Home + (n - 2) * 5 * Grid.Width);
        Run(12);
        Assert.True(_world.Health[tank] < full / 2 || !_world.Alive[tank], "together they go in");
    }

    [Fact]
    public void Guards_help_a_friend_and_go_back_to_their_post()
    {
        int guard = Add(Mover.Tank, 0, Home), friend = Add(Mover.Tank, 0, Home + 13, 100, Stance.HoldGround);
        int post = _world.CellOf(guard);
        int raider = Add(Mover.Hover, 1, Home + 13 + 23, 100, Stance.HoldGround); // 72 m away, in range of the friend only
        int farthest = 0;
        for (int t = 0; t < 30 * Tide.TicksPerSecond && _world.Alive[raider]; t++) { _world.Step(); farthest = Math.Max(farthest, MetresFrom(guard, post)); }
        Assert.False(_world.Alive[raider]);
        Assert.InRange(farthest, 8, 31);
        Assert.True(_world.Alive[friend]);
        Run(15);
        Assert.True(MetresFrom(guard, post) < 6, $"it stands {MetresFrom(guard, post)} m from its post");
    }

    [Theory]
    [InlineData(Stance.Guard, 31)]
    [InlineData(Stance.Aggressive, 61)]
    public void A_chase_ends_at_the_leash_of_the_stance(Stance stance, int leash)
    {
        int tank = Add(Mover.Tank, 0, Home - 24, 100, stance), post = _world.CellOf(tank);
        int raider = Add(Mover.Hover, 1, Home - 24 + 27, 60, Stance.HoldFire);
        int farthest = 0;
        for (int t = 0; t < 40 * Tide.TicksPerSecond; t++)
        {
            // The raider always slips away again, just out of range.
            if (t % 20 == 0 && Metres(tank, raider) < 62) _world.Give(new Command(1, OrderKind.Move, _world.CellOf(raider) + 6, -1, [raider]));
            _world.Step();
            farthest = Math.Max(farthest, MetresFrom(tank, post));
        }
        Assert.InRange(farthest, stance == Stance.Guard ? 2 : 32, leash);
    }

    [Fact]
    public void A_tank_does_not_chase_into_the_rising_sea()
    {
        for (int t = 0; t < Tide.RisingAt + 100; t++) _world.Step();
        // At the foot of the southern ramp, with a hurt skiff out on the flats that will soon be under water.
        int tank = Add(Mover.Tank, 0, 102 * Grid.Width + 50, 100, Stance.Aggressive);
        Add(Mover.Hover, 1, 130 * Grid.Width + 50, 40, Stance.HoldFire);
        Run(90);
        Assert.True(_world.Alive[tank]);
        Assert.Equal(0, _world.CaughtByKind[0]);
    }

    [Fact]
    public void A_move_order_wins_from_everything_the_unit_would_rather_do()
    {
        int tank = Add(Mover.Tank, 0, Home - 20, 15), goal = Home + 6;
        Add(Mover.Hover, 1, Home + 24, 100, Stance.HoldGround);
        _world.Give(new Command(0, OrderKind.Move, goal, -1, [tank]));
        int nearest = 1000;
        for (int t = 0; t < 14 * Tide.TicksPerSecond && _world.Alive[tank]; t++) { _world.Step(); nearest = Math.Min(nearest, MetresFrom(tank, goal)); }
        Assert.True(nearest < 5, $"it came within {nearest} m");
    }

    [Fact]
    public void Hold_ground_does_not_move_and_hold_fire_does_not_shoot()
    {
        int still = Add(Mover.Hover, 0, Home, 40, Stance.HoldGround), quiet = Add(Mover.Tank, 0, Home + 8 * Grid.Width, 100, Stance.HoldFire);
        int enemy = Add(Mover.Hover, 1, Home + 22, 100, Stance.HoldGround);
        int x = _world.X[still], y = _world.Y[still];
        Run(2, () => Assert.Equal(-1, _world.Aim[quiet]));
        Assert.Equal(enemy, _world.Aim[still]);
        Assert.Equal((x, y), (_world.X[still], _world.Y[still]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_tank_locks_down_for_a_target_just_out_of_reach_when_it_may(bool allowed)
    {
        int tank = Add(Mover.Tank, 0, Home - 10);
        int enemy = Add(Mover.Ship, 1, Home - 10 + 34); // no way to get there: the tank would have to come down to it
        _world.X[enemy] = _world.X[tank] + 70_000;
        _world.Stances[enemy] = Stance.HoldFire;
        _world.Give(new Command(0, OrderKind.SetAuto, allowed ? 1 : 0, -1, [tank]));
        bool locked = false;
        Run(20, () => { _world.X[enemy] = Math.Max(_world.X[enemy], _world.X[tank] + 68_000); locked |= _world.Locked[tank]; });
        Assert.Equal(allowed, locked);
        if (!allowed) return;
        Assert.True(_world.Health[enemy] < Today.Unit(Mover.Ship).Health * 100);
        // With nothing left to shoot at it packs up by itself.
        _world.Health[enemy] = 1;
        Run(12);
        Assert.False(_world.Locked[tank]);
    }

    [Fact]
    public void A_tank_never_locks_itself_down_when_the_flood_is_near()
    {
        const int flats = 102 * Grid.Width + 50;
        while (_world.Map.UntilClosed(Mover.Land, flats, _world.Tick) > 30 * Tide.TicksPerSecond) _world.Step();
        int tank = Add(Mover.Tank, 0, flats);
        Add(Mover.Hover, 1, 134 * Grid.Width + 50, 100, Stance.HoldGround);
        _world.Give(new Command(0, OrderKind.SetAuto, 1, -1, [tank]));
        Run(90, () => Assert.False(_world.Locked[tank] && !_world.Map.IsSafe(0, Mover.Tank, _world.CellOf(tank))));
        Assert.True(_world.Alive[tank]);
    }

    [Fact]
    public void A_skiff_under_fire_uses_its_boost_to_get_away_and_saves_it_when_it_is_safe()
    {
        int hurt = Add(Mover.Hover, 0, Home + 4, 60), calm = Add(Mover.Hover, 0, Home - 25 * Grid.Width);
        Add(Mover.Tank, 1, Home + 24, 100, Stance.HoldGround);
        _world.Give(new Command(0, OrderKind.Move, Home - 25, -1, [hurt]));
        _world.Give(new Command(0, OrderKind.Move, Home - 25 * Grid.Width - 20, -1, [calm]));
        Run(4);
        Assert.True(_world.AbilityReady[hurt] > 0);
        Assert.Equal(0, _world.AbilityReady[calm]);
    }

    [Fact]
    public void Losses_nearby_shake_a_unit_and_time_calms_it()
    {
        int watcher = Add(Mover.Tank, 0, Home), friend = Add(Mover.Tank, 0, Home + 6, 5);
        int before = _world.Nerve[watcher];
        int enemy = Add(Mover.Tank, 1, Home + 24, 100, Stance.HoldGround);
        while (_world.Alive[friend]) _world.Step();
        int after = _world.Nerve[watcher];
        Assert.True(after < before - 50);
        _world.Health[enemy] = 1;
        Run(30);
        Assert.True(_world.Nerve[watcher] >= before - 4);
    }

    /// <summary>A tank that locked itself down to shell a skiff 70 m away.</summary>
    private (int Tank, int Enemy) OwnLock(int cell, OrderKind order = OrderKind.None, int goal = -1)
    {
        int tank = Add(Mover.Tank, 0, cell), enemy = Add(Mover.Hover, 1, cell + 34, 100, Stance.HoldFire);
        _world.Give(new Command(0, OrderKind.SetAuto, 1, -1, [tank]));
        if (order != OrderKind.None) _world.Give(new Command(0, order, goal, -1, [tank]));
        for (int t = 0; t < 400 && !_world.Locked[tank]; t++) { _world.X[enemy] = _world.X[tank] + 70_000; _world.Health[enemy] = 42_000; _world.Step(); }
        Assert.True(_world.Locked[tank]);
        return (tank, enemy);
    }

    [Fact]
    public void A_tank_that_locked_itself_still_obeys_an_attack_order()
    {
        (int tank, int enemy) = OwnLock(Home - 20);
        _world.X[enemy] = _world.X[tank] + 88_000;
        _world.Give(new Command(0, OrderKind.Attack, -1, enemy, [tank]));
        Run(25);
        Assert.False(_world.Alive[enemy]);
    }

    [Fact]
    public void An_attack_move_goes_on_when_the_only_enemy_left_stays_out_of_reach()
    {
        (int tank, int enemy) = OwnLock(Home - 30, OrderKind.AttackMove, Home);
        Run(40, () => _world.X[enemy] = _world.X[tank] + 86_000);
        Assert.True(MetresFrom(tank, Home) < 8, $"{MetresFrom(tank, Home)} m from its goal");
    }

    [Fact]
    public void A_stronger_guard_and_a_nearly_dead_attacker_do_not_stare_at_each_other_for_ever()
    {
        Add(Mover.Tank, 0, Home + 22);
        Add(Mover.Tank, 0, Home + 22);
        int attacker = Add(Mover.Tank, 1, Home - 28, 12);
        _world.Give(new Command(1, OrderKind.AttackMove, Home + 22, -1, [attacker]));
        Run(90);
        Assert.False(_world.Alive[attacker]);
    }

    [Fact]
    public void A_guard_does_not_leave_its_post_for_a_raider_it_cannot_reach()
    {
        int tank = Add(Mover.Tank, 0, Home), raider = Add(Mover.Hover, 1, Home + 40, 100, Stance.HoldFire), away = 0;
        Run(40, () => { _world.X[raider] = Math.Max(_world.X[raider], _world.X[tank] + 88_000); if (MetresFrom(tank, Home) > 16) away++; });
        Assert.True(away < 5 * Tide.TicksPerSecond, $"away for {away / Tide.TicksPerSecond} s");
    }

    [Fact]
    public void Retreat_on_safe_ground_ends_at_once_and_waypoints_go_on()
    {
        int tank = Add(Mover.Tank, 0, Home);
        _world.Give(new Command(0, OrderKind.Retreat, -1, -1, [tank]));
        _world.Give(new Command(0, OrderKind.Move, Home + 14, -1, [tank], Queue: true));
        Run(15);
        Assert.Equal(OrderKind.None, _world.Order[tank]);
        Assert.True(MetresFrom(tank, Home + 14) < 6);
    }

    [Fact]
    public void An_order_that_must_wait_for_the_tide_is_carried_out_afterwards()
    {
        for (int t = 0; t < 2000; t++) _world.Step();
        int[] tanks = [.. Enumerable.Range(0, 4).Select(n => Add(Mover.Tank, 0, (94 + n * 3) * Grid.Width + 60))];
        int goal = 99 * Grid.Width + 150;
        _world.Give(new Command(0, OrderKind.Move, goal, -1, tanks));
        int arrived = 0;
        for (int t = 0; t < 7000 && arrived < 4; t++) { _world.Step(); arrived = tanks.Count(i => _world.Alive[i] && MetresFrom(i, goal) < 25); }
        Assert.True(arrived >= 3, $"{arrived} of 4 arrived");
    }

    [Fact]
    public void Hold_ground_holds_the_place_where_the_unit_stands_now()
    {
        int tank = Add(Mover.Tank, 0, Home), raider = Add(Mover.Hover, 1, Home + 33, 100, Stance.HoldGround);
        for (int t = 0; t < 300 && MetresFrom(tank, Home) < 6; t++) _world.Step();
        _world.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [tank]));
        Run(1);
        int cell = _world.CellOf(tank);
        _world.Health[raider] = 1;
        Run(15);
        Assert.True(MetresFrom(tank, cell) < 3);
    }

    [Fact]
    public void An_attack_order_makes_a_moving_unit_forget_where_it_was_going()
    {
        int tank = Add(Mover.Tank, 0, Home), enemy = Add(Mover.Hover, 1, Home + 24, 100, Stance.HoldFire);
        _world.Give(new Command(0, OrderKind.Move, Home - 35, -1, [tank]));
        Run(1);
        _world.Give(new Command(0, OrderKind.Attack, -1, enemy, [tank]));
        Run(1);
        int from = _world.X[tank];
        Run(6, () => { _world.X[enemy] = _world.X[tank] + 62_000; _world.Health[enemy] = 42_000; });
        Assert.True(_world.X[tank] > from + 10_000);
    }

    [Theory]
    [InlineData(82, 72)]
    [InlineData(95, 72)]
    [InlineData(95, 20)]
    [InlineData(30, 85)]
    public void Nobody_gets_stuck_at_the_side_of_a_ramp(int x, int y)
    {
        int goal = y * Grid.Width + x;
        int[] units = [Add(Mover.Hover, 0, Home), Add(Mover.Tank, 0, Home + 6)];
        _world.Give(new Command(0, OrderKind.Move, goal, -1, units));
        Run(75);
        Assert.All(units, i => Assert.True(MetresFrom(i, goal) < 20, $"{_world.Kind[i]} stands {MetresFrom(i, goal)} m from its goal"));
    }

    [Theory]
    [InlineData(OrderKind.Retreat)]
    [InlineData(OrderKind.Scatter)]
    public void Retreat_and_scatter_can_be_planned_after_a_move(OrderKind second)
    {
        int tank = Add(Mover.Tank, 0, Home), goal = Home + 12;
        _world.Give(new Command(0, OrderKind.Move, goal, -1, [tank]));
        _world.Give(new Command(0, second, -1, -1, [tank], Queue: true));
        Run(30);
        Assert.Equal(OrderKind.None, _world.Order[tank]);
        Assert.True(MetresFrom(tank, goal) < 20);
    }

    [Fact]
    public void An_attack_order_given_on_a_ramp_holds()
    {
        int tank = Add(Mover.Tank, 0, 70 * Grid.Width + 50), enemy = Add(Mover.Ship, 1, Sea, 100, Stance.HoldFire);
        _world.Give(new Command(0, OrderKind.Move, 104 * Grid.Width + 50, -1, [tank]));
        while (_world.Y[tank] < 92 * Map.CellSize) _world.Step();
        void Near() { _world.X[enemy] = _world.X[tank] + 30_000; _world.Y[enemy] = _world.Y[tank] + 25_000; _world.Health[enemy] = 150_000; }
        Near();
        _world.Give(new Command(0, OrderKind.Attack, -1, enemy, [tank]));
        Run(8, () => { Near(); Assert.Equal(OrderKind.Attack, _world.Order[tank]); });
    }

    [Fact]
    public void A_ship_that_is_aground_goes_when_the_water_returns()
    {
        for (int t = 0; t < (Tide.FallingAt + 3 * Tide.Cycle) / 4; t++) _world.Step();
        int ship = Add(Mover.Ship, 0, Today.Vent(0));
        _world.X[ship] = Grid.CentreX(Today.Vent(1));
        _world.Y[ship] = Grid.CentreY(Today.Vent(1));
        _world.Give(new Command(0, OrderKind.Move, Sea, -1, [ship]));
        Run((Tide.Cycle + Tide.FloodAt - _world.Tick) / Tide.TicksPerSecond + 65);
        Assert.True(MetresFrom(ship, Sea) < 20, $"{MetresFrom(ship, Sea)} m from the basin");
    }
}
