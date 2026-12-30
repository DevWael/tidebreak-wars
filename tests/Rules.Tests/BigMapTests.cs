using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>What only happens on maps larger than 640 m: ways are looked for over blocks first, and sight must not cost what the map is large.</summary>
public class BigMapTests(ITestOutputHelper output)
{
    private static readonly Map _map = new(Map.PracticeEight);
    private static readonly string[] _kinds = ["halberd", "skiff-lancer", "lamplighter", "riflemen"];

    private static (int Start, int Goal, int Tick) Trip(Map map, UnitType type, Random64 dice, int phase, int least = 600)
    {
        int tick = map.Clock.Cycle + phase * map.Clock.Cycle / 4 + dice.Next(1500), start, goal;
        do start = dice.Next(map.Cells); while (!map.CanPark(type.Mover, start) || !map.EverOpen(type.Mover, start) || map.IsClosed(type.Mover, start, tick));
        for (int tries = 0; ; tries++)
        {
            goal = dice.Next(map.Cells);
            if (map.CanPark(type.Mover, goal) && map.EverOpen(type.Mover, goal) && map.Region(type.Mover, goal) == map.Region(type.Mover, start) && map.Between(start, goal) > least * 1000L * least * 1000) return (start, goal, tick);
            if (tries > 20_000) return Trip(map, type, dice, phase, least / 2); // a small piece of ground
        }
    }

    /// <summary>Goes along a way as a unit does: it waits where it has to, and never enters a closed cell.</summary>
    private static void Walk(Map map, UnitType type, int start, int goal, int tick, List<PathFinder.Stop> path)
    {
        long time = (long)tick << 4;
        int from = start;
        foreach ((int cell, int notBefore) in path)
        {
            int dx = cell % map.Width - from % map.Width, dy = cell / map.Width - from / map.Width, bit = (dy + 1) * 3 + dx + 1;
            Assert.True(Math.Max(Math.Abs(dx), Math.Abs(dy)) == 1 && (map.StepsFrom(type.Mover, from) >> (bit > 4 ? bit - 1 : bit) & 1) != 0, $"no step from {from} to {cell}");
            time += (dx != 0 && dy != 0 ? 2828 : 2000) * 16 / PathFinder.SpeedOn(map, type.Tread, type.Speed, cell, (int)(time >> 4));
            time = Math.Max(time, (long)notBefore << 4);
            int at = (int)(time >> 4);
            if (map.IsClosed(type.Mover, cell, at))
            {
                int wait = map.UntilOpen(type.Mover, cell, at);
                Assert.True(!map.IsClosed(type.Mover, from, at) && map.UntilClosed(type.Mover, from, at) >= wait, $"{type.Id} waits at {from} for {cell}, and the sea takes {from} first");
                time += (long)wait << 4;
            }
            from = cell;
        }
        Assert.Equal(goal, from);
    }

    [Fact]
    public void The_quick_search_finds_every_way_and_hardly_a_longer_one()
    {
        var dice = new Random64(3);
        var late = new List<double>();
        foreach (string id in _kinds)
            for (int phase = 0; phase < 4; phase++)
            {
                UnitType type = Catalogue.Standard[Catalogue.Standard.Find(id)];
                PathFinder quick = new(_map) { Margin = 100 }, whole = new(_map) { Margin = 100, Everywhere = true };
                List<PathFinder.Stop> way = [], best = [];
                for (int n = 0; n < 4; n++)
                {
                    (int start, int goal, int tick) = Trip(_map, type, dice, phase);
                    bool there = whole.Find(0, type.Tread, type.Speed, start, goal, tick, best);
                    Assert.Equal(there, quick.Find(0, type.Tread, type.Speed, start, goal, tick, way));
                    if (!there) continue;
                    Walk(_map, type, start, goal, tick, way);
                    late.Add(100.0 * (quick.Duration - whole.Duration) / whole.Duration);
                }
            }
        output.WriteLine($"{late.Count} trips, {late.Average():F1}% later on average, {late.Max():F1}% at worst");
        Assert.True(late.Count > 40 && late.Average() < 5 && late.Max() < 30, $"{late.Average():F1}% later on average, {late.Max():F1}% at worst");
    }

