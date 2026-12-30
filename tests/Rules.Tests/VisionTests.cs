using System.Diagnostics;
using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

public class VisionTests(ITestOutputHelper output)
{
    private const int Ebb = 0, Flood = Tide.FloodAt + 10;
    private static readonly int Plateau = Today.Home(0, Mover.Tank);

    private static int Cell(int x, int y) => y * Grid.Width + x; // in map cells of 2 m
    private static readonly int Beach = Cell(50 + 52, 45);      // dry ground 24 m from the foot of the cliff

    /// <summary>One side with a single unit, and nobody else.</summary>
    private static (World World, TeamView View) Alone(Mover kind, int cell, int tick = Ebb, byte viewer = 1)
    {
        var world = new World(1, 10, WorldSettings.Match);
        while (world.Tick < tick) world.Step();
        world.Add(kind, viewer, cell);
        return (world, new TeamView(world, viewer, new Sightlines(world.Map)));
    }

    // The side that looks is side 1, far away from its own base, so only its unit sees anything here.
    [Fact]
    public void A_tank_below_a_cliff_does_not_see_what_is_on_it_or_behind_it()
    {
        (World world, TeamView view) = Alone(Mover.Tank, Cell(98, 62));
        Assert.True(view.Sees(world.CellOf(0)));
        Assert.True(view.Sees(Cell(98, 80)));
        Assert.False(view.Sees(Cell(75, 52)));      // on the plateau, 50 m away
        Assert.False(view.Knows(Plateau));
    }

    [Fact]
    public void From_the_plateau_you_see_what_is_below()
    {
        (World world, TeamView view) = Alone(Mover.Tank, Cell(80, 45));
        Assert.True(world.Map.Ground[world.CellOf(0)] > 6000);
        Assert.True(view.Sees(Cell(98, 62)));
        Assert.True(view.Sees(Cell(60, 45)));
    }

    [Theory]
    [InlineData(Mover.Ship)]
    [InlineData(Mover.Hover)]
    public void High_water_lifts_a_ship_over_the_cliff(Mover kind)
    {
        int flats = Cell(104, 60);
        (World _, TeamView low) = Alone(Mover.Hover, flats, Ebb);
        Assert.False(low.Sees(Cell(80, 52)));
        (World _, TeamView high) = Alone(kind, flats, Flood);
        Assert.True(high.Sees(Cell(80, 52)));
        (World _, TeamView tank) = Alone(Mover.Tank, Beach, Flood);
        Assert.False(tank.Sees(Cell(80, 45)));
    }

    [Fact]
    public void Each_kind_of_unit_sees_as_far_as_its_number_says()
    {
        foreach (Mover kind in Enum.GetValues<Mover>())
        {
            (World world, TeamView view) = Alone(kind, Cell(112, 150), kind == Mover.Ship ? Flood : Ebb, viewer: 0);
            int metres = world.TypeOf(0).Sight / 1000, x = world.X[0], y = world.Y[0];
            Assert.True(view.Vision.Sees(x - (metres - 5) * 1000, y));
            Assert.False(view.Vision.Sees(x - (metres + 5) * 1000, y));
        }
    }

    [Fact]
    public void Ground_once_seen_stays_known_and_keeps_the_time_it_was_lost()
    {
        var vision = new Vision(new Sightlines(new Map()));
        int here = Grid.CentreX(Beach), there = Grid.CentreY(Beach);
        vision.Look(0, here, there, 10_000, 40_000);
        vision.Combine(5);
        Assert.True(vision.Sees(here, there));
        vision.Look(0, 400_000, 350_000, 10_000, 40_000);
        vision.Combine(9);
        Assert.False(vision.Sees(here, there));
        Assert.True(vision.Knows(here, there));
        Assert.Equal(9, vision.LostSightAt(Grid.Sight.CellAt(here, there)));
        Assert.False(vision.Knows(200_000, 390_000));
        vision.Close(0);
        vision.Combine(12);
        Assert.False(vision.Sees(400_000, 350_000));
    }

