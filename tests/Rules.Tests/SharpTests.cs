using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The sharp battles: each can be won with one star by what everybody tries, with three by its trick, and with nothing at all it is lost.</summary>
public class SharpTests
{
    public static TheoryData<string> All => [.. MissionPlan.Sharp.Select(m => m.Id)];

    internal static Match Play(MissionPlan plan, SharpWay way, SeaSpeed? sea = null, int late = 0)
    {
        MatchSetup setup = plan.Setup(BotLevel.Medium);
        var match = new Match(sea is { } speed ? setup with { Sea = speed } : setup);
        Go(match, new SharpPilot(match, way, late), 40 * 60 * Tide.TicksPerSecond);
        return match;
    }

    private static void Go(Match match, SharpPilot pilot, int until)
    {
        while (match.Winner < 0 && match.World.Tick < until) { pilot.Think(); match.Step(); match.World.Events.Clear(); }
    }

    [Fact]
    public void They_are_counted_from_one_without_a_gap_and_none_has_the_name_of_a_mission()
    {
        Assert.Equal(Enumerable.Range(1, MissionPlan.Sharp.Length), MissionPlan.Sharp.Select(m => m.Number));
        Assert.Empty(MissionPlan.Sharp.Select(m => m.Id).Intersect(MissionPlan.All.Select(m => m.Id)));
        Assert.All(MissionPlan.Sharp, m => Assert.Same(m, MissionPlan.Find(m.Id)));
        Assert.Null(MissionPlan.Sharp[^1].Next);
        // No place twice, and no trick twice: the third star of each asks for something else.
        Assert.Equal(MissionPlan.Sharp.Length, MissionPlan.Sharp.Select(m => m.Map).Distinct().Count());
        Assert.Equal(MissionPlan.Sharp.Length, MissionPlan.Sharp.Select(m => m.Stars![1].Text).Distinct().Count());
    }

    /// <summary>What is written for a glance: docs/wording.md.</summary>
    [Theory, MemberData(nameof(All))]
    public void Its_texts_are_short(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        Assert.All(plan.Goals, g => Assert.InRange(g.Text.Split(' ').Length, 1, 6));
        Assert.Single(plan.Briefing);
        Assert.InRange(plan.Briefing[0].Text.Split(' ').Length, 3, 17);
        Assert.InRange(plan.Title.Length, 3, 18);
        Assert.InRange(plan.Aim!.Text.Length, 3, 22);
        Assert.All(plan.Stars!, s => Assert.InRange(s.Text.Length, 3, 21));
        Assert.InRange(plan.Minutes, 3, 8);
    }

    [Theory, MemberData(nameof(All))]
    public void Everything_stands_where_the_file_wants_it(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        var match = new Match(plan.Setup(BotLevel.Medium));
        Assert.Equal((plan.Units ?? []).Sum(u => u.Count?.At(BotLevel.Medium) ?? 1), match.Mission!.Units.Count);
        int next = 0;
        foreach (MissionGroup group in plan.Units ?? [])
            for (int n = 0; n < (group.Count?.At(BotLevel.Medium) ?? 1); n++)
            {
                int slot = match.World.SlotOf(match.Mission.Units[next++].Id), cell = match.World.CellOf(slot);
                double far = Math.Sqrt(match.World.Map.Between(cell, match.PlaceOf(group.At))) / 1000;
                Assert.True(far <= plan.Places[group.At][2] + 10, $"{group.Type} at {group.At} is {far:F0} m away");
                if (match.World.Kind[slot] != Mover.Fixed) Assert.False(match.World.Map.IsClosed(match.World.Kind[slot], cell, 0), $"{group.Type} at {group.At}");
            }
        // The camera begins where the player's own are.
        int[] look = plan.Look!;
        Assert.InRange(look[2], 100, 330);
        Assert.Contains(Enumerable.Range(0, match.World.Count), i => match.World.Alive[i] && match.World.Player[i] == 0 && Math.Abs(match.World.X[i] / 1000 - look[0]) < look[2] / 2 && Math.Abs(match.World.Y[i] / 1000 - look[1]) < look[2] / 2);
    }

