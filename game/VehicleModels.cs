using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the vehicles of the big arsenal leave on the battlefield: roads of ice, lines of light, and the trees, rocks and wrecks for which one is taken.</summary>
public partial class VehicleModels : Node3D
{
    private readonly MultiMesh _floes, _lines;
    private readonly MultiMesh[] _props;
    private readonly int[] _nextProp;
    private readonly float[] _sizes;
    private int _nextFloe, _nextLine;

    /// <param name="land">Where it stands. The tree is the one that grows most on this map, so that nobody wonders about a palm in the snow.</param>
    public VehicleModels(Landscape land)
    {
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600));
        _floes = Group(Floe(), new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.30f, Metallic = 0.05f }, false);
        _lines = Group(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 5, Rings = 1, CapTop = false, CapBottom = false }, new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = 3 }, false);
        // The plant that grows most here, in the shape and size in which it stands around: a bush is only taken where there is no tree.
        string tree = Flora.Commonest(land);
        bool low = Flora.IsLow(tree);
        string[] names = [tree, "boulder", "tank-wreck"];
        float[] wanted = [low ? 5 : 8.5f, 6.5f, 8.5f];
        (_props, _sizes, _nextProp) = (new MultiMesh[names.Length], new float[names.Length], new int[names.Length]);
        for (int n = 0; n < names.Length; n++)
        {
            Mesh mesh = n == 0 ? PlantShapes.Of(tree).Mesh(0, 1) : UnitModels.LoadLevels($"res://assets/scenery/{names[n]}.glb")[2];
            _sizes[n] = wanted[n] / mesh.GetAabb().GetLongestAxisSize();
            _props[n] = Group(mesh, n == 0 ? Scenery.LonePaint() : Scenery.Paint(names[n]), true, n == 0);
        }

        MultiMesh Group(Mesh mesh, Material paint, bool shadow, bool plant = false)
        {
            var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = plant, Mesh = mesh, InstanceCount = 8 };
            AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = field });
            return group;
        }
    }

    /// <summary>A plate of ice with seven crooked edges, about 1 m to each side and flat.</summary>
    private static ArrayMesh Floe()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        float[] far = [1.0f, 0.88f, 1.06f, 0.92f, 1.04f, 0.86f, 0.98f];
        Vector3 At(int n, float part, float high) => new(Mathf.Sin(n % 7 * Mathf.Tau / 7) * far[n % 7] * part, high, Mathf.Cos(n % 7 * Mathf.Tau / 7) * far[n % 7] * part);
        for (int n = 0; n < 7; n++)
        {
            Add(new Vector3(0, 1, 0), At(n, 0.9f, 1), At(n + 1, 0.9f, 1), Vector3.Up);
            Vector3 way = (At(n, 1, 0) + At(n + 1, 1, 0)).Normalized() * 0.8f + Vector3.Up * 0.6f;
            Add(At(n, 0.9f, 1), At(n, 1, -1), At(n + 1, 1, -1), way);
            Add(At(n, 0.9f, 1), At(n + 1, 1, -1), At(n + 1, 0.9f, 1), way);
        }
        return shape.Commit();

        void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            // Godot shows the side from which the corners run clockwise.
            if ((b - a).Cross(c - a).Dot(normal) > 0) (b, c) = (c, b);
            foreach (Vector3 point in (Vector3[])[a, b, c]) { shape.SetColor(Colors.White); shape.SetNormal(normal.Normalized()); shape.AddVertex(point); }
        }
    }

    public void Begin()
    {
        (_nextFloe, _nextLine) = (0, 0);
        Array.Clear(_nextProp);
    }

    /// <summary>One cell of a road of ice.</summary>
    /// <param name="left">What is left of it, from 1 to 0. In the last quarter it gets smaller and darker, so that everybody sees that it will not last.</param>
    public void Road(Vector3 place, float left, float swell)
    {
        float thin = Math.Clamp(left * 4, 0, 1), seed = place.X * 0.73f + place.Z * 1.31f, luck = 0.5f + 0.5f * Mathf.Sin(seed * 12.9f), size = Map.CellSize / 1000f * (0.42f + 0.26f * thin) * (0.85f + 0.5f * luck), off = Map.CellSize / 1000f * 0.24f;
        place += new Vector3(Mathf.Sin(seed * 7.7f), 0, Mathf.Cos(seed * 9.1f)) * off; // floes, not a pattern of tiles
        Crowds.MakeRoom(_floes, _nextFloe);
        _floes.SetInstanceTransform(_nextFloe, new Transform3D(new Basis(Vector3.Up, seed) * Basis.FromScale(new Vector3(size, 0.12f, size)), place + Vector3.Up * (0.07f + 0.06f * luck + 0.03f * Mathf.Sin(swell + seed))));
        float light = 0.70f + 0.13f * Mathf.Sin(seed * 5);
        _floes.SetInstanceColor(_nextFloe++, new Color(light * (0.45f + 0.25f * thin), light * (0.68f + 0.16f * thin), light * 0.95f));
    }

    /// <summary>In a film the camera is near, and a line that is made to be seen from above would be a beam.</summary>
    public bool Fine { get; set; }

    /// <summary>A straight line of light.</summary>
    public void Line(Vector3 from, Vector3 to, float thick, Color colour)
    {
        if (Fine) thick *= 0.3f;
        Vector3 way = to - from;
        float length = way.Length();
        if (length < 0.2f) return;
        Vector3 up = way / length, side = up.Cross(Math.Abs(up.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        Crowds.MakeRoom(_lines, _nextLine);
        _lines.SetInstanceTransform(_nextLine, new Transform3D(new Basis(side * thick, way, side.Cross(up) * thick), (from + to) / 2));
        _lines.SetInstanceColor(_nextLine++, colour);
    }

    /// <summary>What stands there instead of a tank. On the flats that is a wreck or a rock, and higher up a tree or a rock.</summary>
    /// <param name="look">A number that stays the same as long as it stands there.</param>
    /// <param name="wet">The sea comes here at Flood.</param>
    public void Prop(Vector3 place, float heading, int look, bool wet)
    {
        int which = wet ? look % 2 + 1 : look % 3 == 0 ? 1 : 0;
        Crowds.MakeRoom(_props[which], _nextProp[which]);
        _props[which].SetInstanceTransform(_nextProp[which], new Transform3D(new Basis(Vector3.Up, heading) * Basis.FromScale(Vector3.One * _sizes[which]), place + Vector3.Down * 0.15f));
        if (which == 0) _props[0].SetInstanceCustomData(_nextProp[0], new Color(1, 0, 0.5f, 0)); // the tone of a plant: see plant.gdshader
        _props[which].SetInstanceColor(_nextProp[which]++, which == 0 ? Colors.White : new Color(1, 0, 0));
    }

    public void End()
    {
        // Always one of each, or the first would hold up a frame. With nothing to show it is too small to see.
        var nothing = new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50);
        Close(_floes, _nextFloe);
        Close(_lines, _nextLine);
        for (int n = 0; n < _props.Length; n++) Close(_props[n], _nextProp[n]);

        void Close(MultiMesh group, int count)
        {
            if (count == 0) { group.SetInstanceTransform(0, nothing); group.SetInstanceColor(0, Colors.Black); count = 1; }
            group.VisibleInstanceCount = count;
        }
    }
}
