using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The swell, the sky in the water, the shadows of clouds and the light of the morning. All of it is for the eye: see docs/sea-sky.md.
public partial class Terrain
{
    private readonly Task<SeaField> _field;
    private int _swellFrom = -1;
    private double _drift;
    private float _mornings = float.NaN; // the tick of the last step of the sun
    private float _overcast, _flash;
    private Color _sunNow = Colors.White;

    /// <summary>How hard the sea comes in now, 0 to 1, and how deep the place is over which its last great wave stands, in m; below -5 there is none.</summary>
    internal float Rush { get; set; }
    /// <summary>How high its last great wave ran up the shore, how fresh that is, 0 to 1, and how high the foam stands there now, in m above the sea.</summary>
    internal float Swept { get; set; }
    internal float Fresh { get; set; }
    internal float RunUp { get; set; }
    internal float LastWave { get; set; } = -9;
    /// <summary>How fast the tide runs: 1 when it comes in at its fastest, -1 when it goes out. And how plain the line of foam is that it left where it turned, 0 to 1.</summary>
    internal float Race { get; set; }
    internal float TurnedTide { get; set; }

    /// <summary>The swell of this map, or null while it is worked out.</summary>
    public SeaField? Swell => _field.IsCompletedSuccessfully ? _field.Result : null;
    /// <summary>The time of the waves in s. It stands still while somebody holds the sea.</summary>
    public double Flow => _flow;
    /// <summary>Development only: the light of this minute of a match by day, whatever the time is.</summary>
    internal static float? HeldMinute { get; set; }
    /// <summary>A picture with a light of its own: no morning and no evening comes by itself.</summary>
    public bool OwnLight { get; set; }

    /// <summary>What the shaders of sea and wet ground need in every picture.</summary>
    private void ShowSea(float level, float tick, double delta)
    {
        if (HeldMinute is { } minute) tick = minute * 60 * Tide.TicksPerSecond;
        // The sun moves in steps of two seconds: nobody sees them, and Godot works out the light of the sky again whenever it moves.
        if (OwnLight) (Dawn, _mornings) = (0, float.NaN);
        else if (!(Math.Abs(tick - _mornings) < 2 * Tide.TicksPerSecond))
        {
            // The weather takes its part of the light later in every picture. What it took in the last one still counts here.
            (float overcast, float lit, _mornings) = (_overcast, _flash, tick);
            Morning(tick);
            (_overcast, _flash) = (overcast, lit);
        }
        // The first pictures wait for the swell, or they would not all show the same sea.
        SeaField? swell = Swell ?? (tick < 2 || !Graphics.Adapts ? _field.GetAwaiter().GetResult() : null);
        int from = Math.Clamp((int)level, 0, 2);
        ReadOnlySpan<ShaderMaterial> both = [_ground, _water];
        if (swell != null && from != _swellFrom)
        {
            foreach (ShaderMaterial part in both)
            {
                part.Tell("low_map", swell.Low);
                part.Tell("swell_map", swell.Waves(from));
                part.Tell("swell_there", 1f);
            }
            _water.Tell("way_map", swell.WaysAt(from));
            _water.Tell("shelf_map", swell.Shelf);
            _water.Tell("shelf_there", 1f);
            _swellFrom = from;
        }
        Color top = new Color(Land.Air.SkyTop).SrgbToLinear(), far = new Color(Land.Air.SkyHorizon).SrgbToLinear(), sun = _sunNow.SrgbToLinear();
        float bright = _air.BackgroundEnergyMultiplier * Hour.Sky;
        if (!Hour.IsDay) (top, far) = (top.Lerp(new Color(0.030f, 0.040f, 0.062f), 0.85f), far.Lerp(_air.AmbientLightColor.SrgbToLinear(), 0.7f));
        if (_filmSky is { } shown) (top, far) = (shown.Top.SrgbToLinear(), shown.Far.SrgbToLinear()); // what one sees above it in a film
        else far = far.Lerp(far * sun * 1.15f, 0.6f);
        Color grey = new Color(0.30f, 0.34f, 0.38f);
        Color flash = new Color(0.55f, 0.70f, 1f) * _flash;
        (top, far) = (top.Lerp(grey * 0.7f, _overcast) * bright + flash, far.Lerp(grey, _overcast) * bright + flash * 0.6f);
        (_skyTopNow, _skyFarNow) = (new Vector3(top.R, top.G, top.B), new Vector3(far.R, far.G, far.B));
        Vector4 glitter = default;
        if (GetViewport()?.GetCamera3D() is { } camera)
        {
            // The real sun stands beside the view at most hours. For the eye it comes half of the way round, so that its path lies on the water.
            Vector3 back = camera.GlobalBasis.Z, real = _sun.GlobalBasis.Z, wanted = new Vector3(-back.X, back.Y * 0.80f, -back.Z).Normalized();
            Vector3 there = (real * 0.45f + wanted * 0.55f).Normalized();
            glitter = new Vector4(there.X, there.Y, there.Z, _sun.LightEnergy * 0.5f * (1 - _overcast));
        }
        _drift += delta * (5.5 + 16 * _overcast); // a storm drives them
        _water.Tell("rush", Rush);
        _water.Tell("last_wave", LastWave);
        _water.Tell("turned_tide", TurnedTide);
        foreach (ShaderMaterial part in both)
        {
            part.Tell("flow", _flow);
            part.Tell("swell_part", Math.Clamp(level - from, 0, 1));
            part.Tell("sky_top", new Vector3(top.R, top.G, top.B));
            part.Tell("sky_far", new Vector3(far.R, far.G, far.B));
            part.Tell("glitter", glitter);
            part.Tell("dawn", Dawn * (1 - _overcast));
        }
        // In a storm they are large and quick and cross the land, so it is never one flat grey. At night only the moon throws weak ones.
        float dark = Video.Has(Setting.Water) ? (Hour.IsDay ? (_oldLight ? 0.34f : 0.46f) : 0.20f) * (1 + 0.15f * _overcast) : 0;
        LayClouds(CloudShade = new Vector4((float)(_drift * _wind.X % Clouds), (float)(_drift * _wind.Y % Clouds), dark, 1f / Clouds));
    }

