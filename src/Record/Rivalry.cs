using System.Text.Json.Serialization;
using TidebreakWars.Rules;

namespace TidebreakWars.Record;

/// <summary>What one computer of a finished match takes home about the player.</summary>
/// <param name="Place">Its place in <see cref="PlayedMatch.Players"/>.</param>
/// <param name="Brought">What it expected before this match, or null when it knew nothing.</param>
public sealed record RivalNote(int Place, Meeting Seen, Recall? Brought = null)
{
    internal bool MakesSense(PlayedMatch match) => (object?)Seen is not null && Seen.MakesSense && Place >= 0 && Place < match.Players.Length && Place != match.Me && (Brought == null || Enum.GetValues<Habit>().All(h => Brought.Of(h) is >= 0 and <= 100));

    /// <summary>It was sure of something, and the player did something else.</summary>
    [JsonIgnore] public bool Fooled => Seen.Teaches && Brought?.Main is { } expected && Seen.Shows(expected) < Recall.Least;
}

/// <summary>How it stands between the player and one rival. Open: they have not met, or nobody leads.</summary>
public enum Standing : byte { Unmet, Even, Ahead, Behind }

/// <summary>One match between the player and a rival.</summary>
public sealed record Encounter(PlayedMatch Match, bool Won, RivalNote? Note);

/// <summary>
/// Everything between the player and one commander, counted from the matches of the record. So there is no second file: what deletes the
/// record deletes this as well, and a broken line is only a match that nobody remembers.
/// </summary>
public sealed class Rivalry
{
    public string Country { get; }
    /// <summary>The newest first.</summary>
    public IReadOnlyList<Encounter> Met { get; }
    public int Won { get; }
    public int Lost { get; }
    /// <summary>The highest level at which the player has beaten this rival alone, or null.</summary>
    public BotLevel? Best { get; }

    private Rivalry(string country, Encounter[] met)
    {
        (Country, Met, Won, Lost) = (country, met, met.Count(m => m.Won), met.Count(m => !m.Won));
        string best = met.Where(m => m.Won && m.Match.Sides == "1v1").Select(m => m.Match.Level).MaxBy(PlayedMatch.Rank) ?? "";
        Best = Enum.TryParse(best, out BotLevel level) && Enum.IsDefined(level) ? level : null;
    }

    public Encounter? Last => Met.Count > 0 ? Met[0] : null;
    public Standing Standing => Met.Count == 0 ? Standing.Unmet : Won == Lost ? Standing.Even : Won > Lost ? Standing.Ahead : Standing.Behind;
    /// <summary>It lost the last match and has not met the player since.</summary>
    public bool WantsRevenge => Last is { Won: true };
    /// <summary>The player lost the last one: now it is on him.</summary>
    public bool OwesRevenge => Last is { Won: false };

    /// <summary>What this rival brings to the next match against the player.</summary>
    /// <param name="about">The place of the player in that match.</param>
    public Recall? Remembers(int about) => Recall.From(about, [.. Met.Where(m => m.Note != null).Select(m => (m.Note!.Seen, !m.Won))]);

    /// <summary>All ten, in the order of the countries.</summary>
    public static IReadOnlyList<Rivalry> All(IReadOnlyList<PlayedMatch> matches) => [.. Rules.Country.All.Select(c => Of(matches, c.Id))];

    /// <param name="matches">In the order in which they were played.</param>
    public static Rivalry Of(IReadOnlyList<PlayedMatch> matches, string country)
    {
        var met = new List<Encounter>();
        for (int n = matches.Count - 1; n >= 0; n--)
        {
            PlayedMatch match = matches[n];
            if (!Counts(match) || !match.Enemies.Any(p => p.Country == country && p.Computer != null)) continue;
            met.Add(new(match, match.Won, match.Rivals?.Where(r => match.Players[r.Place].Country == country).MaxBy(r => (long)r.Seen.Met + r.Seen.Walls)));
        }
        return new(country, [.. met]);
    }

    /// <summary>
    /// Whether a match is one between the player and his rivals: with bases, against computers alone, on two sides, and none of those with rules of their own.
    /// With more sides nobody can say who has beaten whom.
    /// </summary>
    public static bool Counts(PlayedMatch match) => (match.Won || match.Lost) && match.Kind is nameof(MatchMode.Bases) or PlayedMatch.Harbour && match is { War: false, Day: null } && match.Players.Count(p => p.Computer == null) == 1 && match.Players.Select(p => p.Team).Distinct().Count() == 2;

    /// <summary>The same match, in which every rival knows what he knows. A match without a memory stays as it is.</summary>
    public static MatchSetup Bring(MatchSetup setup, IReadOnlyList<PlayedMatch> matches)
    {
        if (!Recall.IsFor(setup)) return setup;
        int me = Array.FindIndex(setup.Players, p => p.Computer == null);
        return setup with { Players = [.. setup.Players.Select(p => p with { Memory = p.Side != setup.Players[me].Side && p is { Computer: not null, Country: { } country } ? Of(matches, country).Remembers(me) : null })] };
    }
}
