using Godot;

namespace TidebreakWars.Game;

// The pages for a controller: how it feels and whose signs it has, what its buttons do, and where each action is.
public partial class SettingsScreen
{
    private static int PadPart => FixedPart + 1;
    private readonly Dictionary<PadKey, Button> _padKeys = [];
    private readonly Dictionary<Act, Button> _padDeeds = [];
    private PadKind? _shownKind;
    private static int _deeds; // the group of actions that is open

    /// <summary>Opens a page for the controller: 0 how it feels, 1 its buttons, 2 all actions.</summary>
    public void OpenPad(int page, int group = 0)
    {
        (_part, _deeds) = (PadPart + page, group);
        Open(Tab.Controls);
    }

    private void AddPad(VBoxContainer[] columns)
    {
        Choice("PadLayout", T("Controller"), "", [.. Pad.Layouts.Select(l => l.Name)], () => Array.FindIndex(Pad.Layouts, l => l.Kind == Pad.Wanted), n => Pad.Want(Pad.Layouts[n].Kind), 0, "pad"); // no text
        for (int i = 0; i < Pad.Paces.Length; i++)
        {
            int which = i;
            Slider(Row(Pad.Paces[i].Name, "", "pad", () => Pad.Pace(which) != 1), 0.5, 2, 0.25, Pad.Pace(which), value => { Pad.SetPace(which, (float)value); return $"{Pad.Pace(which) * 100:F0}%"; }, $"{Pad.Pace(which) * 100:F0}%", 1);
        }
        _rows = columns[1];
        AddSwitch(Row(T("Swap the sticks"), "", "pad", () => Pad.SwapSticks), Pad.SwapSticks, Pad.SetSwapSticks).Name = "SwapSticks"; // no text
        Choice("Vibration", T("Vibration"), "", [.. Pad.Shakings.Select(s => s.Name)], () => (int)Pad.Shaking, n => { Pad.SetShaking(Pad.Shakings[n].Shaking); PadHand.Feel(); }, (int)Shaking.Light, "pad"); // no text
        ShowPicture("pad"); // no text
    }

    /// <summary>What each button does, said once, and a press on it changes it. Between the lines the controller, with the button of the line under the mouse lit.</summary>
    private void AddPadKeys(VBoxContainer right)
    {
        _padKeys.Clear();
        PadKey[] all = Enum.GetValues<PadKey>();
        // Between its two lists each button is near its line. The frame is as high as they are: in a taller one the controller is small and alone.
        HBoxContainer three = Menu.Row(right, 24);
        VBoxContainer first = Menu.Column(three, 0), middle = Menu.Column(three, 0, true), last = Menu.Column(three, 0);
        middle.AddChild(_demo = new Demo { CustomMinimumSize = new Vector2(240, all.Length / 2 * (RowHigh + 4)) });
        foreach (VBoxContainer side in (ReadOnlySpan<VBoxContainer>)[first, last]) side.CustomMinimumSize = new Vector2(Menu.Tight ? 430 : 490, 0);
        foreach (PadKey key in all)
        {
            _rows = (int)key < all.Length / 2 ? first : last;
            HBoxContainer row = Line(Pad.NameOf(key), out PanelContainer back, () => !Pad.IsStandard(key));
            back.MouseEntered += () => { if (!PadHand.Asks) ShowPicture("pad@" + key); }; // no text
            Button button = _padKeys[key] = Menu.Key(row, "", () => AskPad(key), 104, Kit.Low, size: Kit.Text, option: true);
            button.Name = $"Pad{key}";
        }
        ShowPadKeys();
        ShowPicture("pad@"); // no text
    }

    private void AskPad(PadKey key)
    {
        ShowPadKeys();
        Button button = _padKeys[key];
        button.Text = T("Press a button");
        button.AddThemeFontSizeOverride("font_size", Menu.Letters(button.Text, Kit.Small, button.CustomMinimumSize.X - 12, Look.Strong));
        button.SetPressedNoSignal(true);
        PadHand.Ask(pressed => { Pad.Set(key, pressed); if (IsInstanceValid(this)) { ShowPadKeys(); ShowPicture("pad@" + key); } });
    }

