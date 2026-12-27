using TidebreakWars.Record;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The daily challenge in the record. How a day is made belongs to the game: its self-test looks at a year of days.</summary>
public class DaysTests
{
    private static PlayedMatch On(int day, int n, bool won = true, double seconds = 600, int back = 0) => Played.One(n, won ? PlayedMatch.Win : PlayedMatch.Loss, seconds) with { Day = day, WentBack = back };

    [Fact]
    public void A_day_keeps_its_best()
    {
        Dictionary<int, DayResult> days = Days.Of([On(20261230, 1, false, 100), On(20261230, 2, seconds: 900), On(20261230, 3, seconds: 700), On(20261230, 4, seconds: 300, back: 1), On(20261231, 5, false), On(20270101, 6, back: 2), Played.One(7)]);
        Assert.Equal(3, days.Count);
        Assert.Equal(new DayResult(true, 700, 4), days[20261230]);
        Assert.Equal(new DayResult(false, null, 1), days[20261231]);
        Assert.Equal(new DayResult(true, null, 1), days[20270101]); // won, but only with a save: no best time
    }

    [Fact]
    public void A_row_goes_over_the_new_year_and_waits_for_today()
    {
        PlayedMatch[] won = [On(20261229, 1), On(20261230, 2), On(20261231, 3), On(20270101, 4)];
        Assert.Equal(4, Days.Row(Days.Of(won), new DateOnly(2027, 1, 1)));
        Assert.Equal(4, Days.Row(Days.Of(won), new DateOnly(2027, 1, 2)));
        Assert.Equal(4, Days.Row(Days.Of([.. won, On(20270102, 5, false)]), new DateOnly(2027, 1, 2)));
        Assert.Equal(0, Days.Row(Days.Of(won), new DateOnly(2027, 1, 3)));
        Assert.Equal(1, Days.Row(Days.Of([won[0], won[1] with { Result = PlayedMatch.Loss }, won[2]]), new DateOnly(2026, 12, 31)));
        Assert.Equal(0, Days.Row(Days.Of([]), DateOnly.MinValue.AddDays(1)));
    }

    [Fact]
    public void The_day_goes_from_the_set_up_through_a_save_into_the_record()
    {
        var match = new Match(MatchSetup.Duel(1, red: BotLevel.Easy) with { Day = 20261227, PointsToWin = 1 });
        match = Saves.MatchState.Load(Saves.MatchState.Begin(match).Save()).Match;
        while (match.Winner < 0) match.Step();
        PlayedMatch played = PlayedMatch.Of(match, 0, [], DateTime.UtcNow, "test", 0);
        Assert.Equal(20261227, played.Day);
        Assert.Equal(played.Day, PlayedMatch.Read(played.Line())!.Day);
        Assert.DoesNotContain("\"day\"", Played.One(1).Line());
        Assert.NotEqual(played.Course, (played with { Day = null }).Course); // its special rules make its times its own
    }

    [Fact]
    public void The_day_changes_nothing_in_a_match()
    {
        Match one = new(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Hard)), other = new(one.Setup with { Day = 20261227 });
        for (int n = 0; n < 3000; n++) { one.Step(); other.Step(); }
        Assert.Equal(one.Fingerprint(), other.Fingerprint());
    }
}
