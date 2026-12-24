using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class CatalogueTests
{
    private static readonly string Units = Catalogue.BuiltIn("units.csv"), Damage = Catalogue.BuiltIn("damage.csv");
    // A cheap, quick tank with a weak gun, and a hauler without any weapon.
    private const string Scout = "scout-car,Scout Car,concord,land,light,none,halberd,400,300,10000,90,140,bullet,10,500,45,85,150,100,50,50,0,2100,-1300 1300,3400,0,0,0";
    private const string Hauler = "hauler,Hauler,concord,land,light,none,halberd,600,700,9000,70,40,bullet,0,0,0,0,0,0,0,0,0,2900,-2300 2300,5200,0,0,0";

    [Fact]
    public void Damage_follows_the_type_of_the_weapon_and_the_armour()
    {
        Catalogue types = Catalogue.Standard;
        int tank = types.Find("halberd"), skiff = types.Find("skiff-lancer"), ship = types.Find("lamplighter");
        Assert.Equal((125, 100, 100), (types.Against(tank, tank), types.Against(tank, skiff), types.Against(tank, ship)));
        Assert.Equal((100, 100, 100), (types.Against(ship, tank), types.Against(ship, skiff), types.Against(ship, ship)));
        Assert.Equal(120 * 125, types.Blow(tank, tank));
        Assert.Equal((325, 50), (types[tank].Speed, types[tank].Reload)); // 6.5 m/s and 2.5 s
    }

    [Fact]
    public void The_first_three_rows_stand_in_the_order_of_the_movers() // the screen still counts on it, see MoverData
        => Assert.Equal([Mover.Land, Mover.Hover, Mover.Ship], Catalogue.Standard.All.Take(3).Select(t => t.Mover));

    [Theory]
    [InlineData("scout-car,Scout Car,concord,land,light,none,halberd,400", "cells")]
    [InlineData("scout-car,Scout Car,concord,wheels,light,none,halberd,400,300,10000,90,140,bullet,10,500,45,85,150,100,50,50,0,2100,-1300 1300,3400,0,0,0", "mover")]
    [InlineData("scout-car,Scout Car,concord,land,light,none,halberd,400,300,6.5,90,140,bullet,10,500,45,85,150,100,50,50,0,2100,-1300 1300,3400,0,0,0", "speed_mm_s")]
    [InlineData("scout-car,Scout Car,concord,land,light,none,halberd,400,300,10000,90,140,bullet,10,530,45,85,150,100,50,50,0,2100,-1300 1300,3400,0,0,0", "reload_ms")]
    public void A_mistake_in_the_table_is_named(string row, string column) =>
        Assert.Contains(column, Assert.Throws<FormatException>(() => new Catalogue(Units + row, Damage)).Message);

    [Fact]
    public void One_more_row_is_one_more_unit_that_drives_and_fights()
    {
        var types = new Catalogue(Units + Scout, Damage);
        var world = new World(1, 10, WorldSettings.Match, types);
        int home = Map.Home(0, Mover.Land), scout = world.Add(types.Find("scout-car"), 0, home), enemy = world.Add(types.Find("skiff-lancer"), 1, home + 20);
        world.Stances[enemy] = Stance.HoldFire;
        world.Give(new Command(0, OrderKind.Attack, -1, enemy, [scout]));
        for (int t = 0; t < 60 * Tide.TicksPerSecond && world.Alive[enemy]; t++) world.Step();
        Assert.False(world.Alive[enemy]);
        world.Give(new Command(0, OrderKind.Move, home - 25, -1, [scout]));
        for (int t = 0; t < 15 * Tide.TicksPerSecond; t++) world.Step();
        Assert.True(world.X[scout] < Map.CentreX(home) - 40_000);
    }

    [Fact]
    public void A_unit_without_a_weapon_is_shot_at_and_never_shoots()
    {
        var types = new Catalogue(Units + Hauler, Damage);
        var world = new World(1, 10, WorldSettings.Match, types);
        int home = Map.Home(0, Mover.Land), hauler = world.Add(types.Find("hauler"), 0, home), enemy = world.Add(types.Find("halberd"), 1, home + 20);
        world.Give(new Command(0, OrderKind.Attack, -1, enemy, [hauler]));
        world.Give(new Command(0, OrderKind.ForceFire, home + 20, -1, [hauler], Queue: true));
        for (int t = 0; t < 60 * Tide.TicksPerSecond && world.Alive[hauler]; t++) { world.Step(); Assert.Equal(-1, world.Aim[hauler]); }
        Assert.False(world.Alive[hauler]);
        Assert.Equal(types[types.Find("halberd")].Health * 100, world.Health[enemy]);
    }
}
