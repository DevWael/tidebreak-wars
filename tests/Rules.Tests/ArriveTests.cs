using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A group on a long way closes up before it is there: World.March.cs.</summary>
public class ArriveTests
{
    private static readonly int Skiff = Catalogue.Standard.Find("skiff-lancer");

    /// <summary>Four are far ahead and four behind, all of one kind. How far behind the first four are the others when those are 60 m from the place, and when is that?</summary>
    private static (int Gap, int At, int Stood) March(OrderKind order, bool closes)
    {
        var map = new Map("Storm Coast", 1, MatchMode.Vents, SeaSpeed.LowWater);
        var world = new World(1, 40, WorldSettings.Match, map: map, starts: [0, 4]);
        if (!closes) world.Wits[0] = Wit.All & ~Wit.Closes;
        bool Good(int cell) => map.NeverCloses(Mover.Land, cell) && map.CanPark(Mover.Land, cell);
        int home = map.Home(0, Mover.Land), region = map.Region(Mover.Land, home);
        long Off(int from, int to, long metres) => Math.Abs(map.Between(from, to) - metres * metres * 1_000_000);
        int[] ground = [.. Enumerable.Range(0, map.Cells).Where(c => Good(c) && map.Region(Mover.Land, c) == region)];
        int goal = ground.MinBy(c => Off(c, home, 700));
        int ahead = ground.Where(c => map.Between(c, goal) < map.Between(home, goal)).MinBy(c => Off(c, home, 110));
        int[] first = [.. Enumerable.Range(0, 4).Select(_ => world.Add(Skiff, 0, ahead))], last = [.. Enumerable.Range(0, 4).Select(_ => world.Add(Skiff, 0, home))];
        world.OpenEyes(mapKnown: true, light: false);
        world.Give(new Command(0, order, goal, -1, [.. first.Concat(last).Select(world.IdOf)]));
        int stood = 0;
        double Far(int[] who) => who.Average(i => Math.Sqrt(map.Between(world.CellOf(i), goal))) / 1000;
        for (int t = 0; t < 4 * 1200; t++)
        {
            int x = world.X[first[0]], y = world.Y[first[0]];
            world.Step();
            if (t > 100 && (x, y) == (world.X[first[0]], world.Y[first[0]])) stood++;
            if (Far(first) < 60) return ((int)(Far(last) - Far(first)), t, stood);
        }
        return (999, 9999, stood);
    }

    [Fact]
    public void The_first_ones_let_the_last_ones_come_up_and_never_stand()
    {
        (int gap, int at, int stood) = March(OrderKind.AttackMove, closes: true);
        (int before, int earlier, _) = March(OrderKind.AttackMove, closes: false);
        Assert.True(gap * 3 < before * 2, $"{gap} m and {before} m before");
        Assert.True(at - earlier < 40 * Tide.TicksPerSecond, $"{(at - earlier) / 20} s later");
        Assert.True(stood < 20, $"stood for {stood} ticks");
    }

    [Fact]
    public void A_plain_move_is_as_it_was() => Assert.Equal(March(OrderKind.Move, closes: false), March(OrderKind.Move, closes: true));
}
