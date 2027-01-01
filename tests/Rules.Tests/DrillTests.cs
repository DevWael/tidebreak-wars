using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Drills for every way of moving: docs/drills.md. What is said here about one of them can be seen from above with tools/drill_film.py.</summary>
public class DrillTests(ITestOutputHelper output)
{
    // Silly points for one unit on average, some room above what they are today. Before the first repair: bridge 102, gap-both 63, gap 49, gate 41, harbour 32.
    // One ship that lies elsewhere at the start makes much of a difference in the harbour (9 to 15), so that one is the mean of five starts: 12.4.
    private static readonly Dictionary<string, double> _limits = new()
    {
        ["start"] = 1, ["crowd"] = 9, ["slope"] = 5, ["over"] = 3, ["bridge"] = 55, ["bridge-one"] = 35, ["gate"] = 33, ["gap"] = 34, ["gap-both"] = 32, ["through"] = 12, ["built"] = 8, ["built-on"] = 16, ["harbour"] = 14,
        ["tide"] = 2, ["tide-go"] = 20, ["edge"] = 2, ["beyond"] = 5, ["wall"] = 5, ["behind"] = 12, ["flyer"] = 8, ["diver"] = 9, ["hurry"] = 6, ["changes"] = 9, ["ashore"] = 20, ["ferry"] = 38, ["sortie"] = 2,
    };

    public static TheoryData<string> Names => [.. Drill.All.Select(d => d.Name)];

    [Theory]
    [MemberData(nameof(Names))]
    public void Nobody_drowns_or_gets_lost_and_little_looks_silly(string name)
    {
        List<DrillResult> all = [.. Enumerable.Range(0, name == "harbour" ? Drill.Starts : 1).SelectMany(start => Drill.RunAll((drill, _, _) => drill == name, threads: 2, start: start)).OrderByDescending(r => r.Silly)];
        output.WriteLine(DrillResult.Head);
        foreach (DrillResult one in all) output.WriteLine(one.ToString());
        Assert.NotEmpty(all);
        Assert.All(all, r => Assert.True(r.Drowned == 0 && r.Missing == 0, r.ToString()));
        Assert.True(all.Average(r => r.Silly) < _limits[name], $"{all.Average(r => r.Silly):F1}, worst: {all[0]}");
    }

    private static (DrillResult Now, DrillResult Before) Both(string drill, string unit, int count) => (Drill.Run(drill, unit, count)!, Drill.Run(drill, unit, count, without: Wit.Queues)!);

    [Theory]
    [InlineData("bridge", "halberd", 60)]
    [InlineData("gap", "halberd", 60)]
    [InlineData("gate", "halberd", 60)]
    [InlineData("harbour", "groundswell", 8)]
    public void Where_it_is_narrow_one_goes_after_the_other(string drill, string unit, int count)
    {
        (DrillResult now, DrillResult before) = Both(drill, unit, count);
        Assert.True(now.Swings * 3 < before.Swings, $"{now.Swings:F1} times back and forth, before {before.Swings:F1}");
        Assert.True(now.Extra * 1.7 < before.Extra, $"{now.Extra:F0} % too far, before {before.Extra:F0}");
        Assert.True(now.Took < before.Took * 1.1, $"{now.Took:F0} s, before {before.Took:F0}");
    }

    [Fact]
    public void On_a_bridge_everybody_keeps_to_the_right()
    {
        int right = 0, wrong = 0;
        Drill.Run("bridge", "halberd", 12, world =>
        {
            Bridge bridge = world.Map.Bridges[0];
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.IsMoving(i) || !world.Map.IsDeck(world.CellOf(i))) continue;
                // It leads from north to south. Who goes south has the west on his right.
                bool south = world.Map.CentreY(world.Destination(i)) > bridge.Plan.To[1], west = world.X[i] < bridge.Plan.From[0];
                if (south == west) right++; else wrong++;
            }
        });
        Assert.True(right > 9 * wrong && right > 200, $"{right} on the right and {wrong} on the wrong side");
    }

    [Fact]
    public void Ships_do_not_wait_in_the_shallows_until_they_lie_on_the_mud()
    {
        (DrillResult now, DrillResult before) = Both("tide-go", "lamplighter", 12);
        Assert.True(now.Wet < 1 && before.Wet > 10, $"{now.Wet:F1} s aground, before {before.Wet:F1}");
    }

    [Fact]
    public void Jets_on_one_target_do_not_fly_inside_each_other()
    {
        // Afterburner, which crews use by themselves now, spreads them too: so before is without both.
        DrillResult now = Drill.Run("flyer", "kestrel", 12)!, before = Drill.Run("flyer", "kestrel", 12, without: Wit.Queues | Wit.Obeys)!;
        Assert.True(now.Inside * 3 < before.Inside, $"{now.Inside:F1} s, before {before.Inside:F1}");
    }

    /// <summary>Three groups at once over more than half of a real map, two of them the same way and one against them.</summary>
    [Theory]
    [InlineData("Nile Delta", "gun-truck", 5UL)]
    [InlineData("Strait of Malacca", "gun-truck", 6UL)]
    [InlineData("Storm Coast", "halberd", 6UL)]
    public void On_a_long_way_over_a_real_map_they_come_through(string map, string unit, ulong seed)
    {
        DrillResult now = Drill.March(map, unit, 20, seed)!, before = Drill.March(map, unit, 20, seed, without: Wit.Queues)!;
        output.WriteLine($"{DrillResult.Head}\n{now}\n{before}");
        Assert.True(now.Missing + now.Drowned <= 1, now.ToString());
        Assert.True(now.Swings * 2 < before.Swings, $"{now.Swings:F1} times back and forth, before {before.Swings:F1}");
        Assert.True(now.Silly < before.Silly, $"{now.Silly:F0} silly points, before {before.Silly:F0}");
    }

    /// <summary>The sea closes the way while they are on the flats. They save themselves, wait, and drive on: before, they forgot where they were sent, or drowned on the way there.</summary>
    [Theory]
    [InlineData(4UL)]
    [InlineData(5UL)]
    public void Whoever_has_to_run_from_the_sea_goes_on_with_his_order(ulong seed)
    {
        DrillResult now = Drill.March("Storm Coast", "gun-truck", 20, seed)!, before = Drill.March("Storm Coast", "gun-truck", 20, seed, without: Wit.Queues | Wit.Parks)!; // waiting on the bank (Parks) alone saves them too
        Assert.True(now.Missing + now.Drowned == 0, now.ToString());
        Assert.True(before.Missing + before.Drowned > 1, before.ToString());
    }

    [Fact]
    public void Two_programs_see_the_same()
    {
        foreach ((string drill, string unit) in (ReadOnlySpan<(string, string)>)[("bridge", "gun-truck"), ("gap-both", "lamplighter"), ("tide-go", "groundswell")])
            Assert.Equal(Drill.Run(drill, unit, 12)!.Print, Drill.Run(drill, unit, 12)!.Print);
    }
}
