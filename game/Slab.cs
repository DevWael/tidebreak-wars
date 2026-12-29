using Godot;

namespace TidebreakWars.Game;

/// <summary>One cut piece of steel along an edge of the screen, on the first screen, the set-up and in the battle. Nothing stands in a box on it. docs/design-system.md</summary>
public static class Slab
{
    /// <summary>How deep a corner is cut.</summary>
    public const float Cut = 24;

    /// <summary>Paints it. What lies outside of the screen shows no edge.</summary>
    public static void Paint(CanvasItem on, Vector2[] outline, float strength = 1)
    {
        float top = outline.Min(p => p.Y), high = Math.Max(1, outline.Max(p => p.Y) - top);
        Color light = new Color("1b303c"), deep = new("0a161e");
        on.DrawPolygon(outline, [.. outline.Select(p => new Color(light.Lerp(deep, Math.Min(1, (p.Y - top) / high)), 0.97f * strength))]);
        Vector2[] round = [.. outline, outline[0]];
        on.DrawPolyline(round, new Color(0.01f, 0.03f, 0.04f, strength), 6, true);
        on.DrawPolyline(round, new Color(Kit.Corner, strength), 3, true);
    }

    /// <summary>Takes the plate from a key that stands on steel or on the dark ground of a picture. Pointed at it gets the blue ground and a line at its foot.</summary>
    public static void Bare(Button key, float side = 16)
    {
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
        {
            bool lit = state != "normal"; // no text
            key.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = new Color(Kit.Lit, lit ? 0.75f : 0), BorderColor = Kit.Chosen, BorderWidthBottom = lit ? 3 : 0, ContentMarginLeft = side, ContentMarginRight = side });
        }
    }

    /// <summary>The second line of a key. A long one ends in dots.</summary>
    public static Label Under(Button key, string about, float from, float to, float foot, Color? colour = null, Font? font = null, int size = Kit.Small)
    {
        Label words = Menu.Words(key, about, size, colour ?? Kit.Quiet, font);
        words.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        (words.OffsetLeft, words.OffsetRight, words.OffsetTop, words.OffsetBottom) = (from, -to, -foot - 28, -foot);
        (words.ClipText, words.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        return words;
    }

    /// <summary>A line between two parts that stand on it.</summary>
    public static void Line(CanvasItem on, Vector2 from, Vector2 to) => on.DrawLine(from, to, new Color(Kit.Corner, 0.45f), 1.5f);
}

/// <summary>The foot of a page: steel from edge to edge, low where the small keys stand, high around the one golden key at its end.</summary>
public sealed partial class SlabFoot : Control
{
    public const float Low = 104, High = 152, Wide = 460;

    /// <summary>The small keys, and the place of the golden one.</summary>
    public HBoxContainer Keys { get; private set; } = null!;
    public HBoxContainer Main { get; private set; } = null!;

    /// <summary>Puts it at the foot of a page.</summary>
    public static SlabFoot On(Control page)
    {
        var foot = new SlabFoot { MouseFilter = MouseFilterEnum.Ignore, Name = "SlabFoot" }; // no text
        page.AddChild(foot);
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (foot.OffsetTop, foot.OffsetBottom) = (-High, 0);
        foot.AddChild(foot.Keys = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.AddChild(foot.Main = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.Keys.AddThemeConstantOverride("separation", 8); // no text
        foot.Resized += foot.Arrange;
        foot.Arrange();
        return foot;
    }

    private void Arrange()
    {
        bool rtl = Game.Language.Rtl;
        float main = rtl ? 24 : Size.X - Wide - 24, keys = rtl ? Wide + 24 + 2 * Slab.Cut + 16 : 32;
        Fit();
        // First the size: from right to left a box grows to the left, away from its place.
        (Main.Size, Main.Position) = (new Vector2(Wide, High - 40), new Vector2(main, 20));
        (Keys.Size, Keys.Position) = (new Vector2(Room, Low - 24), new Vector2(keys, High - Low + 12));
        QueueRedraw();
    }

    public override void _Draw()
    {
        float step = High - Low, turn = Size.X - Wide - 48;
        Vector2[] all = [new(-8, step), new(turn - step, step), new(turn, 0), new(Size.X + 8, 0), new(Size.X + 8, High + 8), new(-8, High + 8)];
        if (Game.Language.Rtl) for (int n = 0; n < all.Length; n++) all[n].X = Size.X - all[n].X;
        Slab.Paint(this, all);
    }

    /// <summary>A small key: only its sign and its name on the steel. The next one stands behind a thin line.</summary>
    public Button Small(string name, string icon, Action press)
    {
        if (_small.Count > 0) Keys.AddChild(new Groove { CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
        Button key = Menu.Key(Keys, name, press, 0, Low - 24, size: Kit.Title, icon: icon);
        Slab.Bare(key);
        key.AddThemeStyleboxOverride("disabled", new StyleBoxFlat { DrawCenter = false, ContentMarginLeft = 16, ContentMarginRight = 16 }); // no text
        foreach (string part in (ReadOnlySpan<string>)["font_disabled_color", "icon_disabled_color"]) key.AddThemeColorOverride(part, Kit.Quiet); // no text
        _small.Add(key);
        Callable.From(Fit).CallDeferred();
        return key;
    }

    private readonly List<Button> _small = [];

    /// <summary>The page takes its keys away and puts others there.</summary>
    public void Forget() => _small.Clear();

    // A long language, or large letters: smaller letters first, then no signs.
    private void Fit()
    {
        if (!IsInsideTree() || _small.Count == 0) return;
        foreach ((int size, bool signs) in (ReadOnlySpan<(int, bool)>)[(Kit.Title, true), (Kit.Text, true), (Kit.Small, true), (Kit.Small, false)])
        {
            foreach (Button key in _small)
            {
                key.AddThemeFontSizeOverride("font_size", size); // no text
                key.AddThemeConstantOverride("icon_max_width", signs ? (int)(size * 1.15f) : 1); // no text
                key.AddThemeConstantOverride("h_separation", signs ? 10 : 0); // no text
            }
            if (Keys.GetCombinedMinimumSize().X <= Room) break;
        }
    }

    private float Room => Size.X - Wide - 24 - 2 * Slab.Cut - 48;

    private sealed partial class Groove : Control
    {
        public override void _Draw() => Slab.Line(this, new Vector2(1, 8), new Vector2(1, Size.Y - 8));
    }

    /// <summary>The golden key. It has this one size and place on every page that has this foot.</summary>
    /// <param name="about">With what it goes on, in one line.</param>
    public Button Begin(string name, Action press, string about = "")
    {
        Button key = Menu.Key(Main, name, press, Wide, High - 40, Menu.Kind.Main, Kit.Vast);
        key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (about == "") return key;
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) if (key.GetThemeStylebox(state) is var plate) (plate.ContentMarginTop, plate.ContentMarginBottom) = (0, 24); // no text
        Slab.Under(key, about, 16, 16, 10, new Color(Kit.Ground, 0.9f), Look.Strong).HorizontalAlignment = HorizontalAlignment.Center;
        return key;
    }
}
