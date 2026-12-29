using System.Reflection;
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
        Assert.False(Against(BotLevel.Hard).BuilderOf(0)!.Thoughts.HasFlag(Thought.Believes));
        Assert.True(Against(BotLevel.Hard).BuilderOf(0)!.Thoughts.HasFlag(Thought.Guards));
        Assert.Equal(Thought.All, Against().BuilderOf(0)!.Thoughts);
        foreach (MissionPlan plan in MissionPlan.All)
        {
            var match = new Match(plan.Setup(BotLevel.Admiral));
            for (int p = 0; p < match.Players.Length; p++) if (match.BuilderOf(p) is { } builder) Assert.Equal(Thought.None, builder.Thoughts);
        }
    }

    /// <summary>One squad at the door must not draw away the whole army.</summary>
    [Fact]
    public void A_small_intruder_does_not_call_the_whole_army()
    {
        int clever = Called(BotLevel.Admiral), before = Called(BotLevel.Medium);
        Assert.True(clever is >= 1 and <= 4 && before >= 12, $"{clever} of Admiral and {before} of Medium went");

        static int Called(BotLevel level)
        {
            Match match = Against(level);
            World world = match.World;
            int home = world.Map.Home(0, Mover.Land);
            int[] tanks = Put(match, "halberd", 0, home + 42 * world.Map.Width, 16);
            Step(match, 5);
            Put(match, "bulwark", 1, home - 14 * world.Map.Width, 1);
            foreach (int i in Enumerable.Range(0, world.Count).Where(i => world.Player[i] == 1)) world.Health[i] *= 5; // so that he lives until everybody has looked
            var called = new HashSet<int>();
            for (int n = 0; n < 6 * Tide.TicksPerSecond; n++) { match.Step(); foreach (int i in tanks) if (world.Order[i] == OrderKind.AttackMove) called.Add(i); }
            return called.Count;
        }
    }

    [Fact]
    public void Who_is_losing_goes_home_and_who_is_winning_stays()
    {
        Assert.InRange(Leaves(own: 4, foes: 9), 3, 4); // one may fall before they turn round
        Assert.Equal(0, Leaves(own: 12, foes: 3));

        static int Leaves(int own, int foes)
        {
            Match match = Against();
            World world = match.World;
            int far = world.Map.Home(1, Mover.Land);
            int[] tanks = Put(match, "halberd", 0, far + 14 * world.Map.Width, own);
            Step(match, 3);
            Builder builder = match.BuilderOf(0)!;
            FieldInfo roles = typeof(Builder).GetField("_role", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var role = (Array)roles.GetValue(builder)!;
            foreach (int i in tanks) role.SetValue(Enum.Parse(role.GetType().GetElementType()!, "Attacker"), i);
            Put(match, "bulwark", 1, far + 26 * world.Map.Width, foes);
            var gone = new HashSet<int>();
            for (int n = 0; n < 3 * Tide.TicksPerSecond; n++) { match.Step(); foreach (int i in tanks) if (role.GetValue(i)!.ToString() == "Army") gone.Add(i); }
            return gone.Count;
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
