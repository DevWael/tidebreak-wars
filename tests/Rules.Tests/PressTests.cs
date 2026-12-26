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
    public void Only_a_match_of_more_than_two_knows_of_it_and_Easy_never()
    {
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Assert.False(new Match(MatchSetup.Teams(1, Map.PracticeEight, "1v1", level)).BuilderOf(0)!.Presses);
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
    public void Whoever_fights_an_enemy_who_is_nearly_out_stays_with_him()
    {
        var match = new Match(MatchSetup.Teams(4, "Salt Coast", "1v1v1", BotLevel.Medium));
        World world = match.World;
        while (world.Tick < 12 * 1200) match.Step();
        int hunter = Enumerable.Range(0, 3).First(p => match.RivalOf(p) >= 0), prey = match.RivalOf(hunter);
        // He loses his army and all that makes something but one building, and the hunter sees his base.
        bool one = false;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Player[i] != prey) continue;
            if (world.TypeOf(i).IsCore && !one) { one = true; continue; }
            if (world.TypeOf(i).IsCore || !world.TypeOf(i).IsBuilding) world.Harm(i, int.MaxValue, hunter);
        }
        world.Add(world.Types.Find("nato", Role.Scout), (byte)hunter, world.Map.Home(world.StartOf(prey), Mover.Land));
        for (int n = 0; n < 2 * 1200 && !match.Players[prey].Out && match.Winner < 0; n++)
        {
            match.Step();
            if (!match.Players[prey].Out) Assert.Equal(prey, match.RivalOf(hunter));
        }
    }

    /// <summary>When the sea stays away there is no water for a yard. Nobody keeps a finished one waiting for the whole match.</summary>
    [Fact]
    public void A_yard_without_a_harbour_is_given_up()
    {
        var match = new Match(MatchSetup.Teams(2, Map.PracticeEight, "1v1v1", BotLevel.Medium) with { Sea = SeaSpeed.LowWater });
        int longest = 0;
        int[] waits = new int[3];
        while (match.Winner < 0 && match.World.Tick < 22 * 1200)
        {
            match.Step();
            for (int p = 0; p < 3; p++)
            {
                waits[p] = match.Players[p].Queue.Any(j => j.Ready && match.World.Types[j.Type].Role == Role.Yard) ? waits[p] + 1 : 0;
                longest = Math.Max(longest, waits[p]);
            }
        }
        Assert.InRange(longest, 0, 6 * 1200);
    }
}
