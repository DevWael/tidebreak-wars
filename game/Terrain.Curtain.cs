using Godot;

namespace TidebreakWars.Game;

// The light of the first and of the last minute. From low above the ground one sees the sky and the far coast, which no match needs: haze,
// clouds and the glow of the lamps come and go here, by parts, on top of the light and the weather that are there.
public partial class Terrain
{
    private sealed record Sheer(Color Top, Color Far, Color Ground, Color Foot, float Curve, Texture2D? Cover, bool Fog, float Glow, float Bloom, float Contrast);
    private Sheer? _sheer;
    private (Vector3 Turn, HourLight Light)? _dusk; // where the evening began

    /// <param name="part">0: as always. 1: as in a film.</param>
    /// <param name="evening">How far the sun has gone down, from 0 to 1. Only by day: dusk and night have a light of their own.</param>
    /// <param name="morning">After a night: how much of the first light is in the sky, from 0 to 1.</param>
    public void Curtain(float part, float evening = 0, float morning = 0)
    {
        if (_air.Sky?.SkyMaterial is not ProceduralSkyMaterial sky) return;
        _sheer ??= new(sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor, sky.SkyCurve, sky.SkyCover, _air.FogEnabled, _air.GlowIntensity, _air.GlowBloom, _air.AdjustmentContrast);
        bool day = NightView.Any is false;
        float gold = day ? evening : 0;
        Color far = _sheer.Far.Lerp(new Color("f3b98a"), 0.75f * Math.Max(gold, morning)), top = _sheer.Top.Lerp(new Color("4a6fa8"), 0.45f * part);
        // At night the haze is blue and dim, or the far sea would be brighter than the sky above it.
        float night = Mathf.Clamp(Mathf.InverseLerp(0.80f, 0.58f, Hour.Sky), 0, 1);
        far = far.Lerp(new Color("5b7ab0"), 0.8f * night);
        (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor) = (top, _sheer.Far.Lerp(far, part), _sheer.Ground.Lerp(far, part), _sheer.Foot.Lerp(far, part));
        sky.SkyCurve = Mathf.Lerp(_sheer.Curve, 0.055f, part);
        _clouds ??= GD.Load<Texture2D>("res://assets/film/clouds.webp");
        (sky.SkyCover, sky.SkyCoverModulate) = part > 0 ? (_clouds, new Color(1, 1, 1, (day ? 0.62f : 0.30f) * part)) : (_sheer.Cover, Colors.White);
        _air.FogEnabled = _sheer.Fog || part > 0;
        if (part > 0 && !_sheer.Fog) (_air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective) = (far * Mathf.Lerp(1, 0.42f, night), 0.0012f * part, 0, day ? 0.12f : 0, 0.65f);
        (_air.GlowIntensity, _air.GlowBloom, _air.AdjustmentContrast) = (Mathf.Lerp(_sheer.Glow, 0.62f, part), Mathf.Lerp(_sheer.Bloom, 0.035f, part), Mathf.Lerp(_sheer.Contrast, 1.09f, part));
        if (!day) return;
        if (gold <= 0)
        {
            // The hour of the match again, as ShowSea has it.
            if (_dusk != null) (_dusk, _hour, OwnLight) = (null, null, false);
            return;
        }
        // From the light that is there, be it morning or noon, to that of the evening.
        (Vector3 turn, HourLight light) = _dusk ??= (_sun.RotationDegrees, Hour);
        OwnLight = true;
        Air look = Land.Air;
        _sun.RotationDegrees = turn.Lerp(new Vector3(Math.Max(look.Sun?[0] ?? -44, -17), look.Sun?[1] ?? -92, 0), gold);
        _hour = new HourLight(Mathf.Lerp(light.Sun, look.SunEnergy * 1.05f, gold), light.Colour.Lerp(new Color(look.SunColour).Lerp(Evening, 0.7f), gold), Mathf.Lerp(light.Sky, 0.78f, gold), Mathf.Lerp(light.Saturation, 1.04f, gold), true);
        Darken(_overcast, Colors.White, 1, _flash);
    }
}
