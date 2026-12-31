using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What makes a match of many players come to an end: how computers send their armies, and that they finish what they begin.</summary>
public class PressTests
{
    [Fact]
    public void Nobody_follows_an_army_alone()
    {
        Assert.False(Builder.IsArmy(fresh: 1, size: 40, needed: 30, sea: false));
        Assert.True(Builder.IsArmy(fresh: 6, size: 40, needed: 30, sea: false));
        Assert.False(Builder.IsArmy(fresh: 6, size: 12, needed: 30, sea: false));
        Assert.True(Builder.IsArmy(fresh: 30, size: 30, needed: 30, sea: false));
        Assert.True(Builder.IsArmy(fresh: 6, size: 6, needed: 30, sea: true));
    }

    [Fact]
    public void Medium_knows_of_it_among_more_than_two_Hard_on_every_large_map_and_Easy_never()
    {
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Assert.Equal(level == BotLevel.Hard, new Match(MatchSetup.Teams(1, Map.PracticeEight, "1v1", level)).BuilderOf(0)!.Presses);
            Assert.False(new Match(MatchSetup.Bases(1, level, level) with { Map = Map.PracticeBases }).BuilderOf(0)!.Presses);
            Assert.Equal(level > BotLevel.Easy, new Match(MatchSetup.Teams(1, Map.PracticeEight, "1v1v1", level)).BuilderOf(2)!.Presses);
        }
    }

    [Fact]
    public void Dry_roads_join_the_start_places_of_Salt_Coast_and_not_the_islands_of_the_practice_map()
    {
        var match = new Match(MatchSetup.Teams(1, "Salt Coast", "1v1v1", BotLevel.Medium));
        for (int a = 0; a < 8; a++)
            for (int b = 0; b < 8; b++)
            {
                int straight = Numbers.Sqrt(match.World.Map.Between(match.World.Map.Home(a, Mover.Land), match.World.Map.Home(b, Mover.Land))) / 1000;
                // The way is a guess from steps along the cells, so it can be a little shorter than the straight line.
                Assert.True(match.Road(a, b) >= straight * 8 / 10, $"{a} {b}: {match.Road(a, b)} m, {straight} m straight");
                Assert.Equal(match.Road(a, b), match.Road(b, a));
            }
        var islands = new Match(MatchSetup.Teams(1, Map.PracticeEight, "1v1v1", BotLevel.Medium));
        Assert.Equal(0, islands.Road(3, 3));
        Assert.Equal(-1, islands.Road(0, 1));
    }

    [Fact]
    public void The_seed_decides_which_computer_thinks_first()
    {
        var first = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var match = new Match(MatchSetup.Teams(seed, Map.PracticeEight, "1v1v1", BotLevel.Medium));
            while (match.World.Tick < 400 && match.Players.All(p => p.Queue.Count == 0)) match.Step();
            first.Add(Array.FindIndex(match.Players, p => p.Queue.Count > 0));
        }
        Assert.Equal([0, 1, 2], first.Order());
    }

    [Fact]
    public void An_enemy_who_is_nearly_out_counts_for_more_than_an_attack_on_the_own_base()
    {
        Assert.Equal(0, Builder.Dying(cores: 3, isRival: true));
        Assert.True(Builder.Dying(cores: 2, isRival: true) > Builder.MostHurt);
        Assert.InRange(Builder.Dying(cores: 1, isRival: false), 1, Builder.MostHurt);
    }

    /// <summary>Three who are equally strong and each look for an enemy of their own would stay for ever.</summary>
    [Fact]
    public void Early_they_keep_apart_and_late_they_go_for_the_weakest_together()
    {
        int early = Of(power: 30, pressed: 2, late: false) - Of(power: 60, pressed: 0, late: false), late = Of(power: 30, pressed: 2, late: true) - Of(power: 60, pressed: 0, late: true);
        Assert.True(early < 0 && late > 250, $"{early} {late}"); // more than for the one whom it fights already
        static int Of(int power, int pressed, bool late) => Builder.Company(pressed, failed: 0, together: late) - Builder.Costs(power, own: 60, decides: late);
    }

    [Fact]
    public void To_finish_the_last_enemy_it_comes_with_twice_his_strength()
    {
        Assert.Equal(80, Builder.ToFinish(feared: 40, own: 200));
        Assert.True(Builder.ToFinish(feared: 100, own: 200) < 200); // else it would wait for ever
        Assert.Equal(Builder.ToFinish(feared: 0, own: 0), Builder.ToFinish(feared: 10, own: 60)); // and never with a handful
    }

    /// <summary>A place 75 m from the enemy's command post was right for a vent behind it. For twenty minutes everybody went there one by one and fell.</summary>
    [Fact]
    public void An_army_gathers_outside_the_base_of_its_enemy()
    {
        Assert.True(Builder.Suits(toTarget: 280, toHome: 320, chosen: false));
        Assert.False(Builder.Suits(toTarget: 280, toHome: 75, chosen: false));
        Assert.False(Builder.Suits(toTarget: 280, toHome: 75, chosen: true));
        Assert.True(Builder.Suits(toTarget: 400, toHome: 320, chosen: true)); // it does not move for a target that is a little further away
    }

    [Fact]
    public void A_yard_without_a_harbour_is_given_up()
    {
        // In many other matches the first player loses his base before he wants a yard: then there is nothing to see here.
        var match = new Match(MatchSetup.Teams(9, Map.PracticeEight, "1v1v1", BotLevel.Medium));
        World world = match.World;
        // Somebody has filled up the harbour of the first player.
        UnitType stone = world.Types[match.Own(0, Role.Turret)];
        int harbour = world.Map.Harbour(world.StartOf(0));
        for (int cell = 0; cell < world.Map.Cells; cell++)
            if (cell % 3 == 0 && cell / world.Map.Width % 3 == 0 && world.Map.Has(cell) && world.Map.Between(cell, harbour) < 250_000L * 250_000 && !world.Map.NeverCloses(Mover.Land, cell)) world.Map.Block(stone, cell, true);
        int waits = 0, longest = 0, seen = 0;
        while (match.Winner < 0 && world.Tick < 22 * 1200)
        {
            match.Step();
            waits = match.Players[0].Queue.Any(j => j.Ready && world.Types[j.Type].Role == Role.Yard) ? waits + 1 : 0;
            if (waits == 1) seen++;
            longest = Math.Max(longest, waits);
        }
        Assert.True(Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == 0 && world.Kind[i] == Mover.Fixed) > 8, "his base is gone: take another seed");
        Assert.Equal(1, seen); // it was made once, and not again
        Assert.InRange(longest, 1200, 5 * 1200);
    }
}
