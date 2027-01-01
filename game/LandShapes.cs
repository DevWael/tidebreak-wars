using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The shapes of houses and small things of the land. Many of them lie side by side in one file and wear one pair of pictures, each in a square of its own:
/// see tools/blender/land.py. Here they are cut apart, once for each family.
/// </summary>
public static class LandShapes
{
    /// <param name="Cell">How wide the square of one thing is, in m.</param>
    /// <param name="Row">How many squares lie side by side.</param>
    private sealed record Family(string File, float Cell, int Row, string[] Names);

    private const string Small = "land-things"; // no text
    // In the order of the lists in tools/blender/models/land_*.py.
    private static readonly Family[] _families =
    [
        new("land-west-small", 24, 4, ["a1", "a2", "a3", "a4", "h1", "h2", "h3"]),
        new("land-west-large", 24, 4, ["b1", "b2", "b3", "church", "f1", "f2"]),
        new("land-north", 24, 4, ["n1", "n2", "n3", "n4", "n5", "n6", "n7", "n8"]),
        new("land-south", 24, 4, ["s1", "s2", "s3", "s4", "s5", "s6", "s7", "s8", "s9"]),
        new("land-sun", 24, 4, ["d1", "d2", "d3", "d4", "d5", "d6"]),
        new("land-few", 10, 4, ["hayrack", "fishrack", "tent", "sledge", "long-boat", "wheel", "jars", "shade", "salt", "pigeons", "bamboo", "mudwall", "shelter", "drying"]),
        new("land-signs", 6, 4, ["bakery", "creperie", "rolls", "landing", "ryba", "wool", "smoked", "soup", "kedai", "warung", "dates", "nile-cafe", "sea-cafe"]),
        new("land-own", 12, 3, ["reindeer", "horses", "camels", "flock", "kelong", "outrigger", "oysters", "smokehouse", "mill", "jetty"]),
        new("land-nile", 14, 3, ["dove", "sakia", "shaduf", "donkey", "cafe", "felucca"]),
        // Four houses of one coast in each: tools/blender/models/land_homes.py.
        new("land-home-bay", 24, 2, ["bay1", "bay2", "bay3", "bay4"]),
        new("land-home-storm", 24, 2, ["storm1", "storm2", "storm3", "storm4"]),
        new("land-home-wadden", 24, 2, ["wadden1", "wadden2", "wadden3", "wadden4"]),
        new("land-home-fjord", 24, 2, ["fjord1", "fjord2", "fjord3", "fjord4"]),
        new("land-home-ember", 24, 2, ["ember1", "ember2", "ember3", "ember4"]),
        new("land-home-estuary", 24, 2, ["estuary1", "estuary2", "estuary3", "estuary4"]),
        new("land-amber", 24, 2, ["amber-church", "amber-smoke", "amber-house", "amber-wash"]), // tools/blender/models/land_amber.py
        new("land-home-white", 24, 2, ["white1", "white2", "white3", "white4"]),
        new("land-home-delta", 24, 2, ["delta1", "delta2", "delta3", "delta4"]),
        new("land-home-malacca", 24, 2, ["malacca1", "malacca2", "malacca3", "malacca4"]),
        new("land-home-coral", 24, 2, ["coral1", "coral2", "coral3", "coral4"]),
        new("land-home-nile", 24, 2, ["nile1", "nile2", "nile3", "nile4"]),
        new("land-home-sunken", 24, 2, ["sunken1", "sunken2", "sunken3", "sunken4"]),
        new("land-home-salt", 24, 2, ["salt1", "salt2", "salt3", "salt4"]),
        new("land-street", 8, 5, ["oven", "bakehouse", "greens", "fishes", "cloths", "sacks", "tubs", "rugs", "tea", "netline", "repair", "handcart", "chopping", "flowerpots", "grain", "canopy", "canopy-b", "channel", "plot"]),
        new("boulder", 100, 1, ["boulder"]), new("sunk-drums", 100, 1, ["sunk-drums"]), new("sunk-column", 100, 1, ["sunk-column"]), // whole files: see HomeStyle.cs
        new(Small, 9, 7, ["fence", "gate", "wall", "hedge", "bale", "bales", "haycock", "haystack", "stook", "cart", "scarecrow", "trough", "hives", "pole", "signpost", "milestone", "cairn", "bench", "crates", "netrack", "nets", "pots", "boat", "boat-blue",
            "boat-over", "ribs", "stakes", "drift", "trunk", "stump", "logs", "coop", "outhouse", "garden", "beans", "glasshouse", "footbridge", "hedgehog", "pillbox", "oldgun", "chapel", "stones", "ferns", "caps", "stall", "stall-blue", "well", "washing", "hedge-b"]),
    ];

