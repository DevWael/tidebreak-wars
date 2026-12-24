using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// All settings in one panel at the left, and beside it what the one under the mouse does: graphics, video, sound and
/// controls. Every change works at once: during a match the battle stays visible, and the frame rate tells what a setting costs.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound, Controls }

    private const int Wide = 1000;

    /// <summary>The player comes back to the part they used last.</summary>
    public static Tab Current { get; private set; } = Tab.Graphics;
    public event Action? Closed;
    /// <summary>Measure this computer, and with true only to choose the best preset.</summary>
    public event Action<bool>? Measure;
    /// <summary>A sound slider moved: let the player hear that channel.</summary>
    public event Action<string>? Sample;

    private readonly Dictionary<Setting, Label> _values = [];
    private readonly Dictionary<Setting, CheckButton> _switches = [];
    private readonly List<Button> _presets = [], _tabs = [];
    private readonly VBoxContainer _page = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Dictionary<(Act Act, int Which), Button> _keys = [];
    private (Act Act, int Which)? _asks; // the button that waits for a key
    private Label _rate = null!, _title = null!, _note = null!;
    private Label? _own;
    private Button[] _sizeKeys = [];
    private Control _panel = null!;
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        (Control root, VBoxContainer body) = Menu.Screen("flood", "Settings", "Changes work at once and are remembered", overBattle, overBattle ? 0.30f : 0.34f);
        AddChild(root);
        HBoxContainer tabs = Menu.Row(body, 8);
        foreach (Tab tab in Enum.GetValues<Tab>())
        {
            Button key = Menu.Key(tabs, tab.ToString(), () => Open(tab), 180, 44, size: 21);
            key.ToggleMode = true;
            _tabs.Add(key);
        }
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, 10, Wide, sides: 24, above: 22);
        _panel = panel.GetParent<Control>();
        _page.AddThemeConstantOverride("separation", 8);
        panel.AddChild(_page);
        VBoxContainer about = Menu.Panel(both, 8, 420, sides: 26, above: 22);
        about.GetParent<Control>().SizeFlagsVertical = SizeFlags.ShrinkBegin;
        _title = Menu.Heading(about, "", 27, Menu.Gold);
        _title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note = Menu.Words(about, "", 19, wrap: 366);
        _note.AddThemeConstantOverride("line_spacing", 5);
        _rate = Menu.Words(about, "", 17, Menu.Quiet);
        HBoxContainer row = Menu.Row(body);
        Menu.Key(row, "Back", GoBack, 170, 56, size: 22, icon: "back");
        Menu.Key(row, "Reset to defaults", Reset, 0, 56, size: 22, icon: "again");
        Video.Changed += Refresh;
        Graphics.Holds = true;
        Open(Current);
    }

    /// <summary>The same as the Back button.</summary>
    public void GoBack() => Closed?.Invoke();

    public void Open(Tab tab)
    {
        Current = tab;
        foreach (Node old in _page.GetChildren()) { _page.RemoveChild(old); old.QueueFree(); }
        _values.Clear();
        _switches.Clear();
        _keys.Clear();
        _asks = null;
        _presets.Clear();
        _own = null;
        for (int n = 0; n < _tabs.Count; n++) _tabs[n].SetPressedNoSignal(n == (int)tab);
        _rate.Visible = tab == Tab.Graphics;
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); break;
            case Tab.Video: AddList(Setting.Mode, Setting.ShowRate); break;
            case Tab.Sound: AddSound(); break;
            case Tab.Controls: AddControls(); break;
        }
        _panel.SizeFlagsVertical = tab is Tab.Controls or Tab.Graphics ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
        Explain(tab == Tab.Controls ? KeyHelp : tab == Tab.Sound ? "Sound: You hear each channel while you move its slider." : tab == Tab.Video ? $"{Video.Of(Setting.Mode).Name}: {Video.Of(Setting.Mode).Note}" : PresetHelp);
        Refresh();
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); }
        else if (Current == Tab.Controls) { Settings.ResetControls(); Open(Tab.Controls); }
        else Video.Reset(Current == Tab.Graphics);
    }

    private void AddGraphics()
    {
        HBoxContainer row = Menu.Row(_page, 6);
        Menu.Tag(row, "Quality").CustomMinimumSize = new Vector2(80, 0);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            Button key = Menu.Key(row, Video.Presets[level], () => { Video.SetPreset(which); Refresh(); Explain(PresetHelp); }, 104, 40, size: 19);
            key.ToggleMode = true;
            _presets.Add(key);
        }
        _own = Menu.Words(row, "", 18, Menu.Sea);
        Menu.Gap(row);
        if (!overBattle) // measuring would end the match
        {
            Menu.Key(row, "Find the best for me", () => Measure?.Invoke(true), 0, 40, size: 18);
            Menu.Key(row, "Speed test", () => Measure?.Invoke(false), 0, 40, size: 18);
        }
        AddList(Setting.Resolution, Setting.KeepSmooth);
    }

    private void AddList(Setting first, Setting last)
    {
        Container around = _page;
        if (Current == Tab.Graphics) _page.AddChild(around = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }); // the only long list
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        around.AddChild(list);
        for (Setting setting = first; setting <= last; setting++)
            if (setting != Setting.Monitor || DisplayServer.GetScreenCount() > 1) AddSetting(list, setting);
    }

    private void AddSound()
    {
        for (int i = 0; i < Settings.Volumes.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(_page, Settings.Volumes[i].Name, "");
            var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Settings.Volume(i), CustomMinimumSize = new Vector2(480, 44), FocusMode = FocusModeEnum.None };
            row.AddChild(slider);
            Label share = Menu.Words(row, Share(which), 22, Menu.Ink, Look.Strong);
            share.CustomMinimumSize = new Vector2(76, 0);
            share.HorizontalAlignment = HorizontalAlignment.Right;
            slider.ValueChanged += value =>
            {
                Settings.SetVolume(which, (float)value);
                share.Text = Share(which);
                Sample?.Invoke(Settings.Volumes[which].Bus);
            };
        }
        for (int i = 0; i < Settings.Switches.Length; i++)
        {
            int which = i;
            Menu.Switch(Row(_page, Settings.Switches[i].Name, ""), Settings.IsOn(i), on => Settings.Switch(which, on));
        }
    }

    private static string PresetHelp => Video.Preset switch
    {
        0 => "Low: For old laptops. Short shadows, calm water, fewer trees.",
        1 => "Medium: For most laptops. Soft shadows and moving water.",
        2 => "High: For a graphics card of the last years. Everything on, at a sharp resolution.",
        3 => "Ultra: For the strongest cards. The finest shadows and edges.",
        _ => "Your own mix: You changed some settings yourself. Choose a quality to start again from there.",
    };

    // ---- Controls and keys ----

    private const string KeyHelp = "Keys: Click a key and press the new one, alone or with Ctrl, Alt or Shift. A right-click takes a key away. Numbers are for groups, Esc is for the menu.";

    private void AddControls()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _page.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(list);
        for (int i = 0; i < Settings.Habits.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(list, Settings.Habits[i].Name, Settings.Habits[i].Note);
            Menu.Switch(row, Settings.Has((Habit)which), on => Settings.Set((Habit)which, on)).Name = $"{(Habit)which}Switch";
        }
        for (int i = 0; i < Settings.Paces.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(list, Settings.Paces[i].Name, "From half to double.");
            Label value = null!;
            Menu.Key(row, "", () => Change(-0.25f), 44, 36, icon: "left");
            value = Menu.Words(row, $"{Settings.Pace(which) * 100:F0}%", 20, font: Look.Strong);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            value.CustomMinimumSize = new Vector2(80, 0);
            Menu.Key(row, "", () => Change(0.25f), 44, 36, icon: "right");
            void Change(float step) { Settings.SetPace(which, Settings.Pace(which) + step); value.Text = $"{Settings.Pace(which) * 100:F0}%"; }
        }
        foreach (Act act in Enum.GetValues<Act>())
        {
            if (Array.Find(Keys.Parts, p => p.First == act) is { Name: not null } part) AddKeyHead(list, part.Name);
            HBoxContainer row = Row(list, Keys.Of(act).Name, Keys.Of(act).Note);
            for (int which = 0; which < 2; which++)
            {
                (Act, int) place = (act, which);
                Button key = _keys[place] = Menu.Key(row, "", () => Ask(place), 176, 36, size: 18);
                key.ToggleMode = true;
                key.Name = $"{act}{which}";
                key.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { _asks = null; Keys.Set(act, place.Item2, default); ShowKeys(); Explain($"{Keys.Of(act).Name} has {(Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? "no key now" : "one key less")}."); } };
            }
        }
        ShowKeys();
    }

    /// <summary>The name of a group, and what the two columns of keys are.</summary>
    private static void AddKeyHead(VBoxContainer list, string name)
    {
        HBoxContainer head = Menu.Row(list, 10);
        head.CustomMinimumSize = new Vector2(0, 42);
        Menu.Heading(head, name, 24, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (string column in (ReadOnlySpan<string>)["Key", "Second key"])
        {
            Label label = Menu.Tag(head, column);
            label.CustomMinimumSize = new Vector2(176, 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        head.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
    }

    private HBoxContainer Row(VBoxContainer list, string name, string note)
    {
        PanelContainer back = Menu.Field(list, 14, 3);
        HBoxContainer row = Menu.Row(back);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, 40);
        Menu.Words(row, name, 20).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (note != "") back.MouseEntered += () => { if (_asks == null) Explain($"{name}: {note}"); };
        return row;
    }

    private void Ask((Act Act, int Which) place)
    {
        _asks = place;
        ShowKeys();
        _keys[place].Text = "Press a key";
        _keys[place].SetPressedNoSignal(true);
        Explain($"{Keys.Of(place.Act).Name}: press the new key. Esc leaves it as it is.");
    }

    private void ShowKeys()
    {
        foreach (((Act act, int which), Button key) in _keys)
        {
            Combo combo = Keys.Get(act, which);
            key.Text = combo.Code == Godot.Key.None ? "+" : combo.ToString();
            key.SetPressedNoSignal(false);
            key.AddThemeColorOverride("font_color", combo.Code == Godot.Key.None ? new Color(Menu.Quiet, 0.5f) : Menu.Ink);
            // An action without any key stands out, unless it is one of the few that never had one.
            if (Keys.Get(act, 0) == default && Keys.Get(act, 1) == default) key.AddThemeColorOverride("font_color", new Color("ff7a66"));
        }
    }

    // The new key must come here before the buttons and the menu get it.
    public override void _Input(InputEvent input)
    {
        if (_asks is not { } place || input is not InputEventKey { Echo: false } key) return;
        GetViewport().SetInputAsHandled();
        if (!key.Pressed) return;
        Combo combo = Combo.Of(key);
        if (combo.Code == Godot.Key.Escape) { _asks = null; ShowKeys(); Explain(KeyHelp); return; }
        if (!Keys.CanUse(combo.Code)) { if (combo.Code is >= Godot.Key.Key0 and <= Godot.Key.Key9) Explain("The numbers are for groups. Press another key, or Esc."); return; }
        _asks = null;
        Act? robbed = Keys.Set(place.Act, place.Which, combo);
        ShowKeys();
        Explain(robbed is { } other ? $"{combo} was \"{Keys.Of(other).Name}\"{(Keys.Get(other, 0) == default && Keys.Get(other, 1) == default ? ", which has no key now." : ", which still has its other key.")}" : $"{Keys.Of(place.Act).Name} is {combo} now.");
    }

    private static string Share(int which) => Settings.Volume(which) < 0.01f ? "Off" : $"{Settings.Volume(which) * 100:F0}%";

    public override void _ExitTree()
    {
        Video.Changed -= Refresh;
        Graphics.Holds = false;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _frames++;
        if (_time < 0.5) return;
        _rate.Text = $"Now: {_frames / _time:F0} frames a second";
        _time = _frames = 0;
    }

    private void AddSetting(VBoxContainer list, Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        PanelContainer back = Menu.Field(list, 14, 3);
        HBoxContainer row = Menu.Row(back, 8);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, 38);
        Menu.Words(row, info.Name, 20).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (info.Values is ["Off", "On"]) // one switch instead of two arrows
        {
            CheckButton turn = _switches[setting] = Menu.Switch(row, Video.Has(setting), on => Video.Set(setting, on ? 1 : 0));
            turn.Name = $"{setting}More";
        }
        else
        {
            Button less = Menu.Key(row, "", () => Step(setting, -1), 44, 36, icon: "left");
            less.Name = $"{setting}Less";
            Label value = _values[setting] = Menu.Words(row, "", 20, font: Look.Strong);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            value.CustomMinimumSize = new Vector2(170, 0);
            Button more = Menu.Key(row, "", () => Step(setting, 1), 44, 36, icon: "right");
            more.Name = $"{setting}More";
            if (setting == Setting.WindowSize) _sizeKeys = [less, more];
        }
        back.MouseEntered += () => Explain($"{info.Name}: {info.Note}");
    }

    private void Step(Setting setting, int step)
    {
        // Past the last value it starts again. The number of screens differs from computer to computer.
        int count = setting == Setting.Monitor ? Math.Min(DisplayServer.GetScreenCount(), Video.Of(setting).Values.Length) : Video.Of(setting).Values.Length;
        Video.Set(setting, (Video.Get(setting) + step + count) % count);
        Explain($"{Video.Of(setting).Name}: {Video.Of(setting).Note}");
    }

    /// <param name="text">What it is about, a colon, and what there is to say.</param>
    private void Explain(string text)
    {
        int end = text.IndexOf(": ", StringComparison.Ordinal);
        (_title.Text, _note.Text) = end < 0 ? ("KEYS", text) : (text[..end].ToUpper(), text[(end + 2)..][..1].ToUpper() + text[(end + 3)..]);
    }

    private void Refresh()
    {
        foreach ((Setting setting, Label value) in _values) value.Text = Video.Of(setting).Values[Video.Get(setting)];
        foreach ((Setting setting, CheckButton turn) in _switches) turn.SetPressedNoSignal(Video.Has(setting));
        // The size of a window means nothing on a full screen.
        if (_values.TryGetValue(Setting.WindowSize, out Label? size))
        {
            bool window = Video.Get(Setting.Mode) == 2;
            size.Modulate = new Color(1, 1, 1, window ? 1 : 0.35f);
            foreach (Button key in _sizeKeys) key.Disabled = !window;
        }
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) _presets[level].SetPressedNoSignal(level == preset);
        if (_own != null) _own.Text = preset < 0 ? "Your own mix" : "";
    }
}
