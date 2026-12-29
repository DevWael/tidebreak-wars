using System.Text.Json;
using System.Text.Json.Serialization;
using TidebreakWars.Rules;

namespace TidebreakWars.Record;

/// <summary>One place of a finished match.</summary>
/// <param name="Country">The id of a country, or null for none.</param>
/// <param name="Computer">The name of the level of the computer that played, or null for a person.</param>
/// <param name="Earned">Brine-fire. Always 0 in a match without bases.</param>
public sealed record PlayedPlace(int Team, string? Country = null, string? Computer = null, int Earned = 0);

/// <summary>What a whole team did in a finished match. Allies lose their units together, as the rules count them.</summary>
/// <param name="MostVents">At the same time. Null when nobody has counted them.</param>
public sealed record PlayedTeam(int Points = 0, int VentsTaken = 0, int? MostVents = null, int LostInBattle = 0, int LostToSea = 0);

/// <summary>
/// The facts of one finished match, as they are saved: one line of the file. Every total is counted from these again, so
/// something new to count needs no new file. A new fact is a new property with a first value that says "not known".
/// </summary>
public sealed record PlayedMatch
{
    public const string Win = "won", Loss = "lost";
    /// <summary>The kind of a match against waves.</summary>
    public const string Survival = "Survival", Isle = "Isle";
    /// <summary>The kind of a match about the harbour.</summary>
    public const string Harbour = "Harbour";
    /// <summary>The kind of a match, as the record, saves and replays name it.</summary>
    public static string KindOf(MatchSetup setup) => setup.Survival ? Survival : setup.Isle ? Isle : setup.Harbour ? Harbour : setup.Mode.ToString();

    /// <summary>In universal time.</summary>
    public DateTime Ended { get; init; }
    /// <summary>The version of the game.</summary>
    public string Game { get; init; } = "";
    public ulong Seed { get; init; }
    /// <summary>A number drawn by chance when the match began, or nothing for matches from before there were saves. Whoever loads a save and plays it to its end again has a match with the same number, and that counts once only.</summary>
    public string? Id { get; init; }
    /// <summary>How often the player loaded an earlier moment of this match. Such a match counts, but it sets no best time.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int WentBack { get; init; }
    /// <summary>The kind of match: the name of a <see cref="MatchMode"/>. Later kinds bring names of their own.</summary>
    public string Kind { get; init; } = "";
    /// <summary>The title of the map.</summary>
    public string Map { get; init; } = "";
    /// <summary>All coasts that the game has drawn count as one map: there are as many as there are numbers, and hardly one is played twice.</summary>
    public const string NewCoast = "New Coast";
    /// <summary>And so do all that somebody has drawn: with each stroke it is another one.</summary>
    public const string OwnCoast = "Own Coast";
    public static string MapKey(string map) => map == TidebreakWars.NewCoast.SkerryBay.Title ? "Skerry Bay" : TidebreakWars.NewCoast.Coast.IsTitle(map) ? NewCoast : TidebreakWars.NewCoast.OwnCoast.IsTitle(map) ? OwnCoast : map;
    /// <summary>The map as the record counts it.</summary>
    [JsonIgnore] public string CountedMap => MapKey(Map);
    /// <summary><see cref="Win"/> or <see cref="Loss"/>. Anything else counts as played, but neither as won nor as lost.</summary>
    public string Result { get; init; } = "";
    /// <summary>How long it took, in the time of the match: pauses and the game speed change nothing.</summary>
    public double Seconds { get; init; }
    /// <summary>The place of the player in <see cref="Players"/>.</summary>
    public int Me { get; init; }
    public PlayedPlace[] Players { get; init; } = [];
    /// <summary>By the number of the team.</summary>
    public PlayedTeam[] Teams { get; init; } = [];
    public string Weapons { get; init; } = "";
    public bool UnlimitedMoney { get; init; }
    public bool MapKnown { get; init; }
    /// <summary>How fast the sea came and went, or that it stood still: the name of a <see cref="SeaSpeed"/>. Matches from before the choice had the normal tide.</summary>
    public string Sea { get; init; } = "Normal";
    /// <summary>Ticks for which somebody held the sea with a power.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SeaHeld { get; init; }
    public int PointsToWin { get; init; }
    public int LeadChanges { get; init; }
    public int Orders { get; init; }
    /// <summary>In a match of survival: how many waves the player survived. Null in every other match.</summary>
    public int? Waves { get; init; }
    /// <summary>The day whose challenge this was, as 20261227. Null in every other match.</summary>
    public int? Day { get; init; }
    /// <summary>It was a fight of the conquest: both sides began with what their regions give, so its time is no best time.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool War { get; init; }
    /// <summary>The goal of survival is reached, and the player goes on. A later line with the same number takes the place of this one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool GoesOn { get; init; }
    /// <summary>What a <see cref="Witness"/> saw. Null when none was there: then nobody knows.</summary>
    public PlayedDeeds? Deeds { get; init; }

