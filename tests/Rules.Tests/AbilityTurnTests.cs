using Xunit;
using TidebreakWars.Rules;

namespace TidebreakWars.Tests;

/// <summary>One key for a group: everybody boosts, but where the work of one is enough the others wait for the next key. docs/abilities.md.</summary>
public class AbilityTurnTests
{
    private static World New(int capacity = 80) => new(3, capacity, WorldSettings.WithBases, map: new Map("Storm Coast"));

    private static (int X, int Y) Dry(World world)
    {
        int cell = world.Map.Home(0, Mover.Land);
        return (cell % world.Map.Width, cell / world.Map.Width);
    }

    private static int Put(World world, string unit, int x, int y, byte player = 0)
    {
        int i = world.Add(world.Types.Find(unit), player, y * world.Map.Width + x, quietly: true);
        Assert.True(i >= 0);
        world.Auto[i] = false;
        return i;
    }

    private static int Used(World world, int[] units)
    {
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [.. units.Select(world.IdOf)]));
        world.Step();
        return units.Count(i => world.AbilityReady[i] > world.Tick);
    }

    [Fact]
    public void Ten_crews_do_not_weld_at_one_scratch()
    {
        World world = New();
        (int x, int y) = Dry(world);
        int tank = Put(world, "halberd", x, y);
        int[] crews = [.. Enumerable.Range(0, 10).Select(n => Put(world, "engineers", x - 4 + n % 5 * 2, y + 3 + n / 5 * 2))];
        world.Health[tank] -= 20_000;
        Assert.Equal(1, Used(world, crews));
    }

    [Fact]
    public void Much_work_needs_more_of_them_and_the_next_key_the_rest()
    {
        World world = New();
        (int x, int y) = Dry(world);
        int dock = Put(world, "halberd", x, y);
        int[] crews = [.. Enumerable.Range(0, 4).Select(n => Put(world, "sand-conjurer", x - 4 + n * 2, y + 3))];
        Assert.Equal(1, Used(world, crews));          // one storm hides them all
        for (int n = 0; n < 19 * Tide.TicksPerSecond; n++) world.Step();
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [.. crews.Select(world.IdOf)]));
        world.Step();
        Assert.Equal(2, crews.Count(i => world.AbilityReady[i] > world.Tick)); // the first is not ready yet: the second takes over
        Assert.True(world.Alive[dock]);
    }

    [Fact]
    public void A_boost_is_for_everybody()
    {
        World world = New();
        (int x, int y) = Dry(world);
        int[] boats = [.. Enumerable.Range(0, 8).Select(n => Put(world, "mule", x - 8 + n % 4 * 5, y + n / 4 * 5))];
        Assert.Equal(8, Used(world, boats));
    }

    [Fact]
    public void The_wall_of_fire_burns_enemies_and_lets_friends_through()
    {
        World world = New();
        (int x, int y) = Dry(world);
        int furnace = Put(world, "furnace", x, y), friend = Put(world, "bulwark", x + 18, y), foe = Put(world, "static", x + 18, y + 3, 1);
        world.OpenEyes(mapKnown: true, light: true);
        world.Stances[furnace] = world.Stances[friend] = world.Stances[foe] = Stance.HoldFire;
        int mine = world.Health[friend], his = world.Health[foe];
        (world.FaceX[furnace], world.FaceY[furnace]) = (1000, 0);
        Assert.Equal(1, Used(world, [furnace]));
        int most = 0;
        for (int n = 0; n < 17 * Tide.TicksPerSecond; n++) { world.Stances[foe] = Stance.HoldGround; world.Step(); most = Math.Max(most, world.Embers.Count); }
        Assert.InRange(most, 7, 10);
        Assert.Empty(world.Embers);
        Assert.Equal(mine, world.Health[friend]);
        Assert.True(!world.Alive[foe] || world.Health[foe] < his * 9 / 10);
    }
}
