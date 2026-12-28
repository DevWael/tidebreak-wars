using Godot;

namespace TidebreakWars.Game;

public partial class Terrain
{
    private static Texture2D? _clouds;

    /// <summary>
    /// The light of a film: by day a low warm sun with long shadows and clouds in the sky, and at every hour haze that lets far things fade.
    /// In a match nobody looks at the horizon, in a film nearly always.
    /// </summary>
    /// <param name="day">The match has no dusk and no night. Those bring their own light: see SetHour.</param>
    public void LightForFilm(bool day)
    {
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
            far = far.Lerp(warm, 0.55f);
            (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor) = (top.Lerp(new Color("4b7fbe"), 0.45f), far, far);
            _water.SetShaderParameter("to_sun", Basis.FromEuler(_sun.Rotation).Z);
            Darken(0, Colors.White, 1, 0);
        }
        sky.SkyCurve = 0.055f;
        sky.GroundBottomColor = sky.GroundHorizonColor; // beyond the edge of the world there is haze and nothing green
        _clouds ??= GD.Load<Texture2D>("res://assets/film/clouds.webp");
        (sky.SkyCover, sky.SkyCoverModulate) = (_clouds, new Color(1, 1, 1, day ? 0.62f : 0.30f));
        (_air.FogEnabled, _air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective) = (true, far, 0.0012f, 0, day ? 0.12f : 0, 0.65f);
        (_air.GlowIntensity, _air.GlowBloom) = (0.62f, 0.035f);
        _air.AdjustmentContrast = 1.09f;
    }
}