    /// <summary>It counted as out of date for ever, was asked for again at once, and the match stood still.</summary>
    [Fact]
    public void A_search_that_has_no_hope_is_never_out_of_date()
    {
        var map = new Map(Map.PracticeEight);
        UnitType tank = Catalogue.Standard[Catalogue.Standard.Find("halberd")], plant = Catalogue.Standard[Catalogue.Standard.Find("fusion-plant")];
        int home = map.Home(0, Mover.Land), sea = map.Home(0, Mover.Ship);
        Assert.NotEqual(map.Region(Mover.Land, home), map.Region(Mover.Land, sea));
        var finder = new PathFinder(map);
        List<PathFinder.Stop> way = [];
        finder.Begin(0, tank.Tread, tank.Speed, home, map.Home(1, Mover.Land), 0);
        Assert.False(finder.IsStale);
        map.Block(plant, map.Front(0), true);
        Assert.True(finder.IsStale); // the ground has changed under this one, so it begins again
        finder.Begin(0, tank.Tread, tank.Speed, home, sea, 0);
        Assert.False(finder.IsStale);
        Assert.False(finder.Go(100, way));
        Assert.Empty(way);
    }

    /// <summary>A long search does not begin again for every house somewhere on the map. It only has to know whether one stands in its way.</summary>
    [Fact]
    public void A_way_is_still_good_when_somebody_builds_elsewhere()
    {
        var map = new Map(Map.PracticeEight);
        UnitType tank = Catalogue.Standard[Catalogue.Standard.Find("halberd")], plant = Catalogue.Standard[Catalogue.Standard.Find("fusion-plant")];
        int home = map.Home(0, Mover.Land), goal = map.Home(1, Mover.Land);
        var finder = new PathFinder(map);
        List<PathFinder.Stop> way = [];
        Assert.True(finder.Find(0, tank.Tread, tank.Speed, home, goal, 0, way));
        Assert.True(finder.CanDrive(way));
        var near = way.Select(stop => stop.Cell).ToHashSet();
        int aside = Enumerable.Range(0, map.Cells).First(c => map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && near.All(cell => map.Between(c, cell) > 60_000L * 60_000));
        map.Block(plant, aside, true);
        Assert.True(finder.IsStale);
        Assert.True(finder.CanDrive(way));
        map.Block(plant, way[way.Count / 2].Cell, true);
        Assert.False(finder.CanDrive(way));
    }

    /// <summary>It measured the whole map before it was told that it cannot move.</summary>
    [Fact]
    public void A_ship_aground_looks_for_no_way()
    {
        var map = new Map(Map.PracticeEight);
        UnitType ship = Catalogue.Standard[Catalogue.Standard.Find("lamplighter")];
        int tick = map.Clock.Cycle, harbour = map.Home(0, Mover.Ship);
        while (!Enumerable.Range(0, map.Cells).Any(Aground)) tick += 200;
        int here = Enumerable.Range(0, map.Cells).First(Aground);
        var finder = new PathFinder(map);
        List<PathFinder.Stop> way = [];
        Assert.False(finder.Find(0, ship.Tread, ship.Speed, here, harbour, tick, way));
        Assert.Equal(0, finder.Opened);
        Assert.True(finder.Find(0, ship.Tread, ship.Speed, here, here, tick, way)); // it is there already
        Assert.True(finder.Find(0, ship.Tread, ship.Speed, here, harbour, tick + map.UntilOpen(Mover.Ship, here, tick), way));

        bool Aground(int cell) => map.CanPark(Mover.Ship, cell) && map.EverOpen(Mover.Ship, cell) && map.IsClosed(Mover.Ship, cell, tick) && map.Region(Mover.Ship, cell) == map.Region(Mover.Ship, harbour);
    }

    [Theory]
    [InlineData(SeaSpeed.LowWater)]
    [InlineData(SeaSpeed.HighWater)]
    [InlineData(SeaSpeed.VerySlow)]
    public void Ways_are_found_at_every_speed_of_the_sea(SeaSpeed sea)
    {
        var map = new Map(Map.PracticeEight, sea: sea);
        var dice = new Random64(8);
        foreach (string id in _kinds)
            for (int n = 0; n < 2; n++)
            {
                UnitType type = Catalogue.Standard[Catalogue.Standard.Find(id)];
                PathFinder quick = new(map) { Margin = 100 }, whole = new(map) { Margin = 100, Everywhere = true };
                List<PathFinder.Stop> way = [], best = [];
                (int start, int goal, int tick) = Trip(map, type, dice, n * 2);
                bool there = whole.Find(0, type.Tread, type.Speed, start, goal, tick, best);
                Assert.Equal(there, quick.Find(0, type.Tread, type.Speed, start, goal, tick, way));
                if (map.Clock.Still) Assert.True(there); // it lies on the same ground, and nothing ever changes
                if (there) Walk(map, type, start, goal, tick, way);
            }
    }

