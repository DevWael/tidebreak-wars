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
}
