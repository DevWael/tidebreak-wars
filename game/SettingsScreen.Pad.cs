using Godot;

namespace TidebreakWars.Game;

// The two pages for a controller: how it feels, and what its buttons do.
public partial class SettingsScreen
{
    private static int PadPart => Keys.Parts.Length + 2;
    private readonly Dictionary<PadKey, Button> _padKeys = [];
    private PadKind? _shownKind;

    /// <summary>Opens one of the two pages for the controller.</summary>
    public void OpenPad(bool buttons)
    {
        _part = PadPart + (buttons ? 1 : 0);
        Open(Tab.Controls);
    }

    private void AddPad()
    {
        Head(T("Controller"));
        for (int i = 0; i < Pad.Paces.Length; i++)
        {
            int which = i;
            Slider(Row(Pad.Paces[i].Name, "", "pad"), 0.5, 2, 0.25, Pad.Pace(which), value => { Pad.SetPace(which, (float)value); return $"{Pad.Pace(which) * 100:F0}%"; }, $"{Pad.Pace(which) * 100:F0}%", 1);
        }
        AddSwitch(Row(T("Swap the sticks"), "", "pad"), Pad.SwapSticks, Pad.SetSwapSticks).Name = "SwapSticks";
        Choice("Vibration", T("Vibration"), "", [.. Pad.Shakings.Select(s => s.Name)], () => (int)Pad.Shaking, n => { Pad.SetShaking(Pad.Shakings[n].Shaking); PadHand.Feel(); }, "pad"); // no text
        ShowPicture("pad"); // no text
    }

    private void AddPadKeys()
    {
        _padKeys.Clear();
        Head(T("Buttons"));
        foreach (PadKey key in Enum.GetValues<PadKey>())
        {
            HBoxContainer row = Line(Pad.NameOf(key), out PanelContainer back);
            back.MouseEntered += () => { if (!PadHand.Asks) ShowPicture("pad" + key); }; // no text
            Button button = _padKeys[key] = Menu.Key(row, "", () => AskPad(key), KeyWide + 30, RowHigh - 2, size: Menu.Tight ? 19 : 22, option: true);
            button.Name = $"Pad{key}";
        }
        ShowPadKeys();
        ShowPicture("pad"); // no text
    }

    private void AskPad(PadKey key)
    {
        ShowPadKeys();
        Button button = _padKeys[key];
        button.Text = T("Press a button");
        button.AddThemeFontSizeOverride("font_size", Menu.Letters(button.Text, 18, KeyWide + 12, Look.Strong));
        button.SetPressedNoSignal(true);
        PadHand.Ask(pressed => { Pad.Set(key, pressed); if (IsInstanceValid(this)) { ShowPadKeys(); ShowPicture("pad" + key); } });
    }

    private void ShowPadKeys()
    {
        _shownKind = Pad.Kind;
        foreach ((PadKey key, Button button) in _padKeys)
        {
            button.Text = Pad.Sign(key);
            button.AddThemeFontSizeOverride("font_size", Menu.Tight ? 19 : 24);
            button.SetPressedNoSignal(false);
        }
    }

    /// <summary>Another kind of controller has other signs, and they change at once.</summary>
    private void WatchPad() { if (_padKeys.Count > 0 && _shownKind != Pad.Kind && !PadHand.Asks) ShowPadKeys(); }
}
