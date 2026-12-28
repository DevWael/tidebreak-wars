using Godot;

namespace TidebreakWars.Game;

/// <summary>The light of an hour without weather.</summary>
/// <param name="Sun">How strong the sun or the moon is.</param>
/// <param name="Sky">How much light comes from the sky, 1 by day.</param>
public readonly record struct HourLight(float Sun, Color Colour, float Sky, float Saturation, bool IsDay);

public partial class Terrain
{
    private HourLight? _hour;
    private HourLight Hour => _hour ?? new HourLight(Land.Air.SunEnergy, new Color(Land.Air.SunColour), 1, 1, true);

    private static readonly Color Evening = new(1f, 0.71f, 0.50f), Moon = new(0.62f, 0.74f, 1f), EveningSky = new(0.50f, 0.49f, 0.72f), NightSky = new(0.27f, 0.36f, 0.58f);

    /// <summary>
    /// Turns the light to an hour. The sun goes down and becomes red. When it has nearly no strength left the same lamp goes to
    /// the place of the moon and gets cool and bright again: so there is never more than one that throws shadows.
    /// </summary>
    /// <param name="dark">0 by day, 0.5 in the middle of dusk, 1 at night.</param>
    public void SetHour(float dark)
    {
        Air look = Land.Air;
        const float swap = 0.72f;
        float set = Mathf.SmoothStep(0, 0.5f, dark), gone = Mathf.SmoothStep(0.5f, swap, dark), risen = Mathf.SmoothStep(swap, 1, dark), night = Mathf.SmoothStep(0.45f, 1, dark);
        bool moon = dark > swap;
        float pitch = look.Sun?[0] ?? -44, yaw = look.Sun?[1] ?? -92;
        _sun.RotationDegrees = moon ? new Vector3(-52, yaw + 128, 0) : new Vector3(Mathf.Lerp(pitch, -19, set), yaw + 14 * set, 0);
        float strength = look.SunEnergy * (moon ? Mathf.Lerp(0.05f, 0.40f, risen) : Mathf.Lerp(Mathf.Lerp(1, 0.80f, set), 0.05f, gone));
        Color colour = moon ? Moon : new Color(look.SunColour).Lerp(Evening, set);
        _hour = new HourLight(strength, colour, Mathf.Lerp(Mathf.Lerp(1, 0.80f, set), 0.58f, night), Mathf.Lerp(1, 0.92f, night), dark <= 0);
        _air.AmbientLightSkyContribution = Mathf.Lerp(Mathf.Lerp(1, 0.45f, set), 0.10f, night);
        // Without light from the sky the one colour has to turn too.
        Color evening = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility" ? new Color("d2d8d2").Lerp(EveningSky, set) : EveningSky;
        _air.AmbientLightColor = evening.Lerp(NightSky, night);
        _air.BackgroundEnergyMultiplier = Mathf.Lerp(Mathf.Lerp(1, 0.75f, set), 0.30f, night);
        if (PhotoHour is { } chosen) PhotoSun(chosen);
        Darken(0, Colors.White, 1, 0);
    }

    /// <summary>For the self-test: how strong sun or moon is now.</summary>
    public float SunNow => _sun.LightEnergy;
    public Color SkyNow => _air.AmbientLightColor;
}
