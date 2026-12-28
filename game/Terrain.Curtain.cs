using Godot;

namespace TidebreakWars.Game;

// The light of the first and of the last minute. From low above the ground one sees the sky and the far coast, which no match needs: haze,
// clouds and the glow of the lamps come and go here, by parts, on top of the light and the weather that are there.
public partial class Terrain
{
    private sealed record Sheer(Color Top, Color Far, Color Ground, Color Foot, float Curve, Texture2D? Cover, bool Fog, float Glow, float Bloom, float Contrast);
    private Sheer? _sheer;

    /// <param name="part">0: as always. 1: as in a film.</param>
    /// <param name="evening">How far the sun has gone down, from 0 to 1. Only by day: dusk and night have a light of their own.</param>
    public void Curtain(float part, float evening = 0)
    {
        if (_air.Sky?.SkyMaterial is not ProceduralSkyMaterial sky) return;
        _sheer ??= new(sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor, sky.SkyCurve, sky.SkyCover, _air.FogEnabled, _air.GlowIntensity, _air.GlowBloom, _air.AdjustmentContrast);
        bool day = NightView.Any is false;
        float gold = day ? evening : 0;
        Color far = _sheer.Far.Lerp(new Color("f3b98a"), 0.75f * gold), top = _sheer.Top.Lerp(new Color("4a6fa8"), 0.45f * part);
        (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor, sky.GroundBottomColor) = (top, _sheer.Far.Lerp(far, part), _sheer.Ground.Lerp(far, part), _sheer.Foot.Lerp(far, part));
        sky.SkyCurve = Mathf.Lerp(_sheer.Curve, 0.055f, part);
        _clouds ??= GD.Load<Texture2D>("res://assets/film/clouds.webp");
        (sky.SkyCover, sky.SkyCoverModulate) = part > 0 ? (_clouds, new Color(1, 1, 1, (day ? 0.62f : 0.30f) * part)) : (_sheer.Cover, Colors.White);
        _air.FogEnabled = _sheer.Fog || part > 0;
        if (part > 0 && !_sheer.Fog) (_air.FogLightColor, _air.FogDensity, _air.FogSkyAffect, _air.FogSunScatter, _air.FogAerialPerspective) = (far, 0.0012f * part, 0, day ? 0.12f : 0, 0.65f);
        (_air.GlowIntensity, _air.GlowBloom, _air.AdjustmentContrast) = (Mathf.Lerp(_sheer.Glow, 0.62f, part), Mathf.Lerp(_sheer.Bloom, 0.035f, part), Mathf.Lerp(_sheer.Contrast, 1.09f, part));
        if (!day) return;
        Air look = Land.Air;
        float pitch = look.Sun?[0] ?? -44;
        _sun.RotationDegrees = new Vector3(Mathf.Lerp(pitch, Math.Max(pitch, -17), gold), look.Sun?[1] ?? -92, 0);
        _hour = gold <= 0 ? null : new HourLight(look.SunEnergy * (1 + 0.05f * gold), new Color(look.SunColour).Lerp(Evening, 0.7f * gold), Mathf.Lerp(1, 0.78f, gold), 1 + 0.04f * gold, true);
    }
}
