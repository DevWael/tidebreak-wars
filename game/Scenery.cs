using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Trees, rocks, wrecks and houses, where the map file puts them. Big things only stand where the rules let nobody drive:
/// on cliff edges, on ground marked as built up, and outside the map. Elsewhere there are only pebbles and small plants.
/// </summary>
public partial class Scenery : Node3D
{
    /// <summary>The Scenery setting: the share of plants, pebbles and small rocks that is drawn.</summary>
    private static readonly float[] Share = [0.3f, 0.65f, 1];
    private readonly List<MultiMesh> _thin = []; // what may be left out
    private const int Piece = 96; // m; objects of one piece of the world are drawn together
    private readonly Landscape _land;
    private readonly Random _random = new(1961);
    private readonly Dictionary<(string Name, bool Small, int X, int Z), List<(Transform3D Where, float Shade)>> _placed = [];
    private static readonly HashSet<string> Trees = ["palm", "pine", "shrub", "pine-scorched", "larch", "shrub-red"];

    /// <summary>The same shape in other colours needs only another picture: the larch is a pine in autumn.</summary>
    public static string Shape(string name) => name switch { "larch" => "pine", "shrub-red" => "shrub", _ => name }; // no text

    public Scenery(Landscape land)
    {
        _land = land;
        foreach (Landscape.Thing thing in land.Things) if (!BridgeView.Floats(thing) && !Grow(thing)) Put(thing); // boats float: see BridgeView
        Build();
    }

    public override void _EnterTree()
    {
        Video.Changed += Thin;
        Thin();
    }

    public override void _ExitTree() => Video.Changed -= Thin;

    private void Thin()
    {
        foreach (MultiMesh group in _thin) group.VisibleInstanceCount = Mathf.CeilToInt(group.InstanceCount * Share[Video.Get(Setting.Scenery)]);
    }

    /// <summary>Rock of this coast: in the colour of its land, with weed up to where the tide reaches.</summary>
    private void Weathered(ShaderMaterial paint)
    {
        paint.SetShaderParameter("coast", 1f);
        paint.SetShaderParameter("land_colour", _land.ColourPicture());
        paint.SetShaderParameter("world", new Vector4(-Landscape.Beyond, -Landscape.Beyond, _land.Wide, _land.High));
    }

    /// <summary>In random order, so that leaving out the last ones thins the whole piece evenly.</summary>
    private List<T> Shuffled<T>(List<T> objects)
    {
        for (int n = objects.Count - 1; n > 0; n--)
        {
            int other = _random.Next(n + 1);
            (objects[n], objects[other]) = (objects[other], objects[n]);
        }
        return objects;
    }

    private float Any(float from, float to) => from + (to - from) * _random.NextSingle();

    private void Put(Landscape.Thing thing)
    {
        var place = new Vector3(thing.X, _land.HeightAt(thing.X, thing.Z) - thing.Sink, thing.Z);
        var basis = new Basis(Vector3.Up, thing.Turn);
        float lean = thing.Name switch { "stone" or "boulder" or "rocks" or "coral" => 0.5f, "palm" => 0.12f, "pine" or "shrub" or "larch" or "shrub-red" => 0.05f, "shipwreck" or "tank-wreck" => 0.12f, _ => 0 };
        if (lean > 0) basis = new Basis(new Vector3(Any(-1, 1), 0, Any(-1, 1.01f)).Normalized(), Any(0, lean)) * basis;
        var key = (thing.Name, thing.Size < 0.45f, Mathf.FloorToInt(thing.X / Piece), Mathf.FloorToInt(thing.Z / Piece));
        if (!_placed.TryGetValue(key, out var list)) _placed[key] = list = [];
        // No two rocks are alike: each is pressed and drawn out a little.
        Vector3 form = thing.Name is "stone" or "boulder" or "rocks" ? new Vector3(0.85f + 0.3f * Flora.Luck(thing.X, thing.Z, 2), 0.75f + 0.45f * Flora.Luck(thing.X, thing.Z, 3), 0.85f + 0.3f * Flora.Luck(thing.X, thing.Z, 4)) : Vector3.One;
        list.Add((new Transform3D(basis * Basis.FromScale(form * thing.Size), place), Any(0.82f, 1.1f)));
    }

