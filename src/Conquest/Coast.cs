using System.Text.Json;
using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

/// <summary>One region of the coast, as data/conquest/coast.json has it.</summary>
/// <param name="Number">Its place in <see cref="Coast.Regions"/>.</param>
/// <param name="Land">What kind of land it is: snow, heath, fields, delta, desert or isles.</param>
/// <param name="Aid">What it gives to whoever holds it.</param>
/// <param name="Map">The title of the map on which it is fought for.</param>
/// <param name="X">Its town on the coast, in m from the upper left corner.</param>
/// <param name="Beside">The regions from which it can be attacked, by land or over the sea.</param>
public sealed record Region(int Number, string Id, string Name, string Land, Aid Aid, string Map, SeaSpeed Sea, float X, float Y, int[] Beside);

/// <summary>The invented coast of the conquest. It is no real place: docs/countries.md, "Respect". tools/coast/land.py makes the land from the same file.</summary>
public static class Coast
{
    public static readonly int Wide, High;
    public static readonly Region[] Regions;

    private sealed record Drawn(string Id, string Name, string Land, string Aid, string Map, string Sea, float[] Town, string[] Beside);
    private sealed record Sheet(int Wide, int High, Drawn[] Regions);

    static Coast()
    {
        using Stream file = typeof(Coast).Assembly.GetManifestResourceStream("conquest/coast.json")!;
        Sheet sheet = JsonSerializer.Deserialize<Sheet>(file, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        (Wide, High) = (sheet.Wide, sheet.High);
        int NumberOf(string id) => Array.FindIndex(sheet.Regions, r => r.Id == id) is >= 0 and var n ? n : throw new InvalidDataException($"coast.json: there is no region '{id}'");
        Regions = [.. sheet.Regions.Select((r, n) => new Region(n, r.Id, r.Name, r.Land, Enum.Parse<Aid>(r.Aid), r.Map, Enum.Parse<SeaSpeed>(r.Sea), r.Town[0], r.Town[1], [.. r.Beside.Select(NumberOf)]))];
    }
}
