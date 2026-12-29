using Godot;

namespace TidebreakWars.Game;

// The light of the photo mode: from near the ground one looks at the horizon, so there is a sky with clouds and haze before it, and the player
// turns the sun. All of it goes away again: see BeginPhoto and EndPhoto.
public partial class Terrain
{
    private Action? _undoPhoto;
    private (Color, Color, float, float) _photoSky;
    private float _skyBefore;
    private static Texture2D? _dome; // made by tools/make_photo_sky.py
    /// <summary>The hour that the player has chosen, 0 to 24, or null for that of the match.</summary>
    public float? PhotoHour { get; set; }

    /// <summary>How dark it is at an hour, as NightView counts it: 0 by day, 0.5 while the sun sets, 1 at night.</summary>
    public static float DarkAt(float hour) => hour < 12
        ? hour < 5.6f ? Mathf.Lerp(1, 0.5f, Mathf.Clamp((hour - 4.4f) / 1.2f, 0, 1)) : Mathf.Lerp(0.5f, 0, Mathf.Clamp((hour - 5.6f) / 1.1f, 0, 1))
        : hour < 19.4f ? Mathf.Lerp(0, 0.5f, Mathf.Clamp((hour - 18.3f) / 1.1f, 0, 1)) : Mathf.Lerp(0.5f, 1, Mathf.Clamp((hour - 19.4f) / 1.2f, 0, 1));

    public void BeginPhoto()
    {
        var sky = (ProceduralSkyMaterial)_air.Sky.SkyMaterial;
        (Color, Color, Color, Color, float, Texture2D?, Color) old = (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor, sky.SkyCurve, sky.SkyCover, sky.SkyCoverModulate);
        (bool, Color, float, float, float, float) fog = (_air.FogEnabled, _air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective);
        (Vector3 turn, float shine, float share, Color ambient, float back, bool own, HourLight? hour) = (_sun.RotationDegrees, _sun.LightSpecular, _air.AmbientLightSkyContribution, _air.AmbientLightColor, _air.BackgroundEnergyMultiplier, OwnLight, _hour);
        _undoPhoto = () =>
        {
            (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor, sky.SkyCurve, sky.SkyCover, sky.SkyCoverModulate) = old;
            (_air.FogEnabled, _air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective) = fog;
            (_sun.RotationDegrees, _sun.LightSpecular, _air.AmbientLightSkyContribution, _air.AmbientLightColor, _air.BackgroundEnergyMultiplier, OwnLight, _hour) = (turn, shine, share, ambient, back, own, hour);
            Darken(0, Colors.White, 1, 0); // the weather, if there is any, takes its part in the next picture
            _mornings = float.NaN;
        };
        sky.SkyCurve = 0.06f;
        sky.SkyCover = _dome ??= GD.Load<Texture2D>("res://assets/photo/sky.webp");
        (_air.FogEnabled, _air.FogDensity, _air.FogSkyAffect) = (true, 0.0011f, 0);
        _photoSky = default;
        DressSky();
        SetTone();
    }

    public void EndPhoto()
    {
        _stars?.QueueFree();
        _moon?.QueueFree();
        (_stars, _moon) = (null, null);
        PhotoHour = null;
        Action? undo = _undoPhoto;
        _undoPhoto = null;
        undo?.Invoke();
        SetLook(null);
        SetTone();
    }

    /// <summary>The sun goes its way over the map, and at night the moon does, low enough to be in a picture.</summary>
    private void PhotoSun(float hour)
    {
        if (DarkAt(hour) > 0.72f)
        {
            float gone = (hour + 12) % 24 / 24 - 0.5f; // 0 at midnight
            _sun.RotationDegrees = new Vector3(-(12 + 20 * Mathf.Cos(gone * 7)), (Land.Air.Sun?[1] ?? -92) + 128 + gone * 24 * 14, 0);
            return;
        }
        float high = Math.Max(9, 60 * Mathf.Sin(Mathf.Pi * Mathf.Clamp((hour - 5.4f) / 14.2f, 0, 1))), low = Mathf.SmoothStep(34, 10, high), yaw = Land.Air.Sun?[1] ?? -92;
        _sun.RotationDegrees = new Vector3(-high, yaw + (hour - 12.5f) * 11, 0);
        _sun.LightSpecular = Mathf.Lerp(0.5f, 0.2f, low); // from low above the ground wet grass would shine like a mirror
        HourLight now = Hour;
        Color gold = Evening.Lerp(new Color("ff8b4c"), Mathf.SmoothStep(16, 9, high)); // the last light before the sun goes
        if (DarkAt(hour) > 0) { _hour = now with { Colour = now.Colour.Lerp(gold, 0.92f * low) }; return; } // how strong it is SetHour knows
        _hour = now with { Sun = Land.Air.SunEnergy * Mathf.Lerp(1.04f, 0.92f, low), Colour = new Color(Land.Air.SunColour).Lerp(gold, 0.92f * low), Sky = Mathf.Lerp(1, 0.84f, low) };
        _air.AmbientLightSkyContribution = Mathf.Lerp(1, 0.6f, low);
    }

