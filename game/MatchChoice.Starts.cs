using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who starts where on a map with more start places than players. The rules would put them as far apart as possible: on a map for
// eight that is four minutes for a tank, and one against one takes 35 minutes. docs/maps.md, "Which start places a small match gets".
public static partial class MatchChoice
{
    /// <summary>For one against one: neighbours, 83 to 136 seconds apart for a tank, that won about equally often against each other. Numbers from 1 on, as in docs/maps.md.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Neighbours = new()
    {
        ["Storm Coast"] = [(1, 2), (1, 3)],
        ["Salt Coast"] = [(3, 4), (6, 7), (7, 8)],
        ["Great Delta"] = [(1, 2), (4, 5), (5, 6), (6, 7)],
        ["Northern Fjords"] = [(6, 7), (1, 8)],
    };

    /// <summary>The same for a race for vents. Other land decides there: the low vents in the sea, and not the bases.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Races = new()
    {
        ["Storm Coast"] = [(1, 2), (1, 3), (2, 3)],
        ["Salt Coast"] = [(1, 2), (4, 5)],
        ["Great Delta"] = [(2, 3), (4, 5)],
        ["Northern Fjords"] = [(1, 2), (5, 6)],
    };

    /// <summary>For two against two: the first of four places in a row. The first two are allies, and so are the last two.</summary>
    public static readonly Dictionary<string, int[]> Rows = new()
    {
        ["Storm Coast"] = [1],
        ["Salt Coast"] = [7, 8],
        ["Great Delta"] = [5],
        ["Northern Fjords"] = [2, 7],
    };

    /// <summary>Gives a small match on a large map start places near each other, chosen by the seed. Every other match stays as it is.</summary>
    private static MatchSetup Near(MatchSetup match)
    {
        int count = match.Players.Length, places = Plan.Starts.Length;
        if (places == 2 || count is not (2 or 4) || match.Players.Count(p => p.Side == 0) != count / 2 || match.Players.Any(p => p.Side > 1)) return match;
        // Not the dice of the rules: they have their own.
        ulong dice = (match.Seed * 0x9E3779B97F4A7C15UL + 2612) * 0xD6E8FEB86659FD93UL;
        int Throw(int sides) { dice ^= dice >> 32; int thrown = (int)(dice % (ulong)sides); dice = dice * 0xD6E8FEB86659FD93UL + 1; return thrown; }
        int[] row;
        if (count == 2)
        {
            if (!(match.Mode == MatchMode.Bases ? Neighbours : Races).TryGetValue(match.Map, out (int One, int Other)[]? pairs) || pairs.Length == 0) return match;
            (int one, int other) = pairs[Throw(pairs.Length)];
            row = [one, other];
        }
        else
        {
            if (!Rows.TryGetValue(match.Map, out int[]? firsts) || firsts.Length == 0) return match;
            int first = firsts[Throw(firsts.Length)];
            row = [.. Enumerable.Range(0, 4).Select(n => (first - 1 + n) % places + 1)];
        }
        int half = count / 2;
        if (Throw(2) == 1) row = [.. row[half..], .. row[..half]]; // the sides change places
        var next = new int[] { 0, half };
        return match with { Players = [.. match.Players.Select(p => p with { Start = row[next[p.Side]++] - 1 })] };
    }
}
