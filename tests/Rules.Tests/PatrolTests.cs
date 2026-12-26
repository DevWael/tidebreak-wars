using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A patrol goes on for ever, fights on the way, and never drowns.</summary>
public class PatrolTests
{
    private static readonly int Home = Today.Home(0, Mover.Land), Vent = Today.Vent(1);
    private static int Type(string id) => Catalogue.Standard.Find(id);
    private static World New(SeaSpeed sea = SeaSpeed.Normal) => new(1, 60, WorldSettings.Match, map: new Map(sea: sea));
    private static void Run(World world, int ticks, Action? each = null) { for (int t = 0; t < ticks; t++) { world.Step(); each?.Invoke(); } }
    private static void Patrol(World world, int cell, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Patrol, cell, -1, [.. units.Select(world.IdOf)], Queue: queue));
    private static void Close(World world, int cell, params int[] units) => world.Give(new Command(0, OrderKind.Patrol, cell, -1, [.. units.Select(world.IdOf)], CellEnd: cell, Queue: true));
    private static bool At(World world, int i, int cell, int metres = 14) => Math.Sqrt(Math.Pow(world.X[i] - Grid.CentreX(cell), 2) + Math.Pow(world.Y[i] - Grid.CentreY(cell), 2)) < metres * 1000;

    /// <summary>The numbers of the points in the order in which a unit comes to them.</summary>
    private static List<int> Visits(World world, int unit, int ticks, params int[] points)
    {
        var visits = new List<int>();
        Run(world, ticks, () => { for (int n = 0; n < points.Length; n++) if (At(world, unit, points[n]) && (visits.Count == 0 || visits[^1] != n)) visits.Add(n); });
        return visits;
    }

    [Theory]
    [InlineData(Mover.Land)]
    [InlineData(Mover.Hover)]
    [InlineData(Mover.Ship)]
    public void It_goes_there_and_back_for_ever(Mover mover)
    {
        World world = New();
        int start = Today.Home(0, mover), unit = world.Add(mover, 0, start), there = start + (mover == Mover.Ship ? 40 : 30);
        start = world.CellOf(unit);
        Patrol(world, there, false, unit);
        Assert.Equal([0, 1, 0, 1, 0], Visits(world, unit, 2400, start, there).Take(5));
        Assert.Equal(OrderKind.Patrol, world.OrderOf(unit));
        Assert.Equal(2, world.PatrolOf(unit).Points.Length);
        world.Give(new Command(0, OrderKind.None, -1, -1, [unit]));
        Run(world, 5);
        Assert.Equal((OrderKind.None, false), (world.OrderOf(unit), world.IsMoving(unit)));
        Assert.Empty(world.PatrolOf(unit).Points);
    }

    [Fact]
    public void Three_points_are_a_way_there_and_back_and_a_closed_one_is_a_circle()
    {
        foreach (bool closed in new[] { false, true })
        {
            World world = New();
            int unit = world.Add(Mover.Hover, 0, Home), start = world.CellOf(unit), a = start + 24, b = a - 22 * Grid.Width;
            Patrol(world, a, false, unit);
            Patrol(world, b, true, unit);
            if (closed) Close(world, start, unit);
            Assert.Equal(closed ? [0, 1, 2, 0, 1, 2, 0] : [0, 1, 2, 1, 0, 1, 2], Visits(world, unit, 1500, start, a, b).Take(7));
            Assert.Equal(closed, world.PatrolOf(unit).Circle);
        }
    }

    [Fact]
    public void A_point_can_be_added_on_the_way_there_and_on_the_way_back()
    {
        World world = New();
        int unit = world.Add(Mover.Hover, 0, Home), start = world.CellOf(unit), a = start + 24, b = a - 22 * Grid.Width;
        Patrol(world, a, false, unit);
        while (world.PatrolOf(unit) is not { Next: 0, Points.Length: 2 }) world.Step();
        Patrol(world, b, true, unit);
        Run(world, 5);
        Assert.Equal((3, 0), (world.PatrolOf(unit).Points.Length, world.PatrolOf(unit).Next)); // first it goes back, as it was about to
        Assert.Equal([0, 1, 2, 1, 0], Visits(world, unit, 1500, start, a, b).SkipWhile(v => v != 0).Take(5));
    }

    [Fact]
    public void Who_has_begun_the_next_round_does_not_wait_for_a_whole_round_when_a_point_is_added()
    {
        World world = New();
        int[] units = [world.Add(Mover.Hover, 0, Home), world.Add(Mover.Hover, 0, Home + 6)];
        int start = world.CellOf(units[0]), a = start + 24, b = a - 22 * Grid.Width;
        Patrol(world, a, false, units);
        while (units.Select(i => world.PatrolOf(i).Next).Distinct().Count() == 1 || world.Tick < 300) world.Step(); // one has turned, the other not yet
        Patrol(world, b, true, units);
        int apart = 0;
        Run(world, 1600, () => { if (world.DistanceBetween(units[0], units[1]) > 50_000L * 50_000) apart++; });
        Assert.True(apart < 60, $"{apart} ticks apart");
    }

    [Fact]
    public void It_says_whether_it_is_on_the_way_back()
    {
        World world = New();
        int unit = world.Add(Mover.Hover, 0, Home), start = world.CellOf(unit);
        Patrol(world, start + 24, false, unit);
        Patrol(world, start + 24 - 22 * Grid.Width, true, unit);
        var seen = new HashSet<(int, bool)>();
        Run(world, 900, () => seen.Add((world.PatrolOf(unit).Next, world.PatrolOf(unit).Back)));
        Assert.Contains((1, false), seen);
        Assert.Contains((1, true), seen);
        Assert.DoesNotContain((2, true), seen);
        Patrol(world, start + 30, false, unit); // a new one always begins on the way there
        Run(world, 2);
        Assert.Equal((1, false), (world.PatrolOf(unit).Next, world.PatrolOf(unit).Back));
    }

    [Fact]
    public void Behind_other_orders_it_begins_where_those_end_and_with_more_behind_it_goes_round_once()
    {
        World world = New();
        int unit = world.Add(Mover.Hover, 0, Home), start = world.CellOf(unit), first = start - 24, there = first - 22 * Grid.Width, last = start + 28;
        world.Give(new Command(0, OrderKind.Move, first, -1, [unit], Queue: true));
        Patrol(world, there, true, unit);
        world.Give(new Command(0, OrderKind.Move, last, -1, [unit], Queue: true));
        Assert.Equal([0, 1, 2, 1, 3], Visits(world, unit, 1500, start, first, there, last).Where((v, n) => n == 0 || v != 0));
        Assert.Equal(OrderKind.None, world.OrderOf(unit));
        Assert.Empty(world.PlanOf(unit));
    }

    [Fact]
    public void The_group_stays_together_at_the_speed_of_the_slowest()
    {
        World world = New();
        int[] units = [world.Add(Type("halberd"), 0, Home), world.Add(Type("skiff-lancer"), 0, Home + 4), world.Add(Type("riflemen"), 0, Home - 4), world.Add(Type("gull"), 0, Home)];
        Patrol(world, Home + 45, false, units);
        double widest = 0;
        int legs = 0, before = 1;
        Run(world, 3000, () =>
        {
            widest = Math.Max(widest, units.Max(i => units.Max(j => Math.Sqrt(world.DistanceBetween(i, j)) / 1000)));
            if (world.PatrolOf(units[2]).Next != before) (legs, before) = (legs + 1, world.PatrolOf(units[2]).Next);
        });
        Assert.True(legs >= 3, $"{legs} legs");
        Assert.True(widest < 60, $"{widest:F0} m apart");
    }

    [Fact]
    public void It_fights_on_the_way_and_goes_on_with_the_same_leg()
    {
        World world = New();
        int unit = world.Add(Type("halberd"), 0, Home), start = world.CellOf(unit), there = start + 50;
        int enemy = world.Add(Type("skiff-lancer"), 1, start + 36);
        world.Stances[enemy] = Stance.HoldGround;
        Patrol(world, there, false, unit);
        Run(world, 1400);
        Assert.False(world.Alive[enemy]);
        Assert.Contains(1, Visits(world, unit, 900, start, there));
        Assert.Equal(OrderKind.Patrol, world.OrderOf(unit));
    }

    [Fact]
    public void Hold_fire_is_kept_on_patrol()
    {
        World world = New();
        int unit = world.Add(Type("halberd"), 0, Home), enemy = world.Add(Type("skiff-lancer"), 1, Home + 20);
        world.Stances[unit] = world.Stances[enemy] = Stance.HoldFire;
        Patrol(world, Home + 40, false, unit);
        int full = world.Health[enemy];
        Assert.Contains(1, Visits(world, unit, 800, Home, Home + 40));
        Assert.Equal(full, world.Health[enemy]);
    }

    [Theory]
    [InlineData(Stance.Guard)]
    [InlineData(Stance.Aggressive)]
    public void Nobody_lures_a_patrol_far_away(Stance stance)
    {
        World world = New();
        int unit = world.Add(Type("halberd"), 0, Home), start = world.CellOf(unit);
        world.Stances[unit] = stance;
        int bait = world.Add(Type("skiff-lancer"), 1, start - 45 * Grid.Width);
        world.Stances[bait] = Stance.HoldFire;
        Patrol(world, start + 40, false, unit);
        double furthest = 0;
        Run(world, 3000, () =>
        {
            if (!world.Alive[bait]) return;
            world.Health[bait] = 42_000;
            furthest = Math.Max(furthest, Math.Abs(world.Y[unit] - Grid.CentreY(start)) / 1000.0);
            // It always stays just out of reach.
            if (world.Tick % 20 == 0 && world.DistanceBetween(unit, bait) < 75_000L * 75_000) world.Give(new Command(1, OrderKind.Move, Math.Max(3 * Grid.Width, world.CellOf(bait) - 12 * Grid.Width), -1, [world.IdOf(bait)]));
        });
        Assert.True(furthest < (stance == Stance.Guard ? 45 : 75), $"{furthest:F0} m");
        Assert.True(Visits(world, unit, 1500, start, start + 40).Count > 1);
    }

    public static TheoryData<SeaSpeed, string, int> Seas()
    {
        var all = new TheoryData<SeaSpeed, string, int>();
        foreach (SeaSpeed sea in Enum.GetValues<SeaSpeed>()) foreach (string type in new[] { "halberd", "skiff-lancer", "riflemen", "lamplighter", "pike", "gun-truck" }) all.Add(sea, type, 0);
        return all;
    }

    /// <summary>Through whole tides, over the flats, for everybody and at every speed of the sea.</summary>
    [Theory]
    [MemberData(nameof(Seas))]
    public void Nobody_drowns_or_runs_aground_on_patrol_over_the_flats(SeaSpeed sea, string type, int late)
    {
        World world = New(sea);
        Mover mover = Catalogue.Standard[Type(type)].Mover;
        int start = Today.Home(0, mover);
        for (int t = 0; t < late; t++) world.Step();
        int[] units = [.. Enumerable.Range(0, 4).Select(_ => world.Add(Type(type), 0, start))];
        Patrol(world, Vent, false, units);
        Patrol(world, start + 20, true, units);
        int visits = 0;
        bool there = false;
        Run(world, world.Map.Clock.Cycle * 3 / 2, () =>
        {
            Assert.All(units, i => Assert.True(world.Alive[i]));
            bool now = At(world, units[0], Vent, 25);
            if (now && !there) visits++;
            there = now;
        });
        Assert.All(units, i => { Assert.Equal(OrderKind.Patrol, world.OrderOf(i)); Assert.Equal(world.TypeOf(i).Health * 100, world.Health[i]); });
        Assert.True(world.CaughtByKind[(int)mover] < 20, $"{world.CaughtByKind[(int)mover]} ticks in the water");
        bool everOpen = world.Map.EverOpen(Map.Shore(mover), Vent);
        if (everOpen) Assert.True(visits >= 1, $"{visits} visits");
        Assert.Equal(0, world.LostToWater[0]);
    }

    [Fact]
    public void A_closed_point_is_left_out_and_with_two_points_it_waits_for_the_sea()
    {
        World world = New();
        while (world.Tick < Tide.FloodAt) world.Step();
        int three = world.Add(Type("halberd"), 0, Home), two = world.Add(Type("halberd"), 0, Home - 12 * Grid.Width), start = world.CellOf(three), other = start + 26;
        Patrol(world, Vent, false, three);
        Patrol(world, other, true, three);
        Patrol(world, Vent, false, two);
        int searches = 0;
        List<int> visits = [];
        for (int t = 0; t < 2400; t++) { world.Step(); searches += world.Searches; int at = At(world, three, start) ? 0 : At(world, three, other) ? 2 : -1; if (at >= 0 && (visits.Count == 0 || visits[^1] != at)) visits.Add(at); }
        Assert.True(visits.Count >= 4, string.Join(" ", visits)); // it goes on between the two that are dry
        Assert.True(world.Map.IsSafe(0, Mover.Land, world.CellOf(two)));
        Assert.True(searches < 200, $"{searches} searches");
        Assert.Contains(1, Visits(world, two, Tide.Cycle, start, Vent)); // after the Flood
        Assert.True(world.Alive[two] && world.Alive[three]);
    }

    [Fact]
    public void A_patrol_that_leads_nowhere_costs_nothing_and_harms_nobody()
    {
        World world = New(SeaSpeed.HighWater);
        int tank = world.Add(Type("halberd"), 0, Home), ship = world.Add(Type("lamplighter"), 0, Today.Home(0, Mover.Ship));
        Patrol(world, world.CellOf(tank), false, tank);
        Patrol(world, Vent, true, tank);
        Patrol(world, Home, false, ship);
        long searches = 0;
        Run(world, 4000, () => searches += world.Searches);
        Assert.True(world.Alive[tank] && world.Alive[ship]);
        Assert.True(searches < 150, $"{searches} searches");
        Patrol(world, Home + 20, false, tank);
        Run(world, 5);
        Assert.True(world.IsMoving(tank));
    }

    [Fact]
    public void It_sets_the_match_up_again_in_the_same_way_and_other_matches_keep_their_number()
    {
        ulong Play(bool patrol)
        {
            World world = New();
            int[] units = [.. Enumerable.Range(0, 5).Select(n => world.Add(Type("halberd"), 0, Home + 3 * n))];
            if (patrol) Patrol(world, Vent, false, units);
            Run(world, 900);
            return world.Fingerprint();
        }
        Assert.Equal(Play(true), Play(true));
        Assert.NotEqual(Play(true), Play(false));
    }

    [Fact]
    public void A_new_unit_in_an_old_slot_has_no_patrol()
    {
        var world = new World(1, 1, WorldSettings.Match);
        int unit = world.Add(Type("halberd"), 0, Home);
        Patrol(world, Home + 20, false, unit);
        Run(world, 10);
        world.Remove(unit);
        Assert.False(world.HasStanding(unit));
        Run(world, World.SlotFree + 5);
        Assert.Equal(unit, world.Add(Type("halberd"), 0, Home));
        Assert.Equal(OrderKind.None, world.OrderOf(unit));
    }

    // ---- Aircraft and submarines ----

    [Fact]
    public void A_jet_patrols_lands_when_it_has_nothing_left_and_goes_on()
    {
        var match = new Match(Today.Bases(5) with { StartMoney = 20_000 });
        World world = match.World;
        int field = world.Add(Type("airfield"), 0, Home + 22 * Grid.Width), jet = world.Add(Type("nightjar"), 0, Home + 22 * Grid.Width);
        int there = 60 * Grid.Width + 160, target = world.Add(Type("war-hangar"), 1, 60 * Grid.Width + 175);
        world.OpenEyes(mapKnown: true);
        match.Give(new Command(0, OrderKind.Patrol, there, -1, [world.IdOf(jet)]));
        int full = world.Health[target], landings = 0;
        AirState before = AirState.Flying;
        for (int t = 0; t < 2400; t++)
        {
            match.Step();
            if (world.Air[jet] == AirState.Landed && before != AirState.Landed) landings++;
            before = world.Air[jet];
        }
        Assert.True(landings >= 2, $"{landings} landings");
        Assert.True(world.Health[target] < full);
        Assert.Equal(OrderKind.Patrol, world.OrderOf(jet));
        Assert.True(world.Alive[field]);
    }

    [Fact]
    public void A_submarine_on_patrol_keeps_its_gun_silent_and_stays_hidden()
    {
        World world = New();
        while (world.Tick < Tide.FloodAt) world.Step();
        int harbour = Today.Home(0, Mover.Ship), boat = world.Add(Type("pike"), 0, harbour), truck = world.Add(Type("skiff-lancer"), 1, harbour + 20);
        world.Stances[truck] = Stance.HoldFire;
        Patrol(world, harbour + 30, false, boat);
        int up = 0, deep = 0;
        Run(world, 200);
        Run(world, 1200, () => { if (!world.IsDeep(world.CellOf(boat), world.Tick)) return; deep++; if (!world.IsUnder(boat)) up++; });
        Assert.True(deep > 300, $"{deep}");
        Assert.True(up < deep / 4, $"{up} of {deep}");
    }

    [Fact]
    public void A_scout_turns_round_before_what_would_shoot_it_down()
    {
        World world = New();
        int scout = world.Add(Type("gull"), 0, Home), start = world.CellOf(scout), left = start - 40;
        int flak = world.Add(Type("skyguard"), 1, Home + 70);
        Patrol(world, Home + 75, false, scout);
        Patrol(world, left, true, scout);
        Run(world, 2400);
        Assert.True(world.Alive[scout] && world.Alive[flak]);
        Assert.Equal(OrderKind.Patrol, world.OrderOf(scout));
    }
}
