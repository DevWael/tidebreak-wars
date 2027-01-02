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
    /// <summary>Trees, rocks and houses, or null in a bare picture.</summary>
    public Scenery? Scenery { get; private set; }
    /// <summary>Grass and flowers around the place that the player looks at.</summary>
    public Undergrowth? Undergrowth { get; private set; }
    public GroundPages Pages { get; }
    /// <summary>How much of the sky each place sees, and what light walls and cliffs throw back.</summary>
    public GroundLight Around { get; }
    public Landscape Land { get; }
    public Trails Trails { get; }
    /// <summary>For the speed test: what draws the ground and the sea.</summary>
    public ShaderMaterial GroundPaint => _ground;
    public ShaderMaterial SeaPaint => _water;
    public MeshInstance3D Sea => _surface;
    public DirectionalLight3D Sun => _sun;
    /// <summary>For the speed test: the water stands this high, whatever the time is.</summary>
    public float? HeldLevel { get; set; }

    /// <summary>The tide of the match.</summary>
    public readonly SeaClock Tides;

    public Terrain(Map map)
    {
        Tides = map.Clock;
        Land = Landscape.Of(map);
        if ((Land.MapWide, Land.MapHigh) != (map.Wide * 2, map.High * 2)) throw new FormatException($"maps/{map.Plan.Id}.view and the map of the rules have different sizes");
        Trails = new Trails(Land);
        _field = SeaField.Of(Land);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_map"), GD.Load<Texture2D>("res://assets/terrain/clouds.webp"));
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
            Compositor = new Compositor { CompositorEffects = [_paper] },
            Environment = _air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, BackgroundColor = new Color(look.SkyHorizon),
                Sky = new Sky
                {
                    RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Quality,
                    SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(look.SkyTop), SkyHorizonColor = new Color(look.SkyHorizon), GroundBottomColor = new Color("5b6a62"), GroundHorizonColor = new Color(look.SkyHorizon), SkyEnergyMultiplier = 1 },
                },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
                AdjustmentEnabled = true, AdjustmentSaturation = look.Saturation, AdjustmentContrast = 1.04f,
                GlowIntensity = 0.5f, GlowBloom = 0.02f, GlowHdrThreshold = 1.15f,
                SsaoRadius = 2.2f, SsaoIntensity = 2.2f, SsaoPower = 1.4f,
            },
        });
        // The simple renderer has no light from the sky in the shadows, so there it gets one colour.
        if (Telling.Renderer == "gl_compatibility")
        {
            (_air.AmbientLightSource, _air.AmbientLightColor, _air.AmbientLightEnergy) = (Godot.Environment.AmbientSource.Color, new Color("d2d8d2"), 1.5f);
            _sun.LightEnergy = 1.6f;
        }
        LoadClock.Of("ground: triangles", AddGround);
        LoadClock.Of("ground: pictures", SetTextures);
        // The sea reaches further than the ground, to beyond what the camera can see.
        AddChild(_surface = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(Land.MapWide + 2360, Land.MapHigh + 2424), Material = _water }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (!Telling.Began("--bare")) AddChild(Scenery = LoadClock.Of("trees, rocks and houses", () => new Scenery(Land, LifeView.Lives(map))));
        if (Scenery != null) AddChild(LoadClock.Of("fields and small things", () => new LandView(this)));
        AddChild(Pages = new GroundPages(this, _ground));
        AddChild(Around = LoadClock.Of("light from around", () => new GroundLight(Land, Scenery, Mathf.DegToRad(look.Sun?[1] ?? -92))));
        if (Scenery != null)
        {
            Scenery.Collapsed += Around.Falls;
            Scenery.Thinned += Around.Thins;
            AddChild(Undergrowth = new Undergrowth(this));
        }
    }

    public override void _EnterTree()
    {
        _newest = this;
        Video.Changed += SetQuality;
        Hdr.Changed += SetTone;
        SetTone();
        SetQuality();
        RenderingServer.FramePreDraw += LeaveOutSky;
    }

    private static Terrain? _newest;    // after a jump in a replay the new battle comes before the old one goes
    /// <summary>The shadows of clouds as all paint has them now: buildings and units have them on the map of the war too.</summary>
    internal static Vector4 LaidClouds { get; private set; }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= LeaveOutSky;
        Video.Changed -= SetQuality;
        Hdr.Changed -= SetTone;
        Hdr.Calm(false);
        if (_newest != this) return;
        _newest = null;
        LayClouds(default); // or what stands on the map of the war would be in the shadow of a cloud of the last battle
    }

    private static void LayClouds(Vector4 clouds) => RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_shade"), LaidClouds = clouds);

    private void SetQuality()
    {
        _air.GlowEnabled = Video.Has(Setting.Glow);
        _air.SsaoEnabled = Video.Has(Setting.Shade);
        _air.AdjustmentBrightness = Video.BrightnessScale;
        _sun.ShadowEnabled = Video.Has(Setting.Shadows);
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water]) part.Tell("full", Video.Has(Setting.Water));
    }

    /// <param name="tick">Decides how far the sand has dried.</param>
    /// <param name="zoom">How far away the camera is; the shadows are kept sharp for that distance.</param>
    public void Show(float level, float tick, float preview, float warning, float zoom)
    {
        level = HeldLevel ?? level;
        _surface.Position = new Vector3(Land.MapWide / 2f, level + 0.27f, Land.MapHigh / 2f);
        float cycle = Tides.Still ? Tides.At(0) : (Tides.From + tick - Tides.HeldUntil((int)tick)) / Tides.Slower % Tide.Cycle, falling = Tide.Cycle - Tide.FallingAt;
        float damp = Tides.Still ? 0 : cycle < Tide.RisingAt ? 1.9f * Mathf.Exp(-cycle / (22f * Tide.TicksPerSecond)) : cycle > Tide.FallingAt ? 1.9f * (cycle - Tide.FallingAt) / falling : 0;
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water])
        {
            part.Tell("level", level);
            part.Tell("preview", Telling.Began("--stripes") ? 1 : preview);
        }
        // The waves have a time of their own. It is the usual one, only that it can stand still.
        double passed = GetProcessDeltaTime(); // not the clock of the computer: a film that is written picture by picture needs longer than it lasts
        _flow = (_flow + passed * (1 - _held)) % 3600;
        ShowSea(level, tick, Math.Min(passed, 1));
        _ground.Tell("wet_line", level + 0.12f + damp + Swept * Fresh);
        _ground.Tell("swept", Swept);
        _ground.Tell("fresh", Fresh);
        _ground.Tell("run_up", RunUp);
        // Colour and pools last longer than the wet of the rules, for the eye.
        const float most = 2.65f, rest = 0.55f; // nothing is left when the sea turns, so nothing jumps
        float slowly = Tides.Still ? 0.25f : cycle < Tide.RisingAt ? Math.Max(0, (most + rest) * Mathf.Exp(-cycle / (85f * Tide.TicksPerSecond)) - rest) : cycle > Tide.FallingAt ? most * (cycle - Tide.FallingAt) / falling : 0;
        _ground.Tell("damp_line", level + 0.12f + slowly);
        _ground.Tell("high_water", Tides.Still ? level + 0.1f : Tide.FloodLevel / 1000f);
        _ground.Tell("warning", warning);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("sea_line"), new Vector2(level, level + 0.12f + damp));
        if (Land.Ice != null) _water.Tell("loose", Loose(cycle));
        ReachOfShadows(zoom);
    }

    /// <summary>The light in bad weather: less sun and softer shadows, and more of the sky.</summary>
    /// <param name="share">How much of the sun is gone, 0 to 1.</param>
    /// <param name="flash">Lightning, 0 to 1.</param>
    public void Darken(float share, Color sun, float colour, float flash)
    {
        _asked = (share, sun, colour, flash);
        if (_gloom > 0) (share, sun) = (1 - (1 - share) * (1 - 0.42f * _gloom), sun.Lerp(new Color("ff9a5c"), 0.75f * _gloom));
        (_overcast, _flash) = (share, flash);
        bool simple = Telling.Renderer == "gl_compatibility";
        if (!Hour.IsDay) share *= 0.6f; // it is dark enough
        _sun.LightEnergy = (simple ? 1.6f / Land.Air.SunEnergy : 1) * Hour.Sun * (1 - share) + (simple ? 1.6f : Land.Air.SunEnergy) * 1.3f * flash;
        _sun.LightColor = Hour.Colour.Lerp(Hour.IsDay ? sun : Hour.Colour.Lerp(sun, 0.3f), Math.Min(1, share * 2)).Lerp(new Color("cfe0ff"), Math.Min(1, flash));
        _sunNow = _sun.LightColor;
        // What comes back from walls and cliffs. On flat ground the sun gives as much as it stands high.
        Around?.Shine(_sun.LightColor.SrgbToLinear() * _sun.LightEnergy * Math.Max(0, _sun.GlobalBasis.Z.Y), _sun.Rotation.Y);
        _sun.ShadowOpacity = 1 - 0.45f * share;
        _air.AmbientLightEnergy = (simple ? 1.5f : Fill) * PhotoFill * (Hour.Sky * (1 + (Hour.IsDay ? 0.12f : 0.60f) * share) /* a storm at night is no black hole */ + 0.7f * flash);
        _air.AdjustmentSaturation = Land.Air.Saturation * Hour.Saturation * colour * _tint;
        DressSky(); // only for a photo
    }

    private (float Share, Color Sun, float Colour, float Flash) _asked = (0, Colors.White, 1, 0);
    private float _gloom;

    /// <summary>The ash of a volcano hangs in the sky: the sun is a red disc.</summary>
    /// <param name="gloom">0 to 1.</param>
    public void Overcast(float gloom)
    {
        if (Math.Abs(gloom - _gloom) < 0.002f && (gloom > 0) == (_gloom > 0)) return;
        _gloom = gloom;
        Darken(_asked.Share, _asked.Sun, _asked.Colour, _asked.Flash);
    }

    private const float Fill = 1.45f; // how much light the sky gives into the shadows: one cool colour for all of them, and never black

    private double _flow;
    private float _held;

    /// <summary>Somebody holds the sea: its waves stop, and a light runs over it from a place outwards.</summary>
    /// <param name="amount">From 0, the sea moves, to 1.</param>
    /// <param name="reach">How far the light has come, in m.</param>
    public void Hold(float amount, Vector3 from, float reach)
    {
        _held = amount;
        _water.Tell("held", amount);
        _water.Tell("held_from", new Vector3(from.X, from.Z, reach));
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
        paint.Tell("shape_map", _shapes!);
        paint.Tell("world", new Vector4(-Landscape.Beyond, -Landscape.Beyond, Land.Wide, Land.High));
    }

    /// <summary>What <see cref="Undergrowth"/> must know of the ground to grow on it.</summary>
    public void TeachGround(ShaderMaterial paint)
    {
        Teach(paint);
        paint.Tell("land_colour", Land.ColourPicture());
        for (int n = 0; n < 2; n++) paint.Tell($"share_{n}", Land.SharePictures()[n]);
        paint.Tell("trails", Trails.Texture);
        paint.Tell("trails_across", Trails.Across);
        paint.Tell("map_size", new Vector2(Land.MapWide, Land.MapHigh));
    }

    private void SetTextures()
    {
        int wide = Land.Wide, high = Land.High;
        Texture2D shapes = _shapes = Land.ShapePicture();
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _water])
        {
            part.Tell("shape_map", shapes);
            part.Tell("trails", Trails.Texture);
            part.Tell("trails_across", Trails.Across);
            part.Tell("world", new Vector4(-Landscape.Beyond, -Landscape.Beyond, wide, high));
            part.Tell("map_size", new Vector2(Land.MapWide, Land.MapHigh));
        }
        _ground.Tell("foam_map", Ahead.Load<Texture2D>("res://assets/terrain/sea_light.webp")); // the light on the floor of the sea is all that it takes from there
        _ground.Tell("land_colour", Land.ColourPicture());
        _ground.Tell("form_map", Land.FormPicture());
        for (int n = 0; n < 2; n++) _ground.Tell($"share_{n}", Land.SharePictures()[n]);
        _ground.Tell("palette", Land.Palette.Select(p => p == 255 ? -1 : p).ToArray());
        _ground.Tell("colour_layers", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/ground_colour.webp"));
        _ground.Tell("detail_layers", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/ground_detail.webp"));
        float[] tint = Land.Air.Water ?? [1, 1, 1];
        _water.Tell("tint", new Vector3(tint[0], tint[1], tint[2]));
        RenderingServer.GlobalShaderParameterSet(Telling.Name("snow_cover"), Land.Air.Snow);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("dust_cover"), Land.Id switch { "salt-coast" => 0.60f, "nile-delta" => 0.42f, _ => 0f }); // the dust of the desert on roofs
        if (Land.Ice != null)
        {
            _water.Tell("freezes", true);
            _water.Tell("ice_map", Handed.Texture(Image.CreateFromData(wide, high, false, Image.Format.R8, Land.Ice)));
            _water.Tell("floes", Ahead.Load<Texture2D>("res://assets/terrain/floes.webp"));
        }
        TeachWaves(_water);
    }

    private void AddGround()
    {
        Landscape.GroundMeshes ground = Land.Meshes();
        int triangles = 0;
        foreach (ArrayMesh mesh in ground.Seen) triangles += Add(mesh, GeometryInstance3D.ShadowCastingSetting.Off);
        foreach (ArrayMesh mesh in ground.Dark) Add(mesh, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        if (Telling.Began("--times")) GD.Print($"ground: {triangles} triangles, {ground.Coarser:F2} times coarser, its shadow {ground.CoarserShadow:F2}");

        int Add(ArrayMesh mesh, GeometryInstance3D.ShadowCastingSetting shadow)
        {
            AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _ground, CastShadow = shadow }); // the next match on this map has the same meshes
            return mesh.SurfaceGetArrayIndexLen(0) / 3;
        }
    }
}
