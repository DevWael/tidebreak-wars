using Godot;

namespace TidebreakWars.Game;

/// <summary>What all menus are made of: steel frames and buttons like those of the battle screen, headings, switches, key caps and the picture behind it all.</summary>
public static partial class Menu
{
    public static readonly Color Ink = new("eaf4f8"), Quiet = new("bdd0da"), Gold = new("f5b041"), Sea = new("8fdcf5"), Dark = new("050d14");

    // ---- Buttons and frames ----

    /// <summary>Main: the one thing to do on a screen. Danger: it ends something.</summary>
    public enum Kind { Plain, Main, Danger }

    private static readonly Dictionary<string, Plate> _plates = [];
    /// <summary>A steel plate with cut corners.</summary>
    /// <param name="chosen">It has the light of the sea along its foot: this is what is chosen now.</param>
    private static Plate Steel(string top, string foot, string edge, float side = 14, bool chosen = false, float strength = 1)
    {
        string name = $"{top}{foot}{edge}{side}{chosen}{strength}";
        if (!_plates.TryGetValue(name, out Plate? plate))
        {
            plate = _plates[name] = new Plate(Look.Drawn(48,
                $"<defs><linearGradient id='g' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='{top}'/><stop offset='1' stop-color='{foot}'/></linearGradient></defs>" +
                $"<path d='M7 1H41L47 7V41L41 47H7L1 41V7z' fill='url(#g)' fill-opacity='{Number(strength)}' stroke='#02070a' stroke-width='2'/>" +
                $"<path d='M7.4 2H40.6L46 7.4V40.6L40.600 46H7.4L2 40.600V7.4z' fill='none' stroke='{edge}' stroke-width='1.300'/>" +
                "<path d='M8 3.600H40' stroke='#fff' stroke-opacity='.22' stroke-width='1.200'/>" + (chosen ? "<path d='M9 44.400H39' stroke='#8fdcf5' stroke-width='2.600'/>" : "")), 48, 12);
        }
        var copy = (Plate)plate.Duplicate();
        copy.Take(plate);
        copy.ContentMarginLeft = copy.ContentMarginRight = side;
        copy.ContentMarginTop = copy.ContentMarginBottom = 4;
        return copy;
    }

    /// <summary>The ground of a plain key, for a tile that draws one on itself. Pointed at it is only lighter: a white frame belongs to the controller.</summary>
    public static StyleBox Plain(bool hot) => hot ? Steel("#44697d", "#264555", "#587382") : Steel("#27414f", "#12222c", "#587382");

    /// <summary>The same for what is chosen, and for what does not work now.</summary>
    public static StyleBox Lit() => Steel("#2b7fae", "#174a6b", "#8fdcf5", chosen: true);
    public static StyleBox Idle() => Steel("#15242d", "#0c171e", "#2a3b46");

