using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Patrol and Escort where nobody thought of: odd orders, and random ones in the middle of real matches.</summary>
public class StandingOrderChaosTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private static int Type(string id) => Catalogue.Standard.Find(id);
    private static World New() => new(1, 60, WorldSettings.Match, map: new Map());
    private static void Run(World world, int ticks) { for (int t = 0; t < ticks; t++) world.Step(); }
    private static void Patrol(World world, int cell, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Patrol, cell, -1, [.. units.Select(world.IdOf)], Queue: queue));
    private static void Escort(World world, int friend, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(friend), [.. units.Select(world.IdOf)], Queue: queue));

    /// <summary>Whether somebody escorts himself over others. Nobody who follows such a circle ever comes to an end.</summary>
    private static bool HasCircle(World world)
    {
        for (int i = 0; i < world.Count; i++)
        {
            int at = i;
            for (int n = 0; n <= world.Count && at >= 0; n++) at = world.WardOf(at);
            if (at >= 0) return true;
        }
        return false;
    }

    [Fact]
    public void Queued_escorts_make_no_circle()
    {
        World world = New();
        int[] all = [.. Enumerable.Range(0, 3).Select(n => world.Add(Type("halberd"), 0, Home + 6 * n))];
        Escort(world, all[0], false, all[1]);
        Escort(world, all[0], true, all[1]); // the same once more behind it
        Run(world, 2);
        Escort(world, all[1], false, all[0]);
        Run(world, 2);
        Assert.False(HasCircle(world));
        Assert.Equal((all[1], -1), (world.WardOf(all[0]), world.WardOf(all[1]))); // the newest order counts
        Escort(world, all[0], false, all[2]); // here the match stood still for ever
        Run(world, 20);
        Assert.Equal(all[0], world.WardOf(all[2]));
    }

    /// <summary>The last point of the round lies beside the first one, so it is left out. The orders behind the patrol must still have their turn.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void With_a_point_beside_the_start_it_still_goes_round_only_once(bool closed)
    {
        World world = New();
        int unit = world.Add(Type("skiff-lancer"), 0, Home), start = world.CellOf(unit), last = start + 10 - 15 * Grid.Width;
        int[] points = closed ? [start + 24, start + 20 - 20 * Grid.Width, start + 4] : [start + 4, start + 30];
        foreach (int cell in points) Patrol(world, cell, cell != points[0], unit);
        if (closed) world.Give(new Command(0, OrderKind.Patrol, start, -1, [world.IdOf(unit)], CellEnd: start, Queue: true));
        world.Give(new Command(0, OrderKind.Move, last, -1, [world.IdOf(unit)], Queue: true));
        Run(world, 5);
        Assert.True(world.IsOnPatrol(unit));
        Run(world, 1000);
        Assert.Equal(OrderKind.None, world.OrderOf(unit));
        Assert.True(Grid.Between(world.CellOf(unit), last) < 6000L * 6000);
    }

    [Theory]
    [InlineData("halberd", false)]
    [InlineData("halberd", true)]
    [InlineData("riflemen", false)]
    public void Who_is_locked_down_lets_go_and_sets_off(string type, bool queue)
    {
        World world = New();
        int unit = world.Add(Type(type), 0, Home), start = world.X[unit];
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)]));
        Run(world, 100);
        Assert.True(world.Locked[unit]);
        Patrol(world, Home + 40, queue, unit);
        Run(world, 200);
        Assert.False(world.Locked[unit]);
        Assert.True(world.X[unit] > start + 15_000);
    }

    [Fact]
    public void A_patrol_planned_behind_a_lock_waits_until_the_player_lets_go()
    {
        World world = New();
        int unit = world.Add(Type("halberd"), 0, Home), start = world.X[unit] + 12_000;
        world.Give(new Command(0, OrderKind.Move, Home + 12, -1, [world.IdOf(unit)], Queue: true));
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)], Queue: true));
        Patrol(world, Home + 40, true, unit);
        Run(world, 400);
        Assert.True(world.Locked[unit]);
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)]));
        Run(world, 200);
        Assert.True(world.IsOnPatrol(unit) && world.X[unit] > start + 15_000);
    }

    /// <summary>
    /// Units on patrols of their own meet each other head-on again and again. Two hovercraft could block each other until the
    /// end of the match. Here the sea stands still, so nobody has a reason to wait on the way.
    /// </summary>
    [Theory]
    [InlineData("Wadden Sea", "skiff-lancer")]
    [InlineData("White Sea", "skiff-lancer")]
    [InlineData("Nile Delta", "halberd")]
    public void Nobody_is_jammed_for_long_among_friends_on_patrol(string title, string type)
    {
        var map = new Map(title, 1, MatchMode.Bases, SeaSpeed.LowWater);
        var world = new World(1, 60, WorldSettings.WithBases, map: map);
        var random = new Random(1);
        Mover mover = Catalogue.Standard[Type(type)].Mover;
        int home = map.Home(0, mover);
        int[] units = [.. Enumerable.Range(0, 24).Select(_ => world.Add(Type(type), 0, home))], since = new int[24];
        var place = new (int X, int Y)[24];
        foreach (int unit in units)
            for (int n = 0, points = 1 + random.Next(3); n < points; n++) Patrol(world, Reachable(map, mover, home, random), n > 0, unit);
        for (int t = 0; t < 8000; t++)
        {
            world.Step();
            for (int n = 0; n < units.Length; n++)
            {
                int i = units[n];
                if (!world.IsMoving(i) || Math.Abs(world.X[i] - place[n].X) + Math.Abs(world.Y[i] - place[n].Y) > 2500) (place[n], since[n]) = ((world.X[i], world.Y[i]), t);
                Assert.True(t - since[n] < 60 * Tide.TicksPerSecond, $"unit {i} stands at {world.CellOf(i)} since tick {since[n]}");
            }
        }
    }

    private static int Reachable(Map map, Mover mover, int home, Random random)
    {
        while (true)
        {
            int x = Math.Clamp(home % map.Width + random.Next(-90, 91), 0, map.Wide - 1), y = Math.Clamp(home / map.Width + random.Next(-90, 91), 0, map.High - 1), cell = y * map.Width + x;
            if (map.CanPark(mover, cell) && map.EverOpen(mover, cell) && map.Region(mover, cell) == map.Region(mover, home)) return cell;
        }
    }

    /// <summary>He turns round, and those who escort him come towards him. They must not hold him up: he could stand there until they had another order.</summary>
    [Fact]
    public void Escorts_do_not_block_their_friend()
    {
        var map = new Map("Bay of the Mount", 1, MatchMode.Bases, SeaSpeed.LowWater);
        for (ulong seed = 1; seed < 4; seed++)
        {
            var world = new World(seed, 60, WorldSettings.WithBases, map: map);
            var random = new Random((int)seed);
            int home = map.Home(0, Mover.Land), friend = world.Add(Type("halberd"), 0, home), x = 0, y = 0, since = 0;
            Escort(world, friend, false, [.. Enumerable.Range(0, 10).Select(_ => world.Add(Type("halberd"), 0, home))]);
            for (int t = 0; t < 7000; t++)
            {
                if (t % 700 == 0) world.Give(new Command(0, OrderKind.Move, Reachable(map, Mover.Land, home, random), -1, [world.IdOf(friend)]));
                world.Step();
                if (!world.IsMoving(friend) || Math.Abs(world.X[friend] - x) + Math.Abs(world.Y[friend] - y) > 2500) (x, y, since) = (world.X[friend], world.Y[friend], t);
                Assert.True(t - since < 20 * Tide.TicksPerSecond, $"seed {seed}: he stands at {world.CellOf(friend)} since tick {since}");
            }
        }
    }
}
