using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who starts where on a map with more start places than players. The rules would put them as far apart as possible: on a map for
// eight that is four minutes for a tank, and one against one takes 35 minutes. docs/maps.md, "Which start places a small match gets".
public static partial class MatchChoice
{
    /// <summary>For one against one: neighbours, 83 to 136 seconds apart for a tank, that won about equally often against each other. Numbers from 1 on, as in docs/maps.md.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Neighbours = new()
    {
        ["Storm Coast"] = [(1, 3), (1, 5)], // no text
        ["Salt Coast"] = [(3, 4), (6, 7), (7, 8)], // no text
        ["Great Delta"] = [(1, 2), (4, 5), (5, 6), (6, 7)], // no text
        ["Northern Fjords"] = [(6, 7), (1, 8)], // no text
    };

    /// <summary>Neighbours that are even without places to capture and not with them: on Storm Coast the fortress lies better for one of the two.</summary>
    private static readonly Dictionary<string, (int One, int Other)[]> UnevenWithPlaces = new() { ["Storm Coast"] = [(1, 3)], ["Great Delta"] = [(1, 2)] }; // no text

    /// <summary>The pairs that one against one can get now.</summary>
    public static (int One, int Other)[] PairsOf(string map, bool bases, bool places) =>
        !(bases ? Neighbours : Races).TryGetValue(map, out (int One, int Other)[]? pairs) ? [] : bases && places && UnevenWithPlaces.TryGetValue(map, out (int One, int Other)[]? uneven) ? [.. pairs.Except(uneven)] : pairs;

    /// <summary>The same for a race for vents. Other land decides there: the low vents in the sea, and not the bases.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Races = new()
    {
        ["Storm Coast"] = [(1, 3), (1, 5), (3, 5)], // no text
        ["Salt Coast"] = [(1, 2), (4, 5)], // no text
        ["Great Delta"] = [(2, 3), (4, 5)], // no text
        ["Northern Fjords"] = [(1, 2), (5, 6)], // no text
    };

    /// <summary>For two against two: the first of four places in a row. The first two are allies, and so are the last two. A map with an inner ring uses that.</summary>
    public static readonly Dictionary<string, int[]> Rows = new()
    {
        ["Salt Coast"] = [7, 8], // no text
        ["Great Delta"] = [5], // no text
        ["Northern Fjords"] = [2, 7], // no text
    };

    /// <summary>
    /// On a map with an inner ring of start places up to four players get those: they lie around the great fortress, and the ones further out
    /// would be far from everything. The order is the one around the map, so the rules can deal them out as on a map that has only these.
    /// </summary>
    public static readonly Dictionary<string, int[]> InnerRing = new() { ["Storm Coast"] = [1, 3, 5, 7] }; // no text

    /// <summary>The start places of an inner ring for a match that is small enough for it, and in which nobody has chosen one.</summary>
    private static MatchSetup InTheMiddle(MatchSetup match)
    {
        if (match.Survival || !InnerRing.TryGetValue(match.Map, out int[]? ring) || match.Players.Length > ring.Length || match.Players.Any(p => p.Start != null)) return match;
        int[] seats = Seating.Deal(match, Plan with { Starts = [.. ring.Select(n => Plan.Starts[n - 1])] })!;
        return match with { Players = [.. match.Players.Select((p, n) => p with { Start = ring[seats[n]] - 1 })] };
    }

    /// <summary>Gives a small match on a large map start places near each other, chosen by the seed. Places that somebody chose stay his. Every other match stays as it is.</summary>
    private static MatchSetup Near(MatchSetup match)
    {
        int count = match.Players.Length, places = Plan.Starts.Length;
        if (places == 2 || count is not (2 or 4) || match.Players.Count(p => p.Side == 0) != count / 2 || match.Players.Any(p => p.Side > 1)) return InTheMiddle(match);
        // Not the dice of the rules: they have their own.
        ulong dice = (match.Seed * 0x9E3779B97F4A7C15UL + 2612) * 0xD6E8FEB86659FD93UL;
        int Throw(int sides) { dice ^= dice >> 32; int thrown = (int)(dice % (ulong)sides); dice = dice * 0xD6E8FEB86659FD93UL + 1; return thrown; }
        int[] row;
        (int One, int Other)[] pairs = PairsOf(match.Map, match.Mode == MatchMode.Bases, match.Landmarks);
        // The first two are allies, and so are the last two.
        int[][] fours = InnerRing.TryGetValue(match.Map, out int[]? ring) ? [ring] : [.. (Rows.GetValueOrDefault(match.Map) ?? []).Select(first => Enumerable.Range(0, 4).Select(n => (first - 1 + n) % places + 1).ToArray())];
        if (match.Players.Any(p => p.Start != null))
            return Around(match, count == 2 ? [.. pairs.Select(p => new[] { p.One - 1, p.Other - 1 })] : [.. fours.Select(four => four.Select(n => n - 1).ToArray())]);
        if (count == 2)
        {
            if (pairs.Length == 0) return match;
            (int one, int other) = pairs[Throw(pairs.Length)];
            row = [one, other];
        }
        else
        {
            if (fours.Length == 0) return match;
            row = fours[Throw(fours.Length)];
        }
        int half = count / 2;
        if (Throw(2) == 1) row = [.. row[half..], .. row[..half]]; // the sides change places
        var next = new int[] { 0, half };
        return match with { Players = [.. match.Players.Select(p => p with { Start = row[next[p.Side]++] - 1 })] };
    }
}
