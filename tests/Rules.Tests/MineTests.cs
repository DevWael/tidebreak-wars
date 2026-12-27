using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Mines: who lays them, whom they hit, who finds them, and how the sea clears them.</summary>
public class MineTests
{
    private const int Second = Tide.TicksPerSecond;
    private readonly Match _match = new(Today.Bases(1) with { MapKnown = true });
    private World World => _match.World;
    private Map Map => World.Map;

    public MineTests() => World.KeepEvents = true;

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private int Home => Map.Home(0, Mover.Land);
    private int Near(int from, Func<int, bool> wanted) => Enumerable.Range(0, Map.Cells).Where(c => Map.Has(c) && wanted(c)).OrderBy(c => Map.Between(c, from)).First();
    private int Add(string type, byte player, int cell) => World.Add(World.Types.Find(type), player, cell);
    private void Lay(int unit, int from, int to = -1, bool area = false, bool queue = false) => _match.Give(new Command(World.Player[unit], OrderKind.LayMines, from, area ? 1 : -1, [World.IdOf(unit)], CellEnd: to, Queue: queue));
    private void Move(int unit, int cell) => _match.Give(new Command(World.Player[unit], OrderKind.Move, cell, -1, [World.IdOf(unit)]));

    /// <summary>High ground of the first side with even, dry ground around it.</summary>
    private int High => Near(Home + 16, c => Enumerable.Range(0, 81).All(n => c + (n % 9 - 4) * 3 + (n / 9 - 4) * 3 * Map.Width is var at && at >= 0 && at < Map.Cells && Map.Has(at) && Map.NeverCloses(Mover.Land, at) && Map.CanPark(Mover.Land, at) && !Map.IsBlocked(at)));
    /// <summary>Low ground that is dry now and that the sea takes.</summary>
    private int Low => Near(Home, c => World.CanLieAt(false, c) && !Map.NeverCloses(Mover.Land, c) && Map.CanPark(Mover.Land, c) && Map.UntilClosed(Mover.Land, c, World.Tick) > 60 * Second);

    private void Field(byte player, bool sea, params int[] cells)
    {
        int unit = Add(sea ? "lamplighter" : "engineers", player, sea ? Map.Harbour(player) : Map.Home(player, Mover.Land));
        foreach (int cell in cells) World.PutMine(unit, cell);
        World.Remove(unit);
    }

