namespace TidebreakWars.Rules;

/// <summary>
/// Which start places a small match gets on the maps for more players: MatchChoice.Near deals them in the game, and the match tool takes them too. The rules
/// alone put everybody as far apart as possible, and until December 31, 2026 the countries were counted like that. Numbers from 1 on, as in docs/maps.md.
/// </summary>
public static class UsualSeats
{
    /// <summary>For one against one with bases: neighbours that won about equally often against each other, and with which neither union wins much more often. Those of the first four maps are from January 1, 2027: docs/maps.md.</summary>
    public static readonly Dictionary<string, (int One, int Other)[]> Pairs = new()
    {
        ["Storm Coast"] = [(1, 2), (3, 4), (4, 5), (5, 6)],
        ["Salt Coast"] = [(1, 2), (5, 6), (6, 7)],
        ["Great Delta"] = [(3, 4), (4, 5)],
        ["Northern Fjords"] = [(1, 2), (7, 8)],
        ["Coral Isles"] = [(1, 2), (2, 3), (3, 4), (1, 8)],
        ["Amber Estuary"] = [(1, 2), (2, 3), (4, 5), (5, 6), (6, 7), (1, 8)],
        ["Ember Island"] = [(2, 3), (3, 4), (4, 5), (5, 6), (7, 8), (1, 8)],
        ["Sunken Harbour"] = [(1, 4), (2, 3)],
        ["Crane Harbour"] = [(1, 2), (3, 4), (1, 4), (2, 3)],
    };

    /// <summary>For two against two: the first of four places in a row. The first two are allies, and so are the last two.</summary>
    public static readonly Dictionary<string, int[]> Rows = new()
    {
        ["Storm Coast"] = [4, 6],
        ["Salt Coast"] = [3],
        ["Great Delta"] = [2, 3, 6, 7],
        ["Northern Fjords"] = [1, 4],
        ["Coral Isles"] = [1, 2, 7],
        ["Amber Estuary"] = [1, 7],
        ["Ember Island"] = [1, 2, 4, 6, 7, 8],
        ["Sunken Harbour"] = [1],
        ["Crane Harbour"] = [1, 2],
    };

    /// <summary>For a count: the pairs or rows of the map come in turn, and two matches of the same turn have the same places. Whoever changes the sides between them measures no start.</summary>
    public static MatchSetup InTurn(MatchSetup match, ulong turn)
    {
        int[] sides = [.. match.Players.Select(p => (int)p.Side)];
        int places = MapFile.PlacesOf(match.Map);
        int[]? row = places == 2 || match.Players.Any(p => p.Start != null) ? null
            : sides is [0, 1] && Pairs.TryGetValue(match.Map, out var pairs) && pairs[turn % (ulong)pairs.Length] is var pair ? [pair.One, pair.Other]
            : sides is [0, 0, 1, 1] && Rows.TryGetValue(match.Map, out int[]? rows) ? [.. Enumerable.Range(0, 4).Select(n => (rows[turn % (ulong)rows.Length] - 1 + n) % places + 1)] : null;
        return row == null ? match : match with { Players = [.. match.Players.Select((p, n) => p with { Start = row[n] - 1 })] };
    }
}
