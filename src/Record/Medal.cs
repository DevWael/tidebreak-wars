using TidebreakWars.Rules;

namespace TidebreakWars.Record;

/// <summary>How hard a medal is, from easy to very hard.</summary>
public enum MedalRank { Bronze, Silver, Gold, Pearl }

/// <summary>How far somebody is with a medal.</summary>
/// <param name="Won">The match that brought it, or null.</param>
/// <param name="Progress">From 0 to the goal of the medal.</param>
/// <param name="Closest">In words, how near the best win came, for a medal that has nothing to count. Empty when there is nothing to say.</param>
public sealed record MedalState(Medal Medal, PlayedMatch? Won, int Progress, FormattableString? Near = null)
{
    /// <summary><see cref="Near"/> in English.</summary>
    public string Closest => Near?.ToString() ?? "";
}

/// <summary>
/// A medal and its condition. Nothing about medals is saved: they are counted from the matches again, so a new medal can be
/// won by old matches, as far as these know what it asks for.
/// </summary>
public sealed class Medal
{
    /// <summary>Its name for the code and for its picture. It never changes.</summary>
    public string Id { get; }
    public string Name { get; }
    public MedalRank Rank { get; }
    /// <summary>What to do for it, in one sentence for the player.</summary>
    public string About { get; }
    /// <summary>It has to do with the tide, so it cannot be won with a sea that stands still.</summary>
    public bool Tide { get; }
    /// <summary>It asks for something that matches from before the medals do not know.</summary>
    public bool NeedsWitness { get; private init; }
    /// <summary>How much of it there is to do. 1 when it is done or not done.</summary>
    public int Goal { get; }
    /// <summary>What <see cref="Goal"/> counts: "wrecks in one match". Empty when it is 1.</summary>
    public string Counts { get; }
    /// <summary>All of it has to happen in one match, so the progress is that of the best one.</summary>
    public bool InOneMatch { get; private init; }

    // A new counter for each time all matches are counted: it gets every match and says how far the medal is after it.
    private readonly Func<Func<PlayedMatch, int>> _counter;
    // How near a win came: the smaller the better, and the words for it.
    private Func<PlayedMatch, (double Missing, FormattableString Words)?>? _near;

    private Medal(string id, string name, MedalRank rank, string about, bool tide, int goal, string counts, Func<Func<PlayedMatch, int>> counter) =>
        (Id, Name, Rank, About, Tide, Goal, Counts, _counter) = (id, name, rank, about, tide, goal, counts, counter);

    // ---- The kinds of conditions ----

    /// <summary>Done or not done, in one match.</summary>
    private static Medal Once(string id, string name, MedalRank rank, string about, Func<PlayedMatch, bool> done, bool tide = false, bool witness = false, Func<PlayedMatch, (double, FormattableString)?>? near = null) =>
        new(id, name, rank, about, tide, 1, "", () => match => done(match) ? 1 : 0) { NeedsWitness = witness, _near = near };

    /// <summary>So and so much of something in one match that counts. The best match says how far it is.</summary>
    private static Medal Most(string id, string name, MedalRank rank, string about, int goal, string counts, Func<PlayedMatch, bool> valid, Func<PlayedMatch, int> count, bool tide = false, bool witness = true) =>
        new(id, name, rank, about, tide, goal, counts, () => match => valid(match) ? count(match) : 0) { NeedsWitness = witness, InOneMatch = true };

    /// <summary>So and so many different ones, over several matches.</summary>
    private static Medal Each(string id, string name, MedalRank rank, string about, int goal, string counts, Func<PlayedMatch, string?> which, bool tide = false) =>
        new(id, name, rank, about, tide, goal, counts, () =>
        {
            var seen = new HashSet<string>();
            return match => { if (which(match) is { Length: > 0 } one) seen.Add(one); return seen.Count; };
        });

    /// <summary>So and so many in a row. What is neither true nor false does not count.</summary>
    private static Medal Row(string id, string name, MedalRank rank, string about, int goal, string counts, Func<PlayedMatch, bool?> good) =>
        new(id, name, rank, about, false, goal, counts, () =>
        {
            int row = 0;
            return match => { if (good(match) is { } fine) row = fine ? row + 1 : 0; return row; };
        });

    // ---- What the conditions ask ----

