using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Whom the computer fights when there are several, and what an Admiral does with his money.</summary>
public class RivalTests
{
    private static Match Play(string teams, ulong seed, int minutes, BotLevel level = BotLevel.Medium, Action<Match>? look = null, Func<bool>? until = null)
    {
        var match = new Match(MatchSetup.Teams(seed, Map.PracticeEight, teams, level));
        while (match.Winner < 0 && match.World.Tick < minutes * 1200 && until?.Invoke() != true)
        {
            match.Step();
            if (match.World.Tick % 200 == 0) look?.Invoke(match);
        }
        return match;
    }

    [Theory, InlineData("1v1v1v1"), InlineData("2v2v2")]
    public void Everybody_fights_an_enemy_who_still_plays(string teams)
    {
        int asked = 0, fell = -1;
        Play(teams, 5, 9, look: match =>
        {
            // In the middle one of them loses everything. Whoever fought him has to look for somebody else.
            if (fell < 0 && match.World.Tick >= 6 * 1200)
            {
                fell = match.World.Tick;
                for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.SideOf(match.World.Player[i]) == 1 && match.World.TypeOf(i).IsBuilding) match.World.Harm(i, int.MaxValue, 0);
                return;
            }
            for (int p = 0; p < match.Players.Length; p++)
            {
                if (match.Players[p].Out || match.RivalOf(p) is not (>= 0 and var rival)) continue;
                asked++;
                if (fell >= 0 && match.World.Tick >= fell + 400) Assert.False(match.Players[rival].Out);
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

    // Both at the same one for the whole match: on Easy and Medium he had no chance, and his friend nothing to do.
    [Theory, InlineData(BotLevel.Easy), InlineData(BotLevel.Medium)]
    public void Two_weaker_computers_take_an_enemy_each(BotLevel level)
    {
        (int together, int all, int[] aimed) = Aimed(level, seed: 4);
        Assert.True(together * 2 < all, $"{together} of {all}");
        Assert.All(aimed, times => Assert.True(times * 10 > all, string.Join(' ', aimed)));
    }

    [Fact]
    public void Two_strong_computers_go_for_the_same_enemy()
    {
        // Three matches: one alone says little, and every change of a unit moves it by some looks.
        (int Together, int All, int[] Aimed)[] three = [Aimed(BotLevel.Hard, seed: 4), Aimed(BotLevel.Hard, seed: 5), Aimed(BotLevel.Hard, seed: 6)];
        (int together, int all) = (three.Sum(m => m.Together), three.Sum(m => m.All));
        Assert.True(together * 10 > all * 7, string.Join(", ", three.Select(m => $"{m.Together} of {m.All}")));
    }

    /// <summary>In two against two: how often two friends had the same enemy, how often that was looked at, and how often each player was somebody's enemy.</summary>
    private static (int Together, int All, int[] Aimed) Aimed(BotLevel level, ulong seed)
    {
        int together = 0, all = 0;
        int[] aimed = new int[4];
        Play("2v2", seed, 12, level, match =>
        {
            if (match.World.Tick < 2400 || match.Players.Any(p => p.Out)) return;
            for (int side = 0; side < 2; side++)
            {
                int[] pair = [.. Enumerable.Range(0, 4).Where(p => match.World.SideOf(p) == side && match.RivalOf(p) >= 0)];
                if (pair.Length < 2) continue;
                all++;
                if (match.RivalOf(pair[0]) == match.RivalOf(pair[1])) together++;
                foreach (int p in pair) aimed[match.RivalOf(p)]++;
            }
        });
        return (together, all, aimed);
    }

    [Fact]
    public void Over_a_sea_that_never_falls_others_than_ships_attack_too()
    {
        var match = new Match(MatchSetup.Teams(2, Map.PracticeEight, "1v1v1v1", BotLevel.Medium) with { Sea = SeaSpeed.HighWater });
        World world = match.World;
        bool came = false;
        while (!came && match.Winner < 0 && world.Tick < 20 * 1200)
        {
            match.Step();
            if (world.Tick % 100 != 0) continue;
            for (int i = 0; i < world.Count && !came; i++)
                came = world.Alive[i] && world.Kind[i] is Mover.Hover or Mover.Foot && world.TypeOf(i).Damage > 0 && Enumerable.Range(0, 4).Any(p => world.SideOf(p) != world.Team[i] && world.Map.Between(world.CellOf(i), world.Map.Home(world.StartOf(p), Mover.Land)) < 90_000L * 90_000);
        }
        Assert.True(came);
    }

    [Fact]
    public void Two_on_the_largest_map_come_to_an_end()
    {
        // About one in eleven is still open after an hour, so one seed alone says nothing.
        // When two have come to an end the third may stop.
        int[] winners = new int[3];
        int ended = 0;
        Parallel.For(0, winners.Length, n => { if ((winners[n] = Play("1v1", (ulong)(3 + n), 60, until: () => Volatile.Read(ref ended) >= 2).Winner) >= 0) Interlocked.Increment(ref ended); });
        Assert.True(winners.Count(w => w >= 0) >= 2, string.Join(" ", winners));
    }

    [Fact]
    public void With_unlimited_money_every_level_works_on_several_things_at_once()
    {
        int[] at = new int[4];
        Parallel.ForEach(Enum.GetValues<BotLevel>(), level =>
        {
            // Against an equal one: an easy enemy falls before the Admiral has got used to his money.
            var match = new Match(MatchSetup.Bases(2, level, level) with { Map = Map.PracticeBases, UnlimitedMoney = true });
            int most = 1, asked = level == BotLevel.Admiral ? 3 : 1;
            while (match.Winner < 0 && match.World.Tick < 12 * 1200 && most <= asked) { match.Step(); most = Math.Max(most, match.Players[0].AtOnce); }
            at[(int)level] = most;
        });
        Assert.True(at.All(n => n > 1) && at[3] > 3, string.Join(' ', at));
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
