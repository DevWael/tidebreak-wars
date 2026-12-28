using TidebreakWars.Film;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the table at the end of a match tells: the line, the moments on it, and the unit of the match.</summary>
public sealed class StoryTests
{
    private const int Second = Tide.TicksPerSecond;

    private static (Story Story, Match Match) Play(MatchSetup setup, bool watched, int most)
    {
        var match = new Match(setup);
        match.World.KeepEvents = true;
        var story = new Story();
        while (match.Winner < 0 && match.World.Tick < most) { match.World.Events.Clear(); match.Step(); if (watched) story.Note(match); }
        return (story, match);
    }

    [Fact]
    public void The_same_match_has_the_same_story_and_watching_it_changes_nothing()
    {
        MatchSetup setup = MatchSetup.Duel(5, BotLevel.Medium, BotLevel.Easy) with { PointsToWin = 260 };
        (Story one, Match first) = Play(setup, true, int.MaxValue);
        (Story two, Match second) = Play(setup, true, int.MaxValue);
        Assert.Equal(first.Fingerprint(), Play(setup, false, int.MaxValue).Match.Fingerprint());
        Assert.Equal(first.Fingerprint(), second.Fingerprint());
        Assert.Equal(one.Turns(), two.Turns());
        Assert.Equal(one.Strength.SelectMany(s => s), two.Strength.SelectMany(s => s));
        Assert.Equal(one.Best(-1), two.Best(-1));
    }

    [Fact]
    public void It_has_few_moments_in_their_order_and_the_last_one_is_the_end()
    {
        (Story story, Match match) = Play(MatchSetup.Duel(5, BotLevel.Medium, BotLevel.Easy) with { PointsToWin = 260 }, true, int.MaxValue);
        Turn[] turns = story.Turns();
        Assert.InRange(turns.Length, 2, Story.Most + 1);
        Assert.Equal((TurnKind.End, match.World.Tick, match.Winner), (turns[^1].Kind, turns[^1].Tick, turns[^1].Side));
        for (int n = 1; n < turns.Length; n++) Assert.True(turns[n].Tick > turns[n - 1].Tick);
        Assert.InRange(story.Strength.Length, match.World.Tick / Second, match.World.Tick / Second + 2);
        Assert.All(story.Strength, s => Assert.Equal(2, s.Length));
    }

    [Fact]
    public void The_unit_of_the_match_destroyed_something_and_belongs_to_the_side_that_was_asked_for()
    {
        (Story story, Match match) = Play(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Medium), true, 12 * 60 * Second);
        foreach (int side in (int[])[0, 1])
            if (story.Best(side) is { } best)
            {
                Assert.True(best.Side == side && best.Beaten > 0 && best.Worth > 0);
                Assert.False(match.World.Types[best.Type].IsBuilding);
            }
        Assert.True((story.Best(0) ?? story.Best(1)) != null, "twelve minutes of war have somebody who did well");
        Hero all = story.Best(-1)!.Value;
        Assert.True(all.Worth >= Math.Max(story.Best(0)?.Worth ?? 0, story.Best(1)?.Worth ?? 0));
    }

    [Fact]
    public void A_main_building_that_is_lost_is_a_moment_at_its_place()
    {
        var match = new Match(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Medium));
        World world = match.World;
        world.KeepEvents = true;
        var story = new Story();
        System.Reflection.MethodInfo remove = typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        while (Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).IsCore) < 3 && world.Tick < 900 * Second) { world.Events.Clear(); match.Step(); story.Note(match); } // until there is more than one building
        int main = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).Role == Role.Command), x = world.X[main], y = world.Y[main];
        for (int n = 0; n < 100; n++)
        {
            world.Events.Clear();
            match.Step();
            if (n == 40) remove.Invoke(world, [main, EventKind.Destroyed, -1]);
            story.Note(match);
        }
        Turn turn = Assert.Single(story.Turns(), t => t.Kind == TurnKind.MainLost);
        Assert.Equal((0, x, y), (turn.Side, turn.X, turn.Y));
    }
}
