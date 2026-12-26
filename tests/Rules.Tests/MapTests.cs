using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The maps that people play. The speed test program measures more: check ["Name"].</summary>
public class MapTests
{
    public static TheoryData<string> Maps => [.. MapFile.All.Where(m => !m.Practice).Select(m => m.Title)];
    /// <summary>Maps where each thing of one side has a partner on the other. With more start places the tests for many look at the race, and tools/maps/check_big.py measures the rest.</summary>
    public static TheoryData<string> ForTwo => [.. MapFile.All.Where(m => !m.Practice && m.Starts.Length == 2).Select(m => m.Title)];
    public static TheoryData<string> ForMany => [.. MapFile.All.Where(m => !m.Practice && m.Starts.Length > 2).Select(m => m.Title)];

    [Fact]
    public void There_are_maps_to_play() => Assert.Contains(MapFile.All, m => m is { Practice: false, Title: Map.WaddenSea });

    [Theory, MemberData(nameof(Maps))]
    public void Both_sides_start_on_ground_that_works(string title)
    {
        var map = new Map(title);
        for (int side = 0; side < 2; side++)
        {
            Assert.True(map.NeverCloses(Mover.Land, map.Home(side, Mover.Land)) && map.NeverCloses(Mover.Ship, map.Home(side, Mover.Ship)));
            Assert.Equal(map.Region(Mover.Land, map.Home(0, Mover.Land)), map.Region(Mover.Land, map.Home(side, Mover.Land)));
            Assert.Equal(map.Region(Mover.Ship, map.Home(0, Mover.Ship)), map.Region(Mover.Ship, map.Home(side, Mover.Ship)));
            Assert.True(map.CanPark(Mover.Land, map.Front(side)));
            Assert.Equal(Footing.Deep, map.FootingOf(Catalogue.Standard[Catalogue.Standard.Find("naval-yard")], map.Harbour(side)));
        }
        Assert.Equal(map.Vents.Length, map.Vents.Select(v => v.Name).Distinct().Count());
    }

    [Theory, MemberData(nameof(ForMany))]
    public void Every_start_of_a_map_for_many_stands_on_ground_that_works(string title)
    {
        var map = new Map(title);
        Catalogue types = Catalogue.Standard;
        int Cell(int[] place) => map.CellAt(place[0], place[1]);
        StartPlace first = map.Plan.Starts[0];
        foreach (StartPlace start in map.Plan.Starts)
        {
            Assert.Equal(Site.Fine, map.SiteFor(types[types.Find("harbour-command")], Cell(start.Land), false, 0));
            Assert.Equal(Footing.Deep, map.FootingOf(types[types.Find("naval-yard")], Cell(start.Harbour)));
            Assert.True(map.NeverCloses(Mover.Land, Cell(start.Land)) && map.NeverCloses(Mover.Ship, Cell(start.Sea)) && map.CanPark(Mover.Land, Cell(start.Front)));
            Assert.Equal(map.Region(Mover.Land, Cell(first.Land)), map.Region(Mover.Land, Cell(start.Land)));
            Assert.Equal(map.Region(Mover.Ship, Cell(first.Sea)), map.Region(Mover.Ship, Cell(start.Sea)));
        }
        // Nobody drives into a fortress anywhere but at its gates and its weak side, so its walls are ground that tanks cannot use.
        Assert.All(map.Plan.Forts!, f => Assert.Contains(Enumerable.Range(0, map.Cells), c => map.KindAt(c).Id == "wall" && map.Between(c, Cell(f.Place)) < (long)f.Reach * f.Reach * Map.CellSize * Map.CellSize));
    }

    [Theory, MemberData(nameof(ForTwo))]
    public void Vents_in_the_race_are_equally_far_for_both_sides(string title)
    {
        var map = new Map(title);
        var ways = new Places(map, 0);
        for (ulong seed = 1; seed <= 25; seed++)
        {
            Vent[] vents = new Places(map, seed).Vents();
            Assert.InRange(vents.Length, 3, 4);
            Assert.Equal(vents.Length, vents.Select(v => v.Name).Distinct().Count());
            for (int n = 0; n < vents.Length; n++) Assert.InRange(ways.Difference(vents[n].Cell, vents[vents.Length - 1 - n].Cell), 0, 6);
        }
    }

    [Theory, MemberData(nameof(Maps))]
    public void With_bases_the_seed_moves_vents_and_salvage(string title)
    {
        Map[] maps = [.. Enumerable.Range(1, 12).Select(seed => new Map(title, (ulong)seed))];
        Assert.True(maps.Select(m => string.Join(",", m.Vents.Select(v => v.Cell))).Distinct().Count() > 1);
        Assert.True(maps.Select(m => string.Join(",", m.Salvage)).Distinct().Count() > 1);
        Assert.All(maps, m => Assert.All(m.Salvage, cell => Assert.False(m.IsClosed(Mover.Land, cell, 0) || m.IsClosed(Mover.Ship, cell, Tide.FloodAt))));
    }

