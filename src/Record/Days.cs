namespace TidebreakWars.Record;

/// <summary>What the player made of the challenge of one day.</summary>
/// <param name="Won">At least once.</param>
/// <param name="Seconds">Of the fastest win without going back to a save, or null when there is none.</param>
/// <param name="Played">How often.</param>
public sealed record DayResult(bool Won, double? Seconds, int Played);

/// <summary>The daily challenge in the record: the best of each day, and how many days in a row were won.</summary>
public static class Days
{
    /// <summary>By the number of the day, as <see cref="PlayedMatch.Day"/> has it.</summary>
    public static Dictionary<int, DayResult> Of(IEnumerable<PlayedMatch> matches) => matches.Where(m => m.Day != null).GroupBy(m => m.Day!.Value)
        .ToDictionary(g => g.Key, g => new DayResult(g.Any(m => m.Won), g.Where(m => m.Won && m.WentBack == 0).Select(m => (double?)m.Seconds).Min(), g.Count()));

    /// <summary>
    /// The won days one after the other up to today. As long as today is not won, the row is that up to yesterday: it is not
    /// broken yet. A day counts whenever it was won, so what the calendar shows is what counts.
    /// </summary>
    public static int Row(IReadOnlyDictionary<int, DayResult> days, DateOnly today)
    {
        bool Won(DateOnly day) => days.TryGetValue(day.Year * 10000 + day.Month * 100 + day.Day, out DayResult? result) && result.Won;
        DateOnly last = Won(today) ? today : today.AddDays(-1);
        int row = 0;
        while (Won(last.AddDays(-row))) row++;
        return row;
    }
}
