using System.Reflection;
using TidebreakWars.Rules;

namespace TidebreakWars.Commanders;

/// <summary>On what occasion a commander speaks. The names are those of the table and of the files: TideGood is tide_good.</summary>
public enum Occasion : byte { Greeting, Contact, Winning, Losing, TideGood, TideBad, Weapon, Respect, Defeat, Victory, Free }

/// <summary>One line of a commander: a row of data/commanders/lines.csv.</summary>
/// <param name="Voice">The name of its file when it is a line of a mission.</param>
/// <param name="Needs">What else must be true, so that the words fit what the player sees. See <see cref="Talk"/>.</param>
public sealed record Line(string Country, Occasion On, int Number, string[] Needs, string Text, string? Voice = null)
{
    /// <summary>The name of its voice file, without the ending. When there is no such file, the line is only written.</summary>
    public string File => Voice ?? $"e_{Country}_{Commander.NameOf(On)}{Number}";
}

/// <summary>An invented person who leads the army of a country: a row of data/commanders/commanders.csv.</summary>
/// <param name="Plays">How he plays, in one sentence. Not used: the loading screen has enough to read.</param>
public sealed record Commander(string Country, string Name, bool Woman, string Plays)
{
    public static readonly IReadOnlyList<Commander> All = [.. Read("commanders.csv").Select(r => new Commander(r[0], r[1], r[2] switch { "woman" => true, "man" => false, _ => throw new FormatException($"{r[1]}: '{r[2]}'") }, r[3]))];
    public static readonly IReadOnlyList<Line> Lines = [.. Read("lines.csv").Select(r => new Line(r[0], OccasionOf(r[1]), int.Parse(r[2]), r[3].Split(' ', StringSplitOptions.RemoveEmptyEntries), r[4]))];

    /// <summary>The commander of a country, or null for a player without one.</summary>
    public static Commander? Of(string? country) => All.FirstOrDefault(c => c.Country == country);

    public static string NameOf(Occasion on) => on switch { Occasion.TideGood => "tide_good", Occasion.TideBad => "tide_bad", _ => on.ToString().ToLowerInvariant() };

    private static Occasion OccasionOf(string name) => Enum.GetValues<Occasion>().Cast<Occasion?>().FirstOrDefault(o => NameOf(o!.Value) == name) ?? throw new FormatException($"lines.csv: there is no event '{name}'");

    internal static IEnumerable<string[]> Read(string table)
    {
        using Stream file = Assembly.GetExecutingAssembly().GetManifestResourceStream(table) ?? throw new FileNotFoundException(table);
        string[] rows = new StreamReader(file).ReadToEnd().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        int columns = rows[0].Split(',').Length;
        return rows.Skip(1).Select(row => Cells(row) is var cells && cells.Length == columns ? cells : throw new FormatException($"{table}: {cells.Length} cells instead of {columns}: {row}"));
    }

    /// <summary>The words of a table stand in quotation marks, because they hold commas.</summary>
    private static string[] Cells(string row)
    {
        var cells = new List<string> { "" };
        bool quoted = false;
        foreach (char letter in row)
        {
            if (letter == '"') quoted = !quoted;
            else if (letter == ',' && !quoted) cells.Add("");
            else cells[^1] += letter;
        }
        return quoted ? throw new FormatException($"A quotation mark is missing: {row}") : [.. cells];
    }
}