    private static bool Bases(PlayedMatch match) => match.Kind == nameof(MatchMode.Bases);
    private static bool Vents(PlayedMatch match) => match.Kind == nameof(MatchMode.Vents);
    private static bool Moves(PlayedMatch match) => match.Clock != null;
    /// <summary>The level of the best enemy, and the own side has no more players than all enemies together.</summary>
    private static bool Against(PlayedMatch match, BotLevel level) => PlayedMatch.Rank(match.Level) >= (int)level && match.Enemies.Count() * 2 >= match.Players.Length;
    private static bool Beat(PlayedMatch match, BotLevel level) => match.Won && Against(match, level);
    /// <summary>The sea had its chance to take somebody.</summary>
    private static bool Dry(PlayedMatch match, BotLevel level, int floods) => Beat(match, level) && match.Floods >= floods && match.OwnTeam.LostToSea == 0;
    private static (double, FormattableString)? LostToSea(PlayedMatch match, BotLevel level, int floods) =>
        Beat(match, level) && match.Floods >= floods && match.OwnTeam.LostToSea is var lost ? (lost, One(lost, $"{lost:N0} unit lost to the sea", $"{lost:N0} units lost to the sea")) : null;
    private static FormattableString One(int count, FormattableString one, FormattableString many) => count == 1 ? one : many;
    private static string Clock(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    private const int Swift = 12 * 60; // the same on every sea

    /// <summary>All medals, in the order of the page. New ones go to the end of their rank.</summary>
    public static readonly IReadOnlyList<Medal> All =
    [
        // Bronze: at any level.
        Once("landfall", "Landfall", MedalRank.Bronze, "Win a match.", m => m.Won),
        Each("both-tides", "Both Tides", MedalRank.Bronze, "Win once in low water and once in high water.", 2, "tides", m => m.Won && m.LastPhase is TidePhase.Ebb or TidePhase.Flood ? m.LastPhase.ToString() : null, tide: true),
        Each("two-flags", "Two Flags", MedalRank.Bronze, "Win with a NATO country, and with one of the Soviet Union.", 2, "sides", m => m.Won ? Country.Find(m.Own.Country)?.Union.ToString() : null),
        Once("turn-of-the-tide", "Turn of the Tide", MedalRank.Bronze, "Take a vent in low water and one in high water. Win.", m => m.Won && Moves(m) && m.Deeds is { EbbVents: > 0, FloodVents: > 0 }, tide: true, witness: true),
        Most("beachcomber", "Beachcomber", MedalRank.Bronze, "Collect 10 wrecks in one match with bases, won or lost.", 10, "wrecks", Bases, m => m.Deeds?.Wrecks ?? 0),
        Once("new-owner", "New Owner", MedalRank.Bronze, "Take an enemy building with engineers, in a match won or lost.", m => m.Deeds is { Captured: > 0 }, witness: true),

        // Silver: against Medium or better.
        Once("dry-boots", "Dry Boots", MedalRank.Silver, "Win and lose nothing to the sea. Medium or better.", m => Dry(m, BotLevel.Medium, 1), tide: true, near: m => LostToSea(m, BotLevel.Medium, 1)),
        Once("sea-as-ally", "The Sea as Ally", MedalRank.Silver, "The sea takes only enemy units. Win on Medium or better.", m => Beat(m, BotLevel.Medium) && Moves(m) && m.OwnTeam.LostToSea == 0 && m.TheirsToSea > 0, tide: true),
        Most("sand-and-sea", "Sand and Sea", MedalRank.Silver, "Destroy 15 units in low water and 15 in high water. Win on Medium or better.", 30, "units", m => Beat(m, BotLevel.Medium) && Moves(m), m => Math.Min(15, m.Deeds?.EbbKills ?? 0) + Math.Min(15, m.Deeds?.FloodKills ?? 0), tide: true),
        Most("above-the-waves", "Above the Waves", MedalRank.Silver, "Win with 5 buildings working in high water. Medium or better.", 5, "buildings", m => Beat(m, BotLevel.Medium) && Moves(m) && Bases(m), m => m.Deeds?.AtSea ?? 0, tide: true),
        Most("old-hands", "Old Hands", MedalRank.Silver, "Bring one unit to the highest rank on Medium or better, won or lost.", World.Ranks, "ranks", m => Against(m, BotLevel.Medium), m => m.Deeds?.TopRank ?? 0),
        Each("five-shores", "Five Shores", MedalRank.Silver, "Win on five different maps, on Medium or better.", 5, "maps", m => Beat(m, BotLevel.Medium) ? m.CountedMap : null),

        // Gold: against Hard or better, apart from the one for ten countries.
        Once("hard-water", "Hard Water", MedalRank.Gold, "Win a match with bases against Hard or better.", m => Beat(m, BotLevel.Hard) && Bases(m)),
        Most("rock-in-the-surf", "Rock in the Surf", MedalRank.Gold, "Hold 5 vents for one whole high water. Win on Hard or better.", 5, "vents", m => Beat(m, BotLevel.Hard) && Moves(m), m => m.Deeds?.HeldFlood ?? 0, tide: true),
        Most("high-water-raid", "High-Water Raid", MedalRank.Gold, "Destroy 5 buildings in one high water. Win on Hard or better.", 5, "buildings", m => Beat(m, BotLevel.Hard) && Moves(m), m => m.Deeds?.FloodRaid ?? 0, tide: true),
        Once("against-the-current", "Against the Current", MedalRank.Gold, "Win for vents on Hard or better after you were 100 points behind.", m => Beat(m, BotLevel.Hard) && Vents(m) && m.Deeds is { Behind: >= 100 }, witness: true),
        Most("from-the-ruins", "From the Ruins", MedalRank.Gold, "Win with bases on Hard or better, although you lost 4 buildings.", 4, "buildings", m => Beat(m, BotLevel.Hard) && Bases(m), m => m.Deeds?.BuildingsLost ?? 0),
        Each("ten-flags", "Ten Flags", MedalRank.Gold, "Win with ten different countries, on Medium or better.", 10, "countries", m => Beat(m, BotLevel.Medium) ? m.Own.Country : null),

        // Pearl: for the best.
        Once("admiral", "Admiral of the Shore", MedalRank.Pearl, "Win a match with bases against an Admiral.", m => Beat(m, BotLevel.Admiral) && Bases(m)),
        Once("swift-tide", "Swift as the Tide", MedalRank.Pearl, "Win with bases on Hard or better in less than 12 minutes.", m => Beat(m, BotLevel.Hard) && Bases(m) && Moves(m) && m.Seconds < Swift, tide: true, near: m => Beat(m, BotLevel.Hard) && Bases(m) && Moves(m) ? (m.Seconds, (FormattableString)$"{Clock(m.Seconds)} minutes") : null),
        Once("nothing-for-the-sea", "Nothing for the Sea", MedalRank.Pearl, "Beat Admiral and lose nothing to the sea.", m => Bases(m) && Dry(m, BotLevel.Admiral, 1), tide: true, near: m => Bases(m) ? LostToSea(m, BotLevel.Admiral, 1) : null),
        Once("not-one-stone", "Not One Stone", MedalRank.Pearl, "Beat an Admiral with bases, without a building lost.", m => Beat(m, BotLevel.Admiral) && Bases(m) && m.Deeds is { BuildingsLost: 0 }, witness: true, near: m => Beat(m, BotLevel.Admiral) && Bases(m) && m.Deeds is { BuildingsLost: var lost } ? (lost, One(lost, $"{lost:N0} building lost", $"{lost:N0} buildings lost")) : null),
        Once("two-to-one", "Two to One", MedalRank.Pearl, "Win for vents against an Admiral, with at least twice his points.", m => Beat(m, BotLevel.Admiral) && Vents(m) && m.OwnTeam.Points >= 2L * TheirPoints(m), near: m => Beat(m, BotLevel.Admiral) && Vents(m) ? (TheirPoints(m), (FormattableString)$"{m.OwnTeam.Points:N0} to {TheirPoints(m):N0}") : null),
        Row("long-swell", "The Long Swell", MedalRank.Pearl, "Win 5 matches in a row. Hard or better.", 5, "wins, best row", m => (Bases(m) || Vents(m)) && Against(m, BotLevel.Hard) && (m.Won || m.Lost) ? m.Won : null),
    ];

    private static int TheirPoints(PlayedMatch match) => match.Teams.Where((_, team) => team != match.Own.Team).Max(t => t.Points);

    public static Medal? Find(string id) => All.FirstOrDefault(m => m.Id == id);

    /// <summary>How far each medal is after these matches, in the order in which they were played.</summary>
    public static MedalState[] Count(IReadOnlyList<PlayedMatch> matches) => [.. All.Select(medal => medal.After(matches))];

    /// <summary>A medal that was won once stays won.</summary>
    private MedalState After(IReadOnlyList<PlayedMatch> matches)
    {
        Func<PlayedMatch, int> count = _counter();
        int most = 0;
        (double Missing, FormattableString Words)? best = null;
        foreach (PlayedMatch match in matches)
        {
            most = Math.Max(most, count(match));
            if (most >= Goal) return new MedalState(this, match, Goal);
            if (_near?.Invoke(match) is { } near && (best == null || near.Missing < best.Value.Missing)) best = near;
        }
        return new MedalState(this, null, most, best?.Words);
    }
}
