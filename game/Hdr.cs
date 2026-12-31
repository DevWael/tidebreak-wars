using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The picture for screens that can shine brighter than white paper: docs/light.md. 1.0 is the white of the panels, and the system says how far above it the screen can go now.
/// Off, everything is as it was before there was HDR. On, the battle gets another curve that has the same middle tones, and only what is brighter than they are goes on above 1.
/// </summary>
public static class Hdr
{
    /// <summary>Development only: --hdr draws the picture as for such a screen, also where there is none. --hdr=raw leaves out the curve, to measure what the world itself has. --hdr=can only says that the screen could, and the setting decides.</summary>
    private static readonly string? Forced = OS.GetCmdlineUserArgs().FirstOrDefault(a => a == "--hdr" || a.StartsWith("--hdr="));
    private static Window? _window;
    private static bool _asked; // the screen is asked for light above white

    /// <summary>Something of what Dress sets is another now: the screen, how bright it is, or the setting.</summary>
    public static event Action? Changed;

    /// <summary>Whether the screen on which the window is now can do it.</summary>
    public static bool Fits => Forced != null || Could && DisplayServer.WindowIsHdrOutputSupported();
    private static bool Could => DisplayServer.HasFeature(DisplayServer.Feature.HdrOutput) && RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility"; // no text

    /// <summary>
    /// The player chose it, on whatever screen the window is. On a plain one it rests: Room is 1 then, and the battle has its old curve and nothing above white. So a window can go from
    /// one screen to the other and back in the middle of a match, and nothing has to be made anew.
    /// </summary>
    public static bool On { get; private set; }

