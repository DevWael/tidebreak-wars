using Godot;

namespace TidebreakWars.Game;

// How to play: the page for a controller.
public sealed partial class HelpScreen
{
    private PadKind _kind;

    private void AddPad()
    {
        _kind = Pad.Kind;
        HBoxContainer row = Menu.Row(_page, 30);
        row.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer left = Side(row);
        var middle = new Picture { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.1f };
        row.AddChild(middle);
        VBoxContainer right = Side(row);
        string choose = Pad.Sign(PadKey.Choose), order = Pad.Sign(PadKey.Order), orders = Pad.Sign(PadKey.Orders), last = Pad.Sign(PadKey.LastEvent);

        Head2(left, T("Enough for your first match"));
        Line(left, Pad.SwapSticks ? Pad.RightStick : Pad.LeftStick, T("Move the pointer"));
        Line(left, Pad.SwapSticks ? Pad.LeftStick : Pad.RightStick, T("Move the view"));
        foreach (PadKey key in (ReadOnlySpan<PadKey>)[PadKey.Choose, PadKey.Order, PadKey.Orders, PadKey.Build, PadKey.Ability, PadKey.Back]) Line(left, Pad.Sign(key), Pad.NameOf(key), PadPicture.ColourOf(Pad.Get(key)));

        Head2(right, T("More", "keys"));
        Line(right, choose + choose, T("Same type. Three times: all"));
        Line(right, $"{orders} {choose}", T("Add a unit, or drop it"));
        Line(right, $"{orders} {order}", T("Queue the order"));
        // Only the buttons that still do it.
        bool Free(PadKey key) => Pad.Given(new((int)key, false)) == null;
        PadKey[] groups = [PadKey.Group1, PadKey.Group2, PadKey.Group3, PadKey.Group4], left4 = [.. groups.Where(Free)], zooms = [.. new[] { PadKey.Farther, PadKey.Nearer }.Where(Free)];
        if (left4.Length > 0) Line(right, left4.Length == 4 && groups.All(g => Pad.Get(g) is >= (int)JoyButton.DpadUp and <= (int)JoyButton.DpadRight) ? Pad.Cross : string.Concat(left4.Select(Pad.Sign)), T("Groups. Twice: go there. Hold: make one"));
        if (zooms.Length > 0) Line(right, string.Join(' ', zooms.Select(Pad.Sign)), T("Zoom"));
        foreach (PadKey key in (ReadOnlySpan<PadKey>)[PadKey.Base, PadKey.LastEvent, PadKey.Pause, PadKey.Menu]) Line(right, Pad.Sign(key), Pad.NameOf(key), PadPicture.ColourOf(Pad.Get(key)));

        static VBoxContainer Side(HBoxContainer into)
        {
            VBoxContainer side = Menu.Column(into, Menu.Tight ? 4 : 10, true);
            side.CustomMinimumSize = new Vector2(480, 0);
            return side;
        }

        static void Head2(VBoxContainer into, string name) => Menu.Heading(into, name, Kit.Title).CustomMinimumSize = new Vector2(0, 40);

        static void Line(VBoxContainer into, string signs, string text, Color? colour = null)
        {
            HBoxContainer line = Menu.Row(Menu.Field(into, 14, Menu.Tight ? 2 : 6), 14);
            line.CustomMinimumSize = new Vector2(0, Menu.Tight ? 44 : 52);
            Label sign = Menu.Words(line, signs, Kit.Page, colour ?? Kit.Rest, Look.Strong);
            (sign.CustomMinimumSize, sign.HorizontalAlignment) = (new Vector2(96, 0), HorizontalAlignment.Center);
            Label words = Menu.Words(line, text, Menu.Letters(text, Kit.Text, 560, Look.Strong), font: Look.Strong);
            (words.SizeFlagsHorizontal, words.AutowrapMode, words.CustomMinimumSize) = (SizeFlags.ExpandFill, TextServer.AutowrapMode.WordSmart, new Vector2(200, 0));
        }
    }

    public override void _Process(double delta) { if (_shown == 1 && _kind != Pad.Kind) Show(1); }

    private sealed partial class Picture : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw() => PadPicture.Paint(this, new Rect2(Vector2.Zero, Size), -1);
    }
}
