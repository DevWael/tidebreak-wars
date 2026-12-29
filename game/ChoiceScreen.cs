using Godot;

namespace TidebreakWars.Game;

/// <summary>What the set-up and the table of a match together share: the fields of the rows of players, the list that opens below a field, the window of the countries, and the way through all of it with the keys.</summary>
public abstract partial class ChoiceScreen : Control
{
    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private protected bool _tight;
    private protected Control? _window;
    private protected Action? _leave; // what Esc does in the window, when it is not just to close it
    private protected readonly Dictionary<string, SetupScreen.FlagKey> _other = [];
    /// <summary>The colour of what is left to chance.</summary>
    private protected static readonly Color Open = new("dfe9ef");

    /// <summary>Closes the window and shows what was chosen in it.</summary>
    private protected abstract void Close();
    /// <summary>A list was closed, with or without a choice.</summary>
    private protected virtual void ListClosed() { }

    private protected Control? _list;
    private protected Control? _under; // the field whose list is open
    private protected bool _byKeys;    // the last press was a key: then it shows which button has the focus

    /// <summary>A small field with what is chosen. A press opens the list.</summary>
    private protected sealed partial class FieldKey(Action<CanvasItem, Rect2> paint) : SetupScreen.Tile
    {
        /// <summary>It stands on a picture, not on a panel.</summary>
        public bool Firm { get; init; }
        protected override bool Bare => Firm || base.Bare;

        protected override void Paint()
        {
            if (Firm) DrawStyleBox(Menu.Plain(IsHovered()), new Rect2(Vector2.Zero, Size));
            Color ink = IsHovered() ? Colors.White : Rests ? new Color(Kit.Quiet, 0.55f) : Kit.Chosen;
            paint(this, new Rect2(4, 4, Size.X - (Disabled && Plate == null ? 8 : 26), Size.Y - 8));
            if (Disabled) return; // it only shows what somebody else has chosen
            Vector2 at = new(Size.X - 15, Size.Y / 2 + 1);
            DrawPolyline([at + new Vector2(-5, -3), at + new Vector2(0, 3), at + new Vector2(5, -3)], ink, 2.2f, true);
        }
    }

    /// <summary>One line of a list.</summary>
    /// <param name="who">Who has it already, or nothing.</param>
    /// <param name="paint">The sign before the name, or nothing.</param>
    private protected sealed partial class ListKey(string name, string who, Action<CanvasItem, Rect2>? paint, bool chosen) : SetupScreen.Tile
    {
        private const float Tick = 34;
        private readonly float _left = paint == null ? 14 : 50;

        /// <summary>The room that it needs for its words.</summary>
        public float Wants => _left + Math.Max(Look.Wide(name, Kit.Text, Look.Strong) + Tick, Look.Wide(who, Kit.Small, Look.Letters) + 14);

        public override void _Ready() { base._Ready(); Chosen = chosen; SetMeta(Says, name); }

        protected override void Paint()
        {
            Color ink = Disabled ? new Color(Kit.Quiet, 0.6f) : Kit.Rest;
            paint?.Invoke(this, new Rect2(8, 0, 34, Size.Y));
            Look.Plain(this, new Vector2(_left, Size.Y / 2 + (who == "" ? 8 : -3)), name, Menu.Letters(name, Kit.Text, Size.X - _left - (chosen ? Tick : 8), Look.Strong, true), ink, font: Look.Strong);
            if (who != "") Look.Plain(this, new Vector2(_left, Size.Y / 2 + 19), who, Menu.Letters(who, Kit.Small, Size.X - _left - 8, Look.Letters, true), new Color(Kit.Quiet, Disabled ? 0.75f : 1));
        }
    }

    /// <summary>For the self-test: what a line of a list says, all that the list of a field can say, and what stands in it.</summary>
    internal const string Says = "says", Lists = "lists", Stands = "stands"; // no text

    private protected static void PaintColour(CanvasItem on, Rect2 room, int? colour)
    {
        if (colour is not { } n) { PaintDisc(on, room, null, null); return; }
        var plate = new Rect2(room.GetCenter() - new Vector2(15, 11), new Vector2(30, 22));
        on.DrawRect(plate.Grow(2), Menu.Dark);
        on.DrawRect(plate, Sides.Shade(n));
        on.DrawRect(plate, new Color(1, 1, 1, 0.55f), false, 1.2f);
    }

