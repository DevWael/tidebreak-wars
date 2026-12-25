using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Maps larger than the first ones, on the plain test map of 1024 x 1024 cells with eight start places, and what a map file may hold.</summary>
public class MapSizeTests
{
    private static MapPlan Eight => MapFile.Plan(Map.PracticeEight);

    [Fact]
    public void Everything_reaches_into_the_far_corner_of_the_largest_map()
    {
        var map = new Map(Map.PracticeEight);
        Assert.Equal((1024, 1024, 1024, 1024, 1024 * 1024), (map.Wide, map.High, map.Width, map.Height, map.Cells));
        int corner = map.Cells - 1;
        Assert.Equal(corner, map.CellAt(map.CentreX(corner), map.CentreY(corner)));
        Assert.Equal(corner, map.Mirror(0));
        Assert.True(map.Has(corner) && map.InGrid(corner) && !map.InGrid(map.Cells));
        Assert.Equal(2L * 2_046_000 * 2_046_000, map.Between(0, corner));

        // A ship sails from the north-west to the south-east, and a tank from one end of the map to the other.
        var path = new List<PathFinder.Stop>();
        var finder = new PathFinder(map);
        foreach ((Tread tread, Mover mover, int from, int to) in new[] { (Tread.Keel, Mover.Ship, 7, 3), (Tread.Hover, Mover.Hover, 0, 4) })
        {
            Assert.True(finder.Find(0, tread, 700, map.Home(from, mover), map.Home(to, mover), 0, path));
            Assert.Equal(map.Home(to, mover), path[^1].Cell);
            int before = map.Home(from, mover);
            foreach (PathFinder.Stop stop in path) { Assert.InRange(Math.Max(Math.Abs(stop.Cell % map.Width - before % map.Width), Math.Abs(stop.Cell / map.Width - before / map.Width)), 1, 1); before = stop.Cell; }
        }

        // And somebody down there sees what is around him, and nothing else.
        var vision = new Vision(new Sightlines(map));
        int home = map.Home(4, Mover.Land), x = map.CentreX(home), y = map.CentreY(home);
        vision.Look(0, x, y, TeamView.FromAbove, 60_000);
        vision.Combine(0);
        for (int dy = -90_000; dy <= 90_000; dy += 7000)
            for (int dx = -90_000; dx <= 90_000; dx += 7000)
                {
                int far = Numbers.Sqrt((long)dx * dx + (long)dy * dy);
                if (Math.Abs(far - 60_000) > 6000) Assert.Equal(far < 60_000, vision.Sees(x + dx, y + dy));
            }
        Assert.False(vision.Sees(1000, 1000));
        Assert.InRange(vision.KnownPercent, 0, 1);
    }

    [Fact]
    public void Each_start_place_has_vents_and_salvage_of_its_own()
    {
        foreach (ulong seed in new ulong[] { 1, 2 })
        {
            var map = new Map(Map.PracticeEight, seed);
            Assert.Equal(37, map.Vents.Length);
            Assert.Equal(16, map.Salvage.Length);
            Assert.Equal(5, map.Vents.Count(v => v.Start < 0));
            for (int start = 0; start < 8; start++)
            {
                Vent[] own = [.. map.Vents.Where(v => v.Start == start)];
                Assert.Equal(4, own.Length);
                Assert.All(own, v => Assert.Equal(start, Enumerable.Range(0, 8).MinBy(s => map.Between(map.Home(s, Mover.Land), v.Cell))));
                Assert.Contains(own, v => map.Between(map.Home(start, Mover.Land), v.Cell) < 80_000L * 80_000);
            }
        }
    }

    [Fact]
    public void A_match_on_the_largest_map_can_be_played_again()
    {
        MatchSetup setup = MatchSetup.Bases(6, BotLevel.Hard, BotLevel.Medium) with { Map = Map.PracticeEight };
        var first = new Match(setup);
        for (int t = 0; t < 4 * 1200; t++) first.Step();
        var again = new Match(setup, replay: true);
        int next = 0;
        while (again.World.Tick < first.World.Tick)
        {
            while (next < first.Log.Count && first.Log[next].Tick == again.World.Tick) again.Give(first.Log[next++].Command);
            again.Step();
        }
        Assert.Equal(first.Fingerprint(), again.Fingerprint());
        Assert.All(first.Players, p => Assert.True(p.Earned > 1000)); // both have found something to live on
    }

    [Fact]
    public void A_map_file_with_a_mistake_is_refused()
    {
        MapPlan plan = Eight, two = MapFile.Plan(Map.PracticeBases);
        foreach (MapPlan good in MapFile.All) Assert.Same(good, MapFile.Checked(good));
        Assert.True(plan.Forts!.Single().Great);
        VentPlan vent = plan.Vents[0];
        StartPlace start = plan.Starts[0];
        foreach (MapPlan bad in new[]
        {
            plan with { Starts = [start] }, plan with { Starts = null! }, plan with { Vents = null! }, plan with { Salvage = null! }, plan with { Starts = [start with { Front = null! }, start, start] },
            plan with { Mirror = true }, plan with { Facing = true },
            plan with { Vents = [vent with { Names = ["One"] }] }, plan with { Vents = [vent with { Names = [], Places = [[]] }] }, plan with { Vents = [vent with { Places = [] }] }, plan with { Vents = [.. Enumerable.Repeat(vent, 7)] },
            plan with { Salvage = [[]] }, plan with { Salvage = [[[]]] }, plan with { Salvage = [[[[1, 1]], [[1, 1], [2, 2]]]] },
            two with { Vents = [vent] }, two with { Salvage = plan.Salvage },
            plan with { Forts = [new("Fort", [5000, 5000], 20, Weak: [new([5000, 5000], "Low")])] },
        }) Assert.Throws<FormatException>(() => MapFile.Checked(bad));

        MapFile.CheckPlaces(plan, 1024, 1024);
        Assert.Throws<FormatException>(() => MapFile.CheckPlaces(plan, 512, 1024));
        foreach (int[] place in new int[][] { [693, 223], [5_000_000, 5000], [-1, 5000], [5000], [5000, 5000, 5000] })
            Assert.Throws<FormatException>(() => MapFile.CheckPlaces(plan with { Starts = [start with { Land = place }, start] }, 1024, 1024));
    }
}
