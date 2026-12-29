namespace TidebreakWars.Commanders;

/// <summary>
/// Which of its lines a crew says. A player hears them hundreds of times, so the short ones do the work and a long one stays a
/// treat: at most every fourth time. Never the same line twice in a row, which goes first when there are too few short ones.
/// </summary>
public sealed class Answers(Func<int, int> chance)
{
    /// <summary>A recording over this many seconds is a long one.</summary>
    public const double Long = 1.6;
    /// <summary>So many short ones come before the next long one.</summary>
    public const int Between = 3;

    private readonly Dictionary<string, (int Last, int Short)> _said = [];

    /// <summary>The number of the next line for these lines of this length. <paramref name="name"/> says whose they are.</summary>
    public int Next(string name, IReadOnlyList<double> seconds)
    {
        (int last, int since) = _said.TryGetValue(name, out var before) ? before : (-1, 0);
        int[] others = [.. Enumerable.Range(0, seconds.Count).Where(n => n != last || seconds.Count == 1)];
        int[] quick = [.. others.Where(n => seconds[n] <= Long)];
        int[] from = since < Between && quick.Length > 0 ? quick : others;
        int pick = from[chance(from.Length)];
        _said[name] = (pick, seconds[pick] <= Long ? since + 1 : 0);
        return pick;
    }
}
