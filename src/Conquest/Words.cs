namespace TidebreakWars.Conquest;

/// <summary>What the commanders say to the player on the map: data/conquest/lines.csv has one line for each country and each thing that he can remember.</summary>
public static class Words
{
    private static readonly Dictionary<(string Country, Memory On), string> _lines = Read();

    public static string Of(string country, Memory on) => _lines[(country, on)];

    private static Dictionary<(string, Memory), string> Read()
    {
        using var file = new StreamReader(typeof(Words).Assembly.GetManifestResourceStream("conquest/lines.csv")!);
        var lines = new Dictionary<(string, Memory), string>();
        file.ReadLine();
        while (file.ReadLine() is { } row)
            if (row.Split(',', 3) is [var country, var on, var line]) lines[(country, Enum.Parse<Memory>(on.Replace("-", ""), true))] = line.Trim('"');
        return lines;
    }
}
