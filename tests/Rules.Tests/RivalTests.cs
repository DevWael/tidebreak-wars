using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Whom the computer fights when there are several, and what an Admiral does with his money.</summary>
public class RivalTests
{
    private static Match Play(string teams, ulong seed, int minutes, BotLevel level = BotLevel.Medium, Action<Match>? look = null)
    {
        var match = new Match(MatchSetup.Teams(seed, Map.PracticeEight, teams, level));
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            match.Step();
            if (match.World.Tick % 200 == 0) look?.Invoke(match);
        }
        return match;
    }

    [Theory, InlineData("1v1v1v1"), InlineData("2v2v2")]
    public void Everybody_fights_an_enemy_who_still_plays(string teams)
    {
        int asked = 0;
        Play(teams, 5, 9, look: match =>
        {
            for (int p = 0; p < match.Players.Length; p++)
            {
                if (match.Players[p].Out || match.RivalOf(p) is not (>= 0 and var rival)) continue;
                asked++;
                Assert.NotEqual(match.World.SideOf(p), match.World.SideOf(rival));
            }
        });
        Assert.True(asked > 50, $"{asked}");
    }

    [Fact]
    public void Eight_enemies_do_not_all_go_for_the_same_one()
    {
        int worst = 0;
        Play("1v1v1v1v1v1v1v1", 3, 7, look: match =>
        {
            if (match.World.Tick > 2400) worst = Math.Max(worst, Enumerable.Range(0, 8).Max(target => Enumerable.Range(0, 8).Count(p => match.RivalOf(p) == target)));
        });
        Assert.InRange(worst, 1, 4);
    }

    [Fact]
    public void Allies_go_for_the_same_enemy()
    {
        int together = 0, all = 0;
        Play("2v2v2", 4, 9, look: match =>
        {
            if (match.World.Tick < 2400) return;
            for (int side = 0; side < 3; side++)
            {
                int[] pair = [.. Enumerable.Range(0, 6).Where(p => match.World.SideOf(p) == side && match.RivalOf(p) >= 0)];
                if (pair.Length < 2) continue;
                all++;
                if (match.World.SideOf(match.RivalOf(pair[0])) == match.World.SideOf(match.RivalOf(pair[1]))) together++;
            }
        });
        Assert.True(together * 2 > all, $"{together} of {all}");
    }

    [Fact]
    public void An_Admiral_with_much_money_works_on_many_things_at_once_and_the_others_do_not()
    {
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            var match = new Match(MatchSetup.Bases(2, level, BotLevel.Easy) with { Map = Map.PracticeBases, UnlimitedMoney = true });
            int most = 1;
            while (match.Winner < 0 && match.World.Tick < 12 * 1200) { match.Step(); most = Math.Max(most, match.Players[0].AtOnce); }
            Assert.True(level == BotLevel.Admiral ? most > 3 : most == 1, $"{level}: {most}");
        }
    }

    [Fact]
    public void A_poor_Admiral_makes_one_thing_after_the_other()
    {
        var match = new Match(MatchSetup.Bases(2, BotLevel.Admiral, BotLevel.Easy) with { Map = Map.PracticeBases });
        for (int n = 0; n < 5 * 1200; n++) { match.Step(); Assert.Equal(1, match.Players[0].AtOnce); }
    }

    [Theory, InlineData("1v1v1"), InlineData("2v2")]
    public void The_same_match_comes_out_twice(string teams) => Assert.Equal(Play(teams, 8, 6, BotLevel.Admiral).Fingerprint(), Play(teams, 8, 6, BotLevel.Admiral).Fingerprint());
}
