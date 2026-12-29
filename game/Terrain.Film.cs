using Godot;

namespace TidebreakWars.Game;

public partial class Terrain
{
    private static Texture2D? _clouds;
    private (Color Top, Color Far)? _filmSky; // what the sea mirrors

    /// <summary>
    /// The light of a film: by day a low warm sun with long shadows and clouds in the sky, and at every hour haze that lets far things fade.
    /// In a match nobody looks at the horizon, in a film nearly always.
    /// </summary>
    /// <param name="dark">Null for a match by day. Otherwise 0.5 in the middle of dusk and 1 at night. Dusk and night bring their own sun or moon, but not their
    /// own sky: see SetHour.</param>
    /// <param name="clear">For what is so large that every camera is far from it: the usual haze would take its colours.</param>
    public void LightForFilm(float? dark, bool clear = false)
    {
        bool day = dark == null;
        // How much of the evening there is: nothing by day and at night.
        float evening = day ? 0 : Mathf.SmoothStep(0, 0.4f, dark!.Value) * Mathf.SmoothStep(0.95f, 0.6f, dark.Value);
        OwnLight = true;
        Air look = Land.Air;
        var sky = (ProceduralSkyMaterial)_air.Sky.SkyMaterial;
        Color top = new(look.SkyTop), far = new(look.SkyHorizon), warm = new("f3c9a0");
        if (day)
        {
            _sun.RotationDegrees = new Vector3(Math.Max(look.Sun?[0] ?? -44, -21), look.Sun?[1] ?? -92, 0);
            _hour = new HourLight(look.SunEnergy * 1.05f, new Color(look.SunColour).Lerp(Evening, 0.55f), 0.80f, 1.04f, true);
            _sun.LightSpecular = 0.15f; // from low above the ground wet grass would shine like a mirror
            _air.AmbientLightSkyContribution = 0.75f;
            _air.AmbientLightColor = new Color("8f9fc4");
            far = far.Lerp(warm, clear ? 0.25f : 0.55f);
            (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor) = (top.Lerp(new Color("4b7fbe"), 0.45f), far, far);
            Darken(0, Colors.White, 1, 0);
        }
        if (evening > 0)
        {
            far = far.Lerp(new Color("f2955a"), 0.85f * evening);
            (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor) = (top.Lerp(new Color("46548f"), 0.85f * evening), far, far);
        }
        _filmSky = day || evening > 0.3f ? (sky.SkyTopColor, far) : null;
        sky.SkyCurve = 0.055f + 0.06f * evening; // the glow of the evening reaches high
        sky.GroundBottomColor = sky.GroundHorizonColor; // beyond the edge of the world there is haze and nothing green
        _clouds ??= GD.Load<Texture2D>("res://assets/film/clouds.webp");
        (sky.SkyCover, sky.SkyCoverModulate) = (_clouds, new Color(1, 1, 1, day ? 0.62f : 0.30f).Lerp(new Color(1, 0.62f, 0.50f, 0.62f), evening));
        (_air.FogEnabled, _air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective) = (true, far.Lerp(new Color("b98476"), 0.8f * evening), clear ? 0.00035f : 0.0010f, 0, day ? 0.12f : 0.10f * evening, 0.65f);
        (_air.GlowIntensity, _air.GlowBloom) = (0.62f, 0.035f);
        _air.AdjustmentContrast = 1.09f;
    }
}
