using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The armoury has 190 models, and all of them together would fill half a GB of the graphics card and take seconds to come from the disk. So there is one
/// small file with a coarse shape of each and one picture with the paint of all, a tile for each. Every model begins with these, and whoever is near
/// gets its own: see ArmouryView.Refine. `godot --headless --path game -- --armoury-pack` makes them anew after a change to a model: docs/armoury.md.
/// </summary>
public static class Standins
{
    private const string Folder = "res://assets/armoury/";
    public static readonly string[] Files = [Folder + "far.res", Folder + "far_colour.webp", Folder + "far_detail.webp"]; // no text
    private const int Tile = 128, Rim = 4;

    private static Dictionary<string, Mesh>? _shapes;
    private static Texture2D? _colour, _detail;
    private static readonly HashSet<string> _own = []; // the models that have their own shapes and paint now

    public static bool On => _shapes != null;

    public static void Open()
    {
        if (On) return;
        var all = Take<MeshLibrary>(Files[0]);
        (_colour, _detail) = (Take<Texture2D>(Files[1]), Take<Texture2D>(Files[2]));
        _shapes = all.GetItemList().ToDictionary(all.GetItemName, all.GetItemMesh);
        _own.Clear();

        static T Take<T>(string file) where T : Resource => _asked ? (T)ResourceLoader.LoadThreadedGet(file) : GD.Load<T>(file);
    }

    private static bool _asked;
    /// <summary>They come from the disk beside the drawing.</summary>
    public static void Ask() { if (!On && !_asked) _asked = Files.All(f => ResourceLoader.LoadThreadedRequest(f) == Error.Ok); }

    public static void Close()
    {
        (_shapes, _colour, _detail, _asked) = (null, null, null, false);
        _own.Clear();
    }

    /// <summary>From now on a model has what belongs to it, or its stand-in again.</summary>
    public static void Set(string model, bool own) { if (own) _own.Add(model); else _own.Remove(model); }
    public static bool IsOwn(string model) => !On || _own.Contains(model) || !_shapes!.ContainsKey(model);

    private static string NameOf(string file) => file.GetFile().GetBaseName();

    /// <summary>The levels of detail for a file: the stand-in for all of them, or its own.</summary>
    public static Mesh[] Levels(string file) => IsOwn(NameOf(file)) ? UnitModels.LoadLevels(file) : [.. Enumerable.Repeat(_shapes![NameOf(file)], 5)];

    public static Texture2D Paint(string file)
    {
        string name = NameOf(file);
        bool colour = name.EndsWith("_colour"); // no text
        return IsOwn(name[..name.LastIndexOf('_')]) ? Ahead.Load<Texture2D>(file) : colour ? _colour! : _detail!;
    }

    // ---- Made with --armoury-pack ----

    internal static void Make()
    {
        string[] files = [.. UnitModels.AllFiles.Concat(BuildingModels.AllFiles).Concat(GiantModels.Needs).Where(f => f.EndsWith(".glb") && ResourceLoader.Exists(f)).Distinct().OrderBy(f => f, StringComparer.Ordinal)];
        int across = Mathf.CeilToInt(Mathf.Sqrt(files.Length)), side = across * Tile;
        Image colour = Image.CreateEmpty(side, side, false, Image.Format.Rgba8), detail = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        var all = new MeshLibrary();
        long corners = 0;
        for (int n = 0; n < files.Length; n++)
        {
            var at = new Vector2I(n % across * Tile, n / across * Tile);
            foreach ((Image sheet, string end) in new[] { (colour, "_colour.webp"), (detail, "_detail.webp") })
            {
                var one = Image.LoadFromFile(ProjectSettings.GlobalizePath(files[n].GetBaseName() + end));
                one.Convert(Image.Format.Rgba8);
                const int inside = Tile - 2 * Rim;
                one.Resize(inside, inside, Image.Interpolation.Lanczos);
                for (int y = 0; y < Tile; y++) for (int x = 0; x < Tile; x++) sheet.SetPixel(at.X + x, at.Y + y, one.GetPixel(Math.Clamp(x - Rim, 0, inside - 1), Math.Clamp(y - Rim, 0, inside - 1)));
            }
            Mesh coarse = UnitModels.LoadLevels(files[n])[3];
            Godot.Collections.Array parts = coarse.SurfaceGetArrays(0);
            Vector2[] places = parts[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            float outside = places.Max(p => Math.Max(Math.Max(-p.X, p.X - 1), Math.Max(-p.Y, p.Y - 1)));
            if (outside > 0.01f) GD.Print($"{files[n]}: its paint reaches {outside:F2} beyond its picture");
            for (int p = 0; p < places.Length; p++) places[p] = (new Vector2(at.X + Rim, at.Y + Rim) + places[p].Clamp(Vector2.Zero, Vector2.One) * (Tile - 2 * Rim)) / side;
            parts[(int)Mesh.ArrayType.TexUV] = places;
            corners += places.Length;
            var shape = new ArrayMesh();
            Handed.Surface(shape, parts);
            all.CreateItem(n);
            all.SetItemName(n, NameOf(files[n]));
            all.SetItemMesh(n, shape);
        }
        ResourceSaver.Save(all, Files[0], ResourceSaver.SaverFlags.Compress);
        colour.SaveWebp(ProjectSettings.GlobalizePath(Files[1]), true, 0.92f);
        detail.SaveWebp(ProjectSettings.GlobalizePath(Files[2]), true, 0.92f);
        GD.Print($"{files.Length} models, {corners} corners, pictures of {side} points");
    }
}