    private void Empty() { for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.TypeOf(i).Damage > 0) World.Remove(i); }

    [Fact]
    public void A_crew_lays_a_line_and_pays_for_each_mine()
    {
        int crew = Add("engineers", 0, High), from = High - 9, before = _match.Players[0].Spent;
        Lay(crew, from, from + 21);
        for (int t = 0; t < 90 * Second && (World.Order[crew] != OrderKind.None || t < 5); t++) Run(1);
        Assert.Equal(7, World.Mines.Count);
        Assert.Equal(7 * MineField.LandPrice, _match.Players[0].Spent - before);
        Assert.All(World.Mines, m => Assert.True(m is { Player: 0, Sea: false } && m.IsKnownTo(0) && !m.IsKnownTo(1)));
        // The same line again lays nothing more.
        Lay(crew, from, from + 21);
        Run(20 * Second);
        Assert.Equal(7, World.Mines.Count);
    }

    [Fact]
    public void Without_money_the_crew_waits_and_goes_on()
    {
        int crew = Add("engineers", 0, High);
        _match.Players[0].Money = 0;
        Lay(crew, High);
        for (int t = 0; t < 10 * Second; t++) { _match.Players[0].Money = 0; Run(1); }
        Assert.Empty(World.Mines);
        _match.Players[0].Money = 1000;
        Run(20 * Second);
        Assert.Equal(5, World.Mines.Count);
    }

    [Fact]
    public void Two_crews_share_a_field_and_an_order_to_stop_ends_it()
    {
        int one = Add("engineers", 0, High - 8), two = Add("engineers", 0, High + 8), alone = Add("engineers", 0, High);
        _match.Give(new Command(0, OrderKind.LayMines, High - 12, 1, [World.IdOf(one), World.IdOf(two)], CellEnd: High + 12 + 8 * Map.Width));
        Run(3);
        Assert.Equal(OrderKind.LayMines, World.Order[one]);
        Assert.Equal(OrderKind.LayMines, World.Order[two]);
        Lay(alone, High - 12 - 10 * Map.Width, High + 12 - 10 * Map.Width);
        Run(3);
        _match.Give(new Command(0, OrderKind.None, -1, -1, [World.IdOf(alone)]));
        Run(3);
        Assert.Equal(OrderKind.None, World.Order[alone]);
        Assert.Empty(World.PlanOf(alone));
    }

    [Fact]
    public void An_enemy_is_hit_once_for_each_mine_and_his_side_knows_the_field()
    {
        Empty();
        int cell = High;
        Field(1, false, cell, cell + 5, cell + 40);
        Run(World.MineArms);
        int tank = Add("halberd", 0, cell - 14);
        Move(tank, cell);
        for (int t = 0; t < 20 * Second && World.MineHits[0] == 0; t++) Run(1);
        Run(2);
        Assert.Equal(1, World.MineHits[0]);
        Event hit = Assert.Single(World.Events, e => e.Kind == EventKind.MineHit);
        Assert.Equal((tank, 1), (hit.Unit, hit.Other));
        Assert.Equal(World.TypeOf(tank).Health * 100 - 34_000, World.Health[tank]);
        Assert.True(World.DragOf(tank) > 0);
        Assert.True(World.Mines.Single(m => m.X == Map.CentreX(cell + 5)).IsKnownTo(0));
        Assert.False(World.Mines.Single(m => m.X == Map.CentreX(cell + 40)).IsKnownTo(0)); // 80 m away
    }

    [Fact]
    public void Who_laid_it_gets_the_kill_and_is_not_seen_for_it()
    {
        Empty();
        int crew = Add("engineers", 1, Map.Home(1, Mover.Land)), cell = High;
        World.PutMine(crew, cell);
        Run(World.MineArms);
        int truck = Add("skiff-lancer", 0, cell - 12);
        World.Health[truck] = 100;
        Move(truck, cell + 6);
        Run(20 * Second);
        Assert.False(World.Alive[truck]);
        Assert.Contains(World.Events, e => e.Kind == EventKind.Destroyed && e.Unit == truck && e.Other == 1);
        Assert.False(World.Views[0].HasMet(crew));
    }

    [Fact]
    public void Own_units_and_what_flies_do_not_set_them_off()
    {
        Empty();
        int cell = High;
        Field(0, false, cell);
        Run(World.MineArms);
        int tank = Add("halberd", 0, cell), drone = Add("zeppelin", 1, cell);
        _match.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(drone)]));
        World.X[tank] = Map.CentreX(cell); World.Y[tank] = Map.CentreY(cell);
        (World.X[drone], World.Y[drone]) = (World.X[tank], World.Y[tank]);
        Run(2 * Second);
        Assert.Single(World.Mines);
        Assert.Equal(World.TypeOf(tank).Health * 100, World.Health[tank]);
    }

    [Fact]
    public void High_water_washes_away_what_lies_low_and_leaves_what_lies_high()
    {
        int low = Low, high = High;
        Field(0, false, low, high);
        int closes = World.Tick + Map.UntilClosed(Mover.Land, low, World.Tick);
        while (World.Tick < closes - Second) Run(1);
        Assert.Equal(2, World.Mines.Count);
        Run(3 * Second);
        Assert.Equal(Map.CentreX(high), Assert.Single(World.Mines).X);
        Assert.Contains(World.Events, e => e.Kind == EventKind.MineGone && e.Unit == (int)MineEnd.Washed);
    }

    [Theory]
    [InlineData(SeaSpeed.LowWater)]
    [InlineData(SeaSpeed.HighWater)]
    public void Where_the_sea_stands_still_they_end_too(SeaSpeed sea)
    {
        var match = new Match(Today.Bases(1) with { Sea = sea });
        int crew = match.World.Add(match.World.Types.Find("engineers"), 0, match.World.Map.Home(0, Mover.Land));
        match.World.PutMine(crew, High);
        for (int t = 0; t < World.MineLasts - Second; t++) match.Step();
        Assert.Single(match.World.Mines);
        for (int t = 0; t < 3 * Second; t++) match.Step();
        Assert.Empty(match.World.Mines);
    }

    [Fact]
    public void A_ship_lays_mines_that_hit_keels_and_nothing_else()
    {
        Empty();
        int harbour = Map.Harbour(0), deep = Near(harbour, c => Map.NeverCloses(Mover.Ship, c) && World.CanLieAt(true, c) && Map.CanPark(Mover.Ship, c)), layer = Add("lamplighter", 0, harbour);
        Lay(layer, deep);
        for (int t = 0; t < 60 * Second && World.Mines.Count == 0; t++) Run(1);
        Assert.True(World.Mines[0].Sea);
        Mine mine = World.Mines[0];
        _match.Give(new Command(0, OrderKind.None, -1, -1, [World.IdOf(layer)]));
        Run(World.MineArms);
        World.Remove(layer);
        int cell = Map.CellAt(mine.X, mine.Y), boat = Add("skiff-lancer", 1, cell);
        (World.X[boat], World.Y[boat]) = (mine.X, mine.Y);
        Run(Second);
        Assert.Equal(0, World.MineHits[1]);
        World.Remove(boat);
        int ship = Add("lamplighter", 1, cell);
        (World.X[ship], World.Y[ship]) = (mine.X, mine.Y);
        Run(Second);
        Assert.Equal(1, World.MineHits[1]);
        Assert.True(World.Health[ship] < World.TypeOf(ship).Health * 60);
    }

    [Theory]
    [InlineData("engineers")]
    [InlineData("gull")]
    public void Crews_and_drones_find_and_clear_them_by_themselves(string type)
    {
        Empty();
        int cell = High;
        Field(1, false, cell, cell + 4, cell + 4 * Map.Width);
        int unit = Add(type, 0, cell - 11);
        Run(Second);
        Assert.All(World.Mines, m => Assert.True(m.IsKnownTo(0)));
        Run(25 * Second);
        Assert.Empty(World.Mines);
        Assert.Equal(0, World.MineHits[0]);
        Assert.True(World.Alive[unit]);
    }

    [Fact]
    public void A_way_leads_round_mines_that_are_known_and_over_those_that_are_not()
    {
        Empty();
        int cell = High, start = cell - 14, goal = cell + 14;
        int[] wall = [cell - 6 * Map.Width, cell - 3 * Map.Width, cell, cell + 3 * Map.Width, cell + 6 * Map.Width];
        Field(1, false, wall);
        Run(World.MineArms);
        var finder = new PathFinder(Map);
        var path = new List<PathFinder.Stop>();
        Assert.True(finder.Find(0, Tread.Tracks, 400, start, goal, World.Tick, path));
        Assert.Contains(path, s => Map.Between(s.Cell, cell) < 4_000L * 4_000);
        Add("gull", 0, cell - 13);
        Run(FindSoon);
        Assert.True(finder.Find(0, Tread.Tracks, 400, start, goal, World.Tick, path));
        Assert.DoesNotContain(path, s => wall.Any(w => Map.Between(s.Cell, w) < 5_000L * 5_000));
    }
    private const int FindSoon = 11;

    [Fact]
    public void A_blast_clears_a_field()
    {
        Empty();
        int cell = High, gun = Add("gun-truck", 0, cell - 24);
        if (gun < 0) return;
        Field(1, false, cell);
        for (int n = 0; n < 12 && World.Mines.Count > 0; n++) { _match.Give(new Command(0, OrderKind.ForceFire, cell, -1, [World.IdOf(gun)])); Run(12 * Second); }
        Assert.Empty(World.Mines);
        Assert.Contains(World.Events, e => e.Kind == EventKind.MineGone && e.Unit == (int)MineEnd.Shot);
    }

    [Fact]
    public void A_saved_match_goes_on_with_its_mines()
    {
        MatchSetup setup = Today.Bases(4, BotLevel.Medium, BotLevel.Medium);
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        for (int t = 0; t < 100; t++) match.Step();
        int crew = world.Add(world.Types.Find("engineers"), 0, High);
        match.Give(new Command(0, OrderKind.LayMines, High - 9, -1, [world.IdOf(crew)], CellEnd: High + 16));
        for (int t = 0; t < 12 * Second; t++) match.Step();
        Assert.NotEmpty(world.Mines);
        Match copy = MatchState.Load(state.Save()).Match;
        Assert.Equal(match.Fingerprint(), copy.Fingerprint());
        for (int t = 0; t < 40 * Second; t++) { match.Step(); copy.Step(); }
        Assert.Equal(match.Fingerprint(), copy.Fingerprint());
        Assert.Equal(world.Mines, copy.World.Mines);
    }

    [Fact]
    public void Fields_have_the_places_that_the_screen_shows()
    {
        Assert.Equal(5, MineField.Places(Map, false, High, High, false).Count);
        Assert.Equal(4, MineField.Places(Map, false, High, High + 11, false).Count);
        Assert.Equal(MineField.MostAtOnce, MineField.Places(Map, false, High - 60, High + 60, false).Count);
        List<int> area = MineField.Places(Map, true, High - 12, High + 12 + 12 * Map.Width, true);
        Assert.InRange(area.Count, 12, 15);
        Assert.Equal(area.Count, area.Distinct().Count());
    }
}