    /// <summary>A search that stops after every few cells finds the same as one that goes through.</summary>
    [Fact]
    public void A_search_in_small_pieces_finds_the_same_way()
    {
        UnitType tank = Catalogue.Standard[Catalogue.Standard.Find("halberd")];
        PathFinder one = new(_map) { Margin = 100 }, two = new(_map) { Margin = 100 };
        List<PathFinder.Stop> way = [], pieces = [];
        var dice = new Random64(12);
        for (int n = 0; n < 6; n++)
        {
            (int start, int goal, int tick) = Trip(_map, tank, dice, 2);
            bool there = one.Find(0, tank.Tread, tank.Speed, start, goal, tick, way);
            two.Begin(0, tank.Tread, tank.Speed, start, goal, tick);
            bool? found;
            while ((found = two.Go(777, pieces)) == null) { }
            Assert.Equal(there, found);
            Assert.Equal(way, pieces);
            Assert.Equal(one.Opened, two.Opened);
        }
    }

    private static World Group(string id, int tick, int count, out int goal)
    {
        var world = new World(5, 80, WorldSettings.Match, map: new Map(Map.PracticeEight));
        world.OpenEyes(mapKnown: true);
        int type = world.Types.Find(id), from = world.Map.Home(0, world.Types[type].Mover);
        goal = world.Map.Home(3, world.Types[type].Mover);
        for (int n = 0; n < count; n++) world.Add(type, 0, from);
        while (world.Tick < tick) world.Step();
        world.Give(new Command(0, OrderKind.Move, goal, -1, [.. Enumerable.Range(0, count)]));
        return world;
    }

    [Theory]
    [InlineData("halberd", 600)]
    [InlineData("halberd", Tide.RisingAt + 600)]
    [InlineData("halberd", Tide.FloodAt + 600)]
    [InlineData("halberd", Tide.FallingAt + 600)]
    [InlineData("lamplighter", 600)]
    public void A_group_sets_off_soon_and_crosses_the_map(string id, int tick)
    {
        // How many of one group jam at a ford is luck: of 16 that each set off at another moment, 23 to 30 got there. So five groups count together.
        const int groups = 5;
        int all = 0, drowned = 0;
        for (int late = 0; late < groups; late++)
        {
            World world = Group(id, tick + late * 13, 30, out int goal);
            int set = 0;
            while (set < 300 && Enumerable.Range(0, 30).Any(i => !world.IsMoving(i))) { world.Step(); set++; }
            int most = world.Tick + 18_000;
            while (world.Tick < most && world.Tick % 20 != 0 || world.Tick < most && Enumerable.Range(0, 30).Any(i => world.Order[i] != OrderKind.None)) world.Step();
            int there = Enumerable.Range(0, 30).Count(i => world.Alive[i] && world.Map.Between(world.CellOf(i), goal) < 100_000L * 100_000);
            output.WriteLine($"all on the way after {set / 20.0:F1} s, {there} there after {(world.Tick - tick) / 20} s");
            Assert.True(set < 160, $"it took {set / 20} s until all were on their way");
            Assert.True(there >= 20, $"{there} of 30 got there, {world.LostToWater[0]} drowned");
            (all, drowned) = (all + there, drowned + world.LostToWater[0]);
        }
        // One or two tanks of 30 are lost to the sea when the group jams at a ford. Nobody has looked yet whether that can be better.
        Assert.True(all >= 27 * groups, $"{all} of {30 * groups} got there, {drowned} drowned");
    }

    [Fact]
    public void The_same_orders_give_the_same_match()
    {
        ulong[] prints = [.. Enumerable.Range(0, 2).Select(_ =>
        {
            World world = Group("halberd", Tide.FloodAt + 600, 20, out _);
            ulong print = 0;
            for (int t = 0; t < 400; t++) { world.Step(); if (t % 20 == 0) print = print * 31 + world.Fingerprint(); }
            return print;
        })];
        Assert.Equal(prints[0], prints[1]);
    }