    /// <summary>What the computers on the other side take home about the player, for the next match: see <see cref="Rivalry"/>. Null in older matches and in those without a memory.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public RivalNote[]? Rivals { get; init; }

    [JsonIgnore] public bool Won => Result == Win;
    [JsonIgnore] public bool Lost => Result == Loss;
    [JsonIgnore] public PlayedPlace Own => Players[Me];
    [JsonIgnore] public PlayedTeam OwnTeam => Teams[Own.Team];
    [JsonIgnore] public IEnumerable<PlayedPlace> Enemies => Players.Where(p => p.Team != Own.Team);
    /// <summary>What the enemies lost to the sea and in battle, all teams together.</summary>
    [JsonIgnore] public long TheirsToSea => Teams.Where((_, team) => team != Own.Team).Sum(t => (long)t.LostToSea);
    [JsonIgnore] public long TheirsInBattle => Teams.Where((_, team) => team != Own.Team).Sum(t => (long)t.LostInBattle);

    /// <summary>The tide of this match, or null when the sea stood still or when this version does not know that sea.</summary>
    [JsonIgnore] public SeaClock? Clock => Enum.TryParse(Sea, out SeaSpeed speed) && speed.ToString() == Sea && new SeaClock(speed) is { Still: false } clock ? clock : null;
    private int Ticks => (int)Math.Round(Seconds * Tide.TicksPerSecond);
    /// <summary>What the sea did when the match ended, or null when it stood still.</summary>
    [JsonIgnore] public TidePhase? LastPhase => Clock?.Phase(Ticks - SeaHeld);
    /// <summary>How many Floods the match has seen from their first to their last moment.</summary>
    [JsonIgnore] public int Floods => Clock is { } clock ? ((Ticks - SeaHeld) / clock.Slower + Tide.Cycle - Tide.FallingAt) / Tide.Cycle : 0;

    /// <summary>The level of the best computer among the enemies, or nothing.</summary>
    [JsonIgnore] public string Level => Enemies.Select(e => e.Computer).OfType<string>().MaxBy(Rank) ?? "";
    /// <summary>The place of a level in the order from easy to hard. A level that is not known comes first.</summary>
    public static int Rank(string level) => Array.IndexOf(Enum.GetNames<BotLevel>(), level);

    /// <summary>How many play on each side, the own one first: "1v1", "2v3v3".</summary>
    [JsonIgnore] public string Sides => string.Join("v", Players.GroupBy(p => p.Team).OrderBy(g => g.Key == Own.Team ? 0 : 1).ThenBy(g => g.Count()).Select(g => g.Count()));

    // Every computer counts: seven Admirals are not one Admiral and six on Easy.
    private string Levels => string.Join("v", Players.GroupBy(p => p.Team).Select(g => (Own: g.Key == Own.Team, Names: string.Join("+", g.Select(p => p.Computer ?? "").Order(StringComparer.Ordinal)))).OrderBy(t => !t.Own).ThenBy(t => t.Names, StringComparer.Ordinal).Select(t => t.Names));

    /// <summary>Two wins can be compared by their time only when all of this was the same.</summary>
    [JsonIgnore] public (string, string, string, string, bool, string) Course => (Kind, Map, Levels, Sides, UnlimitedMoney, Day is { } day ? $"{Sea} {day}" : Sea); // the special rules of a day make it another match

