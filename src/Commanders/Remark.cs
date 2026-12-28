using TidebreakWars.Rules;

namespace TidebreakWars.Commanders;

/// <summary>
/// One short line with which a rival shows that they remember: before a match, and at its end. Only written, never spoken. The words are in
/// data/commanders/remarks.csv: country, when, about what, text. A rival who has nothing to say says nothing.
/// </summary>
public static class Remark
{
    /// <summary>By country, before or after, and what it is about.</summary>
    private static readonly Dictionary<(string Country, string When, string About), string> _lines = Commander.Read("remarks.csv").ToDictionary(r => (r[0], r[1], r[2]), r => r[3]);

    public static readonly string[] Before = ["air", "sea", "rush", "walls", "fooled", "won", "lost"], After = ["air", "sea", "rush", "walls", "fooled", "held", "beaten"];
    public static IEnumerable<string> All => _lines.Values;

    public static string? Of(string? country, string when, string about) => country == null ? null : _lines.GetValueOrDefault((country, when, about));

    private static string NameOf(Habit habit) => habit.ToString().ToLowerInvariant();

    /// <summary>Before a match, or null when they have not met.</summary>
    /// <param name="brings">What the rival expects now.</param>
    /// <param name="fooled">The last time it expected something and the player did something else.</param>
    /// <param name="won">Whether the rival won the last match, or null when there was none.</param>
    public static string? Greets(string? country, Recall? brings, bool fooled, bool? won) =>
        won == null ? null : Of(country, "before", fooled ? "fooled" : brings?.Main is { } habit ? NameOf(habit) : won == true ? "won" : "lost");

    /// <summary>At the end of a match, or null when there is nothing to say.</summary>
    /// <param name="brought">What the rival expected before it.</param>
    /// <param name="won">Whether the rival won.</param>
    public static string? Parts(string? country, Recall? brought, Meeting seen, bool won)
    {
        if (!seen.Teaches) return null;
        if (brought?.Main is { } expected) return Of(country, "after", seen.Shows(expected) < Recall.Least ? "fooled" : won ? "held" : "beaten");
        if (won) return null; // he has nothing to learn, and his last word says the rest
        Habit habit = Enum.GetValues<Habit>().MaxBy(seen.Shows);
        return seen.Shows(habit) >= 50 ? Of(country, "after", NameOf(habit)) : null;
    }
}
