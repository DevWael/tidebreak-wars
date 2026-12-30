using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>A large army that waits for the sea: nobody is pushed into the water, they do not stand inside each other, and all come over.</summary>
public class ShoreCrowdTests(ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>Whether two hulls reach more than 0.6 m into each other: a hull is a line with round ends.</summary>
    private static bool Inside(World world, int a, int b)
    {
        UnitType me = world.TypeOf(a), you = world.TypeOf(b);
        foreach (int mine in me.Hull)
            foreach (int theirs in you.Hull)
            {
                long x = world.X[a] - world.X[b] + (world.FaceX[a] * mine - world.FaceX[b] * theirs) / 1000, y = world.Y[a] - world.Y[b] + (world.FaceY[a] * mine - world.FaceY[b] * theirs) / 1000;
                long near = me.Radius + you.Radius - 600;
                if (x * x + y * y < near * near) return true;
            }
        return false;
    }

    // At high water the whole army is sent over the sea floor. Without room it is as it was before.
    private (int Drowned, double Inside, int There, double Seconds) Cross(string coast, int count, bool room)
    {
        var map = new Map(coast, 1, MatchMode.Bases);
        var world = new World(1, 200, WorldSettings.WithBases, map: map) { KeepEvents = true };
        if (!room) Array.Fill(world.Wits, Wit.All & ~Wit.Room);
        while (map.Clock.Phase(world.Tick) != TidePhase.Flood) world.Step();
        int home = map.Home(0, Mover.Land), goal = map.Home(1, Mover.Land);
        var places = new List<int>();
        foreach (int c in Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c)).OrderBy(c => map.Between(c, home)))
            if (places.Count < count && places.TrueForAll(p => map.Between(p, c) > 60_000_000)) places.Add(c);
        int[] tanks = [.. places.Select(c => world.Add(world.Types.Find("halberd"), 0, c))];
        world.Give(new Command(0, OrderKind.AttackMove, goal, -1, [.. tanks.Select(world.IdOf)]));
        int drowned = 0;
        double inside = 0;
        var there = new Dictionary<int, int>();
        for (int t = 0; t < 420 * Second; t++)
        {
            world.Events.Clear();
            world.Step();
            drowned += world.Events.Count(e => e.Kind == EventKind.Drowned);
            if (t % Second != 0) continue;
            foreach (int i in tanks) if (world.Alive[i] && map.Between(world.CellOf(i), goal) < 3_600_000_000) there.TryAdd(i, t / Second);
            if (t / Second is < 90 or >= 150) continue;
            int[] alive = [.. tanks.Where(i => world.Alive[i])];
            inside += alive.Count(a => alive.Any(b => b != a && Inside(world, a, b))) / 60.0 / alive.Length;
        }
        (int, double, int, double) all = (drowned, inside, there.Count, there.Count == 0 ? 0 : there.Values.Average());
        output.WriteLine($"{coast} {count}, room {room}: {drowned} drowned, {inside:P0} inside each other in the third minute, {there.Count} there after {all.Item4:F0} s on average, the last {there.Values.DefaultIfEmpty().Max()}");
        return all;
    }

    [Theory]
    [InlineData("Wadden Sea", 50)]
    [InlineData("Nile Delta", 50)]
    [InlineData("Storm Coast", 80)]
    public void An_army_that_waits_for_the_sea_stands_well_and_comes_over_whole(string coast, int count)
    {
        var now = Cross(coast, count, true);
        var before = Cross(coast, count, false);
        Assert.Equal(0, now.Drowned);
        Assert.True(now.Inside <= Math.Max(0.1, before.Inside + 0.05), $"{now.Inside:P0}");
        Assert.True(now.There >= before.There && now.There >= count * 9 / 10, $"{now.There} and {before.There} of {count}");
        Assert.True(now.Seconds < before.Seconds + 15, $"{now.Seconds:F0} s and {before.Seconds:F0} s");
    }
}