    /// <summary>A photographer turns a little light from the sky into the shadows, except at night.</summary>
    private float PhotoFill => _undoPhoto == null ? 1 : Mathf.Lerp(1.4f, 1, Mathf.SmoothStep(0.62f, 0.40f, _air.BackgroundEnergyMultiplier));

    /// <summary>The sky over the hour and the weather of now.</summary>
    private void DressSky()
    {
        if (_undoPhoto == null) return;
        HourLight hour = Hour;
        float night = Mathf.SmoothStep(0.62f, 0.40f, _air.BackgroundEnergyMultiplier), warm = Mathf.Clamp((hour.Colour.R - hour.Colour.B - 0.12f) * 2.2f, 0, 1) * (1 - night), grey = Mathf.Clamp(_overcast * 1.5f, 0, 1);
        var top = new Color(Land.Air.SkyTop).Lerp(new Color("3f6ea8"), 0.4f).Lerp(new Color("39466e"), 0.6f * warm);
        Color far = new Color(Land.Air.SkyHorizon).Lerp(new Color("f2a66a"), 0.8f * warm).Lerp(new Color("6f86ad"), 0.8f * night);
        (top, far) = (top.Lerp(new Color("6d7780"), grey), far.Lerp(new Color("8d969c"), grey));
        var now = (top, far, night, grey + warm);
        if (_moon != null) ((ShaderMaterial)_moon.MaterialOverride).Tell("way", _sun.GlobalBasis.Z);
        if (now == _photoSky && _skyBefore == _air.BackgroundEnergyMultiplier) return; // Godot works out the light of the sky again whenever it changes
        (_photoSky, _skyBefore) = (now, _air.BackgroundEnergyMultiplier);
        var sky = (ProceduralSkyMaterial)_air.Sky.SkyMaterial;
        (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor) = (top, far, far, far); // beyond the edge of the world there is haze and nothing green
        sky.SkyCoverModulate = Colors.White.Lerp(new Color("ffc79a"), warm).Lerp(new Color("a3acb3"), grey) with { A = Mathf.Lerp(Mathf.Lerp(0.62f, 0.28f, night), 0.85f, grey) };
        (_air.FogLightColor, _air.FogSunScatter, _air.FogAerialPerspective) = (far * _air.BackgroundEnergyMultiplier * Mathf.Lerp(1, 0.55f, night), 0.12f * (1 - night) * (1 - grey), 0.6f);
        _air.FogDensity = 0.0011f + 0.0016f * grey;
        ShowStars(night * (1 - grey));
    }

    private MultiMeshInstance3D? _stars;
    private MeshInstance3D? _moon;

    private void ShowStars(float bright)
    {
        if (bright < 0.02f) { if (_stars != null) _stars.Visible = _moon!.Visible = false; return; }
        if (_stars == null)
        {
            var luck = new Random(11);
            const int many = 1500;
            var sky = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = new Vector2(2, 2) }, InstanceCount = many };
            for (int n = 0; n < many; n++)
            {
                // A band across the sky has more of them than the rest.
                float round = luck.NextSingle() * Mathf.Tau, high = n % 5 < 3 ? luck.NextSingle() : Mathf.Abs(0.55f * Mathf.Sin(round * 2 + 1) + 0.10f * (luck.NextSingle() + luck.NextSingle() - 1)), flat = Mathf.Sqrt(1 - high * high), much = Mathf.Pow(luck.NextSingle(), 5);
                Color colour = new Color("bcd0ff").Lerp(new Color("ffe2c0"), luck.NextSingle()) * (0.16f + 0.95f * much);
                sky.SetInstanceTransform(n, new Transform3D(Basis.Identity, new Vector3(flat * Mathf.Sin(round), high, flat * Mathf.Cos(round))));
                sky.SetInstanceColor(n, colour with { A = 0.55f + 0.75f * much });
            }
            AddChild(_stars = new MultiMeshInstance3D { Multimesh = sky, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://photo_stars.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000) });
        }
        _moon ??= NewMoon();
        _stars.Visible = _moon.Visible = true;
        ((ShaderMaterial)_moon.MaterialOverride).Tell("bright", bright);
        ((ShaderMaterial)_moon.MaterialOverride).Tell("way", _sun.GlobalBasis.Z);
        ((ShaderMaterial)_stars.MaterialOverride).Tell("bright", bright);
    }

    private MeshInstance3D NewMoon()
    {
        var moon = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(18, 18) }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://photo_moon.gdshader"), RenderPriority = 1 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000) };
        AddChild(moon);
        return moon;
    }

    /// <summary>One of the looks of PhotoLooks lies over the finished picture.</summary>
    public void SetLook(Texture? look) => _air.AdjustmentColorCorrection = look;
}