    private static readonly Dictionary<string, Family> _of = _families.SelectMany(f => f.Names.Select(n => (n, f))).ToDictionary(p => p.n, p => p.f);
    private static readonly Dictionary<string, Mesh[]> _made = [];

    /// <summary>In front of the name of a shape where names of other models stand too.</summary>
    public const string Mark = "land:"; // no text
    public static bool Is(string name) => name.StartsWith(Mark, StringComparison.Ordinal);
    /// <summary>The file with the pictures of a shape.</summary>
    public static string FileOf(string shape) => _of[shape].File;
    public static bool Knows(string shape) => _of.ContainsKey(shape);

    /// <summary>The levels of detail of any model of the land, by its name.</summary>
    public static Mesh[] Levels(string name) => Is(name) ? Of(name[Mark.Length..]) : UnitModels.LoadLevels($"res://assets/scenery/{name}.glb");

    /// <summary>The levels of a shape, from 0, the finest, to 3.</summary>
    public static Mesh[] Of(string shape)
    {
        if (!_made.ContainsKey(shape)) Cut(_of[shape]);
        return _made[shape];
    }

    private static void Cut(Family family)
    {
        Mesh[] whole = UnitModels.LoadLevels($"res://assets/scenery/{family.File}.glb");
        var levels = new Mesh[4][];
        for (int level = 1; level < 4; level++) levels[level] = Pieces((ArrayMesh)whole[level], family);
        for (int n = 0; n < family.Names.Length; n++) _made[family.Names[n]] = [levels[1][n], levels[1][n], levels[2][n], levels[3][n]];
    }

    private static Mesh[] Pieces(ArrayMesh whole, Family family)
    {
        var data = whole.SurfaceGetArrays(0);
        Vector3[] places = data[(int)Mesh.ArrayType.Vertex].AsVector3Array(), ways = data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Vector2[] spots = data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        float[] tangents = data[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
        int[] corners = data[(int)Mesh.ArrayType.Index].AsInt32Array();
        int many = family.Names.Length;
        var lists = new List<int>[many];
        for (int n = 0; n < many; n++) lists[n] = [];
        for (int n = 0; n < corners.Length; n += 3)
        {
            Vector3 middle = (places[corners[n]] + places[corners[n + 1]] + places[corners[n + 2]]) / 3;
            int column = Mathf.FloorToInt(middle.X / family.Cell + family.Row / 2f), row = Mathf.FloorToInt(middle.Z / family.Cell + family.Row / 2f);
            lists[Math.Clamp(row * family.Row + column, 0, many - 1)].AddRange([corners[n], corners[n + 1], corners[n + 2]]);
        }
        return [.. lists.Select((list, n) =>
        {
            var middle = new Vector3((n % family.Row - (family.Row - 1) / 2f) * family.Cell, 0, (n / family.Row - (family.Row - 1) / 2f) * family.Cell);
            int[] used = [.. list.Distinct()];
            var where = new Dictionary<int, int>(used.Length);
            for (int k = 0; k < used.Length; k++) where[used[k]] = k;
            var one = new Godot.Collections.Array();
            one.Resize((int)Mesh.ArrayType.Max);
            one[(int)Mesh.ArrayType.Vertex] = used.Select(u => places[u] - middle).ToArray();
            one[(int)Mesh.ArrayType.Normal] = used.Select(u => ways[u]).ToArray();
            one[(int)Mesh.ArrayType.TexUV] = used.Select(u => spots[u]).ToArray();
            if (tangents.Length > 0) one[(int)Mesh.ArrayType.Tangent] = used.SelectMany(u => tangents[(u * 4)..(u * 4 + 4)]).ToArray();
            one[(int)Mesh.ArrayType.Index] = list.Select(u => where[u]).ToArray();
            var mesh = new ArrayMesh();
            Handed.Surface(mesh, one);
            return (Mesh)mesh;
        })];
    }
}