    [Theory, MemberData(nameof(All))]
    public void Who_does_nothing_loses(string id)
    {
        Match match = Play(MissionPlan.Find(id)!, SharpWay.Nothing);
        Assert.Equal((1, 0), (match.Winner, match.Stars));
        Assert.True(match.World.Tick / 20 < 9 * 60, $"{match.World.Tick / 20} s");
    }

    [Theory, MemberData(nameof(All))]
    public void A_save_goes_on_in_the_same_way(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        MatchState state = MatchState.Begin(new Match(plan.Setup(BotLevel.Medium)));
        Match first = state.Match;
        Go(first, new SharpPilot(first, SharpWay.Trick), 60 * Tide.TicksPerSecond);
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Equal(first.Fingerprint(), loaded.Fingerprint());
        for (int n = 0; n < 1200; n++) { first.Step(); loaded.Step(); first.World.Events.Clear(); loaded.World.Events.Clear(); }
        Assert.Equal(first.Fingerprint(), loaded.Fingerprint());
        Assert.Equal(first.Stars, loaded.Stars);
    }

    /// <summary>The sea can begin anywhere in its day, and comes and goes as always from there.</summary>
    [Fact]
    public void The_sea_begins_where_the_file_says()
    {
        MissionPlan plan = MissionPlan.Find("reef")!;
        foreach ((SeaSpeed speed, int times) in ((SeaSpeed, int)[])[(SeaSpeed.Normal, 1), (SeaSpeed.Slow, 2), (SeaSpeed.VerySlow, 4)])
        {
            var match = new Match(plan.Setup(BotLevel.Medium) with { Sea = speed });
            Assert.Equal(TidePhase.Flood, match.World.Map.Clock.Phase(0));
            Assert.Equal((390 - plan.SeaFrom) * times * Tide.TicksPerSecond, match.World.Map.Clock.TicksToNextPhase(0));
        }
    }
}

// In classes of their own, because these run side by side.
public class SharpTrickTests
{
    /// <summary>Also when he looks around for some seconds first.</summary>
    [Theory, MemberData(nameof(SharpTests.All), MemberType = typeof(SharpTests))]
    public void Its_trick_wins_three_stars(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        foreach (int late in (int[])[0, 5, 8])
        {
            Match match = SharpTests.Play(plan, SharpWay.Trick, late: late);
            Assert.True(match.Winner == 0 && match.Stars == 7, $"{late} s late: winner {match.Winner}, stars {match.Stars} after {match.World.Tick / 20} s");
            Assert.InRange(match.World.Tick / 20, 150, 8 * 60);
        }
    }
}

public class SharpPlainTests
{
    [Theory, MemberData(nameof(SharpTests.All), MemberType = typeof(SharpTests))]
    public void What_everybody_tries_wins_too_but_not_the_star_of_the_trick(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        foreach (int late in (int[])[0, 5, 8])
        {
            Match match = SharpTests.Play(plan, SharpWay.Plain, late: late);
            Assert.True(match.Winner == 0 && match.Stars == 1, $"{late} s late: winner {match.Winner}, stars {match.Stars} after {match.World.Tick / 20} s");
        }
    }
}

public class SharpSeaTests
{
    /// <summary>Where the sea matters it must not matter how fast it is.</summary>
    [Theory, MemberData(nameof(SharpTests.All), MemberType = typeof(SharpTests))]
    public void It_is_the_same_with_a_slower_sea(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        if (plan.Sea != SeaSpeed.Normal) return; // it has the same sea for ever
        foreach (SeaSpeed sea in (SeaSpeed[])[SeaSpeed.Slow, SeaSpeed.VerySlow])
        {
            Match trick = SharpTests.Play(plan, SharpWay.Trick, sea), plain = SharpTests.Play(plan, SharpWay.Plain, sea), nothing = SharpTests.Play(plan, SharpWay.Nothing, sea);
            Assert.True((trick.Winner, trick.Stars, plain.Winner, plain.Stars & 5, nothing.Winner) == (0, 7, 0, 1, 1), $"{sea}: {trick.Stars}, {plain.Stars}, {nothing.Winner}");
        }
    }
}
