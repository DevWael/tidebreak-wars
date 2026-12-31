using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>How units stand when they have come to rest: ships in a bay, a yard in front of a factory, a shoal when the sea comes. docs/drills.md</summary>
public class ParkTests(ITestOutputHelper output)
{
    [Fact]
    public void They_find_room()
    {
        List<ParkResult> all = ParkDrill.RunAll();
        output.WriteLine(ParkResult.Head);
        foreach (ParkResult one in all) output.WriteLine(one.ToString());
        // Thirty ships in a bay for half of them: water around each, all bows the same way, and the way out is free.
        Assert.All(all.Where(r => r.Who == "fleet"), r => Assert.True(r.Inside == 0 && r.Tight == 0 && r.Along >= 95 && r.Free >= 80 && r.Lost == 0, r.ToString()));
        // A yard: a few of each kind stand alone, the others beside their own, and everybody gets out.
        Assert.All(all.Where(r => r.Drill.StartsWith("yard")), r => Assert.True(r.Tight == 0 && r.Along >= 95 && r.Free == 100 && r.Lost == 0 && (r.Count < 30 || r.Kinds >= 90), r.ToString()));
        // The shoal has room for about thirty. Before, half of twelve drowned.
        Assert.All(all.Where(r => r.Drill == "shoal" && r.Count <= 30), r => Assert.True(r.Lost == 0 && (r.Count > 20 || r.Inside == 0), r.ToString()));
        Assert.All(all.Where(r => r.Drill == "field"), r => Assert.True(r.Tight == 0, r.ToString()));
    }

    /// <summary>What was wrong before, so that nobody makes a drill easier by mistake.</summary>
    [Theory]
    [InlineData("shoal", 12)]
    [InlineData("bay", 30)]
    [InlineData("dock", 30)]
    [InlineData("yard", 30)]
    public void It_was_wrong_before(string drill, int count)
    {
        ParkResult before = ParkDrill.Run(drill, count, Wit.Parks);
        Assert.True(before.Silly > 25, before.ToString());
    }

    [Fact]
    public void Both_sides_get_mirrored_berths()
    {
        var map = new Map("Storm Coast");
        var world = new World(5, 100, WorldSettings.WithBases, map: map);
        string[] kinds = ["lamplighter", "groundswell", "coxswain", "moray", "oxcart", "splinter"];
        int home = map.Home(0, Mover.Ship);
        var units = new List<int>[2] { [], [] };
        for (int n = 0; n < 12; n++)
            for (int side = 0; side < 2; side++)
                units[side].Add(world.Add(world.Types.Find(kinds[n % kinds.Length]), (byte)side, side == 0 ? home + n * 4 : map.Opposite(home + n * 4), quietly: true));
        int goal = Enumerable.Range(20, 60).Select(n => home + n * map.Width).Concat(Enumerable.Range(20, 60).Select(n => home + n)).First(c => map.InGrid(c) && map.NeverCloses(Mover.Ship, c) && map.Region(Mover.Ship, c) == map.Region(Mover.Ship, home));
        for (int side = 0; side < 2; side++) world.Give(new Command((byte)side, OrderKind.Move, side == 0 ? goal : map.Opposite(goal), -1, [.. units[side].Select(world.IdOf)]));
        for (int tick = 0; tick < 3; tick++) world.Step();
        for (int n = 0; n < 12; n++) Assert.Equal(map.Opposite(world.GoalOf(units[0][n])), world.GoalOf(units[1][n]));
    }

    [Fact]
    public void The_same_yard_fills_the_same_way_every_time()
    {
        ulong Print(int count)
        {
            ulong print = 0;
            ParkDrill.Run("yard", count, watch: w => print = print * 31 + w.Fingerprint());
            return print;
        }
        Assert.Equal(Print(12), Print(12));
    }
}
