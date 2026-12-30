using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Who has to wait for the sea waits out of the fire: World.Shelter.cs.</summary>
public class ShelterTests
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>A tank is ordered over the flats while the sea is there. A gun on the other side reaches the water's edge. How far from the gun the tank waits, whether it gets over, and the reach of the gun, in metres.</summary>
    private static (int Waits, bool Over, int Reach) Cross(bool shelters, bool known, bool gun = true)
    {
        var match = new Match(new MatchSetup(3, [.. Enumerable.Range(0, 2).Select(p => new PlayerSetup((byte)p, null))], Map: "Storm Coast", Mode: MatchMode.Bases, MapKnown: true));
        World world = match.World;
        Map map = world.Map;
        if (!shelters) world.Wits[0] &= ~(Wit.Shelters | Wit.LeavesFire);
        while (map.Clock.Phase(world.Tick) != TidePhase.Rising) match.Step();
        for (int t = 0; t < 20 * Second; t++) match.Step();
        int tank = world.Types.Find("halberd"), howitzer = world.Types.Find("thunderhead"), foe = map.Home(world.StartOf(1), Mover.Land), home = map.Home(world.StartOf(0), Mover.Land);
        int[] dry = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c) && map.Between(c, foe) > 150_000L * 150_000 && map.Between(c, home) > 150_000L * 150_000)];
        var forecast = new RouteForecast(world); // of nobody: it waits at the water
        long reach = world.RangeOf(1, howitzer);
        for (int n = 0; n < 2000; n++)
        {
            int start = dry[n * 7919 % dry.Length], goal = dry[n * 104729 % dry.Length];
            if (map.Between(start, goal) is < 250_000L * 250_000 or > 450_000L * 450_000 || !world.CanPlace(tank, start) || !world.CanPlace(tank, goal)) continue;
            RouteLeg leg = forecast.Plan(world.Team[0], world.Types[tank], start, world.Tick, [(OrderKind.Move, goal)])[0];
            if (!leg.Found || leg.WaitAt < 1 || leg.Wait < 120 * Second || leg.Points.Count(p => map.Between(p.Cell, leg.Points[leg.WaitAt - 1].Cell) > (reach + 30_000) * (reach + 30_000)) < 10) continue;
            int gate = leg.Points[leg.WaitAt - 1].Cell;
            if (map.Between(start, gate) < (reach + 30_000) * (reach + 30_000)) continue;
            // In reach of the water's edge and further from where they come from.
            int place = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.NeverCloses(Mover.Land, c) && map.Between(c, gate) < (reach - 8_000) * (reach - 8_000) && map.Between(c, gate) > 97_000L * 97_000 && map.Between(c, start) > map.Between(gate, start)).OrderBy(c => map.Between(c, goal)).FirstOrDefault(c => world.CanPlace(howitzer, c), -1);
            if (place < 0) continue;
            int one = world.Add(tank, 0, start), other = gun ? world.Add(howitzer, 1, place) : -1;
            if (gun) world.Stances[other] = Stance.HoldFire;
            if (known) { int eye = world.Add(world.Types.Find("gull"), 0, place); for (int t = 0; t < 5; t++) match.Step(); world.Remove(eye); }
            match.Give(new Command(0, OrderKind.Move, goal, -1, [world.IdOf(one)]));
            int opens = world.Tick + leg.Wait;
            for (int t = 0; t < leg.Wait * 2 / 3; t++) match.Step();
            int waits = Numbers.Sqrt(map.Between(world.CellOf(one), place)) / 1000;
            while (world.Tick < opens + 200 * Second) match.Step();
            return (waits, world.Alive[one] && map.Between(world.CellOf(one), goal) < 20_000L * 20_000, (int)reach / 1000);
        }
        throw new InvalidOperationException("no such place on this coast");
    }

    [Fact]
    public void It_waits_where_a_gun_that_is_known_does_not_reach_and_still_comes_over()
    {
        (int waits, bool over, int reach) = Cross(shelters: true, known: true);
        (int before, bool came, _) = Cross(shelters: false, known: true);
        Assert.True(came && before < reach, $"without it: {before} m from the gun, over: {came}. This place shows nothing");
        Assert.True(waits > reach, $"it waits {waits} m from a gun that reaches {reach} m");
        Assert.True(over);
    }

    /// <summary>Nobody has seen the gun, so nobody can know: the tank must not give it away by keeping its distance.</summary>
    [Fact]
    public void A_gun_that_nobody_has_seen_changes_nothing()
    {
        Assert.Equal(Cross(shelters: true, known: false, gun: false).Waits, Cross(shelters: true, known: false).Waits);
    }
}