    [Fact]
    public void Both_sides_of_the_map_see_equally_well()
    {
        var map = new Map();
        var land = new Sightlines(map);
        var random = new Random64(7);
        for (int n = 0; n < 200; n++)
        {
            Vision one = new(land), two = new(land);
            int x = random.Next(map.Wide * 2000 - 2) + 1, y = random.Next(map.High * 2000 - 2) + 1, height = random.Next(9000), reach = 30_000 + random.Next(130_000);
            if (x % Sightlines.CellSize == 0 || y % Sightlines.CellSize == 0) continue;
            one.Look(0, x, y, height, reach);
            two.Look(0, map.Wide * 2000 - x, map.High * 2000 - y, height, reach);
            one.Combine(0);
            two.Combine(0);
            for (int cell = 0; cell < Grid.Sight.Cells; cell++) Assert.Equal(one.SeesCell(cell), two.SeesCell(cell / Grid.Sight.Wide < land.UsedHigh && cell % Grid.Sight.Wide < land.UsedWide ? (land.UsedHigh - 1 - cell / Grid.Sight.Wide) * Grid.Sight.Wide + land.UsedWide - 1 - cell % Grid.Sight.Wide : cell));
        }
    }

    // The quick way for open ground and the careful way with walls must agree, or a view would jump with the water.
    [Fact]
    public void A_view_without_walls_is_a_full_circle()
    {
        var land = new Sightlines(new Map());
        Vision quick = new(land), careful = new(land);
        land.Smoke(440_000, 20_000, 4000, on: true); // far away, but it switches the quick way off
        foreach ((int x, int y) in new[] { (100_000, 90_000), (3000, 5000), (240_000, 210_000), (257_000, 398_000) })
        {
            careful.Look(0, x, y, 1_000_000, 150_000);
            careful.Combine(0);
            land.Smoke(440_000, 20_000, 4000, on: false);
            quick.Look(0, x, y, 1_000_000, 150_000);
            quick.Combine(0);
            land.Smoke(440_000, 20_000, 4000, on: true);
            Assert.Equal(quick.Seen.ToArray(), careful.Seen.ToArray());
        }
    }

    [Fact]
    public void Nobody_sees_into_or_through_smoke()
    {
        var land = new Sightlines(new Map());
        var vision = new Vision(land);
        void Look() { vision.Look(0, 200_000, 330_000, 10_000, 90_000); vision.Combine(0); }
        Look();
        Assert.True(vision.Sees(240_000, 330_000) && vision.Sees(270_000, 330_000));
        land.Smoke(240_000, 330_000, 12_000, on: true);
        Look();
        Assert.False(vision.Sees(240_000, 330_000) || vision.Sees(270_000, 330_000));
        Assert.True(vision.Sees(200_000, 370_000));
        land.Smoke(240_000, 330_000, 12_000, on: false);
        Look();
        Assert.True(vision.Sees(270_000, 330_000));
    }

    [Fact]
    public void Smoke_far_away_or_near_never_leaves_an_old_view()
    {
        // Views are kept and used again. Here each is compared with that of somebody who has never looked before, while smoke comes and goes.
        var random = new Random(5);
        var land = new Sightlines(new Map());
        var kept = new Vision(land);
        var smokes = new List<(int X, int Y, int Radius)>();
        var eyes = new (int X, int Y, int Height, int Reach)[12];
        for (int round = 0; round < 1000; round++)
        {
            int often = round >= 300 ? random.Next(60) / 59 : round % 50 == 49 ? 70 : random.Next(3); // sometimes more than anybody remembers, and then hardly any, so that who waits is left alone
            for (int n = 0; n < often; n++)
            {
                if (smokes.Count > 5) { land.Smoke(smokes[0].X, smokes[0].Y, smokes[0].Radius, on: false); smokes.RemoveAt(0); }
                smokes.Add((random.Next(440) * 1000, random.Next(440) * 1000, random.Next(4, 40) * 1000));
                land.Smoke(smokes[^1].X, smokes[^1].Y, smokes[^1].Radius, on: true);
            }
            for (int n = 0; n < eyes.Length; n++)
                if (round == 0 || random.Next(Moves(n)) == 0) eyes[n] = (random.Next(20, 24) * 10_000, random.Next(20, 24) * 10_000, random.Next(4) * 2000, 60_000 + random.Next(2) * 40_000); // few places, so that they come back to them
            var now = new Sightlines(new Map());
            foreach ((int x, int y, int radius) in smokes) now.Smoke(x, y, radius, on: true);
            var fresh = new Vision(now);
            for (int n = 0; n < eyes.Length; n++)
            {
                if (random.Next(Moves(n) + 2) == 0) { kept.Close(n); continue; }
                foreach (Vision vision in (Vision[])[kept, fresh]) vision.Look(n, eyes[n].X, eyes[n].Y, eyes[n].Height, eyes[n].Reach);
            }
            kept.Combine(round);
            fresh.Combine(round);
            Assert.Equal(fresh.Seen.ToArray(), kept.Seen.ToArray());
        }
        Assert.True(kept.Looks < 1000 * 12 / 2, $"{kept.Looks} looks");

        static int Moves(int eye) => eye < 6 ? 3 : 80; // half of them wait for a long time: what these see is put together only once
    }

