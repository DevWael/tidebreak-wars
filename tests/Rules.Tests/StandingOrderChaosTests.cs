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
}