    private protected Button Field(Control row, string name, float wide, bool on, Action<CanvasItem, Rect2> paint, Action<Control> open, bool firm = false)
    {
        var key = new FieldKey(paint) { Name = name, Firm = firm, CustomMinimumSize = new Vector2(wide, firm ? Kit.High : Kit.Low), Disabled = !on };
        key.Pressed += () => { Main.Click(); open(key); };
        row.AddChild(key);
        return key;
    }

    /// <summary>A field with a word in it.</summary>
    private protected Button WordField(Control row, string name, float wide, bool on, string word, Action<Control> open, string icon = "", bool firm = false) =>
        Field(row, name, wide, on, (on, room) => PaintWord(on, room, icon, word, Kit.Rest), open, firm);

    /// <summary>A word with its sign before it, or alone: how somebody plays, or whether he is ready.</summary>
    private protected static void PaintWord(CanvasItem on, Rect2 room, string icon, string word, Color colour)
    {
        float left = room.Position.X + (icon == "" ? 8 : 32);
        if (icon != "") Look.Icon(on, icon, new Vector2(room.Position.X + 15, room.GetCenter().Y), 22, colour);
        Look.Plain(on, new Vector2(left, room.GetCenter().Y + Kit.Text * 0.36f), Shown(word), Menu.Letters(word, Kit.Text, room.End.X - left - 2, Look.Strong, true), colour, font: Look.Strong);
    }

    /// <summary>The room for the picture of the map. Where the map has another shape than its room, the sea around it goes on, out of focus.</summary>
    private protected sealed partial class MapRoom : Control
    {
        private readonly Texture2D _picture;
        public TextureRect Map { get; }
        private Vector2 _of;

        public MapRoom(Texture2D picture)
        {
            (_picture, SizeFlagsVertical, MouseFilter) = (picture, SizeFlags.ExpandFill, MouseFilterEnum.Ignore);
            AddChild(_around);
            _around.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _around.Material = new ShaderMaterial { Shader = _mirror };
            AddChild(Map = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Linear, Texture = picture });
            Resized += Fit;
        }

        public override void _Process(double delta) { if (_picture.GetSize() != _of) Fit(); }

        private void Fit()
        {
            _of = _picture.GetSize();
            Vector2 size = _of.X > 0 ? _of * Math.Min(Size.X / _of.X, Size.Y / _of.Y) : Size;
            (Map.Size, Map.Position) = (size, ((Size - size) / 2).Round());
            _around.Visible = _of.X > 0;
            var mirror = (ShaderMaterial)_around.Material;
            mirror.SetShaderParameter("map", _picture); // no text
            mirror.SetShaderParameter("room", Size / size.Max(Vector2.One)); // no text
        }

