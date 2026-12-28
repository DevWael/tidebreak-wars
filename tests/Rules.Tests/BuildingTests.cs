using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A building is a unit with speed 0. The rows here are only for the tests: bases come with their own.</summary>
public class BuildingTests
{
    private const string Rows =
        "plant,Fusion Plant,nato,none,fixed,heavy,,plant,,,,700,1600,0,0,60,1,,7000,12,9,50,structures,15000,0,hall,,25,0,ground\n" +
        "turret,Sentinel Turret,nato,none,fixed,heavy,,turret,twin-lance,,,800,1600,0,0,95,1,,4000,6,6,-10,defences,15000,0,hall,,25,0,ground\n" +
        "hall,Harbour Command,nato,none,fixed,heavy,,hall,,,,3500,5000,0,0,150,1,,13000,26,26,20,structures,60000,0,,,90,0,ground\n";
    private static readonly Catalogue Types = new(Catalogue.BuiltIn("units.csv") + Rows, Catalogue.BuiltIn("damage.csv"));
    private static readonly int Tank = Types.Find("halberd"), Plant = Types.Find("plant"), Turret = Types.Find("turret"), Hall = Types.Find("hall");
    private static readonly int Home = Today.Home(0, Mover.Land);

    private static readonly Map _map = new();
    private readonly World _world = new(1, 40, WorldSettings.Match, Types);
    private void Run(int seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _world.Step(); each?.Invoke(); } }

    [Fact]
    public void A_turret_shoots_what_comes_near_and_stays_where_it_is()
    {
        int turret = _world.Add(Turret, 0, Home), enemy = _world.Add(Tank, 1, Home + 25);
        int x = _world.X[turret];
        Assert.Equal(Grid.CentreX(Home), x);
        _world.Give(new Command(0, OrderKind.Move, Home - 20, -1, [turret]));
        _world.Give(new Command(0, OrderKind.Retreat, -1, -1, [turret]));
        Run(20);
        Assert.False(_world.Alive[enemy]);
        Assert.Equal((x, OrderKind.None), (_world.X[turret], _world.Order[turret]));
        Assert.True(_world.Health[turret] < Types[Turret].Health * 100); // and nobody repairs it for nothing
    }

    [Fact]
    public void Idle_units_attack_a_building_in_reach_and_its_loss_is_no_lost_unit()
    {
        int plant = _world.Add(Plant, 1, Home + 20);
        for (int n = 0; n < 4; n++) _world.Add(Tank, 0, Home + (n - 2) * 6 * Grid.Width);
        Run(30);
        Assert.False(_world.Alive[plant]);
        Assert.Equal(0, _world.LostInBattle[1]);
        Assert.True(_world.CanPlace(Plant, Home + 20));
    }

    [Theory]
    [InlineData("bullet", 25 * 25 / 100)]
    [InlineData("he", 50 * 150 / 100)]
    [InlineData("energy", 125)]
    public void Damage_to_a_building_counts_its_armour_and_that_it_is_a_building(string damage, int percent)
    {
        string row = "gun,Gun,nato,none,land,light,,halberd,gun,,,400,300,10000,90,140,2100,0,3400,0,0,0,none,0,0,,,0,0,none\n";
        var types = new Catalogue(Catalogue.BuiltIn("units.csv") + Rows + row, Catalogue.BuiltIn("damage.csv"), Catalogue.BuiltIn("weapons.csv") + $"gun,Gun,{damage},10,1,0,500,45,0,85,0,instant,0,0,0,100,100,100,100,0,0,,\n");
        Assert.Equal(percent, types.Against(types.Find("gun"), types.Find("plant")));
    }

    [Fact]
    public void Units_drive_around_a_building_even_when_it_is_put_in_their_way()
    {
        int tank = _world.Add(Tank, 0, Home - 30), goal = Home + 30;
        _world.Give(new Command(0, OrderKind.Move, goal, -1, [tank]));
        Run(2);
        int hall = _world.Add(Hall, 0, Home);
        var ground = Grid.Under(Types[Hall], Home).ToHashSet();
        Assert.Equal(13 * 13, ground.Count);
        Run(25, () => Assert.DoesNotContain(_world.CellOf(tank), ground));
        Assert.True(Math.Abs(_world.X[tank] - Grid.CentreX(goal)) < 5000);
        Assert.True(_world.Alive[hall]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_unit_under_a_new_building_drives_out(bool ordered)
    {
        int tank = _world.Add(Tank, 0, Home);
        _world.Add(Hall, 0, Home);
        if (ordered) _world.Give(new Command(0, OrderKind.Move, Home - 20, -1, [tank]));
        Run(15);
        Assert.False(_world.Map.IsBlocked(_world.CellOf(tank)));
    }

    [Fact]
    public void A_building_needs_level_free_ground_and_gives_it_back()
    {
        Assert.True(_world.CanPlace(Hall, Home));
        Assert.False(_world.CanPlace(Hall, 90 * Grid.Width + 50)); // on the ramp
        Assert.False(_world.CanPlace(Hall, 0));                   // half off the map
        int hall = _world.Add(Hall, 0, Home);
        Assert.False(_world.CanPlace(Plant, Home + 12));
        Assert.True(_world.CanPlace(Plant, Home + 13));
        _world.Health[hall] = 1;
        _world.Add(Tank, 1, Home + 20);
        Run(5);
        Assert.False(_world.Alive[hall]);
        Assert.True(_world.CanPlace(Hall, Home));
    }

    [Fact]
    public void A_new_match_knows_nothing_of_the_buildings_of_the_last_one()
    {
        _world.Add(Hall, 0, Home);
        Assert.True(new World(1, 10, WorldSettings.Match, Types).CanPlace(Hall, Home));
    }

    private void Give(OrderKind kind, int cell, int target, int unit, bool queue = false) => _world.Give(new Command(_world.Player[unit], kind, cell, target < 0 ? -1 : _world.IdOf(target), [_world.IdOf(unit)], Queue: queue));

    [Fact]
    public void A_unit_goes_beside_a_building_that_was_put_on_its_goal_and_then_does_the_rest()
    {
        int tank = _world.Add(Tank, 0, Home - 30);
        Give(OrderKind.Move, Home + 20, -1, tank);
        Give(OrderKind.Move, Home - 10, -1, tank, queue: true);
        Run(3);
        _world.Add(Hall, 0, Home + 20);
        int farthest = 0;
        Run(45, () => farthest = Math.Max(farthest, _world.X[tank]));
        Assert.True(farthest > Grid.CentreX(Home), $"{farthest / 1000} m");
        Assert.True(Math.Abs(_world.X[tank] - Grid.CentreX(Home - 10)) < 5000);
        Assert.Equal((OrderKind.None, 0), (_world.Order[tank], _world.PlanOf(tank).Length));
    }

    /// <summary>Found by the hunt: match 334. It stopped on the last cell of the building, half inside, and stayed there.</summary>
    [Fact]
    public void Who_stands_where_something_is_built_drives_all_the_way_out()
    {
        foreach (int building in (int[])[Plant, Turret, Types.Find("radar-uplink")])
            foreach (int cell in Grid.Under(Types[building], Home))
            {
                var world = new World(1, 10, WorldSettings.WithBases, Types, map: _map);
                int tank = world.Add(Tank, 0, cell), wall = world.Add(building, 0, Home);
                for (int t = 0; t < 12 * Tide.TicksPerSecond; t++) world.Step();
                bool inside = world.Map.IsBlocked(world.CellOf(tank));
                world.Remove(wall);
                Assert.False(inside, $"{Types[building].Id} {cell - Home}");
            }
    }

    [Fact]
    public void A_turret_takes_the_next_order_when_its_target_gets_away_and_obeys_a_planned_stop()
    {
        int turret = _world.Add(Turret, 0, Home), enemy = _world.Add(Tank, 1, Home + 25), other = _world.Add(Tank, 1, Home - 25);
        foreach (int unit in new[] { enemy, other }) _world.Stances[unit] = Stance.HoldFire;
        Give(OrderKind.Attack, -1, enemy, turret);
        Give(OrderKind.Attack, -1, other, turret, queue: true);
        Run(1, () => _world.Health[other] = 120_000);
        _world.X[enemy] += 60_000;
        Run(2, () => _world.Health[other] = 120_000);
        Assert.Equal(other, _world.TargetOf(turret));
        Give(OrderKind.None, -1, -1, turret, queue: true);
        Run(1);
        Assert.Equal(OrderKind.None, _world.Order[turret]);
    }

    [Fact]
    public void An_order_that_comes_to_nothing_does_not_silence_a_weapon()
    {
        int turret = _world.Add(Turret, 0, Home);
        Give(OrderKind.ForceFire, Home + 15, -1, turret);
        Run(2);
        Give(OrderKind.ForceFire, Home + 90, -1, turret); // out of range
        int enemy = _world.Add(Tank, 1, Home + 25);
        Run(20);
        Assert.False(_world.Alive[enemy]);
    }

    [Fact]
    public void No_building_shuts_a_vent()
    {
        foreach (Vent vent in _world.Map.Vents) Assert.False(_world.CanPlace(Plant, vent.Cell));
        Assert.False(_world.CanPlace(Plant, _world.Map.Vents[1].Cell + 10));
        Assert.True(Enumerable.Range(14, 10).Any(n => _world.CanPlace(Plant, _world.Map.Vents[1].Cell + n)));
    }

    [Fact]
    public void A_weak_gun_does_not_ignore_a_building()
    {
        string row = "gun,Gun,nato,none,land,light,,halberd,gun,,,400,300,10000,90,140,2100,0,3400,0,0,0,none,0,0,,,0,0,none\n";
        var types = new Catalogue(Catalogue.BuiltIn("units.csv") + Rows + row, Catalogue.BuiltIn("damage.csv"), Catalogue.BuiltIn("weapons.csv") + "gun,Gun,bullet,10,1,0,500,45,0,85,0,instant,0,0,0,100,100,100,100,0,0,,\n");
        var world = new World(1, 10, WorldSettings.Match, types);
        world.Add(types.Find("gun"), 0, Home);
        int plant = world.Add(Plant, 1, Home + 15);
        for (int t = 0; t < 200; t++) world.Step();
        Assert.True(world.Health[plant] < types[Plant].Health * 100);
    }

    [Fact]
    public void A_building_has_no_way_to_go() =>
        Assert.All(new RouteForecast(_world).Plan(0, Types[Turret], Home, 0, [(OrderKind.Move, Home + 10)]), leg => Assert.Empty(leg.Points));

    // ---- Orders for a base ----

    private static (Match Match, int Hall) Base()
    {
        var match = new Match(Today.Duel(1), types: Types);
        return (match, match.World.Add(Hall, 0, Home + 20 * Grid.Width));
    }

    [Fact]
    public void Build_and_cancel_change_the_queue_and_give_the_money_back()
    {
        (Match match, int hall) = Base();
        PlayerState me = match.Players[0];
        Assert.Equal(6000, me.Money);
        foreach (int type in new[] { Plant, Turret, Plant }) match.Give(new Command(0, OrderKind.Build, -1, -1, [hall], Type: type));
        match.Give(new Command(1, OrderKind.Build, -1, -1, [hall], Type: Plant)); // not his building
        match.Give(new Command(0, OrderKind.Build, -1, -1, [hall], Type: 99));
        match.Step();
        Assert.Equal([Plant, Turret, Plant], me.Queue.Select(j => j.Type));
        Assert.Empty(match.Players[1].Queue);
        me.Queue[2] = me.Queue[2] with { Paid = 250 };
        match.Give(new Command(0, OrderKind.Cancel, -1, -1, [hall], Type: Plant));
        match.Step();
        Assert.Equal([Plant, Turret], me.Queue.Select(j => j.Type));
        Assert.Equal(6250, me.Money);
    }

    [Fact]
    public void Only_a_finished_building_can_be_placed_and_only_once()
    {
        (Match match, int hall) = Base();
        PlayerState me = match.Players[0];
        var place = new Command(0, OrderKind.Place, Home - 20 * Grid.Width, -1, [], Type: Plant);
        me.Queue.Add(new Job(Plant, hall));
        match.Give(place);
        match.Step();
        Assert.Single(me.Queue);
        me.Queue[0] = me.Queue[0] with { State = JobState.Ready };
        match.Give(place with { Cell = 0 }); // half off the map
        match.Step();
        Assert.Single(me.Queue);
        match.Give(place);
        match.Give(place);
        match.Step();
        Assert.Empty(me.Queue);
        Assert.Equal((70, 0, false), (me.PowerMade, me.PowerUsed, me.LowPower));
        Assert.Equal(21, match.ArmySize(0)); // buildings are no army
    }

    [Fact]
    public void A_sold_building_pays_half_of_what_is_left_and_ends_its_jobs()
    {
        (Match match, int hall) = Base();
        match.World.Health[hall] /= 2;
        match.Give(new Command(0, OrderKind.Build, -1, -1, [hall], Type: Tank));
        match.Step();
        match.Give(new Command(1, OrderKind.Sell, -1, -1, [hall]));
        match.Step();
        Assert.True(match.World.Alive[hall]);
        match.Give(new Command(0, OrderKind.Sell, -1, -1, [hall, hall]));
        match.Step();
        Assert.False(match.World.Alive[hall]);
        Assert.Equal(6000 + 3500 / 4, match.Players[0].Money);
        Assert.Empty(match.Players[0].Queue);
    }

    [Fact]
    public void A_rally_point_belongs_to_a_building()
    {
        (Match match, int hall) = Base();
        match.Give(new Command(0, OrderKind.SetRally, Home, -1, [hall, 0]));
        match.Step();
        Assert.Equal((Home, -1), (match.World.Rally[hall], match.World.Rally[0]));
    }

    [Fact]
    public void Money_and_queues_count_in_the_fingerprint_and_a_base_can_be_played_again()
    {
        ulong Play(Action<Match, int>? change = null)
        {
            (Match match, int hall) = Base();
            match.Give(new Command(0, OrderKind.Build, -1, -1, [hall], Type: Plant));
            match.Step();
            change?.Invoke(match, hall);
            return match.Fingerprint();
        }
        Assert.Equal(Play(), Play());
        Assert.NotEqual(Play(), Play((match, _) => match.Players[1].Money++));
        Assert.NotEqual(Play(), Play((match, hall) => match.Players[0].Queue.Add(new Job(Turret, hall))));
        Assert.NotEqual(Play(), Play((match, _) => match.Players[0].Queue[0] = match.Players[0].Queue[0] with { Paid = 1 }));
    }

    [Fact]
    public void The_computer_fights_on_when_the_enemy_has_turrets()
    {
        var match = new Match(Today.Duel(4, BotLevel.Hard, BotLevel.Hard) with { PointsToWin = 150 }, types: Types);
        for (int n = 0; n < 4; n++) foreach (byte side in new byte[] { 0, 1 }) match.World.Add(n == 3 ? Hall : Turret, side, side == 0 ? Home + (n * 12 - 20) * Grid.Width : Today.Mirror(Home + (n * 12 - 20) * Grid.Width));
        while (match.Winner < 0) { match.Step(); Assert.True(match.World.Tick < 20_000); }
        Assert.DoesNotContain(match.Log, l => l.Command.Units.Any(id => match.World.SlotOf(id) is >= 0 and var i && match.World.TypeOf(i).IsBuilding));
    }

    /// <summary>
    /// A building came down on engineers. A tank that stood beside them pushed them back with exactly the force with which they walked out, and they
    /// stayed inside for minutes. It needs the exact places of a grown base, so this is the match in which it was found (hunt kind=coast only=110).
    /// </summary>
    [Fact]
    public void Nobody_stays_inside_a_new_building_because_a_friend_pushes_him_back()
    {
        var match = new Match(new MatchSetup(7343488093284432195, [
            new PlayerSetup(0, BotLevel.Easy, Country: "china", Colour: 0, Aids: [(Aid)0, (Aid)0, (Aid)0, (Aid)1, (Aid)2, (Aid)2, (Aid)3, (Aid)3, (Aid)4, (Aid)4, (Aid)4]),
            new PlayerSetup(1, BotLevel.Medium, Country: "germany", Colour: 3, Aids: [(Aid)1, (Aid)2, (Aid)2, (Aid)3, (Aid)5])],
            Map: "Storm Coast", Mode: MatchMode.Bases, Sea: SeaSpeed.Slow, Landmarks: true, Boons: true, War: 195867409));
        World world = match.World;
        var since = new Dictionary<int, int>();
        while (world.Tick < 11 * 60 * Tide.TicksPerSecond && match.Winner < 0)
        {
            match.Step();
            if (world.Tick % Tide.TicksPerSecond != 0) continue;
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.Kind[i] is Mover.Fixed or Mover.Air || world.IsInside(i) || world.IsLifted(i) || world.TypeOf(i).IsGiant || !world.Map.IsBlocked(world.CellOf(i))) { since.Remove(i); continue; }
                since.TryAdd(i, world.Tick);
                Assert.True(world.Tick - since[i] < 60 * Tide.TicksPerSecond, $"tick {world.Tick}: {world.TypeOf(i).Id} {world.MindOf(i)}");
            }
        }
    }
}
