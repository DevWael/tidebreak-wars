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

    private void AddPad(VBoxContainer[] columns)
    {
        for (int i = 0; i < Pad.Paces.Length; i++)
        {
            int which = i;
            Slider(Row(Pad.Paces[i].Name, "", "pad", () => Pad.Pace(which) != 1), 0.5, 2, 0.25, Pad.Pace(which), value => { Pad.SetPace(which, (float)value); return $"{Pad.Pace(which) * 100:F0}%"; }, $"{Pad.Pace(which) * 100:F0}%", 1);
        }
        _rows = columns[1];
        AddSwitch(Row(T("Swap the sticks"), "", "pad", () => Pad.SwapSticks), Pad.SwapSticks, Pad.SetSwapSticks).Name = "SwapSticks";
        Choice("Vibration", T("Vibration"), "", [.. Pad.Shakings.Select(s => s.Name)], () => (int)Pad.Shaking, n => { Pad.SetShaking(Pad.Shakings[n].Shaking); PadHand.Feel(); }, (int)Shaking.Light, "pad"); // no text
        ShowPicture("pad"); // no text
    }

    private void AddPadKeys(VBoxContainer[] columns)
    {
        _padKeys.Clear();
        PadKey[] all = Enum.GetValues<PadKey>();
        foreach (PadKey key in all)
        {
            if ((int)key == all.Length / 2) _rows = columns[1];
            HBoxContainer row = Line(Pad.NameOf(key), out PanelContainer back, () => !Pad.IsStandard(key));
            back.MouseEntered += () => { if (!PadHand.Asks) ShowPicture("pad" + key); }; // no text
            Button button = _padKeys[key] = Menu.Key(row, "", () => AskPad(key), KeyWide + 30, Kit.Low, size: Kit.Small, option: true);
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
        button.AddThemeFontSizeOverride("font_size", Menu.Letters(button.Text, Kit.Small, KeyWide + 12, Look.Strong));
        button.SetPressedNoSignal(true);
        PadHand.Ask(pressed => { Pad.Set(key, pressed); if (IsInstanceValid(this)) { ShowPadKeys(); ShowPicture("pad" + key); } });
    }

    private void ShowPadKeys()
    {
        _shownKind = Pad.Kind;
        foreach ((PadKey key, Button button) in _padKeys)
        {
            button.Text = Pad.Sign(key);
            button.AddThemeFontSizeOverride("font_size", Kit.Small);
            button.SetPressedNoSignal(false);
        }
    }

    /// <summary>Another kind of controller has other signs, and they change at once.</summary>
    private void WatchPad() { if (_padKeys.Count > 0 && _shownKind != Pad.Kind && !PadHand.Asks) ShowPadKeys(); }
}
