using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class OrderTests
{
    private static readonly int Home = Map.Home(0, Mover.Tank);

    private static (World, int) OneTank()
    {
        var world = new World(1, 20, WorldSettings.Match);
        return (world, world.Add(Mover.Tank, 0, Home));
    }

    private static void Run(World world, int ticks) { for (int t = 0; t < ticks; t++) world.Step(); }

    [Fact]
    public void Reverse_moves_backwards_with_the_front_to_the_enemy()
    {
        (World world, int tank) = OneTank();
        int startY = world.Y[tank], faces = world.FaceY[tank];
        Assert.True(faces > 0);
        world.Give(new Command(0, OrderKind.Reverse, Home - 12 * Map.Width, -1, [tank]));
        Run(world, 100);
        Assert.True(world.Y[tank] < startY - 10_000);
        Assert.True(world.FaceY[tank] > 900);
    }

    [Fact]
    public void Waypoints_are_visited_in_order()
    {
        (World world, int tank) = OneTank();
        world.Give(new Command(0, OrderKind.Move, Home + 14, -1, [tank], Queue: true));
        world.Give(new Command(0, OrderKind.Move, Home - 14, -1, [tank], Queue: true));
        Run(world, 5);
        Assert.Single(world.Waypoints(tank));
        int farthest = 0;
        for (int t = 0; t < 500; t++) { world.Step(); farthest = Math.Max(farthest, world.X[tank]); }
        Assert.True(farthest > Map.CentreX(Home) + 24_000);
        Assert.True(world.X[tank] < Map.CentreX(Home) - 24_000);
    }

    [Fact]
    public void Hold_ground_stays_even_when_the_sea_comes()
    {
        var world = new World(1, 20, WorldSettings.Match);
        int tank = world.Add(Mover.Tank, 0, Match.VentCell[1]);
        world.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [tank]));
        Run(world, Tide.FallingAt);
        Assert.False(world.Alive[tank]);
    }

    [Fact]
    public void Force_attack_hurts_friends_too()
    {
        (World world, int tank) = OneTank();
        int friend = world.Add(Mover.Tank, 0, Home + 15);
        int full = world.Health[friend];
        world.Give(new Command(0, OrderKind.ForceFire, world.CellOf(friend), -1, [tank]));
        Run(world, 60);
        Assert.True(world.Health[friend] < full);
    }

    [Fact]
    public void Lock_down_stops_the_tank_and_extends_its_range_until_it_is_ordered_to_move()
    {
        (World world, int tank) = OneTank();
        int range = world.RangeOf(tank);
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [tank]));
        Run(world, 50);
        Assert.Equal(range * 7 / 5, world.RangeOf(tank));
        world.Give(new Command(0, OrderKind.Move, Home + 14, -1, [tank]));
        Run(world, 200);
        Assert.False(world.Locked[tank]);
        Assert.True(world.X[tank] > Map.CentreX(Home) + 20_000);
    }

    [Fact]
    public void A_formation_lines_up_between_two_places()
    {
        var world = new World(1, 20, WorldSettings.Match);
        int[] tanks = [.. Enumerable.Range(0, 4).Select(_ => world.Add(Mover.Tank, 0, Home))];
        world.Give(new Command(0, OrderKind.Move, Home - 20, -1, tanks, CellEnd: Home + 20));
        Run(world, 500);
        Assert.True(tanks.Max(i => world.X[i]) - tanks.Min(i => world.X[i]) > 60_000);
        Assert.True(tanks.Max(i => world.Y[i]) - tanks.Min(i => world.Y[i]) < 8000);
    }
}