        // Beyond its edges the map is mirrored, darker and out of focus: nothing ends there, and nobody takes it for a part of the map.
        private readonly ColorRect _around = new() { MouseFilter = MouseFilterEnum.Ignore };
        private static readonly Shader _mirror = new() { Code = "shader_type canvas_item;\n#include \"res://flat_light.gdshaderinc\"\nuniform sampler2D map : filter_linear; uniform vec2 room; void fragment() { vec2 at = (UV - 0.5) * room + 0.5; vec2 out_ = max(-at, at - 1.0); float far = 0.004 + 0.2 * max(0.0, max(out_.x, out_.y)); vec3 c = vec3(0.0); for (int x = -3; x <= 3; x++) for (int y = -3; y <= 3; y++) c += texture(map, 1.0 - abs(1.0 - abs(at + vec2(float(x), float(y)) * far))).rgb; COLOR = as_shown(vec4(c / 49.0 * 0.78, 1.0)); }" }; // no text
    }

    /// <summary>The key below the rows for one more person or computer, the same on every page.</summary>
    private protected static Button MoreKey(Container into, string id, string name, Action press)
    {
        Button key = Menu.Key(into, name, press, 0, Kit.Low, size: Kit.Small, icon: "plus");
        (key.Name, key.SizeFlagsHorizontal, key.SizeFlagsVertical) = (id, SizeFlags.ShrinkBegin, SizeFlags.ShrinkCenter);
        return key;
    }

    /// <summary>The key at the end of a row that takes somebody away.</summary>
    private protected static void AwayKey(Control row, string id, Action press)
    {
        var key = new CrossKey { Name = id, CustomMinimumSize = new Vector2(Cross, 0) };
        key.Pressed += () => { Main.Click(); press(); };
        row.AddChild(key);
    }

    private sealed partial class CrossKey : SetupScreen.Tile
    {
        protected override void Paint() { if (!Rests) Look.Icon(this, "lost", Size / 2, 22, IsHovered() ? Colors.White : Kit.Quiet); }
    }

    /// <summary>The room of a part that this row does not have.</summary>
    private protected static void Blank(Container row, float wide) => row.AddChild(new Control { CustomMinimumSize = new Vector2(wide, 0), MouseFilter = MouseFilterEnum.Ignore });

    // How wide the parts of a row are, the same on every page.
    private protected const float Spot = 70, Team = 52, Cross = 40;

    /// <summary>What belongs to one person or computer. Hot: somebody points at it.</summary>
    internal interface IRow { bool Hot { get; } }

    /// <summary>One person or computer: a plate on which all of it stands. Its arrows and its cross come with the mouse, the keys or the controller, and their room is always there.</summary>
    /// <param name="also">What the row belongs to besides: the field whose list is open, or the key with the focus.</param>
    /// <param name="side">The colour of its side, at its edge.</param>
    internal sealed partial class RowPlate(Func<Control?> also, Color? side) : HBoxContainer, IRow
    {
        public bool Hot { get; private set; }

        public override void _Ready() { MouseFilter = MouseFilterEnum.Pass; AddThemeConstantOverride("separation", 0); } // no text

        public override void _Process(double delta)
        {
            bool hot = Has(GetViewport().GuiGetHoveredControl()) || Has(also());
            if (hot == Hot) return;
            Hot = hot;
            QueueRedraw();
            foreach (Node child in GetChildren()) (child as CanvasItem)?.QueueRedraw();
        }

        private bool Has(Control? part) => part != null && IsInstanceValid(part) && (part == this || IsAncestorOf(part));

        public override void _Draw()
        {
            Look.Part(this, new Rect2(Vector2.Zero, Size), new Color(0.55f, 0.78f, 0.90f, Hot ? 0.12f : 0.07f), new Color(0.55f, 0.75f, 0.84f, Hot ? 0.5f : 0.18f));
            if (side is { } colour) DrawRect(new Rect2(Game.Language.Rtl ? Size.X : -4, 0, 4, Size.Y), colour);
        }
    }

    /// <summary>The field whose list is open, or the key with the focus.</summary>
    private protected Control? Held() => IsInstanceValid(_under) ? _under : _byKeys ? GetViewport().GuiGetFocusOwner() : null;

    private protected RowPlate Plate(Container into, float high, Color? side = null)
    {
        var plate = new RowPlate(Held, side) { CustomMinimumSize = new Vector2(0, high) };
        into.AddChild(plate);
        return plate;
    }

    /// <summary>A start place on a map: large in the colour of who has it, small and quiet while it is free.</summary>
    private protected static void DressPlace(Button key, float reach, Color? holder, Color edge, int wide)
    {
        foreach ((string state, float lighter) in (ReadOnlySpan<(string, float)>)[("normal", 0), ("hover", 0.35f), ("pressed", 0.5f), ("disabled", 0)])
        {
            bool quiet = holder == null && state is "normal" or "disabled" && holder == null; // no text
            var round = new StyleBoxFlat { BgColor = quiet ? new Color(Kit.Ground, 0.62f) : (holder ?? Open).Lightened(lighter), BorderColor = quiet ? new Color(Kit.Quiet, 0.75f) : edge, AntiAliasingSize = 0.8f };
            round.SetCornerRadiusAll((int)reach);
            round.SetBorderWidthAll(quiet ? 1 : wide);
            if (quiet) round.SetExpandMarginAll(-reach * 0.34f);
            key.AddThemeStyleboxOverride(state, round);
        }
        Color ink = holder is { } shade ? shade.Luminance > 0.42f ? Kit.Ground : Colors.White : Kit.Rest, over = holder == null ? Kit.Ground : ink;
        foreach (string state in (ReadOnlySpan<string>)["font_color", "font_focus_color", "font_disabled_color"]) key.AddThemeColorOverride(state, ink);
        foreach (string state in (ReadOnlySpan<string>)["font_hover_color", "font_pressed_color"]) key.AddThemeColorOverride(state, over);
        key.AddThemeFontSizeOverride("font_size", holder == null ? Kit.Small : Kit.Text); // no text
    }

    /// <summary>One line of a list that opens below a field.</summary>
    private protected readonly record struct Line(string Id, string Name, string Who, bool On, bool Chosen, Action<CanvasItem, Rect2>? Paint, Action Choose);

    private protected void OpenList(Control under, string title, int across, params ReadOnlySpan<(string Id, string Name, string Who, bool On, bool Chosen, Action<CanvasItem, Rect2>? Paint, Action Choose)> options)
    {
        var lines = new List<Line>();
        foreach (var o in options) lines.Add(new Line(o.Id, o.Name, o.Who, o.On, o.Chosen, o.Paint, o.Choose));
        OpenParts(under, (title, across, [.. lines]));
    }

    /// <summary>Opens a list below a field, in one or more parts with a name above each. A click beside it and Esc close it.</summary>
    private protected void OpenParts(Control under, params (string Title, int Across, Line[] Lines)[] parts)
    {
        CloseList();
        _under = under;
        _list = new Control { MouseFilter = MouseFilterEnum.Stop };
        _list.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _list.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true }) Callable.From(CloseList).CallDeferred(); };
        (_window ?? this).AddChild(_list);
        // The frame lets a little through, and below it are other fields.
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Menu.Dark });
        _list.AddChild(panel);
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", Menu.Frame(18, 14));
        panel.AddChild(frame);
        VBoxContainer body = Menu.Column(frame, 8);
        Button? now = null;
        var all = new List<(ListKey Key, int Across)>();
        foreach ((string title, int across, Line[] lines) in parts)
        {
            if (lines.Length == 0) continue;
            Menu.Tag(body, title);
            var grid = new GridContainer { Columns = across };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 4);
            body.AddChild(grid);
            float high = lines.Any(l => l.Who != "") ? Kit.High : Kit.Low;
            foreach (Line line in lines)
            {
                var key = new ListKey(line.Name, line.Who, line.Paint, line.Chosen) { Name = line.Id, CustomMinimumSize = new Vector2(0, high), Disabled = !line.On };
                key.Pressed += () => { Main.Click(); line.Choose(); };
                grid.AddChild(key);
                all.Add((key, across));
                if (line.Chosen) now ??= key;
            }
        }
        // As wide as the longest line, and a list of one column at least as wide as its field.
        foreach ((ListKey key, int across) in all) key.CustomMinimumSize = new Vector2(Math.Min(all.Where(k => k.Across == across).Max(k => Math.Max(k.Key.Wants, across == 1 ? under.Size.X - 36 : 164)), (Size.X - 80) / across), key.CustomMinimumSize.Y);
        Vector2 size = panel.GetCombinedMinimumSize(), room = Size;
        Rect2 field = new(under.GlobalPosition - GlobalPosition, under.Size);
        float top = field.End.Y + 4 + size.Y <= room.Y - 8 ? field.End.Y + 4 : Math.Max(8, field.Position.Y - 4 - size.Y);
        panel.Size = size; // first: from right to left it would grow out of the screen
        panel.Position = new Vector2(Math.Clamp(field.GetCenter().X - size.X / 2, 8, Math.Max(8, room.X - size.X - 8)), top);
        Reach(_list);
        if (_byKeys) now?.GrabFocus();
    }

    /// <summary>For development pictures: opens the list of a field.</summary>
    internal async void PressField(string name)
    {
        for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        FindChildren(name, "Button", true, false).OfType<Button>().Last().EmitSignal(BaseButton.SignalName.Pressed); // no text
    }

    private protected void CloseList()
    {
        if (_list == null) return;
        _list.QueueFree();
        (_list, Control? under) = (null, _under);
        _under = null;
        Reach(_window ?? this);
        if (_byKeys && IsInstanceValid(under)) under?.GrabFocus();
        ListClosed();
    }

    // ---- With the keys ----

    private protected static StyleBox? _ring;

    /// <summary>The arrows and Enter reach the buttons of this part and no others: what lies behind a window has to wait.</summary>
    private protected void Reach(Control part)
    {
        if (_ring == null)
        {
            var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = Menu.Gold };
            ring.SetBorderWidthAll(3);
            ring.SetCornerRadiusAll(5);
            ring.SetExpandMarginAll(4);
            _ring = ring;
        }
        Visit(this, part == this);

        void Visit(Node node, bool inside)
        {
            foreach (Node child in node.GetChildren())
            {
                bool now = inside && !child.IsQueuedForDeletion() || child == part;
                if (child is LineEdit field) field.FocusMode = now ? FocusModeEnum.All : FocusModeEnum.None;
                if (child is Button key)
                {
                    key.FocusMode = now && !key.Disabled ? FocusModeEnum.All : FocusModeEnum.None;
                    if (now) key.AddThemeStyleboxOverride("focus", _ring);
                }
                Visit(child, now);
            }
        }
    }

    /// <summary>Gives the focus back to the button of this name, after everything was built anew.</summary>
    private protected void FocusOn(string name)
    {
        // The old window may still be there, but nothing in it can have the focus.
        if (_byKeys && name != "") FindChildren(name, "Button", true, false).OfType<Button>().FirstOrDefault(b => b.FocusMode == FocusModeEnum.All)?.GrabFocus(); // no text
    }

    private protected string _opener = "", _row = ""; // the button that opened the window, and the field that opened the countries out of it
    private protected void NoteOpener() { if (_window == null) _opener = Focused; }

    private protected string Focused => _byKeys && GetViewport().GuiGetFocusOwner() is { } has && IsAncestorOf(has) ? has.Name : "";

    /// <summary>Esc while something is typed: whether there was a field to leave.</summary>
    private protected virtual bool LeaveField() => false;

    // Esc closes the list first, then the window, then the screen. The first arrow finds a button to begin with.
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true }) _byKeys = false;
        if (input is not InputEventKey { Pressed: true } pressed) return;
        if (_window is OwnScreen draws) // a whole page of its own
        {
            if (pressed.PhysicalKeycode != Key.Escape) return;
            GetViewport().SetInputAsHandled();
            draws.Leave();
            return;
        }
        _byKeys = true;
        if (pressed.PhysicalKeycode == Key.Escape && _list != null) { GetViewport().SetInputAsHandled(); CloseList(); }
        else if (pressed.PhysicalKeycode == Key.Escape && LeaveField()) GetViewport().SetInputAsHandled();
        else if (pressed.PhysicalKeycode == Key.Escape && _window != null)
        {
            GetViewport().SetInputAsHandled();
            if (_leave is { } leave) { _window.QueueFree(); leave(); }
            else Close();
        }
        else if (pressed.PhysicalKeycode is Key.Up or Key.Down or Key.Left or Key.Right or Key.Tab && GetViewport().GuiGetFocusOwner() is null)
        {
            GetViewport().SetInputAsHandled();
            Control part = _list ?? _window ?? this;
            (part.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.FocusMode == FocusModeEnum.All && !b.Disabled && b.IsVisibleInTree()))?.GrabFocus(); // no text
        }
    }

    // ---- The countries ----

    /// <summary>What there is to say about a country, below the flags: gives back what shows another one.</summary>
    private protected virtual Action<string>? Facts(VBoxContainer body, string now) => null;

    /// <summary>The window with all ten countries.</summary>
    /// <param name="chance">Whether chance may pick it.</param>
    private protected void PickCountry(string title, bool chance, string now, Action<string> choose, Predicate<string>? taken = null)
    {
        NoteOpener();
        _other.Clear();
        (_window, VBoxContainer body) = Menu.Window(this, title, _tight ? 1120 : 1240, _leave = () => { _window?.QueueFree(); choose(now); });
        SetupScreen.AddFlags(body, _other, Take, 104, 8);
        if (chance)
        {
            var any = _other[MatchChoice.Any] = new SetupScreen.FlagKey(null) { CustomMinimumSize = new Vector2(0, 76) };
            any.Pressed += () => { Main.Click(); Take(MatchChoice.Any); };
            body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
            body.AddChild(any);
        }
        if (Facts(body, now) is { } show)
            foreach ((string id, SetupScreen.FlagKey key) in _other) { key.MouseEntered += () => show(id); key.FocusEntered += () => show(id); }
        foreach ((string id, SetupScreen.FlagKey key) in _other) { key.Mark(id == now); if (taken?.Invoke(id) == true) (key.Disabled, key.Modulate) = (true, new Color(1, 1, 1, 0.35f)); }
        Reach(_window);

        void Take(string id) { _window?.QueueFree(); choose(id); }
    }
}
