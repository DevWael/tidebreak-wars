using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the vehicles of the big arsenal can do. Each rule hangs on the tables, so the tests take the types of the game.</summary>
public class VehicleTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static int Type(string id) => Types.Find(id);
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private readonly World _world = new(1, 80, WorldSettings.Match) { KeepEvents = true };
    private Map Ground => _world.Map;
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Quiet(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(unit)])); return unit; }
    private int Still(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldGround, -1, [_world.IdOf(unit)])); return unit; }
    private int Put(string id, byte player, int right, int down = 0) => _world.Add(Type(id), player, Home + right + down * Grid.Width);
    private int Lost(int unit) => Types[_world.Type[unit]].Health * 100 - _world.Health[unit];
    private void Order(OrderKind kind, int unit, int cell, int target = -1) => _world.Give(new Command(_world.Player[unit], kind, cell, target < 0 ? -1 : _world.IdOf(target), [_world.IdOf(unit)]));
    private bool Heard(EventKind kind) => _world.Events.Exists(e => e.Kind == kind);

    // ---- Chameleon ----

    [Fact]
    public void Who_looks_like_a_tree_is_not_seen_until_it_shoots()
    {
        int chameleon = Quiet(Put("chameleon", 0, 0)), enemy = Quiet(Put("halberd", 1, 0, 20));
        _world.OpenEyes(light: false);
        Run(2);
        Assert.True(_world.Views[1].CanSee(chameleon));
        Run(6 * Second);
        Assert.True(_world.IsLying(chameleon));
        Assert.False(_world.Views[1].CanSee(chameleon));
        Order(OrderKind.Attack, chameleon, -1, enemy);
        Until(() => Lost(enemy) > 0, 5 * Second);
        Assert.True(Heard(EventKind.FromAmbush));
        Assert.True(_world.Views[1].CanSee(chameleon));
        int first = Lost(enemy);
        _world.Events.Clear();
        Until(() => Lost(enemy) > first, 5 * Second);
        Assert.False(Heard(EventKind.FromAmbush)); // only the first shot
        Assert.True(first > (Lost(enemy) - first) * 3 / 2);
    }

    // ---- Longhorn ----

    [Fact]
    public void A_rail_gun_charges_and_goes_through_a_whole_line()
    {
        int gun = Still(Put("longhorn", 0, 0));
        int[] line = [Quiet(Put("bulwark", 1, 0, 12)), Quiet(Put("bulwark", 1, 0, 19)), Quiet(Put("bulwark", 1, 0, 26))];
        int beside = Quiet(Put("bulwark", 1, 14, 19));
        Until(() => _world.ChargeOf(gun).Part > 0, 5 * Second);
        Assert.True(_world.ChargeOf(gun).At >= 0);
        int charging = Until(() => Lost(line[0]) > 0, 5 * Second);
        Assert.InRange(charging, Types[Type("longhorn")].Guns[0].Charge - 5, Types[Type("longhorn")].Guns[0].Charge + 5);
        Assert.All(line, tank => Assert.True(Lost(tank) > 0));
        Assert.Equal(0, Lost(beside));
    }

    // ---- Magnet Crane ----

    [Fact]
    public void A_magnet_pulls_a_tank_and_holds_it_until_the_crane_is_gone()
    {
        int crane = Still(Put("magnet-crane", 0, 0)), tank = Quiet(Put("halberd", 1, 0, 24)), man = Quiet(Put("riflemen", 1, 6, 8));
        int far = Numbers.Sqrt(_world.DistanceBetween(crane, tank));
        Until(() => _world.HolderOf(tank) == crane, 6 * Second);
        Assert.Equal(crane, _world.HolderOf(tank));
        Until(() => _world.CrossingOf(tank) == Crossing.None, 5 * Second);
        Assert.InRange(Numbers.Sqrt(_world.DistanceBetween(crane, tank)), 8000, far / 2);
        int x = _world.X[tank], y = _world.Y[tank];
        Order(OrderKind.Move, tank, Home + 30 * Grid.Width);
        Run(2 * Second);
        Assert.InRange(Math.Abs(_world.X[tank] - x) + Math.Abs(_world.Y[tank] - y), 0, 2500);
        Assert.Equal(-1, _world.HolderOf(man)); // soldiers walk past it
        _world.Harm(crane, _world.Health[crane]);
        Run(Second);
        Assert.Equal(-1, _world.HolderOf(tank));
        Run(3 * Second);
        Assert.True(Math.Abs(_world.X[tank] - x) + Math.Abs(_world.Y[tank] - y) > 5000);
    }

    [Fact]
    public void A_magnet_lets_go_by_itself_and_the_same_one_has_rest_from_it()
    {
        int crane = Still(Put("magnet-crane", 0, 0)), tank = Quiet(Put("bulwark", 1, 0, 24));
        Until(() => _world.HolderOf(tank) == crane, 6 * Second);
        int held = Until(() => _world.HolderOf(tank) < 0, 12 * Second);
        Assert.InRange(held, 7 * Second, 9 * Second);
        Until(() => { Assert.Equal(-1, _world.HolderOf(tank)); return false; }, 11 * Second);
    }

    [Fact]
    public void The_colossus_is_too_heavy_for_a_magnet()
    {
        int crane = Still(Put("magnet-crane", 0, 0)), giant = Quiet(Put("colossus", 1, 0, 24));
        Run(6 * Second);
        Assert.Equal(-1, _world.HolderOf(giant));
        Assert.Equal(-1, _world.Aim[crane]);
    }

    // ---- Wagon Fort ----

    [Fact]
    public void Wagons_beside_each_other_join_their_armour_and_cover_soldiers()
    {
        int alone = Quiet(Put("wagon-fort", 0, 60)), one = Quiet(Put("wagon-fort", 0, 0)), man = Quiet(Put("riflemen", 0, 0, -4)), open = Quiet(Put("riflemen", 0, 60, -4));
        int[] others = [Quiet(Put("wagon-fort", 0, 6)), Quiet(Put("wagon-fort", 0, -6))];
        Run(3 * Second);
        Assert.Equal((0, 2), (_world.JoinedOf(alone), _world.JoinedOf(one)));
        Weapon shell = Types.Weapons.First(w => w.Id == "lance-cannon"), mortar = Types.Weapons.First(w => w.Id == "siege-shells"), rifle = Types.Weapons.First(w => w.Id == "rifle");
        Assert.True(Taken(one, shell) < Taken(alone, shell) * 3 / 4);
        Assert.Equal(Taken(alone, mortar), Taken(one, mortar)); // artillery breaks the ring
        Assert.True(Taken(man, rifle) < Taken(open, rifle) * 2 / 3);
        Order(OrderKind.Move, one, Home + 30 * Grid.Width);
        Run(2 * Second);
        Assert.Equal(0, _world.JoinedOf(one));
    }

    [Fact]
    public void Friends_who_make_room_for_each_other_do_not_pull_a_ring_of_wagons_apart()
    {
        int[] ring = [Quiet(Put("wagon-fort", 0, 0)), Quiet(Put("wagon-fort", 0, 3)), Quiet(Put("wagon-fort", 0, 0, 3))];
        Run(60 * Second);
        Assert.Equal([2, 2, 2], ring.Select(_world.JoinedOf));
    }

    private int Taken(int unit, Weapon gun) => (int)typeof(World).GetMethod("Taken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(_world, [unit, 10_000, gun])!;

    // ---- Icebreaker ----

    [Fact]
    public void A_road_of_ice_carries_others_over_the_flood_and_melts()
    {
        int flood = Tide.FloodAt + 5 * Second;
        Run(flood);
        // A place on the flats beside ground that never floods.
        int cell = Enumerable.Range(0, Grid.Cells).First(c => Ground.CanPave(c) && Ground.CanPark(Mover.Land, c) && Ground.IsClosed(Mover.Land, c, _world.Tick) && Ground.Ground[c] < Tide.FloodLevel - 2000 && Enumerable.Range(-6, 13).All(d => Ground.CanPave(c + d)));
        int breaker = Quiet(_world.Add(Type("icebreaker"), 0, cell));
        Run(Second);
        int here = Grid.CellAt(_world.X[breaker], _world.Y[breaker]);
        Assert.False(Ground.IsClosed(Mover.Land, here, _world.Tick));
        Assert.True(Ground.IsFrozen(here, _world.Tick));
        Assert.InRange(Ground.UntilClosed(Mover.Land, here, _world.Tick), 40 * Second, Map.RoadLasts);
        int tank = Quiet(_world.Add(Type("bulwark"), 0, here + 3)), man = Quiet(_world.Add(Type("riflemen"), 0, here - 3));
        (_world.X[tank], _world.Y[tank], _world.X[man], _world.Y[man]) = (_world.X[breaker] + 4000, _world.Y[breaker], _world.X[breaker] - 4000, _world.Y[breaker]);
        Assert.False(_world.IsCaught(tank));
        Assert.False(_world.IsSwimming(man));
        Ground.Melt(_world.X[tank], _world.Y[tank], 6000); // fire
        Assert.True(_world.IsCaught(tank));
        _world.Harm(breaker, _world.Health[breaker]);
        Run(Map.RoadLasts + 2 * Second);
        Assert.False(Ground.HasRoads);
        Assert.True(Ground.IsClosed(Mover.Land, here, _world.Tick));
    }

    [Fact]
    public void Tanks_drive_over_the_road_while_the_sea_is_high()
    {
        // Two shores with flats between them, on a natural map: the road joins them.
        Assert.True(Crosses(road: true));
        Assert.False(Crosses(road: false)); // he waits for the Ebb

        static bool Crosses(bool road)
        {
            var world = new World(1, 10, WorldSettings.Match, map: new Map(Map.WaddenSea));
            Map map = world.Map;
            for (int n = 0; n < Tide.FloodAt + 5 * Second; n++) world.Step();
            (int from, int to, List<PathFinder.Stop> way) = Strait(map);
            if (road) foreach (PathFinder.Stop stop in way) map.Pave(map.CentreX(stop.Cell), map.CentreY(stop.Cell), World.PavesWithin, world.Tick);
            int tank = world.Add(Type("halberd"), 0, from);
            world.Give(new Command(0, OrderKind.Move, to, -1, [tank]));
            for (int n = 0; n < 40 * Second; n++) world.Step();
            Assert.Equal(1200 * 100, world.Health[tank]);
            return map.Between(world.CellOf(tank), to) < 10_000L * 10_000;
        }
    }

    /// <summary>The first two places on the way from one base to the other that never flood, with flats between them that do.</summary>
    private static (int From, int To, List<PathFinder.Stop> Way) Strait(Map map)
    {
        var way = new List<PathFinder.Stop>();
        Assert.True(new PathFinder(map).Find(0, Tread.Tracks, 325, map.Home(0, Mover.Land), map.Home(1, Mover.Land), 0, way));
        int wet = way.FindIndex(s => map.CanPave(s.Cell)), from = way.FindLastIndex(wet, s => Safe(s.Cell)), to = way.FindIndex(wet, s => Safe(s.Cell));
        Assert.True(from >= 0 && to > from + 10 && to - from < 150, $"{from} to {to}");
        return (way[from].Cell, way[to].Cell, way[from..(to + 1)]);
        bool Safe(int c) => map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c);
    }

    // ---- Turtle ----

    [Fact]
    public void A_closed_shell_takes_little_and_an_open_one_burns_everybody_around()
    {
        int turtle = Still(Put("turtle", 0, 0));
        Run(2 * Second);
        Assert.True(_world.IsDown(turtle));
        Weapon shell = Types.Weapons.First(w => w.Id == "lance-cannon");
        int closed = Taken(turtle, shell);
        int[] around = [Quiet(Put("riflemen", 1, 9)), Quiet(Put("riflemen", 1, -9)), Quiet(Put("riflemen", 1, 0, 9))];
        Run(Second);
        Assert.All(around, man => Assert.True(Lost(man) > 0));
        Assert.False(_world.IsDown(turtle));
        Assert.True(closed * 3 < Taken(turtle, shell));
    }

    // ---- Mirror Tank ----

    [Fact]
    public void Light_goes_back_to_where_it_came_from_and_shells_do_not()
    {
        int mirror = Quiet(Put("mirror-tank", 0, 0)), lance = Still(Put("halberd", 1, 0, 20)), gun = Quiet(Put("bulwark", 1, 12, 20));
        Until(() => Lost(mirror) > 0, 6 * Second);
        Assert.True(Heard(EventKind.ThrownBack));
        Assert.True(Lost(lance) > 2 * Lost(mirror));
        Assert.Equal(0, Lost(gun));
        _world.Events.Clear();
        Quiet(lance);
        Run(3 * Second);
        _world.Events.Clear();
        Order(OrderKind.Attack, gun, -1, mirror);
        int before = Lost(mirror);
        Until(() => Lost(mirror) > before, 6 * Second);
        Assert.False(Heard(EventKind.ThrownBack));
        Assert.Equal(0, Lost(gun));
    }

    // ---- The others ----

    [Fact]
    public void A_second_magazine_fires_much_faster_for_a_moment()
    {
        int Shots(bool more)
        {
            var world = new World(1, 10, WorldSettings.Match) { KeepEvents = true };
            int car = world.Add(Type("cuirassier"), 0, Home), wall = world.Add(Type("colossus"), 1, Home + 20 * Grid.Width);
            world.Give(new Command(0, OrderKind.SetAuto, 0, -1, [car]));
            world.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [car]));
            world.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [wall]));
            for (int t = 0; t < 3 * Second; t++) world.Step();
            world.Events.Clear();
            if (more) world.Give(new Command(0, OrderKind.Ability, -1, -1, [car]));
            for (int t = 0; t < 4 * Second; t++) world.Step();
            return world.Events.Count(e => e.Kind == EventKind.Shot && e.Unit == car);
        }
        Assert.InRange(Shots(false), 1, 2);
        Assert.InRange(Shots(true), 4, 6);
    }

    [Fact]
    public void A_workshop_repairs_friends_and_puts_up_a_gun_that_does_not_stay()
    {
        int shop = Quiet(Put("workshop-walker", 0, 0)), tank = Quiet(Put("panther", 0, 7));
        _world.Harm(tank, 50_000);
        int hurt = Lost(tank);
        Run(5 * Second);
        Assert.True(Lost(tank) < hurt * 9 / 10);
        Order(OrderKind.Ability, shop, -1);
        Run(2);
        int gun = Enumerable.Range(0, _world.Count).FirstOrDefault(i => _world.Alive[i] && _world.TypeOf(i).Id == "field-turret", -1);
        Assert.True(gun >= 0);
        Assert.InRange(Numbers.Sqrt(_world.DistanceBetween(shop, gun)), 3000, 15_000);
        Run(52 * Second);
        Assert.False(_world.Alive[gun]);
    }

    [Fact]
    public void A_chariot_burns_the_ground_while_it_drives_past()
    {
        int chariot = Put("sun-chariot", 0, -30), man = Quiet(Put("conscripts", 1, 0, 12));
        Order(OrderKind.AttackMove, chariot, Home + 40);
        Until(() => _world.Embers.Count > 0, 10 * Second);
        Assert.NotEmpty(_world.Embers);
        Assert.True(_world.IsMoving(chariot));
        Assert.True(Lost(man) > 0);
        Until(() => _world.Order[chariot] == OrderKind.None, 20 * Second);
        Run(5 * Second);
        Assert.True(_world.Embers.Count == 0 || !_world.Alive[man]);
    }

    [Fact]
    public void An_amphibious_tank_swims_slowly_and_is_easy_to_hurt_there()
    {
        int shore = Quiet(Put("indus", 0, 0));
        int deep = Enumerable.Range(0, Grid.Cells).First(c => !Ground.EverOpen(Mover.Land, c) && Ground.CanPark(Mover.Hover, c) && Ground.Ground[c] < -4000);
        int swims = Quiet(_world.Add(Type("indus"), 0, deep));
        Run(Second);
        Assert.False(_world.IsAfloat(shore));
        Assert.True(_world.IsAfloat(swims));
        Assert.True(_world.Alive[swims]);
        Weapon shell = Types.Weapons.First(w => w.Id == "deck-gun");
        Assert.True(Taken(swims, shell) > Taken(shore, shell));
    }

    [Fact]
    public void Every_country_has_one_vehicle_of_its_own_and_each_says_what_it_is()
    {
        foreach (Country country in Country.All) Assert.Single(Types.All, t => t.Role == Role.Vehicle && t.Army == country.Id);
        Assert.Equal(3, Types.All.Count(t => t.Role == Role.Vehicle && t.Army == "nato"));
        Assert.Equal(3, Types.All.Count(t => t.Role == Role.Vehicle && t.Army == "soviet"));
        foreach (UnitType type in Types.All.Where(t => t.Role == Role.Vehicle))
            Assert.All(new[] { type.Job, type.Weak, type.Sea }, text => Assert.NotEmpty(text));
    }

    [Fact]
    public void Nobody_loses_his_own_tank_for_the_new_one()
    {
        foreach (Country country in Country.All)
        {
            var match = new Match(MatchSetup.Bases(1, BotLevel.Easy, BotLevel.Easy) with { Players = [new(0, BotLevel.Easy, country.Bonus, country.Id), new(1, BotLevel.Easy)] });
            int factory = match.Own(0, Role.Factory);
            Assert.Equal(4, match.Offers(0, factory).Count(t => Types[t].Role == Role.Vehicle));
            Assert.Contains(match.Offers(0, factory), t => Types[t].Role == Role.Tank);
        }
    }

    [Fact]
    public void There_is_only_one_colossus()
    {
        var match = new Match(MatchSetup.Bases(1, BotLevel.Easy, BotLevel.Easy) with { Players = [new(0, null, Country.Find("russia")!.Bonus, "russia"), new(1, BotLevel.Easy)] });
        int giant = Type("colossus"), home = match.World.Map.Home(0, Mover.Land);
        Assert.NotEqual(Lack.OnlyOne, match.WhyNot(0, giant));
        foreach (Role role in new[] { Role.Power, Role.Factory, Role.Tech }) match.World.Add(match.Own(0, role), 0, home + 30 * (int)role % 60 + 20 * Grid.Width);
        Assert.Equal(Lack.None, match.WhyNot(0, giant));
        match.World.Add(giant, 0, home + 12);
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, giant));
    }

    // ---- What a fresh reader found ----

    [Fact]
    public void A_magnet_fired_at_a_place_holds_nobody_and_the_line_shows_where_it_aims()
    {
        int crane = Put("magnet-crane", 0, 0), colossus = Quiet(Put("colossus", 1, 14)), cell = _world.CellOf(colossus);
        Order(OrderKind.ForceFire, crane, cell);
        Assert.True(Until(() => _world.ChargesAt(crane) == cell, 20 * Second) < 20 * Second);
        Assert.True(Until(() => Lost(colossus) > 0, 20 * Second) < 20 * Second);
        Assert.Empty(_world.Holdings);
        Assert.DoesNotContain(_world.Sufferings, s => s.Unit == _world.IdOf(colossus));
    }

    [Fact]
    public void An_order_to_hold_fire_stops_a_shot_that_charges()
    {
        int rail = Still(Put("longhorn", 0, 0)), prey = Quiet(Put("bulwark", 1, 20));
        Assert.True(Until(() => _world.ChargeOf(rail).Part > 300, 20 * Second) < 20 * Second);
        Quiet(rail);
        Run(5 * Second);
        Assert.Equal(0, Lost(prey));
    }

    [Fact]
    public void A_gun_that_cost_nothing_cannot_be_sold()
    {
        var match = new Match(Today.Bases(5));
        int turret = match.World.Add(Type("field-turret"), 0, match.World.Map.Front(0));
        int money = match.Players[0].Money;
        match.Give(new Command(0, OrderKind.Sell, -1, -1, [match.World.IdOf(turret)]));
        match.Step();
        match.Step();
        Assert.True(match.World.Alive[turret]);
        Assert.True(match.Players[0].Money < money + 50);
    }

    [Fact]
    public void Magnets_embers_and_roads_are_in_the_fingerprint()
    {
        Put("icebreaker", 0, 0);
        ulong print = _world.Fingerprint();
        _world.Embers.Add(new Ember(1000, 1000, 500, 0, 0, 0));
        Assert.NotEqual(print, _world.Fingerprint());
        _world.Embers.Clear();
        _world.Holdings.Add(new Hold(1, 2, 0));
        Assert.NotEqual(print, _world.Fingerprint());
        _world.Holdings.Clear();
        Assert.Equal(print, _world.Fingerprint());
        int cell = Enumerable.Range(0, Ground.Cells).First(Ground.CanPave);
        Ground.Pave(Ground.CentreX(cell), Ground.CentreY(cell), 1500, _world.Tick);
        Assert.NotEqual(print, _world.Fingerprint());
    }
}