    [Theory, MemberData(nameof(Maps))]
    public void A_match_can_be_played_again(string title)
    {
        foreach (MatchSetup setup in new[] { MatchSetup.Duel(3, BotLevel.Easy, BotLevel.Medium), MatchSetup.Bases(3, BotLevel.Easy, BotLevel.Medium) })
        {
            var match = new Match(setup with { Map = title });
            while (match.World.Tick < 2400) match.Step();
            var again = new Match(setup with { Map = title }, replay: true);
            int next = 0;
            while (again.World.Tick < 2400)
            {
                for (; next < match.Log.Count && match.Log[next].Tick == again.World.Tick; next++) again.Give(match.Log[next].Command);
                again.Step();
            }
            Assert.Equal(match.Fingerprint(), again.Fingerprint());
        }
    }

    [Fact]
    public void Slow_ground_slows_each_kind_of_vehicle_in_its_own_way()
    {
        var map = new Map(Map.WaddenSea);
        int Cell(string kind) => Enumerable.Range(0, Grid.Cells).First(c => map.KindAt(c).Id == kind && map.Ground[c] > 50 && map.Has(c));
        int Speed(Tread tread, int cell) => PathFinder.SpeedOn(map, tread, 1000, cell, 0);
        Assert.True(Speed(Tread.Tracks, Cell("mud")) < Speed(Tread.Tracks, Cell("sand")));
        Assert.True(Speed(Tread.Wheels, Cell("mud")) < Speed(Tread.Tracks, Cell("mud")));
        Assert.Equal(1000, Speed(Tread.Hover, Cell("mud")));
        Assert.Equal(1000, Speed(Tread.Tracks, Cell("road")));
    }
}

/// <summary>The race for vents on maps for many. A class of its own, so that it runs beside the others.</summary>
public class MapRaceTests
{
    // Such a map takes a second to make, and both tests look at the same twelve seeds. They move the vents and not the land, so one map is kept.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<(Map Land, Vent[][] Seeds)>> Races = new();
    private static Lazy<(Map Land, Vent[][] Seeds)> Twelve(string title) => new(() => (new Map(title), [.. Enumerable.Range(1, 12).Select(seed => new Map(title, (ulong)seed, MatchMode.Vents).Vents)]));

    [Theory, MemberData(nameof(MapTests.ForMany), MemberType = typeof(MapTests))]
    public void In_a_race_on_a_map_for_many_every_start_has_equally_many_vents(string title)
    {
        (Map map, Vent[][] seeds) = Races.GetOrAdd(title, Twelve).Value;
        foreach (Vent[] vents in seeds)
        {
            int[] own = [.. Enumerable.Range(0, map.Plan.Starts.Length).Select(start => vents.Count(v => v.Start == start))];
            Assert.True(own.Min() >= 1 && own.Min() == own.Max(), string.Join(" ", own));
            // And nobody holds two of them from one place.
            for (int a = 0; a < vents.Length; a++)
                for (int b = 0; b < a; b++) Assert.True(map.Between(vents[a].Cell, vents[b].Cell) > 4L * Match.VentRadius * Match.VentRadius, $"{vents[a]} and {vents[b]}");
        }
    }

    [Theory, MemberData(nameof(MapTests.ForMany), MemberType = typeof(MapTests))]
    public void In_a_race_on_a_map_for_many_tanks_of_every_start_have_their_own_vents_equally_near(string title)
    {
        var asked = new HashSet<(int, int)>();
        (Map map, Vent[][] seeds) = Races.GetOrAdd(title, Twelve).Value;
        var places = new Places(map, 1);
        foreach (Vent[] vents in seeds)
        {
            int starts = map.Plan.Starts.Length;
            for (int first = 0; first < vents.Length; first++) // those of a group come one after the other
                for (int other = 1; vents[first].Start == 0 && other < starts; other++)
                    if (asked.Add((vents[first].Cell, vents[first + other].Cell)))
                        foreach (Places.Way way in new[] { Places.Way.TankAtEbb, Places.Way.TankAtRising })
                        {
                            int one = places.TimeTo(0, way, vents[first].Cell), two = places.TimeTo(other, way, vents[first + other].Cell);
                            Assert.True(Math.Max(one, two) < int.MaxValue && Math.Abs(one - two) <= Math.Min(one, two) * 15L / 100, $"{way}: {vents[first]} {one / 320} s, {vents[first + other]} {two / 320} s");
                            foreach (int start in new[] { 0, other }) // how soon a ship is there depends on the coast
                                Assert.True(places.TimeTo(start, Places.Way.ShipAtFlood, vents[first + start].Cell) < int.MaxValue, $"no ship gets to {vents[first + start]}");
                        }
        }
        Assert.NotEmpty(asked);
    }
}
