using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What grows where. The map file only says "jungle", "palm" or "pine" and where one stands; here each map gets the kinds that
/// really grow on such a coast. The place alone decides, so every match and every computer shows the same wood. For the eye only:
/// where something stands, and what it blocks and hides, is in the map. See docs/nature.md.
/// </summary>
public static class Flora
{
    /// <summary>One kind of the mixture under a name of the map file.</summary>
    /// <param name="Share">How often it comes, beside the others of its row.</param>
    /// <param name="From">Only things of this size in the map file and larger ones, up to <paramref name="To"/>.</param>
    private readonly record struct Part(string Kind, float Share = 1, float From = 0, float To = 9);

    /// <summary>For every map: names of the map file, and what they are there. A map that is not in the list, and a name that is not in its row, take the first row.</summary>
    private static readonly Dictionary<string, Dictionary<string, Part[]>> _maps = new()
    {
        [""] = new()
        {
            ["jungle"] = [new("jungle", 0.84f, 0.52f), new("bamboo", 0.16f, 0.52f), new("fruit", 1, 0, 0.52f)],
            ["palm"] = [new("coconut")],
            ["mangrove"] = [new("mangrove")],
            ["pine"] = [new("spruce", 0.62f), new("pine", 0.38f)],
            ["larch"] = [new("larch")],
            ["pine-scorched"] = [new("scorched")],
            ["shrub"] = [new("shrub")],
            ["shrub-red"] = [new("shrub-red")],
            ["reeds"] = [new("reeds")],
            ["orchard"] = [new("olive")], // see LandPlan
            ["lone"] = [new("oak")],
            ["hedgerow"] = [new("shrub")],
        },
        ["ember"] = new() { ["orchard"] = [new("birch")], ["lone"] = [new("birch")], ["pine"] = [new("birch", 0.62f, 0, 1.4f), new("spruce", 0.26f), new("snag", 0.12f)], ["shrub"] = [new("heath", 0.7f), new("shrub-red", 0.3f)] },
        ["bay"] = new() { ["jungle"] = [new("oak", 0.70f), new("poplar", 0.18f), new("plane", 0.12f)], ["shrub"] = [new("gorse")] },
        ["storm-coast"] = new() { ["jungle"] = [new("oak", 0.56f), new("pine", 0.36f), new("plane", 0.08f)], ["shrub"] = [new("gorse", 0.55f), new("heath", 0.45f)] },
        ["cranes"] = new() { ["pine"] = [new("pine", 0.66f), new("birch", 0.24f), new("spruce", 0.10f)], ["jungle"] = [new("poplar", 0.46f), new("oak", 0.34f), new("plane", 0.20f)], ["lone"] = [new("poplar")], ["shrub"] = [new("gorse", 0.34f), new("marram", 0.36f), new("heath", 0.30f)] },
        ["great-delta"] = new() { ["orchard"] = [new("banana", 0.6f), new("fruit", 0.4f)], ["lone"] = [new("coconut")], ["palm"] = [new("coconut", 0.80f), new("banana", 0.20f, 0, 0.95f)], ["shrub"] = [new("shrub", 0.8f), new("bloom", 0.2f)] },
        ["malacca"] = new() { ["orchard"] = [new("oil-palm")], ["lone"] = [new("coconut")], ["palm"] = [new("coconut", 1, 0.8f), new("oil-palm", 1, 0, 0.8f)], ["shrub"] = [new("shrub", 0.6f), new("bloom", 0.4f)] },
        ["coral"] = new() { ["orchard"] = [new("coconut", 0.6f), new("banana", 0.4f)], ["lone"] = [new("coconut")], ["jungle"] = [new("jungle", 0.90f, 0.52f), new("banana", 0.10f, 0.52f, 1), new("fruit", 1, 0, 0.52f)], ["shrub"] = [new("shrub", 0.62f), new("bloom", 0.38f)] },
        ["nile-delta"] = new() { ["orchard"] = [new("date", 0.7f), new("olive", 0.3f)], ["lone"] = [new("acacia")], ["palm"] = [new("date", 0.82f), new("olive", 0.12f), new("acacia", 0.06f)], ["shrub"] = [new("saltbush")], ["reeds"] = [new("papyrus")] },
        ["sunken"] = new() { ["orchard"] = [new("date", 0.7f), new("olive", 0.3f)], ["lone"] = [new("acacia")], ["palm"] = [new("date", 0.90f), new("olive", 0.10f)], ["shrub"] = [new("saltbush")] },
        ["salt-coast"] = new() { ["orchard"] = [new("date")], ["lone"] = [new("acacia")], ["palm"] = [new("date", 0.84f), new("acacia", 0.16f)], ["shrub"] = [new("saltbush")] },
        ["fjords"] = new() { ["orchard"] = [new("birch")], ["lone"] = [new("birch")], ["pine"] = [new("spruce", 0.72f), new("pine", 0.14f), new("birch", 0.14f, 0, 1.2f)], ["shrub"] = [new("heath", 0.8f), new("shrub-red", 0.2f)] },
        ["estuary"] = new() { ["orchard"] = [new("birch-gold")], ["lone"] = [new("birch-gold")], ["larch"] = [new("larch", 0.72f), new("birch-gold", 0.28f, 0, 1.4f)], ["pine"] = [new("spruce")] },
        ["wadden-sea"] = new() { ["pine"] = [new("pine", 0.8f), new("birch", 0.2f)], ["shrub"] = [new("marram", 0.80f), new("heath", 0.20f)] },
        ["white-sea"] = new() { ["orchard"] = [new("birch")], ["lone"] = [new("birch")], ["pine"] = [new("spruce", 0.86f), new("birch", 0.10f), new("snag", 0.04f)], ["shrub"] = [new("heath")] },
    };