    private static string Number(float value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static Texture2D? _frame;

    /// <summary>The ground of a panel: dark glass in a steel edge with cut corners, and a plate that holds each of them.</summary>
    public static StyleBox Frame(float sides = 28, float above = 22)
    {
        string plate = $"<path d='M9.300 1.800H20L16.500 6H11.200L6 11.200V16.500L1.800 20V9.300z' fill='#{Kit.Corner.ToHtml(false)}' stroke='#03080b' stroke-width='.8'";
        _frame ??= Look.Drawn(Look.FrameSide,
            "<defs><linearGradient id='g' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#1a303d'/><stop offset='.35' stop-color='#0b1a23'/><stop offset='1' stop-color='#050d13'/></linearGradient></defs>" +
            "<path d='M9 1.500H63L70.500 9V63L63 70.500H9L1.500 63V9z' fill='url(#g)' fill-opacity='.97' stroke='#03080b' stroke-width='3'/>" +
            "<path d='M9.500 2.500H62.500L69.500 9.500V62.500L62.500 69.500H9.500L2.500 62.500V9.500z' fill='none' stroke='#4d6472' stroke-width='1.600'/>" +
            $"{plate}/>{plate} transform='matrix(-1 0 0 1 72 0)'/>{plate} transform='matrix(1 0 0 -1 0 72)'/>{plate} transform='matrix(-1 0 0 -1 72 72)'/>");
        var frame = new Plate(_frame, Look.FrameSide, Look.Corner);
        (frame.ContentMarginLeft, frame.ContentMarginRight, frame.ContentMarginTop, frame.ContentMarginBottom) = (sides, sides, above, above);
        return frame;
    }

    /// <summary>Gives a button the look of the menus. A button that can stay down shows with the light of the sea that it is chosen.</summary>
    public static void Dress(Button button, Kind kind = Kind.Plain, int size = 20, float side = 16, bool option = false)
    {
        button.FocusMode = Control.FocusModeEnum.None;
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        // What ends something stays red, only darker: blue would say that it is chosen and safe.
        StyleBox pressed = kind switch { Kind.Main => Steel("#e2931f", "#c97c12", "#fff0c4", side), Kind.Danger => Steel("#401815", "#1c0909", "#c4604f", side), _ => Steel("#2b7fae", "#174a6b", "#8fdcf5", side, true) };
        button.AddThemeStyleboxOverride("normal", kind switch { Kind.Main => Steel("#ffcf73", "#e2931f", "#fff0c4", side), Kind.Danger => Steel("#5a2520", "#2b100f", "#c4604f", side), _ => Steel("#27414f", "#12222c", "#587382", side) });
        button.AddThemeStyleboxOverride("hover", kind switch { Kind.Main => Steel("#ffe7b3", "#fbbd57", "#fff0c4", side), Kind.Danger => Steel("#93392e", "#571d18", "#c4604f", side), _ => Steel("#44697d", "#264555", "#587382", side) });
        button.AddThemeStyleboxOverride("pressed", pressed);
        button.AddThemeStyleboxOverride("hover_pressed", pressed);
        button.AddThemeStyleboxOverride("disabled", Steel("#15242d", "#0c171e", "#2a3b46", side));
        Color ink = kind == Kind.Main ? new Color("1d1200") : Ink;
        foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color"]) button.AddThemeColorOverride(state, ink);
        button.AddThemeColorOverride("font_disabled_color", new Color(Quiet, 0.5f));
        button.AddThemeColorOverride("icon_disabled_color", new Color(Quiet, 0.5f));
        button.AddThemeFontOverride("font", option ? Look.Strong : Look.Title);
        button.AddThemeFontSizeOverride("font_size", size);
    }

    /// <summary>A button. What does something is written in capitals; what is one of several choices looks like normal text.</summary>
    /// <param name="icon">One of <see cref="Icons"/>, left of the words.</param>
    /// <param name="option">A choice or the name of a page, not an action.</param>
    public static Button Key(Container into, string text, Action press, float wide = 0, float high = 42, Kind kind = Kind.Plain, int size = 20, string icon = "", bool option = false)
    {
        (size, high) = (Kit.Letters(size), Kit.Height(high));
        if (wide > 0 && text != "") size = Letters(option ? text : Shown(text).Caps(), size, wide - (text == "" ? 16 : 32) - (icon == "" ? 0 : size * 1.15f + 10), option ? Look.Strong : Look.Title);
        var button = new Button { Text = option ? Shown(text) : Shown(text).Caps(), CustomMinimumSize = new Vector2(wide, high), ToggleMode = option };
        Dress(button, kind, size, text == "" ? 8 : 16, option);
        if (icon != "")
        {
            button.Icon = Icons.Get(Icons.Way(icon), 48);
            button.AddThemeConstantOverride("icon_max_width", (int)(size * 1.15f));
            button.AddThemeConstantOverride("h_separation", 10);
            if (text == "") button.IconAlignment = HorizontalAlignment.Center;
        }
        button.MouseEntered += () => { if (!button.Disabled) Main.Point(); };
        button.Pressed += Main.Click;
        button.Pressed += press;
        if (kind == Kind.Main) button.SetMeta(PadMenus.Main, true);
        into.AddChild(button);
        return button;
    }

    /// <summary>A row of buttons of which one is down.</summary>
    public static Button[] Choice(Container into, string[] options, int chosen, Action<int> choose, float wide = 0, float high = 40, int size = 18)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        into.AddChild(row);
        var group = new ButtonGroup();
        var keys = new Button[options.Length];
        for (int n = 0; n < options.Length; n++)
        {
            int option = n;
            Button key = keys[n] = Key(row, options[n], () => choose(option), wide, high, size: size, option: true);
            if (wide == 0) key.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            key.ButtonGroup = group;
            key.SetPressedNoSignal(n == chosen);
        }
        return keys;
    }

