using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The ten countries, and that each bonus does what the start screen says.</summary>
public class CountryTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Tank = Types.Find("halberd"), Skiff = Types.Find("skiff-lancer"), Ship = Types.Find("lamplighter"), Turret = Types.Find("sentinel-turret"), Plant = Types.Find("fusion-plant");

    private static readonly int Home = new Map(Map.PracticeBases).Home(0, Mover.Land);
    private static Bonus Of(string country) => Country.Find(country)!.Bonus;

    private static Match With(string? blue, string? red = null, MatchMode mode = MatchMode.Bases) =>
        new((mode == MatchMode.Bases ? MatchSetup.Bases(1) with { Map = Map.PracticeBases } : MatchSetup.Duel(1) with { Map = Map.Practice }).With(blue, red));

    [Fact]
    public void There_are_five_countries_in_each_union()
    {
        Assert.Equal(["usa", "france", "germany", "pakistan", "ukraine"], Country.Of(Union.Nato).Select(c => c.Id));
        Assert.Equal(["russia", "china", "egypt", "north-korea", "iran"], Country.Of(Union.Soviet).Select(c => c.Id));
        Assert.Null(Country.Find("atlantis"));
        Assert.Null(Country.Find(null));
    }

    [Fact]
    public void Every_country_has_its_own_bonus()
    {
        Assert.DoesNotContain(Bonus.None, Country.All.Select(c => c.Bonus));
        Assert.Equal(10, Country.All.Select(c => c.Bonus).Distinct().Count());
    }

    [Fact]
    public void A_wrong_bonus_is_found_when_the_table_is_read()
    {
        Assert.Throws<FormatException>(() => Country.Read("id,union,bonus\nusa,nato,luck=110"));
        Assert.Throws<FormatException>(() => Country.Read("id,union,bonus\nusa,nato,sight"));
        Assert.Throws<FormatException>(() => Country.Read("id,union,bonus\nusa,moon,sight=110"));
    }

    [Fact]
    public void Without_bases_a_country_changes_nothing()
    {
        Match plain = With(null, null, MatchMode.Vents), named = With("ukraine", "russia", MatchMode.Vents);
        for (int t = 0; t < 600; t++) { plain.Step(); named.Step(); }
        Assert.Equal(plain.Fingerprint(), named.Fingerprint());
    }

    [Fact]
    public void Countries_differ_in_the_numbers_of_their_units()
    {
        World world = With("ukraine", "france").World;
        Assert.Equal(Types[Skiff].Speed * Of("ukraine").LightPace / 100, world.SpeedOf(0, Skiff));
        Assert.Equal(Types[Tank].Speed, world.SpeedOf(0, Tank));
        Assert.Equal((Types[Turret].Range * Of("france").Reach / 100, Types[Ship].Range * Of("france").Reach / 100, Types[Tank].Range), (world.RangeOf(1, Turret), world.RangeOf(1, Ship), world.RangeOf(1, Tank)));
        Assert.Equal((Types[Turret].Range, Types[Skiff].Speed), (world.RangeOf(0, Turret), world.SpeedOf(1, Skiff)));

        world = With("usa", "north-korea").World;
        Assert.Equal((Types[Skiff].Sight * Of("usa").Sight / 100, Types[Plant].Sight), (world.EdgeOf(0).Sight[Skiff], world.EdgeOf(0).Sight[Plant]));
        Assert.Equal((Types[Ship].Speed * Of("north-korea").BoatPace / 100, Types[Skiff].Speed * Of("north-korea").BoatPace / 100, Types[Tank].Speed), (world.SpeedOf(1, Ship), world.SpeedOf(1, Skiff), world.SpeedOf(1, Tank)));
    }

    [Fact]
    public void Iran_pays_less_for_small_boats_only()
    {
        Match match = With("iran");
        Assert.Equal((Types[Skiff].Cost * Of("iran").BoatPrice / 100, Types[Ship].Cost, Types[Tank].Cost), (match.PriceOf(0, Skiff), match.PriceOf(0, Ship), match.PriceOf(0, Tank)));
        Assert.Equal(Types[Skiff].Cost, match.PriceOf(1, Skiff));
    }

    [Fact]
    public void A_second_advantage_touches_only_what_it_names()
    {
        int Find(string id) => Types.Find(id);
        int rifles = Find("riflemen"), hornets = Find("hornets"), silo = Find("missile-silo");
        Edge Edge(Bonus bonus) => new(Types, bonus);
        Edge none = Edge(Bonus.None), cheap = Edge(new Bonus(Defences: 80, Infantry: 90, Drones: 50)), firm = Edge(new Bonus(DefenceTaken: 70, LightPrice: 90));
        int[] changed = [.. Enumerable.Range(0, Types.Count).Where(t => cheap.Price[t] != none.Price[t])];
        Assert.Equal((Types[Turret].Cost * 80 / 100, Types[rifles].Cost * 90 / 100, Types[hornets].Cost * 50 / 100, Types[silo].Cost, Types[Tank].Cost, Types[Plant].Cost),
            (cheap.Price[Turret], cheap.Price[rifles], cheap.Price[hornets], cheap.Price[silo], cheap.Price[Tank], cheap.Price[Plant]));
        Assert.All(changed, t => Assert.True(Types[t].Tab is Tab.Defences or Tab.Infantry || Types[t].Role == Role.Drone));
        Assert.Equal((70, 100, 100), (firm.Taken[Turret], firm.Taken[Plant], firm.Taken[Tank]));
        Assert.Equal((Types[Skiff].Cost * 90 / 100, Types[Tank].Cost, Types[rifles].Cost), (firm.Price[Skiff], firm.Price[Tank], firm.Price[rifles]));
    }

    [Theory]
    [InlineData("russia")]
    [InlineData("china")]
    public void Russian_tanks_hit_harder(string country)
    {
        int percent = Of(country).HeavyDamage;
        Assert.Equal(country == "russia", percent > 100);
        var world = new World(1, 10, WorldSettings.Match, bonuses: [Country.Find(country)!.Bonus, Bonus.None]);
        int cell = Home, tank = world.Add(Tank, 0, cell), target = world.Add(Tank, 1, cell + 15);
        world.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [target]));
        int before = world.Health[target];
        while (world.Health[target] == before) { world.Step(); Assert.True(world.Tick < 400); }
        Assert.Equal(Types.Blow(Tank, Tank) * percent / 100, before - world.Health[target]);
        Assert.True(world.Alive[tank]);
    }

    [Theory]
    [InlineData("germany", true)]
    [InlineData("france", false)]
    public void German_vehicles_repair_themselves_when_left_in_peace(string country, bool mends)
    {
        Match match = With(country);
        // Far from the War Hangar, which does not stand yet anyway.
        int tank = Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Player[i] == 0 && match.World.Type[i] == match.OwnType(0, Tank)), half = match.World.Health[tank] /= 2;
        for (int t = 0; t < 20 * Tide.TicksPerSecond; t++) match.Step();
        Assert.Equal(mends, match.World.Health[tank] > half);
    }

    [Fact]
    public void Chinese_factories_make_units_faster_but_not_buildings()
    {
        Match match = With("china");
        World world = match.World;
        int foundry = world.Add(Types.Find("foundry"), 0, Home - 12 * Grid.Width - 24), mule = Types.Find("mule"), plant = Types.Find("heat-plant");
        world.Add(plant, 0, Home + 22 * Grid.Width);
        match.Step();
        Assert.True(world.Alive[foundry] && !match.Players[0].LowPower);
        Assert.Equal(Types[mule].BuildTicks * 100 / Of("china").Factories, match.TicksFor(0, mule));
        Assert.Equal(Types[plant].BuildTicks, match.TicksFor(0, plant));
    }

    [Fact]
    public void Egyptian_tanks_are_not_slowed_by_shallow_water()
    {
        var map = new Map(Map.Practice);
        int tick = Tide.RisingAt + 12 * Tide.TicksPerSecond, speed = Types[Tank].Speed;
        int wet = Enumerable.Range(0, Grid.Cells).First(c => Tide.Level(tick) - map.Ground[c] is > 0 and < Map.WadeDepth);
        Assert.Equal((speed * 7 / 10, speed * 9 / 10), (PathFinder.SpeedOn(map, Tread.Tracks, speed, wet, tick), PathFinder.SpeedOn(map, Tread.Tracks, speed, wet, tick, wades: true)));
        Assert.True(With("egypt").World.EdgeOf(0).Wades);
        Assert.False(With("egypt").World.EdgeOf(1).Wades);
    }

    [Fact]
    public void Pakistani_vents_pay_more()
    {
        int Earned(string? country)
        {
            Match match = With(country);
            Vent vent = match.World.Map.Vents[0];
            match.Owner[0] = 0;
            match.World.Add(Types.Find("brine-extractor"), 0, vent.Cell);
            for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) match.Step();
            return match.Players[0].Earned;
        }
        Assert.Equal(720 * (Of("pakistan").Vents - 100) / 100, Earned("pakistan") - Earned(null), 2.0);
    }

    [Fact]
    public void The_same_countries_give_the_same_match_again()
    {
        Match Play() { Match m = new(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Hard).With("egypt", "germany")); for (int t = 0; t < 4000; t++) m.Step(); return m; }
        Match one = Play(), other = Play(), again = new(one.Setup, replay: true);
        foreach ((int tick, Command order) in one.Log) { while (again.World.Tick < tick) again.Step(); again.Give(order); }
        while (again.World.Tick < 4000) again.Step();
        Assert.Equal((one.Fingerprint(), one.Fingerprint()), (other.Fingerprint(), again.Fingerprint()));
    }

    [Fact]
    public void Egypt_pays_less_for_sea_legs()
    {
        Match match = With("egypt");
        Assert.Equal((match.PriceOf(0, Plant) * 25 * Of("egypt").Legs / 10_000, Types[Plant].Cost / 4), (match.LegsCost(0, Plant), match.LegsCost(1, Plant)));
        Assert.True(match.LegsCost(0, Plant) < match.LegsCost(1, Plant));
    }

    [Fact]
    public void Who_moves_faster_is_harder_to_hit()
    {
        // The same volley at a fast and at a normal hovercraft on the move: over many shots fewer of them hit.
        int Hits(Bonus bonus)
        {
            int hits = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var world = new World(seed, 10, WorldSettings.Match, bonuses: [Bonus.None, bonus]) { KeepEvents = true };
                int tank = world.Add(Tank, 0, Home), skiff = world.Add(Skiff, 1, Home + 12);
                world.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [skiff]));
                for (int t = 0; t < 800; t++)
                {
                    if (t % 60 == 0) world.Give(new Command(1, OrderKind.Move, Home + (t % 120 == 0 ? 14 + 10 * Grid.Width : 14 - 10 * Grid.Width), -1, [skiff]));
                    world.Health[skiff] = Types[Skiff].Health * 100;
                    world.Step();
                }
                hits += world.Events.Count(e => e.Kind == EventKind.Impact && e.Other == skiff);
            }
            return hits;
        }
        Assert.True(Hits(new Bonus(LightPace: 160)) < Hits(Bonus.None));
    }

    /// <summary>What a bonus makes of the price of a type, for a table with that bonus alone.</summary>
    private static int Price(string bonus, string id)
    {
        Country only = Country.Read("id,union,bonus\ntest,nato," + bonus + "\n")[0];
        var match = new Match(Today.Bases(1) with { Players = [new PlayerSetup(0, null, only.Bonus), new PlayerSetup(1)] });
        Assert.Equal(Types[Types.Find(id)].Cost, match.PriceOf(1, Types.Find(id)));
        return match.PriceOf(0, Types.Find(id));
    }

    [Fact]
    public void Cheap_units_and_cheap_buildings_are_two_different_gifts()
    {
        Assert.Equal((Types[Tank].Cost * 90 / 100, Types[Plant].Cost), (Price("units=90", "halberd"), Price("units=90", "fusion-plant")));
        Assert.Equal((Types[Tank].Cost, Types[Plant].Cost * 90 / 100), (Price("buildings=90", "halberd"), Price("buildings=90", "fusion-plant")));
        Assert.Equal((Types[Tank].Cost, Types[Types.Find("nightjar")].Cost * 90 / 100), (Price("aircraft=90", "halberd"), Price("aircraft=90", "nightjar")));
        // Turrets and weapons of mass destruction cost everybody the same.
        Assert.Equal(Types[Types.Find("sentinel-turret")].Cost, Price("buildings=90", "sentinel-turret"));
        Assert.Equal(Types[Types.Find("high-dam")].Cost, Price("buildings=90", "high-dam"));
    }
}
