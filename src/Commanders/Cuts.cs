using System.Globalization;

namespace TidebreakWars.Commanders;

/// <summary>
/// Old lines of the narrator that end after their first words, in the pause behind them: data/commanders/cuts.csv. The files
/// themselves are whole. A file that has another length than the table says is a new recording and plays to its end, so
/// this class and its table can go when all lines are recorded again.
/// </summary>
public static class Cuts
{
    private static readonly Dictionary<string, (double End, double Of)> _cuts = Commander.Read("cuts.csv").ToDictionary(r => r[0], r => (Number(r[1]), Number(r[2])));
    public static IEnumerable<string> Files => _cuts.Keys;

    /// <summary>After how many seconds a line ends.</summary>
    /// <param name="length">How long its file is.</param>
    public static double EndOf(string file, double length) => _cuts.TryGetValue(file, out var cut) && Math.Abs(cut.Of - length) < 0.03 ? cut.End : length;

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
