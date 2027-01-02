using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A gold truck that comes home under fire drives into the refinery, and the gate shuts: Match.Gates.cs.</summary>
public class GateTests
{
    private const int Second = Tide.TicksPerSecond;

    private static (Match Match, int Truck, int Refinery, int Raider) Raided(BotLevel? owner)
    {
        var match = new Match(new MatchSetup(2, [.. Enumerable.Range(0, 4).Select(p => new PlayerSetup((byte)p, p == 0 ? owner : null))], Map: "Storm Coast", Mode: MatchMode.Bases) with { MapKnown = true });
        World world = match.World;
        Map map = world.Map;
        int home = map.Home(world.StartOf(0), Mover.Land), gold = match.Gold.OrderBy(g => map.Between(g.Cell, home)).First().Cell, mill = match.Own(0, Role.GoldRefinery);
        int refinery = world.Add(mill, 0, Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, gold) is >= 45_000L * 45_000 and < 150_000L * 150_000 && map.Between(c, gold) > 0).OrderBy(c => map.Between(c, gold)).ThenBy(c => c).First(c => match.CheckPlace(0, mill, c, false) == Site.Fine));
        int truck = world.Add(match.Own(0, Role.GoldTruck), 0, world.CellOf(refinery) + map.South(world.StartOf(0)) * 14 * map.Width);
        for (int t = 0; t < 90 * Second && match.TruckOf(truck)?.Job != TruckJob.Digging; t++) match.Step();
        Assert.Equal(TruckJob.Digging, match.TruckOf(truck)!.Value.Job);
        int raider = world.Add(Enumerable.Range(0, world.Types.Count).First(t => world.Types[t].Id == "skiff-lancer"), 1, Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.Between(c, world.CellOf(truck)) > 30_000L * 30_000).OrderBy(c => map.Between(c, world.CellOf(truck))).ThenBy(c => c).First());
        world.Give(new Command(1, OrderKind.Attack, world.CellOf(truck), world.IdOf(truck), [world.IdOf(raider)]));
        return (match, truck, refinery, raider);
    }

    [Fact]
    public void One_raider_does_not_get_the_truck_of_a_person_before_it_has_broken_the_refinery()
    {
        (Match match, int truck, int refinery, int raider) = Raided(null);
        World world = match.World;
        int whole = world.Health[refinery], inside = 0;
        for (int t = 0; t < 45 * Second; t++) { match.Step(); if (world.HousedIn(truck) == refinery) inside++; }
        Assert.True(world.Alive[truck] && world.Alive[raider] && world.Alive[refinery]);
        Assert.True(inside > 5 * Second, $"inside for {inside / Second} s");
        Assert.True(world.Health[refinery] < whole, "the raider hits the walls");
        Assert.True(world.Health[truck] > world.TypeOf(truck).Health * 100 / 2, "it reached the gate in time");
        for (int t = 0; t < 10 * Second && world.HousedIn(truck) < 0; t++) { if (t % Second == 0) world.Give(new Command(1, OrderKind.Attack, world.CellOf(truck), world.IdOf(truck), [world.IdOf(raider)])); match.Step(); }
        int health = world.Health[truck];
        world.Harm(truck, 50_000);
        Assert.Equal(health, world.Health[truck]);
        // The raider is gone: the gate opens and the truck goes back to the gold.
        world.Remove(raider);
        for (int t = 0; t < 60 * Second && match.TruckOf(truck)!.Value.Job != TruckJob.Digging; t++) match.Step();
        Assert.Equal((-1, TruckJob.Digging), (world.HousedIn(truck), match.TruckOf(truck)!.Value.Job));
    }

    [Fact]
    public void When_the_refinery_falls_the_truck_stands_in_the_open()
    {
        (Match match, int truck, int refinery, _) = Raided(null);
        World world = match.World;
        for (int t = 0; t < 40 * Second && world.HousedIn(truck) < 0; t++) match.Step();
        Assert.Equal(refinery, world.HousedIn(truck));
        world.Harm(refinery, 100_000_000);
        for (int t = 0; t < 5; t++) match.Step();
        Assert.Equal(-1, world.HousedIn(truck));
    }

    /// <summary>What the refinery loses in some seconds to one tank that shoots at it, or at the truck behind its gate.</summary>
    private static int LostBy(string type, bool atTruck)
    {
        (Match match, int truck, int refinery, int raider) = Raided(null);
        World world = match.World;
        for (int t = 0; t < 40 * Second && world.HousedIn(truck) < 0; t++) match.Step();
        Assert.Equal(refinery, world.HousedIn(truck));
        int gun = world.Add(Enumerable.Range(0, world.Types.Count).First(t => world.Types[t].Id == type), 1, world.CellOf(raider));
        world.Remove(raider);
        int whole = world.Health[refinery], at = atTruck ? truck : refinery;
        for (int t = 0; t < 12 * Second; t++)
        {
            if (t % Second == 0) world.Give(new Command(1, OrderKind.Attack, world.CellOf(at), world.IdOf(at), [world.IdOf(gun)]));
            match.Step();
            Assert.Equal(refinery, world.HousedIn(truck));
        }
        return whole - world.Health[refinery];
    }

    [Theory]
    [InlineData("skiff-lancer")]
    [InlineData("gun-truck")]
    public void The_truck_behind_the_gate_makes_no_gun_stronger_against_the_walls(string type)
    {
        int walls = LostBy(type, atTruck: false), truck = LostBy(type, atTruck: true);
        Assert.True(walls > 0 && truck > 0, $"walls {walls}, truck {truck}");
        Assert.InRange(truck, walls * 6 / 10, walls * 13 / 10);
    }

    [Fact]
    public void A_click_on_gold_opens_the_gate()
    {
        (Match match, int truck, int refinery, _) = Raided(null);
        World world = match.World;
        for (int t = 0; t < 40 * Second && world.HousedIn(truck) < 0; t++) match.Step();
        Assert.Equal(refinery, world.HousedIn(truck));
        int cell = match.Gold.Where(g => g.Left > 0).OrderByDescending(g => world.Map.Between(g.Cell, world.CellOf(refinery))).First().Cell;
        match.Give(new Command(0, OrderKind.Harvest, cell, -1, [world.IdOf(truck)]));
        bool left = false;
        for (int t = 0; t < 2 * Second; t++) { match.Step(); left |= world.HousedIn(truck) < 0; }
        Assert.True(left);
    }

    [Fact]
    public void For_the_truck_of_a_computer_no_gate_shuts_and_its_matches_stay_as_they_were()
    {
        (Match match, int truck, _, _) = Raided(BotLevel.Hard);
        for (int t = 0; t < 45 * Second && match.World.Alive[truck]; t++) { match.Step(); Assert.Equal(-1, match.World.HousedIn(truck)); }
    }
}
