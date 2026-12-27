using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// All settings in one panel at the left, and beside it what the one under the mouse does, as a picture that changes with its
/// value: graphics, video, sound, gameplay and controls. Every page fits without scrolling, also with large text. Every change works at once.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound, Gameplay, Controls, Language }

    private static readonly string[] TabNames = [N("Graphics"), N("Video"), N("Sound"), N("Gameplay"), N("Controls")];

    private static int Wide => Menu.Tight ? 800 : 900;
    /// <summary>All controls stand in one column of this width, in its middle.</summary>
    private const int ControlWide = 300, KeyWide = 146, ValueWide = 176;
    /// <summary>Short pages have room to say below each name what it does.</summary>
    private static bool Long => Current is Tab.Graphics or Tab.Gameplay || Current == Tab.Controls && _part > 0;
    /// <summary>The pages with the most lines have lower ones, so that they still fit.</summary>
    private static int RowHigh => (Menu.Tight, Long) switch { (true, true) => Current == Tab.Gameplay ? 28 : 32, (true, false) => Current == Tab.Sound ? 51 : 58, (false, true) => Current == Tab.Gameplay ? 34 : 38, _ => Current == Tab.Sound ? 55 : 68 };

    /// <summary>The player comes back to the part they used last.</summary>
    public static Tab Current { get; private set; } = Tab.Graphics;
    public event Action? Closed;
    /// <summary>Another language: the screen has to be made again.</summary>
    public event Action? Changed;
    /// <summary>Measure this computer, and with true only to choose the best preset.</summary>
    public event Action<bool>? Measure;
    /// <summary>A sound slider moved: let the player hear that channel.</summary>
    public event Action<string>? Sample;

    private readonly Dictionary<Setting, Label> _values = [];
    private readonly Dictionary<Setting, CheckButton> _switches = [];
    private readonly List<Button> _presets = [], _tabs = [];
    private readonly Dictionary<Setting, HSlider> _sliders = [];
    private readonly VBoxContainer _page = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Dictionary<(Act Act, int Which), Button> _keys = [];
    private (Act Act, int Which)? _asks; // the button that waits for a key
    private Label _rate = null!, _title = null!, _note = null!, _advice = null!;
    private Button _help = null!;
    private HBoxContainer _speed = null!;
    private Label? _own;
    private Button[] _sizeKeys = [];
    private HBoxContainer _foot = null!;
    private Demo _demo = null!;
    private Facts _facts = null!;
    private static int _part; // of the controls: 0 for the view and the hints, then the groups of keys, and last what is fixed
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        (Control root, VBoxContainer body) = Menu.Screen("flood", T("Settings"), T("Changes work at once and are remembered"), overBattle, overBattle ? Menu.OverBattle : 0.62f);
        AddChild(root);
        HBoxContainer tabs = Menu.Row(body, 8);
        foreach (Tab tab in Enum.GetValues<Tab>().Where(t => t != Tab.Language)) _tabs.Add(Menu.Key(tabs, TabNames[(int)tab], () => Open(tab), 180, 42, size: 20, option: true));
        Menu.Gap(tabs);
        // A globe and the names of languages in their own letters, so that it is found by whoever cannot read the rest.
        Button language = LanguageWindow.Key(tabs, () => Open(Tab.Language), 42);
        language.ToggleMode = true;
        _tabs.Add(language);
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, 10, Wide, sides: 24, above: Menu.Tight ? 12 : 20);
        panel.AddChild(_page);
        VBoxContainer about = Menu.Panel(both, Menu.Tight ? 8 : 12, 440, true, 26, Menu.Tight ? 16 : 24);
        about.AddChild(_demo = new Demo { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 170) });
        _title = Menu.Heading(about, "", 30, Menu.Gold);
        _note = Menu.Words(about, "", 20, wrap: 380);
        _note.AddThemeConstantOverride("line_spacing", 5);
        _note.CustomMinimumSize = new Vector2(380, 60);
        about.AddChild(_facts = new Facts { CustomMinimumSize = new Vector2(0, 104) });
        // How fast it runs now, what that means, and a button that helps.
        _speed = Menu.Row(about, 14);
        _speed.CustomMinimumSize = new Vector2(0, 46);
        _rate = Menu.Heading(_speed, "", 26);
        _advice = Menu.Words(_speed, "", 19, new Color("e2edf3"));
        (_advice.SizeFlagsHorizontal, _advice.ClipText) = (SizeFlags.ExpandFill, true);
        _help = Menu.Key(_speed, T("Use Medium"), Lower, 0, 44, size: 20, icon: "faster");
        _help.Visible = false;
        _foot = Menu.Row(body);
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
        _page.AddThemeConstantOverride("separation", Menu.Tight ? tab == Tab.Gameplay ? 1 : 3 : tab == Tab.Gameplay ? 4 : 6);
        _values.Clear();
        _switches.Clear();
        _keys.Clear();
        _asks = null;
        _presets.Clear();
        _own = null;
        _sliders.Clear();
        _sizeKeys = [];
        for (int n = 0; n < _tabs.Count; n++) _tabs[n].SetPressedNoSignal(n == (int)tab);
        _speed.Visible = tab == Tab.Graphics;
        AddFoot(tab);
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); ExplainPreset(); break;
            case Tab.Video: AddVideo(); Explain(Setting.Mode); break;
            case Tab.Sound: AddSound(); Explain(T("Sound"), T("Gold mark: the normal value."), "sound"); break;
            case Tab.Gameplay: AddGameplay(); break;
            case Tab.Controls: AddControls(); break;
            case Tab.Language: LanguageWindow.Fill(_page, () => Changed?.Invoke()); Explain(T("Language"), T("Texts and voices can speak two languages."), "Commanders"); break; // no text
        }
        Refresh();
    }

    private void AddFoot(Tab tab)
    {
        foreach (Node old in _foot.GetChildren()) { _foot.RemoveChild(old); old.QueueFree(); }
        Menu.Key(_foot, T("Back"), GoBack, 170, 56, size: 22, icon: "back");
        if (tab == Tab.Language) return;
        Menu.Key(_foot, tab switch { Tab.Graphics => T("Reset graphics"), Tab.Video => T("Reset video"), Tab.Sound => T("Reset sound"), Tab.Gameplay => T("Reset gameplay"), _ => T("Reset controls") }, Reset, 0, 56, size: 22, icon: "again");
        if (tab != Tab.Graphics || overBattle) return; // measuring would end the match
        Menu.Gap(_foot);
        Menu.Key(_foot, T("Speed test"), () => Measure?.Invoke(false), 0, 56, size: 22, icon: "clock");
        Menu.Key(_foot, T("Find the best for me"), () => Measure?.Invoke(true), 0, 56, size: 22, icon: "gear");
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); }
        else if (Current == Tab.Gameplay) { Settings.ResetGameplay(); Open(Tab.Gameplay); }
        else if (Current == Tab.Controls) { Settings.ResetControls(); Open(Tab.Controls); }
        else { Video.Reset(Current == Tab.Graphics); if (Current == Tab.Graphics) ExplainPreset(); }
    }

    private void Head(string name)
    {
        Label head = Menu.Heading(Rows, name, 22, Menu.Gold);
        (head.CustomMinimumSize, head.VerticalAlignment) = (new Vector2(0, (Menu.Tight ? 27 : 36) + (Long || Menu.Tight ? 0 : 8)), VerticalAlignment.Bottom);
    }

    private void AddGraphics()
    {
        HBoxContainer row = Menu.Row(_page, 6);
        Menu.Tag(row, T("Quality"), Menu.Ink, 21).CustomMinimumSize = new Vector2(100, 0);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            _presets.Add(Menu.Key(row, Video.NameOf(Video.Presets[level]), () => { Video.SetPreset(which); Refresh(); ExplainPreset(); }, 124, 40, size: 19, option: true));
        }
        _own = Menu.Words(row, "", 18, Menu.Sea, Look.Strong);
        Head(T("Sharpness"));
        AddList(Setting.Resolution, Setting.Smoothing);
        Head(T("Light and water"));
        AddList(Setting.Shadows, Setting.Glow);
        Head(T("Detail"));
        AddList(Setting.Filtering, Setting.KeepSmooth);
    }

    private void AddVideo()
    {
        Head(T("Screen"));
        AddList(Setting.Mode, Setting.FrameLimit);
        Head(T("What you see"));
        AddList(Setting.InterfaceSize, Setting.ShowRate);
    }

    private void AddList(Setting first, Setting last)
    {
        for (Setting setting = first; setting <= last; setting++)
            if (setting != Setting.Monitor || DisplayServer.GetScreenCount() > 1) AddSetting(setting);
    }

    private static readonly string[] VolumeNotes =
        [N("Everything together."), N("Calm while you build, louder in a fight."), N("Guns, explosions and machines."), N("The crews of your units and the announcer."), N("What you hear while nobody shoots."), N("What they say to you in a match.")];
    private static readonly string[] SwitchNotes =
        [N("When you select them or give an order."), N("Reports what happens."), N("No sound when you use another program.")];

    private void AddSound()
    {
        Head(T("Volume"));
        for (int i = 0; i < Settings.Volumes.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Volumes[i].Name, VolumeNotes[i], "sound" + i);
            Slider(row, 0, 1, 0.05, Settings.Volume(i), value => { Settings.SetVolume(which, (float)value); Sample?.Invoke(Settings.Volumes[which].Bus); return Share(which); }, Share(which), Settings.Volumes[i].First);
        }
        Head(T("Who speaks, and when"));
        for (int i = 0; i < Settings.Switches.Length; i++)
        {
            int which = i;
            AddSwitch(Row(Settings.Switches[i].Name, SwitchNotes[i], i == 2 ? "sound" : "sound3"), Settings.IsOn(i), on => Settings.Switch(which, on));
            if (i == 1)
                Choice("AnnouncerWords", T("How much the announcer says"), T("Few: only warnings."),
                    Settings.AnnouncerWords, () => Settings.AnnouncerSaysAll ? 0 : 1, n => Settings.SetAnnouncerSaysAll(n == 0), "sound3");
        }
    }

    /// <summary>The place of the control in a line. It has the same width everywhere, so that all of them stand below each other.</summary>
    private static HBoxContainer Place(HBoxContainer row)
    {
        HBoxContainer place = Menu.Row(row, 6);
        (place.CustomMinimumSize, place.Alignment) = (new Vector2(ControlWide, 0), BoxContainer.AlignmentMode.Center);
        return place;
    }

    private static CheckButton AddSwitch(HBoxContainer row, bool on, Action<bool> turn)
    {
        if (Current != Tab.Gameplay || !Menu.Tight) return Menu.Switch(Place(row), on, turn);
        // A switch is higher than the lines of this page. So it gives up its empty edge, or BACK would leave the screen.
        var low = new MarginContainer { MouseFilter = MouseFilterEnum.Pass };
        low.AddThemeConstantOverride("margin_top", -1);
        low.AddThemeConstantOverride("margin_bottom", -1);
        Place(row).AddChild(low);
        return Menu.Switch(low, on, turn);
    }

    /// <param name="moved">Takes the new value and says how it is written.</param>
    /// <param name="first">The value it has when nobody touched it. It gets a mark.</param>
    private static HSlider Slider(HBoxContainer row, double from, double to, double step, double now, Func<double, string> moved, string written, double first)
    {
        HBoxContainer place = Place(row);
        var slider = new HSlider { MinValue = from, MaxValue = to, Step = step, Value = now, CustomMinimumSize = new Vector2(226, 34), FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Pass };
        slider.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        place.AddChild(slider);
        slider.AddChild(new First((float)((first - from) / (to - from))));
        Label share = Menu.Words(place, "", 20, Menu.Ink, Look.Strong);
        share.CustomMinimumSize = new Vector2(62, 0);
        share.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += value => share.Text = moved(value);
        slider.SetMeta("share", share);
        if (written != "") share.Text = written;
        return slider;
    }

    /// <summary>A small mark over a slider at the value it has at first.</summary>
    private sealed partial class First(float share) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

        public override void _Draw()
        {
            Look.Turn(this);
            const float knob = 26;
            float x = knob / 2 + (Size.X - knob) * share;
            foreach ((float from, float to) in (ReadOnlySpan<(float, float)>)[(0, 6), (Size.Y - 6, Size.Y)]) DrawRect(new Rect2(x - 1.5f, from, 3, to - from), Menu.Gold);
        }
    }

    private static string AboutPreset(int preset) => preset switch
    {
        0 => T("For old computers."),
        1 => T("For laptops."),
        2 => T("For new computers."),
        3 => T("For the strongest computers."),
        _ => T("Your own choice."),
    };

    private void ExplainPreset()
    {
        Explain(Video.Preset < 0 ? T("Your own mix") : T($"Quality: {Video.NameOf(Video.Presets[Video.Preset])}"), AboutPreset(Video.Preset), "all");
        _facts.Show(-1, Video.Of(Setting.Resolution), Video.Get(Setting.Resolution), true);
        _demo.Show("all", Setting.Resolution);
    }

    // ---- How a match begins and behaves ----

    private void AddGameplay()
    {
        MatchChoice.Load();
        Head(T("The match"));
        Choice("GameSpeed", T("Speed at the start"), T($"In a match {Keys.Name(Act.Slower)} and {Keys.Name(Act.Faster)} change it."),
            [.. Battle.Speeds.Select(s => $"{s:0.##}x")], () => Array.IndexOf(Battle.Speeds, Settings.GameSpeed), n => Settings.SetGameSpeed(Battle.Speeds[n]));
        // The same choice as in the rules of the match set-up. A match keeps the sea that it began with.
        Choice("Sea", overBattle ? T("Speed of the sea, next match") : T("Speed of the sea"), overBattle ? T("For the next match.") : T("How fast the sea comes and goes."), // no text
            [.. MatchChoice.Seas.Select(s => s.Name)], () => (int)MatchChoice.Sea, n => MatchChoice.SetSea((SeaSpeed)n));
        Choice("AtOnce", T("Build queue"), T("How many a building makes at once."),
            [.. Settings.Makes.Select(m => m.Name)], () => Array.FindIndex(Settings.Makes, m => m.Count == Settings.AtOnce), n => Settings.SetAtOnce(Settings.Makes[n].Count));
        Choice("NewStance", T("Stance of new units"), T("Guard: fight near. Aggressive: chase. Hold ground: never move."),
            [.. Settings.Stances.Select(s => s.Name)], () => Array.FindIndex(Settings.Stances, s => s.Stance == Settings.NewStance), n => Settings.SetNewStance(Settings.Stances[n].Stance));
        AddHabits(Habit.AllAbilities, Habit.GoHome, Habit.PauseAway, Habit.AutoSave);
        Choice("Record", T("Your record"), T("Off: no new matches and medals are saved."), // no text
            [.. Settings.Recordings.Select(r => r.Name)], () => (int)Settings.Recording, n => Settings.SetRecording(Settings.Recordings[n].Recording));
        Choice("Commanders", T("Enemy commanders"), T("At the start and the end of a match."), // no text
            [.. Settings.CommanderTalks.Select(t => t.Name)], () => (int)Settings.CommanderTalk, n => Settings.SetCommanderTalk(Settings.CommanderTalks[n].Talk));
        Head(T("Camera at the start"));
        string back = T($"{Keys.Name(Act.ResetView)} brings this view back in a match.");
        Choice("Zoom", T("Distance"), back, [.. Settings.Zooms.Select(z => z.Name)], // no text
            () => Array.FindIndex(Settings.Zooms, z => z.Value == Settings.Zoom), n => Settings.SetZoom(Settings.Zooms[n].Value));
        Choice("Tilt", T("Angle"), T("How steep the camera looks down."), // no text
            [.. Settings.Tilts.Select(t => Menu.Facts(Settings.NameOfTilt(t.Name), $"{t.Value:0}°"))], () => Array.FindIndex(Settings.Tilts, t => t.Value == Settings.Tilt), n => Settings.SetTilt(Settings.Tilts[n].Value));
        Choice("Turn", T("Rotation"), T($"In a match hold the wheel, or press {Keys.Name(Act.TurnLeft)} and {Keys.Name(Act.TurnRight)}.") + " " + back, // no text
            [.. Settings.Turns.Select(t => t.Name)], () => Array.FindIndex(Settings.Turns, t => t.Value == Settings.Turn), n => Settings.SetTurn(Settings.Turns[n].Value));
        Head(T("What you see"));
        AddHabits(Habit.PlainSides, Habit.HealthBars, Habit.Hints, Habit.BrightFlashes);
        Explain(T("Gameplay"), T("Point at a line to see it."), "GameSpeed");
    }

    /// <summary>A setting with a few values. Past the last one it starts again.</summary>
    private void Choice(string id, string name, string note, string[] values, Func<int> now, Action<int> choose, string? shows = null)
    {
        Label value = null!;
        value = Arrows(Row(name, note, shows ?? id), id, step => { choose((now() + step + values.Length) % values.Length); Tell(); }, out _);
        Tell();
        void Tell()
        {
            value.Text = Shown(values[now()]);
            value.AddThemeFontSizeOverride("font_size", Menu.Letters(value.Text, 20, ValueWide, Look.Strong));
        }
    }

    /// <summary>The value of a setting between two arrows.</summary>
    private static Label Arrows(HBoxContainer row, string id, Action<int> step, out Button[] keys)
    {
        HBoxContainer place = Place(row);
        Button less = Arrow("Less", "left", -1); // no text
        Label value = Menu.Words(place, "", 20, font: Look.Strong);
        value.HorizontalAlignment = HorizontalAlignment.Center;
        value.CustomMinimumSize = new Vector2(ValueWide, 0);
        keys = [less, Arrow("More", "right", 1)]; // no text
        return value;

        Button Arrow(string name, string icon, int way)
        {
            Button key = Menu.Key(place, "", () => step(way), 44, Math.Min(RowHigh, 42) - 2, icon: icon);
            (key.SizeFlagsVertical, key.Name) = (SizeFlags.ShrinkCenter, id + name);
            return key;
        }
    }

    // ---- Controls and keys ----

    private static string KeyHelp => T("Click a key, then press the new one. Right-click: remove.");

    /// <summary>Opens the page on which the keys of an action stand.</summary>
    public void OpenKeys(Act act)
    {
        _part = Array.FindLastIndex(Keys.Parts, p => p.First <= act) + 1;
        Open(Tab.Controls);
    }

    /// <summary>Opens the page of what cannot be changed.</summary>
    public void OpenFixed()
    {
        _part = Keys.Parts.Length + 1;
        Open(Tab.Controls);
    }

    private void AddControls()
    {
        // The groups stand below each other at the side: a second row of tabs below the first would be hard to read.
        HBoxContainer both = Menu.Row(_page, Menu.Tight ? 16 : 22);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer list = Menu.Column(both, 6);
        list.CustomMinimumSize = new Vector2(Menu.Tight ? 132 : 150, 0);
        list.AddChild(new Control { CustomMinimumSize = new Vector2(0, Menu.Tight ? 2 : 6) });
        var group = new ButtonGroup();
        string[] names = [T("General"), .. Keys.Parts.Select(p => p.Name), T("Fixed keys")];
        for (int n = 0; n < names.Length; n++)
        {
            int part = n;
            // What follows are pages of keys, and the last one those that nobody can change.
            if (n == 1) Menu.Tag(list, T("Keys"), Menu.Gold, 19);
            if (n == 7) Menu.Line(list);
            Button key = Menu.Key(list, names[n], () => { _part = part; Callable.From(() => Open(Tab.Controls)).CallDeferred(); }, 0, Menu.Tight ? 42 : 46, size: 19, option: true);
            (key.ButtonGroup, key.Alignment) = (group, HorizontalAlignment.Left);
            key.SetPressedNoSignal(n == _part);
        }
        _rows = Menu.Column(both, Menu.Tight ? 3 : 6, true);
        if (_part == 0) AddView(); else if (_part <= Keys.Parts.Length) AddKeys(_part - 1); else AddFixed();
    }

    private VBoxContainer? _rows; // where the lines of the controls go
    private VBoxContainer Rows => Current == Tab.Controls && _rows != null ? _rows : _page;

    /// <summary>What the mouse and the numbers do. It cannot be changed, and says so.</summary>
    private void AddFixed()
    {
        Head(T("Mouse"));
        foreach ((string keys, string text) in (ReadOnlySpan<(string, string)>)[(T("Click, drag"), T("Select units")), (T("Right-click"), T("Move, or attack")), (T("Wheel"), T("Zoom")), (T("Hold the wheel"), T("Turn the view")), (T("Shift + click"), T("Add a unit, or drop it")), (T("Shift + order"), T("Queue the order")), (T("Ctrl + click"), T("Fire at that place")), (T("Both buttons"), T("Drag a line: a formation"))]) Line(keys, text);
        Head(T("Groups"));
        foreach ((string keys, string text) in (ReadOnlySpan<(string, string)>)[(T("Ctrl + 1 to 0"), T("Make a group of what is selected")), (T("1 to 0"), T("Select the group")), (T("Twice"), T("Go to the group"))]) Line(keys, text);
        Explain(T("Mouse and groups"), T("These cannot be changed."), "fixed");

        void Line(string keys, string text)
        {
            HBoxContainer row = Row(text, "", "fixed");
            Menu.Cap(Place(row), keys, 17, false);
        }
    }

    private void AddHabits(params ReadOnlySpan<Habit> habits)
    {
        foreach (Habit habit in habits)
            AddSwitch(Row(Settings.Habits[(int)habit].Name, Settings.Habits[(int)habit].Note, habit.ToString()), Settings.Has(habit), on => Settings.Set(habit, on)).Name = $"{habit}Switch";
    }

    private void AddView()
    {
        Head(T("View"));
        AddHabits(Habit.EdgeScroll, Habit.ZoomToMouse, Habit.LowView);
        Head(T("Speed"));
        for (int i = 0; i < Settings.Paces.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Paces[i].Name, T("From half as fast to twice as fast."), "pace" + i);
            Slider(row, 0.5, 2, 0.25, Settings.Pace(which), value => { Settings.SetPace(which, (float)value); return $"{Settings.Pace(which) * 100:F0}%"; }, $"{Settings.Pace(which) * 100:F0}%", 1);
        }
        Explain(T("Controls"), T("Point at a line to see it."), nameof(Habit.EdgeScroll));
    }

    private void AddKeys(int part)
    {
        (string name, Act first) = Keys.Parts[part];
        int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
        AddKeyHead(name);
        for (int n = (int)first; n < end; n++)
        {
            var act = (Act)n;
            HBoxContainer row = Row(Keys.Of(act).Name, Keys.Of(act).Note == "" ? KeyHelp : Shown(Keys.Of(act).Note) + ".", "key" + act);
            for (int which = 0; which < 2; which++)
            {
                (Act, int) place = (act, which);
                Button key = _keys[place] = Menu.Key(row, "", () => Ask(place), KeyWide, RowHigh - 2, size: 18, option: true);
                key.Name = $"{act}{which}";
                key.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { _asks = null; Keys.Set(act, place.Item2, default); ShowKeys(); Explain(Keys.Of(act).Name, Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? T("It has no key now.") : T("It has one key less."), "key" + act); } };
            }
        }
        ShowKeys();
        Explain(T("Keys"), KeyHelp, "keys" + part);
    }

    /// <summary>The name of a group, and what the two columns of keys are.</summary>
    private void AddKeyHead(string name)
    {
        HBoxContainer head = Menu.Row(Rows, 8);
        head.CustomMinimumSize = new Vector2(0, Menu.Tight ? 26 : 38);
        Menu.Heading(head, name, 22, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (string column in (ReadOnlySpan<string>)[T("Key"), T("Second key")])
        {
            Label label = Menu.Tag(head, column);
            label.CustomMinimumSize = new Vector2(KeyWide, 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        head.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
    }

    private HBoxContainer Row(string name, string note, string picture)
    {
        HBoxContainer row = Line(name, note, out PanelContainer back);
        back.MouseEntered += () => { if (_asks == null && note != "") Explain(name, note, picture); };
        return row;
    }

    /// <summary>One line of a page: the name, on a short page with what it does below it, and room for the control at the right.</summary>
    private HBoxContainer Line(string name, string note, out PanelContainer back)
    {
        back = Menu.Field(Rows, 16, Menu.Tight || Current == Tab.Gameplay ? 0 : 2); // the page Gameplay has the most lines
        HBoxContainer row = Menu.Row(back, 8);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, RowHigh + (Current == Tab.Controls && !Long ? 14 : 0));
        if (!Long && Current != Tab.Controls) back.SizeFlagsVertical = SizeFlags.ExpandFill; // a short page shares its height, the shortest does not
        VBoxContainer words = Menu.Column(row, -2, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Words(words, name, 20, font: Long ? null : Look.Strong).ClipText = true;
        if (Long || note == "") return row;
        // The first sentence is enough here. The rest stands beside the picture.
        Label about = Menu.Words(words, FirstOf(note), 18, new Color("c9dae2"));
        (about.ClipText, about.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        return row;
    }

    /// <summary>The first sentence of a note, without its end.</summary>
    private static string FirstOf(string note) => Shown(note).Split([". ", "。"], StringSplitOptions.None)[0].TrimEnd('.');

    private void Ask((Act Act, int Which) place)
    {
        _asks = place;
        ShowKeys();
        _keys[place].Text = T("Press a key");
        _keys[place].AddThemeFontSizeOverride("font_size", Menu.Letters(_keys[place].Text, 18, KeyWide - 18, Look.Strong));
        _keys[place].SetPressedNoSignal(true);
        Explain(Keys.Of(place.Act).Name, T("Press the new key. Esc leaves it as it is."), "key" + place.Act);
    }

    private void ShowKeys()
    {
        foreach (((Act act, int which), Button key) in _keys)
        {
            Combo combo = Keys.Get(act, which);
            bool none = combo.Code == Godot.Key.None;
            string says = none ? T("Add") : combo.ToString() switch { "," => T("Comma"), "." => T("Full stop"), ";" => T("Semicolon"), string other => other };
            (key.Text, int size) = Look.Fit(KeyWide - 18, 18, says, none ? says : combo.Short);
            key.AddThemeFontSizeOverride("font_size", size);
            key.SetPressedNoSignal(false);
            // An action without any key stands out.
            Color colour = !none ? Menu.Ink : Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? new Color("ff8a78") : new Color("93abb8");
            foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color"]) key.AddThemeColorOverride(state, colour);
        }
    }

    // The new key must come here before the buttons and the menu get it.
    public override void _Input(InputEvent input)
    {
        if (_asks is not { } place || input is not InputEventKey { Echo: false } key) return;
        GetViewport().SetInputAsHandled();
        if (!key.Pressed) return;
        Combo combo = Combo.Of(key);
        string name = Keys.Of(place.Act).Name;
        if (combo.Code == Godot.Key.Escape) { _asks = null; ShowKeys(); Explain(T("Keys"), KeyHelp, "key" + place.Act); return; }
        if (!Keys.CanUse(combo.Code)) { if (combo.Code is >= Godot.Key.Key0 and <= Godot.Key.Key9) Explain(name, T("The numbers are for groups. Press another key, or Esc."), "key" + place.Act); return; }
        _asks = null;
        Act? robbed = Keys.Set(place.Act, place.Which, combo);
        ShowKeys();
        Explain(name, robbed is { } other ? Keys.Get(other, 0) == default && Keys.Get(other, 1) == default
            ? T($"The key is {combo} now. Before it was \"{Keys.Of(other).Name}\", which has no key now.")
            : T($"The key is {combo} now. Before it was \"{Keys.Of(other).Name}\", which still has its other key.") : T($"The key is {combo} now."), "key" + place.Act);
    }

    private static string Share(int which) => Settings.Volume(which) < 0.01f ? T("Off") : $"{Settings.Volume(which) * 100:F0}%";

    public override void _ExitTree()
    {
        Video.Changed -= Refresh;
        Graphics.Holds = false;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _frames++;
        if (_time < (_rate.Text == "" ? 0.15 : 0.5)) return; // the first number comes at once
        double rate = _frames / _time;
        _time = _frames = 0;
        // Below 30 a battle is hard to play, from 50 on it feels smooth.
        bool slow = rate < 30, fair = rate < 50;
        int frames = (int)Math.Round(rate, MidpointRounding.AwayFromZero);
        _rate.Text = P(frames, $"{rate:F0} FRAMES A SECOND", $"{rate:F0} FRAMES A SECOND");
        _rate.AddThemeColorOverride("font_color", slow ? Look.Bad : fair ? Menu.Gold : Look.Good);
        int lower = Math.Max(Video.Preset < 0 ? Video.Nearest : Video.Preset, 0) - 1;
        _advice.Text = slow ? T("Too few for a smooth battle") : fair ? T("Playable, but not smooth") : T("Smooth");
        _help.Visible = fair && (lower >= 0 || Video.Get(Setting.Resolution) > 0);
        _help.Text = lower >= 0 ? T($"Use {Video.NameOf(Video.Presets[lower])}").Caps() : T("FEWER LINES");
    }

    /// <summary>The advice under the picture: one quality lower, or fewer lines when there is no lower one.</summary>
    private void Lower()
    {
        int lower = Math.Max(Video.Preset < 0 ? Video.Nearest : Video.Preset, 0) - 1;
        if (lower >= 0) { Video.SetPreset(lower); ExplainPreset(); }
        else { Video.Set(Setting.Resolution, Video.Get(Setting.Resolution) - 1); Explain(Setting.Resolution); }
        Refresh();
    }

    private void AddSetting(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        HBoxContainer row = Line(info.Name, info.Note, out PanelContainer back);
        if (info.Values is ["Off", "On"]) // no text. One switch instead of two arrows
        {
            CheckButton turn = _switches[setting] = AddSwitch(row, Video.Has(setting), on => { Video.Set(setting, on ? 1 : 0); Explain(setting); });
            turn.Name = $"{setting}More";
        }
        else if (info.Values[0].EndsWith('%'))
        {
            HSlider slider = null!;
            bool held = false;
            slider = _sliders[setting] = Slider(row, 0, info.Values.Length - 1, 1, Video.Get(setting), value =>
            {
                // The panels must not change their size under the mouse, so this waits until the slider is let go.
                if (!held || setting != Setting.InterfaceSize) Video.Set(setting, (int)value);
                _demo.QueueRedraw();
                return info.Values[(int)value];
            }, "", info.Usual);
            slider.Name = $"{setting}Slider";
            slider.DragStarted += () => held = true;
            slider.DragEnded += _ => { held = false; if (Video.Get(setting) != (int)slider.Value) Video.Set(setting, (int)slider.Value); };
        }
        else
        {
            _values[setting] = Arrows(row, setting.ToString(), step => Step(setting, step), out Button[] keys);
            if (setting == Setting.WindowSize) _sizeKeys = keys;
        }
        back.MouseEntered += () => Explain(setting);
    }

    private void Step(Setting setting, int step)
    {
        // Past the last value it starts again. The number of screens differs from computer to computer.
        int count = setting == Setting.Monitor ? Math.Min(DisplayServer.GetScreenCount(), Video.Of(setting).Values.Length) : Video.Of(setting).Values.Length;
        Video.Set(setting, (Video.Get(setting) + step + count) % count);
        Explain(setting);
    }

    // ---- What a setting does ----

    private void Explain(string title, string note, string picture)
    {
        (_title.Text, _note.Text) = (Shown(title).Caps(), Shown(note));
        _facts.Show(-1, null, -1);
        _demo.Show(picture, null);
    }

    private void Explain(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        (_title.Text, _note.Text) = (Shown(info.Name).Caps(), Shown(info.Note));
        _facts.Show(info.Cost, info, Video.Get(setting));
        _demo.Show(setting.ToString(), setting);
    }

    /// <summary>What a setting can cost, and which value each quality has.</summary>
    private sealed partial class Facts : Control
    {
        private static readonly string[] Costs = [N("At its highest it costs almost nothing."), N("At its highest it costs a little."), N("At its highest it costs some speed."), N("At its highest it costs much speed.")];
        private int _cost = -1, _now;
        private SettingInfo? _info;

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public void Show(int cost, SettingInfo? info, int now, bool all = false) { (_cost, _info, _now) = (cost, info, now); Visible = cost >= 0 || all; QueueRedraw(); }

        public override void _Draw()
        {
            Look.Turn(this);
            if (_info is not { Levels: { } levels } info) return;
            if (_cost < 0) Look.Plain(this, new Vector2(0, 24), T("RESOLUTION AT EACH QUALITY"), 19, Menu.Ink, font: Look.Title);
            else Look.Plain(this, new Vector2(0, 22), T("SPEED"), 19, Menu.Ink, font: Look.Title);
            Color colour = _cost switch { 0 => Look.Good, 1 => Look.Good, 2 => Menu.Gold, _ => Look.Bad };
            float bars = Look.Wide(T("SPEED"), 19, Look.Title) + 19;
            for (int n = 0; n < 3 && _cost >= 0; n++) DrawRect(new Rect2(bars + n * 30, 9, 26, 13), n < Math.Max(_cost, 0) ? colour : new Color(1, 1, 1, 0.13f));
            if (_cost >= 0) Look.Plain(this, new Vector2(bars + 102, 22), Costs[_cost], Menu.Letters(Costs[_cost], 18, Size.X - bars - 102, Look.Letters), new Color("d3e2ea"));
            // A small table: nothing here can be clicked, so nothing has a frame.
            float wide = Size.X / 4;
            DrawRect(new Rect2(0, 66, Size.X, 1), new Color(0.55f, 0.75f, 0.84f, 0.3f));
            for (int n = 0; n < 4; n++)
            {
                bool on = levels[n] == _now;
                Look.Plain(this, new Vector2(n * wide, 58), Video.NameOf(Video.Presets[n]).Caps(), 18, on ? Menu.Sea : new Color("c3d5de"), font: Look.Title);
                Look.Plain(this, new Vector2(n * wide, 91), Video.NameOf(info.Values[levels[n]]), 20, on ? Menu.Sea : Menu.Ink, font: Look.Strong);
            }
        }
    }

    private void Refresh()
    {
        foreach ((Setting setting, Label value) in _values) value.Text = Video.NameOf(Video.Of(setting).Values[Video.Get(setting)]);
        foreach ((Setting setting, CheckButton turn) in _switches) turn.SetPressedNoSignal(Video.Has(setting));
        foreach ((Setting setting, HSlider slider) in _sliders)
        {
            slider.SetValueNoSignal(Video.Get(setting));
            ((Label)slider.GetMeta("share")).Text = Video.Of(setting).Values[Video.Get(setting)];
        }
        _demo.QueueRedraw();
        // The size of a window means nothing on a full screen.
        if (_values.TryGetValue(Setting.WindowSize, out Label? size))
        {
            bool window = Video.Get(Setting.Mode) == 2;
            size.Modulate = new Color(1, 1, 1, window ? 1 : 0.45f);
            foreach (Button key in _sizeKeys) key.Disabled = !window;
        }
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) _presets[level].SetPressedNoSignal(level == preset);
        if (_own != null) _own.Text = preset < 0 ? T("Own mix") : "";
    }
}