    [Fact]
    public void A_building_on_the_way_is_driven_around()
    {
        var map = new Map(Map.PracticeEight);
        UnitType tank = Catalogue.Standard[Catalogue.Standard.Find("halberd")], hangar = Catalogue.Standard[Catalogue.Standard.Find("war-hangar")];
        int start = map.Home(0, Mover.Land), goal = map.Home(1, Mover.Land), tick = 100;
        var finder = new PathFinder(map) { Margin = 100 };
        List<PathFinder.Stop> way = [];
        for (int n = 0; n < 10; n++)
        {
            Assert.True(finder.Find(0, tank.Tread, tank.Speed, start, goal, tick, way));
            Walk(map, tank, start, goal, tick, way);
            map.Block(hangar, way[way.Count / 2].Cell, true); // right in the middle of it, again and again
        }
    }

    [Fact]
    public void Sight_is_the_same_as_when_every_line_is_followed()
    {
        var land = new Sightlines(_map);
        var vision = new Vision(land);
        var dice = new Random64(4);
        var eyes = new (int X, int Y, int Height, int Reach)[60];
        for (int round = 0; round < 6; round++)
        {
            for (int n = 0; n < eyes.Length; n++)
            {
                if (round > 0 && dice.Next(3) > 0) continue; // some stay where they are, at the edges of the map too
                int x = dice.Next(5) == 0 ? dice.Next(2) * 2_047_000 : dice.Next(2_048_000), y = dice.Next(5) == 0 ? dice.Next(2) * 2_047_000 : dice.Next(2_048_000);
                eyes[n] = (x, y, dice.Next(6) == 0 ? TeamView.FromAbove : _map.Ground[_map.CellAt(x, y)] + 2000 + dice.Next(5000), 8000 + dice.Next(12) * 10_000);
                vision.Look(n, x, y, eyes[n].Height, eyes[n].Reach);
            }
            vision.Combine(round);
            var seen = new HashSet<int>();
            foreach ((int x, int y, int height, int reach) in eyes) Follow(land, x, y, height, reach, seen);
            for (int cell = 0; cell < land.Cells; cell++) Assert.True(vision.SeesCell(cell) == seen.Contains(cell), $"cell {cell % land.Wide}, {cell / land.Wide} in round {round}");
        }
    }

    private static void Follow(Sightlines land, int x, int y, int height, int reach, HashSet<int> seen)
    {
        int at = land.CellAt(x, y), cx = at % land.Wide, cy = at / land.Wide, limit = Sightlines.HalfMetres(Math.Min(height, 1_000_000) + Sightlines.SeesUp), near = Sightlines.Within(TeamView.WoodSight);
        for (int n = 0; n < Sightlines.Within(reach); n++)
        {
            bool sees = true;
            for (int step = n; sees && step > 0; )
            {
                int here = land.At(cx + Sightlines.Around[step].X, cy + Sightlines.Around[step].Y);
                sees = land.Low[here] <= limit && (step == n || land.Ground[here] <= limit || step < near);
                step = Sightlines.Around[step].Before;
            }
            if (sees) seen.Add((cy + Sightlines.Around[n].Y) * land.Wide + cx + Sightlines.Around[n].X);
        }
    }

    /// <summary>Found by the hunt: match 2004. On a map with more than two start places there was no way out for him, and he stood in the sea for good.</summary>
    [Theory]
    [InlineData(SeaSpeed.HighWater)]
    [InlineData(SeaSpeed.Normal)]
    public void A_soldier_with_nothing_to_do_swims_ashore_from_water_where_no_tank_ever_gets(SeaSpeed sea)
    {
        var map = new Map(Map.PracticeEight, sea: sea);
        var world = new World(3, 20, WorldSettings.WithBases, map: map);
        int land = Enumerable.Range(0, map.Cells).First(c => map.IsSafe(0, Mover.Foot, c) && Water(c) >= 0), soldier = world.Add(world.Types.Find("riflemen"), 0, Water(land));
        Assert.False(map.EverOpen(Mover.Land, world.CellOf(soldier)));
        for (int t = 0; t < 90 * Tide.TicksPerSecond; t++) world.Step();
        Assert.True(map.NeverCloses(Mover.Land, world.CellOf(soldier)), $"still {world.Order[soldier]} in the water");

        // Water that never leaves, 40 m away from there.
        int Water(int from) => new[] { from + 20, from - 20, from + 20 * map.Width, from - 20 * map.Width }.Where(c => map.InGrid(c) && map.Has(c) && !map.EverOpen(Mover.Land, c) && map.CanPark(Mover.Foot, c) && map.Region(Mover.Foot, c) == map.Region(Mover.Foot, from)).FirstOrDefault(-1);
    }

