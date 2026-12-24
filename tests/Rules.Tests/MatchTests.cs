using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class CrowdTests
{
    [Fact]
    public void Same_seed_gives_the_same_crowd()
    {
        Assert.Equal(Play(1961), Play(1961));
        Assert.NotEqual(Play(1961), Play(1962));
    }

    private static ulong Play(ulong seed)
    {
        var crowd = new Crowd(100, seed);
        for (int t = 0; t < 2000; t++) crowd.Step();
        return crowd.World.Fingerprint();
    }
}

public class ReplayTests
{
    [Fact]
    public void A_match_can_be_played_again_from_its_seed_and_orders()
    {
        Match first = Bots(5);
        for (int t = 0; t < 5000; t++) first.Step();

        // The replay has no bots. It only gets the orders the bots gave.
        var replay = new Match(5);
        int next = 0;
        for (int t = 0; t < 5000; t++)
        {
            while (next < first.Log.Count && first.Log[next].Tick == t) replay.Give(first.Log[next++].Command);
            replay.Step();
        }
        Assert.Equal(first.World.Fingerprint(), replay.World.Fingerprint());
        Assert.Equal(first.Points, replay.Points);
    }

    internal static Match Bots(ulong seed)
    {
        var match = new Match(seed);
        match.AddBot(0, BotLevel.Medium);
        match.AddBot(1, BotLevel.Medium);
        return match;
    }
}

public class WholeMatchTests
{
    [Fact]
    public void A_match_ends_and_the_tide_matters()
    {
        Match match = ReplayTests.Bots(11);
        while (match.Winner < 0 && match.World.Tick < 20 * 60 * Tide.TicksPerSecond) match.Step();
        World world = match.World;
        Assert.InRange(match.Winner, 0, 1);
        Assert.True(world.Tick > Tide.Cycle, "a match should last longer than one tide");
        Assert.True(match.VentsTaken.Sum() > 2, "vents should change hands");
        Assert.True(world.CaughtByKind[0] * 100 < world.UnitTicks, "tanks led by a sensible commander rarely get caught");
    }
}

public class CombatTests
{
    private static World Empty() => new(1, 20, WorldSettings.Match);

    [Fact]
    public void Tanks_shoot_enemies_in_range_and_win_two_against_one()
    {
        World world = Empty();
        int home = Map.Home(0, Mover.Tank);
        world.Add(Mover.Tank, 0, home);
        world.Add(Mover.Tank, 0, home + 4);
        int enemy = world.Add(Mover.Tank, 1, home + 15);
        for (int t = 0; t < 60 * Tide.TicksPerSecond && world.Alive[enemy]; t++) world.Step();
        Assert.False(world.Alive[enemy]);
        Assert.Equal(1, world.LostInBattle[1]);
        Assert.Equal(0, world.LostInBattle[0]);
    }

    [Fact]
    public void A_tank_that_is_held_on_the_flats_drowns()
    {
        World world = Empty();
        int middle = Match.VentCell[1];
        int tank = world.Add(Mover.Tank, 0, middle);
        // Keep ordering it back to the middle, as a careless player might.
        for (int t = 0; t < Tide.FallingAt && world.Alive[tank]; t++)
        {
            world.Give(new Command(0, OrderKind.None, -1, -1, [tank]));
            world.Step();
        }
        Assert.False(world.Alive[tank]);
        Assert.Equal(1, world.LostToWater[0]);
    }

    [Fact]
    public void An_idle_tank_leaves_the_flats_by_itself()
    {
        World world = Empty();
        int tank = world.Add(Mover.Tank, 0, Match.VentCell[1]);
        for (int t = 0; t < Tide.FallingAt; t++) world.Step();
        Assert.True(world.Alive[tank]);
        Assert.True(world.Map.IsSafe(0, Mover.Tank, world.CellOf(tank)));
    }

    [Fact]
    public void Orders_only_move_your_own_units()
    {
        World world = Empty();
        int enemy = world.Add(Mover.Tank, 1, Map.Home(1, Mover.Tank));
        world.Give(new Command(0, OrderKind.Move, Match.VentCell[1], -1, [enemy, 99, -4]));
        for (int t = 0; t < 40; t++) world.Step();
        Assert.False(world.IsMoving(enemy));
    }
}
