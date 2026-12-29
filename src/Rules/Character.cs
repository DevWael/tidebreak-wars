namespace TidebreakWars.Rules;

/// <summary>At which water the armies of a commander set off.</summary>
/// <remarks>Low: tanks at low water and ships at high water, as everybody. Turn: only while the water moves. High: whoever floats comes with the rising water as well.</remarks>
public enum Moment : byte { Low, Turn, High }

/// <summary>
/// How the commander of a country likes to fight: one row of data/game/characters.csv. Nothing here is an order. Each number leans what the
/// computer would think anyway, so it still answers what it sees, and a new type needs no line. How it works: docs/characters.md.
/// </summary>
/// <param name="Level">Empty: this row counts at every level. Else only at that one, in place of the other row: the same habit is not worth the same to everybody.</param>
/// <param name="Heavy">What more it likes tanks and other heavy vehicles, in percent. So too Light, Foot, Ships, Float (hovercraft), Air and Far (whoever shoots further than a turret).</param>
/// <param name="First">What it builds earlier than others: a building, and its place in the plan.</param>
/// <param name="Army">Strength of its first attack, in percent of that of others.</param>
/// <param name="Grows">How much larger each later attack is, in percent of what is usual.</param>
/// <param name="Guards">How many guards it wants for each extractor before it builds on, in percent.</param>
/// <param name="Vents">Extractors that it wants besides those of others.</param>
/// <param name="Guns">Defences that it wants besides those of others.</param>
/// <param name="Fronts">Into how many groups it splits an attack: 1 as everybody, 0 never, not even a very large one.</param>
/// <param name="Aims">How strong an army has to be before it goes for the heart of a base, in percent of what is usual. Until then it takes what stands in front.</param>
/// <param name="Home">With how much health somebody goes home from an attack, in percent.</param>
/// <param name="Fit">How healthy its army has to be before it attacks, in percent, or 0.</param>
/// <param name="Leaves">Its tanks go home when the water comes back, unless they are winning.</param>
/// <param name="Stays">So many seconds it fights at one place, unless it is winning there, or 0 for as long as it takes.</param>
/// <param name="Looks">It wants to have seen a place in the last so many seconds before it attacks there, or 0.</param>
/// <param name="Scouts">Scouts besides those of others.</param>
/// <param name="Raid">How many go on a raid at least. 0: nobody ever does.</param>
/// <param name="Packs">How many raids it leads at the same time.</param>
/// <param name="Tides">Raids at low water too.</param>
/// <param name="Landings">The time between two landings, in percent.</param>
/// <param name="Late">So many low waters it lets pass before its tanks attack for the first time.</param>
public sealed record Character(string Country, int Heavy = 100, int Light = 100, int Foot = 100, int Ships = 100, int Float = 100, int Air = 100, int Far = 100, (Role Role, int Place)[]? First = null,
    int Army = 100, int Grows = 100, int Guards = 100, int Vents = 0, int Guns = 0, Moment Moment = Moment.Low, int Fronts = 1, int Aims = 100, int Home = 30, int Fit = 0, bool Leaves = false, int Stays = 0,
    int Looks = 0, int Scouts = 0, int Raid = 4, int Packs = 1, bool Tides = false, int Landings = 100, int Late = 0, BotLevel? Level = null)
{
    /// <summary>A computer without a country, and every one in a mission, fights as computers did before there were characters.</summary>
    public static readonly Character None = new("");

    public static readonly IReadOnlyList<Character> All = Read(Catalogue.BuiltIn("characters.csv"));

    /// <param name="table">The text of characters.csv. Experiments pass their own.</param>
    public static Character[] Read(string table) => [.. Row.Read(table).Select(row => new Character(row.Text("country"), row.Number("heavy", 1), row.Number("light", 1), row.Number("foot", 1), row.Number("ships", 1), row.Number("hover", 1),
        row.Number("air", 1), row.Number("far", 1), [.. row.Text("first").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => Place(row, part))], row.Number("army", 1), row.Number("grows", 1), row.Number("guards"), row.Number("vents"), row.Number("guns"),
        row.Choice<Moment>("moment"), row.Number("fronts"), row.Number("aims", 1), row.Number("home"), row.Number("fit"), row.Number("leaves") > 0, row.Number("stays"), row.Number("looks"), row.Number("scouts"), row.Number("raid"), row.Number("packs"), row.Number("tides") > 0, row.Number("landings", 1), row.Number("late"), row.Text("level") == "" ? null : row.Choice<BotLevel>("level")))];

    private static (Role, int) Place(Row row, string part) =>
        part.Split(':') is [var role, var place] && Enum.TryParse(role, true, out Role what) && int.TryParse(place, out int at) ? (what, at) : throw row.Wrong("first", $"'{part}' is not a building with its place in the plan");

    /// <summary>Who plays for a country in a match. Missions keep their own plans.</summary>
    public static Character Of(MatchSetup setup, int player) => setup.Mission != null ? None : In(All, setup.Players[player]);

    /// <summary>The row of a table for a player: that of the level goes before that for all.</summary>
    public static Character In(IReadOnlyList<Character> table, PlayerSetup player) =>
        table.FirstOrDefault(c => c.Country == player.Country && c.Level != null && c.Level == player.Computer) ?? table.FirstOrDefault(c => c.Country == player.Country && c.Level == null) ?? None;

    /// <summary>How much it likes a type, in percent. A type can be several things at once.</summary>
    public int Likes(UnitType type)
    {
        long likes = 100;
        void And(int percent) => likes = likes * percent / 100;
        if (type.Mover == Mover.Air) And(Air);
        else if (type.Mover == Mover.Ship) And(Ships);
        else if (type.Mover == Mover.Foot) And(Foot);
        else if (!type.IsBuilding) And(type.Armour == Armour.Heavy ? Heavy : Light);
        if (type.Mover == Mover.Hover) And(Float);
        if (type.Range >= LongReach && type.Mover != Mover.Air) And(Far);
        return (int)likes;
    }

    private const int LongReach = 74_000;           // mm: more than a turret
}
