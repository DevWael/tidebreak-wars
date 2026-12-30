using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The hunter submarine of NATO, and the fighter of the Soviet Union with its two places beside the Airship Mast.</summary>
public class HunterTests
{
    private static readonly int Harbour = Today.Home(0, Mover.Ship), Home = Today.Home(0, Mover.Land);

    // ---- The Moray ----

    private static World Sea(params (string Id, byte Player, int X)[] boats)
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        foreach ((string id, byte player, _) in boats)
        {
            int i = world.Add(world.Types.Find(id), player, Harbour);
            world.Stances[i] = Stance.HoldFire;
            world.Auto[i] = false; // it does not search
        }
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < World.DiveTicks + 20; t++) { Place(); world.Step(); }
        return world;

        void Place() { for (int i = 0; i < boats.Length; i++) (world.X[i], world.Y[i]) = (world.Map.CentreX(Harbour) + boats[i].X * 1000, world.Map.CentreY(Harbour)); }
    }

    [Theory]
    [InlineData("lamplighter", 22, true)]
    [InlineData("lamplighter", 30, false)]      // it would hear a Pike from there
    [InlineData("dry-dock", 26, true)]
    [InlineData("dry-dock", 36, false)]
    [InlineData("pike", 20, true)]
    [InlineData("pike", 30, false)]
    [InlineData("mule", 8, true)]
    [InlineData("mule", 13, false)]
    public void Sonar_hears_the_quiet_one_from_less_far(string who, int metres, bool found)
    {
        World world = Sea(("moray", 1, 0), (who, 0, metres));
        Assert.True(world.IsUnder(0));
        Assert.Equal(found, world.Views[0].CanSee(0));
    }

    [Fact]
    public void It_hears_a_pike_long_before_the_pike_hears_it()
    {
        World world = Sea(("moray", 0, 0), ("pike", 1, 45));
        Assert.True(world.IsUnder(0) && world.IsUnder(1));
        Assert.True(world.Views[0].CanSee(1));
        Assert.False(world.Views[1].CanSee(0));
    }

    /// <summary>Some lie in the harbour, the others sail in at Flood. Returns what is left of both, in brine-fire.</summary>
    private static (long Waiting, long Coming) Meet(string waits, int many, string comes, int others, ulong seed)
    {
        var world = new World(seed, 60, WorldSettings.WithBases);
        while (Tide.Phase(world.Tick) != TidePhase.Flood) world.Step();
        int far = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.Has(c) && world.Map.CanPark(Mover.Ship, c) && world.Map.Region(Mover.Ship, c) == world.Map.Region(Mover.Ship, Harbour)).MinBy(c => Math.Abs(Numbers.Sqrt(world.DistanceTo(c, Harbour)) - 150_000));
        for (int n = 0; n < many; n++) world.Add(world.Types.Find(waits), 0, Harbour + n * 6);
        for (int n = 0; n < others; n++) world.Add(world.Types.Find(comes), 1, far + n * 6);
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 80 * Tide.TicksPerSecond && Left(0) > 0 && Left(1) > 0; t++)
        {
            if (t % 100 == 0) world.Give(new Command(1, OrderKind.AttackMove, Harbour, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 1).Select(world.IdOf)]));
            world.Step();
        }
        return (Left(0), Left(1));
        long Left(int side) => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == side).Sum(i => (long)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100));
    }

    [Fact]
    public void Two_hunters_that_wait_beat_three_pikes_and_two_pikes_that_wait_do_not_beat_two_hunters()
    {
        long hunters = 0, pikes = 0, waiting = 0, coming = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            (long a, long b) = Meet("moray", 2, "pike", 3, seed);
            (long c, long d) = Meet("pike", 2, "moray", 2, seed);
            (hunters, pikes, waiting, coming) = (hunters + a, pikes + b, waiting + c, coming + d);
        }
        Assert.True(hunters > pikes && coming > waiting, $"waiting hunters {hunters} against {pikes}, waiting pikes {waiting} against {coming}");
    }

    [Fact]
    public void It_has_nothing_against_what_is_on_land_or_in_the_air()
    {
        Catalogue types = Catalogue.Standard;
        int moray = types.Find("moray");
        Assert.True(types[moray].OnlySinks);
        Assert.False(types[types.Find("pike")].OnlySinks);
        foreach (UnitType other in types.All) Assert.Equal(other.Armour == Armour.Hull, types.GunFor(moray, other.Index) != null);
    }

    [Theory]
    [InlineData("quiet=65")]                    // no submarine
    [InlineData("dives=10 quiet=0")]
    [InlineData("dives=10 quiet=130")]
    public void Quiet_is_for_submarines(string traits)
    {
        string row = "wrong,Wrong,nato,warship,ship,hull,,moray,,," + traits + ",100,100,1000,40,50,3000,0,4000,0,0,0,ships,1000,1,naval-yard,,0,0,none";
        Assert.Contains("traits", Assert.Throws<FormatException>(() => new Catalogue(Catalogue.BuiltIn("units.csv").TrimEnd() + "\n" + row, Catalogue.BuiltIn("damage.csv"))).Message);
    }

    [Theory]
    [InlineData(SeaSpeed.Normal, true)]
    [InlineData(SeaSpeed.HighWater, true)]
    [InlineData(SeaSpeed.LowWater, false)]     // no way leads from one harbour to the other
    public void The_computer_builds_one_when_it_can_reach_the_ships_of_the_enemy_and_sinks_them_with_it(SeaSpeed sea, bool reaches)
    {
        var setup = Today.Bases(43, BotLevel.Medium) with { StartMoney = 20_000, Sea = sea }; // a commander who likes them: about one in three matches goes by without one
        var match = new Match(setup with { Players = [setup.Players[0], setup.Players[1] with { Army = Union.Soviet }] });
        World world = match.World;
        int moray = world.Types.Find("moray"), harbour = world.Map.Harbour(0);
        world.Add(world.Types.Find("naval-yard"), 0, harbour);
        world.Add(world.Types.Find("radar-uplink"), 0, Home + 20 * world.Map.Width);
        world.Add(world.Types.Find("fusion-plant"), 0, Home - 20 * world.Map.Width);
        for (int n = 0; n < 2; n++) world.Stances[world.Add(world.Types.Find("pike"), 1, world.Map.Home(1, Mover.Ship) + 6 * n)] = Stance.HoldGround;
        world.Views[0].Light(-1, world.Map.CentreX(world.Map.Home(1, Mover.Ship)), world.Map.CentreY(world.Map.Home(1, Mover.Ship)), TeamView.FromAbove, 60_000, 60 * 60 * Tide.TicksPerSecond);
        bool built = false, sank = false;
        while (world.Tick < 12 * 60 * Tide.TicksPerSecond && !sank && match.Winner < 0)
        {
            match.Step();
            // The base of the enemy stands, or the match is won on land before the submarine is there.
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).IsBuilding) world.Health[i] = world.TypeOf(i).Health * 100;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Type[i] == moray) { built = true; sank |= world.Views[0].Fallen[world.Types.Find("pike")] > 0; }
        }
        Assert.Equal((reaches, reaches), (built, sank));
    }

    // ---- The Comet ----

    private readonly Match _match = new(Soviet(5) with { StartMoney = 20_000 });
    private World World => _match.World;
    private static MatchSetup Soviet(ulong seed) => Today.Bases(seed) is var setup ? setup with { Players = [setup.Players[0] with { Army = Union.Soviet }, setup.Players[1]] } : null!;
    private int Type(string id) => World.Types.Find(id);
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _match.Step(); each?.Invoke(); } }
    private double Far(int a, int b) => Math.Sqrt(World.DistanceBetween(a, b)) / 1000;

    [Fact]
    public void Two_have_a_place_beside_the_mast_and_a_third_waits()
    {
        int mast = World.Add(Type("mast"), 0, Home + 22 * World.Map.Width);
        World.Add(Type("tech-works"), 0, Home - 22 * World.Map.Width);
        World.Add(Type("heat-plant"), 0, Home - 22);
        for (int n = 0; n < 3; n++) _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(mast)], Type: Type("comet")));
        Run(160);
        int[] comets = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Type[i] == Type("comet"))];
        Assert.Equal(2, comets.Length);
        Assert.Equal(JobState.NoPad, _match.Players[0].Queue.Single().State);
        Assert.All(comets, i => { Assert.Equal(AirState.Landed, World.Air[i]); Assert.Equal(13, Far(i, mast), 1); });
        Assert.Equal(26, Far(comets[0], comets[1]), 1);
        // A swarm and an airship need no place.
        _match.Give(new Command(0, OrderKind.Cancel, -1, -1, [World.IdOf(mast)], Type: Type("comet")));
        _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(mast)], Type: Type("hornets")));
        Run(20);
        Assert.Contains(Enumerable.Range(0, World.Count), i => World.Alive[i] && World.Type[i] == Type("hornets"));
        // And they burn with the mast.
        World.Remove(mast, EventKind.Destroyed);
        Assert.All(comets, i => Assert.False(World.Alive[i]));
    }

    [Fact]
    public void It_rises_against_a_bomber_loads_again_and_leaves_the_ground_alone()
    {
        int mast = World.Add(Type("mast"), 0, Home + 22 * World.Map.Width), comet = World.Add(Type("comet"), 0, Home + 22 * World.Map.Width);
        Run(60);
        Assert.Equal(AirState.Landed, World.Air[comet]);
        int bomber = World.Add(Type("nightjar"), 1, Home + 70);
        World.Stances[bomber] = Stance.HoldFire;
        Run(80, () => { if (World.Alive[bomber]) World.Air[bomber] = AirState.Flying; });
        Assert.False(World.Alive[bomber]);
        Run(60);
        Assert.Equal(AirState.Landed, World.Air[comet]);
        Assert.Equal(World.TypeOf(comet).Ammo, World.Ammo[comet]);
        foreach (UnitType other in World.Types.All) Assert.Equal(other.Armour == Armour.Air, World.Types.GunFor(Type("comet"), other.Index) != null);
        Assert.True(World.Alive[mast]);
    }

    [Fact]
    public void It_is_tougher_slower_and_dearer_than_a_kestrel()
    {
        Catalogue types = Catalogue.Standard;
        UnitType comet = types[types.Find("comet")], kestrel = types[types.Find("kestrel")];
        Assert.True(comet.Speed < kestrel.Speed && comet.Health > kestrel.Health && comet.Turn < kestrel.Turn && comet.Cost > kestrel.Cost);
    }

    [Fact]
    public void Its_crew_goes_head_on_by_itself_and_that_helps()
    {
        World.Add(Type("mast"), 0, Home + 22 * World.Map.Width);
        int comet = World.Add(Type("comet"), 0, Home + 22 * World.Map.Width), prey = World.Add(Type("zeppelin"), 1, Home + 60);
        World.Auto[comet] = true;
        World.Stances[prey] = Stance.HoldFire;
        bool used = false;
        Run(40, () => used |= World.IsActive(comet));
        Assert.True(used);
        Ability headOn = World.TypeOf(comet).Ability;
        Assert.True(headOn is { Taken: < 100, Reload: < 100 });
    }

    [Theory]
    [InlineData("comet", "mast", 45)]
    [InlineData("comet", "mast", 100)]
    [InlineData("kestrel", "airfield", 45)]
    public void A_parked_jet_rises_when_it_is_sent_somewhere(string who, string field, int metres)
    {
        int home = World.Add(Type(field), 0, Home + 22 * World.Map.Width), jet = World.Add(Type(who), 0, Home + 22 * World.Map.Width);
        Run(60);
        Assert.Equal(AirState.Landed, World.Air[jet]);
        _match.Give(new Command(0, OrderKind.Move, World.CellOf(home) + metres / 2, -1, [World.IdOf(jet)]));
        bool rose = false;
        Run(5, () => rose |= World.Air[jet] == AirState.Flying);
        Assert.True(rose, $"{World.Order[jet]} {World.Ammo[jet]} {World.Tick - World.AirSince[jet]}");
    }

    [Fact]
    public void A_jet_is_repaired_on_a_field_of_the_other_union_too()
    {
        World.Add(Type("mast"), 0, Home + 22 * World.Map.Width);
        int guest = World.Add(Type("kestrel"), 0, Home + 22 * World.Map.Width);
        World.Health[guest] = World.TypeOf(guest).Health * 30;
        Run(90);
        Assert.Equal(AirState.Landed, World.Air[guest]);
        Assert.True(World.Health[guest] > World.TypeOf(guest).Health * 60, $"{World.Health[guest]}");
    }

    [Fact]
    public void A_hunter_does_not_fire_at_dry_land()
    {
        World world = Sea(("moray", 0, 0));
        world.Give(new Command(0, OrderKind.ForceFire, Home, -1, [world.IdOf(0)]));
        for (int t = 0; t < 40; t++) world.Step();
        Assert.NotEqual(OrderKind.ForceFire, world.Order[0]);
    }

    [Fact]
    public void The_computer_leaves_its_hunters_out_of_attacks_on_land()
    {
        // A fleet that is ready to go, with a hunter in the harbour: at no time is it sent at something it cannot hurt.
        Assert.True(Enumerable.Range(20, 6).Count(seed => FleetGoes((ulong)seed)) > 1, "nobody attacked"); // not in every match, but in most
    }

    private static bool FleetGoes(ulong seed)
    {
        var match = new Match(Today.Bases(seed, BotLevel.Medium) with { StartMoney = 20_000 });
        World world = match.World;
        int moray = world.Add(world.Types.Find("moray"), 0, world.Map.Harbour(0));
        for (int n = 0; n < 4; n++) world.Add(world.Types.Find("lamplighter"), 0, world.Map.Home(0, Mover.Ship) + 4 * n);
        int yard = world.Map.Harbour(1);
        world.Add(world.Types.Find("naval-yard"), 1, yard);
        world.Views[0].Light(-1, world.Map.CentreX(yard), world.Map.CentreY(yard), TeamView.FromAbove, 40_000, int.MaxValue);
        bool others = false;
        for (int t = 0; t < 10 * 60 * Tide.TicksPerSecond && match.Winner < 0 && world.Alive[moray]; t++)
        {
            match.Step();
            Assert.NotEqual(OrderKind.AttackMove, world.Order[moray]);
            for (int i = 0; i < world.Count; i++) others |= world.Alive[i] && world.Player[i] == 0 && world.Kind[i] == Mover.Ship && world.Order[i] == OrderKind.AttackMove;
        }
        return others;
    }

    [Fact]
    public void The_computer_builds_a_comet_when_it_has_seen_bombers()
    {
        var setup = Today.Bases(23, BotLevel.Medium) with { StartMoney = 20_000 };
        var match = new Match(setup with { Players = [setup.Players[0] with { Army = Union.Soviet }, setup.Players[1]] });
        World world = match.World;
        int wanted = world.Types.Find("comet");
        world.Add(match.Own(0, Role.Tech), 0, Home + 20 * world.Map.Width);
        world.Add(match.Own(0, Role.Power), 0, Home - 20 * world.Map.Width);
        world.Add(match.Own(0, Role.Airfield), 0, Home + 34 * world.Map.Width);
        for (int n = 0; n < 2; n++) world.Stances[world.Add(world.Types.Find("nightjar"), 1, Home + 50 + 8 * n)] = Stance.HoldFire;
        bool built = false;
        while (world.Tick < 5 * 60 * Tide.TicksPerSecond && !built && match.Winner < 0)
        {
            match.Step();
            for (int i = 0; i < world.Count; i++) built |= world.Alive[i] && world.Type[i] == wanted;
        }
        Assert.True(built);
    }
}
