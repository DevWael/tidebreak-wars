using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who starts where on a map with more start places than players. The rules would put them as far apart as possible: on a map for
// eight that is four minutes for a tank, and one against one takes 35 minutes. docs/maps.md, "Which start places a small match gets".
public static partial class MatchChoice
{
    /// <summary>For one against one: neighbours, about 76 to 136 seconds apart for a tank, that won about equally often against each other. Numbers from 1 on, as in docs/maps.md.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Neighbours = new()
    {
        ["Storm Coast"] = [(2, 3), (3, 4), (4, 5), (5, 6)], // no text
        ["Salt Coast"] = [(4, 5), (6, 7)], // no text
        ["Great Delta"] = [(3, 4), (5, 6), (7, 8)], // no text
        ["Northern Fjords"] = [(3, 4), (6, 7)], // no text
        ["Coral Isles"] = [(1, 2), (2, 3), (3, 4), (1, 8)], // no text
        ["Amber Estuary"] = [(1, 2), (2, 3), (4, 5), (5, 6), (6, 7), (1, 8)], // no text
        ["Ember Island"] = [(2, 3), (3, 4), (4, 5), (5, 6), (7, 8), (1, 8)], // no text
        ["Sunken Harbour"] = [(1, 4), (2, 3)], // no text
    };

    /// <summary>The pairs that one against one can get now.</summary>
    public static (int One, int Other)[] PairsOf(string map, bool bases) =>
        NewCoast.Coast.Knows(map) ? CoastStarts.Pairs(MapFile.PlacesOf(map)) : (bases ? Neighbours : Races).GetValueOrDefault(map) ?? [];

    /// <summary>The same for a race for vents. Other land decides there: the low vents in the sea, and not the bases. On Salt Coast no neighbours are even, so there is one start place between the two.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Races = new()
    {
        ["Storm Coast"] = [(4, 5)], // no text
        ["Salt Coast"] = [(2, 4), (2, 8), (5, 7)], // no text
        ["Great Delta"] = [(2, 3), (3, 4)], // no text
        ["Northern Fjords"] = [(1, 2), (5, 6)], // no text
        ["Coral Isles"] = [(4, 5)], // no text
        ["Amber Estuary"] = [(3, 4)], // no text
        ["Ember Island"] = [(1, 2), (6, 7), (7, 8)], // no text
        ["Sunken Harbour"] = [(1, 2), (3, 4)], // no text
    };

    /// <summary>For two against two: the first of four places in a row. The first two are allies, and so are the last two.</summary>
    public static readonly Dictionary<string, int[]> Rows = new()
    {
        ["Storm Coast"] = [2, 4], // no text
        ["Salt Coast"] = [3, 6, 8], // no text
        ["Great Delta"] = [2, 8], // no text
        ["Northern Fjords"] = [4], // no text
        ["Coral Isles"] = [1, 2, 7], // no text
        ["Amber Estuary"] = [1, 7], // no text
        ["Ember Island"] = [1, 2, 4, 6, 7, 8], // no text
        ["Sunken Harbour"] = [1], // no text
    };

    private static int[] RowsOf(string map) => NewCoast.Coast.Knows(map) ? CoastStarts.Rows(MapFile.PlacesOf(map)) : Rows.GetValueOrDefault(map) ?? [];

    /// <summary>Gives a small match on a large map start places near each other, chosen by the seed. Places that somebody chose stay his. Every other match stays as it is.</summary>
    internal static MatchSetup Near(MatchSetup match)
    {
        int count = match.Players.Length, places = MapFile.PlacesOf(match.Map);
        if (places == 2 || count is not (2 or 4) || match.Players.Count(p => p.Side == 0) != count / 2 || match.Players.Any(p => p.Side > 1)) return match;
        // Not the dice of the rules: they have their own.
        ulong dice = (match.Seed * 0x9E3779B97F4A7C15UL + 2612) * 0xD6E8FEB86659FD93UL;
        int Throw(int sides) { dice ^= dice >> 32; int thrown = (int)(dice % (ulong)sides); dice = dice * 0xD6E8FEB86659FD93UL + 1; return thrown; }
        int[] row;
        bool old = match.Day is > 0 and < NewLists && !NewCoast.Coast.Knows(match.Map);
        (int One, int Other)[] pairs = old ? OldPairsOf(match.Map, match.Mode == MatchMode.Bases, match.Landmarks) : PairsOf(match.Map, match.Mode == MatchMode.Bases);
        int[] rows = (old ? OldRows.GetValueOrDefault(match.Map) : null) ?? RowsOf(match.Map);
        int[] Four(int first) => [.. Enumerable.Range(0, 4).Select(n => (first - 1 + n) % places + 1)];
        if (match.Players.Any(p => p.Start != null))
            return Around(match, count == 2 ? [.. pairs.Select(p => new[] { p.One - 1, p.Other - 1 })] : [.. rows.Select(first => Four(first).Select(n => n - 1).ToArray())]);
        if (count == 2)
        {
            if (pairs.Length == 0) return match;
            (int one, int other) = pairs[Throw(pairs.Length)];
            row = [one, other];
        }
        else
        {
            if (rows.Length == 0) return match;
            row = Four(rows[Throw(rows.Length)]);
        }
        int half = count / 2;
        if (Throw(2) == 1) row = [.. row[half..], .. row[..half]]; // the sides change places
        var next = new int[] { 0, half };
        return match with { Players = [.. match.Players.Select(p => p with { Start = row[next[p.Side]++] - 1 })] };
    }
}
