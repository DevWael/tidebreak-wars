using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Draws the small things of LandPlan: hedges, bales, boats, poles. All of one shape in one piece of the world are one drawing, and what is small ends in the
/// distance. The shader presses flat what something has driven over or built on, and lets boats swim, so nothing is worked out for a picture: land.gdshader.
/// </summary>
public partial class LandView : Node3D
{
    private const int Piece = 128; // m
    private static readonly float[] Share = [0.35f, 0.7f, 1];
    // A large map has some two thousand of these drawings. They are given to the renderer itself: as nodes each would be two objects of the engine more, and a match has enough of them.
    private readonly List<(Rid Group, Rid Drawn, int Count, bool Loose, bool Small)> _groups = []; // the small ones nobody draws on Low: each is one more order to the graphics card
    private readonly List<Resource> _held = []; // what they are drawn with

    /// <summary>These throw a shadow; the others are too small for it to be missed.</summary>
    private static bool IsHigh(string shape) => shape is "amber-wash" or "amber-smoke" or "hedge" or "hedge-b" or "bales" or "bale" or "haystack" or "haycock" or "cart" or "pole" or "pillbox" or "chapel" or "boat" or "boat-blue" or "boat-over" or "ribs" or "coop" or "outhouse" or "stall" or "stall-blue" or "well" or "glasshouse" or "logs" or "netrack" or "wall" or "crates" or "beans" or "hayrack" or "fishrack" or "tent" or "long-boat" or "wheel" or "shade" or "pigeons" or "shelter" or "mudwall" or "kelong" or "mill" or "jetty" or "smokehouse" or "sakia" or "dove" or "felucca" or "camels" or "horses" or "bakehouse" or "oven" or "netline" or "repair" or "canopy" or "canopy-b"; // no text
    /// <summary>What is left out first when there shall be less.</summary>
    private static bool IsLoose(string shape) => shape is "ferns" or "stones" or "caps" or "stump" or "drift" or "stook" or "haycock";
    /// <summary>From where on nobody can see it, in m from the camera.</summary>
    private static float Ends(string shape) => shape switch { "caps" => 90,
        // From the usual height these are only specks, and a speck is what a player takes for a man.
        "ferns" or "milestone" or "bench" or "pots" or "stones" or "crates" or "jars" or "trough" or "hives" or "coop" or "nets" or "washing" or "drying" or "scarecrow" or "stump" or "logs" or "drift" or "hedgehog" or "beans" or "fence" or "bamboo" or "greens" or "fishes" or "cloths" or "sacks" or "tubs" or "rugs" or "tea" or "netline" or "repair" or "handcart" or "chopping" or "flowerpots" or "grain" or "oven" => 225,
        "mill" => 900, "hedge" or "hedge-b" or "wall" or "pillbox" or "chapel" or "haystack" or "glasshouse" => 700, _ => 480 };

    public LandView(Terrain terrain)
    {
        LandPlan plan = terrain.Land.Worked;
        if (plan.Things.Count == 0) return;
        var paints = new Dictionary<string, ShaderMaterial>();
        foreach (var group in plan.Things.GroupBy(t => (t.Shape, X: Mathf.FloorToInt(t.X / Piece), Z: Mathf.FloorToInt(t.Z / Piece))).OrderBy(g => g.Key.Shape).ThenBy(g => g.Key.X).ThenBy(g => g.Key.Z))
        {
            string file = LandShapes.FileOf(group.Key.Shape);
            if (!paints.TryGetValue(file, out ShaderMaterial? paint)) _held.Add(paints[file] = paint = PaintOf(terrain, file));
            Draw(group.Key.Shape, [.. group], paint);
        }
        Hang(plan, terrain);
    }