    /// <summary>Reads the facts from a match that is over, or from one that goes on without the player: his team is out, so he has lost.</summary>
    /// <param name="deeds">What a witness of the whole match has seen, or null.</param>
    /// <param name="mostVents">By the number of the team, how many vents it held at once at its best. What is missing is saved as not known.</param>
    public static PlayedMatch Of(Match match, int me, int[] mostVents, DateTime ended, string game, int orders, PlayedDeeds? deeds = null, string? id = null, int wentBack = 0)
    {
        if (match.Winner < 0 && !match.IsOut(match.Setup.Players[me].Side) && match.Survival is not { Won: true }) throw new ArgumentException("The match is not over.");
        MatchSetup setup = match.Setup;
        return new PlayedMatch
        {
            Ended = ended.ToUniversalTime(), Game = game, Seed = setup.Seed, Kind = KindOf(setup), Map = setup.Map,
            Result = match.Winner == setup.Players[me].Side || match.Survival is { Won: true } ? Win : Loss, Seconds = match.World.Tick / (double)Tide.TicksPerSecond, Me = me,
            Players = [.. setup.Players.Select((p, n) => new PlayedPlace(p.Side, p.Country, p.Computer?.ToString(), match.HasBases ? match.Players[n].Earned : 0))],
            Teams = [.. Enumerable.Range(0, match.VentsTaken.Length).Select(t => new PlayedTeam(match.HasBases ? 0 : match.Points[t] / Tide.TicksPerSecond, match.VentsTaken[t], t < mostVents.Length ? mostVents[t] : null, match.World.LostInBattle[t], match.World.LostToWater[t]))],
            Weapons = setup.Weapons.ToString(), UnlimitedMoney = match.UnlimitedMoney, MapKnown = setup.MapKnown, Sea = setup.Sea.ToString(), SeaHeld = match.World.Map.Clock.HeldUntil(match.World.Tick), PointsToWin = match.HasBases ? 0 : setup.PointsToWin,
            LeadChanges = match.LeadChanges, Orders = orders, Deeds = deeds, Id = id, WentBack = wentBack,
            Day = setup.Day == 0 ? null : setup.Day, War = setup.War != 0, Waves = match.Survival?.Survived, GoesOn = match.Survival != null && match.Winner < 0,
            Rivals = RivalsOf(match, me),
        };
    }

    private static RivalNote[]? RivalsOf(Match match, int me)
    {
        PlayerSetup[] players = match.Setup.Players;
        RivalNote[] notes = Recall.IsFor(match.Setup) && match.World.Sides == 2 ? [.. Enumerable.Range(0, players.Length).Where(n => players[n].Side != players[me].Side && match.NotesOf(n) != null).Select(n => new RivalNote(n, match.NotesOf(n)!, players[n].Memory))] : [];
        return notes.Length == 0 ? null : notes;
    }

    // ---- As a line of the file ----

    private static readonly JsonSerializerOptions Form = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string Line() => JsonSerializer.Serialize(this, Form);

    /// <summary>The match of a line, or null when the line makes no sense. What a later version added is passed over.</summary>
    public static PlayedMatch? Read(string line)
    {
        PlayedMatch? match;
        try { match = JsonSerializer.Deserialize<PlayedMatch>(line, Form); }
        catch (Exception problem) when (problem is JsonException or NotSupportedException or InvalidOperationException) { return null; }
        return match != null && match.MakesSense ? match : null;
    }

    internal bool MakesSense =>
        // Null can stand in a file even where the type does not allow it.
        (object?)Players is not null && (object?)Teams is not null && (object?)Kind is not null && (object?)Map is not null && (object?)Result is not null && (object?)Game is not null && (object?)Weapons is not null && (object?)Sea is not null && Id is null or { Length: <= 64 } && WentBack >= 0 && Waves is null or >= 0
        && Kind != "" && Ended.Year is > 1900 and < 9999 && Seconds is >= 0 and < 10_000_000 && Players.Length is > 0 and <= 64 && Teams.Length is > 0 and <= 64 && Me >= 0 && Me < Players.Length && PointsToWin >= 0 && LeadChanges >= 0 && SeaHeld >= 0 && Orders >= 0 && Deeds?.MakesSense != false && Rivals?.All(r => (object?)r is not null && r.MakesSense(this)) != false
        && Players.All(p => (object?)p is not null && p.Team >= 0 && p.Team < Teams.Length && p.Earned >= 0) && Teams.All(t => (object?)t is { } && t.LostInBattle >= 0 && t.LostToSea >= 0 && t.VentsTaken >= 0 && t.MostVents is null or >= 0 && t.Points >= 0);
}
