using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The light, the ground, the sea and the scenery.</summary>
public partial class Terrain : Node3D
{
    private readonly ShaderMaterial _ground = new() { Shader = GD.Load<Shader>("res://ground.gdshader") };
    private readonly ShaderMaterial _water = new() { Shader = GD.Load<Shader>("res://water.gdshader") };
    private readonly DirectionalLight3D _sun;
    private readonly Godot.Environment _air;
    private readonly MeshInstance3D _surface;
    public Landscape Land { get; }
    public Trails Trails { get; }
    /// <summary>For the speed test: what draws the ground and the sea.</summary>
    public ShaderMaterial GroundPaint => _ground;
    public ShaderMaterial SeaPaint => _water;
    public MeshInstance3D Sea => _surface;
    public DirectionalLight3D Sun => _sun;
    /// <summary>For the speed test: the water stands this high, whatever the time is.</summary>
    public float? HeldLevel { get; set; }

    public Terrain(Map map)
    {
        Land = Landscape.Of(map);
        Trails = new Trails(Land);
        Air look = Land.Air;
        // The sun is a point: with LightAngularDistance, Godot looks 24 to 48 times into the shadows for every point of the ground,
        // and again for the water over it, for a soft edge of a few centimetres.
        AddChild(_sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(look.Sun?[0] ?? -44, look.Sun?[1] ?? -92, 0), LightColor = new Color(look.SunColour), LightEnergy = look.SunEnergy, ShadowEnabled = true, ShadowBlur = 1.2f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.95f, ShadowNormalBias = 1.5f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = _air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky
                {
                    RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Quality,
                    SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(look.SkyTop), SkyHorizonColor = new Color(look.SkyHorizon), GroundBottomColor = new Color("5b6a62"), GroundHorizonColor = new Color(look.SkyHorizon), SkyEnergyMultiplier = 1 },
                },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
                TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = look.Exposure, TonemapWhite = 6,
                AdjustmentEnabled = true, AdjustmentSaturation = look.Saturation, AdjustmentContrast = 1.04f,
                GlowIntensity = 0.5f, GlowBloom = 0.02f, GlowHdrThreshold = 1.15f,
                SsaoRadius = 2.2f, SsaoIntensity = 2.2f, SsaoPower = 1.4f,
            },
        });
        // The simple renderer has no light from the sky in the shadows, so there it gets one colour.
        if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
        {
            (_air.AmbientLightSource, _air.AmbientLightColor, _air.AmbientLightEnergy) = (Godot.Environment.AmbientSource.Color, new Color("d2d8d2"), 1.5f);
            _sun.LightEnergy = 1.6f;
        }
        AddGround();
        SetTextures();
        // The sea reaches further than the ground, to beyond what the camera can see.
        AddChild(_surface = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(3000, 3000), Material = _water }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (!OS.GetCmdlineUserArgs().Contains("--bare")) AddChild(new Scenery(Land));
    }

    public override void _EnterTree()
    {
        Video.Changed += SetQuality;
        SetQuality();
    }

    public override void _ExitTree() => Video.Changed -= SetQuality;

    private void SetQuality()
    {
        _air.GlowEnabled = Video.Has(Setting.Glow);
        _air.SsaoEnabled = Video.Has(Setting.Shade);
        _air.AdjustmentBrightness = Video.BrightnessScale;
        _sun.ShadowEnabled = Video.Has(Setting.Shadows);
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water]) part.SetShaderParameter("full", Video.Has(Setting.Water));
    }

    /// <param name="tick">Decides how far the sand has dried.</param>
    /// <param name="zoom">How far away the camera is; the shadows are kept sharp for that distance.</param>
    public void Show(float level, float tick, float preview, float warning, float zoom)
    {
        level = HeldLevel ?? level;
        _surface.Position = new Vector3(Map.Width, level, Map.Height);
        float cycle = tick % Tide.Cycle, falling = Tide.Cycle - Tide.FallingAt;
        float damp = cycle < Tide.RisingAt ? 1.9f * Mathf.Exp(-cycle / (22f * Tide.TicksPerSecond)) : cycle > Tide.FallingAt ? 1.9f * (cycle - Tide.FallingAt) / falling : 0;
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water])
        {
            part.SetShaderParameter("level", level);
            part.SetShaderParameter("preview", OS.GetCmdlineUserArgs().Contains("--stripes") ? 1 : preview);
        }
        _ground.SetShaderParameter("wet_line", level + 0.12f + damp);
        _ground.SetShaderParameter("warning", warning);
        if (Land.Ice != null) _water.SetShaderParameter("loose", Loose(cycle));
        _sun.DirectionalShadowMaxDistance = zoom * 2.3f;
        _sun.DirectionalShadowSplit1 = 0.55f;
    }

    /// <summary>How far the ice has come apart: 0 while it carries tanks, 1 when only drifting floes are left.</summary>
    private static float Loose(float cycle)
    {
        const float second = Tide.TicksPerSecond;
        if (cycle < Tide.RisingAt) return 0;
        if (cycle < Map.IceBreaks) return 0.12f * (cycle - Tide.RisingAt) / (Map.IceBreaks - Tide.RisingAt); // it cracks: get off
        if (cycle < Tide.FallingAt) return Mathf.Lerp(0.30f, 1, Mathf.SmoothStep(0, 45 * second, cycle - Map.IceBreaks));
        return Mathf.SmoothStep(Tide.Cycle, Tide.Cycle - 35 * second, cycle);
    }

    private Texture2D? _shapes;

    /// <summary>Gives another shader the height of the ground, so that something can lie on it.</summary>
    public void Teach(ShaderMaterial paint)
    {
        paint.SetShaderParameter("shape_map", _shapes!);
        paint.SetShaderParameter("world", new Vector4(-Landscape.Beyond, -Landscape.Beyond, Landscape.Wide, Landscape.High));
    }

    private void SetTextures()
    {
        const int wide = Landscape.Wide, high = Landscape.High;
        byte[] shape = System.Runtime.InteropServices.MemoryMarshal.AsBytes(Land.Shape.AsSpan()).ToArray();
        Texture2D shapes = _shapes = ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.Rgh, shape));
        var colour = new Image();
        colour.LoadWebpFromBuffer(Land.Colour);
        colour.GenerateMipmaps();
        var foam = GD.Load<Texture2D>("res://assets/terrain/foam.webp");
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water])
        {
            part.SetShaderParameter("shape_map", shapes);
            part.SetShaderParameter("trails", Trails.Texture);
            part.SetShaderParameter("foam_map", foam);
            part.SetShaderParameter("world", new Vector4(-Landscape.Beyond, -Landscape.Beyond, wide, high));
            part.SetShaderParameter("map_size", new Vector2(Landscape.MapWide, Landscape.MapHigh));
        }
        _ground.SetShaderParameter("land_colour", ImageTexture.CreateFromImage(colour));
        _ground.SetShaderParameter("shade_map", ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.R8, Land.Shade)));
        for (int n = 0; n < 2; n++) _ground.SetShaderParameter($"share_{n}", ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.Rgba8, Land.Share[n])));
        _ground.SetShaderParameter("palette", Land.Palette.Select(p => p == 255 ? -1 : p).ToArray());
        _ground.SetShaderParameter("colour_layers", GD.Load<CompressedTexture2DArray>("res://assets/terrain/ground_colour.webp"));
        _ground.SetShaderParameter("detail_layers", GD.Load<CompressedTexture2DArray>("res://assets/terrain/ground_detail.webp"));
        float[] tint = Land.Air.Water ?? [1, 1, 1];
        _water.SetShaderParameter("tint", new Vector3(tint[0], tint[1], tint[2]));
        RenderingServer.GlobalShaderParameterSet("snow_cover", Land.Air.Snow);
        if (Land.Ice != null)
        {
            _water.SetShaderParameter("freezes", true);
            _water.SetShaderParameter("ice_map", ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.R8, Land.Ice)));
            _water.SetShaderParameter("floes", GD.Load<Texture2D>("res://assets/terrain/floes.webp"));
        }
        _water.SetShaderParameter("to_sun", Basis.FromEuler(_sun.Rotation).Z);
        _water.SetShaderParameter("waves", GD.Load<CompressedTexture2DArray>("res://assets/terrain/waves.webp"));
    }

    // One point for each metre on the map, fewer outside. Pieces, so that the graphics card can skip what is not in view.
    private void AddGround()
    {
        float[] across = Lines(Landscape.MapWide), along = Lines(Landscape.MapHigh);
        const int piece = 64;
        for (int top = 0; top < along.Length - 1; top += piece)
            for (int left = 0; left < across.Length - 1; left += piece)
            {
                float[] wide = across[left..Math.Min(left + piece + 1, across.Length)], high = along[top..Math.Min(top + piece + 1, along.Length)];
                AddPiece(wide, high, GeometryInstance3D.ShadowCastingSetting.Off);
                // A coarser ground, a little lower, is enough to throw the shadows of the cliffs.
                AddPiece(EveryThird(wide), EveryThird(high), GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
            }
    }

    private static float[] Lines(int size)
    {
        var outside = new List<float>();
        for (float at = 1, step = 1; at < Landscape.Beyond - 1; at += step)
        {
            outside.Add(at);
            if (at > 24) step = Math.Min(step * 1.06f, 5);
        }
        return [.. outside.Select(at => -at).Reverse(), .. Enumerable.Range(0, size + 1).Select(at => (float)at), .. outside.Select(at => size + at)];
    }

    private static float[] EveryThird(float[] lines) => [.. lines.Where((_, n) => n % 3 == 0 || n == lines.Length - 1)];

    private void AddPiece(float[] across, float[] along, GeometryInstance3D.ShadowCastingSetting shadow)
    {
        int wide = across.Length, high = along.Length;
        Vector3[] points = new Vector3[wide * high], normals = new Vector3[wide * high];
        var tangents = new float[wide * high * 4];
        for (int row = 0; row < high; row++)
            for (int column = 0; column < wide; column++)
            {
                int at = row * wide + column;
                points[at] = new Vector3(across[column], Land.HeightAt(across[column], along[row]), along[row]);
                Vector3 normal = normals[at] = Land.NormalAt(across[column], along[row]), tangent = new Vector3(normal.Y, -normal.X, 0).Normalized();
                (tangents[at * 4], tangents[at * 4 + 1], tangents[at * 4 + 3]) = (tangent.X, tangent.Y, 1);
            }
        var corners = new int[(wide - 1) * (high - 1) * 6];
        int next = 0;
        for (int row = 0; row < high - 1; row++)
            for (int column = 0; column < wide - 1; column++)
            {
                int at = row * wide + column;
                foreach (int corner in (ReadOnlySpan<int>)[at, at + 1, at + wide, at + 1, at + wide + 1, at + wide]) corners[next++] = corner;
            }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points;
        data[(int)Mesh.ArrayType.Normal] = normals;
        data[(int)Mesh.ArrayType.Tangent] = tangents;
        data[(int)Mesh.ArrayType.TexUV] = points.Select(p => new Vector2(p.X, p.Z)).ToArray();
        data[(int)Mesh.ArrayType.Index] = corners;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        mesh.SurfaceSetMaterial(0, _ground);
        AddChild(new MeshInstance3D { Mesh = mesh, CastShadow = shadow, Position = Vector3.Down * (shadow == GeometryInstance3D.ShadowCastingSetting.Off ? 0 : 0.25f) });
    }
}