    private static ShaderMaterial PaintOf(Terrain terrain, string file)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://land.gdshader") };
        paint.SetShaderParameter("colour_map", Ahead.Load<Texture2D>($"res://assets/scenery/{file}_colour.webp"));
        paint.SetShaderParameter("detail_map", Ahead.Load<Texture2D>($"res://assets/scenery/{file}_detail.webp"));
        paint.SetShaderParameter("trails", terrain.Trails.Texture);
        paint.SetShaderParameter("trails_across", terrain.Trails.Across);
        paint.SetShaderParameter("map_size", new Vector2(terrain.Land.MapWide, terrain.Land.MapHigh));
        return paint;
    }

    private void Draw(string shape, LandPlan.Put[] things, ShaderMaterial paint)
    {
        Mesh[] levels = LandShapes.Of(shape);
        Vector3 middle = Vector3.Zero;
        foreach (LandPlan.Put one in things) middle += new Vector3(one.X, one.Y, one.Z) / things.Length;
        var list = new float[things.Length * 20];
        Aabb whole = levels[1].GetAabb().Merge(levels[3].GetAabb()), box = default;
        for (int n = 0; n < things.Length; n++)
        {
            LandPlan.Put one = things[n];
            Basis b = new Basis(Vector3.Up, one.Turn) * new Basis(Vector3.Back, one.Tilt) * Basis.FromScale(Vector3.One * one.Size);
            Vector3 at = new Vector3(one.X, one.Y, one.Z) - middle;
            Aabb mine = new Transform3D(b, at) * whole;
            box = n == 0 ? mine : box.Merge(mine);
            ReadOnlySpan<float> row = [b.X.X, b.Y.X, b.Z.X, at.X, b.X.Y, b.Y.Y, b.Z.Y, at.Y, b.X.Z, b.Y.Z, b.Z.Z, at.Z, 1, 1, 1, 1, one.Shade, one.Floats ? 1 : 0, Flora.Luck(one.X, one.Z, 3), 0];
            row.CopyTo(list.AsSpan(n * 20));
        }
        box = box.Grow(0.5f);
        box = new Aabb(box.Position, box.Size + Vector3.Up * 3); // boats rise with the sea
        float ends = Ends(shape), turn = 120;
        bool alike = ((ArrayMesh)levels[1]).SurfaceGetArrayIndexLen(0) <= ((ArrayMesh)levels[3]).SurfaceGetArrayIndexLen(0) * 1.15f;
        if (ends < turn || alike) Part(levels[1], 0, ends);
        else { Part(levels[1], 0, turn); Part(levels[3], turn, ends); }

        void Part(Mesh mesh, float from, float to)
        {
            Rid group = RenderingServer.MultimeshCreate(), drawn = RenderingServer.InstanceCreate();
            RenderingServer.MultimeshAllocateData(group, things.Length, RenderingServer.MultimeshTransformFormat.Transform3D, true, true);
            RenderingServer.MultimeshSetMesh(group, mesh.GetRid());
            RenderingServer.MultimeshSetBuffer(group, list);
            RenderingServer.InstanceSetBase(drawn, group);
            RenderingServer.InstanceGeometrySetMaterialOverride(drawn, paint.GetRid());
            RenderingServer.InstanceSetTransform(drawn, new Transform3D(Basis.Identity, middle));
            RenderingServer.InstanceSetCustomAabb(drawn, box);
            RenderingServer.InstanceGeometrySetVisibilityRange(drawn, from, to, 0, 0, RenderingServer.VisibilityRangeFadeMode.Disabled);
            RenderingServer.InstanceGeometrySetCastShadowsSetting(drawn, IsHigh(shape) ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off);
            _groups.Add((group, drawn, things.Length, IsLoose(shape), ends < 300 && shape is not ("fence" or "bamboo")));
            if (!_held.Contains(mesh)) _held.Add(mesh);
        }
    }

    /// <summary>The wires from pole to pole: thin bands that turn to the camera, for a whole piece in one shape.</summary>
    private void Hang(LandPlan plan, Terrain terrain)
    {
        if (plan.Wires.Count == 0) return;
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://land_wire.gdshader") };
        paint.SetShaderParameter("trails", terrain.Trails.Texture);
        foreach (var piece in plan.Wires.GroupBy(w => (Mathf.FloorToInt(w.From.X / 256), Mathf.FloorToInt(w.From.Z / 256))))
        {
            Vector3 middle = piece.First().From;
            var places = new List<Vector3>();
            var ways = new List<Vector3>();
            var sides = new List<Vector2>();
            var corners = new List<int>();
            foreach ((Vector3 from, Vector3 to) in piece)
            {
                Vector3 along = to - from, side = along.Cross(Vector3.Up).Normalized();
                foreach (float off in (ReadOnlySpan<float>)[-1.05f, -0.6f, 0.6f, 1.05f])
                    for (int n = 0; n <= 8; n++)
                    {
                        float s = n / 8f;
                        Vector3 at = from + along * s + side * off + Vector3.Down * (4 * s * (1 - s) * along.Length() * 0.035f) - middle;
                        if (n > 0) corners.AddRange([places.Count - 2, places.Count - 1, places.Count, places.Count, places.Count - 1, places.Count + 1]);
                        places.AddRange([at, at]);
                        ways.AddRange([along.Normalized(), along.Normalized()]);
                        sides.AddRange([new Vector2(-1, s), new Vector2(1, s)]);
                    }
            }
            var data = new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex] = places.ToArray();
            data[(int)Mesh.ArrayType.Normal] = ways.ToArray();
            data[(int)Mesh.ArrayType.TexUV] = sides.ToArray();
            data[(int)Mesh.ArrayType.Index] = corners.ToArray();
            var mesh = new ArrayMesh();
            Handed.Surface(mesh, data);
            AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Position = middle, VisibilityRangeEnd = 520, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    public override void _EnterTree()
    {
        Video.Changed += Thin;
        Easing.Thinned += Thin;
        VisibilityChanged += ShowAll;
        foreach (var one in _groups) RenderingServer.InstanceSetScenario(one.Drawn, GetWorld3D().Scenario);
        Thin();
    }

    private void ShowAll()
    {
        bool seen = IsVisibleInTree(), small = seen && Easing.Scenery(Share) > 0.5f;
        foreach (var one in _groups) RenderingServer.InstanceSetVisible(one.Drawn, one.Small ? small : seen);
    }

    public override void _ExitTree()
    {
        Video.Changed -= Thin;
        Easing.Thinned -= Thin;
        VisibilityChanged -= ShowAll;
        foreach (var one in _groups) RenderingServer.InstanceSetScenario(one.Drawn, default);
    }

    public override void _Notification(int what)
    {
        if (what != NotificationPredelete) return;
        foreach (var one in _groups) { RenderingServer.FreeRid(one.Drawn); RenderingServer.FreeRid(one.Group); }
        _groups.Clear();
    }

    private void Thin()
    {
        ShowAll();
        foreach (var one in _groups) if (one.Loose) RenderingServer.MultimeshSetVisibleInstances(one.Group, Mathf.CeilToInt(one.Count * Easing.Scenery(Share)));
    }
}