    // ---- All actions ----

    /// <summary>The groups of actions beside each other: the same as those of the keys.</summary>
    private void AddPadParts(VBoxContainer into)
    {
        HBoxContainer row = Menu.Row(into, 8);
        var group = new ButtonGroup();
        for (int n = 0; n < Keys.Parts.Length; n++)
        {
            int part = n;
            Button key = Menu.Key(row, Keys.Parts[n].Name, () => { _deeds = part; Again(); }, 0, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.ButtonGroup) = ($"Deeds{n}", group); // no text
            key.SetPressedNoSignal(n == _deeds);
        }
    }

    private void AddPadDeeds(VBoxContainer[] columns)
    {
        Act first = Keys.Parts[_deeds].First;
        int end = _deeds + 1 < Keys.Parts.Length ? (int)Keys.Parts[_deeds + 1].First : Enum.GetValues<Act>().Length, half = (int)first + (end - (int)first + 1) / 2;
        for (int n = (int)first; n < end; n++)
        {
            if (n == half) _rows = columns[1];
            var act = (Act)n;
            HBoxContainer row = Line(PadWheel.LongName(act), out PanelContainer back, () => !Pad.IsStandard(act));
            back.MouseEntered += () => { if (_question == null) ShowPicture(PictureOf(act)); };
            Button button = _padDeeds[act] = Menu.Key(row, "", () => AskDeed(act), KeyWide + 60, Kit.Low, size: Kit.Text, option: true);
            button.Name = $"Deed{act}";
            button.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { Pad.Take(act); ShowPadKeys(); } };
        }
        ShowPadKeys();
        // At rest the first one that stands on the wheel: so everybody sees what the signs in the lines mean.
        ShowPicture(PictureOf(Enumerable.Range((int)first, end - (int)first).Select(n => (Act)n).FirstOrDefault(OnWheel, first)));
    }

    private static bool OnWheel(Act act) => Pad.SpotOf(act) == null && PadWheel.IsOrder(act);
    /// <summary>Where it is: the button lit, or the page of the wheel.</summary>
    private static string PictureOf(Act act) => OnWheel(act) ? $"pad!{act}" : $"pad#{(Pad.SpotOf(act) is { } spot ? Pad.ButtonOf(spot.Place) : PadWheel.IsBuild(act) ? Pad.Get(PadKey.Build) : Pad.Get(PadKey.Orders))}"; // no text

    /// <summary>A window with the controller and the wheels: one press gives the action its place.</summary>
    internal void AskDeed(Act act)
    {
        ShowPadKeys();
        (_question, VBoxContainer body) = Menu.Window(this, PadWheel.LongName(act), 1500, Again);
        body.AddChild(new PadBoard(act, Again));
    }

    private void ShowPadKeys()
    {
        _shownKind = Pad.Kind;
        foreach ((PadKey key, Button button) in _padKeys) Sign(button, Pad.Sign(key), PadPicture.ColourOf(Pad.Get(key)));
        foreach ((Act act, Button button) in _padDeeds) Sign(button, Pad.PlaceIn(act), Pad.SpotOf(act) is { Held: false } spot ? PadPicture.ColourOf(Pad.ButtonOf(spot.Place)) : Kit.Rest);

        static void Sign(Button button, string sign, Color colour)
        {
            button.Text = sign;
            button.AddThemeFontSizeOverride("font_size", Menu.Letters(sign, Kit.Title, button.CustomMinimumSize.X - 18, Look.Strong));
            foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color"]) button.AddThemeColorOverride(state, colour);
            button.SetPressedNoSignal(false);
        }
    }

    /// <summary>Another kind of controller has other signs, and they change at once.</summary>
    private void WatchPad() { if (_padKeys.Count + _padDeeds.Count > 0 && _shownKind != Pad.Kind && !PadHand.Asks) ShowPadKeys(); }
}
