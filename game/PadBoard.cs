using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The place of an action on the controller. On the left stands the controller: a press on a real one, or a click on the picture,
/// gives the action this button. On the right stand the pages of the wheel: a click, or a stick and the first button, puts it there.
/// </summary>
public sealed partial class PadBoard(Act act, Action done) : HBoxContainer
{
    private static bool _held; // a click on the picture means the button held
    private int _page;
    private int _hot = -1, _slot = -1;
    private bool _calm;
    private Control _pad = null!, _wheel = null!;
    private Label _name = null!;
    private Label _title = null!;

    private static bool Wheels(Act act) => PadWheel.IsOrder(act);

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 32);
        if (Pad.SpotOf(act) is { } now) _held = now.Held; // the picture begins with what is so
        float high = Menu.Tight ? 440 : 580;
        VBoxContainer left = Menu.Column(this, 12, true), right = Menu.Column(this, 12, true);
        left.SizeFlagsStretchRatio = 1.25f;

        HBoxContainer ways = Menu.Row(left, 8);
        var group = new ButtonGroup();
        foreach ((string name, bool held) in (ReadOnlySpan<(string, bool)>)[(T("Press", "a button"), false), (T("Hold", "a button"), true)])
        {
            Button key = Menu.Key(ways, name, () => { _held = held; _pad.QueueRedraw(); }, 0, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.ButtonGroup) = ($"Way{(held ? 1 : 0)}", group); // no text
            key.SetPressedNoSignal(held == _held);
        }
        Menu.Gap(ways);
        Button none = Menu.Key(ways, T("No button"), () => { Pad.Take(act); done(); }, 0, Kit.Low, size: Kit.Text);
        (none.Name, none.Disabled) = ("NoButton", !Pad.HasOwn(act)); // no text
        left.AddChild(_pad = new Control { CustomMinimumSize = new Vector2(300, high - 60), MouseDefaultCursorShape = CursorShape.PointingHand, Name = "PadBoardPicture" }); // no text
        _pad.Draw += () => PadPicture.Paint(_pad, Room(_pad), _hot >= 0 ? _hot : Now(), button => !Pad.CanTake(new(Pad.PlaceOf(button), _held)));
        _pad.GuiInput += OverPad;
        _pad.MouseExited += () => { _hot = -1; Tell(); };
        _name = Menu.Words(left, "", Kit.Text, Kit.Quiet);
        _name.HorizontalAlignment = HorizontalAlignment.Center;

        HBoxContainer pages = Menu.Row(right, 8);
        _title = Menu.Heading(pages, "", Kit.Title);
        if (Wheels(act))
        {
            _page = PadWheel.Find(PadWheel.IndexOf(act)).Page;
            Menu.Gap(pages);
            for (int way = -1; way < 2; way += 2)
            {
                int step = way;
                Menu.Key(pages, "", () => Turn(step), 60, Kit.Low, icon: way < 0 ? "left" : "right").Name = way < 0 ? "WheelBefore" : "WheelAfter"; // no text
            }
        }
        right.AddChild(_wheel = new Control { CustomMinimumSize = new Vector2(300, high - 60), MouseDefaultCursorShape = CursorShape.PointingHand, Name = "PadBoardWheel" }); // no text
        _wheel.Draw += PaintWheel;
        _wheel.GuiInput += OverWheel;
        _wheel.MouseExited += () => { _slot = -1; Tell(); };
        Menu.Words(right, "", Kit.Text); // both pictures end at one height
        PadHand.AskSpot(Pressed);
        Tell();
    }

    public override void _ExitTree() => PadHand.Ask(null);

    private static Rect2 Room(Control on) => new Rect2(Vector2.Zero, on.Size).Grow(-6);
    private int Now() => Pad.SpotOf(act) is { } spot ? Pad.ButtonOf(spot.Place) : -1;

    private void Turn(int step)
    {
        _page = (_page + step + PadWheel.Sheets.Length) % PadWheel.Sheets.Length;
        _slot = -1;
        Tell();
    }

    // ---- With a controller ----

    /// <summary>A button of the controller. Yes ends the asking.</summary>
    private bool Pressed(int button, bool held)
    {
        if (!IsInstanceValid(this) || !IsInsideTree()) return true;
        PadKey? key = Pad.Find(button);
        if (!held && key == PadKey.Back || key == PadKey.Menu && !held) { done(); return true; }
        if (Wheels(act) && key == PadKey.Build) { Turn(1); return false; }
        if (Wheels(act) && key == PadKey.Choose) { if (_slot < 0) return false; Put(_slot); return true; }
        return Give(button, held);
    }

    private bool Give(int button, bool held)
    {
        var spot = new PadSpot(Pad.PlaceOf(button), held);
        if (spot.Place < 0 || !Pad.CanTake(spot)) return false;
        Pad.Give(act, spot);
        done();
        return true;
    }

    private void Put(int slot)
    {
        PadWheel.Put(act, PadWheel.Start(_page) + slot);
        done();
    }

    public override void _Process(double delta)
    {
        if (!Wheels(act)) return;
        Vector2 stick = PadHand.Pointed;
        _calm |= stick.Length() < 0.35f; // the stick that led here points at nothing yet
        if (!_calm || stick.Length() < 0.55f) return;
        int slot = SlotAt(stick);
        if (slot == _slot) return;
        _slot = slot;
        Tell();
    }

    // ---- With the mouse ----

    private void OverPad(InputEvent input)
    {
        if (input is not InputEventMouse mouse) return;
        int hot = PadPicture.At(Room(_pad), mouse.Position);
        if (hot >= 0 && !Pad.CanTake(new(Pad.PlaceOf(hot), _held))) hot = -1;
        if (hot != _hot) { _hot = hot; Tell(); }
        if (hot >= 0 && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Main.Click(); Give(hot, _held); }
    }

    private void OverWheel(InputEvent input)
    {
        if (!Wheels(act) || input is not InputEventMouse mouse) return;
        Vector2 way = mouse.Position - _wheel.Size / 2;
        int slot = way.Length() < Outer * 0.4f || way.Length() > Outer ? -1 : SlotAt(way);
        if (slot != _slot) { _slot = slot; Tell(); }
        if (slot >= 0 && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Main.Click(); Put(slot); }
    }

    private int Slots => (PadWheel.Sheets[_page].Size + 3) / 4 * 4;
    private float Outer => Math.Min(_wheel.Size.X, _wheel.Size.Y) / 2 - 4;
    private int SlotAt(Vector2 way) => Mathf.PosMod(Mathf.RoundToInt(Vector2.Up.AngleTo(way) / Mathf.Tau * Slots), Slots) is var slot && slot < PadWheel.Sheets[_page].Size ? slot : -1;

    // ---- What one sees ----

    /// <summary>What the button or the place under the pointer does now.</summary>
    private void Tell()
    {
        string says = "";
        if (_hot >= 0)
        {
            var spot = new PadSpot(Pad.PlaceOf(_hot), _held);
            string sign = _held ? T($"Hold {Pad.SignOf(_hot)}") : Pad.SignOf(_hot);
            says = $"{sign}   {Pad.UseOf(spot)}";
        }
        _name.Text = says;
        _title.Text = Shown(Wheels(act) ? PadWheel.Sheets[_page].Name : PadWheel.IsBuild(act) ? "Build" : "").Caps(); // no text
        _pad.QueueRedraw();
        _wheel.QueueRedraw();
    }

    private void PaintWheel()
    {
        if (!Wheels(act))
        {
            // It stands on the wheel for building, which has its order from the base, or on a stick.
            Look.Plain(_wheel, _wheel.Size / 2 + new Vector2(0, 40), Pad.PlaceIn(act), 110, Kit.Quiet, HorizontalAlignment.Center);
            return;
        }
        PaintWheel(_wheel, _wheel.Size / 2, Outer, _page, act, _slot);
    }

    /// <summary>One page of the wheel, with the place of an action lit. The settings show it too.</summary>
    /// <param name="slot">The place that is pointed at, or -1.</param>
    internal static void PaintWheel(CanvasItem on, Vector2 middle, float outer, int page, Act act, int slot)
    {
        int slots = (PadWheel.Sheets[page].Size + 3) / 4 * 4;
        float inner = outer * 0.42f, step = Mathf.Tau / slots;
        on.DrawCircle(middle, outer, new Color(Look.Dark, 0.9f), true, -1, true);
        for (int n = 0; n < PadWheel.Sheets[page].Size; n++)
        {
            Act there = PadWheel.At_(PadWheel.Start(page) + n);
            bool mine = there == act, hot = n == slot;
            if (mine || hot) Sector(n * step - Mathf.Pi / 2, step, hot ? new Color("24506f") : new Color(Menu.Gold, 0.22f), hot ? Kit.Chosen : Menu.Gold);
            Vector2 at = middle + Vector2.Up.Rotated(n * step) * (outer + inner) / 2;
            PadWheel.PaintSign(on, PadWheel.IconOf(there), at - new Vector2(0, 16), outer * 0.14f, mine ? Menu.Gold : Look.Brass.Lightened(0.3f));
            string name = PadWheel.NameOf(there);
            float room = outer * (slots > 8 ? 0.33f : 0.42f);
            string[] lines = Look.TwoLines(name, room, 17, Look.Title);
            int size = lines.Min(l => Menu.Letters(l, 17, room, Look.Title));
            for (int l = 0; l < lines.Length; l++) Look.Plain(on, at + new Vector2(0, outer * 0.075f + 10 + l * 19), lines[l], size, mine ? Menu.Gold : hot ? Kit.Rest : Kit.Quiet, HorizontalAlignment.Center, Look.Title);
        }
        on.DrawCircle(middle, inner, new Color(Look.Dark, 0.96f), true, -1, true);
        foreach (float r in (ReadOnlySpan<float>)[inner, outer]) on.DrawArc(middle, r, 0, Mathf.Tau, 96, Look.Brass, 2, true);
        Look.Plain(on, middle + new Vector2(0, 4), Pad.Sign(PadKey.Orders), 44, Kit.Rest, HorizontalAlignment.Center);
        Look.Plain(on, middle + new Vector2(0, 40), $"{page + 1} / {PadWheel.Sheets.Length}", Kit.Text, Kit.Quiet, HorizontalAlignment.Center, Look.Strong);

        void Sector(float at, float wide, Color fill, Color edge)
        {
            var shape = new List<Vector2>();
            for (int n = 0; n <= 10; n++) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / 10) * outer);
            for (int n = 10; n >= 0; n--) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / 10) * inner);
            on.DrawColoredPolygon([.. shape], fill);
            on.DrawPolyline([.. shape, shape[0]], edge, 2, true);
        }
    }
}
