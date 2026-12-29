using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The world under the surface, for a camera that goes down: the lower side of the sea, the colour of the water, shafts of light and what floats in it.
/// Nothing of it is there while no camera is near the water, so a battle pays nothing. See docs/under-sea.md.
/// </summary>
public sealed partial class DiveView : Node3D
{
    private readonly Terrain _terrain;
    private readonly ShaderMaterial _below = Made("under_sea", 0), _dim = Made("dive_dim", 100), _light = Made("dive_light", 101), _flakes = Made("drift", 102), _foam = Made("bubbles", 103);
    public Bubbles Bubbles { get; }
    public SeaMachines Machines { get; } = new();
    private readonly MeshInstance3D _sheet;
    /// <summary>How the water of a map looks: what a metre of it takes of the light, what it shines below and above, and how soon it hides things.</summary>
    private readonly record struct Water(Vector3 Takes, Color Deep, Color High, float Thick);
    private readonly Water _water;

    private static ShaderMaterial Made(string name, int order) => new() { Shader = GD.Load<Shader>($"res://{name}.gdshader"), RenderPriority = order };

    private static Water Of(SeaClimate climate) => climate switch
    {
        SeaClimate.Reef => new(new(0.060f, 0.016f, 0.012f), new("06384f"), new("2fa3ad"), 0.026f),
        SeaClimate.Desert => new(new(0.058f, 0.017f, 0.013f), new("07405a"), new("36aab4"), 0.026f),
        SeaClimate.Delta => new(new(0.075f, 0.035f, 0.060f), new("16301f"), new("7f9450"), 0.050f),
        SeaClimate.Fire => new(new(0.080f, 0.027f, 0.022f), new("08222e"), new("36808c"), 0.036f),
        SeaClimate.Cold => new(new(0.080f, 0.026f, 0.024f), new("072a34"), new("3f8d8a"), 0.034f),
        _ => new(new(0.078f, 0.026f, 0.030f), new("0a2f30"), new("4a9484"), 0.038f),
    };

    public DiveView(Terrain terrain, float reach)
    {
        _reach = reach;
        _terrain = terrain;
        _water = terrain.Land.Id == "armoury" ? new(new(0.062f, 0.018f, 0.013f), new("05304a"), new("2f93ab"), 0.024f) : Of(SeaFloor.ClimateOf(terrain.Land.Id)); // no text
        Visible = false;
        terrain.Teach(_below);
        terrain.TeachTrails(_below);
        _below.Tell("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
        _below.Tell("waves", GD.Load<CompressedTexture2DArray>("res://assets/terrain/waves.webp"));
        AddChild(_sheet = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(360, 360), SubdivideWidth = 120, SubdivideDepth = 120 }, MaterialOverride = _below, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 50 });
        foreach (ShaderMaterial paint in (ReadOnlySpan<ShaderMaterial>)[_dim, _light])
        {
            paint.Tell("takes", _water.Takes);
            AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16384, SortingOffset = -10000 });
        }
        _light.Tell("thick", _water.Thick);
        _foam.Tell("thick", _water.Thick);
        _foam.Tell("takes", _water.Takes);
        AddChild(Bubbles = new Bubbles(_foam));
        AddChild(Machines);
        const int many = 1400;
        var dice = new Random(5);
        var flakes = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2) }, InstanceCount = many };
        for (int n = 0; n < many; n++)
        {
            flakes.SetInstanceTransform(n, new Transform3D(Basis.Identity, new Vector3(dice.NextSingle(), dice.NextSingle(), dice.NextSingle()) * 22));
            flakes.SetInstanceCustomData(n, new Color(dice.NextSingle(), 0, 0));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = flakes, MaterialOverride = _flakes, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16384 });
    }

    /// <summary>The camera is so near to the water that a part of the picture may be under it.</summary>
    public bool Near { get; private set; }
    private const float Reach = 170;
    private readonly float _reach;
    /// <summary>The eye itself is under water.</summary>
    public bool Under { get; private set; }

    /// <param name="allowed">A photo, a film or a scene. In a running battle the camera never goes down.</param>
    public void Show(Camera3D camera, float level, bool allowed, double time)
    {
        Vector3 eye = camera.GlobalPosition;
        const float sheet = 0.05f; // m over the level of the rules
        bool near = allowed && eye.Y < level + 0.9f;
        Under = near && eye.Y < level + sheet;
        // Behind 170 m there is only blue: nothing of the rest of the map is drawn.
        float reach = Under ? Reach : _reach;
        if (camera.Far != reach) camera.Far = reach;
        if (near != Near || near)
        {
            Near = near;
            float line = near ? level + sheet : -1000;
            _terrain.Dive(line, Under);
            foreach (ShaderMaterial paint in (ReadOnlySpan<ShaderMaterial>)[_below, _dim, _light]) paint.Tell("lens_level", line);
        }
        Visible = near;
        if (!near) return;
        _sheet.Position = new Vector3(Mathf.Floor(eye.X / 3) * 3, 0, Mathf.Floor(eye.Z / 3) * 3);
        (Vector3 way, Color sun, Color top, Color far) = _terrain.LightOfDive();
        // Water bends the light down.
        var flat = new Vector3(way.X, 0, way.Z) / 1.33f;
        Vector3 wet = (flat + Vector3.Up * Mathf.Sqrt(Math.Max(0.1f, 1 - flat.LengthSquared()))).Normalized();
        float day = Mathf.Clamp((top.G + far.G) * 1.15f, 0.03f, 1.1f);
        Color deep = _water.Deep.SrgbToLinear() * day, high = _water.High.SrgbToLinear() * day;
        foreach (ShaderMaterial paint in (ReadOnlySpan<ShaderMaterial>)[_below, _dim, _light, _flakes]) paint.Tell("flow", _terrain.Flow);
        _foam.Tell("flow", time);
        foreach (ShaderMaterial paint in (ReadOnlySpan<ShaderMaterial>)[_dim, _light]) { paint.Tell("sun_way", wet); paint.Tell("sun_light", Three(sun)); }
        _below.Tell("sun_way", way);
        _below.Tell("sun_light", Three(sun));
        _below.Tell("sky_top", Three(top));
        _below.Tell("sky_far", Three(far));
        _below.Tell("deep_light", Three(deep.Lerp(high, 0.18f)));
        _light.Tell("deep_light", Three(deep));
        _light.Tell("high_light", Three(high));
        Bubbles.Shine(time);
        _foam.Tell("level", level);
        _foam.Tell("light", Three(high.Lerp(far, 0.35f)));
        _foam.Tell("sun_light", Three(sun));
        _flakes.Tell("level", level);
        _flakes.Tell("light", Three(high * 1.5f + sun * 0.10f));
        static Vector3 Three(Color c) => new(c.R, c.G, c.B);
    }
}