    /// <summary>There is room above white at this moment.</summary>
    private static bool Shines => On && Room > 1.02f;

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
        bool shines = Forced is "--hdr" or "--hdr=raw" || Video.Has(Setting.Hdr) && (Forced != null || Graphics.OwnsWindow && Could); // tools and tests write files for plain screens
        // The renderer that draws everything in one round has only 10 bits for light up to 2.0 without this: fire would be cut and the night would get steps.
        bool on = shines || Graphics.InOneRound;
        if (Forced == null && window.HdrOutputRequested != shines) window.HdrOutputRequested = shines;
        // Asked and not remembered: on Macs with an M chip the window begins with it, since the engine makes shaders ready for one round only as the project says at the start.
        // Without that line 51 of a battle came too late (tools/shaders.sh), and to say it later does not help.
        if (window.UseHdr2D != on) window.UseHdr2D = on;
        if (on == On && shines == _asked) return;
        bool other = on != On;
        (On, _asked) = (on, shines);
        Room = shines ? Math.Max(1, window.GetOutputMaxLinearValue()) : 1;
        Shine();
        if (other) Panels(window);
        Changed?.Invoke();
    }

    private static ShaderMaterial? _paint;

    // All panels, words and faces of the window get one paint that keeps them as they are: panel_light.gdshader. What has a paint of its own keeps it.
    private static void Panels(Window window)
    {
        SceneTree tree = window.GetTree();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("in_light"), On ? 1.0f : 0.0f); // no text
        if (On)
        {
            _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://panel_light.gdshader") };
            tree.NodeAdded += Cover;
        }
        else tree.NodeAdded -= Cover;
        var left = new Stack<Node>([window]);
        while (left.TryPop(out Node? node))
        {
            if (On) Cover(node); else if (node is CanvasItem { Material: { } paint } item && paint == _paint) item.Material = null;
            foreach (Node child in node.GetChildren(true)) if (child is not SubViewport) left.Push(child);
        }
    }

    private static void Cover(Node node)
    {
        // The engine cuts the children of a cutting one with a paint of its own.
        if (node is CanvasItem { Material: null, UseParentMaterial: false, ClipChildren: CanvasItem.ClipChildrenMode.Disabled } and not CanvasGroup and CanvasItem item && item.GetViewport() == _window) item.Material = _paint;
    }

    /// <summary>A tiny page as the panels are drawn with HDR: a field, words and a picture. With it the engine makes ready what it needs for them.</summary>
    internal static Node Flat()
    {
        var view = new SubViewport { Size = new Vector2I(16, 16), Disable3D = true, UseHdr2D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        foreach (CanvasItem item in (CanvasItem[])[new ColorRect { Size = new Vector2(8, 8) }, new Label { Text = "1" }, new Panel { Size = new Vector2(8, 8) }, new Line2D { Points = [Vector2.Zero, new Vector2(8, 8)], Width = 2 }, new TextureRect { Texture = GD.Load<Texture2D>("res://icon/icon.png") }]) // no text
        {
            view.AddChild(item);
            item.Material = _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://panel_light.gdshader") };
        }
        return view;
    }

    // The hottest part of fire, lamps and beams, and the sun on the waves: as much more as the screen has room for. See bright.gdshaderinc.
    private static bool _calm;

    /// <summary>While somebody takes photos nothing gets more light than without HDR: a photo is for plain screens.</summary>
    public static void Calm(bool calm)
    {
        if (calm == _calm) return;
        _calm = calm;
        Shine();
    }

    private static void Shine() => RenderingServer.GlobalShaderParameterSet(Telling.Name("over_white"), _calm || Forced == "--hdr=raw" ? 0 : 1.6f * Mathf.Clamp(Mathf.Log(Room) / Mathf.Log(4), 0, 1)); // no text

    /// <summary>For tests: as if the window were on a screen with so much room.</summary>
    internal static void Pretend(float room) => Measure(room);

    private static void Measure(double most)
    {
        float room = _asked ? Math.Max(1, (float)most) : 1;
        if (Math.Abs(room - Room) < 0.02f) return; // while somebody turns the brightness it comes with every picture
        Room = room;
        Shine();
        Changed?.Invoke();
    }

    // AgX with these three has the middle tones that ACES has: found over the light of the twelve moments, for screens with 1 to 8 times white, and the same for all of them. docs/light.md
    private const float Exposure = 1.3f, Contrast = 1.65f, Tint = 0.9f;

    /// <summary>
    /// The curve for what is brighter than the screen. Without HDR it is ACES as always. That one ends at the white of the panels, so with HDR it is AgX, tuned until the middle tones are the same.
    /// </summary>
    /// <param name="tint">How much of its colour the picture keeps with this curve. The last one goes in, and the saturation follows.</param>
    /// <param name="plain">For a picture that others see on their screens: a photo, or the small picture of a save.</param>
    public static void Dress(Godot.Environment air, float exposure, ref float tint, bool plain = false, PaperWhite? paper = null)
    {
        bool shines = Shines && !plain;
        paper?.Set(shines && Forced != "--hdr=raw", exposure, LimitOf(Room)); // no text
        float before = tint;
        tint = shines ? Tint : 1;
        if (tint != before) air.AdjustmentSaturation *= tint / before;
        if (!shines)
        {
            (air.TonemapMode, air.TonemapExposure, air.TonemapWhite, air.GlowHdrLuminanceCap) = (Godot.Environment.ToneMapper.Aces, exposure, 6, 12);
            return;
        }
        (air.TonemapMode, air.TonemapExposure, air.TonemapAgxContrast, air.TonemapAgxWhite, air.GlowHdrLuminanceCap) = (Godot.Environment.ToneMapper.Agx, exposure * Exposure, Contrast, 10, 3); // what is hotter now gets no wider glow
        if (Forced == "--hdr=raw") (air.TonemapMode, air.TonemapExposure, air.AdjustmentEnabled) = (Godot.Environment.ToneMapper.Linear, exposure, false); // no text
    }

    // The light that this curve turns into nearly white, when the screen has so much room: there paint and sand end.
    private static float LimitOf(float room)
    {
        const float middle = 0.18f, top = 0.95f - middle;
        float rest = room - middle, wide = 10 * room - middle, foot = (1 / middle - 1) * MathF.Pow(middle, Contrast), low = MathF.Pow(middle, Contrast), steep = Contrast * MathF.Pow(middle, Contrast - 1) * foot / ((low + foot) * (low + foot));
        // The shoulder of AgX is s (1 + s / a) / (1 + s / rest) with a = steep² wide² / rest; this is where it reaches the top.
        float a = steep * steep * wide * wide / rest, half = (1 - top / rest) * a / 2;
        return (middle + (MathF.Sqrt(half * half + a * top) - half) / steep) / Exposure;
    }

    /// <summary>For a camera that takes a picture for a plain screen: the air of the world with the plain curve, or nothing where the world has it already.</summary>
    public static Godot.Environment? PlainOf(Camera3D from)
    {
        if (!Shines || from.GetWorld3D().Environment is not { TonemapMode: Godot.Environment.ToneMapper.Agx } air) return null;
        var plain = (Godot.Environment)air.Duplicate(); // the sky stays the same one
        float tint = Tint;
        Dress(plain, air.TonemapExposure / Exposure, ref tint, true);
        return plain;
    }

    /// <summary>A colour for a flat paint that works with the numbers of the screen. As a colour the engine would turn it into light when there is HDR.</summary>
    public static Vector3 Numbers(Color colour) => new(colour.R, colour.G, colour.B);

    /// <summary>A picture of the screen for a file or for a plain texture: 8 bits, and what shines is white. With HDR the engine hands over numbers of light instead.</summary>
    public static Image Plain(Image picture)
    {
        if (picture.IsEmpty() || !HasLight(picture)) return picture;
        (int wide, int high) = (picture.GetWidth(), picture.GetHeight());
        picture.Convert(Image.Format.Rgbh);
        byte[] from = picture.GetData(), to = new byte[wide * high * 3];
        Parallel.For(0, high, y =>
        {
            ReadOnlySpan<Half> line = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(from.AsSpan(y * wide * 6, wide * 6));
            for (int n = 0; n < line.Length; n++)
            {
                float light = Math.Clamp((float)line[n], 0, 1);
                to[y * wide * 3 + n] = (byte)((light <= 0.0031308f ? light * 12.92f : 1.055f * MathF.Pow(light, 1 / 2.4f) - 0.055f) * 255 + 0.5f);
            }
        });
        picture.Dispose();
        return Image.CreateFromData(wide, high, false, Image.Format.Rgb8, to);
    }

    /// <summary>The numbers of the picture are light and may be above 1.</summary>
    public static bool HasLight(Image picture) => picture.GetFormat() is Image.Format.Rgbh or Image.Format.Rgbah;
}