    /// <summary>Gives a shader the pictures of the open sea and of foam, and the way that the waves run: see tools/make_sea.py.</summary>
    private void TeachWaves(ShaderMaterial paint)
    {
        Vector2 way = WeatherView.FromTheSea(Land);
        paint.Tell("sea_waves", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/sea_waves.webp"));
        paint.Tell("sea_crests", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/sea_crests.webp"));
        paint.Tell("sea_foam", Ahead.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
        paint.Tell("run_way", way.Normalized());
    }

    /// <summary>Gives another shader the swell of this moment.</summary>
    public void TeachSwell(ShaderMaterial paint, float level)
    {
        if (Swell is not { } swell) return;
        level = HeldLevel ?? level;
        int from = Math.Clamp((int)level, 0, 2);
        paint.Tell("swell_map", swell.Waves(from));
        paint.Tell("swell_there", 1f);
        paint.Tell("swell_part", Math.Clamp(level - from, 0, 1));
        paint.Tell("flow", _flow);
        paint.Tell("level", level);
        Color sun = _sunNow.SrgbToLinear() * _sun.LightEnergy * 0.30f;
        float open = Hour.IsDay ? 0.42f * _air.AmbientLightEnergy : 0.16f;
        paint.Tell("light", new Vector3(Math.Min(1, sun.R + open), Math.Min(1, sun.G + open), Math.Min(1, sun.B + open * 1.05f)));
    }

    /// <summary>For the self-test: what the shaders know of the clouds.</summary>
    internal Vector4 CloudShade { get; private set; }
    private const float Clouds = 1150; // m that one picture of clouds covers
    private Vector2 _wind = new(0.9f, 0.45f);

    /// <summary>How much of the mist of the morning is left.</summary>
    public float Dawn { get; private set; }

    /// <summary>
    /// A match by day begins in the morning: the sun is low and warm, and mist lies on the water. After some minutes it is a day like
    /// any other, and a very long match ends in the light of the evening. The rules call all of it day, and it is bright enough for that.
    /// </summary>
    private void Morning(float tick)
    {
        float minutes = tick / (60f * Tide.TicksPerSecond), early = Mathf.SmoothStep(6.5f, 0.5f, minutes), late = 0.85f * Mathf.SmoothStep(24, 36, minutes), warm = Math.Max(early, late);
        Dawn = Mathf.SmoothStep(3, 0.3f, minutes) * 0.34f;
        Air look = Land.Air;
        float pitch = look.Sun?[0] ?? -44, yaw = look.Sun?[1] ?? -92;
        _sun.RotationDegrees = new Vector3(Mathf.Lerp(pitch, Math.Max(pitch, -27), warm), yaw - 26 * early + 24 * late, 0);
        _hour = new HourLight(look.SunEnergy * (1 + 0.06f * warm), new Color(look.SunColour).Lerp(Evening, 0.52f * warm), 1 - 0.12f * warm, 1, true);
        if (!_oldLight && Telling.Renderer != "gl_compatibility") Daylight(warm);
        Darken(0, Colors.White, 1, 0);
    }
}