    /// <summary>A choice that explains itself: its name, and below it what it means. So nobody has to choose something to learn what it does.</summary>
    public static Button Option(Container into, string name, string about, bool chosen, ButtonGroup group, Action press, float high = 66)
    {
        Button key = Key(into, name, press, 0, high, size: 21, option: true);
        (key.SizeFlagsHorizontal, key.Alignment, key.ButtonGroup) = (Control.SizeFlags.ExpandFill, HorizontalAlignment.Left, group);
        key.SetPressedNoSignal(chosen);
        if (about == "") return key;
        // The name stands in the upper part, so that there is room for the words below.
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) key.GetThemeStylebox(state).ContentMarginBottom = high - 38;
        Label words = Words(key, about, 18, new Color("d3e2ea"));
        words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        words.VerticalAlignment = VerticalAlignment.Top;
        words.AddThemeConstantOverride("line_spacing", 0);
        words.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        (words.OffsetLeft, words.OffsetRight, words.OffsetTop) = (16, -12, 33);
        return key;
    }

    /// <summary>A panel over the whole screen, for a choice that is not made every time. What is behind it gets dark, and a click there closes it.</summary>
    public static (Control Root, VBoxContainer Body) Window(Control over, string title, float wide, Action close)
    {
        (Control root, VBoxContainer body) = Over(over, wide, close);
        Heading(body, title, Kit.Page);
        Line(body);
        VBoxContainer inside = Column(body, 12);
        // As on every page: what brings one on is golden and stands at the end of the foot.
        HBoxContainer foot = Row(body, 12);
        foot.Name = "Foot"; // no text
        Gap(foot);
        Key(foot, T("Done"), close, 220, Kit.High, Kind.Main, Kit.Title);
        return (root, inside);
    }

    /// <summary>The same panel for a question about something that cannot be undone. Its answers go into the body. A click beside it means no.</summary>
    public static (Control Root, VBoxContainer Body) Question(Control over, string title, float wide, Action close)
    {
        (Control root, VBoxContainer body) = Over(over, wide, close);
        HBoxContainer head = Row(body, 14);
        Sign(head, "warning", 36, new Color("ff9a86"));
        Heading(head, title, 34);
        return (root, body);
    }

    private static (Control Root, VBoxContainer Body) Over(Control over, float wide, Action close)
    {
        var root = new Control { Theme = Theme, MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        over.AddChild(root);
        var shade = new ColorRect { Color = new Color(0.005f, 0.02f, 0.032f, 0.90f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);
        root.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true }) close(); };
        var centre = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(centre);
        // Every window comes in the same short way.
        root.Modulate = new Color(1, 1, 1, 0);
        root.CreateTween().TweenProperty(root, "modulate:a", 1f, 0.12f); // no text
        return (root, Panel(centre, Tight ? 10 : 14, wide, sides: 32, above: Tight ? 20 : 26));
    }

    /// <summary>A small quiet button without a frame, for what few people need.</summary>
    public static Button Link(Container into, string text, Action press, int size = 18)
    {
        var button = new Button { Text = Shown(text), FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) button.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = new Color(Dark, state == "normal" ? 0 : 0.8f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 3, ContentMarginBottom = 4 });
        button.AddThemeColorOverride("font_color", Quiet);
        button.AddThemeColorOverride("font_hover_color", Ink);
        button.AddThemeFontOverride("font", Look.Strong);
        button.AddThemeFontSizeOverride("font_size", Kit.Letters(size));
        button.Pressed += Main.Click;
        button.Pressed += press;
        into.AddChild(button);
        return button;
    }

    // ---- Words ----

    /// <summary>Facts beside each other, each in the language of the player: "Egypt, 12:34". What is empty is left out.</summary>
    public static string Facts(params ReadOnlySpan<string> facts)
    {
        var said = new List<string>();
        foreach (string fact in facts) if (fact != "") said.Add(Language.Apart(Shown(fact)));
        return string.Join(Language.Now.Id switch { "ar" or "fa" => "، ", "zh" => "，", "ja" => "、", _ => ", " }, said);
    }

    /// <summary>The size of letters with which a text fits into its room. The rooms were made for English, which keeps its size.</summary>
    /// <param name="always">English too: for a sentence, which can be longer than any room.</param>
    public static int Letters(string text, int size, float room, Font font, bool always = false)
    {
        if (Language.IsEnglish && !always) return size;
        string[] lines = Shown(text).Split('\n');
        while (size > Look.Least && lines.Any(l => Look.Wide(l, size, font) > room)) size--;
        return size;
    }

    public static Label Words(Node into, string text, int size, Color? colour = null, Font? font = null, float wrap = 0)
    {
        var label = new Label { Text = wrap > 0 ? Look.Together(Shown(text)) : Shown(text), VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", Kit.Letters(size));
        label.AddThemeColorOverride("font_color", colour ?? Ink);
        label.AddThemeConstantOverride("line_spacing", 3);
        if (font != null) label.AddThemeFontOverride("font", font);
        if (wrap > 0) (label.AutowrapMode, label.CustomMinimumSize, label.VerticalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(wrap, 0), VerticalAlignment.Top);
        into.AddChild(label);
        return label;
    }

    /// <summary>The heading of a part of a panel.</summary>
    public static Label Heading(Node into, string text, int size = 24, Color? colour = null) => Words(into, Shown(text).Caps(), size, colour ?? Ink, Look.Title);

    /// <summary>A small name above or beside something.</summary>
    public static Label Tag(Node into, string text, Color? colour = null, int size = 18) => Words(into, Shown(text).Caps(), size, colour ?? new Color("c3d5de"), Look.Title);

    /// <summary>A name and beside it, smaller, what there is to say about it. The second part is cut before it makes the panel wider.</summary>
    public static Label Named(Container into, string name, string about = "", Color? colour = null)
    {
        HBoxContainer row = Row(into, 14);
        row.CustomMinimumSize = new Vector2(0, 26);
        Tag(row, name, colour ?? Ink, 20);
        Label words = Words(row, about, 18, new Color("d3e2ea"));
        (words.SizeFlagsHorizontal, words.ClipText, words.TextOverrunBehavior) = (Control.SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
        return words;
    }

    /// <summary>A key as it looks on the keyboard: the same sign as in a battle, see Look.Cap.</summary>
    public static Control Cap(Container into, string text, int size = Kit.Small)
    {
        var cap = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var style = new StyleBoxFlat { BgColor = new Color(Dark, 0.85f), BorderColor = new Color(Quiet, 0.65f), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 1, ContentMarginBottom = 2, BorderWidthBottom = 3, BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1 };
        style.SetCornerRadiusAll(4);
        cap.AddThemeStyleboxOverride("panel", style);
        into.AddChild(cap);
        Words(cap, text, size, Ink, Look.Strong).HorizontalAlignment = HorizontalAlignment.Center;
        cap.CustomMinimumSize = new Vector2(30, 0);
        return cap;
    }

    // ---- Boxes ----

    public static HBoxContainer Row(Container into, int gap = 12)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Gap(gap));
        into.AddChild(row);
        return row;
    }

    public static VBoxContainer Column(Container into, int gap = 10, bool fills = false)
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (fills) column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.AddThemeConstantOverride("separation", Kit.Gap(gap));
        into.AddChild(column);
        return column;
    }

    /// <summary>A panel in a steel frame, and what goes inside, from top to bottom.</summary>
    public static VBoxContainer Panel(Container into, int gap = 12, float wide = 0, bool fills = false, float sides = 28, float above = 22)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(wide, 0) };
        if (fills) frame.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        frame.AddThemeStyleboxOverride("panel", Frame(sides, above));
        into.AddChild(frame);
        return Column(frame, gap);
    }

    /// <summary>A flat field on a panel, for one line of a list or one card.</summary>
    public static PanelContainer Field(Container into, float sides = 16, float above = 6, Color? edge = null)
    {
        var field = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        var style = new StyleBoxFlat { BgColor = new Color(0.55f, 0.78f, 0.90f, 0.065f), BorderColor = edge ?? new Color(0.55f, 0.75f, 0.84f, 0.16f), ContentMarginLeft = sides, ContentMarginRight = sides, ContentMarginTop = above, ContentMarginBottom = above };
        style.SetCornerRadiusAll(4);
        style.SetBorderWidthAll(1);
        field.AddThemeStyleboxOverride("panel", style);
        into.AddChild(field);
        return field;
    }

    public static void Line(Container into)
    {
        into.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore });
    }

    /// <summary>Takes the room that is left.</summary>
    public static void Gap(Container into) => into.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

    /// <summary>A picture that keeps its own proportions, or fills its room when it may be cut.</summary>
    public static TextureRect Picture(Container into, Texture2D? picture, float wide, float high, bool cut = false) => Put(into, new TextureRect { Texture = picture }, wide, high, cut);
    /// <summary>The same of a large one, which comes softly when it is there.</summary>
    public static TextureRect PictureSoon(Container into, string name, float wide, float high, bool cut = false) => Put(into, new SoftPicture(() => Handed.PictureSoon(name)), wide, high, cut);

    private static TextureRect Put(Container into, TextureRect rect, float wide, float high, bool cut)
    {
        (rect.ExpandMode, rect.StretchMode) = (TextureRect.ExpandModeEnum.IgnoreSize, cut ? TextureRect.StretchModeEnum.KeepAspectCovered : TextureRect.StretchModeEnum.KeepAspectCentered);
        (rect.CustomMinimumSize, rect.ClipContents, rect.MouseFilter, rect.SizeFlagsVertical) = (new Vector2(wide, high), cut, Control.MouseFilterEnum.Ignore, Control.SizeFlags.ShrinkCenter);
        into.AddChild(rect);
        return rect;
    }

    /// <summary>A small picture of <see cref="Icons"/> beside words.</summary>
    public static TextureRect Sign(Container into, string icon, float side, Color colour)
    {
        TextureRect sign = Picture(into, Icons.Get(icon, 64), side, side);
        sign.Modulate = colour;
        return sign;
    }

    /// <summary>The picture of a unit or building. It fills its room.</summary>
    public static TextureRect Unit(Node into, Texture2D? picture, float wide = 0, float high = 0)
    {
        var rect = new TextureRect { Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, CustomMinimumSize = new Vector2(wide, high), MouseFilter = Control.MouseFilterEnum.Ignore };
        into.AddChild(rect);
        return rect;
    }

    // ---- Whole screens ----

    /// <summary>Whether text and panels are so large, or the window so flat, that everything must stand closer together.</summary>
    public static bool Tight => ((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size.Y < 1000;

    /// <summary>The dark band with the name of the screen and its pages.</summary>
    public static float HeadHigh => Tight ? 74 : 112;

    /// <summary>A screen of the menu: the picture behind it, its name at the upper left, and the room below for what it shows.</summary>
    /// <param name="over">A battle is behind it, so it needs no picture.</param>
    public static (Control Root, VBoxContainer Body) Screen(string picture, string title, bool over = false, float dark = 0.60f)
    {
        Control root = Ground(picture, over, dark);
        var edges = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 60), ("right", 60), ("top", Tight ? 8 : 20), ("bottom", Tight ? 16 : 28)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        // A dark band carries the name of the screen, whatever is behind it.
        var band = new Band { MouseFilter = Control.MouseFilterEnum.Ignore };
        band.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        band.OffsetBottom = HeadHigh;
        root.AddChild(band);
        root.AddChild(edges);
        VBoxContainer all = Column(edges, Tight ? 10 : 16);
        HBoxContainer head = Row(all, 18);
        head.AddChild(new Emblem { CustomMinimumSize = new Vector2(58, 58) });
        Heading(head, title, Tight ? 38 : 44);
        head.CustomMinimumSize = new Vector2(0, Tight ? 64 : 90);
        return (root, all);
    }

    /// <summary>Where the pages of a screen stand, on every screen: in the head, at the other end from its name.</summary>
    public static HBoxContainer Head(VBoxContainer body)
    {
        HBoxContainer head = body.GetChild<HBoxContainer>(0);
        Gap(head);
        HBoxContainer row = Row(head, 6);
        row.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return row;
    }

    private sealed partial class Band : Control
    {
        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.012f, 0.035f, 0.055f, 0.80f));
            DrawRect(new Rect2(0, Size.Y - 2, Size.X, 1), Kit.Corner);
            DrawRect(new Rect2(0, Size.Y - 1, Size.X, 1), new Color(0, 0, 0, 0.8f));
        }
    }

    /// <summary>How dark the battle is behind a menu.</summary>
    public const float OverBattle = 0.58f;

    /// <summary>The empty ground of a screen: a picture, or a shade over the battle.</summary>
    public static Control Ground(string picture, bool over = false, float dark = 0.60f)
    {
        var root = new Control { Theme = Theme, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (over) { var shade = new ColorRect { Color = new Color(0.012f, 0.035f, 0.055f, dark), MouseFilter = Control.MouseFilterEnum.Ignore }; shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); root.AddChild(shade); }
        else root.AddChild(new Backdrop(picture, dark));
        return root;
    }

    // ---- Switches, sliders and scroll bars ----

    private static Theme? _theme;

    /// <summary>For the parts that Godot draws by itself.</summary>
    public static Theme Theme => _theme ??= MakeTheme();

    /// <summary>After another language was chosen: the switches turn round.</summary>
    internal static void ForgetTheme() => _theme = null;

    private static Theme MakeTheme()
    {
        var theme = new Theme();
        Texture2D Drawing(int wide, int high, string shapes)
        {
            var image = new Image();
            image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{wide}' height='{high}' viewBox='0 0 {wide} {high}'>{shapes}</svg>", 3);
            image.GenerateMipmaps();
            var picture = Handed.Texture(image);
            picture.SetSizeOverride(new Vector2I(wide, high));
            return picture;
        }
        string Knob(string ring) => $"<path d='M8 2H18L24 8V22L18 28H8L2 22V8z' fill='#dfeaf0' stroke='#02070a' stroke-width='2'/><path d='M8.500 3.500H17.500L22.500 8.500V21.500L17.500 26.500H8.500L3.500 21.500V8.500z' fill='#a8bcc7' stroke='{ring}' stroke-width='2'/><path d='M10 10V20M13 10V20M16 10V20' stroke='#33505f' stroke-width='1.500'/>";
        theme.SetIcon("grabber", "HSlider", Drawing(26, 30, Knob("#dfeaf0")));
        theme.SetIcon("grabber_highlight", "HSlider", Drawing(26, 30, Knob("#f5b041")));
        StyleBoxFlat Bar(string colour, string edge, float high)
        {
            var bar = new StyleBoxFlat { BgColor = new Color(colour), BorderColor = new Color(edge), ContentMarginTop = high / 2, ContentMarginBottom = high / 2 };
            bar.SetBorderWidthAll(1);
            bar.SetCornerRadiusAll(3);
            return bar;
        }
        theme.SetStylebox("slider", "HSlider", Bar("0a161d", "3c5563", 12));
        theme.SetStylebox("grabber_area", "HSlider", Bar("2f87b7", "8fdcf5", 12));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Bar("3f9dd0", "c5eefc", 12));
        // A tick or a cross says how it stands, the same in every language: colour alone is not enough. The knob goes the way of the writing.
        const string plate = "<path d='M7 1H71L77 7V25L71 31H7L1 25V7z' ";
        string ways = Language.Rtl ? "<g transform='matrix(-1 0 0 1 78 0)'>" : "<g>";
        Texture2D on = Drawing(78, 32, plate + "fill='#1f6f9c' stroke='#8fdcf5' stroke-width='1.600'/>" + ways + "<path d='M54 5H69L73 9V23L69 27H54L50 23V9z' fill='#eaf4f8'/></g><path fill='none' stroke='#fff' stroke-width='3' d='" + (Language.Rtl ? "M44 16.500l5 5L59 10.500" : "M19 16.500l5 5L34 10.500") + "'/>");
        Texture2D off = Drawing(78, 32, plate + "fill='#101c23' stroke='#5a7280' stroke-width='1.600'/>" + ways + "<path d='M9 5H24L28 9V23L24 27H9L5 23V9z' fill='#7d929d'/><path fill='none' stroke='#a9bfca' stroke-width='2.800' d='M46 10.500l11 11M57 10.500l-11 11'/></g>");
        foreach (string mirrored in (ReadOnlySpan<string>)["", "_mirrored"])
        {
            theme.SetIcon("checked" + mirrored, "CheckButton", on); theme.SetIcon("unchecked" + mirrored, "CheckButton", off);
            theme.SetIcon("checked_disabled" + mirrored, "CheckButton", on); theme.SetIcon("unchecked_disabled" + mirrored, "CheckButton", off);
        }
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "focus", "disabled"]) theme.SetStylebox(state, "CheckButton", new StyleBoxEmpty());
        theme.SetStylebox("scroll", "VScrollBar", new StyleBoxFlat { BgColor = new Color("0a161d"), ContentMarginLeft = 5, ContentMarginRight = 5 });
        foreach ((string state, string colour) in (ReadOnlySpan<(string, string)>)[("grabber", "3f5c6b"), ("grabber_highlight", "7fa3b5"), ("grabber_pressed", "f5b041")]) theme.SetStylebox(state, "VScrollBar", new StyleBoxFlat { BgColor = new Color(colour) });
        return theme;
    }

    /// <summary>A switch with a tick or a cross on it.</summary>
    public static CheckButton Switch(Container into, bool on, Action<bool> turn)
    {
        var button = new CheckButton { ButtonPressed = on, FocusMode = Control.FocusModeEnum.None, MouseFilter = Control.MouseFilterEnum.Pass, MouseDefaultCursorShape = Control.CursorShape.PointingHand, CustomMinimumSize = new Vector2(82, 36) };
        button.Toggled += now => { Main.Click(); turn(now); };
        into.AddChild(button);
        return button;
    }
}

