using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Where the vents lie is different in every match, and fair in all of them.</summary>
public class PlacesTests
{
    private static readonly Map Ground = new();
    private static IEnumerable<Vent[]> Matches(int count) => Enumerable.Range(1, count).Select(seed => new Places(Ground, (ulong)seed).Vents());

    [Fact]
    public void Both_sides_have_the_same_vents_turned_round()
    {
        foreach (Vent[] vents in Matches(300))
        {
            Assert.InRange(vents.Length, 3, 4);
            for (int n = 0; n < vents.Length; n++)
            {
                Vent mine = vents[n], theirs = vents[vents.Length - 1 - n];
                Assert.Equal((Ground.Wide * Map.CellSize - mine.X, Ground.High * Map.CellSize - mine.Y), (theirs.X, theirs.Y));
                Assert.Equal(Ground.Ground[mine.Cell] / 1000, Ground.Ground[Ground.Mirror(mine.Cell)] / 1000);
            }
            Assert.Equal(vents.Length, vents.Select(v => v.Name).Distinct().Count());
        }
    }

    [Fact]
    public void Tanks_reach_every_vent_at_Ebb_and_ships_at_Flood()
    {
        var finder = new PathFinder(Ground) { Margin = 0 };
        var path = new List<PathFinder.Stop>();
        foreach (Vent vent in Matches(40).SelectMany(v => v))
        {
            Assert.False(Ground.IsClosed(Mover.Land, vent.Cell, 0) || Ground.IsClosed(Mover.Ship, vent.Cell, Tide.FloodAt));
            Assert.True(finder.Find(0, Tread.Tracks, Today.Unit(Mover.Tank).Speed, Today.Home(0, Mover.Land), vent.Cell, 0, path));
            Assert.True(finder.Duration < 80 * Tide.TicksPerSecond, $"{vent} takes {finder.Duration / 20} s");
            Assert.True(finder.Find(0, Tread.Keel, Today.Unit(Mover.Ship).Speed, Today.Home(0, Mover.Ship), vent.Cell, Tide.FloodAt, path));
        }
    }

    [Fact]
    public void Nobody_can_know_them_before_the_match()
    {
        var all = Matches(200).ToList();
        Assert.True(all.SelectMany(v => v).Select(v => v.Cell).Distinct().Count() > 100);
        Assert.InRange(all.Count(v => v.Length == 3), 60, 140); // nothing in the middle in about every second match
        // Not two matches in a row with everything in the same corner of the map.
        int alike = all.Zip(all.Skip(1)).Count(p => p.First.Length == p.Second.Length && World.DistanceTo(p.First[0].Cell, p.Second[0].Cell) < 30_000L * 30_000);
        Assert.InRange(alike, 0, 90);
    }

    [Fact]
    public void Vents_keep_away_from_each_other()
    {
        foreach (Vent[] vents in Matches(200))
            for (int a = 0; a < vents.Length; a++)
                for (int b = 0; b < a; b++) Assert.True(World.DistanceTo(vents[a].Cell, vents[b].Cell) > 55_000L * 55_000, $"{vents[a]} and {vents[b]}");
    }

    [Theory, MemberData(nameof(MapTests.Maps), MemberType = typeof(MapTests))]
    public void Nobody_holds_two_vents_from_one_place(string title)
    {
        var map = new Map(title);
        for (ulong seed = 0; seed < 40; seed++)
        {
            Vent[] vents = new Places(map, seed).Vents();
            Assert.InRange(vents.Length, 3, 4);
            for (int a = 0; a < vents.Length; a++)
                for (int b = 0; b < a; b++) Assert.True(World.DistanceTo(vents[a].Cell, vents[b].Cell) > 4L * Match.VentRadius * Match.VentRadius, $"seed {seed}: {vents[a]} and {vents[b]}");
        }
    }

    [Fact]
    public void At_the_start_no_side_sees_a_vent()
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var match = new Match(Today.Duel(seed));
            foreach (TeamView view in match.World.Views) Assert.All(match.World.Map.Vents, vent => Assert.False(view.Knows(vent.Cell)));
        }
    }
}
