using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Somebody slow, one order every eight seconds and no keyboard: he wins Easy always, and Medium sometimes. docs/fair-countries.md. How often is counted by "slow" of the match tool, with many more matches.</summary>
public class SlowHandTests
{
    private static readonly string[] Coasts = ["Storm Coast", "Great Delta", "Amber Estuary", "Sunken Harbour"];

    private static int[] Winners(BotLevel level, ulong from, int matches)
    {
        var won = new int[matches];
        Parallel.For(0, matches, n =>
        {
            Match match = SlowHand.Begin(from + (ulong)n, Coasts[n % Coasts.Length], level, out byte own);
            var hand = new SlowHand(match, own, (byte)(1 - own), from + (ulong)n);
            while (match.Winner < 0 && match.World.Tick < 40 * 60 * Tide.TicksPerSecond) { hand.Think(); match.Step(); match.World.Events.Clear(); }
            Assert.InRange(hand.Orders, 1, match.World.Tick / SlowHand.Every + 1);
            won[n] = match.Winner < 0 ? -1 : match.Winner == own ? 1 : 0;
        });
        return won;
    }

    [Fact]
    public void Somebody_slow_wins_Easy_always() => Assert.All(Winners(BotLevel.Easy, 2001, 4), w => Assert.Equal(1, w));

    [Fact]
    public void Somebody_slow_wins_Medium_sometimes_and_not_always()
    {
        int won = Winners(BotLevel.Medium, 7001, 12).Count(w => w == 1);
        Assert.InRange(won, 1, 9);
    }

    [Fact]
    public void Medium_is_calm_against_a_person_only()
    {
        Assert.True(Builder.IsCalm(MatchSetup.Bases(1, null, BotLevel.Medium), 1));
        Assert.False(Builder.IsCalm(MatchSetup.Bases(1, BotLevel.Medium, BotLevel.Medium), 1));
        Assert.False(Builder.IsCalm(MatchSetup.Bases(1, null, BotLevel.Hard), 1));
    }
}
