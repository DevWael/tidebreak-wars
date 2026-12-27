using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The ships of the big arsenal, what they alone can do, and how the computers use the sea.</summary>
public class ShipTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Harbour = Today.Home(0, Mover.Ship);

    /// <summary>Boats that lie in the harbour, each so many metres beside its middle. They stay there.</summary>
    private static World Sea(int seconds, params (string Id, byte Player, int X, bool Shoots)[] boats)
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        foreach ((string id, byte player, _, bool shoots) in boats)
        {
            int i = world.Add(Types.Find(id), player, Harbour);
            world.Stances[i] = shoots ? Stance.HoldGround : Stance.HoldFire;
            world.Auto[i] = shoots;
        }
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++)
        {
            for (int i = 0; i < boats.Length; i++) (world.X[i], world.Y[i]) = (world.Map.CentreX(Harbour) + boats[i].X * 1000, world.Map.CentreY(Harbour));
            world.Step();
        }
        return world;
    }

    private static int Lost(World world, int unit) => world.TypeOf(unit).Health * 100 - world.Health[unit];

    [Fact]
    public void Each_union_has_a_small_ship_from_its_first_yard_on_and_every_hull_fits_the_lanes()
    {
        UnitType[] ships = [.. Types.All.Where(t => t.Role == Role.Vessel)];
        foreach (Union union in Enum.GetValues<Union>())
        {
            UnitType[] own = [.. ships.Where(t => t.Army == union.ToString().ToLowerInvariant())];
            Assert.Contains(own, t => t.Needs.Length == 0 && t.Cost <= 600);
            Assert.True(own.Length >= 2, $"{union}: {own.Length}");
        }
        Assert.All(ships, t => Assert.True(t.Radius <= 4500 && t.Tab == Tab.Ships && t.Mover == Mover.Ship, t.Id));
    }

    [Fact]
    public void Charges_do_twice_as_much_to_what_dives()
    {
        int boat = Types.Find("coxswain");
        Weapon charges = Types.GunFor(boat, Types.Find("pike"))!;
        Assert.Equal((200, "depth-charges"), (charges.Hunts, charges.Id));
        int usual = Types.Harm(charges, Types.Find("lamplighter"));
        Assert.Equal(2 * usual, Types.Harm(charges, Types.Find("pike")));
    }

    [Fact]
    public void A_coxswain_hears_a_pike_and_sinks_it()
    {
        World world = Sea(40, ("pike", 1, 0, false), ("coxswain", 0, 30, true));
        Assert.False(world.Alive[0]);
    }

    [Fact]
    public void A_bristler_shoots_down_most_missiles_that_fly_at_the_ship_beside_it()
    {
        int alone = Lost(Sea(25, ("lamplighter", 0, 0, false), ("splinter", 1, 55, true)), 0);
        int guarded = Lost(Sea(25, ("lamplighter", 0, 0, false), ("splinter", 1, 55, true), ("bristler", 0, -14, false)), 0);
        Assert.True(alone > 0 && guarded * 2 < alone, $"{guarded} beside it, {alone} without");
    }

    [Fact]
    public void A_star_shell_shows_a_building_out_of_sight_and_those_under_it_see_the_light()
    {
        var world = new World(1, 60, WorldSettings.WithBases) { KeepEvents = true };
        int ship = world.Add(Types.Find("groundswell"), 1, Harbour), hall = world.Add(Types.Find("drill-hall"), 0, Harbour);
        (world.Auto[ship], world.Stances[ship]) = (false, Stance.HoldFire);
        Place(60);
        world.OpenEyes(mapKnown: true, light: false);
        Run(20);
        Assert.True(world.Views[1].CanSee(hall));
        Place(99);
        Run(40);
        Assert.True(world.Views[1].Remembers(hall), "it is out of sight, but known");
        world.Give(new Command(1, OrderKind.Ability, -1, -1, [world.IdOf(ship)]));
        bool told = false;
        for (int t = 0; t < 20; t++)
        {
            world.Events.Clear();
            Run(1);
            told |= world.Events.Any(e => e.Kind == EventKind.FlareUp && world.Views[0].Notices(e));
        }
        Assert.True(told, "whoever stands under the light sees it");
        Assert.True(world.Views[1].CanSee(hall));
        Run(16 * Tide.TicksPerSecond);
        Assert.False(world.Views[1].CanSee(hall));

        void Place(int metres) => (world.X[ship], world.Y[ship]) = (world.Map.CentreX(Harbour) + metres * 1000, world.Map.CentreY(Harbour));
        void Run(int ticks) { for (int t = 0; t < ticks; t++) { int x = world.X[ship], y = world.Y[ship]; world.Step(); (world.X[ship], world.Y[ship]) = (x, y); } }
    }

    [Theory]
    [InlineData("Salt Coast", true)]
    [InlineData("Wadden Sea", false)]
    public void Long_guns_reach_the_enemy_at_every_tide_only_where_deep_channels_lead_there(string map, bool always)
    {
        var match = new Match(MatchSetup.Teams(1, map, "1v1"));
        Match.Shore shore = match.ShoreOf(0, 1);
        Assert.Equal(always, shore.Always <= 105_000);
        Assert.True(shore.AtFlood <= shore.Always);
    }

    [Theory]
    [InlineData(Stance.Guard, true)]
    [InlineData(Stance.HoldFire, false)]
    public void The_light_goes_by_itself_over_the_building_it_was_sent_to_and_never_on_hold_fire(Stance stance, bool lit)
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        int ship = world.Add(Types.Find("groundswell"), 1, Harbour), near = world.Add(Types.Find("drill-hall"), 0, Harbour), far = world.Add(Types.Find("heat-plant"), 0, Harbour + 14 * world.Map.Width);
        (world.Auto[ship], world.Stances[ship]) = (false, Stance.HoldFire);
        Place(50);
        world.OpenEyes(mapKnown: true, light: false);
        Run(20);
        Place(96);
        Run(40);
        Assert.True(world.Views[1].Remembers(near) && world.Views[1].Remembers(far));
        (world.Auto[ship], world.Stances[ship]) = (true, stance);
        world.Give(new Command(1, OrderKind.Attack, -1, world.IdOf(far), [world.IdOf(ship)]));
        bool seen = false;
        for (int t = 0; t < 100 && !seen; t++) { Run(1); seen = world.Views[1].CanSee(far); }
        Assert.Equal(lit, seen);

        void Place(int metres) => (world.X[ship], world.Y[ship]) = (world.Map.CentreX(Harbour) + metres * 1000, world.Map.CentreY(Harbour));
        void Run(int ticks) { for (int t = 0; t < ticks; t++) { int x = world.X[ship], y = world.Y[ship]; world.Step(); (world.X[ship], world.Y[ship]) = (x, y); } }
    }

    [Fact]
    public void Computers_send_ships_to_each_other_where_the_sea_leads_there()
    {
        var match = new Match(MatchSetup.Teams(1, "Salt Coast", "1v1"));
        World world = match.World;
        bool sails = false;
        while (match.Winner < 0 && world.Tick < 30 * 60 * Tide.TicksPerSecond && !sails)
        {
            match.Step();
            if (world.Tick % 100 != 0) continue;
            for (int i = 0; i < world.Count && !sails; i++)
                sails = world.Alive[i] && world.Kind[i] == Mover.Ship && world.TypeOf(i).Dives == 0 && world.Map.Between(world.CellOf(i), world.Map.Harbour(world.StartOf(1 - world.Player[i]))) < world.Map.Between(world.CellOf(i), world.Map.Harbour(world.StartOf(world.Player[i])));
        }
        Assert.True(sails, "no ship came nearer to the harbour of the other than to its own");
    }

    // ---- The ships of the countries ----

    private static World Empty() => new(1, 60, WorldSettings.WithBases) { KeepEvents = true };

    private static int Put(World world, string id, byte player, int cell, Stance stance = Stance.HoldGround)
    {
        int i = world.Add(Types.Find(id), player, cell);
        Assert.True(i >= 0, id);
        (world.Stances[i], world.Auto[i]) = (stance, false);
        return i;
    }

    private static void Pass(World world, int seconds) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) world.Step(); }

    [Fact]
    public void Each_country_has_a_ship_of_its_own_and_nobody_else_has_it()
    {
        string[] countries = [.. Types.All.Where(t => t.Role == Role.Warrior).Select(t => t.Army).Distinct().Except(["nato", "soviet"])];
        Assert.Equal(10, countries.Length);
        Assert.All(countries, c => Assert.Single(Types.All, t => t.Role == Role.Vessel && t.Army == c));
    }

    [Fact]
    public void Torpedoes_pass_below_a_ship_on_wings_and_hit_it_when_it_lies_still()
    {
        Assert.Equal(0, Hurt(moves: true));
        Assert.True(Hurt(moves: false) > 0);

        static int Hurt(bool moves)
        {
            World world = Empty();
            int fast = Put(world, "ricochet", 0, Harbour, Stance.HoldFire);
            world.OpenEyes(mapKnown: true, light: false);
            Pass(world, 2);
            if (moves) world.Give(new Command(0, OrderKind.Move, Harbour + 60, -1, [world.IdOf(fast)]));
            Pass(world, 2);
            int hunter = Put(world, "pike", 1, Harbour + 12);
            for (int t = 0; t < 60 && world.IsMoving(fast) == moves; t++) world.Step();
            _ = hunter;
            return Lost(world, fast);
        }
    }

    [Fact]
    public void A_ship_that_breaks_sails_on_in_three_parts()
    {
        World world = Empty();
        int ship = Put(world, "ninelink", 0, Harbour);
        Pass(world, 1);
        world.Harm(ship, long.MaxValue / 4);
        Pass(world, 1);
        Assert.False(world.Alive[ship] && world.TypeOf(ship).Id == "ninelink");
        int[] parts = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i).Id == "ninelink-part")];
        Assert.Equal(3, parts.Length);
        Assert.All(parts, i => Assert.Equal(0, world.Player[i]));
        Assert.Equal(1, world.LostInBattle[0]);
        int second = Put(world, "ninelink", 0, Harbour);
        world.Remove(second, EventKind.Destroyed);
        Pass(world, 1);
        Assert.Equal(3, Enumerable.Range(0, world.Count).Count(i => world.Alive[i])); // what leaves the match does not come back in parts
    }

    [Fact]
    public void In_survival_the_parts_of_a_ship_belong_to_the_wave()
    {
        var match = new Match(MatchSetup.Survive(3, "Storm Coast", BotLevel.Medium, BotLevel.Medium));
        World world = match.World;
        while (!match.Survival!.Fights && match.Winner < 0) match.Step();
        int raider = match.Players.Length - 1;
        int ship = world.Add(Types.Find("ninelink"), (byte)raider, world.Map.Home(0, Mover.Ship));
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == raider && i != ship) world.Remove(i);
        world.Harm(ship, long.MaxValue / 4);
        for (int t = 0; t < 60; t++) match.Step();
        int[] parts = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i).Id == "ninelink-part")];
        Assert.Equal(3, parts.Length);
        Assert.True(match.Survival.Left >= 3);
    }

    [Fact]
    public void A_mother_keeps_four_boats_beside_her_and_makes_a_new_one_for_each_that_is_lost()
    {
        World world = Empty();
        int ship = Put(world, "lenj", 0, Harbour);
        Pass(world, 70);
        int[] boats = Boats();
        Assert.Equal(4, boats.Length);
        Assert.All(boats, i => Assert.Equal(ship, world.WardOf(i)));
        world.Remove(boats[0], EventKind.Destroyed);
        Pass(world, 2);
        Assert.Equal(3, Boats().Length);
        Pass(world, 16);
        Assert.Equal(4, Boats().Length);

        int[] Boats() => [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.MotherOf(i) == ship)];
    }

    [Fact]
    public void Ice_grows_on_ships_near_it_until_they_stand_fast_and_they_can_still_shoot()
    {
        World world = Empty();
        int ice = Put(world, "black-ice", 0, Harbour, Stance.HoldFire), foe = Put(world, "lamplighter", 1, Harbour + 10);
        bool fast = false;
        int began = -1;
        for (int t = 0; t < 20 * Tide.TicksPerSecond && !fast; t++) { world.Step(); fast = world.DragOf(foe) >= 100; began = t; }
        Assert.True(fast);
        Assert.InRange(began, 3 * Tide.TicksPerSecond, 14 * Tide.TicksPerSecond);
        Assert.True(Lost(world, ice) > 0);
        Assert.Equal(0, world.DragOf(ice));
    }

    [Theory]
    [InlineData("lamplighter")]
    [InlineData("coxswain")]
    [InlineData("groundswell")]
    public void A_snare_holds_the_next_enemy_ship_and_goes_away_by_itself(string id)
    {
        World world = Empty();
        int ship = Put(world, "night-net", 0, Harbour, Stance.HoldFire);
        Pass(world, 1);
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(ship)]));
        Pass(world, 1);
        int snare = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.TypeOf(i).IsSnare);
        int foe = Put(world, id, 1, world.CellOf(snare) + 1, Stance.HoldFire);
        int most = 0;
        for (int t = 0; t < 80; t++) { world.Step(); most = Math.Max(most, world.DragOf(foe)); }
        Assert.True(most == 100, $"{Numbers.Sqrt(world.DistanceBetween(foe, snare))} mm away, aim {world.Aim[snare]}");
        Assert.True(world.Alive[ship]);
        Pass(world, 165);
        Assert.DoesNotContain(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.TypeOf(i).IsSnare);
    }

    [Fact]
    public void A_keep_that_sits_on_the_flats_takes_less_and_stays_there()
    {
        World world = Empty();
        Map map = world.Map;
        int low = Enumerable.Range(0, map.Width * map.Height).First(c => map.CanPark(Mover.Ship, c) && !map.NeverCloses(Mover.Ship, c) && map.EverOpen(Mover.Ship, c));
        int keep = Put(world, "saltkeep", 0, low), usual = Put(world, "bristler", 0, Harbour);
        int x = world.X[keep];
        for (int t = 0; t < 12000 && !world.IsSettled(keep); t++) world.Step();
        Assert.True(world.IsSettled(keep));
        Assert.True(Math.Abs(world.X[keep] - x) < 8000, "it does not run from the sea that leaves");
        Assert.False(world.IsSettled(usual));
        int tank = Put(world, "halberd", 1, map.Home(1, Mover.Land));
        (world.X[tank], world.Y[tank]) = (world.X[keep] + 24_000, world.Y[keep]);
        world.OpenEyes(mapKnown: true, light: false);
        int blow = 0;
        for (int t = 0; t < 200 && blow == 0; t++) { int had = world.Health[keep]; world.Step(); blow = had - world.Health[keep]; (world.X[tank], world.Y[tank]) = (world.X[keep] + 24_000, world.Y[keep]); }
        Assert.Equal(Types.Harm(Types.GunFor(Types.Find("halberd"), Types.Find("saltkeep"))!, Types.Find("saltkeep")) / 2, blow);
    }

    [Fact]
    public void A_ship_with_a_power_plant_feeds_the_base_only_while_it_lies_beside_it()
    {
        World world = Empty();
        int hall = Put(world, "drill-hall", 0, Harbour), ship = Put(world, "hearthlight", 0, Harbour + 14);
        world.Step();
        Assert.True(world.IsPluggedIn(ship));
        world.Give(new Command(0, OrderKind.Move, Harbour + 80, -1, [world.IdOf(ship)]));
        Pass(world, 3);
        Assert.False(world.IsPluggedIn(ship), "it sails");
        ship = Put(world, "hearthlight", 0, Harbour - 14);
        Pass(world, 1);
        Assert.True(world.IsPluggedIn(ship));
        world.Remove(hall, EventKind.Destroyed);
        Pass(world, 1);
        Assert.False(world.IsPluggedIn(ship), "there is no base");
    }
}
