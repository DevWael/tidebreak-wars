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

    private static readonly Color Evening = new(1f, 0.76f, 0.44f);
    private Palette? _palette;
    /// <summary>The colours of this coast.</summary>
    internal Palette Palette => _palette ??= Palette.For(Land.Id);
    private Color _farNow; // what stands in the sky over the far end of the sea in the evening and at night

    /// <summary>
    /// Turns the light to an hour. The sun goes down and becomes red. When it has nearly no strength left the same lamp goes to
    /// the place of the moon and gets cool and bright again: so there is never more than one that throws shadows.
    /// </summary>
    /// <param name="dark">0 by day, 0.5 in the middle of dusk, 1 at night.</param>
    public void SetHour(float dark)
    {
        Air look = Land.Air;
        const float swap = 0.72f;
        bool simple = Telling.Renderer == "gl_compatibility", moon = dark > swap;
        float set = Mathf.SmoothStep(0, 0.5f, dark), gone = Mathf.SmoothStep(0.5f, swap, dark), risen = Mathf.SmoothStep(swap, 1, dark), night = Mathf.SmoothStep(0.45f, 1, dark);
        // It begins with the light that a match by day has at noon (Terrain.Daylight.cs), so nobody sees where the evening begins.
        (HourLight day, float pitch) = simple ? (new HourLight(look.SunEnergy, new Color(look.SunColour), 1, 1, true), look.Sun?[0] ?? -44) : Noon();
        float yaw = look.Sun?[1] ?? -92;
        _sun.RotationDegrees = moon ? new Vector3(-46, yaw + 128, 0) : new Vector3(Mathf.Lerp(pitch, -19, set), yaw + 14 * set, 0);
        float strength = moon ? look.SunEnergy * Mathf.Lerp(0.05f, 0.47f, risen) : Mathf.Lerp(Mathf.Lerp(day.Sun, look.SunEnergy * 2.2f, set), look.SunEnergy * 0.05f, gone);
        // Before it is gone the sun is red: the last light lies only on what stands high.
        Color colour = moon ? Palette.Moon : day.Colour.Lerp(Palette.Low, set).Lerp(Palette.Low * new Color(1.1f, 0.62f, 0.5f), gone);
        _hour = new HourLight(strength, colour, Mathf.Lerp(Mathf.Lerp(day.Sky, 0.92f, set), 0.66f, night), Mathf.Lerp(1, 0.96f, night), dark <= 0);
        _air.AmbientLightSkyContribution = Mathf.Lerp(Mathf.Lerp(simple ? 1 : SkyPart, 0.35f, set), 0.06f, night);
        // Without light from the sky the one colour has to turn too.
        Color shade = simple ? new Color("d2d8d2") : Palette.Shade;
        _air.AmbientLightColor = shade.Lerp(Palette.Dusk, set).Lerp(Palette.Dark, night);
        _air.BackgroundEnergyMultiplier = Mathf.Lerp(Mathf.Lerp(1, 0.75f, set), 0.30f, night);
        _farNow = (Palette.Low * 0.22f + Palette.Dusk * 0.78f) /* more of the low sun in it, and the sea were brown */.Lerp(Palette.Sky, night);
        if (PhotoHour is { } chosen) PhotoSun(chosen);
        Darken(0, Colors.White, 1, 0);
        // What the water has of it.
        float red = Mathf.SmoothStep(0.80f, 0.55f, dark);
        Tell("hour_road", Palette.Road.Lerp(Palette.Low, red).SrgbToLinear());
        Color sea = Palette.Sea.SrgbToLinear();
        float[] tint = Land.Air.Water ?? [1, 1, 1]; // the sea of a map is dark or pale by itself. In the dark all are as bright, or a black one would hide who swims on it
        Tell("hour_sea", sea * (1.0f / (0.2f * sea.R + 0.5f * sea.G + 0.3f * sea.B) / (0.2f * tint[0] + 0.5f * tint[1] + 0.3f * tint[2])));
        Tell("hour_surf", Palette.Surf.SrgbToLinear() * night);

        static void Tell(string name, Color value) => RenderingServer.GlobalShaderParameterSet(Telling.Name(name), new Vector4(value.R, value.G, value.B, 0));
    }

    /// <summary>For the self-test: how strong sun or moon is now.</summary>
    public float SunNow => _sun.LightEnergy;
    public Color SkyNow => _air.AmbientLightColor;
}
