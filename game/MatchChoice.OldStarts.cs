using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The start places that small matches got until the four maps were made fairer (December 28, 2026). The daily challenge keeps them
// until the end of January 2027: a day that somebody played has to stay as it was. docs/daily.md, "How a day is made".
public static partial class MatchChoice
{
    /// <summary>From this day on the daily challenge takes the new lists.</summary>
    private const int NewLists = 20270201;

    private static readonly Dictionary<string, (int One, int Other)[]> OldNeighbours = new()
    {
        ["Storm Coast"] = [(1, 8), (5, 6)], // no text
        ["Salt Coast"] = [(3, 4), (6, 7), (7, 8)], // no text
        ["Great Delta"] = [(1, 2), (4, 5), (5, 6), (6, 7)], // no text
        ["Northern Fjords"] = [(6, 7), (1, 8)], // no text
    };

    /// <summary>These were even without places to capture and not with them.</summary>
    private static readonly Dictionary<string, (int One, int Other)[]> OldUnevenWithPlaces = new() { ["Storm Coast"] = [(1, 8)], ["Great Delta"] = [(1, 2)] }; // no text

    private static readonly Dictionary<string, (int One, int Other)[]> OldRaces = new()
    {
        ["Storm Coast"] = [(5, 6)], // no text
        ["Salt Coast"] = [(1, 2), (4, 5)], // no text
        ["Great Delta"] = [(2, 3), (4, 5)], // no text
        ["Northern Fjords"] = [(1, 2), (5, 6)], // no text
    };

    private static readonly Dictionary<string, int[]> OldRows = new()
    {
        ["Storm Coast"] = [2, 4], // no text
        ["Salt Coast"] = [7, 8], // no text
        ["Great Delta"] = [5], // no text
        ["Northern Fjords"] = [2, 7], // no text
    };

    /// <summary>A map that is not in the old lists did not change.</summary>
    private static (int One, int Other)[] OldPairsOf(string map, bool bases, bool places)
    {
        if (!(bases ? OldNeighbours : OldRaces).TryGetValue(map, out (int One, int Other)[]? pairs)) return PairsOf(map, bases);
        return bases && places && OldUnevenWithPlaces.TryGetValue(map, out (int One, int Other)[]? uneven) ? [.. pairs.Except(uneven)] : pairs;
    }
}
