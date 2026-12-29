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
        protected override void Paint()
        {
            Color ink = IsHovered() ? Colors.White : Menu.Sea;
            paint(this, new Rect2(4, 4, Size.X - (Disabled ? 8 : 28), Size.Y - 8));
            if (Disabled) return; // it only shows what somebody else has chosen
            Vector2 at = new(Size.X - 15, Size.Y / 2 + 1);
            DrawPolyline([at + new Vector2(-5, -3), at + new Vector2(0, 3), at + new Vector2(5, -3)], ink, 2.2f, true);
        }
    }

    /// <summary>One line of a list.</summary>
    /// <param name="who">Who has it already, or nothing.</param>
    private protected sealed partial class ListKey(string name, string who, Action<CanvasItem, Rect2> paint, bool chosen) : SetupScreen.Tile
    {
        public override void _Ready() { base._Ready(); Chosen = chosen; }

        protected override void Paint()
        {
            Color ink = Disabled ? new Color(Menu.Quiet, 0.6f) : Menu.Ink;
            paint(this, new Rect2(8, 0, 34, Size.Y));
            Look.Plain(this, new Vector2(50, Size.Y / 2 + (who == "" ? 7 : -2)), name, Menu.Letters(name, 19, Size.X - 56, Look.Strong), ink, font: Look.Strong);
            if (who != "") Look.Plain(this, new Vector2(50, Size.Y / 2 + 17), who, Menu.Letters(who, 17, Size.X - 56, Look.Letters), new Color(Menu.Quiet, Disabled ? 0.75f : 1));
        }
    }

    private protected static void PaintColour(CanvasItem on, Rect2 room, int? colour)
    {
        if (colour is not { } n) { Look.Icon(on, "chance", room.GetCenter(), 24, Open); return; }
        var plate = new Rect2(room.GetCenter() - new Vector2(15, 11), new Vector2(30, 22));
        on.DrawRect(plate.Grow(2), Menu.Dark);
        on.DrawRect(plate, Sides.Shade(n));
        on.DrawRect(plate, new Color(1, 1, 1, 0.55f), false, 1.2f);
    }

    private protected static void PaintNumber(CanvasItem on, Rect2 room, int? number, Color? ink = null)
    {
        if (number is { } n) Look.Plain(on, room.GetCenter() + new Vector2(0, 8), $"{n}", 22, ink ?? Menu.Ink, HorizontalAlignment.Center, Look.Strong);
        else Look.Icon(on, "chance", room.GetCenter(), 24, Open);
    }

    private protected Button Field(HBoxContainer row, string name, float wide, bool on, Action<CanvasItem, Rect2> paint, Action<Control> open)
    {
        var key = new FieldKey(paint) { Name = name, CustomMinimumSize = new Vector2(wide, 42), Disabled = !on };
        key.Pressed += () => { Main.Click(); open(key); };
        row.AddChild(key);
        return key;
    }

    /// <summary>One line of a list that opens below a field.</summary>
    private protected readonly record struct Line(string Id, string Name, string Who, bool On, bool Chosen, Action<CanvasItem, Rect2> Paint, Action Choose);

    private protected void OpenList(Control under, string title, int across, params ReadOnlySpan<(string Id, string Name, string Who, bool On, bool Chosen, Action<CanvasItem, Rect2> Paint, Action Choose)> options)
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
        foreach ((string title, int across, Line[] lines) in parts)
        {
            if (lines.Length == 0) continue;
            Menu.Tag(body, title);
            var grid = new GridContainer { Columns = across };
            grid.AddThemeConstantOverride("h_separation", 6);
            grid.AddThemeConstantOverride("v_separation", 6);
            body.AddChild(grid);
            foreach (Line line in lines)
            {
                var key = new ListKey(line.Name, line.Who, line.Paint, line.Chosen) { Name = line.Id, CustomMinimumSize = new Vector2(164, 50), Disabled = !line.On };
                key.Pressed += () => { Main.Click(); line.Choose(); };
                grid.AddChild(key);
                if (line.Chosen) now ??= key;
            }
        }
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
        foreach ((string id, SetupScreen.FlagKey key) in _other) { key.Mark(id == now); if (taken?.Invoke(id) == true) (key.Disabled, key.Modulate) = (true, new Color(1, 1, 1, 0.35f)); }
        Reach(_window);

        void Take(string id) { _window?.QueueFree(); choose(id); }
    }
}