    /// <summary>How large a kind is drawn at size 1 of the map file. So it covers as much as what stood there before.</summary>
    private static float SizeOf(string kind) => kind switch
    {
        "spruce" => 0.74f, "larch" => 0.76f, "pine" => 0.82f, "birch" or "birch-gold" => 0.80f, "poplar" => 0.86f, "oak" or "plane" => 1.02f, "scorched" => 0.90f, "oil-palm" => 1.06f, "date" => 1.12f,
        "shrub" or "bloom" or "heath" or "gorse" or "saltbush" or "shrub-red" => 0.76f, "marram" => 0.74f, "acacia" => 0.90f, "banana" => 1.12f, "snag" => 1.2f, _ => 1,
    };

    /// <summary>What a plant of a map file is where nothing more is known, and its size.</summary>
    public static (string Kind, float Size) Usual(string name) => (_maps[""][name][0].Kind, SizeOf(_maps[""][name][0].Kind));

    /// <summary>Whether a thing of the map file is a plant that this list knows.</summary>
    public static bool IsPlant(string name) => _maps[""].ContainsKey(name);

    /// <summary>All kinds that can stand on a map, with what the sea throws ashore.</summary>
    public static string[] KindsOf(Landscape land) => [.. land.Things.Select(t => t.Name).Concat(land.Worked.Trees.Select(t => t.Name)).Distinct().SelectMany(n => Row(land.Id, n) ?? []).Select(p => p.Kind).Append("drift").Append("kelp").Distinct()];

    private static Part[]? Row(string map, string name) => _maps.GetValueOrDefault(map)?.GetValueOrDefault(name) ?? _maps[""].GetValueOrDefault(name);

    /// <summary>The kinds of woods that block or hide. The setting Scenery leaves none of their large plants out.</summary>
    public static HashSet<string> Woods(Landscape land) => [.. new[] { "jungle", "mangrove", "reeds" }.SelectMany(n => Row(land.Id, n) ?? []).Select(p => p.Kind)];

    /// <summary>Bushes and grass are pressed flat where a tree would fall.</summary>
    public static bool IsLow(string kind) => kind is "shrub" or "bloom" or "heath" or "gorse" or "saltbush" or "shrub-red" or "marram" or "reeds" or "papyrus" or "fern" or "drift";

    /// <summary>Luck that belongs to a place, 0 to 1.</summary>
    public static float Luck(float x, float z, int salt)
    {
        uint hash = (uint)(Mathf.FloorToInt(x * 8) * 374761393 + Mathf.FloorToInt(z * 8) * 668265263 + salt * 1274126177);
        hash = (hash ^ hash >> 13) * 1274126177;
        return (hash ^ hash >> 16) % 10007 / 10007f;
    }

    /// <summary>A number from 0 to 1 for a place that is about the same around it, so that a wood has quarters.</summary>
    private static float Quarter(float x, float z, float size, int seed, float mixed) => Math.Clamp(0.5f + 0.62f * Landscape.Noise(x, z, size, seed) + mixed * (Luck(x, z, seed) - 0.5f), 0, 0.9999f);

    /// <returns>The kind of plant and how large it is, or nothing for what is no plant.</returns>
    public static (string Kind, float Size)? Of(string map, in Landscape.Thing thing)
    {
        if (Row(map, thing.Name) is not { } parts) return null;
        float all = 0, size = thing.Size;
        foreach (Part part in parts) if (size >= part.From && size < part.To) all += part.Share;
        float at = Quarter(thing.X, thing.Z, 48, 13, 0.42f) * all;
        foreach (Part part in parts)
            if (size >= part.From && size < part.To && (at -= part.Share) < 0) return (part.Kind, size * SizeOf(part.Kind));
        return (parts[0].Kind, size * SizeOf(parts[0].Kind));
    }

    /// <summary>The kind of tree that stands most on a map, or of bush where there are no trees.</summary>
    public static string Commonest(Landscape land)
    {
        var all = land.Things.Select(t => Of(land.Id, t)?.Kind).OfType<string>().GroupBy(k => k).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).ToArray();
        return all.FirstOrDefault(k => !IsLow(k)) ?? all.FirstOrDefault() ?? "spruce";
    }

    /// <summary>Which of the shapes of its kind stands at a place. Neighbours are often alike, so a piece of a wood has few drawings.</summary>
    public static int Shape(float x, float z, int shapes) => (int)(Quarter(x, z, 40, 5, 0.45f) * shapes);
}