/// <summary>A box that is put together from nine pieces of one picture, so that its corners keep their shape at every size.</summary>
public sealed partial class Plate : StyleBox
{
    private Texture2D _picture = null!;
    private float _side, _corner;

    public Plate() { }
    /// <param name="side">How wide the picture was drawn, in units of the screen.</param>
    public Plate(Texture2D picture, float side, float corner) => (_picture, _side, _corner) = (picture, side, corner);

    public void Take(Plate other) => (_picture, _side, _corner) = (other._picture, other._side, other._corner);

    public override void _Draw(Rid to, Rect2 box) =>
        Look.Pieces(box, _side, _corner, _picture.GetWidth() / _side, (place, from) => RenderingServer.CanvasItemAddTextureRectRegion(to, place, _picture.GetRid(), from));
}

/// <summary>The sign of the game: a needle over a wave, in a ring.</summary>
public sealed partial class Emblem : Control
{
    private static Texture2D? _picture;

    public override void _Ready() => (MouseFilter, TextureFilter, SizeFlagsVertical) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, SizeFlags.ShrinkCenter);

    public override void _Draw()
    {
        _picture ??= Look.Drawn(160, "<circle cx='80' cy='80' r='71' fill='#06141d' fill-opacity='.85' stroke='#f5b041' stroke-width='8'/><path d='M20 95Q35 79 50 95T80 95T110 95T140 95' fill='none' stroke='#8fdcf5' stroke-width='10' stroke-linecap='round'/>" +
            "<path d='M34 118Q46 106 58 118T82 118T106 118T126 118' fill='none' stroke='#4fb4f0' stroke-width='7' stroke-linecap='round'/><path d='M80 18L99 78L80 66L61 78Z' fill='#f5b041'/>");
        DrawTextureRect(_picture, new Rect2(Vector2.Zero, Size), false);
    }
}

