using System.Globalization;
using TidebreakWars.NewCoast;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

/// <summary>
/// What a map is called on the screen. The rules, saves and the record know a coast that the game has drawn as "New Coast 1.24"; the player reads its name.
/// Every text that is shown goes through <see cref="Texts"/>, and that asks here: so whoever shows the title of a map needs nothing of this.
/// </summary>
public static class MapName
{
    /// <summary>The name of a coast in the letters of the player, or null when this is not the title of a coast.</summary>
    internal static string? OfCoast(string title) => title == SkerryBay.Title ? T("Skerry Bay") : title == OwnCoast.Nameless || OwnCoast.IsTitle(title) ? OwnCoast.Of(title) is { } drawn ? OfDrawing(drawn) : T("Own coast") : !Coast.IsTitle(title) ? null : Conquest.Coast.Regions.FirstOrDefault(r => r.Own > 0 && r.Ground == title) is { } region ? T(region.Name) : NumberIn(title) is { } number ? CoastName.Of(number, Language.Now.Id) : null;

    /// <summary>What the player calls it. Without a name it is simply his.</summary>
    internal static string OfDrawing(Drawing drawing) => drawing.Name != "" ? drawing.Name : T("Own coast");

    /// <summary>With its number behind it, where somebody may want to play on the same coast again. Other maps have only a name.</summary>
    public static string Full(string title) => OfCoast(title) is { } name ? OwnCoast.IsTitle(title) ? name : $"{name} {NumberIn(title)}" : Shown(title);

    /// <summary>As the record counts it: all new coasts are one map.</summary>
    public static string InRecord(string title) => PlayedMatch.MapKey(title) == PlayedMatch.NewCoast ? T("New coast") : PlayedMatch.MapKey(title) == PlayedMatch.OwnCoast ? T("Own coast") : Shown(title);

    // Also of a coast from another version: it had the same name there.
    private static int? NumberIn(string title) => int.TryParse(title.AsSpan(title.LastIndexOf('.') + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;
}
