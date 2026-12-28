namespace TidebreakWars.Record;

/// <summary>What some matches come to together.</summary>
public sealed class Sum
{
    public int Matches, Won, Lost;
    public double Seconds;
    public long LostToSea, LostInBattle, TheirsToSea, TheirsInBattle;
    /// <summary>The win that took the least time without going back to a save, and the match that took the most. Of two equal ones the earlier.</summary>
    public PlayedMatch? Fastest, Longest;
    /// <summary>The last match in the order of the file.</summary>
    public PlayedMatch? Last;
    /// <summary>Of the matches that were won or lost, how many of a hundred were won. All or nothing is only said when it is true.</summary>
    public int Percent => Won == 0 ? 0 : Lost == 0 ? 100 : Math.Clamp((int)Math.Round(100.0 * Won / (Won + Lost), MidpointRounding.AwayFromZero), 1, 99);

    internal void Add(PlayedMatch match)
    {
        Matches++;
        if (match.Won) Won++;
        if (match.Lost) Lost++;
        Seconds += match.Seconds;
        LostToSea += match.OwnTeam.LostToSea;
        LostInBattle += match.OwnTeam.LostInBattle;
        TheirsToSea += match.TheirsToSea;
        TheirsInBattle += match.TheirsInBattle;
        if (match.Won && match.WentBack == 0 && !match.War && (Fastest == null || match.Seconds < Fastest.Seconds)) Fastest = match;
        if (Longest == null || match.Seconds > Longest.Seconds) Longest = match;
        Last = match;
    }
}

/// <summary>Everything the record page says, counted from the matches.</summary>
public sealed class Tally
{
    public Sum All { get; } = new();
    /// <summary>By the country of the player ("" for none), the level of the best enemy, the title of the map (one for all new coasts) and the kind of match.</summary>
    public IReadOnlyDictionary<string, Sum> Countries => _countries;
    public IReadOnlyDictionary<string, Sum> Levels => _levels;
    public IReadOnlyDictionary<string, Sum> Maps => _maps;
    public IReadOnlyDictionary<string, Sum> Kinds => _kinds;
    /// <summary>Wins one after the other: up to now, and the most ever.</summary>
    public int Row { get; private set; }
    public int LongestRow { get; private set; }
    /// <summary>The country that was played most, and of several the one that was played last. Null without any.</summary>
    public string? Favourite { get; private set; }

    private readonly Dictionary<string, Sum> _countries = [], _levels = [], _maps = [], _kinds = [];

    public Tally(IEnumerable<PlayedMatch> matches)
    {
        foreach (PlayedMatch match in matches)
        {
            All.Add(match);
            foreach ((Dictionary<string, Sum> group, string key) in (ReadOnlySpan<(Dictionary<string, Sum>, string)>)[(_countries, match.Own.Country ?? ""), (_levels, match.Level), (_maps, match.CountedMap), (_kinds, match.Kind)])
            {
                if (!group.TryGetValue(key, out Sum? sum)) group[key] = sum = new Sum();
                sum.Add(match);
            }
            if (match.Won) LongestRow = Math.Max(LongestRow, ++Row);
            if (match.Lost) Row = 0;
            // The one that catches up was played later than the other.
            if (match.Own.Country is { Length: > 0 } country && (Favourite == null || _countries[country].Matches >= _countries[Favourite].Matches)) Favourite = country;
        }
    }
}

public enum BestKind { FirstWin, FirstOnLevel, Faster, Row, Waves }

/// <summary>Something that a match did better than all before it.</summary>
/// <param name="Before">For a faster win: the one that was the fastest until now.</param>
/// <param name="Count">For a row of wins: how many. For survival: how many waves.</param>
public sealed record Best(BestKind Kind, PlayedMatch? Before = null, int Count = 0)
{
    /// <summary>A row of wins is worth words from this length on.</summary>
    public const int ShortestRow = 3;

    /// <summary>The most waves that were survived on a map at a level: alone or with a friend, and with or without unlimited money. Who went back to a save sets no best. 0: nobody has played that yet.</summary>
    public static int WavesOf(IEnumerable<PlayedMatch> matches, string map, string level, bool friend, bool unlimited) =>
        matches.Where(m => m.Waves != null && m.WentBack == 0 && m.CountedMap == PlayedMatch.MapKey(map) && m.Level == level && m.Players.Length > 2 == friend && m.UnlimitedMoney == unlimited).Select(m => m.Waves!.Value).DefaultIfEmpty(0).Max();

    /// <summary>What is new about a match, the most important first. Only a win brings something, or more waves than ever.</summary>
    public static Best[] Of(IReadOnlyCollection<PlayedMatch> before, PlayedMatch match)
    {
        var found = new List<Best>();
        if (match is { Waves: > 0, WentBack: 0 } && WavesOf(before, match.Map, match.Level, match.Players.Length > 2, match.UnlimitedMoney) < match.Waves) found.Add(new Best(BestKind.Waves, Count: match.Waves.Value));
        if (!match.Won) return [.. found];
        if (!before.Any(m => m.Won)) found.Add(new Best(BestKind.FirstWin));
        else if (match.Level != "" && !before.Any(m => m.Won && m.Level == match.Level)) found.Add(new Best(BestKind.FirstOnLevel));
        // The page shows whole seconds, so only a whole second is a better time.
        PlayedMatch? fastest = match.Waves != null || match.War ? null : before.Where(m => m.Won && m.WentBack == 0 && !m.War && m.Course == match.Course).MinBy(m => m.Seconds);
        if (fastest != null && match.WentBack == 0 && Math.Floor(match.Seconds) < Math.Floor(fastest.Seconds)) found.Add(new Best(BestKind.Faster, fastest));
        Tally old = new(before);
        if (old.Row + 1 >= ShortestRow && old.Row + 1 > old.LongestRow) found.Add(new Best(BestKind.Row, Count: old.Row + 1));
        return [.. found];
    }
}