    private void Build()
    {
        BuildPlants();
        foreach (string name in _placed.Keys.Select(k => k.Name).Distinct().Order())
        {
            _planting = null;
            if (name == "stone")
            {
                Mesh stone = Stone();
                ShaderMaterial grey = Paint("boulder");
                grey.SetShaderParameter("colour_map", ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.Rgba8, [150, 137, 116, 0])));
                grey.SetShaderParameter("detail_map", ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.Rgba8, [128, 128, 225, 0])));
                foreach (var group in _placed.GroupBy(p => (p.Key.X, p.Key.Z)))
                {
                    var stones = group.Where(p => p.Key.Name == name).SelectMany(p => p.Value).ToList();
                    Weathered(grey);
                    if (stones.Count > 0) AddGroup(Shuffled(stones), stone, grey, 0, 0, false, true);
                }
                continue;
            }
            Mesh[] levels = UnitModels.LoadLevels($"res://assets/scenery/{Shape(name)}.glb");
            ShaderMaterial paint = Paint(name);
            if (name is "boulder" or "rocks") Weathered(paint);
            if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"{name}: {_placed.Where(p => p.Key.Name == name).Sum(p => p.Value.Count)} x {string.Join(' ', levels.Select(l => l.GetFaces().Length / 3))}");
            float size = levels[0].GetAabb().GetLongestAxisSize();
            bool plant = Trees.Contains(name);
            _planting = plant ? name : null;
            Mesh smallest = Smallest(name, levels);
            foreach (var group in _placed.Where(p => p.Key.Name == name))
            {
                if (plant || group.Key.Small) Shuffled(group.Value);
                // The coarse shapes are for objects that are small on the screen. Pebbles never need more.
                if (group.Key.Small) { AddGroup(group.Value, smallest, paint, 0, 0, false, true); continue; }
                (float middle, float far) = Ranges(name, size);
                AddGroup(group.Value, levels[Trees.Contains(name) ? 2 : 1], paint, 0, middle, true, plant);
                AddGroup(group.Value, levels[Trees.Contains(name) ? 3 : 2], paint, middle, far, true, plant);
                AddGroup(group.Value, levels[Trees.Contains(name) ? 4 : 3], paint, far, 0, true, plant);
            }
        }
    }

    /// <summary>The model for the small ones. Such a plant is a few points wide on the screen, but there are thousands of them.</summary>
    private static Mesh Smallest(string name, Mesh[] levels) => Shape(name) == "shrub" ? WithFewerLeaves((ArrayMesh)levels[4]) : levels[Trees.Contains(name) ? 4 : 3];

    /// <summary>Every fourth leaf, twice as large, covers as much as all of them.</summary>
    private static ArrayMesh WithFewerLeaves(ArrayMesh mesh)
    {
        Godot.Collections.Array data = mesh.SurfaceGetArrays(0);
        Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] corners = data[(int)Mesh.ArrayType.Index].AsInt32Array();
        // Triangles that share a place belong to one leaf.
        var places = new Dictionary<Vector3I, int>();
        int[] place = [.. points.Select(p => { var at = (Vector3I)(p * 5000).Round(); return places.TryGetValue(at, out int n) ? n : places[at] = places.Count; })];
        int[] leaf = [.. Enumerable.Range(0, places.Count)];
        int Of(int n) { while (leaf[n] != n) n = leaf[n] = leaf[leaf[n]]; return n; }
        for (int n = 0; n < corners.Length; n += 3) { leaf[Of(place[corners[n]])] = Of(place[corners[n + 1]]); leaf[Of(place[corners[n + 1]])] = Of(place[corners[n + 2]]); }
        int[] kept = [.. Enumerable.Range(0, places.Count).Where(n => Of(n) == n).Where((_, n) => n % 4 == 0)];
        foreach (int one in kept)
        {
            int[] own = [.. Enumerable.Range(0, points.Length).Where(n => Of(place[n]) == one)];
            Vector3 middle = own.Aggregate(Vector3.Zero, (sum, n) => sum + points[n]) / own.Length;
            foreach (int n in own) points[n] = middle + (points[n] - middle) * 2;
        }
        data[(int)Mesh.ArrayType.Vertex] = points;
        data[(int)Mesh.ArrayType.Index] = corners.Chunk(3).Where(c => kept.Contains(Of(place[c[0]]))).SelectMany(c => c).ToArray();
        var few = new ArrayMesh();
        few.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        return few;
    }

    /// <summary>From which distance on a model is drawn coarser, and coarsest.</summary>
    private static (float Middle, float Far) Ranges(string name, float size) =>
        name is "reeds" or "sheep" or "hedge" ? (75, 170) // small, but there are many of them side by side
        : Trees.Contains(name) ? (100, 200) : (size * 11, size * 24);

    /// <summary>For the budget: the triangles in the fullest view from the normal height, with all plants.</summary>
    public static int Fullest(Landscape land, out Vector2 where)
    {
        // For each kind: the triangles of its three levels and where they change.
        var kinds = new Dictionary<string, (int[] Triangles, int Small, float Middle, float Far)>();
        foreach (string name in land.Things.Select(t => t.Name).Distinct())
        {
            if (name == "stone") { kinds[name] = ([20, 20, 20], 20, 0, 0); continue; }
            Mesh[] levels = UnitModels.LoadLevels($"res://assets/scenery/{Shape(name)}.glb");
            int first = Trees.Contains(name) ? 2 : 1;
            (float middle, float far) = Ranges(name, levels[0].GetAabb().GetLongestAxisSize());
            kinds[name] = ([.. levels[first..(first + 3)].Select(l => ((ArrayMesh)l).SurfaceGetArrayIndexLen(0) / 3)], ((ArrayMesh)Smallest(name, levels)).SurfaceGetArrayIndexLen(0) / 3, middle, far);
        }
        // They are drawn in groups: see Put and AddGroup.
        var groups = land.Things.GroupBy(t => (t.Name, Small: t.Size < 0.45f, X: Mathf.FloorToInt(t.X / Piece), Z: Mathf.FloorToInt(t.Z / Piece)))
            .Select(g => (g.Key.Name, g.Key.Small, Things: g.ToArray(), Middle: new Vector2(g.Average(t => t.X), g.Average(t => t.Z)))).ToArray();
        const float back = 252 * 0.585f, up = 252 * 0.811f; // where the camera of a battle stands at the normal height
        int most = 0;
        where = Vector2.Zero;
        for (int z = 0; z <= land.MapHigh; z += 48)
            for (int x = 0; x <= land.MapWide; x += 48)
            {
                int all = 0;
                foreach ((string name, bool small, Landscape.Thing[] things, Vector2 middle) in groups)
                {
                    if (Math.Abs(middle.X - x) > 340 || Math.Abs(middle.Y - z) > 460) continue; // much too far to be seen
                    if (!things.Any(t => Sees(t.X - x, z + back - t.Z))) continue;
                    (int[] triangles, int least, float near, float far) = kinds[name];
                    float away = new Vector3(middle.X - x, up, z + back - middle.Y).Length();
                    all += things.Length * (small ? least : triangles[away > far ? 2 : away > near ? 1 : 0]);
                }
                if (all > most) (most, where) = (all, new Vector2(x, z));
            }

        // As the camera sees it: how far, and how high in the picture.
        static bool Sees(float dx, float dz)
        {
            float deep = up * 0.811f + dz * 0.585f, high = dz * 0.811f - up * 0.585f;
            return deep > 1 && Math.Abs(high) < deep * 0.38f && Math.Abs(dx) < deep * 0.66f;
        }
        return most;
    }

    // There are thousands of small stones, so they get a shape of 20 sides instead of a model.
    private Mesh Stone()
    {
        float g = 1.618f;
        Vector3[] points = [new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1)];
        int[] sides = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];
        for (int n = 0; n < points.Length; n++) points[n] = points[n].Normalized() * Any(0.75f, 1.15f) * new Vector3(1, 0.62f, 0.8f);
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int n = 0; n < sides.Length; n += 3)
        {
            Vector3 a = points[sides[n]], b = points[sides[n + 1]], c = points[sides[n + 2]], flat = (c - a).Cross(b - a).Normalized();
            if (flat.Dot(a) < 0) (b, c, flat) = (c, b, -flat);
            foreach (Vector3 point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                tool.SetNormal(flat.Lerp(point.Normalized(), 0.35f).Normalized()); // edges, but worn by the sea
                tool.SetTangent(new Plane(flat.Cross(Mathf.Abs(flat.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(), 1));
                tool.SetUV(Vector2.Zero);
                tool.AddVertex(point);
            }
        }
        return tool.Commit();
    }

    /// <summary>Where people live: at night there is light behind the glass.</summary>
    public static bool HasWindows(string name) => name is "apartments" or "clock-tower" or "farmhouse" or "fishing-hut" or "gatehouse" or "house-a" or "house-b" or "house-c" or "keep" or "lighthouse" or "norman-a" or "norman-b" or "tide-station" or "tower" or "windmill" || name.EndsWith("-house") || name.EndsWith("-barracks") || name.EndsWith("-citadel") || name.EndsWith("-keep") || name is "yard-gate" or "yard-shed";

    public static ShaderMaterial Paint(string name)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenery.gdshader") };
        paint.SetShaderParameter("colour_map", Ahead.Load<Texture2D>($"res://assets/scenery/{name}_colour.webp"));
        paint.SetShaderParameter("detail_map", Ahead.Load<Texture2D>($"res://assets/scenery/{Shape(name)}_detail.webp"));
        paint.SetShaderParameter("sway", Shape(name) switch { "palm" => 0.35f, "pine" => 0.14f, "shrub" => 0.10f, "reeds" => 0.5f, _ => 0f });
        if (HasWindows(name)) paint.SetShaderParameter("windows", 1f);
        if (name is "pine") paint.SetShaderParameter("tint", new Vector3(1.05f, 1.1f, 0.85f));
        return paint;
    }

    private void AddGroup(List<(Transform3D Where, float Shade)> objects, Mesh mesh, Material paint, float from, float to, bool shadow, bool thin)
    {
        // The group stands in the middle of its objects, because its distance decides which level is drawn.
        Vector3 middle = objects.Aggregate(Vector3.Zero, (sum, o) => sum + o.Where.Origin) / objects.Count;
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = objects.Count };
        if (thin) _thin.Add(group);
        for (int n = 0; n < objects.Count; n++)
        {
            group.SetInstanceTransform(n, objects[n].Where with { Origin = objects[n].Where.Origin - middle });
            group.SetInstanceColor(n, new Color(objects[n].Shade, 0, 0));
            if (!thin) _solid.Add((group, n, objects[n].Where, middle));
        }
        Plant(objects, group, middle);
        AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, Position = middle, VisibilityRangeBegin = from, VisibilityRangeEnd = to, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