    [Fact]
    public void An_enemy_out_of_sight_is_remembered_where_he_was_until_somebody_looks_there()
    {
        // The enemy hovercraft drives out of sight while the tank stays, then the tank goes and looks.
        var world = new World(1, 10, WorldSettings.Match with { Combat = false });
        int tank = world.Add(Mover.Tank, 0, Cell(100, 100)), enemy = world.Add(Mover.Hover, 1, Cell(128, 92));
        var view = new TeamView(world, 0, new Sightlines(world.Map));
        Assert.True(view.CanSee(enemy));
        world.Give(new Command(1, OrderKind.Move, Cell(195, 98), -1, [enemy]));
        void Play(int ticks) { for (int t = 0; t < ticks; t++) { world.Step(); view.Look(); } }
        Play(200);
        Assert.False(view.CanSee(enemy));
        Assert.True(view.Remembers(enemy));
        (int x, int y, _, int tick) = view.LastSeen(enemy);
        Assert.False(view.Vision.Sees(x, y));
        Assert.True(tick < world.Tick);
        Assert.NotEqual(world.X[enemy], x);
        world.Give(new Command(0, OrderKind.Move, Cell(142, 96), -1, [tank]));
        Play(300);
        Assert.False(view.CanSee(enemy) || view.Remembers(enemy));
        Assert.True(view.HasMet(enemy));
    }

    [Fact]
    public void Who_shoots_at_a_side_shows_where_he_fired_from_for_three_seconds()
    {
        var world = new World(1, 10, WorldSettings.Match with { Combat = false });
        world.Add(Mover.Tank, 1, Cell(98, 62));
        int above = world.Add(Mover.Tank, 0, Cell(80, 52));
        var view = new TeamView(world, 1, new Sightlines(world.Map));
        Assert.False(view.CanSee(above));
        view.ShotBy(above);
        view.Look();
        Assert.True(view.CanSee(above));
        for (int t = 0; t < TeamView.ShotShows + TeamView.Linger + 1; t++) { world.Step(); view.Look(); }
        Assert.False(view.CanSee(above));
        Assert.True(view.Remembers(above));
    }

