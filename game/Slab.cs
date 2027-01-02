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
        if (strength > 0.98f) BehindPanels.Note(on, outline);
        float top = outline.Min(p => p.Y), high = Math.Max(1, outline.Max(p => p.Y) - top);
        Color light = new Color("1b303c"), deep = new("0a161e");
        on.DrawPolygon(outline, [.. outline.Select(p => new Color(light.Lerp(deep, Math.Min(1, (p.Y - top) / high)), 0.97f * strength))]);
        Vector2[] round = [.. outline, outline[0]];
        on.DrawPolyline(round, new Color(0.01f, 0.03f, 0.04f, strength), 6, true);
        on.DrawPolyline(round, new Color(Kit.Corner, strength), 3, true);
    }

    /// <summary>Takes the plate from a key that stands on steel or on the dark ground of a picture. Pointed at it gets a lighter ground, chosen the blue ground and a line at its foot.</summary>
    public static void Bare(Button key, float side = 16)
    {
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
        {
            bool lit = state is "pressed" or "hover_pressed"; // no text
            var ground = new StyleBoxFlat { BgColor = lit ? new Color(Kit.Lit, 0.75f) : new Color(Kit.Rest, state == "hover" ? 0.16f : 0), BorderColor = Kit.Chosen, BorderWidthBottom = lit ? 3 : 0, ContentMarginLeft = side, ContentMarginRight = side }; // no text
            if (state == "hover") ground.SetCornerRadiusAll(4); // no text
            key.AddThemeStyleboxOverride(state, ground);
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
    public static void Line(CanvasItem on, Vector2 from, Vector2 to) => on.DrawLine(from, to, new Color(Kit.Corner, 0.45f), 2);
}

/// <summary>The foot of a page: steel from edge to edge, low where the small keys stand, high around the one golden key at its end.</summary>
public sealed partial class SlabFoot : Control
{
    public const float Low = 104, High = 152, Wide = 460;
    /// <summary>On the pages before a match the steel is flat from edge to edge, and the golden key small: what one chooses is large there, and not the key. docs/skirmish.md</summary>
    public const float Flat = 88, FlatWide = 312;

    /// <summary>The small keys, and the place of the golden one.</summary>
    public HBoxContainer Keys { get; private set; } = null!;
    public HBoxContainer Main { get; private set; } = null!;

    /// <summary>Without a golden key the steel stays low from edge to edge.</summary>
    private bool _rises, _flat;
    private Label? _why;
    private MarginContainer? _above;

    /// <summary>The foot of every page that was made by <see cref="Menu.Screen"/>: the way back stands first. The golden key, where a page has one, comes with <see cref="Begin"/>.</summary>
    /// <param name="body">What Menu.Screen has given.</param>
    public static SlabFoot Under(VBoxContainer body, Action back)
    {
        var above = body.GetParent<MarginContainer>();
        SlabFoot foot = On(above.GetParent<Control>(), back);
        foot._above = above;
        foot.MakeRoom();
        return foot;
    }

    /// <summary>The same for a page that has no such body.</summary>
    public static SlabFoot On(Control page, Action back)
    {
        SlabFoot foot = On(page);
        foot.Small(T("Back"), "back", back).Name = "Back"; // no text
        return foot;
    }

    private void MakeRoom() => _above?.AddThemeConstantOverride("margin_bottom", (int)(_rises ? High : Low) + (Menu.Tight ? 8 : 12)); // no text

    /// <summary>Puts it at the foot of a page.</summary>
    public static SlabFoot On(Control page, bool flat = false)
    {
        var foot = new SlabFoot { MouseFilter = MouseFilterEnum.Ignore, Name = "SlabFoot", _flat = flat }; // no text
        page.AddChild(foot);
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (foot.OffsetTop, foot.OffsetBottom) = (flat ? -Flat : -High, 0);
        foot.AddChild(foot.Keys = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.AddChild(foot.Main = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.Keys.AddThemeConstantOverride("separation", 8); // no text
        if (flat)
        {
            // Why it does not begin yet stands beside the key, not in it.
            foot.Main.AddThemeConstantOverride("separation", 20); // no text
            foot._why = Menu.Words(foot.Main, "", Kit.Text, Kit.Rest, Look.Strong);
            (foot._why.Name, foot._why.SizeFlagsHorizontal, foot._why.HorizontalAlignment) = ("Why", SizeFlags.ExpandFill, HorizontalAlignment.Right); // no text
            (foot._why.ClipText, foot._why.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        }
        foot.Resized += foot.Arrange;
        foot.Arrange();
        return foot;
    }

    private void Arrange()
    {
        bool rtl = Game.Language.Rtl;
        if (_flat)
        {
            Fit();
            float keep = Math.Min(Keys.GetCombinedMinimumSize().X, Room), rest = Size.X - keep - 32 - 40 - 24;
            (Keys.Size, Keys.Position) = (new Vector2(keep, Flat - 24), new Vector2(rtl ? Size.X - 24 - keep : 24, 12));
            (Main.Size, Main.Position) = (new Vector2(rest, Flat - 24), new Vector2(rtl ? 24 : Size.X - 24 - rest, 12));
            QueueRedraw();
            return;
        }
        float main = rtl ? 24 : Size.X - Wide - 24, keys = rtl && _rises ? Wide + 24 + 2 * Slab.Cut + 16 : 32;
        Fit();
        // First the size: from right to left a box grows to the left, away from its place.
        (Main.Size, Main.Position) = (new Vector2(Wide, High - 40), new Vector2(main, 20));
        (Keys.Size, Keys.Position) = (new Vector2(Room, Low - 24), new Vector2(keys, High - Low + 12));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_flat) { Slab.Paint(this, [new(-8, 0), new(Size.X + 8, 0), new(Size.X + 8, Flat + 8), new(-8, Flat + 8)]); return; }
        float step = High - Low, turn = Size.X - Wide - 48;
        Vector2[] all = !_rises ? [new(-8, step), new(Size.X + 8, step), new(Size.X + 8, High + 8), new(-8, High + 8)] : [new(-8, step), new(turn - step, step), new(turn, 0), new(Size.X + 8, 0), new(Size.X + 8, High + 8), new(-8, High + 8)];
        if (Game.Language.Rtl) for (int n = 0; n < all.Length; n++) all[n].X = Size.X - all[n].X;
        Slab.Paint(this, all);
    }

    /// <summary>A small key: only its sign and its name on the steel. The next one stands behind a thin line, or away from it behind a gap.</summary>
    /// <param name="lit">It is what is chosen, or it is on.</param>
    /// <param name="ends">It ends something: its words are red.</param>
    public Button Small(string name, string icon, Action press, bool lit = false, bool ends = false)
    {
        if (Keys.GetChildCount() > 0 && Keys.GetChild(-1) is Button) Keys.AddChild(new Groove { CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
        Button key = Menu.Key(Keys, name, press, 0, (_flat ? Flat : Low) - 24, size: Kit.Title, icon: icon);
        Slab.Bare(key);
        key.AddThemeStyleboxOverride("disabled", new StyleBoxFlat { DrawCenter = false, ContentMarginLeft = 16, ContentMarginRight = 16 }); // no text
        foreach (string part in (ReadOnlySpan<string>)["font_disabled_color", "icon_disabled_color"]) key.AddThemeColorOverride(part, Kit.Quiet); // no text
        if (ends)
        {
            foreach (string part in (ReadOnlySpan<string>)["font_color", "icon_normal_color", "font_pressed_color", "icon_pressed_color", "font_hover_pressed_color", "icon_hover_pressed_color"]) key.AddThemeColorOverride(part, Kit.Warning); // no text
            foreach (string part in (ReadOnlySpan<string>)["pressed", "hover_pressed"]) if (key.GetThemeStylebox(part) is StyleBoxFlat plate) (plate.BgColor, plate.BorderColor) = (new Color(Kit.Enemy.Darkened(0.75f), 0.75f), Kit.Enemy); // no text
        }
        (key.ToggleMode, key.ButtonPressed) = (lit, lit);
        _small.Add(key);
        Callable.From(_flat ? Arrange : Fit).CallDeferred();
        return key;
    }

    /// <summary>Its words are larger than those of the others.</summary>
    public static void Enlarge(Button key) => key.SetMeta(Large, true);
    private const string Large = "large"; // no text
    private static int Larger(int size) => size >= Kit.Title ? Kit.Page : size >= Kit.Text ? Kit.Title : Kit.Text;

    private readonly List<Button> _small = [];

    /// <summary>The page takes its keys away and puts others there.</summary>
    public void Forget() => _small.Clear();

    /// <summary>One key goes, and the line before it.</summary>
    public void Remove(Button key)
    {
        int at = key.GetIndex();
        if (at > 0 && Keys.GetChild(at - 1) is Groove line) { Keys.RemoveChild(line); line.QueueFree(); }
        Keys.RemoveChild(key);
        key.QueueFree();
        _small.Remove(key);
        Fit();
    }

    /// <summary>Only the way back stays.</summary>
    public void OnlyBack()
    {
        foreach (Node old in Keys.GetChildren().Skip(1)) { Keys.RemoveChild(old); old.QueueFree(); }
        _small.RemoveRange(1, _small.Count - 1);
    }

    // A long language, or large letters: smaller letters first, then only the words, or only the signs.
    private void Fit()
    {
        if (!IsInsideTree() || _small.Count == 0) return;
        foreach ((int size, bool both) in (ReadOnlySpan<(int, bool)>)[(Kit.Title, true), (Kit.Text, true), (Kit.Small, true), (Kit.Small, false)])
        {
            foreach (Button key in _small)
            {
                if (key.HasMeta(Word)) key.Text = both ? key.GetMeta(Word).AsString() : ""; // no text
                bool sign = both || key.HasMeta(Word);
                key.AddThemeFontSizeOverride("font_size", key.HasMeta(Large) ? Larger(size) : size); // no text
                key.AddThemeConstantOverride("icon_max_width", !sign ? 1 : (int)((both ? size : Kit.Title) * 1.15f)); // no text
                key.AddThemeConstantOverride("h_separation", key.Text != "" && sign ? 10 : 0); // no text
            }
            if (Keys.GetCombinedMinimumSize().X <= Room) break;
        }
    }

    private const string Word = "word"; // no text
    /// <summary>Where the foot has too little room this key is its sign alone. The page says its name under the mouse.</summary>
    public static Button ShrinksToSign(Button key) { key.SetMeta(Word, key.Text); return key; }

    private float Room => _flat ? Size.X - 88 - Main.GetChildren().OfType<Button>().Sum(b => b.GetCombinedMinimumSize().X + 20) - (_why!.Text == "" ? 0 : Math.Min(440, Look.Wide(_why.Text, Kit.Text, Look.Strong) + 64)) : _rises ? Size.X - Wide - 24 - 2 * Slab.Cut - 48 : Size.X - 64;

    private sealed partial class Groove : Control
    {
        public override void _Draw() => Slab.Line(this, new Vector2(1, 8), new Vector2(1, Size.Y - 8));
    }

    /// <summary>The golden key. It has this one size and place on every page that has this foot.</summary>
    /// <param name="about">With what it goes on, in one line.</param>
    public Button Begin(string name, Action press, string about = "")
    {
        if (_flat)
        {
            Button flat = Menu.Key(Main, name, press, FlatWide, Flat - 24, Menu.Kind.Main, about == "" ? Kit.Page : Kit.Title);
            if (about != "")
            {
                foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) if (flat.GetThemeStylebox(state) is var plate) (plate.ContentMarginTop, plate.ContentMarginBottom) = (0, 22); // no text
                Slab.Under(flat, about, 12, 12, 3, new Color(Kit.Ground, 0.9f), Look.Strong).HorizontalAlignment = HorizontalAlignment.Center;
            }
            MakeRoom();
            Arrange();
            return flat;
        }
        Button key = Menu.Key(Main, name, press, Wide, High - 40, Menu.Kind.Main, Kit.Vast);
        const float room = Wide - 2 * 36; // the letters never come near its edges
        if (Look.Wide(key.Text, Kit.Vast, Look.Title) > room) key.AddThemeFontSizeOverride("font_size", Menu.Letters(key.Text, Kit.Vast, room, Look.Title, true)); // no text
        key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rises = true;
        MakeRoom();
        Arrange();
        if (about == "") return key;
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) if (key.GetThemeStylebox(state) is var plate) (plate.ContentMarginTop, plate.ContentMarginBottom) = (0, 24); // no text
        Slab.Under(key, about, 16, 16, 10, new Color(Kit.Ground, 0.9f), Look.Strong).HorizontalAlignment = HorizontalAlignment.Center;
        return key;
    }

    /// <summary>On a flat foot: why the golden key rests, or what is missing. Empty: nothing.</summary>
    public void Why(string words, Color? colour = null)
    {
        if (_why == null) return;
        _why.Text = Shown(words);
        _why.AddThemeColorOverride("font_color", colour ?? Kit.Rest); // no text
        Arrange();
    }

    /// <summary>A line in the golden key that comes and goes while the page stands.</summary>
    /// <param name="line">Asked in every picture. Empty: no line.</param>
    public static void Says(Button key, Func<string> line) => key.AddChild(new Saying(key, line) { Name = "Says" }); // no text

    private sealed partial class Saying(Button key, Func<string> line) : Node
    {
        private Label? _words;
        private string _says = "";

        public override void _Process(double delta)
        {
            string says = line();
            if (says == _says) return;
            _says = says;
            _words ??= Slab.Under(key, says, 16, 16, 10, null, Look.Strong);
            (_words.Text, _words.HorizontalAlignment, _words.Visible) = (Shown(says), HorizontalAlignment.Center, says != "");
            _words.AddThemeColorOverride("font_color", key.Disabled ? Kit.Rest : new Color(Kit.Ground, 0.9f)); // no text
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) if (key.GetThemeStylebox(state) is var plate) (plate.ContentMarginTop, plate.ContentMarginBottom) = (0, says != "" ? 24 : 0); // no text
        }
    }

    /// <summary>The golden key goes, and the steel is low again. For a page that asks for something only now and then.</summary>
    public void Rest()
    {
        foreach (Node key in Main.GetChildren()) { Main.RemoveChild(key); key.QueueFree(); }
        _rises = false;
        MakeRoom();
        Arrange();
    }
}
