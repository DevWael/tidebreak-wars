using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Submarines: where they can hide, who finds them, and what they do about it.</summary>
public class SubmarineTests
{
    private readonly World _world = new(1, 60, WorldSettings.WithBases);
    private static readonly int Harbour = Today.Home(0, Mover.Ship);

    private int Add(string id, byte player, int cell, Stance stance = Stance.HoldFire)
    {
        int unit = _world.Add(_world.Types.Find(id), player, cell);
        _world.Stances[unit] = stance;
        return unit;
    }

    private void Run(int seconds, Action? each = null)
    {
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _world.Step(); each?.Invoke(); }
    }

    /// <summary>Cells of the deep channel around the harbour of the first side that stay deep at Ebb, in the order of their distance.</summary>
    private int Deep(int metres, int from) => Enumerable.Range(0, Grid.Cells).Where(c => _world.Map.Has(c) && _world.Map.Ground[c] < -World.DiveDepth - 300 && _world.Map.Region(Mover.Ship, c) == _world.Map.Region(Mover.Ship, Harbour))
        .MinBy(c => Math.Abs(Numbers.Sqrt(Grid.Between(c, from)) - metres * 1000));

    private bool Found(int unit) => _world.Views[1 - _world.Team[unit]].CanSee(unit);

    [Theory]
    [InlineData("missile-team", 12, true)]      // everybody finds it from very near
    [InlineData("skiff-lancer", 22, false)]
    [InlineData("lamplighter", 34, true)]       // a frigate listens
    [InlineData("lamplighter", 50, false)]
    [InlineData("naval-yard", 40, true)]
    [InlineData("pike", 30, true)]
    public void Only_who_is_near_or_listens_finds_a_submarine(string who, int metres, bool found)
    {
        int boat = Add("pike", 1, Harbour);
        int eye = Add(who, 0, Deep(metres, Harbour));
        _world.Auto[eye] = false; // it does not search
        (_world.X[eye], _world.Y[eye]) = (_world.X[boat] + metres * 1000, _world.Y[boat]);
        _world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < World.DiveTicks + 20; t++) { (_world.X[eye], _world.Y[eye]) = (_world.X[boat] + metres * 1000, _world.Y[boat]); _world.Step(); }
        Assert.Equal(Depth.Under, _world.DepthOf(boat));
        Assert.True(found == Found(boat), $"{Numbers.Sqrt(_world.DistanceBetween(boat, eye)) / 1000} m apart, sees the place {_world.Views[0].Sees(_world.CellOf(boat))}, alive {_world.Alive[eye]}, at {_world.X[eye]} {_world.Y[eye]} / {_world.X[boat]} {_world.Y[boat]}");
    }

    [Fact]
    public void Too_little_water_lifts_it_up()
    {
        // On the flats it is hidden at Flood. It is told to stay, so it comes up when the sea falls.
        int flat = Enumerable.Range(0, Grid.Cells).First(c => _world.Map.Ground[c] is > -400 and < 0 && _world.Map.CanPark(Mover.Ship, c) && _world.Map.EverOpen(Mover.Ship, c));
        while (Tide.Phase(_world.Tick) != TidePhase.Flood) _world.Step();
        int boat = Add("pike", 1, flat, Stance.HoldGround);
        flat = _world.CellOf(boat);
        Add("skiff-lancer", 0, flat + 20);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(5);
        Assert.Equal(Depth.Under, _world.DepthOf(boat));
        Assert.False(Found(boat));
        while (Tide.Level(_world.Tick) - _world.Map.Ground[flat] >= World.DiveDepth) _world.Step();
        Run(1);
        Assert.Equal(Depth.Shallow, _world.DepthOf(boat));
        Assert.True(Found(boat));
    }

    [Fact]
    public void With_nothing_to_do_it_goes_to_deep_water_before_the_sea_falls()
    {
        int home = Deep(0, Harbour);
        while (Tide.Phase(_world.Tick) != TidePhase.Flood) _world.Step();
        int edge = Enumerable.Range(0, Grid.Cells).Where(c => _world.Map.Ground[c] is > -1000 and < 0 && _world.Map.CanPark(Mover.Ship, c) && _world.Map.Region(Mover.Ship, c) == _world.Map.Region(Mover.Ship, home)).MinBy(c => Grid.Between(c, home));
        int boat = Add("pike", 0, edge, Stance.Guard);
        int up = 0;
        while (Tide.Phase(_world.Tick) != TidePhase.Ebb) { _world.Step(); if (Tide.Phase(_world.Tick) == TidePhase.Falling && !_world.IsUnder(boat)) up++; }
        Assert.Equal(Depth.Under, _world.DepthOf(boat));
        Assert.Equal(0, up);
        Assert.True(_world.Map.Ground[_world.CellOf(boat)] <= -World.DiveDepth);
    }

    /// <summary>Two of them wait in the harbour, and two frigates sail in at Flood. Returns what is left of both, in brine-fire.</summary>
    private static (long Boats, long Ships) Ambush(bool drone, ulong seed)
    {
        var world = new World(seed, 60, WorldSettings.WithBases);
        while (Tide.Phase(world.Tick) != TidePhase.Flood) world.Step();
        int far = Enumerable.Range(0, Grid.Cells).Where(c => world.Map.Has(c) && world.Map.CanPark(Mover.Ship, c) && world.Map.Region(Mover.Ship, c) == world.Map.Region(Mover.Ship, Harbour)).MinBy(c => Math.Abs(Numbers.Sqrt(Grid.Between(c, Harbour)) - 150_000));
        for (int n = 0; n < 2; n++) { world.Add(world.Types.Find("pike"), 0, Harbour + n * 6); world.Add(world.Types.Find("lamplighter"), 1, far + n * 6); }
        if (drone) world.Add(world.Types.Find("gull"), 1, far);
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 80 * Tide.TicksPerSecond && Left(0) > 0 && Left(1) > 0; t++)
        {
            if (t % 100 == 0) world.Give(new Command(1, OrderKind.AttackMove, Harbour, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 1).Select(world.IdOf)]));
            world.Step();
        }
        return (Left(0), Left(1));
        long Left(int side) => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == side && world.TypeOf(i).Damage > 0).Sum(i => (long)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100));
    }

    [Fact]
    public void From_an_ambush_they_sink_as_many_frigates_but_a_drone_spoils_it()
    {
        // One shot more or less decides a single fight, so there are several.
        (long Boats, long Ships)[] Fights(bool drone) => [.. Enumerable.Range(1, 8).Select(seed => Ambush(drone, (ulong)seed))];
        var hidden = Fights(false);
        var found = Fights(true);
        long Lead((long Boats, long Ships)[] fights) => fights.Sum(f => f.Boats - f.Ships);
        Assert.True(hidden.Count(f => f.Boats > 0 && f.Ships == 0) >= 6, string.Join(" ", hidden));
        Assert.True(Lead(found) < Lead(hidden), $"with a drone {string.Join(" ", found)}, without {string.Join(" ", hidden)}");
    }

    [Fact]
    public void A_torpedo_gives_it_away_until_it_goes_silent()
    {
        int boat = Add("pike", 0, Harbour), prey = Add("naval-yard", 1, Harbour + 28);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(4);
        Assert.False(Found(boat));
        _world.Give(new Command(0, OrderKind.Attack, -1, prey, [boat]));
        for (int t = 0; t < 200 && _world.Health[prey] == _world.TypeOf(prey).Health * 100; t++) _world.Step();
        Run(1);
        Assert.True(Found(boat));
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [boat]));
        Run(1);
        Assert.True(_world.IsSilent(boat));
        Assert.False(Found(boat));
        int health = _world.Health[prey];
        Run(8);
        Assert.InRange(_world.Health[prey], health - 100, health); // it does not fire now; what was on its way has landed
    }

    [Fact]
    public void It_comes_up_for_its_gun_and_only_when_it_is_told_to()
    {
        int boat = Add("pike", 0, Harbour, Stance.Guard), tank = Add("skiff-lancer", 1, Harbour + 20);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(8);
        Assert.Equal(Depth.Under, _world.DepthOf(boat));
        Assert.Equal(_world.TypeOf(tank).Health * 100, _world.Health[tank]);
        _world.Give(new Command(0, OrderKind.Attack, -1, tank, [boat]));
        Run(4);
        Assert.Equal(Depth.Up, _world.DepthOf(boat));
        Assert.True(_world.Health[tank] < _world.TypeOf(tank).Health * 100 || !_world.Alive[tank]);
    }

    [Fact]
    public void A_torpedo_at_a_place_gives_it_away_too()
    {
        int boat = Add("pike", 0, Harbour), prey = Add("naval-yard", 1, Harbour + 28);
        _world.OpenEyes(mapKnown: true, light: false);
        Run(4);
        _world.Give(new Command(0, OrderKind.ForceFire, _world.CellOf(prey), -1, [boat]));
        bool found = false;
        Run(15, () => found |= Found(boat));
        Assert.True(_world.Health[prey] < _world.TypeOf(prey).Health * 100);
        Assert.True(found);
    }

    [Fact]
    public void When_it_is_found_and_hit_it_fires_back_with_what_it_has()
    {
        int boat = Add("pike", 0, Harbour, Stance.Guard);
        int[] hovers = [Add("skiff-lancer", 1, Harbour + 5, Stance.Aggressive), Add("skiff-lancer", 1, Harbour + 5 + 4 * Grid.Width, Stance.Aggressive)];
        _world.OpenEyes(mapKnown: true, light: false);
        for (int s = 0; s < 40 && _world.Alive[boat]; s++) { if (s % 4 == 0) _world.Give(new Command(1, OrderKind.AttackMove, _world.CellOf(boat), -1, hovers)); Run(1); }
        Assert.Contains(hovers, i => !_world.Alive[i] || _world.Health[i] < _world.TypeOf(i).Health * 100);
    }

    [Fact]
    public void Silent_running_also_ends_a_fight_with_the_gun()
    {
        int boat = Add("pike", 0, Harbour), prey = Add("skiff-lancer", 1, Harbour + 20);
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Give(new Command(0, OrderKind.Attack, -1, prey, [boat]));
        for (int t = 0; t < 200 && _world.Health[prey] == _world.TypeOf(prey).Health * 100; t++) _world.Step();
        Assert.NotEqual(Depth.Under, _world.DepthOf(boat));
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [boat]));
        Run(1);
        int health = _world.Health[prey];
        Run(3);
        Assert.True(_world.IsSilent(boat));
        Assert.Equal(health, _world.Health[prey]);
    }

    [Theory]
    [InlineData("Wadden Sea")]
    [InlineData("Strait of Malacca")]
    [InlineData("Bay of the Mount")]
    public void Idle_ones_near_deep_water_are_hidden_all_through_the_Ebb(string name)
    {
        var map = new Map(name, 5);
        var world = new World(2, 40, WorldSettings.WithBases, map: map);
        while (Tide.Phase(world.Tick) != TidePhase.Flood) world.Step();
        // On flats that are deep only at Flood, 20 to 40 m from water that always is.
        int[] deep = [.. Enumerable.Range(0, Grid.Cells).Where(c => map.Has(c) && world.IsAlwaysDeep(c) && map.CanPark(Mover.Ship, c))];
        int home = map.Region(Mover.Ship, map.Home(0, Mover.Ship)), count = 0;
        for (int c = 0; c < Grid.Cells && count < 12; c += 331)
        {
            if (!map.Has(c) || map.Ground[c] is > 300 or < -1500 || !map.CanPark(Mover.Ship, c) || map.Region(Mover.Ship, c) != home) continue;
            long near = deep.Min(d => Grid.Between(c, d));
            if (near is < 20_000L * 20_000 or > 40_000L * 40_000) continue;
            world.Add(world.Types.Find("pike"), 0, c);
            count++;
        }
        Assert.True(count >= 4, $"only {count} places");
        while (Tide.Phase(world.Tick) != TidePhase.Ebb) world.Step();
        for (int t = 0; t < 20 * Tide.TicksPerSecond; t++) world.Step();
        Assert.All(Enumerable.Range(0, count), i => Assert.True(world.IsUnder(i), $"{i} lies in {(Tide.Level(world.Tick) - map.Ground[world.CellOf(i)]) / 1000f} m of water, {world.Order[i]}, moves {world.IsMoving(i)}"));
    }

    [Fact]
    public void A_drone_on_a_full_sweep_finds_it()
    {
        int boat = Add("pike", 0, Harbour), drone = Add("gull", 1, Harbour + 20);
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Auto[drone] = false;
        Run(4);
        Assert.False(Found(boat));
        _world.Give(new Command(1, OrderKind.Ability, -1, -1, [drone]));
        Run(1);
        Assert.True(Found(boat));
    }

    [Fact]
    public void Nobody_searches_without_a_reason()
    {
        // It has never been seen, so nobody pings. That would tell the player something that the side does not know.
        int boat = Add("pike", 0, Harbour);
        for (int t = 0; t < World.DiveTicks + 1; t++) _world.Step();
        int frigate = Add("lamplighter", 1, Harbour + 26);
        _world.OpenEyes(mapKnown: true, light: false);
        bool pinged = false;
        Run(20, () => pinged |= _world.IsSweeping(frigate));
        Assert.False(pinged);
        Assert.False(Found(boat));
    }

    [Fact]
    public void The_computer_builds_submarines()
    {
        // It has a dock and what submarines need, and an enemy who only watches.
        var setup = Today.Bases(23, BotLevel.Medium) with { StartMoney = 20_000 };
        var match = new Match(setup with { Players = [setup.Players[0] with { Army = Union.Soviet }, setup.Players[1]] });
        World world = match.World;
        int pike = world.Types.Find("pike");
        world.Add(world.Types.Find("dry-dock"), 0, world.Map.Harbour(0));
        world.Add(world.Types.Find("tech-works"), 0, world.Map.Home(0, Mover.Land) + 20 * Grid.Width);
        world.Add(world.Types.Find("heat-plant"), 0, world.Map.Home(0, Mover.Land) - 20 * Grid.Width);
        bool built = false;
        while (world.Tick < 10 * 60 * Tide.TicksPerSecond && !built && match.Winner < 0)
        {
            match.Step();
            for (int i = 0; i < world.Count && world.Tick % 20 == 0; i++) built |= world.Alive[i] && world.Type[i] == pike;
        }
        Assert.True(built);
    }

    [Fact]
    public void The_computer_hunts_them()
    {
        // Two of them are in its harbour, and it has two frigates and a drone at home.
        var match = new Match(Today.Bases(22, null, BotLevel.Medium));
        World world = match.World;
        int pike = world.Types.Find("pike"), harbour = world.Map.Harbour(1);
        int[] boats = [world.Add(pike, 0, harbour), world.Add(pike, 0, harbour + 12)];
        foreach (int i in boats) world.Stances[i] = Stance.HoldFire;
        world.Add(world.Types.Find("naval-yard"), 1, harbour - 22);
        for (int n = 0; n < 2; n++) world.Add(world.Types.Find("lamplighter"), 1, world.Map.Home(1, Mover.Ship));
        world.Add(world.Types.Find("gull"), 1, harbour);
        bool searched = false;
        for (int t = 0; t < 80 * Tide.TicksPerSecond && world.Views[1].Fallen[pike] < 2; t++) { match.Step(); for (int i = 0; i < world.Count; i++) searched |= world.Alive[i] && world.Team[i] == 1 && world.IsSweeping(i); }
        Assert.True(searched, "nobody searched");
        Assert.Equal(2, world.Views[1].Fallen[pike]);
    }
}
