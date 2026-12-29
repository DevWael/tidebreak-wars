using System.Reflection;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What Hard and Admiral think of besides the rest: docs/clever.md.</summary>
public class ThoughtTests
{
    private static Builder Of(BotLevel level) => new Match(MatchSetup.Bases(5, level) with { Map = Map.PracticeBases }).BuilderOf(0)!;

    [Fact]
    public void Only_Hard_and_Admiral_think_more_and_never_in_a_mission()
    {
        Assert.Equal(Thought.None, Of(BotLevel.Easy).Thoughts);
        Assert.Equal(Thought.None, Of(BotLevel.Medium).Thoughts);
        Assert.Equal(Thought.All, Of(BotLevel.Hard).Thoughts);
        Assert.Equal(Thought.All, Of(BotLevel.Admiral).Thoughts);
        foreach (MissionPlan plan in MissionPlan.All)
        {
            var match = new Match(plan.Setup(BotLevel.Admiral));
            for (int p = 0; p < match.Players.Length; p++) if (match.BuilderOf(p) is { } builder) Assert.Equal(Thought.None, builder.Thoughts);
        }
    }

    /// <summary>With the thought a unit that shoots aircraft is worth more against aircraft, and less against somebody who comes on foot.</summary>
    [Theory]
    [InlineData("storm-glider", true)]
    [InlineData("conscripts", false)]
    public void What_stands_before_its_door_counts_for_more(string foes, bool better)
    {
        int with = AntiAir(foes, Thought.All), without = AntiAir(foes, Thought.None);
        Assert.True(better ? with > without : with < without, $"{with} with it and {without} without");
    }

    /// <summary>What a Lightkeeper is worth to it for each 100 that a Halberd is, after it has seen an army of one kind.</summary>
    private static int AntiAir(string foes, Thought thoughts)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("germany", "russia") with { Map = Map.PracticeBases, MapKnown = true });
        World world = match.World;
        Builder builder = match.BuilderOf(0)!;
        typeof(Builder).GetField("_thoughts", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(builder, thoughts);
        int home = world.Map.Home(0, Mover.Land), foe = world.Types.Find(foes);
        for (int n = 0, put = 0; put < 12_000 / world.Types[foe].Cost && n < 4000; n++)
        {
            int at = home + (n % 12 - 6) * 3 - (n / 12 + 8) * 3 * world.Map.Width; // where the base sees them
            if (world.Map.Has(at) && world.CanPlace(foe, at)) { world.Add(foe, 1, at); put++; }
        }
        for (int t = 0; t < 2 * Tide.TicksPerSecond; t++) match.Step();
        Assert.Contains(Enumerable.Range(0, world.Count), i => world.Type[i] == foe && world.Views[0].HasMet(i));
        return builder.WorthNow(world.Types[world.Types.Find("lightkeeper")]) * 100 / builder.WorthNow(world.Types[world.Types.Find("halberd")]);
    }
}
