using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>One order, one way: tanks of several kinds do not part where two ways are about as long.</summary>
public class OneWayTests(ITestOutputHelper output)
{
    private const int Orders = 40, Beside = 20; // cells

    /// <summary>How many of so many orders over a long way part twelve tanks that stand together.</summary>
    private static int Parted(string name, params string[] kinds)
    {
        var map = new Map(name, 1, MatchMode.Vents, SeaSpeed.Normal);
        var lots = new Random(3);
        int region = map.Region(Mover.Land, map.Home(0, Mover.Land)), parted = 0, width = map.Width;
        int[] ground = [.. Enumerable.Range(0, map.Cells).Where(c => map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == region)];
        int Away(int a, int b) => Math.Max(Math.Abs(a % width - b % width), Math.Abs(a / width - b / width));
        for (int order = 0; order < Orders;)
        {
            int from = ground[lots.Next(ground.Length)], to = ground[lots.Next(ground.Length)];
            if (map.Between(from, to) < 300_000L * 300_000) continue;
            order++;
            var world = new World(1, 40, WorldSettings.Match, map: map, starts: [0, 4]);
            int[] all = [.. Enumerable.Range(0, 12).Select(n => world.Add(Catalogue.Standard.Find(kinds[n * kinds.Length / 12]), 0, from))];
            world.OpenEyes(mapKnown: true, light: false);
            for (int t = 0; t < 200; t++) world.Step(); // first everybody finds a place to stand
            world.Give(new Command(0, OrderKind.Move, to, -1, [.. all.Select(world.IdOf)]));
            for (int t = 0; t < 60; t++) world.Step();
            IReadOnlyList<PathFinder.Stop> first = world.WholeWayOf(all[0]);
            if (first.Count > 0 && all.Any(i => world.WholeWayOf(i).Where((_, n) => n % 8 == 0).Any(s => first.Min(f => Away(f.Cell, s.Cell)) > Beside))) parted++;
        }
        return parted;
    }

    /// <summary>It was 18, 14 and 21 of 40 when each kind looked for a way of its own. The few that are left: the first ones get over before the sea comes, and the others do not.</summary>
    [Theory]
    [InlineData("Storm Coast")]
    [InlineData("Great Delta")]
    [InlineData("Northern Fjords")]
    public void Three_kinds_of_tanks_go_one_way(string name)
    {
        int parted = Parted(name, "bulwark", "furnace", "lightkeeper");
        output.WriteLine($"{name}: {parted} of {Orders}");
        Assert.True(parted <= 6, $"{parted} of {Orders} orders part the group");
    }
}
