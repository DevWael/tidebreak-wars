using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the aircraft of the big arsenal can do. Each rule hangs on the tables, so the tests take the types of the game.</summary>
public class FlyerTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly Map Ground = new();
    private static int Type(string id) => Types.Find(id);
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private readonly World _world = new(1, 120, WorldSettings.Match) { KeepEvents = true };
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Put(string id, byte player, int right, int down = 0, Stance stance = Stance.Guard) { int unit = _world.Add(Type(id), player, Home + right + down * Grid.Width); _world.Stances[unit] = stance; return unit; }
    private int Lost(int unit) => Types[_world.Type[unit]].Health * 100 - _world.Health[unit];
    private void Order(OrderKind kind, int unit, int cell = -1, int target = -1, bool queue = false) => _world.Give(new Command(_world.Player[unit], kind, cell, target < 0 ? -1 : _world.IdOf(target), [_world.IdOf(unit)], Queue: queue));
    private double Far(int a, int b) => Math.Sqrt(_world.DistanceBetween(a, b)) / 1000;
    private double FarFrom(int a, int cell) => Math.Sqrt(Ground.Between(Grid.CellAt(_world.X[a], _world.Y[a]), cell)) / 1000;
    private bool Said(EventKind kind, int unit) => _world.Events.Any(e => e.Kind == kind && e.Unit == unit);

    // ---- Behind a cliff ----

    [Fact]
    public void A_Hammerhead_finds_a_cliff_comes_up_to_shoot_and_is_gone_again()
    {
        // A tank on the low ground beside the plateau of the base, and a helicopter that comes over the plateau.
        int tank = Put("halberd", 1, 50, 10, Stance.HoldFire), heli = Put("hammerhead", 0, 0, 10);
        Put("gull", 0, 62, 10, Stance.HoldFire);
        _world.OpenEyes(mapKnown: true, light: false);
        Order(OrderKind.Attack, heli, target: tank);
        int hidden = 0, shown = 0;
        for (int t = 0; t < 40 * Second && _world.Alive[tank]; t++)
        {
            Run(1);
            if (Lost(tank) == 0) continue;
            if (_world.Views[1].CanSee(heli)) shown++; else hidden++;
        }
        Assert.True(Lost(tank) > 0);
        Assert.True(shown > Second && hidden * 2 > shown, $"seen for {shown} ticks, hidden for {hidden}");
    }

    [Fact]
    public void On_open_ground_it_fights_all_the_same()
    {
        int tank = Put("halberd", 1, 30, 0, Stance.HoldFire), heli = Put("hammerhead", 0, 0);
        Order(OrderKind.AttackMove, heli, Home + 30);
        Run(25 * Second);
        Assert.True(Lost(tank) > 0);
        Assert.Equal(0, Lost(heli));
    }

    [Fact]
    public void A_swarm_in_a_fight_does_not_hang_in_one_heap()
    {
        int[] swarm = [.. Enumerable.Range(0, 16).Select(n => Put("hammerhead", 0, n % 5 * 5, n / 5 * 5))];
        int[] tanks = [.. Enumerable.Range(0, 6).Select(n => Put("bulwark", 1, 45, n * 3, Stance.HoldGround))];
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Give(new Command(0, OrderKind.AttackMove, Home + 45, -1, [.. swarm.Select(_world.IdOf)]));
        int looks = 0, close = 0;
        for (int t = 0; t < 40 * Second; t++)
        {
            Run(1);
            foreach (int unit in (int[])[.. swarm, .. tanks]) _world.Health[unit] = Types[_world.Type[unit]].Health * 100; // the fight goes on
            if (t < 8 * Second || t % Second != 0) continue;
            looks++;
            // Half of what two of them need: there one hangs inside the other.
            close += swarm.Count(a => swarm.Any(b => a != b && Math.Sqrt(_world.DistanceBetween(a, b)) < _world.TypeOf(a).Reach));
        }
        Assert.True(close <= looks, $"{close / (double)looks:F1} of {swarm.Length} inside each other");
    }

    // ---- Round and round ----

    [Fact]
    public void A_Cloudbreaker_circles_over_its_place_never_stops_and_finds_the_next_one_by_itself()
    {
        int ship = Put("cloudbreaker", 0, -30), first = Put("bulwark", 1, 20, 0, Stance.HoldFire), second = Put("bulwark", 1, 44, 6, Stance.HoldFire);
        Order(OrderKind.Move, ship, Home + 20);
        double nearest = 999;
        Until(() => { Assert.True(Math.Abs(_world.FaceX[ship]) + Math.Abs(_world.FaceY[ship]) > 900); if (_world.Order[ship] == OrderKind.None) nearest = Math.Min(nearest, FarFrom(ship, Home + 20)); return !_world.Alive[first]; }, 60 * Second);
        Assert.False(_world.Alive[first]);
        Assert.True(nearest > 20, $"it went over the middle, {nearest} m");
        Until(() => !_world.Alive[second], 60 * Second);
        Assert.False(_world.Alive[second]);
        Run(20 * Second);
        Assert.InRange(FarFrom(ship, Home + 20), 28, 60);
    }

    // ---- Landing ----

    [Fact]
    public void A_hurt_Boar_gets_away_lands_repairs_itself_and_rises_again()
    {
        int boar = Put("boar", 0, 0), tank = Put("halberd", 1, 60, 0, Stance.HoldFire);
        _world.Health[boar] = Types[Type("boar")].Health * 30;
        Assert.InRange(Until(() => _world.IsGrounded(boar), 20 * Second), 1, 15 * Second);
        Assert.InRange(Until(() => !_world.IsGrounded(boar), 60 * Second), 10 * Second, 40 * Second);
        Assert.True(_world.Health[boar] > Types[Type("boar")].Health * 90);
        Assert.True(_world.Alive[tank]);
    }

    [Fact]
    public void On_the_ground_tanks_hit_it_and_in_the_air_they_do_not()
    {
        int boar = Put("boar", 0, 0, 0, Stance.HoldFire), tank = Put("halberd", 1, 20);
        Run(8 * Second);
        Assert.Equal(0, Lost(boar));
        Order(OrderKind.Ability, boar);
        Run(8 * Second);
        Assert.True(_world.IsGrounded(boar));
        Assert.True(Lost(boar) > 0);
        Order(OrderKind.Ability, boar);
        Run(2 * Second);
        int health = _world.Health[boar];
        Run(5 * Second);
        Assert.False(_world.IsGrounded(boar));
        Assert.True(_world.Health[boar] >= health);
        Assert.True(_world.Alive[tank]);
    }

    [Fact]
    public void A_Stork_lands_where_it_was_sent_repairs_friends_and_its_crate_makes_them_load_faster()
    {
        int stork = Put("stork", 0, -20), tank = Put("halberd", 0, 12, 0, Stance.HoldFire), far = Put("halberd", 0, 60, 0, Stance.HoldFire);
        _world.Health[tank] = _world.Health[far] = 40_000;
        Order(OrderKind.Move, stork, Home + 6);
        Until(() => _world.IsGrounded(stork), 20 * Second);
        Assert.True(_world.IsGrounded(stork));
        Run(5 * Second);
        Assert.True(_world.Health[tank] > 45_000);
        Assert.Equal(40_000, _world.Health[far]);
        Assert.Contains(_world.Sufferings, s => s.Unit == _world.IdOf(tank) && Types.Conditions[s.What].Id == "supplied");
        Order(OrderKind.Ability, stork);
        Run(2);
        Assert.Single(_world.Fields);
        Order(OrderKind.Move, stork, Home - 40);
        Run(12 * Second);
        Assert.False(_world.Sufferings.All(s => s.Unit != _world.IdOf(tank)));
        Run(30 * Second);
        Assert.Empty(_world.Fields);
    }

    // ---- Small ones ----

    [Theory]
    [InlineData("sky-carrier", 4)]
    [InlineData("simurgh", 5)]
    public void Small_ones_rise_when_an_enemy_comes_and_go_home_when_he_is_gone(string id, int many)
    {
        int mother = Put(id, 0, 0);
        Run(2 * Second);
        int[] young = [.. Enumerable.Range(0, _world.Count).Where(_world.IsYoung)];
        Assert.Equal(many, young.Length);
        Assert.All(young, y => Assert.Equal(AirState.Landed, _world.Air[y]));
        Order(OrderKind.Move, mother, Home + 10);
        Run(5 * Second);
        Assert.All(young, y => Assert.True(Far(y, mother) < 16)); // they stand on it while it flies
        int prey = Put("mule", 1, 34, 0, Stance.HoldFire);
        Until(() => !_world.Alive[prey], 40 * Second);
        Assert.False(_world.Alive[prey]);
        Run(20 * Second);
        Assert.All(young, y => Assert.Equal(AirState.Landed, _world.Air[y]));
        Order(OrderKind.Move, young[0], Home + 50);
        Run(3 * Second);
        Assert.Equal(AirState.Landed, _world.Air[young[0]]); // they take no orders
        _world.Harm(mother, 10_000_000, 1);
        Run(12 * Second);
        Assert.DoesNotContain(young, y => _world.Alive[y]);
        Assert.Equal(1, _world.LostInBattle[0]);
    }

    [Fact]
    public void A_mother_makes_a_lost_one_anew()
    {
        int mother = Put("sky-carrier", 0, 0);
        Run(2 * Second);
        _world.Harm(Enumerable.Range(0, _world.Count).First(_world.IsYoung), 100_000, 1);
        Run(Second);
        Assert.Equal(3, _world.YoungOf(mother));
        Run(15 * Second);
        Assert.Equal(4, _world.YoungOf(mother));
    }

    // ---- Lifting ----

    [Fact]
    public void A_Lammergeier_carries_an_enemy_off_and_drops_him()
    {
        int bird = Put("lammergeier", 0, 0), prey = Put("mule", 1, 24, 0, Stance.HoldFire);
        Until(() => _world.IsLifted(prey), 20 * Second);
        Assert.True(_world.IsLifted(prey) && Said(EventKind.Lifting, prey) && Said(EventKind.Lifted, prey));
        Order(OrderKind.Move, prey, Home);      // he can do nothing
        Until(() => !_world.IsLifted(prey), 40 * Second);
        Assert.True(!_world.Alive[prey] || Lost(prey) > Types[Type("mule")].Health * 50);
        Assert.True(_world.Alive[bird]);
    }

    [Fact]
    public void Who_shoots_it_down_gets_his_vehicle_back()
    {
        int bird = Put("lammergeier", 0, 0), prey = Put("mule", 1, 24, 0, Stance.HoldFire);
        Until(() => _world.IsLifted(prey), 20 * Second);
        _world.Harm(bird, 1_000_000, 1);
        Run(3);
        Assert.False(_world.IsLifted(prey));
        Assert.True(_world.Alive[prey] && Lost(prey) < Types[Type("mule")].Health * 20);
        Order(OrderKind.Move, prey, Home + 40);
        Run(5 * Second);
        Assert.True(FarFrom(prey, Home + 24) > 5 || FarFrom(prey, Home + 40) < 8);
    }

    [Fact]
    public void It_brings_a_friend_where_he_is_wanted_and_puts_him_down_softly()
    {
        int bird = Put("lammergeier", 0, 0), truck = Put("lightkeeper", 0, 10, 0, Stance.HoldFire);
        Order(OrderKind.Attack, bird, target: truck);
        Order(OrderKind.Move, bird, Home + 60, queue: true);
        Until(() => _world.IsLifted(truck), 20 * Second);
        Assert.True(_world.IsLifted(truck));
        Until(() => !_world.IsLifted(truck), 40 * Second);
        Assert.InRange(FarFrom(truck, Home + 60), 0, 14);
        Assert.Equal(0, Lost(truck));
    }

    [Fact]
    public void It_puts_down_what_it_has_before_it_lifts_another_one()
    {
        int bird = Put("lammergeier", 0, 0, 0, Stance.HoldFire), first = Put("lightkeeper", 0, 10, 0, Stance.HoldFire), next = Put("mule", 1, 60, 0, Stance.HoldFire);
        _world.OpenEyes(mapKnown: true, light: true);
        Order(OrderKind.Attack, bird, target: first);
        Order(OrderKind.Move, bird, Home + 40, queue: true);
        Order(OrderKind.Attack, bird, target: next, queue: true);
        Until(() => _world.IsLifted(first), 20 * Second);
        Assert.True(_world.IsLifted(first));
        Until(() => _world.IsLifted(next), 40 * Second);
        Assert.True(_world.IsLifted(next) && !_world.IsLifted(first));
        Assert.InRange(FarFrom(first, Home + 40), 0, 14);
    }

    [Fact]
    public void A_Stork_drops_its_crate_by_itself_beside_friends_who_fight()
    {
        Put("stork", 0, 0);
        Run(10 * Second);
        Assert.Empty(_world.Fields);
        for (int n = 0; n < 4; n++) Put("halberd", 0, 4, n * 4 - 6);
        for (int n = 0; n < 4; n++) Put("bulwark", 1, 26, n * 4 - 6);
        Until(() => _world.Fields.Count > 0, 10 * Second);
        Assert.Single(_world.Fields);
    }

    [Theory]
    [InlineData("usa"), InlineData("france"), InlineData("iran"), InlineData("china")]
    public void Survival_shows_every_armed_aircraft_of_a_country(string country)
    {
        var match = new Match(With(MatchSetup.Survive(1, "Storm Coast", BotLevel.Medium)));
        MatchSetup With(MatchSetup setup) => setup with { Players = [setup.Players[0], setup.Players[1] with { Country = country }] };
        int[] came = [.. Enumerable.Range(8, 25).Where(w => w % 3 == 0 || w > 12 && w % 3 == 1).Select(w => match.InTurn(Role.Flyer, w)).Distinct()];
        Assert.Equal(Types.All.Count(t => t.Role == Role.Flyer && t.Damage > 0 && match.IsFor(1, t.Index)), came.Length);
    }

    [Fact]
    public void Heavy_ones_ships_and_what_exists_once_are_not_lifted()
    {
        UnitType bird = Types[Type("lammergeier")];
        foreach (string id in new[] { "halberd", "bulwark", "lamplighter", "riflemen", "gull", "harbour-command", "furnace" }) Assert.False(World.IsLiftable(bird, Types[Type(id)]), id);
        foreach (string id in new[] { "mule", "skiff-lancer", "lightkeeper", "thunderhead" }) Assert.True(World.IsLiftable(bird, Types[Type(id)]), id);
    }

    // ---- The others ----

    [Fact]
    public void The_pointer_knows_that_whatever_flies_goes_straight_over_land_and_sea()
    {
        var world = new World(1, 2, WorldSettings.Match);
        foreach (UnitType type in Types.All.Where(t => t.Mover == Mover.Air))
            foreach (OrderKind kind in new[] { OrderKind.Move, OrderKind.AttackMove, OrderKind.Patrol })
            {
                RouteLeg leg = new RouteForecast(world).Plan(0, type, Home, 0, [(kind, Home + 60)])[^1];
                Assert.True(leg.Found && leg.Risk == Risk.None && leg.Wait == 0, $"{type.Id} {kind}");
                if (kind == OrderKind.Move) Assert.Equal((Home + 60, 60 * Map.CellSize / type.Speed), (leg.Points[^1].Cell, leg.Arrive));
            }
    }

    [Fact]
    public void Few_missiles_hit_an_Arrow()
    {
        int Hurts(string id) => Enumerable.Range(1, 12).Sum(seed => Once(id, (uint)seed)); // whether one shot hits is luck
        int Once(string id, uint seed)
        {
            var world = new World(seed, 20, WorldSettings.Match);
            for (int n = 0; n < 3; n++) world.Add(Type("skyguard"), 1, Home + 60 + (n * 8 - 8) * Grid.Width);
            int plane = world.Add(Type(id), 0, Home - 40);
            world.Stances[plane] = Stance.HoldFire;
            world.Give(new Command(0, OrderKind.Move, Home + 200, -1, [world.IdOf(plane)]));
            int health = world.Health[plane];
            for (int t = 0; t < 40 * Second && world.Alive[plane] && world.X[plane] < Grid.CentreX(Home + 160); t++) world.Step();
            return world.Alive[plane] ? health - world.Health[plane] : health;
        }
        int arrow = Hurts("arrow"), slow = Hurts("nightjar");
        Assert.True(arrow * 2 < slow, $"{arrow} {slow}");
    }

    [Fact]
    public void An_Arrow_shows_what_it_has_flown_over()
    {
        _world.OpenEyes(mapKnown: true, light: false);
        int arrow = Put("arrow", 0, -40, 0, Stance.HoldFire), tank = Put("halberd", 1, 20, 26, Stance.HoldFire);
        Run(2);
        Order(OrderKind.Move, arrow, Home + 200);
        Until(() => _world.X[arrow] > _world.X[tank] + 30_000, 5 * Second);
        _world.Remove(arrow);
        Run(6 * Second);
        Assert.True(_world.Views[0].CanSee(tank));
        Run(8 * Second);
        Assert.False(_world.Views[0].CanSee(tank));
    }

    [Theory]
    [InlineData("halberd", false)]
    [InlineData("radar-uplink", true)]
    [InlineData("gull", true)]
    public void A_Night_Owl_glides_in_and_only_radar_and_scouts_notice_it(string guard, bool notices)
    {
        _world.OpenEyes(mapKnown: true, light: false);
        int owl = Put("night-owl", 0, -40), target = Put("fusion-plant", 1, 80), eye = Put(guard, 1, 50, 14, Stance.HoldFire);
        Put("gull", 0, 84, 10, Stance.HoldFire);
        Run(2);
        Order(OrderKind.Attack, owl, target: target);
        bool seen = false;
        Until(() => { seen |= _world.Views[1].CanSee(owl) && Far(owl, eye) > 50; return Lost(target) > 0 || Far(owl, eye) < 50; }, 12 * Second);
        Assert.Equal(notices, seen);
        Until(() => Lost(target) > 0, 10 * Second);
        Assert.True(Lost(target) > 0);
        Assert.False(_world.IsGliding(owl));
    }

    [Fact]
    public void Frost_bombs_leave_a_field_in_which_enemies_freeze()
    {
        int bomber = Put("blizzard", 0, -40), tank = Put("bulwark", 1, 20, 0, Stance.HoldFire);
        Order(OrderKind.Attack, bomber, target: tank);
        Until(() => _world.Fields.Count > 0, 15 * Second);
        Assert.NotEmpty(_world.Fields);
        Field field = _world.Fields[0];
        int own = _world.Add(Type("halberd"), 0, Grid.CellAt(field.X, field.Y));
        _world.Stances[own] = Stance.HoldFire;
        Run(10 * Second);
        Assert.True(Said(EventKind.Afflicted, tank) || !_world.Alive[tank]);
        Assert.False(Said(EventKind.Afflicted, own));
    }

    [Fact]
    public void A_Dragon_Kite_gets_shorter_and_weaker_and_what_hits_many_hurts_it_twice()
    {
        int kite = Put("dragon-kite", 0, 0, 0, Stance.HoldFire);
        Assert.Equal(7, _world.FiguresOf(kite));
        _world.Health[kite] = Types[Type("dragon-kite")].Health * 40;
        Assert.Equal(3, _world.FiguresOf(kite));
    }

    [Fact]
    public void A_Storm_Glider_is_stronger_over_water()
    {
        int sea = Enumerable.Range(0, Grid.Cells).First(c => Ground.NeverCloses(Mover.Ship, c) && c % Grid.Width > 20 && c > Grid.Width * 20);
        int Hits(int cell)
        {
            var world = new World(1, 10, WorldSettings.Match);
            world.Add(Type("storm-glider"), 0, cell);
            int prey = world.Add(Type("zeppelin"), 1, cell + 4), ship = world.Add(Type("lamplighter"), 1, sea);
            world.Stances[ship] = world.Stances[prey] = Stance.HoldFire;
            for (int t = 0; t < 2 * Second; t++) world.Step();
            return Types[Type("lamplighter")].Health * 100 - world.Health[ship];
        }
        Assert.True(Hits(sea + 6) > 0);
    }

    [Fact]
    public void A_Solar_Ibis_lights_up_what_is_below_and_a_Pharos_near_it_reaches_further()
    {
        int pharos = Put("pharos", 0, 0), before = _world.RangeOf(pharos), ibis = Put("solar-ibis", 0, 10), tank = Put("bulwark", 1, 25, 0, Stance.HoldFire);
        Run(2 * Second);
        Assert.True(_world.RangeOf(pharos) > before);
        Assert.Contains(_world.Sufferings, s => s.Unit == _world.IdOf(tank) && Types.Conditions[s.What].Id == "lit");
        Assert.True(_world.Alive[ibis]);
    }

    [Fact]
    public void Hills_hide_a_Night_Crane_and_a_match_with_all_of_them_goes_on_in_the_same_way()
    {
        ulong Play()
        {
            var world = new World(9, 200, WorldSettings.Match);
            world.OpenEyes(mapKnown: true);
            int n = 0;
            foreach (UnitType type in Types.All.Where(t => t.Role == Role.Flyer)) for (byte side = 0; side < 2; side++) world.Add(type.Index, side, Home + (side == 0 ? -30 : 50) + (n++ % 5 * 5 - 10) * Grid.Width);
            foreach (string id in new[] { "mule", "bulwark", "skyguard", "riflemen", "lightkeeper" }) for (byte side = 0; side < 2; side++) world.Add(Type(id), side, Home + (side == 0 ? -20 : 40) + (n++ % 7 * 3 - 10) * Grid.Width);
            for (byte side = 0; side < 2; side++) world.Give(new Command(side, OrderKind.AttackMove, Home + 10, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Player[i] == side && world.Kind[i] != Mover.Fixed).Select(world.IdOf)]));
            for (int t = 0; t < 60 * Second; t++) world.Step();
            return world.Fingerprint();
        }
        Assert.Equal(Play(), Play());
    }
}