    /// <summary>Found by the hunt: match 1000. The wings of a mother reach over the edge of the map, and her small jets stood out there, where the rules keep no lists.</summary>
    [Fact]
    public void Small_jets_on_their_mother_stay_on_the_map()
    {
        foreach (string title in MapFile.All.Where(m => !m.Practice && m.Starts.Length > 2).Select(m => m.Title).Append(Map.PracticeEight))
        {
            var map = new Map(title);
            var world = new World(3, 60, WorldSettings.WithBases, map: map);
            int right = map.Wide * Map.CellSize - 1, bottom = map.High * Map.CellSize - 1;
            foreach ((int x, int y, int faceX, int faceY) in new[] { (right, bottom, 1000, 0), (right, bottom, 0, 1000), (0, 0, 1000, 0), (0, 0, 0, 1000), (right, bottom, -707, 707) })
            {
                int mother = world.Add(world.Types.Find("simurgh"), 0, map.CellAt(x, y));
                (world.X[mother], world.Y[mother], world.FaceX[mother], world.FaceY[mother]) = (x, y, faceX, faceY);
            }
            for (int t = 0; t < 40; t++)
            {
                world.Step();
                for (int i = 0; i < world.Count; i++) Assert.True(world.X[i] >= 0 && world.Y[i] >= 0 && world.X[i] <= right && world.Y[i] <= bottom, $"{title}: {world.TypeOf(i).Id} at {world.X[i]}, {world.Y[i]} of {right}, {bottom}");
            }
        }
    }

