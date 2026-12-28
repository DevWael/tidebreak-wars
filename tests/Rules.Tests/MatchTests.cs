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

    [Fact]
    public void The_speed_test_of_the_game_knows_how_its_battle_ends()
    {
        var crowd = new Crowd(Crowd.ProofUnits, Crowd.ProofSeed);
        for (int t = 0; t < Tide.Cycle; t++) crowd.Step();
        ulong now = crowd.World.Fingerprint();
        Assert.True(now == Crowd.Expected, $"The rules give another match than before. If that was meant, set Crowd.Expected in src/Rules/Crowd.cs to 0x{now:X16}.");
    }

    private static ulong Play(ulong seed)
    {
        var crowd = new Crowd(100, seed, map: new Map());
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
        var replay = new Match(first.Setup, replay: true);
        int next = 0;
        for (int t = 0; t < 5000; t++)
        {
            while (next < first.Log.Count && first.Log[next].Tick == t) replay.Give(first.Log[next++].Command);
            replay.Step();
        }
        Assert.Equal(first.Fingerprint(), replay.Fingerprint());
    }

    internal static Match Bots(ulong seed) => new(Today.Duel(seed, BotLevel.Medium, BotLevel.Medium));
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
        int home = Today.Home(0, Mover.Tank);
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
        int middle = Today.Vent(1);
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
        int tank = world.Add(Mover.Tank, 0, Today.Vent(1));
        for (int t = 0; t < Tide.FallingAt; t++) world.Step();
        Assert.True(world.Alive[tank]);
        Assert.True(world.Map.IsSafe(0, Mover.Tank, world.CellOf(tank)));
    }

    [Fact]
    public void Orders_only_move_your_own_units()
    {
        World world = Empty();
        int enemy = world.Add(Mover.Tank, 1, Today.Home(1, Mover.Tank));
        world.Give(new Command(0, OrderKind.Move, Today.Vent(1), -1, [enemy, 99, -4]));
        for (int t = 0; t < 40; t++) world.Step();
        Assert.False(world.IsMoving(enemy));
    }
}
