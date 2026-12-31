using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Which units and buildings can appear in a match: those of the unions and countries that play in it. Their models are loaded before it begins.
/// Another one, for example in a mission, comes from the disk when somebody sees it for the first time. The rest takes no memory.
/// </summary>
public static class Cast
{
    /// <summary>The names of the models of a match.</summary>
    public static HashSet<string> Of(MatchSetup setup, Catalogue types)
    {
        HashSet<string> armies = Armies(setup.Players.Select(p => p.Country), setup.Players.Select(p => p.Union));
        return [.. types.All.Where(t => armies.Contains(t.Army)).Select(t => t.Model)];
    }

    /// <summary>What the menu loads while the player chooses: both unions, and the countries that are known already.</summary>
    public static HashSet<string> Expected(Catalogue types)
    {
        HashSet<string> armies = Armies([MatchChoice.Country, .. MatchChoice.Seats.Where(s => s.Level != null).Select(s => s.Country)], Enum.GetValues<Union>());
        return [.. types.All.Where(t => armies.Contains(t.Army)).Select(t => t.Model)];
    }

    // As in the column "army" of data/game/units.csv. "none" are the places on the map, "all" is for everybody.
    private static HashSet<string> Armies(IEnumerable<string?> countries, IEnumerable<Union> unions) =>
        [.. countries.OfType<string>(), .. unions.Select(u => u == Union.Nato ? "nato" : "soviet"), "none", "all"]; // no text

    /// <summary>The model that a file belongs to: a giant and a few others have several. Nothing for other files, for the parts of upgrades, for the skin and the signs of all machines and for the walls of all buildings: every match needs those.</summary>
    public static string? ModelIn(string file)
    {
        if (!file.StartsWith("res://assets/units/") && !file.StartsWith("res://assets/buildings/")) return null; // no text
        string name = file[(file.LastIndexOf('/') + 1)..file.LastIndexOf('.')];
        foreach (string end in (ReadOnlySpan<string>)["_colour", "_detail"]) if (name.EndsWith(end)) { name = name[..^end.Length]; break; } // no text
        return name switch { "mast-apron" => "ironward-mast", "dragon-link" => "dragon-kite", "upgrade-parts" or "skin" or "signs" or "walls" => null, _ => GiantModels.OwnerOf(name) ?? name }; // no text
    }
}
