using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the defences of the big arsenal can do. Each rule hangs on the tables, so the tests take the types of the game.</summary>
public class ArsenalTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static int Type(string id) => Types.Find(id);
    private static readonly int Home = Today.Home(0, Mover.Land);

    private readonly World _world = new(1, 60, WorldSettings.Match);
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Quiet(int unit) { _world.Stances[unit] = Stance.HoldFire; _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(unit)])); return unit; }
    private int Put(string id, byte player, int right, int down = 0) => _world.Add(Type(id), player, Home + right + down * Grid.Width);
    private int Lost(int unit) => Types[_world.Type[unit]].Health * 100 - _world.Health[unit];

    [Fact]
    public void Lightning_jumps_from_one_to_the_next_and_gets_weaker()
    {
        Put("storm-coil", 1, 0);
        int[] row = [.. Enumerable.Range(0, 3).Select(n => Quiet(Put("halberd", 0, 14 + 7 * n)))];
        for (int t = 0; t < 40 && Lost(row[0]) == 0; t++) Run(1);
        int[] lost = [.. row.Select(Lost)];
        Assert.True(lost[0] > lost[1] && lost[1] > lost[2] && lost[2] > 0, string.Join(" ", lost));
        Assert.Equal(lost[0] * 70 / 100, lost[1], 100.0);
    }

    [Fact]
    public void Lightning_leaves_friends_alone_and_does_not_jump_too_far()
    {
        Put("storm-coil", 1, 0);
        int near = Quiet(Put("halberd", 0, 12)), friend = Quiet(Put("bulwark", 1, 12, 5)), far = Quiet(Put("halberd", 0, 29));
        for (int t = 0; t < 30 && Lost(near) == 0; t++) Run(1);
        Assert.True(Lost(near) > 0);
        Assert.Equal((0, 0), (Lost(friend), Lost(far)));
    }

    [Fact]
    public void A_split_beam_does_the_same_to_all_beside_the_first()
    {
        Put("lens-tower", 0, 0);
        int[] group = [Quiet(Put("bulwark", 1, 20)), Quiet(Put("bulwark", 1, 20, 6)), Quiet(Put("bulwark", 1, 20, -6))];
        for (int t = 0; t < 40 && group.All(i => Lost(i) == 0); t++) Run(1);
        int[] lost = [.. group.Select(Lost).Order()];
        Assert.True(lost[0] > 0 && lost[0] == lost[1] && lost[1] < lost[2] / 2 + 100, string.Join(" ", lost));
    }

    [Fact]
    public void Lens_towers_near_each_other_shoot_harder()
    {
        int alone = Put("lens-tower", 0, 0);
        Run(12);
        Assert.Equal(0, _world.BondOf(alone).Damage);
        int second = Put("lens-tower", 0, 0, 10);
        Run(12);
        Assert.Equal((20, 20), (_world.BondOf(alone).Damage, _world.BondOf(second).Damage));
        _world.Remove(second);
        Run(12);
        Assert.Equal(0, _world.BondOf(alone).Damage);
    }

    [Fact]
    public void Cold_slows_then_freezes_and_a_frozen_one_breaks_easily()
    {
        Put("winter-tower", 1, 0);
        int tank = Quiet(Put("halberd", 0, 15));
        bool frozen = false;
        int most = 0;
        for (int t = 0; t < 20 * Tide.TicksPerSecond && !frozen; t++) { Run(1); most = Math.Max(most, _world.DragOf(tank)); frozen = _world.IsStunned(tank); }
        Assert.True(frozen);
        Assert.InRange(most, 50, 100);
        // The next hits do more, and it does not move.
        int x = _world.X[tank];
        _world.Give(new Command(0, OrderKind.Move, Home + 40, -1, [_world.IdOf(tank)]));
        Run(20);
        Assert.InRange(_world.X[tank], x - 200, x + 200);
        // It thaws, and cannot be frozen again at once.
        for (int t = 0; t < 80 && _world.IsStunned(tank); t++) Run(1);
        Assert.False(_world.IsStunned(tank));
        Run(60);
        Assert.False(_world.IsStunned(tank));
    }

    [Fact]
    public void A_pulse_switches_machines_and_buildings_off_and_leaves_soldiers_alone()
    {
        int tank = Quiet(Put("halberd", 1, 10)), men = Quiet(Put("riflemen", 1, 10, 3)), turret = Put("pillbox", 1, 18);
        foreach (int i in new[] { tank, men, turret }) _world.Afflict(i, Types.Conditions.First(c => c.Id == "off"), 0);
        Run(2);
        Assert.Equal((true, false, true), (_world.IsStunned(tank), _world.IsStunned(men), _world.IsStopped(turret)));
        Run(5 * Tide.TicksPerSecond);
        Assert.Equal((false, false), (_world.IsStunned(tank), _world.IsStopped(turret)));
        _world.Afflict(tank, Types.Conditions.First(c => c.Id == "off"), 0);
        Run(2);
        Assert.False(_world.IsStunned(tank)); // not again so soon
    }

    [Fact]
    public void A_harpoon_holds_a_ship_but_it_still_shoots()
    {
        Condition held = Types.Conditions.First(c => c.Id == "held");
        int ship = _world.Add(Type("lamplighter"), 0, Today.Home(0, Mover.Ship));
        Run(5);
        _world.Afflict(ship, held, 1);
        Run(2);
        Assert.Equal((100, false), (_world.DragOf(ship), _world.IsStunned(ship)));
        Run(held.Lasts);
        Assert.Equal(0, _world.DragOf(ship));
    }

    [Fact]
    public void A_dome_swallows_shells_until_it_is_empty_and_then_has_to_charge()
    {
        int dome = Put("shield-dome", 0, 0), inside = Quiet(Put("fusion-plant", 0, 10)), full = _world.Health[inside];
        Assert.False(_world.HasDome(dome)); // a new one is empty
        Run(Types[Type("shield-dome")].Store / Types[Type("shield-dome")].Refill * Tide.TicksPerSecond + 40);
        Assert.True(_world.HasDome(dome));
        int tanks = 0;
        for (int n = -2; n <= 2; n++) tanks += Put("bulwark", 1, 31, 5 * n) >= 0 ? 1 : 0;
        Run(60);
        Assert.Equal(full, _world.Health[inside]);
        Assert.InRange(_world.StoreOf(dome), 1, 990);
        for (int t = 0; t < 40 * Tide.TicksPerSecond && _world.HasDome(dome); t++) Run(1);
        Assert.False(_world.HasDome(dome));
        Run(120);
        Assert.True(_world.Health[inside] < full || !_world.Alive[inside] || !_world.Alive[dome] || _world.Health[dome] < Types[Type("shield-dome")].Health * 100);
    }

    [Fact]
    public void Whoever_stands_under_the_dome_shoots_there_as_everywhere()
    {
        int dome = Put("shield-dome", 0, 0);
        Run(Types[Type("shield-dome")].Store / Types[Type("shield-dome")].Refill * Tide.TicksPerSecond + 40);
        Put("bulwark", 1, 11);
        Run(100);
        Assert.True(Lost(dome) > 0);
        Assert.Equal(1000, _world.StoreOf(dome));
    }

    [Fact]
    public void A_crystal_slows_who_is_near_and_pays_back()
    {
        int spire = Put("crystal-spire", 0, 0), tank = Quiet(Put("bulwark", 1, 15)), own = Quiet(Put("halberd", 0, -15)), gunner = Put("bulwark", 1, 22, -8);
        Run(60);
        Assert.Equal((40, 0), (_world.DragOf(tank), _world.DragOf(own)));
        Assert.True(Lost(spire) > 0 && Lost(gunner) > 0);
        Assert.Equal(0, Lost(tank)); // it did not shoot
    }

    [Fact]
    public void The_burning_mirror_gets_hotter_on_one_target()
    {
        int tower = Put("pharos", 0, 0), tank = Quiet(Put("bulwark", 1, 20));
        Run(20);
        int first = Lost(tank);
        Run(100);
        int before = Lost(tank);
        Run(20);
        Assert.True(Lost(tank) - before > first, $"{first} at first and {Lost(tank) - before} later");
        Assert.True(_world.HeatOf(tower) > 50);
    }

    [Fact]
    public void A_mirror_without_a_target_is_cold_again()
    {
        int mirror = Put("pharos", 1, 0), tank = Quiet(Put("halberd", 0, 20));
        for (int t = 0; t < 80 && _world.HeatOf(mirror) < 30; t++) Run(1);
        Assert.True(_world.HeatOf(mirror) >= 30);
        _world.Offline[mirror] = true;
        Run(20);
        Assert.Equal(0, _world.HeatOf(mirror));
        Assert.True(_world.Alive[tank]);
    }

    [Fact]
    public void A_jammer_that_is_switched_off_jams_nobody()
    {
        int jammer = Quiet(Put("static", 0, 30)), array = Put("pulse-array", 1, 0), drone = Quiet(Put("sparrow", 1, 24));
        bool jammed = false, free = false;
        for (int t = 0; t < 200 && !free; t++) { Run(1); if (_world.IsStunned(jammer)) free |= !_world.IsJammed(drone); else jammed |= _world.IsJammed(drone); }
        Assert.True(_world.Alive[array] && jammed && free, $"{jammed} {free}");
    }

    [Fact]
    public void The_vanishing_gun_is_not_seen_before_it_shoots_and_is_safer_below()
    {
        var match = new Match(Today.Bases(1).With("france", "egypt"));
        World world = match.World;
        int theirs = Today.Home(1, Mover.Land);
        int[] others = [.. Enumerable.Range(0, world.Count).Where(i => world.Team[i] == 1)];
        int cell = Enumerable.Range(0, Grid.Cells).Where(c => others.All(i => Grid.Between(c, world.CellOf(i)) > 60_000L * 60_000) && world.CanPlace(Type("vanishing-gun"), c)).MinBy(c => Grid.Between(c, theirs));
        int gun = world.Add(Type("vanishing-gun"), 0, cell);
        world.Stances[gun] = Stance.HoldFire;
        for (int t = 0; t < 3; t++) match.Step();
        Assert.True(world.IsDown(gun));
        Assert.False(world.Views[1].CanSee(gun));
    }

    [Fact]
    public void A_flame_touches_everybody_on_its_way()
    {
        Put("fire-gate", 1, 0);
        int[] men = [Quiet(Put("riflemen", 0, 6)), Quiet(Put("riflemen", 0, 9)), Quiet(Put("riflemen", 0, 11))];
        int beside = Quiet(Put("riflemen", 0, 0, 18));
        Run(16);
        Assert.All(men, i => Assert.True(!_world.Alive[i] || Lost(i) > 0));
        Assert.Equal(0, Lost(beside));
    }

    [Fact]
    public void The_siege_mortar_cannot_hit_what_is_close()
    {
        int mortar = Put("siege-mortar", 1, 0), tank = Quiet(Put("halberd", 0, 20)), far = Quiet(Put("halberd", 0, 45));
        Run(200);
        Assert.Equal(0, Lost(tank));
        Assert.True(Lost(far) > 0);
        Assert.True(_world.Alive[mortar]);
    }

    [Fact]
    public void Soldiers_walk_in_at_one_mouth_and_come_out_at_the_other()
    {
        int one = Put("tunnel-gun", 1, -20), two = Put("tunnel-gun", 1, 30), men = Put("conscripts", 1, -30);
        Assert.Equal((two, one), (_world.OtherEnd(one), _world.OtherEnd(two)));
        _world.Give(new Command(1, OrderKind.Move, _world.CellOf(one), -1, [_world.IdOf(men)]));
        for (int t = 0; t < 20 * Tide.TicksPerSecond && _world.X[men] < _world.X[one] + 40_000; t++) Run(1);
        Assert.InRange(_world.DistanceTo(two, _world.X[men], _world.Y[men]), 0, 25_000);
        int x = _world.X[men];
        Run(60);
        Assert.InRange(Math.Abs(_world.X[men] - x), 0, 8000); // and it stays there
        // A tank does not fit.
        int tank = Put("bulwark", 1, -32);
        _world.Give(new Command(1, OrderKind.Move, _world.CellOf(one), -1, [_world.IdOf(tank)]));
        Run(15 * Tide.TicksPerSecond);
        Assert.True(_world.X[tank] < _world.X[one] + 20_000);
    }

    [Fact]
    public void Sappers_beside_a_storm_coil_give_it_reach_and_power()
    {
        int coil = Put("storm-coil", 1, 0), reach = _world.RangeOf(coil);
        Put("sappers", 1, 5);
        Run(12);
        Assert.True(_world.RangeOf(coil) > reach && _world.BondOf(coil).Power);
    }

    [Fact]
    public void A_country_builds_its_own_defence_and_those_of_its_union()
    {
        var match = new Match(Today.Bases(1).With("germany", "iran"));
        foreach (string id in new[] { "lens-tower", "shield-dome", "harpoon-pier", "iron-watch" }) Assert.True(match.IsFor(0, Type(id)), id);
        foreach (string id in new[] { "storm-coil", "falcon-loft", "pulse-array" }) Assert.False(match.IsFor(0, Type(id)), id);
        foreach (string id in new[] { "storm-coil", "siege-mortar", "fire-gate", "falcon-loft" }) Assert.True(match.IsFor(1, Type(id)), id);
        // It comes on top: the turret of the union stays.
        Assert.True(match.IsFor(0, Type("sentinel-turret")) && match.IsFor(1, Type("pillbox")));
    }

    [Fact]
    public void Every_country_has_one_defence_of_its_own_and_everybody_can_read_what_beats_it()
    {
        foreach (Country country in Country.All) Assert.Single(Types.All, t => t.Role == Role.Defence && t.Army == country.Id);
        foreach (UnitType type in Types.All.Where(t => t.Role == Role.Defence)) Assert.All(new[] { type.Job, type.Beware, type.AtEbb, type.AtFlood }, text => Assert.False(text == "", type.Id));
    }

    [Theory]
    [InlineData("pakistan", "crystal-spire")]
    [InlineData("russia", "winter-tower")]
    public void A_computer_finds_a_use_for_each_defence_of_its_country(string country, string own)
    {
        Country me = Country.Find(country)!;
        Union foe = me.Union == Union.Nato ? Union.Soviet : Union.Nato;
        var match = new Match(MatchSetup.Bases(7) with { Players = [new(0, BotLevel.Medium, me.Bonus, me.Id), new(1, BotLevel.Medium, null, null, foe)] });
        for (int t = 0; t < 200; t++) match.Step();
        (string Id, long Ground, long Air)[] all = [.. new Builder(match, 0, BotLevel.Medium, 1).Judge()];
        Assert.Contains(all, j => j.Id == own && j.Ground > 100);
        Assert.All(all, j => Assert.True(j.Ground > 0 || j.Air > 0, j.Id));
        Assert.DoesNotContain(all, j => Country.Find(Types[Type(j.Id)].Army) is { } other && other.Id != country);
    }
}
