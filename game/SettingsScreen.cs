using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// All settings on one panel at the left: graphics, video, sound, gameplay and controls. Every change works at once: during a match the
/// battle stays visible beside the panel, and the frame rate in the panel tells what a setting costs.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound, Gameplay, Controls }

    private static readonly Color Ink = new("eaf4f8"), Quiet = new("a9bfca"), Gold = new("f5b041"), Dark = new(0.03f, 0.07f, 0.10f, 0.97f);
    private const int Wide = 960;

    /// <summary>The player comes back to the part they used last.</summary>
    public static Tab Current { get; private set; } = Tab.Graphics;
    public event Action? Closed;
    /// <summary>Pressed: measure this computer and choose the best preset.</summary>
    public event Action? Measure;
    /// <summary>A sound slider moved: let the player hear that channel.</summary>
    public event Action<string>? Sample;

    private readonly Dictionary<Setting, Label> _values = [];
    private readonly List<Button> _presets = [], _tabs = [];
    private readonly VBoxContainer _page = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Dictionary<(Act Act, int Which), Button> _keys = [];
    private (Act Act, int Which)? _asks; // the button that waits for a key
    private Label _rate = null!, _note = null!;
    private Label? _own;
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        // Without a battle behind it the screen is empty, so the sea-dark background fills it.
        if (!overBattle)
        {
            var back = new ColorRect { Color = new Color(0.02f, 0.05f, 0.08f), MouseFilter = MouseFilterEnum.Ignore };
            back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(back);
        }
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Dark, ContentMarginLeft = 36, ContentMarginRight = 36, ContentMarginTop = 24, ContentMarginBottom = 24 });
        panel.CustomMinimumSize = new Vector2(Wide, 0);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 12);
        panel.AddChild(box);

        HBoxContainer head = Line(box);
        Words(head, "SETTINGS", 40, Ink).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rate = Words(head, "", 22, Gold);
        HBoxContainer tabs = Line(box);
        foreach (Tab tab in Enum.GetValues<Tab>()) _tabs.Add(Key(tabs, tab.ToString(), () => Open(tab), 166));
        _page.AddThemeConstantOverride("separation", 10);
        box.AddChild(_page);
        _note = Words(box, "", 18, Quiet);
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note.CustomMinimumSize = new Vector2(Wide - 72, 52);
        HBoxContainer row = Line(box);
        Key(row, "Back", GoBack, 170, true);
        Key(row, "Reset to defaults", Reset, 230);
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
        _keys.Clear();
        _asks = null;
        _presets.Clear();
        _own = null;
        for (int n = 0; n < _tabs.Count; n++) Paint(_tabs[n], n == (int)tab);
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); break;
            case Tab.Video: AddList(Setting.Mode, Setting.ShowRate); break;
            case Tab.Sound: AddSound(); break;
            case Tab.Gameplay: AddGameplay(); break;
            case Tab.Controls: AddControls(); break;
        }
        Explain(tab == Tab.Controls ? KeyHelp : tab == Tab.Sound ? "Changes work at once and are remembered." : "Point at a setting to see what it does. Changes work at once and are remembered.");
        Refresh();
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); }
        else if (Current == Tab.Gameplay) { Settings.ResetGameplay(); Open(Tab.Gameplay); }
        else if (Current == Tab.Controls) { Settings.ResetControls(); Open(Tab.Controls); }
        else Video.Reset(Current == Tab.Graphics);
    }

    private void AddGraphics()
    {
        HBoxContainer row = Line(_page);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            _presets.Add(Key(row, Video.Presets[level], () => Video.SetPreset(which), 120));
        }
        if (!overBattle) Key(row, "Find the best for me", () => Measure?.Invoke(), 250); // measuring would end the match
        _own = Words(row, "", 18, Quiet);
        AddList(Setting.Resolution, Setting.KeepSmooth);
    }

    private void AddList(Setting first, Setting last)
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _page.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);
        for (Setting setting = first; setting <= last; setting++)
            if (setting != Setting.Monitor || DisplayServer.GetScreenCount() > 1) AddSetting(list, setting);
    }

    private void AddSound()
    {
        for (int i = 0; i < Settings.Volumes.Length; i++)
        {
            int which = i;
            HBoxContainer row = Line(_page);
            Words(row, Settings.Volumes[i].Name, 22, Ink).CustomMinimumSize = new Vector2(280, 0);
            var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Settings.Volume(i), CustomMinimumSize = new Vector2(420, 40), FocusMode = FocusModeEnum.None };
            row.AddChild(slider);
            Label share = Words(row, Share(which), 22, Gold);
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
            var tick = new CheckButton { Text = Settings.Switches[i].Name, ButtonPressed = Settings.IsOn(i), FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(600, 40), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            tick.AddThemeFontSizeOverride("font_size", 22);
            tick.Toggled += on => Settings.Switch(which, on);
            _page.AddChild(tick);
        }
    }

    private void AddGameplay()
    {
        VBoxContainer list = List();
        Choice(list, "GameSpeed", "Game speed at the start", $"For new matches. In a match {Keys.Name(Act.Slower)} and {Keys.Name(Act.Faster)} change it.",
            [.. Battle.Speeds.Select(s => $"{s:0.##}x")], () => Array.IndexOf(Battle.Speeds, Settings.GameSpeed), n => Settings.SetGameSpeed(Battle.Speeds[n]));
        Choice(list, "AtOnce", "Built at the same time", "Buildings and units, in each building that makes them. One by one: the next waits until the first is done. More at once uses the money faster. A building that waits for its place counts too. The computer always makes one by one.",
            [.. Settings.Makes.Select(m => m.Name)], () => Array.FindIndex(Settings.Makes, m => m.Count == Settings.AtOnce), n => Settings.SetAtOnce(Settings.Makes[n].Count));
        Choice(list, "NewStance", "Stance of new units", "Guard: fight what comes near, then return. Aggressive: chase enemies on sight. Hold ground: never move without an order, not even when the sea comes. Units that are there already keep theirs.",
            [.. Settings.Stances.Select(s => s.Name)], () => Array.FindIndex(Settings.Stances, s => s.Stance == Settings.NewStance), n => Settings.SetNewStance(Settings.Stances[n].Stance));
        string back = $"{Keys.Name(Act.ResetView)} brings this view back in a match.";
        Choice(list, "Zoom", "Camera distance", $"Where a match starts. {back}", [.. Settings.Zooms.Select(z => z.Name)], () => Array.FindIndex(Settings.Zooms, z => z.Value == Settings.Zoom), n => Settings.SetZoom(Settings.Zooms[n].Value));
        Choice(list, "Tilt", "Camera angle", "How steeply the view looks down. \"Look from lower down when close\" in Controls still tips it up close to the ground.",
            [.. Settings.Tilts.Select(t => $"{t.Name}, {t.Value:0}°")], () => Array.FindIndex(Settings.Tilts, t => t.Value == Settings.Tilt), n => Settings.SetTilt(Settings.Tilts[n].Value));
        Choice(list, "Turn", "Camera rotation", $"Which way the view is turned at the start. In a match hold the wheel, or press {Keys.Name(Act.TurnLeft)} and {Keys.Name(Act.TurnRight)}. {back}",
            [.. Settings.Turns.Select(t => t.Name)], () => Array.FindIndex(Settings.Turns, t => t.Value == Settings.Turn), n => Settings.SetTurn(Settings.Turns[n].Value));
        AddHabits(list, Settings.FirstOfPlay, Enum.GetValues<Habit>()[^1]);
    }

    /// <summary>A setting with a few values. Past the last one it starts again.</summary>
    private void Choice(VBoxContainer list, string id, string name, string note, string[] values, Func<int> now, Action<int> choose)
    {
        HBoxContainer row = Row(list, name, note);
        Label value = null!;
        Key(row, "<", () => Step(-1), 48).Name = $"{id}Less";
        value = Words(row, values[now()], 20, Ink);
        value.HorizontalAlignment = HorizontalAlignment.Center;
        value.CustomMinimumSize = new Vector2(190, 0);
        Key(row, ">", () => Step(1), 48).Name = $"{id}More";
        void Step(int step) { choose((now() + step + values.Length) % values.Length); value.Text = values[now()]; }
    }

    private void AddHabits(VBoxContainer list, Habit first, Habit last)
    {
        for (Habit habit = first; habit <= last; habit++)
        {
            Habit which = habit;
            HBoxContainer row = Row(list, Settings.Habits[(int)habit].Name, Settings.Habits[(int)habit].Note);
            Button key = null!;
            key = Key(row, OnOff(which), () => { Settings.Set(which, !Settings.Has(which)); key.Text = OnOff(which); }, 170);
            key.Name = $"{which}Switch";
        }
    }

    private VBoxContainer List()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _page.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(list);
        return list;
    }

    // ---- Controls and keys ----

    private const string KeyHelp = "Click a key and press the new one, alone or with Ctrl, Alt or Shift. A right-click takes a key away. Numbers are for groups, Esc is for the menu.";

    private void AddControls()
    {
        VBoxContainer list = List();
        AddHabits(list, 0, Settings.FirstOfPlay - 1);
        for (int i = 0; i < Settings.Paces.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(list, Settings.Paces[i].Name, "From half to double.");
            Label value = null!;
            Key(row, "<", () => Change(-0.25f), 48);
            value = Words(row, $"{Settings.Pace(which) * 100:F0}%", 20, Ink);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            value.CustomMinimumSize = new Vector2(80, 0);
            Key(row, ">", () => Change(0.25f), 48);
            void Change(float step) { Settings.SetPace(which, Settings.Pace(which) + step); value.Text = $"{Settings.Pace(which) * 100:F0}%"; }
        }
        foreach (Act act in Enum.GetValues<Act>())
        {
            if (Array.Find(Keys.Parts, p => p.First == act) is { Name: not null } part) Words(list, part.Name.ToUpper(), 17, Gold).CustomMinimumSize = new Vector2(0, 40);
            HBoxContainer row = Row(list, Keys.Of(act).Name, Keys.Of(act).Note);
            for (int which = 0; which < 2; which++)
            {
                (Act, int) place = (act, which);
                Button key = _keys[place] = Key(row, "", () => Ask(place), 170);
                key.Name = $"{act}{which}";
                key.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { _asks = null; Keys.Set(act, place.Item2, default); ShowKeys(); Explain($"{Keys.Of(act).Name} has {(Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? "no key now" : "one key less")}."); } };
            }
        }
        ShowKeys();
    }

    private static string OnOff(Habit habit) => Settings.Has(habit) ? "On" : "Off";

    private HBoxContainer Row(VBoxContainer list, string name, string note)
    {
        var back = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        back.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.05f), ContentMarginLeft = 16, ContentMarginRight = 8, ContentMarginTop = 2, ContentMarginBottom = 2 });
        list.AddChild(back);
        HBoxContainer row = Line(back);
        row.MouseFilter = MouseFilterEnum.Pass;
        Words(row, name, 20, Ink).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (note != "") back.MouseEntered += () => { if (_asks == null) Explain($"{name}: {note}"); };
        return row;
    }

    private void Ask((Act Act, int Which) place)
    {
        _asks = place;
        ShowKeys();
        _keys[place].Text = "Press a key";
        Paint(_keys[place], true);
        Explain($"{Keys.Of(place.Act).Name}: press the new key. Esc leaves it as it is.");
    }

    private void ShowKeys()
    {
        foreach (((Act act, int which), Button key) in _keys)
        {
            Combo combo = Keys.Get(act, which);
            key.Text = combo.Code == Godot.Key.None ? "-" : combo.ToString();
            Paint(key, false);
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
        _rate.Text = $"{_frames / _time:F0} frames a second";
        _time = _frames = 0;
    }

    private void AddSetting(VBoxContainer list, Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        var back = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        back.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.05f), ContentMarginLeft = 16, ContentMarginRight = 8, ContentMarginTop = 3, ContentMarginBottom = 3 });
        list.AddChild(back);
        HBoxContainer row = Line(back);
        row.MouseFilter = MouseFilterEnum.Pass;
        Words(row, info.Name, 20, Ink).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Key(row, "<", () => Step(setting, -1), 48).Name = $"{setting}Less";
        Label value = _values[setting] = Words(row, "", 20, Ink);
        value.HorizontalAlignment = HorizontalAlignment.Center;
        value.CustomMinimumSize = new Vector2(190, 0);
        Key(row, ">", () => Step(setting, 1), 48).Name = $"{setting}More";
        back.MouseEntered += () => Explain($"{info.Name}: {info.Note}");
    }

    private void Step(Setting setting, int step)
    {
        // Past the last value it starts again. The number of screens differs from computer to computer.
        int count = setting == Setting.Monitor ? Math.Min(DisplayServer.GetScreenCount(), Video.Of(setting).Values.Length) : Video.Of(setting).Values.Length;
        Video.Set(setting, (Video.Get(setting) + step + count) % count);
        Explain($"{Video.Of(setting).Name}: {Video.Of(setting).Note}");
    }

    private void Explain(string text) => _note.Text = text;

    private void Refresh()
    {
        foreach ((Setting setting, Label value) in _values) value.Text = Video.Of(setting).Values[Video.Get(setting)];
        // The size of a window means nothing on a full screen.
        if (_values.TryGetValue(Setting.WindowSize, out Label? size)) size.Modulate = new Color(1, 1, 1, Video.Get(Setting.Mode) == 2 ? 1 : 0.35f);
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) Paint(_presets[level], level == preset);
        if (_own != null) _own.Text = preset < 0 ? "Your own mix" : "";
    }

    // ---- Building blocks ----

    private static HBoxContainer Line(Container into)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        into.AddChild(row);
        return row;
    }

    private static Label Words(Container into, string text, int size, Color colour)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", colour);
        into.AddChild(label);
        return label;
    }

    private static Button Key(Container into, string text, Action press, int wide, bool main = false)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(wide, 38), FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Pass };
        button.AddThemeFontSizeOverride("font_size", 20);
        Paint(button, main);
        button.Pressed += press;
        into.AddChild(button);
        return button;
    }

    private static void Paint(Button button, bool bright)
    {
        foreach ((string state, Color colour) in (ReadOnlySpan<(string, Color)>)[
            ("normal", bright ? Gold : new Color("1b2f3c")), ("hover", bright ? new Color("ffc766") : new Color("2a4658")), ("pressed", new Color("3f8f5a"))])
        {
            var style = new StyleBoxFlat { BgColor = colour, ContentMarginLeft = 12, ContentMarginRight = 12 };
            style.SetCornerRadiusAll(5);
            button.AddThemeStyleboxOverride(state, style);
        }
        button.AddThemeColorOverride("font_color", bright ? new Color("1a1200") : Ink);
        button.AddThemeColorOverride("font_hover_color", bright ? new Color("1a1200") : Colors.White);
    }
}