    /// <summary>Found by the hunt: match 1000. A tank in a jam was pushed over a corner between two cliffs, onto a ledge without a way, and stood there for good.</summary>
    [Fact]
    public void Nobody_is_pushed_to_where_no_way_leads()
    {
        var map = new Map("Salt Coast");
        var world = new World(3, 200, WorldSettings.WithBases, map: map);
        int tank = world.Types.Find("halberd"), tried = 0;
        List<(int Unit, int Cell)> all = [];
        for (int cell = 0; cell < map.Cells && tried < 60; cell++)
        {
            int x = cell % map.Width, ground = map.Region(Mover.Land, cell);
            if (x < 20 || x > map.Wide - 20 || cell < 20 * map.Width || cell >= map.Cells - 20 * map.Width || ground == 0 || !map.NeverCloses(Mover.Land, cell) || map.StepsFrom(Mover.Land, cell) == 0) continue;
            foreach ((int dx, int dy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) })
            {
                int ledge = cell + dy * map.Width + dx;
                if (!map.LeadsNowhere(Mover.Land, cell, ledge) || !map.EverOpen(Mover.Land, ledge) || !map.CanStep(Mover.Land, cell, ledge)) continue;
                // One stands right at the corner, and the other one pushes.
                int one = world.Add(tank, 0, cell), other = world.Add(tank, 0, cell);
                (world.X[one], world.Y[one]) = (map.CentreX(cell) + dx * 950, map.CentreY(cell) + dy * 950);
                (world.X[other], world.Y[other]) = (map.CentreX(cell) - dx * 900, map.CentreY(cell) - dy * 900);
                all.Add((one, cell));
                tried++;
                cell += 40;
                break;
            }
        }
        Assert.True(tried > 20, $"only {tried} such corners");
        for (int t = 0; t < 40; t++)
        {
            world.Step();
            foreach ((int unit, int from) in all) Assert.False(map.LeadsNowhere(Mover.Land, from, map.CellAt(world.X[unit], world.Y[unit])), $"{from}"); // off a ledge he may go
        }
    }

    /// <summary>
    /// Found by the hunt: match 105 of kind=giants. A new unit stood in its factory and looked for the way to the place it was sent to. On a large map
    /// that takes some ticks. When somebody finished any building meanwhile, it stepped out of the factory and had forgotten where to go.
    /// </summary>
    [Fact]
    public void A_new_unit_keeps_its_order_when_something_is_built_while_it_looks_for_its_way()
    {
        var map = new Map("Great Delta");
        int stood = 0, lost = 0;
        for (int wait = 1; wait <= 6; wait++)
        {
            var world = new World(3, 60, WorldSettings.WithBases, map: map);
            int hangar = world.Types.Find("war-hangar"), plant = world.Types.Find("fusion-plant"), home = map.Home(0, Mover.Land);
            int[] free = [.. Enumerable.Range(0, map.Cells).Where(c => c % 3 == 0 && map.Between(c, home) < 150_000L * 150_000 && world.CanPlace(hangar, c)).OrderBy(c => map.Between(c, home))];
            int factory = world.Add(hangar, 0, free[0]), unit = world.AddInside(world.Types.Find("longhorn"), factory);
            int goal = Enumerable.Range(0, map.Cells).Where(c => c % 11 == 0 && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, free[0])).MaxBy(c => map.Between(c, home));
            world.Give(new Command(0, OrderKind.Move, goal, -1, [world.IdOf(unit)]));
            for (int t = 0; t < wait; t++) world.Step();
            if (!world.IsMoving(unit)) stood++; // it still looks
            world.Add(plant, 0, free.First(c => map.Between(c, free[0]) > 60_000L * 60_000 && world.CanPlace(plant, c)));
            for (int t = 0; t < 15 * Tide.TicksPerSecond; t++) world.Step();
            if (world.Order[unit] != OrderKind.Move || world.GoalOf(unit) < 0) lost++;
            foreach (int i in Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i).IsBuilding)) world.Remove(i); // the next one has the same map
        }
        Assert.True(stood > 0, "it found its way at once, so this tests nothing");
        Assert.Equal(0, lost);
    }

    /// <summary>
    /// Two friends in each other's way get past each other. In match 10505 of the hunt they pushed each other with the same force for good. That needs their
    /// exact places in a grown base, so this lane went well before the repair too: it only guards that it stays so. docs/hunt.md says how the match was tried.
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Two_friends_who_meet_in_a_narrow_lane_get_past_each_other(int wide)
    {
        var map = new Map(Map.PracticeEight);
        var world = new World(3, 40, WorldSettings.WithBases, map: map);
        int plant = world.Types.Find("fusion-plant"), deep = world.Types[plant].Deep, along = world.Types[plant].Wide, apart = deep + wide;
        // Level ground for a lane of eight buildings on each side.
        int start = Enumerable.Range(0, map.Cells).First(c => c % map.Width < map.Wide - 140 && Enumerable.Range(0, 8).All(n => world.CanPlace(plant, c + n * along) && world.CanPlace(plant, c + n * along + apart * map.Width))
            && map.CanPark(Mover.Land, c - 12 + apart / 2 * map.Width) && map.CanPark(Mover.Land, c + 8 * along + 6 + apart / 2 * map.Width));
        for (int n = 0; n < 8; n++) { world.Add(plant, 0, start + n * along); world.Add(plant, 0, start + n * along + apart * map.Width); }
        int middle = start + apart / 2 * map.Width, west = middle - 12, east = middle + 8 * along + 6, crawler = world.Types.Find("coil-crawler");
        int one = world.Add(crawler, 0, middle + 2 * along), other = world.Add(crawler, 0, middle + 5 * along);
        world.Give(new Command(0, OrderKind.Move, east, -1, [world.IdOf(one)]));
        world.Give(new Command(0, OrderKind.Move, west, -1, [world.IdOf(other)]));
        for (int t = 0; t < 90 * Tide.TicksPerSecond; t++) world.Step();
        Assert.True(world.X[one] > map.CentreX(east) - 8000 && world.X[other] < map.CentreX(west) + 8000, $"{world.X[one]} and {world.X[other]}, from {map.CentreX(west)} to {map.CentreX(east)}");
    }

    /// <summary>
    /// Found by the hunt: match 452 of kind=giants. The way leads around the tip of a rock that low water lays bare. The ship cut the corner, drove against the rock,
    /// asked for a way, got the same one, and so on until high water.
    /// </summary>
    [Fact]
    public void A_ship_does_not_cut_the_corner_over_a_rock_that_is_dry_now()
    {
        var map = new Map("Northern Fjords", sea: SeaSpeed.VerySlow);
        var world = new World(3, 20, WorldSettings.WithBases, map: map);
        while (world.Tick < 42_560) world.Step();
        int ship = world.Add(world.Types.Find("noonday"), 0, map.CellAt(1_475_900, 51_900));
        world.Give(new Command(0, OrderKind.Move, map.CellAt(217_000, 1_015_000), -1, [world.IdOf(ship)]));
        for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) world.Step();
        Assert.True(Math.Abs(world.X[ship] - 1_475_900) + Math.Abs(world.Y[ship] - 51_900) > 60_000, $"only to {world.X[ship]}, {world.Y[ship]}");
    }
}
