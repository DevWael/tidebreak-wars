using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>Who sits where in the next match of an evening, when the host presses one key. docs/evening.md</summary>
public static class NextMatch
{
    /// <summary>Everybody begins where an enemy began: the places go round from one team to the next.</summary>
    /// <param name="starts">The start place in the last match of each player, by his number.</param>
    /// <param name="players">The number in the last match of who sits on each chair, or -1.</param>
    public static (int Team, int Start)[] OtherSides(Table table, MatchSetup last, IReadOnlyList<int> starts, IReadOnlyList<int> players)
    {
        // The place of player n goes to the one behind him in the row that takes one of each team in turn.
        int[] row = [.. Enumerable.Range(0, last.Players.Length).GroupBy(p => last.Players[p].Side).SelectMany(g => g.Select((p, at) => (p, at, g.Key))).OrderBy(p => p.at).ThenBy(p => p.Key).Select(p => p.p)];
        int sides = last.Players.Select(p => p.Side).Distinct().Count();
        int NextOf(int player)
        {
            int at = Array.IndexOf(row, player), group = at / sides * sides, size = Math.Min(sides, row.Length - group);
            // Whoever has nobody of another team beside him changes with the first one of the row.
            return size > 1 ? row[group + (at - group + 1) % size] : player;
        }
        return [.. table.Chairs.Select((c, n) => (c.Team, n < players.Count && players[n] is >= 0 and var player && player < starts.Count ? starts[NextOf(player)] : -1))];
    }

    /// <summary>Two teams, and never the ones of before: everybody plays with and against everybody else in the course of an evening.</summary>
    /// <param name="seats">The chairs of those who play, persons and computers.</param>
    public static int[] OtherTeams(IReadOnlyList<int> teams)
    {
        int count = teams.Count, half = count / 2;
        if (count < 3) return [.. teams];
        // All ways to choose the team of the first one, in a fixed order. The one behind that of now is next.
        List<int[]> ways = [];
        for (int mask = 0; mask < 1 << (count - 1); mask++)
        {
            int[] way = [.. Enumerable.Range(0, count).Select(n => n == 0 ? 0 : mask >> (n - 1) & 1)];
            if (way.Count(t => t == 0) is var size && (size == half || size == count - half)) ways.Add(way);
        }
        int[] now = [.. teams.Select(t => t == teams[0] ? 0 : 1)];
        int at = ways.FindIndex(w => w.SequenceEqual(now));
        // Ways beside each other in the list are nearly the same teams, so it goes on in steps.
        int step = ways.Count / 2 | 1;
        while (Apart(step, ways.Count) != 1) step += 2;
        return ways[(at + (at < 0 ? 1 : step)) % ways.Count];

        static int Apart(int a, int b) => b == 0 ? a : Apart(b, a % b);
    }
}
