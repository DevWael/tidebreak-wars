using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>One attack-move for units that cross the water at different times: they come together.</summary>
public class MusterTests(ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;

    private (double Light, double Heavy, int There, int Drowned, int Held) Cross(string coast, bool musters, OrderKind order)
    {
        var map = new Map(coast, 1, MatchMode.Bases);
        var world = new World(1, 200, WorldSettings.WithBases, map: map) { KeepEvents = true };
        if (!musters) Array.Fill(world.Wits, Wit.All & ~Wit.Musters);
        while (map.Clock.Phase(world.Tick) != TidePhase.Flood) world.Step();
        int home = map.Home(0, Mover.Land), goal = map.Home(1, Mover.Land);
        var places = new List<int>();
        foreach (int c in Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c)).OrderBy(c => map.Between(c, home)))
            if (places.Count < 24 && places.TrueForAll(p => map.Between(p, c) > 60_000_000)) places.Add(c);
        int[] army = [.. places.Select((c, n) => world.Add(world.Types.Find(n % 2 == 0 ? "halberd" : n % 4 == 1 ? "skiff-lancer" : "riflemen"), 0, c))];
        world.Give(new Command(0, order, goal, -1, [.. army.Select(world.IdOf)]));
        int drowned = 0, held = 0;
        var there = new Dictionary<int, int>();
        for (int t = 0; t < 420 * Second; t++)
        {
            world.Events.Clear();
            world.Step();
            drowned += world.Events.Count(e => e.Kind == EventKind.Drowned);
            if (t % Second != 0) continue;
            held = Math.Max(held, army.Count(world.WaitsForTide));
            foreach (int i in army) if (world.Alive[i] && map.Between(world.CellOf(i), goal) < 8_100_000_000) there.TryAdd(i, t / Second);
        }
        double Mean(bool heavy) => army.Where(i => there.ContainsKey(i) && (world.TypeOf(i).Id == "halberd") == heavy).Select(i => (double)there[i]).DefaultIfEmpty(-1).Average();
        var all = (Mean(false), Mean(true), there.Count, drowned, held);
        output.WriteLine($"{coast} {order}, waits {musters}: light after {all.Item1:F0} s, tanks after {all.Item2:F0} s, {there.Count} there, {drowned} drowned, {held} waited");
        return all;
    }

    [Theory]
    [InlineData("Wadden Sea")]
    [InlineData("Nile Delta")]
    [InlineData("Storm Coast")]
    public void Who_can_cross_at_once_waits_for_those_who_need_the_ebb(string coast)
    {
        var before = Cross(coast, false, OrderKind.AttackMove);
        var now = Cross(coast, true, OrderKind.AttackMove);
        Assert.Equal(0, now.Drowned);
        Assert.True(now.There >= before.There, $"{now.There} and {before.There}");
        if (before.Heavy - before.Light > 40) Assert.True(now.Heavy - now.Light < (before.Heavy - before.Light) / 2, $"{now.Heavy - now.Light:F0} s and {before.Heavy - before.Light:F0} s apart");
        Assert.True(now.Heavy < before.Heavy + 15);
    }
}
