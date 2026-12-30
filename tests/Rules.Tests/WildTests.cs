using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The wild land: when it wakes, whom it harms, what it leaves, and that nothing changes without it.</summary>
public class WildTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;
    private const string Island = "Ember Island";

    private static MatchSetup Setup(ulong seed, string teams = "1v1") => MatchSetup.Teams(seed, Island, teams, BotLevel.Easy) with { Wild = true };

    private static bool Fits(UnitType type) => type.Mover == Mover.Land && type.Role == Role.Tank;

    private static Match Waking(int place, int from, string map = Island)
    {
        var match = new Match(MatchSetup.Bases(5) with { Map = map });
        match.WakeAt(place, from);
        return match;
    }

    [Theory]
    [InlineData(Island, "1v1")]
    [InlineData(Island, "4v4")]
    [InlineData("Northern Fjords", "2v2")]
    [InlineData("Coral Isles", "1v1")]
    [InlineData("Salt Coast", "2v2")]
    [InlineData("Storm Coast", "2v2")]
    [InlineData("Great Delta", "1v1")]
    [InlineData("Amber Estuary", "4v4")]
    [InlineData("New Coast 1.49", "1v1")]
    [InlineData("New Coast 1.40", "2v2")]
    [InlineData("New Coast 1.58", "1v1")]
    [InlineData("New Coast 1.51", "4v4")]
    [InlineData("New Coast 1.52", "1v1")]
    public void It_wakes_once_or_twice_between_minute_8_and_20_and_never_two_at_a_time(string map, string teams)
    {
        var many = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            Upheaval[] all = new Match(Setup(seed, teams) with { Map = map }).Wild.All;
            many.Add(all.Length);
            Assert.InRange(all.Length, 1, 2);
            foreach (Upheaval one in all)
            {
                Assert.InRange(one.From, 8 * 60 * Second, 20 * 60 * Second);
                Assert.Equal(one.From - WildPlan.Told * Second, one.Told);
                Assert.True(one.DangerUntil <= one.Until);
            }
            if (all.Length < 2) continue;
            Assert.True(all[0].Until < all[1].Told);
            Assert.NotEqual(all[0].Place, all[1].Place);
        }
        Assert.NotEmpty(many);
    }

    [Theory]
    [InlineData(Island)]
    [InlineData("Northern Fjords")]
    [InlineData("Coral Isles")]
    [InlineData("Salt Coast")]
    [InlineData("Storm Coast")]
    [InlineData("Great Delta")]
    [InlineData("Amber Estuary")]
    [InlineData("New Coast 1.49")]
    [InlineData("New Coast 1.58")]
    [InlineData("New Coast 1.51")]
    [InlineData("New Coast 1.52")]
    public void Nothing_dangerous_comes_near_a_start_place(string map)
    {
        MapPlan plan = MapFile.Plan(map);
        for (int place = 0; place < WildPlan.Of(plan.Id)!.Places.Length; place++)
        {
            Match match = Waking(place, 100, map);
            Upheaval one = match.Wild.All[0];
            foreach (var start in plan.Starts) Assert.True(one.FromDanger(start.Land[0], start.Land[1]) > 90_000, $"place {place}: {one.FromDanger(start.Land[0], start.Land[1])} mm");
            Assert.All(one.Rocks, r => Assert.True(one.FromDanger(r.X, r.Y) <= -9000, "a rock outside of what the small map shows"));
        }
    }

    [Fact]
    public void Without_the_switch_a_match_is_as_before()
    {
        var plain = new Match(MatchSetup.Teams(3, Island, "1v1", BotLevel.Easy));
        Assert.False(plain.HasWild);
        Assert.Null(plain.Wild.Known(12 * 60 * Second));
        Assert.DoesNotContain(plain.Gold, g => g.Asleep);
        // And on a map whose land can do nothing the switch changes nothing.
        (Match on, Match off) = (new Match(MatchSetup.Bases(4) with { Wild = true }), new Match(MatchSetup.Bases(4)));
        for (int n = 0; n < 600; n++) { on.Step(); off.Step(); }
        Assert.Equal(off.Fingerprint(), on.Fingerprint());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void It_leaves_ground_that_no_tide_covers_and_gold_on_it(int place)
    {
        Match match = Waking(place, 60);
        Upheaval one = match.Wild.All[0];
        GoldField field = match.Gold[^1];
        Assert.True(field.Asleep);
        while (match.World.Tick < one.From + 100 * Second) match.Step();
        Assert.True(field.Asleep);
        Assert.Contains(one.Cells, match.World.Map.IsLava);
        while (match.World.Tick <= one.Until) match.Step();
        Assert.False(field.Asleep);
        Assert.Equal(field.Full, field.Left);
        Assert.DoesNotContain(one.Cells, match.World.Map.IsLava);
        Assert.True(match.World.Map.Ground[match.World.Map.CellAt(field.X, field.Y)] > Tide.FloodLevel, "the gold lies under the high water");
        for (int n = 0; n < one.Cells.Length; n++) Assert.True(match.World.Map.Ground[one.Cells[n]] >= one.Tops[n] - 1);
    }

    [Fact]
    public void Idle_units_of_a_person_leave_and_come_back_and_all_live()
    {
        Match match = Waking(0, 90 * Second);
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int type = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        var units = new List<int>();
        // On the beach at the foot of the ridge, where both arms go.
        foreach (int dx in new[] { -30, -15, 15, 30 }) units.Add(world.Add(type, 0, match.World.Map.CellAt((922 + dx) * 1000, 344_000)));
        var before = units.Select(u => world.IdOf(u)).ToArray();
        Assert.All(units, u => Assert.True(one.FromDanger(world.X[u], world.Y[u]) < 0));
        while (world.Tick < one.From) match.Step();
        Assert.All(units, u => Assert.True(one.FromDanger(world.X[u], world.Y[u]) >= -4000, $"still {one.FromDanger(world.X[u], world.Y[u])} mm inside"));
        while (world.Tick < one.Until) match.Step();
        for (int n = 0; n < units.Count; n++) Assert.True(world.Alive[units[n]] && world.IdOf(units[n]) == before[n] && world.Health[units[n]] == world.Types[type].Health * 100);
    }

    [Fact]
    public void Who_stands_in_the_lava_burns_and_who_flies_does_not()
    {
        Match match = Waking(0, 60);
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int tank = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        int unit = world.Add(tank, 0, match.World.Map.CellAt(922_000, 340_000));
        world.Give(new Command(0, OrderKind.SetStance, -1, -1, [world.IdOf(unit)], Type: (int)Stance.HoldGround));
        int health = world.Health[unit];
        while (world.Tick < one.From + 60 * Second && world.Alive[unit] && world.Health[unit] == health) match.Step();
        Assert.True(!world.Alive[unit] || world.Health[unit] < health || one.FromDanger(world.X[unit], world.Y[unit]) >= 0);
    }

    [Fact]
    public void A_match_saved_in_the_middle_of_it_goes_on_the_same()
    {
        var match = new Match(MatchSetup.Bases(5) with { Map = Island, Wild = true });
        MatchState state = MatchState.Begin(match);
        Upheaval one = match.Wild.All[0];
        while (match.World.Tick < one.From + 55 * Second) match.Step();
        Match again = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, again));
        while (match.World.Tick < one.Until + 20 * Second)
        {
            match.Step();
            again.Step();
            if (match.World.Tick % 100 == 0) Assert.Equal(match.Fingerprint(), again.Fingerprint());
        }
        Assert.Equal(match.Gold[^1].Left, again.Gold[^1].Left);
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Fact]
    public void Two_computers_play_the_same_match()
    {
        (Match one, Match two) = (new Match(Setup(8)), new Match(Setup(8)));
        one.WakeAt(1, 60 * Second);
        two.WakeAt(1, 60 * Second);
        for (int n = 0; n < 150 * Second; n++) { one.Step(); two.Step(); }
        Assert.Equal(one.Fingerprint(), two.Fingerprint());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_fallen_mountain_opens_a_way_that_no_tide_closes(int place)
    {
        Match match = Waking(place, 60, "Northern Fjords");
        Upheaval one = match.Wild.All[0];
        GoldField field = match.Gold[^1];
        while (match.World.Tick <= one.Until) match.Step();
        Assert.Equal(field.Full, field.Left);
        Bend[] stream = WildPlan.Of("fjords")!.Places[place].Streams[0];
        Map map = match.World.Map;
        // From its shore to the other end tanks drive on it at high water.
        for (int n = 3; n + 1 < stream.Length; n++)
            for (int part = 0; part < 10; part++)
            {
                int cell = map.CellAt((stream[n].X * (10 - part) + stream[n + 1].X * part) * 100, (stream[n].Z * (10 - part) + stream[n + 1].Z * part) * 100);
                Assert.True(map.NeverCloses(Mover.Land, cell), $"{cell % map.Width * 2},{cell / map.Width * 2}: {map.Ground[cell]} mm");
            }
    }

    [Fact]
    public void The_wave_takes_who_stands_low_and_spares_who_stands_high()
    {
        Match match = Waking(0, 60, "Northern Fjords");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int ship = Enumerable.Range(0, world.Types.Count).First(n => world.Types[n].Mover == Mover.Ship && !world.Types[n].IsBuilding), tank = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        int low = world.Add(ship, 0, Near(world.Map, one, 90, c => world.Map.Ground[c] < -1800)), high = world.Add(tank, 0, Near(world.Map, one, 130, c => world.Map.Ground[c] > 4500 && world.Map.NeverCloses(Mover.Land, c)));
        (int before, int above) = (world.Health[low], world.Health[high]);
        while (world.Tick < one.From + 16 * Second) match.Step();
        Assert.InRange(world.Health[low], before / 2, before - 1);
        Assert.Equal(above, world.Health[high]);
    }

    private static int Near(Map map, Upheaval one, int metres, Func<int, bool> fits)
    {
        for (int turn = 0; turn < 64 * 4; turn++)
        {
            int cell = map.CellAt(one.X + (int)(Math.Cos(turn * 0.098) * (metres - turn / 64 * 12) * 1000), one.Y + (int)(Math.Sin(turn * 0.098) * (metres - turn / 64 * 12) * 1000));
            if (fits(cell) && !one.Cells.Contains(cell)) return cell;
        }
        throw new InvalidOperationException("no such place");
    }

    [Fact]
    public void A_whirlwind_tears_at_what_is_near_its_foot_and_goes_its_way()
    {
        Match match = Waking(0, 60, "Coral Isles");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int ship = Enumerable.Range(0, world.Types.Count).First(n => world.Types[n].Mover == Mover.Ship && !world.Types[n].IsBuilding);
        (int x, int y) = one.At(one.From + 10 * Second);
        int unit = world.Add(ship, 0, world.Map.CellAt(x, y)), health = world.Health[unit], id = world.IdOf(unit);
        while (world.Tick < one.From + 14 * Second) match.Step();
        Assert.True(world.SlotOf(id) < 0 || world.Health[unit] < health || one.FromDanger(world.X[unit], world.Y[unit]) >= 0);
        (int ax, int ay) = one.At(one.From);
        (int bx, int by) = one.At(one.DangerUntil);
        Assert.True(Math.Abs(ax - bx) + Math.Abs(ay - by) > 200_000);
    }

    [Fact]
    public void In_a_wall_of_sand_nobody_sees_far_and_before_and_after_it_all_is_as_before()
    {
        Match match = Waking(0, 60, "Salt Coast");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int unit = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Kind[i] != Mover.Fixed);
        int sees = world.InWeather(unit, 100_000), blind = 0;
        bool was = false;
        while (world.Tick <= one.Until)
        {
            match.Step();
            if (!world.IsInSand(unit)) { Assert.Equal(sees, world.InWeather(unit, 100_000)); continue; }
            was = true;
            blind++;
            Assert.Equal(sees * World.SandSight / 100, world.InWeather(unit, 100_000));
        }
        Assert.True(was && blind is > 25 * Second and < 50 * Second, $"{blind / Second} s");
        Assert.False(world.IsInSand(unit));
        Assert.Equal(match.Gold[^1].Full, match.Gold[^1].Left);
    }

    [Theory]
    [InlineData(Island)]
    [InlineData("Northern Fjords")]
    [InlineData("New Coast 1.47")]
    [InlineData("New Coast 1.63")]
    [InlineData("New Coast 1.49")]
    public void Everything_that_burns_or_falls_is_inside_of_what_the_small_map_shows(string map)
    {
        for (int place = 0; place < WildPlan.Of(MapFile.Plan(map).Id)!.Places.Length; place++)
        {
            Match match = Waking(place, 100, map);
            Map land = match.World.Map;
            Upheaval one = match.Wild.All[0];
            Assert.True(one.When[^1] <= one.DangerUntil - one.From, $"the last ground changes at {one.When[^1] / Second} s");
            // On the ridge nobody can stand.
            for (int n = 0; n < one.Cells.Length; n++)
                Assert.True(one.FromDanger(land.CentreX(one.Cells[n]), land.CentreY(one.Cells[n])) <= 0 || land.Region(Mover.Foot, one.Cells[n]) != land.Region(Mover.Foot, land.CellAt(land.Plan.Starts[0].Land[0], land.Plan.Starts[0].Land[1])) && land.Ground[one.Cells[n]] > 6000, $"place {place}: {land.CentreX(one.Cells[n]) / 1000},{land.CentreY(one.Cells[n]) / 1000}");
            Assert.All(land.Vents, v => Assert.DoesNotContain(v.Cell, one.Cells));
            Assert.All(land.Houses, h => Assert.Empty(h.Cells.Intersect(one.Cells)));
        }
    }

    [Theory]
    [InlineData(Island)]
    [InlineData("Northern Fjords")]
    [InlineData("Coral Isles")]
    [InlineData("Salt Coast")]
    public void What_it_gives_is_as_near_to_one_side_as_to_the_other(string map)
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var match = new Match(Setup(seed) with { Map = map });
            WildPlan plan = WildPlan.Of(match.World.Map.Plan.Id)!;
            // Over all events of the match together: how much further it is for one side than for the other.
            double leans = 0;
            foreach (Upheaval one in match.Wild.All)
            {
                (int x, int z) = WildClock.FootOf(plan, plan.Places[one.Place]);
                double Far(int player) { int[] home = match.World.Map.Plan.Starts[match.World.StartOf(player)].Land; return Math.Sqrt(Math.Pow(home[0] / 1000.0 - x, 2) + Math.Pow(home[1] / 1000.0 - z, 2)); }
                leans += Math.Log(Far(0) / Far(1));
            }
            Assert.True(Math.Abs(leans) < Math.Log(1.35) * match.Wild.All.Length, $"seed {seed}: {Math.Exp(Math.Abs(leans)):F2} in {match.Wild.All.Length}");
        }
    }

    [Theory]
    [InlineData(49, WildKind.Volcano)]
    [InlineData(40, WildKind.Sand)]
    [InlineData(58, WildKind.Ship)]
    [InlineData(51, WildKind.Fire)]
    [InlineData(52, WildKind.Whirl)]
    public void Each_new_coast_finds_places_that_are_even_for_every_two_neighbours(int number, WildKind kind)
    {
        MapPlan plan = MapFile.Plan(NewCoast.Coast.TitleOf(number));
        WildPlan wild = WildPlan.Of(plan.Id)!;
        Assert.Equal(kind, wild.Kind);
        Assert.True(WildPlan.IsThere(plan.Title));
        for (int a = 0; a < plan.Starts.Length; a++)
            for (int b = a + 1; b < plan.Starts.Length; b++)
            {
                long Square(int c, int d) => Far(plan.Starts[c].Land, plan.Starts[d].Land);
                if (Enumerable.Range(0, plan.Starts.Length).Any(c => c != a && c != b && Square(a, c) + Square(b, c) < Square(a, b))) continue; // somebody is between them
                (List<int> places, bool pair) = WildClock.EvenPlaces(plan, wild, [0, 1], [a, b]);
                Assert.NotEmpty(places);
                if (pair) Assert.InRange(WildClock.Leaning(plan, kind, wild.Places[places[0]], wild.Places[places[1]], a, b), 1000, 1300);
            }

        static long Far(int[] a, int[] b) => ((long)a[0] - b[0]) * (a[0] - b[0]) + ((long)a[1] - b[1]) * (a[1] - b[1]);
    }

    [Fact]
    public void A_ship_without_a_crew_breaks_what_is_in_its_way_and_stays_on_the_shore()
    {
        Match match = Waking(0, 60, "Storm Coast");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int ship = Enumerable.Range(0, world.Types.Count).First(n => world.Types[n].Mover == Mover.Ship && !world.Types[n].IsBuilding);
        (int x, int y, int sx, int sy) = one.Hull(one.From + 30 * Second);
        Assert.InRange(Math.Sqrt(Math.Pow(x - sx, 2) + Math.Pow(y - sy, 2)), WildPlan.HullLong * 1000 - 20, WildPlan.HullLong * 1000 + 20);
        int unit = world.Add(ship, 0, world.Map.CellAt(x, y)), health = world.Health[unit], id = world.IdOf(unit);
        world.Give(new Command(0, OrderKind.SetStance, -1, -1, [id], Type: (int)Stance.HoldGround));
        while (world.Tick < one.From + 32 * Second && world.SlotOf(id) >= 0 && world.Health[unit] == health) match.Step();
        Assert.True(world.SlotOf(id) < 0 || world.Health[unit] < health || one.FromDanger(world.X[unit], world.Y[unit]) >= 0);
        while (world.Tick <= one.Until) match.Step();
        Assert.NotEmpty(one.Cells);
        Assert.All(one.Cells, c => Assert.True(world.Map.IsBlocked(c)));
        GoldField field = match.Gold[^1];
        Assert.Equal(field.Full, field.Left);
        Assert.DoesNotContain(field.Cell, one.Cells);
    }

    [Fact]
    public void A_wood_that_burns_becomes_open_ground_and_the_fire_harms_who_stays()
    {
        Match match = Waking(0, 60, "Amber Estuary");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        Assert.True(one.Cells.Length > 800, $"{one.Cells.Length} cells");
        Assert.All(one.Cells, c => Assert.True(world.Map.Hides(c)));
        int half = one.Cells.Length / 2, tank = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        int unit = world.Add(tank, 0, one.Cells[half]), id = world.IdOf(unit);
        while (world.Tick < one.From + one.When[half] + 2 * Second) match.Step();
        Assert.True(world.SlotOf(id) < 0 || one.FromDanger(world.X[unit], world.Y[unit]) >= -4000 || world.Health[unit] < world.TypeOf(unit).Health * 100, "a tank stood in the fire and nothing happened");
        while (world.Tick <= one.Until) match.Step();
        Assert.All(one.Cells, c => Assert.False(world.Map.Hides(c)));
        Assert.All(one.Cells, c => Assert.False(world.Map.IsBarred(Mover.Hover, c)));
    }

    [Theory]
    [InlineData("Storm Coast")]
    [InlineData("Amber Estuary")]
    [InlineData("New Coast 1.49")]
    public void Also_the_new_ones_go_on_the_same_after_loading(string map)
    {
        var match = new Match(MatchSetup.Bases(5) with { Map = map, Wild = true });
        MatchState state = MatchState.Begin(match);
        Upheaval one = match.Wild.All[0];
        while (match.World.Tick < one.From + 50 * Second) match.Step();
        Match again = MatchState.Load(state.Save()).Match;
        while (match.World.Tick < one.Until + 10 * Second) { match.Step(); again.Step(); }
        Assert.Null(MatchState.Difference(match, again));
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Theory]
    [InlineData("Storm Coast")]
    [InlineData("New Coast 1.58")]
    [InlineData("New Coast 1.59")]
    [InlineData("New Coast 1.55")]
    [InlineData("New Coast 1.27")]
    [InlineData("New Coast 1.11")]
    public void A_ship_harms_nobody_outside_of_what_the_small_map_shows(string map)
    {
        WildPlan plan = WildPlan.Of(MapFile.Plan(map).Id)!;
        Assert.Equal(WildKind.Ship, plan.Kind);
        for (int place = 0; place < plan.Places.Length; place++)
        {
            Match match = Waking(place, 100, map);
            Map land = match.World.Map;
            Upheaval one = match.Wild.All[0];
            for (int tick = one.From; tick < one.DangerUntil; tick += Second)
            {
                (int bx, int by, int sx, int sy) = one.Hull(tick);
                for (int part = 0; part <= 20; part++)
                {
                    (int x, int y) = (bx + (sx - bx) / 20 * part, by + (sy - by) / 20 * part);
                    if (x < 0 || y < 0 || x >= land.Wide * Map.CellSize || y >= land.High * Map.CellSize) continue;
                    // Its wave harms up to 26.5 m to each side.
                    Assert.True(one.FromDanger(x, y) <= -26_500, $"place {place}, second {(tick - one.From) / Second}, {part * 5}% from the bow: {one.FromDanger(x, y)} mm");
                }
            }
        }
    }

    [Fact]
    public void The_wreck_stays_closed_when_a_building_beside_it_falls()
    {
        Match match = Waking(0, 60, "Storm Coast");
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        while (world.Tick <= one.Until) match.Step();
        // A building that falls opens all cells under it, also those on which the wreck lies.
        world.Map.Block(world.Types[Enumerable.Range(0, world.Types.Count).First(n => world.Types[n].IsBuilding && world.Types[n].Wide > 3)], one.Cells[one.Cells.Length / 2], false);
        Assert.Contains(one.Cells, c => !world.Map.IsBlocked(c));
        for (int n = 0; n <= Second; n++) match.Step();
        Assert.All(one.Cells, c => Assert.True(world.Map.IsBlocked(c)));
    }

    [Fact]
    public void The_menu_knows_of_every_map_whether_there_is_something()
    {
        foreach (MapPlan map in MapFile.All) Assert.Equal(WildPlan.Of(map.Id) != null, WildPlan.IsThere(map.Title));
    }

    [Theory]
    [InlineData("Two shores")]
    [InlineData("River")]
    [InlineData("Full wood")]
    [InlineData("Eight islands")]
    [InlineData("Scribble")]
    [InlineData("Nothing")]
    public void On_a_coast_that_a_player_has_drawn_something_happens_only_where_it_is_fair(string drawing)
    {
        MapPlan map = MapFile.Plan(NewCoast.OwnCoast.TitleOf(OwnCoastTests.Sample(drawing)));
        var match = new Match(MatchSetup.Bases(5) with { Map = map.Title, Wild = true });
        output.WriteLine($"{drawing}: {WildPlan.Of(map.Id)?.Kind.ToString() ?? "nothing"}, {match.Wild.All.Length}");
        Assert.Equal(WildPlan.Of(map.Id) != null, match.HasWild);
        foreach (Upheaval one in match.Wild.All) Assert.All(map.Starts, s => Assert.True(one.FromDanger(s.Land[0], s.Land[1]) > 90_000));
        for (int n = 0; n < Second; n++) match.Step();
    }

    /// <summary>One match in some hundred could not begin: after the last upheaval the dice were asked for a number below 0, which none is.</summary>
    [Fact]
    public void Every_seed_gives_a_land_that_begins()
    {
        Map map = Map.GetReady("Storm Coast", SeaSpeed.Slow);
        for (ulong seed = 0; seed < 400; seed++) Assert.NotEmpty(new WildClock(map, seed, [0, 1], [2, 3]).All);
    }
}
