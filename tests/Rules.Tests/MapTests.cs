using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The maps that people play. The speed test program measures more: check ["Name"].</summary>
public class MapTests
{
    public static TheoryData<string> Maps => [.. MapFile.All.Where(m => !m.Practice).Select(m => m.Title)];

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

    [Theory, MemberData(nameof(Maps))]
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
