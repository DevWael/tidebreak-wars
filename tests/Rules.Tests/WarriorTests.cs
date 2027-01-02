using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the warriors of the big arsenal can do. Each rule hangs on the tables, so the tests take the types of the game.</summary>
public class WarriorTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly Map Ground = new();
    private static int Type(string id) => Types.Find(id);
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private readonly World _world = new(1, 80, WorldSettings.Match) { KeepEvents = true };
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Quiet(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(unit)])); return unit; }
    private int Put(string id, byte player, int right, int down = 0) => _world.Add(Type(id), player, Home + right + down * Grid.Width);
    private int Lost(int unit) => Types[_world.Type[unit]].Health * 100 - _world.Health[unit];
    private void Order(OrderKind kind, int unit, int cell, int target = -1) => _world.Give(new Command(_world.Player[unit], kind, cell, target < 0 ? -1 : _world.IdOf(target), [_world.IdOf(unit)]));

    /// <summary>Two places on dry ground with a cliff between them that is far to walk round.</summary>
    private static (int Below, int Above) Cliff(int most)
    {
        foreach (int way in new[] { -Grid.Width, Grid.Width, -1, 1 })
        for (int cell = 0; cell < Grid.Cells; cell++)
        {
            int up = cell + most / Map.CellSize * way;
            if (up < 0 || up >= Grid.Cells || way is 1 or -1 && up / Grid.Width != cell / Grid.Width || !Good(cell) || !Good(up) || Ground.Region(Mover.Foot, cell) != Ground.Region(Mover.Foot, up)) continue;
            int steps = 0;
            for (int at = cell; at != up; at += way) if (!Ground.CanStep(Mover.Foot, at, at + way)) steps++;
            if (steps == 0) continue;
            var path = new List<PathFinder.Stop>();
            if (new PathFinder(Ground).Find(0, Tread.Foot, 200, cell, up, 0, path) && path.Count > 45) return (cell, up);
        }
        throw new InvalidOperationException("The practice map has no such cliff");
        static bool Good(int cell) => Ground.CanPark(Mover.Foot, cell) && !Ground.IsClosed(Mover.Land, cell, 0);
    }

    // ---- Crossings ----

    [Theory]
    [InlineData("sky-trooper", 5)]
    [InlineData("exo-ranger", 5)]
    [InlineData("summit-guard", 25)]
    public void They_cross_a_cliff_where_others_walk_round(string id, int seconds)
    {
        (int below, int above) = Cliff(30_000);
        int other = _world.Add(Type("riflemen"), 0, below + 3), unit = _world.Add(Type(id), 0, below);
        Order(OrderKind.Move, unit, above);
        Order(OrderKind.Move, other, above + 3);
        bool crossed = false;
        int took = Until(() => { crossed |= _world.CrossingOf(unit) == Types[Type(id)].Crosses; return Ground.Between(Grid.CellAt(_world.X[unit], _world.Y[unit]), above) < 6000L * 6000; }, 60 * Second);
        Assert.True(crossed);
        Assert.InRange(took, 1, seconds * Second);
        Assert.True(Ground.Between(_world.CellOf(other), above) > 15_000L * 15_000);
        Run(3 * Second);
        Assert.Equal((Crossing.None, OrderKind.None), (_world.CrossingOf(unit), _world.Order[unit]));
    }

    [Fact]
    public void On_open_ground_nobody_jumps()
    {
        int unit = Put("sky-trooper", 0, 0);
        Order(OrderKind.Move, unit, Home + 18);
        Until(() => { Assert.Equal(Crossing.None, _world.CrossingOf(unit)); return _world.Order[unit] == OrderKind.None; }, 20 * Second);
        Assert.Equal(OrderKind.None, _world.Order[unit]);
    }

    [Fact]
    public void A_mole_goes_under_the_ground_and_nothing_hits_him_there()
    {
        int mole = Put("mole", 1, -25), guard = Put("riflemen", 0, 0, 3);
        Order(OrderKind.Move, mole, Home + 25);
        Until(() => _world.IsBelow(mole), 4 * Second);
        Assert.True(_world.IsBelow(mole));
        Until(() => _world.UpIn(mole) == 1, 40 * Second);
        Assert.Equal(0, Lost(mole));
        Assert.Equal(0, Lost(guard));
        Run(3 * Second);
        Assert.InRange(Ground.Between(_world.CellOf(mole), Home + 25), 0, 12_000L * 12_000);
        Assert.False(_world.IsBelow(mole));
    }

    [Fact]
    public void A_new_order_brings_a_mole_up_early()
    {
        int mole = Put("mole", 0, -30);
        Order(OrderKind.Move, mole, Home + 30);
        Until(() => _world.IsBelow(mole), 4 * Second);
        Run(2 * Second);
        Assert.True(_world.UpIn(mole) > 10 * Second);
        Order(OrderKind.None, mole, -1);
        Run(2);
        Assert.InRange(_world.UpIn(mole), 1, 5 * Second);
    }

    // ---- Taking over ----

    [Fact]
    public void A_mesmer_leads_a_tank_until_he_falls_and_it_keeps_its_id()
    {
        int mesmer = Put("mesmer", 1, 0), tank = Quiet(Put("halberd", 0, 20)), id = _world.IdOf(tank);
        Until(() => _world.IsCharmed(tank), 6 * Second);
        Assert.Equal((1, 1, 0, mesmer), (_world.Player[tank], _world.Team[tank], _world.NativeOf(tank), _world.CharmerOf(tank)));
        Assert.Contains(_world.Events, e => e.Kind == EventKind.Charming && e.Unit == tank);
        Assert.Contains(_world.Events, e => e.Kind == EventKind.Charmed && e.Unit == tank && e.Other == mesmer);
        // Its own player cannot give it orders now, the other one can.
        _world.Give(new Command(0, OrderKind.Move, Home + 40, -1, [id]));
        Run(3);
        Assert.Equal(OrderKind.None, _world.Order[tank]);
        _world.Remove(mesmer, EventKind.Destroyed);
        Run(2);
        Assert.Equal((0, 0, id, false), (_world.Player[tank], _world.Team[tank], _world.IdOf(tank), _world.IsCharmed(tank)));
        // Nobody takes it again at once.
        int second = Put("mesmer", 1, 0, 4);
        Run(5 * Second);
        Assert.Equal(-1, _world.LureOf(second));
    }

    [Fact]
    public void Who_goes_too_far_from_the_mesmer_is_free()
    {
        int mesmer = Put("mesmer", 1, -15), tank = Quiet(Put("halberd", 0, 5));
        Until(() => _world.IsCharmed(tank), 6 * Second);
        Order(OrderKind.Move, tank, Home + 50);
        Until(() => !_world.IsCharmed(tank), 40 * Second);
        Assert.Equal(0, _world.Player[tank]);
        Assert.True(_world.Alive[mesmer]);
    }

    [Fact]
    public void A_hit_breaks_his_look()
    {
        int mesmer = Put("mesmer", 1, 0), tank = Quiet(Put("halberd", 0, 20));
        Until(() => _world.LuredOf(mesmer) > 500, 6 * Second);
        _world.Harm(mesmer, 100, 0);
        Run(2);
        Assert.InRange(_world.LuredOf(mesmer), 0, 100);
        Assert.False(_world.IsCharmed(tank));
    }

    [Fact]
    public void Nobody_takes_buildings_drones_jets_or_another_mesmer_and_the_falconer_only_drones()
    {
        UnitType mesmer = Types[Type("mesmer")], falconer = Types[Type("falconer")];
        foreach (string id in new[] { "harbour-command", "sentinel-turret", "gull", "shrike", "kestrel", "illusionist", "mesmer" }) Assert.False(World.IsCharmable(mesmer, Types[Type(id)]), id);
        foreach (string id in new[] { "halberd", "riflemen", "lamplighter", "skiff-lancer" }) Assert.True(World.IsCharmable(mesmer, Types[Type(id)]), id);
        Assert.Equal(["gull", "hornets", "shrike", "sparrow"], Types.All.Where(t => World.IsCharmable(falconer, t)).Select(t => t.Id).Order());
    }

    [Fact]
    public void A_falconer_calls_a_drone_and_goes_on_shooting()
    {
        int falconer = Put("falconer", 1, 0), drone = Quiet(Put("shrike", 0, 20));
        Until(() => _world.IsCharmed(drone) || !_world.Alive[drone], 6 * Second);
        Assert.True(_world.Alive[drone] ? _world.Player[drone] == 1 && _world.CharmerOf(drone) == falconer : Lost(drone) > 0);
    }

    // ---- Copies ----

    [Fact]
    public void Copies_draw_fire_hurt_nobody_and_are_gone_at_once_under_a_big_weapon()
    {
        int magician = Put("illusionist", 0, 0), tank = Put("halberd", 0, 4), foe = Quiet(Put("bulwark", 1, 26));
        Order(OrderKind.Ability, magician, -1);
        Run(2);
        int[] copies = [.. Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.IsCopy(i))];
        Assert.Equal(3, copies.Length);
        Assert.All(copies, i => Assert.Equal(_world.Type[tank], _world.Type[i]));
        // They shoot, and it does no harm.
        _world.Remove(tank, EventKind.Destroyed);
        Run(Second);
        int before = Lost(foe);
        _world.Events.Clear();
        Until(() => _world.Events.Any(e => e.Kind == EventKind.Shot && copies.Contains(e.Unit)), 5 * Second);
        Run(2 * Second);
        Assert.Contains(_world.Events, e => e.Kind == EventKind.Shot && copies.Contains(e.Unit));
        Assert.Equal(before, Lost(foe));
        int lost = _world.LostInBattle[0];
        _world.Harm(copies[0], 1, 1); // a big weapon ends it at once
        Run(1);
        Assert.False(_world.Alive[copies[0]]);
        Assert.Contains(_world.Events, e => e.Kind == EventKind.CopyGone && e.Unit == copies[0]);
        Assert.Equal(lost, _world.LostInBattle[0]);
        Run(26 * Second);
        Assert.All(copies, i => Assert.False(_world.Alive[i] && _world.IsCopy(i)));
    }

    [Fact]
    public void A_bullet_does_not_end_a_copy_but_half_of_its_health_does()
    {
        int magician = Put("illusionist", 0, 0), tank = Put("halberd", 0, 4);
        Order(OrderKind.Ability, magician, -1);
        Run(2);
        int copy = Enumerable.Range(0, _world.Count).First(i => _world.IsCopy(i)), full = _world.Health[copy], id = _world.IdOf(copy), least = full;
        int foe = Put("bulwark", 1, 24);
        Order(OrderKind.Attack, foe, -1, copy);
        for (int n = 0; n < 24 * Second && _world.SlotOf(id) >= 0 && _world.Alive[copy]; n++) { least = _world.Health[copy]; Run(1); }
        Assert.InRange(least, full / 2, full - 1);      // it was hit, and stood
        Assert.False(_world.Alive[copy]);
        Assert.True(_world.Tick < 22 * Second);         // and not because its time was up
    }

    [Fact]
    public void Copies_go_with_the_one_they_look_like_and_a_sweep_ends_them()
    {
        int magician = Put("illusionist", 0, 0), tank = Put("halberd", 0, 4);
        Order(OrderKind.Ability, magician, -1);
        Run(2);
        int copy = Enumerable.Range(0, _world.Count).First(i => _world.IsCopy(i)), x = _world.X[copy];
        Order(OrderKind.Move, tank, Home + 30);
        Run(4 * Second);
        Assert.True(_world.X[copy] > x + 10_000);
        int drone = Put("gull", 1, 25);
        Order(OrderKind.Ability, drone, -1);
        Run(12);
        Assert.False(_world.Alive[copy]);
    }

    [Fact]
    public void A_copy_holds_no_vent_and_does_not_count_for_the_army()
    {
        var match = new Match(Today.Bases(1).With("usa", "iran"));
        World world = match.World;
        for (int t = 0; t < 3; t++) match.Step();
        int supply = match.Players[0].Supply, size = match.ArmySize(0), home = Today.Home(0, Mover.Land);
        int magician = world.Add(Type("illusionist"), 0, home + 20), tank = world.Add(Type("halberd"), 0, home + 25);
        match.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(magician)]));
        for (int t = 0; t < 5; t++) match.Step();
        int copy = Enumerable.Range(0, world.Count).First(i => world.IsCopy(i));
        Assert.Equal((supply + 3, size + 2), (match.Players[0].Supply, match.ArmySize(0)));
        Assert.Equal((false, true), (world.Holds(copy), world.Holds(tank)));
    }

    // ---- Storm, drums, shield, ice, and the small ones ----

    [Fact]
    public void A_storm_hides_friends_from_afar_and_slows_enemies_inside()
    {
        var match = new Match(Today.Bases(1).With("usa", "egypt"));
        World world = match.World;
        int home = Today.Home(1, Mover.Land);
        int magician = world.Add(Type("sand-conjurer"), 1, home), tank = world.Add(Type("bulwark"), 1, home + 6), watcher = world.Add(Type("riflemen"), 0, home + 22), inside = world.Add(Type("halberd"), 0, home + 11);
        foreach (int i in new[] { magician, tank, watcher, inside }) world.Stances[i] = Stance.HoldFire;
        for (int t = 0; t < 4; t++) match.Step();
        Assert.True(world.Views[0].CanSee(tank));
        match.Give(new Command(1, OrderKind.Ability, -1, -1, [world.IdOf(magician)]));
        for (int t = 0; t < 30; t++) match.Step();
        Assert.True(world.IsVeiled(tank));
        Assert.Equal((40, 0), (world.DragOf(inside), world.DragOf(tank)));
        world.Remove(inside);
        for (int t = 0; t < 30; t++) match.Step();
        Assert.False(world.Views[0].CanSee(tank));
        for (int t = 0; t < 20 * Second; t++) match.Step();
        Assert.False(world.IsVeiled(tank));
    }

    [Fact]
    public void Drums_make_friends_near_them_faster()
    {
        Put("thunder-drummer", 1, 0);
        int near = Put("bulwark", 1, 8), far = Put("bulwark", 1, 30), foe = Quiet(Put("halberd", 0, -9));
        Run(12);
        Assert.Equal((25, 0, 0), (_world.HasteOf(near), _world.HasteOf(far), _world.HasteOf(foe)));
        Assert.True(_world.Alive[foe]);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(26, false)]
    public void A_shield_covers_who_stands_behind_it(int side, bool covered)
    {
        // The gun stands before the shield, or to the side of it.
        int bearer = Quiet(Put("shield-bearer", 0, 0)), men = Quiet(Put("riflemen", 0, -4)), before = Quiet(Put("bulwark", 1, 18));
        int gun = side == 0 ? before : Put("halberd", 1, -4, side);
        Run(2 * Second);
        int shots = 0;
        _world.Events.Clear();
        Order(OrderKind.Attack, gun, -1, men);
        Until(() => (shots = _world.Events.Count(e => e.Kind == EventKind.Impact)) > 0, 8 * Second);
        Run(1);
        int full = Types.Blow(_world.Type[gun], _world.Type[men]);
        Assert.True(Lost(men) > 0);
        Assert.Equal(covered, Lost(men) < full * 60 / 100);
        Assert.True(_world.Alive[bearer]);
    }

    [Fact]
    public void A_frost_walker_walks_over_the_sea_and_shoots_there()
    {
        int sea = Enumerable.Range(0, Grid.Cells).First(c => Ground.EverOpen(Mover.Ship, c) && !Ground.EverOpen(Mover.Land, c) && Ground.CanPark(Mover.Foot, c) && Ground.CanPark(Mover.Foot, c + 12) && Ground.Region(Mover.Foot, c) == Ground.Region(Mover.Foot, c + 12));
        int walker = _world.Add(Type("frost-walker"), 0, sea), men = _world.Add(Type("riflemen"), 0, sea + 2 * Grid.Width);
        Assert.Equal((false, true), (_world.IsSwimming(walker), _world.IsSwimming(men)));
        int x = _world.X[walker];
        Order(OrderKind.Move, walker, sea + 12);
        Run(4 * Second);
        Assert.True(_world.X[walker] - x > 11_000);
        // Water is no danger to him: he stays where he was sent.
        Run(12 * Second);
        Assert.Equal(OrderKind.None, _world.Order[walker]);
        Assert.InRange(Ground.Between(_world.CellOf(walker), sea + 12), 0, 5000L * 5000);
    }

    [Fact]
    public void A_sniper_who_lies_still_is_only_seen_from_near()
    {
        var match = new Match(Today.Bases(1).With("usa", "iran"));
        World world = match.World;
        int home = world.Map.Front(1), sniper = world.Add(Type("longshot"), 0, home);
        world.Stances[sniper] = Stance.HoldFire;
        int watcher = world.Add(Type("conscripts"), 1, home + 20);
        world.Stances[watcher] = Stance.HoldFire;
        for (int t = 0; t < 10; t++) match.Step();
        bool atFirst = world.Views[1].FoundWithin(sniper) == int.MaxValue;
        for (int t = 0; t < 4 * Second; t++) match.Step();
        Assert.True(atFirst);
        Assert.Equal(20_000, world.Views[1].FoundWithin(sniper));
    }

    [Fact]
    public void No_tank_drives_over_a_volt_trooper_and_he_stops_it()
    {
        int volt = Put("volt-trooper", 1, 0), tank = Quiet(Put("halberd", 0, 12));
        bool stopped = false;
        Until(() => stopped |= _world.IsStunned(tank), 5 * Second);
        Assert.True(stopped);
        int second = Quiet(Put("halberd", 0, -12));
        Order(OrderKind.Move, second, Home + 12);
        Run(6 * Second);
        Assert.Equal(0, Lost(volt));
    }

    [Fact]
    public void Flames_get_behind_cover_and_a_marked_one_takes_more()
    {
        int stoker = Put("stoker", 1, 0), men = Quiet(Put("riflemen", 0, 8));
        Order(OrderKind.Ability, men, -1); // it digs in
        Run(3 * Second);
        Assert.True(!_world.Alive[men] || Lost(men) > 0);
        Assert.True(_world.Alive[stoker]);
        int tank = Quiet(Put("halberd", 0, 0, 30)), gun = Quiet(Put("bulwark", 1, 20, 30));
        _world.Afflict(tank, Types.Conditions.First(c => c.Id == "marked"), 1);
        Run(1);
        Order(OrderKind.Attack, gun, -1, tank);
        Until(() => Lost(tank) > 0, 6 * Second);
        Run(Second);
        Assert.True(Lost(tank) >= Types.Blow(_world.Type[gun], _world.Type[tank]) * 120 / 100, $"{Lost(tank)}");
    }

    [Fact]
    public void Riders_never_stop_to_shoot()
    {
        int rider = Put("wind-rider", 0, -25), foe = Quiet(Put("bulwark", 1, 0, 6));
        Order(OrderKind.AttackMove, rider, Home + 25);
        int x = _world.X[rider], stood = 0;
        Until(() => { if (_world.X[rider] - x < 100) stood++; x = _world.X[rider]; return _world.X[rider] > Grid.CentreX(Home + 20); }, 20 * Second);
        Assert.True(_world.X[rider] > Grid.CentreX(Home + 20));
        Assert.InRange(stood, 0, 25);
        Assert.True(Lost(foe) > 0);
    }

    [Fact]
    public void A_volt_trooper_charges_a_storm_coil()
    {
        int coil = Put("storm-coil", 1, 0), reach = _world.RangeOf(coil);
        Put("volt-trooper", 1, 5);
        Run(12);
        Assert.True(_world.RangeOf(coil) > reach && _world.BondOf(coil) is { Power: true, Damage: > 0 });
    }

    [Fact]
    public void Every_country_has_one_warrior_of_its_own_and_everybody_can_read_what_beats_it()
    {
        foreach (Country country in Country.All) Assert.Single(Types.All, t => t.Role == Role.Warrior && t.Army == country.Id);
        foreach (UnitType type in Types.All.Where(t => t.Role == Role.Warrior))
        {
            Assert.All(new[] { type.Job, type.Weak + type.CannotAttack }, text => Assert.False(text == "", type.Id));
            Assert.True(type.Damage > 0 || type.Helps, type.Id);
        }
        var match = new Match(Today.Bases(1).With("germany", "iran"));
        foreach (string id in new[] { "longshot", "sky-trooper", "illusionist", "shield-bearer", "riflemen" }) Assert.True(match.IsFor(0, Type(id)) && !match.IsFor(1, Type(id)), id);
        foreach (string id in new[] { "volt-trooper", "stoker", "mesmer", "falconer", "conscripts" }) Assert.True(match.IsFor(1, Type(id)) && !match.IsFor(0, Type(id)), id);
    }

    // ---- What a second reader found ----

    [Fact]
    public void Who_is_taken_over_loses_the_one_he_leads()
    {
        int falconer = Put("falconer", 0, 0), drone = _world.Add(Type("hornets"), 1, Home + 14);
        Quiet(drone);
        Until(() => _world.CharmerOf(drone) == falconer, 10 * Second);
        Assert.Equal(falconer, _world.CharmerOf(drone));
        Quiet(falconer);
        Quiet(drone);
        int mesmer = Put("mesmer", 1, 14);
        Until(() => _world.CharmerOf(falconer) == mesmer, 10 * Second);
        Assert.Equal((mesmer, -1, (byte)1), (_world.CharmerOf(falconer), _world.CharmerOf(drone), _world.Player[drone]));
    }

    [Fact]
    public void A_mole_walks_into_a_tunnel_and_comes_out_at_its_other_end()
    {
        int near = Put("tunnel-gun", 0, -20), far = Put("tunnel-gun", 0, 30), mole = Put("mole", 0, -36);
        Order(OrderKind.Move, mole, _world.CellOf(near));
        Run(2);
        bool dug = false;
        Until(() => { dug |= _world.IsBelow(mole); return _world.Order[mole] == OrderKind.None; }, 40 * Second);
        Run(Second);
        Assert.False(dug);
        Assert.True(_world.Order[mole] == OrderKind.None, $"x {_world.X[mole] - _world.X[near]} y {_world.Y[mole] - _world.Y[near]} moving {_world.IsMoving(mole)}");
        Assert.True(Ground.Between(_world.CellOf(mole), _world.CellOf(far)) < 25_000L * 25_000);
    }

    [Fact]
    public void Of_all_that_hides_somebody_the_best_counts()
    {
        var match = new Match(Today.Bases(1).With("usa", "iran"));
        World world = match.World;
        int sniper = world.Add(Type("longshot"), 0, world.Map.Front(0));
        world.Stances[sniper] = Stance.HoldFire;
        for (int n = 0; n < 3 * Second; n++) world.Step();
        Assert.True(world.IsLying(sniper));
        Assert.Equal(20_000, world.Views[1].FoundWithin(sniper));
        world.Storms.Add(new Storm(world.X[sniper], world.Y[sniper], 20_000, world.Tick, world.Tick + Second, 0, 0));
        Assert.Equal(World.StormSight, world.Views[1].FoundWithin(sniper));
    }

    [Fact]
    public void A_strike_does_not_reach_who_is_under_the_ground_and_a_copy_leaves_no_wreck()
    {
        int mole = Put("mole", 0, -25);
        Order(OrderKind.Move, mole, Home + 25);
        Until(() => _world.IsBelow(mole), 4 * Second);
        _world.Harm(mole, 1_000_000);
        Assert.Equal(0, Lost(mole));
        int artist = Put("illusionist", 1, 0, 6);
        Put("halberd", 1, 6, 6);
        _world.Give(new Command(1, OrderKind.Ability, -1, -1, [_world.IdOf(artist)]));
        Run(4);
        int copy = Enumerable.Range(0, _world.Count).First(i => _world.Alive[i] && _world.IsCopy(i));
        int lost = _world.Lost.Count, fallen = _world.LostInBattle[1];
        _world.Remove(copy, EventKind.Destroyed);
        Assert.Equal((lost, fallen), (_world.Lost.Count, _world.LostInBattle[1]));
    }
}