/// <summary>The picture behind a menu. It moves very slowly, and it is darker where words stand.</summary>
/// <param name="name">Of a picture in assets/menu.</param>
/// <param name="dark">How dark all of it is.</param>
/// <param name="shade">How far the dark ground of a list at the left reaches, or 0.</param>
/// <param name="name">The picture, or null when something else lies below and only the shade is needed.</param>
public sealed partial class Backdrop(string? name, float dark, float shade = 0) : Control
{
    private Texture2D? _picture = name == null ? null : Handed.PictureSoon(name);
    private float _seen = 1; // it comes softly when it was not there at once
    private static double _clock; // it goes on when the next screen has the same picture

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        if (_picture == null && name != null) (_picture, _seen) = (Handed.PictureSoon(name), 0); else _seen = Math.Min(1, _seen + (float)delta * 5);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Language.Rtl) DrawSetTransformMatrix(new Transform2D(-1, 0, 0, 1, Size.X, 0)); // the menu stands at the right, so the ship and the tank go to the left
        if (_picture != null && _seen < 1) DrawRect(new Rect2(Vector2.Zero, Size), new Color("0b2230")); // the sea at night, until it is there
        if (_picture != null) DrawPicture(_picture);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.012f, 0.040f, 0.062f, dark));
        Color deep = new(0.012f, 0.035f, 0.055f, 0.94f), clear = new(deep, 0);
        if (shade > 0)
        {
            Fade(new Rect2(0, 0, shade * 0.62f, Size.Y), deep, new Color(deep, 0.86f), true);
            Fade(new Rect2(shade * 0.62f, 0, shade * 0.75f, Size.Y), new Color(deep, 0.86f), clear, true);
        }
        Fade(new Rect2(0, 0, Size.X, 150), new Color(deep, 0.62f), clear, false);
        Fade(new Rect2(0, Size.Y - 220, Size.X, 220), clear, new Color(deep, 0.72f), false);
    }

    private void DrawPicture(Texture2D picture)
    {
        Vector2 size = picture.GetSize();
        float scale = Math.Max(Size.X / size.X, Size.Y / size.Y) * 1.06f, turn = (float)_clock * 0.045f;
        Vector2 spare = size * scale - Size;
        DrawTextureRect(picture, new Rect2(-spare / 2 + new Vector2(Mathf.Sin(turn) * 0.5f * Size.X * 0.05f, Mathf.Cos(turn * 0.7f) * 0.5f * Size.Y * 0.05f), size * scale), false, new Color(1, 1, 1, _seen));
    }

    private void Fade(Rect2 box, Color from, Color to, bool across) => DrawPolygon([box.Position, new(box.End.X, box.Position.Y), box.End, new(box.Position.X, box.End.Y)], across ? [from, to, to, from] : [from, from, to, to]);
}