    [Fact]
    public void A_known_map_still_hides_the_enemy()
    {
        var match = new Match(Today.Duel(1));
        var view = new TeamView(match.World, 0, new Sightlines(match.World.Map), mapKnown: true);
        Assert.Equal(100, view.Vision.KnownPercent);
        Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Team[i] == 1 && view.CanSee(i));
    }

    [Fact]
    public void A_match_starts_with_only_the_own_shore_known()
    {
        var match = new Match(Today.Duel(1));
        foreach (byte team in new byte[] { 0, 1 })
        {
            var view = new TeamView(match.World, team, new Sightlines(match.World.Map));
            output.WriteLine($"side {team} knows {view.Vision.KnownPercent}% at the start; vents known: {string.Join(' ', match.World.Map.Vents.Select(v => view.Knows(v.Cell)))}");
            Assert.InRange(view.Vision.KnownPercent, 15, 40);
            Assert.All(match.World.Map.Vents, vent => Assert.False(view.Knows(vent.Cell)));
            Assert.False(view.Knows(Today.Home(1 - team, Mover.Tank)));
            Assert.False(view.Knows(Today.Home(1 - team, Mover.Ship)));
            Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Team[i] != team && view.CanSee(i));
        }
    }

    [Fact]
    public void Looking_is_cheap_with_300_units()
    {
        var crowd = new Crowd(300, 1961);
        var land = new Sightlines(crowd.World.Map);
        TeamView[] views = [new(crowd.World, 0, land), new(crowd.World, 1, land)];
        var times = new List<double>();
        for (int t = 0; t < 1500; t++)
        {
            crowd.Step();
            long start = Stopwatch.GetTimestamp();
            foreach (TeamView view in views) view.Look();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        times.Sort();
        output.WriteLine($"sight of 300 units for both sides: average {times.Average():F3} ms, 99% under {times[1485]:F3} ms, worst {times[^1]:F2} ms a tick; {views.Sum(v => v.Vision.Looks) / 1500.0:F1} looks a tick");
        Assert.True(times[1350] < 2, $"90% of the ticks should be far below 2 ms, but it was {times[1350]:F2} ms"); // generous: test computers are busy
    }
}

public class WhereaboutsTests
{
    private static readonly Map Ground = new();
    private static readonly Whereabouts Where = new(Ground);
    private static int Cell(int x, int y) => y * Grid.Width + x;
    private static bool In(ulong[] bits, int cell)
    {
        int sight = Grid.Sight.CellAt(Grid.CentreX(cell), Grid.CentreY(cell)), column = sight % Grid.Sight.Wide;
        return (bits[sight / Grid.Sight.Wide * Grid.Sight.Words + column / 64] >> column % 64 & 1) != 0;
    }

    [Fact]
    public void A_lost_enemy_can_be_as_far_as_he_can_drive_and_no_further()
    {
        UnitType tank = Today.Unit(Mover.Tank);
        int start = Cell(112, 100), ten = 10 * Tide.TicksPerSecond;
        ulong[] reach = Where.Of(tank, start, 0, ten, _ => true);
        int metres = tank.Speed * 9 / 10 * ten / 1000;
        Assert.True(In(reach, start) && In(reach, start - (metres - 8) / 2));
        Assert.False(In(reach, start - (metres + 8) / 2));
    }

    [Fact]
    public void The_sea_and_the_cliffs_hold_him_up()
    {
        UnitType tank = Today.Unit(Mover.Tank);
        int below = Cell(98, 62), above = Cell(80, 52), minute = 60 * Tide.TicksPerSecond;
        Assert.False(In(Where.Of(tank, below, 0, 10 * Tide.TicksPerSecond, _ => true), above)); // 40 m, but up a cliff
        // During the Flood a tank on the beach cannot come down to the flats.
        int beach = Cell(60, 98), flats = Cell(76, 100);
        Assert.True(In(Where.Of(tank, beach, 0, minute, _ => true), flats));
        Assert.False(In(Where.Of(tank, beach, Tide.FloodAt + 100, Tide.FloodAt + 100 + minute, _ => true), flats));
        Assert.True(In(Where.Of(Today.Unit(Mover.Hover), beach, Tide.FloodAt + 100, Tide.FloodAt + 100 + minute, _ => true), flats));
    }

    [Fact]
    public void Ground_nobody_has_explored_gives_no_hint()
    {
        // The same time in all directions, whatever is there.
        UnitType tank = Today.Unit(Mover.Tank);
        int start = Cell(98, 62);
        ulong[] reach = Where.Of(tank, start, 0, 10 * Tide.TicksPerSecond, _ => false);
        for (int d = 4; d < 28; d += 4) Assert.Equal(In(reach, start - d), In(reach, start + d));
        Assert.True(In(reach, Cell(80, 52)));
    }
}
