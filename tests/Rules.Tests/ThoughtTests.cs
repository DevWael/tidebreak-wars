using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What Hard and Admiral think of besides the rest: docs/clever.md.</summary>
public class ThoughtTests
{
    /// <summary>A computer against somebody who gives no orders.</summary>
    private static Match Against(BotLevel level = BotLevel.Admiral) => new(MatchSetup.Bases(5, level).With("germany", "russia") with { Map = Map.PracticeBases, MapKnown = true });

    private static int[] Put(Match match, string type, byte player, int cell, int count)
    {
        World world = match.World;
        var units = new List<int>();
        for (int n = 0; units.Count < count && n < 4000; n++)
        {
            int at = cell + (n % 12 - 6) * 3 + (n / 12 - 4) * 3 * world.Map.Width;
            if (world.Map.Has(at) && world.CanPlace(world.Types.Find(type), at) && world.Map.Region(world.Types[world.Types.Find(type)].Mover, at) == world.Map.Region(world.Types[world.Types.Find(type)].Mover, cell)) units.Add(world.Add(world.Types.Find(type), player, at));
        }
        Assert.Equal(count, units.Count);
        return [.. units];
    }

    private static void Step(Match match, int seconds) { for (int n = 0; n < seconds * Tide.TicksPerSecond; n++) match.Step(); }

    [Fact]
    public void Easy_and_Medium_and_missions_play_as_before()
    {
        Assert.Equal(Thought.None, Against(BotLevel.Easy).BuilderOf(0)!.Thoughts);
        Assert.Equal(Thought.None, Against(BotLevel.Medium).BuilderOf(0)!.Thoughts);
        Assert.Equal(Thought.All, Against(BotLevel.Hard).BuilderOf(0)!.Thoughts);
        Assert.Equal(Thought.All, Against().BuilderOf(0)!.Thoughts);
        foreach (MissionPlan plan in MissionPlan.All)
        {
            var match = new Match(plan.Setup(BotLevel.Admiral));
            for (int p = 0; p < match.Players.Length; p++) if (match.BuilderOf(p) is { } builder) Assert.Equal(Thought.None, builder.Thoughts);
        }
    }

    [Fact]
    public void Aircraft_that_nobody_of_it_can_hit_count_for_more_until_somebody_can()
    {
        Assert.Equal(100, Gap(0, 0));
        Assert.True(Gap(4, 0) > 300, $"{Gap(4, 0)}");
        Assert.True(Gap(4, 12) < Gap(4, 0));

        static int Gap(int gliders, int answers)
        {
            Match match = Against();
            World world = match.World;
            int home = world.Map.Home(0, Mover.Land);
            Put(match, "war-hangar", 0, home + 24, 1);
            Put(match, "thunderhead", 0, home + 14 * world.Map.Width, 6);
            if (answers > 0) Put(match, "lightkeeper", 0, home - 14 * world.Map.Width, answers);
            if (gliders > 0) Put(match, "storm-glider", 1, world.Map.Front(0), gliders);
            Step(match, 8);
            return match.BuilderOf(0)!.GapInTheSky;
        }
    }
}
