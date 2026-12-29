using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The picture for screens that can shine brighter than white paper: docs/light.md. 1.0 is the white of the panels, and the system says how far above it the screen can go now.
/// Off, everything is as it was before there was HDR. On, the battle gets another curve that has the same middle tones, and only what is brighter than they are goes on above 1.
/// </summary>
public static class Hdr
{
    /// <summary>Development only: --hdr draws the picture as for such a screen, also where there is none. --hdr=raw leaves out the curve, to measure what the world itself has.</summary>
    private static readonly string? Forced = OS.GetCmdlineUserArgs().FirstOrDefault(a => a == "--hdr" || a.StartsWith("--hdr="));
    private static Window? _window;

    /// <summary>Something of what Dress sets is another now: the screen, how bright it is, or the setting.</summary>
    public static event Action? Changed;

    /// <summary>Whether the screen on which the game is can do it. A window that stands on another screen may get another answer.</summary>
    public static bool Fits => Forced != null || DisplayServer.HasFeature(DisplayServer.Feature.HdrOutput) && RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility" && DisplayServer.WindowIsHdrOutputSupported();

    /// <summary>The picture is made for such a screen. It stays so while the window is on a plain one: then nothing goes above 1, and nothing has to be made anew.</summary>
    public static bool On { get; private set; }

    /// <summary>How much brighter than the white of the panels the screen can be now: 1 is not at all.</summary>
    public static float Room { get; private set; } = 1;

    /// <summary>Asks the window for it, or gives it back. The same once more does nothing.</summary>
    public static void Apply(Window window)
    {
        if (_window != window)
        {
            _window = window;
            window.OutputMaxLinearValueChanged += Measure;
        }
        bool on = Forced != null || Video.Has(Setting.Hdr) && (On || Fits);
        if (on == On) return;
        On = on;
        window.UseHdr2D = on;
        if (Forced == null) window.HdrOutputRequested = on;
        Room = on ? Math.Max(1, window.GetOutputMaxLinearValue()) : 1;
        Changed?.Invoke();
    }

    private static void Measure(double most)
    {
        float room = On ? Math.Max(1, (float)most) : 1;
        if (Math.Abs(room - Room) < 0.02f) return; // while somebody turns the brightness it comes with every picture
        Room = room;
        Changed?.Invoke();
    }

    /// <summary>
    /// The curve for what is brighter than the screen. Without HDR it is ACES as always. It ends at 1, so with HDR it is AgX, with an exposure and a contrast that make the same
    /// middle tones of it: to 80 % of white they differ by less than 2 of 255 on a screen with room above white.
    /// </summary>
    /// <param name="plain">For a picture that others see on their screens: a photo, or the small picture of a save.</param>
    public static void Dress(Godot.Environment air, float exposure, bool plain = false)
    {
        if (!On || plain)
        {
            (air.TonemapMode, air.TonemapExposure, air.TonemapWhite) = (Godot.Environment.ToneMapper.Aces, exposure, 6);
            return;
        }
        (float more, float contrast) = CurveOf(Room);
        (air.TonemapMode, air.TonemapExposure, air.TonemapAgxContrast, air.TonemapAgxWhite) = (Godot.Environment.ToneMapper.Agx, exposure * more, contrast, 16);
        if (Forced == "--hdr=raw") (air.TonemapMode, air.TonemapExposure, air.AdjustmentEnabled) = (Godot.Environment.ToneMapper.Linear, exposure, false); // no text
    }

    /// <summary>For a camera that takes a picture for a plain screen: the air of the world with the plain curve, or nothing where the world has it already.</summary>
    public static Godot.Environment? PlainOf(Camera3D from)
    {
        if (!On || from.GetWorld3D().Environment is not { TonemapMode: Godot.Environment.ToneMapper.Agx } air) return null;
        var plain = (Godot.Environment)air.Duplicate(); // the sky stays the same one
        Dress(plain, air.TonemapExposure / CurveOf(Room).Exposure, true);
        return plain;
    }

    // Found by laying both curves over each other for a screen with this much room.
    private static readonly (float Room, float Exposure, float Contrast)[] Curves = [(1, 1.35f, 1.85f), (2, 1.25f, 1.65f), (4, 1.20f, 1.60f), (8, 1.18f, 1.55f)];

    private static (float Exposure, float Contrast) CurveOf(float room)
    {
        int n = 1;
        while (n < Curves.Length - 1 && Curves[n].Room < room) n++;
        ((float from, float exposure, float contrast), (float to, float more, float steeper)) = (Curves[n - 1], Curves[n]);
        float part = Mathf.Clamp(Mathf.Log(room / from) / Mathf.Log(to / from), 0, 1);
        return (Mathf.Lerp(exposure, more, part), Mathf.Lerp(contrast, steeper, part));
    }

    /// <summary>A picture of the screen for a file or for a plain texture: 8 bits, and what shines is white. With HDR the engine hands over numbers of light instead.</summary>
    public static Image Plain(Image picture)
    {
        if (picture.IsEmpty() || picture.GetFormat() != Image.Format.Rgbah) return picture;
        (int wide, int high) = (picture.GetWidth(), picture.GetHeight());
        byte[] from = picture.GetData(), to = new byte[wide * high * 4];
        Parallel.For(0, high, y =>
        {
            ReadOnlySpan<Half> line = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(from.AsSpan(y * wide * 8, wide * 8));
            for (int n = 0; n < line.Length; n++)
            {
                float light = (float)line[n];
                float shown = n % 4 == 3 ? light : light <= 0.0031308f ? light * 12.92f : 1.055f * MathF.Pow(Math.Min(light, 1), 1 / 2.4f) - 0.055f;
                to[y * wide * 4 + n] = (byte)(Math.Clamp(shown, 0, 1) * 255 + 0.5f);
            }
        });
        picture.Dispose();
        return Image.CreateFromData(wide, high, false, Image.Format.Rgba8, to);
    }
}
