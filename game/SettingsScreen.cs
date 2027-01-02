using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// All settings: graphics, video, sound, gameplay and controls, on every page in lines of one height with their controls on one edge.
/// Where a picture can show what the line under the mouse does, it stands beside or below them and changes with the value. Every page fits without scrolling, also with large text. Every change works at once.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound, Gameplay, View, Controls, Language }

    private static readonly string[] TabNames = [N("Graphics"), N("Video"), N("Sound"), N("Gameplay"), N("View"), N("Controls")];

    private const int KeyWide = 146, ValueWide = 272;
    /// <summary>The pages of keys have lower lines: they are lists of sixteen. The others are as high as the longest of them allows.</summary>
    private static float RowHigh => Current == Tab.Sound && !Menu.Tight ? Kit.High + 8
        : Current == Tab.Controls && _part is not (0 or MousePart) && _part != PadPart ? Kit.Low + (Menu.Tight ? 0 : 4)
        : Kit.High + (Menu.Tight ? 0 : (int)Math.Clamp(12 + (((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size.Y - 1080) / 10, 4, 12));

    /// <summary>The player comes back to the part they used last.</summary>
    public static Tab Current { get; private set; } = Tab.Graphics;
    public event Action? Closed;
    /// <summary>Another language: the screen has to be made again.</summary>
    public event Action? Changed;
    /// <summary>Measure this computer, and with true only to choose the best preset.</summary>
    public event Action<bool>? Measure;
    /// <summary>A sound slider moved: let the player hear that channel.</summary>
    public event Action<string>? Sample;

    private readonly Dictionary<Setting, Button> _values = [];
    private readonly Dictionary<Setting, CheckButton> _switches = [];
    private readonly List<Button> _presets = [], _tabs = [];
    private readonly Dictionary<Setting, HSlider> _sliders = [];
    private HBoxContainer _all = null!; // the panels of the page
    private VBoxContainer _page = null!, _rows = null!; // a panel, and the column in it that takes the next line
    private readonly Dictionary<(Act Act, int Which), Button> _keys = [];
    private (Act Act, int Which)? _asks; // the button that waits for a key
    private Label? _rate, _title, _note;
    private Button? _help;
    private Label? _noHdr;
    private Label? _own;
    private SlabFoot _foot = null!;
    private Demo? _demo;
    private Facts? _facts;
    private const int MousePart = 1, FirstKeys = 2;
    private static int FixedPart => FirstKeys + Keys.Parts.Length;
    private static int _part; // of the controls: the view, the mouse, the groups of keys, what is fixed, and the pages for the controller
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        (Control root, VBoxContainer body) = Menu.Screen("flood", T("Settings"), overBattle, overBattle ? Menu.OverBattle : 0.62f);
        AddChild(root);
        HBoxContainer tabs = Menu.Head(body);
        foreach (Tab tab in Enum.GetValues<Tab>().Where(t => t != Tab.Language)) _tabs.Add(Menu.Key(tabs, TabNames[(int)tab], () => Open(tab), 0, Kit.Low, size: Kit.Text, option: true));
        tabs.SetMeta(PadMenus.Tabs, true);
        tabs.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0), MouseFilter = MouseFilterEnum.Ignore });
        // A globe and the names of languages in their own letters, so that it is found by whoever cannot read the rest.
        Button language = LanguageWindow.Key(tabs, () => Open(Tab.Language));
        language.ToggleMode = true;
        _tabs.Add(language);
        _all = Menu.Row(body, 16);
        _foot = SlabFoot.Under(body, GoBack);
        Video.Changed += Refresh;
        Hdr.Changed += Refresh;
        Graphics.Holds = true;
        Open(Current);
    }

    /// <summary>The same as the Back button.</summary>
    public void GoBack() { if (CloseQuestion()) Again(); else Closed?.Invoke(); }

    public void Open(Tab tab)
    {
        Current = tab;
        Pad.MousePage = tab == Tab.Controls && _part == MousePart;
        foreach (Node old in _all.GetChildren()) { _all.RemoveChild(old); old.QueueFree(); }
        (_demo, _facts, _rate, _title, _note, _help) = (null, null, null, null, null, null);
        // The panels end below the last line. Only the controls have a picture that takes the rest of the page.
        _all.SizeFlagsVertical = tab == Tab.Graphics && !_details || tab == Tab.Controls && (HasPicture || _part == PadPart + 1) ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
        bool wide = tab == Tab.Graphics && !_details, beside = !wide && (tab is Tab.Graphics or Tab.Video);
        _rows = _page = Menu.Panel(_all, Menu.Tight ? 4 : 8, tab is Tab.Gameplay or Tab.View or Tab.Sound ? Menu.Tight ? 0 : 1240 : !beside ? 0 : tab == Tab.Graphics ? Menu.Tight ? 1000 : 1140 : Menu.Tight ? 840 : 700, !beside && (Menu.Tight || tab is not (Tab.Gameplay or Tab.View)), 24, Menu.Tight ? 12 : 20);
        _values.Clear();
        _switches.Clear();
        _keys.Clear();
        _asks = null;
        _padKeys.Clear();
        _padDeeds.Clear();
        CloseQuestion();
        PadHand.Ask(null);
        _presets.Clear();
        _own = null;
        _sliders.Clear();
        for (int n = 0; n < _tabs.Count; n++) _tabs[n].SetPressedNoSignal(n == (int)tab);
        AddFoot(tab);
        if (beside) AddPicture(tab);
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); ShowPreset(); break;
            case Tab.Video: AddVideo(); ShowPicture(nameof(Setting.Mode), Setting.Mode); break;
            case Tab.Sound: AddSound(); ShowPicture("sound"); break; // no text
            case Tab.Gameplay: AddGameplay(); break;
            case Tab.View: AddLooks(); break;
            case Tab.Controls: AddControls(); break;
            case Tab.Language: LanguageWindow.Fill(_page, () => Changed?.Invoke(), 5); break;
        }
        Refresh();
    }

    /// <summary>Beside the lines: what the one under the mouse does.</summary>
    private void AddPicture(Tab tab)
    {
        VBoxContainer about = Menu.Panel(_all, 12, 0, true, 24, Menu.Tight ? 16 : 24);
        about.AddChild(_demo = new Demo { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 170) });
        _title = Menu.Heading(about, "", Kit.Title);
        _note = Menu.Words(about, "", Kit.Text, Kit.Quiet, wrap: 380);
        about.AddChild(_facts = new Facts { CustomMinimumSize = new Vector2(0, 104) });
        if (tab != Tab.Graphics) return;
        AddSpeed(about);
    }

    /// <summary>How fast it runs now, a button that helps, and the one that opens or folds the details.</summary>
    private void AddSpeed(VBoxContainer into)
    {
        HBoxContainer speed = Menu.Row(into, 12);
        speed.CustomMinimumSize = new Vector2(0, Kit.Low);
        _rate = Menu.Heading(speed, "", Kit.Text);
        _own = Menu.Words(speed, "", Kit.Text, Kit.Chosen, Look.Strong);
        Menu.Gap(speed);
        _help = Menu.Key(speed, T("Use Medium"), Lower, 0, Kit.Low, size: Kit.Text, icon: "faster");
        _help.Visible = false;
        Menu.Key(speed, T("Detail"), () => Callable.From(() => ShowDetails(!_details)).CallDeferred(), 0, Kit.Low, size: Kit.Text, icon: _details ? "minus" : "plus").Name = "Details"; // no text
    }

    private void AddFoot(Tab tab)
    {
        _foot.OnlyBack();
        if (tab == Tab.Language) return;
        _foot.Small(tab switch { Tab.Graphics => T("Reset graphics"), Tab.Video => T("Reset video"), Tab.Sound => T("Reset sound"), Tab.Gameplay => T("Reset gameplay"), Tab.View => T("Back to normal", "camera"), _ => T("Reset this page") }, "again", Reset);
        // Where nothing stands beside the lines, what there is to say about the one under the mouse stands here.
        if (tab is Tab.Gameplay or Tab.View or Tab.Sound or Tab.Controls) (_note = RecordScreen.Cut(Menu.Words(_foot.Keys, "", Kit.Text, Kit.Quiet))).HorizontalAlignment = HorizontalAlignment.Right;
        if (tab != Tab.Graphics || overBattle) return; // measuring would end the match
        Menu.Gap(_foot.Keys);
        _foot.Small(T("Speed test"), "clock", () => Measure?.Invoke(false));
        _foot.Small(T("Find the best for me"), "gear", () => Measure?.Invoke(true));
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); }
        else if (Current == Tab.Gameplay) { Settings.ResetGameplay(); Open(Tab.Gameplay); }
        else if (Current == Tab.View) { Settings.ResetView(); Open(Tab.View); }
        else if (Current == Tab.Controls) { ResetPart(); Open(Tab.Controls); }
        else { Video.Reset(Current == Tab.Graphics); if (Current == Tab.Graphics) ShowPreset(); }
    }

    private void Head(string name)
    {
        // Away from the lines above it, nearer to its own, but not on them.
        var place = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach ((string side, int room) in (ReadOnlySpan<(string, int)>)[("top", _rows.GetChildCount() == 0 ? 0 : Menu.Tight ? 16 : 28), ("bottom", Menu.Tight ? 4 : 8)]) place.AddThemeConstantOverride("margin_" + side, room);
        _rows.AddChild(place);
        Menu.Heading(place, name, Kit.Title);
    }

    /// <summary>Two columns of lines beside each other. The first one takes the next lines.</summary>
    private VBoxContainer[] Columns(VBoxContainer into)
    {
        HBoxContainer both = Menu.Row(into, 40);
        var columns = new VBoxContainer[2];
        for (int n = 0; n < 2; n++) (columns[n] = Menu.Column(both, 0, true)).CustomMinimumSize = new Vector2(100, 0); // both are equally wide
        _rows = columns[0];
        return columns;
    }

    /// <summary>Whether all settings of the graphics are seen, or only the four qualities.</summary>
    private static bool _details;

    /// <summary>Opens or closes what stands below the four qualities.</summary>
    internal void ShowDetails(bool all) { _details = all; if (Current == Tab.Graphics) Open(Tab.Graphics); }

    private void AddGraphics()
    {
        HBoxContainer row = Menu.Row(_page, 12);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            Button key = Menu.Key(row, Video.NameOf(Video.Presets[level]), () => { Video.SetPreset(which); Refresh(); ShowPreset(); }, 0, _details ? Kit.High : Kit.Tall + 12, size: _details ? Kit.Text : Kit.Page, option: true);
            key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _presets.Add(key);
        }
        if (!_details)
        {
            // Four large choices and what they look like. All else is one press away.
            _page.AddChild(_demo = new Demo { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 170) });
            AddSpeed(_page);
            return;
        }
        VBoxContainer[] columns = Columns(_page);
        Head(T("Sharpness"));
        AddList(Setting.Resolution, Setting.Smoothing);
        Head(T("Light and water"));
        AddList(Setting.Shadows, Setting.Hdr);
        _rows = columns[1];
        Head(T("Detail"));
        AddList(Setting.Filtering, Setting.KeepSmooth);
    }

    private void AddVideo()
    {
        _rows = Menu.Column(_page, 0);
        Head(T("Screen"));
        AddList(Setting.Mode, Setting.FrameLimit);
        Head(T("What you see"));
        AddList(Setting.InterfaceSize, Setting.ShowRate);
    }

    private void AddList(Setting first, Setting last)
    {
        for (Setting setting = first; setting <= last; setting++)
            if (setting switch { Setting.Monitor => DisplayServer.GetScreenCount() > 1, Setting.SharpText => WindowPoints.Matters, Setting.Hdr => Hdr.Fits || Video.Has(Setting.Hdr), _ => true }) AddSetting(setting);
    }

    private static readonly string[] VolumeNotes =
        [N("Everything together."), N("Calm while you build, louder in a fight."), N("Guns, explosions and machines."), N("The crews of your units and the announcer."), N("What you hear while nobody shoots."), N("What they say to you in a match.")];
    private static readonly string[] SwitchNotes =
        [N("When you select them or give an order."), N("Reports what happens."), N("No sound when you use another program.")];

    private void AddSound()
    {
        VBoxContainer[] columns = Columns(_page);
        Head(T("Volume"));
        for (int i = 0; i < Settings.Volumes.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Volumes[i].Name, VolumeNotes[i], "sound" + i, () => Settings.Volume(which) != Settings.Volumes[which].First);
            Slider(row, 0, 1, 0.05, Settings.Volume(i), value => { Settings.SetVolume(which, (float)value); Sample?.Invoke(Settings.Volumes[which].Bus); return Share(which); }, Share(which), Settings.Volumes[i].First);
        }
        _rows = columns[1];
        Head(T("Who speaks, and when"));
        for (int i = 0; i < Settings.Switches.Length; i++)
        {
            int which = i;
            AddSwitch(Row(Settings.Switches[i].Name, SwitchNotes[i], i == 2 ? "sound" : "sound3", () => Settings.IsOn(which) != Settings.Switches[which].First), Settings.IsOn(i), on => Settings.Switch(which, on));
            if (i == 1)
                Choice("AnnouncerWords", T("How much the announcer says"), T("Few: only warnings."),
                    Settings.AnnouncerWords, () => Settings.AnnouncerSaysAll ? 0 : 1, n => Settings.SetAnnouncerSaysAll(n == 0), 0, "sound3");
        }
    }

    private static CheckButton AddSwitch(HBoxContainer row, bool on, Action<bool> turn)
    {
        CheckButton key = Menu.Switch(row, on, turn);
        key.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return key;
    }

    /// <param name="moved">Takes the new value and says how it is written.</param>
    /// <param name="first">The value it has when nobody touched it. It gets a mark.</param>
    private static HSlider Slider(HBoxContainer row, double from, double to, double step, double now, Func<double, string> moved, string written, double first)
    {
        HBoxContainer place = Menu.Row(row, 8);
        var slider = new HSlider { MinValue = from, MaxValue = to, Step = step, Value = now, CustomMinimumSize = new Vector2(226, 34), FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Pass };
        slider.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        place.AddChild(slider);
        slider.AddChild(new First((float)((first - from) / (to - from))));
        Label share = Menu.Words(place, "", Kit.Text, Kit.Rest, Look.Strong);
        share.CustomMinimumSize = new Vector2(68, 0);
        share.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += value => share.Text = Shown(moved(value));
        slider.SetMeta("share", share);
        if (written != "") share.Text = Shown(written);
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
            foreach ((float from, float to) in (ReadOnlySpan<(float, float)>)[(0, 6), (Size.Y - 6, Size.Y)]) DrawRect(new Rect2(x - 1.5f, from, 3, to - from), Kit.Rest);
        }
    }

    private void ShowPreset()
    {
        ShowPicture("all"); // no text
        _demo?.Show("all", Setting.Resolution);
    }

    // ---- How a match begins and behaves ----

    private void AddGameplay()
    {
        MatchChoice.Load();
        VBoxContainer[] columns = Columns(_page);
        Head(T("The match"));
        Choice("GameSpeed", T("Speed at the start"), T($"In a match {Keys.Name(Act.Slower)} and {Keys.Name(Act.Faster)} change it."),
            [.. Battle.Speeds.Select(s => $"×{s:0.##}")], () => Array.IndexOf(Battle.Speeds, Settings.GameSpeed), n => Settings.SetGameSpeed(Battle.Speeds[n]), Array.IndexOf(Battle.Speeds, 1));
        // The same choice as in the rules of the match set-up. A match keeps the sea that it began with.
        Choice("Sea", overBattle ? T("Speed of the sea, next match") : T("Speed of the sea"), "", // no text
            [.. MatchChoice.Seas.Select(s => s.Name)], () => (int)MatchChoice.OwnSea, n => MatchChoice.SetSea((SeaSpeed)n), (int)MatchChoice.UsualSea);
        Choice("AtOnce", T("Build queue"), "",
            [.. Settings.Makes.Select(m => m.Name)], () => Array.FindIndex(Settings.Makes, m => m.Count == Settings.AtOnce), n => Settings.SetAtOnce(Settings.Makes[n].Count), Array.FindIndex(Settings.Makes, m => m.Count == 1));
        Choice("NewStance", T("Stance of new units"), T("Guard: fight near. Aggressive: chase. Hold ground: never move."),
            [.. Settings.Stances.Select(s => s.Name)], () => Array.FindIndex(Settings.Stances, s => s.Stance == Settings.NewStance), n => Settings.SetNewStance(Settings.Stances[n].Stance), Array.FindIndex(Settings.Stances, s => s.Stance == Stance.Guard));
        AddHabits(Habit.AllAbilities, Habit.GoHome);
        _rows = columns[1];
        Head(T("Your matches"));
        NameWindow.Key(Row(T("Your name"), "", "", () => false), this, null, Kit.High).CustomMinimumSize = new Vector2(ValueWide, Kit.High);
        AddHabits(Habit.AutoSave, Habit.PauseAway);
        Choice("Record", T("Your record"), T("Off: no new matches and medals are saved."), // no text
            [.. Settings.Recordings.Select(r => r.Name)], () => (int)Settings.Recording, n => Settings.SetRecording(Settings.Recordings[n].Recording), (int)Recording.On);
        Choice("Commanders", T("Enemy commanders"), T("At the start and the end of a match."), // no text
            [.. Settings.CommanderTalks.Select(t => t.Name)], () => (int)Settings.CommanderTalk, n => Settings.SetCommanderTalk(Settings.CommanderTalks[n].Talk), (int)CommanderTalk.Voice);
        AddSwitch(Row(T("Rivals remember"), "", "", () => !Settings.RivalsRemember), Settings.RivalsRemember, Settings.SetRivalsRemember).Name = "RivalsSwitch"; // no text
    }

    // ---- What a match looks like ----

    private void AddLooks()
    {
        VBoxContainer[] columns = Columns(_page);
        Head(T("What you see"));
        AddHabits(Habit.PlainSides, Habit.HealthBars, Habit.Hints, Habit.BrightFlashes, Habit.CameraShake, Habit.Scenes);
        _rows = columns[1];
        Head(T("Camera at the start"));
        string back = T($"{Keys.Name(Act.ResetView)} brings this view back in a match.");
        Choice("Zoom", T("Distance"), back, [.. Settings.Zooms.Select(z => z.Name)], // no text
            () => Array.FindIndex(Settings.Zooms, z => z.Value == Settings.Zoom), n => Settings.SetZoom(Settings.Zooms[n].Value), Array.FindIndex(Settings.Zooms, z => z.Value == Battle.NormalZoom));
        Choice("Tilt", T("Angle"), "", // no text
            [.. Settings.Tilts.Select(t => Menu.Facts(Settings.NameOfTilt(t.Name), $"{t.Value:0}°"))], () => Array.FindIndex(Settings.Tilts, t => t.Value == Settings.Tilt), n => Settings.SetTilt(Settings.Tilts[n].Value), Array.FindIndex(Settings.Tilts, t => t.Value == Battle.NormalTilt));
        Choice("Turn", T("Rotation"), Pad.InUse ? $"{Keys.Name(Act.TurnLeft)} {T("Turn the view")}." : MouseWays.Wheel == WheelUse.Turn ? T($"In a match hold the wheel, or press {Keys.Name(Act.TurnLeft)} and {Keys.Name(Act.TurnRight)}.") : T($"In a match press {Keys.Name(Act.TurnLeft)} and {Keys.Name(Act.TurnRight)}."), // no text
            [.. Settings.Turns.Select(t => t.Name)], () => Array.FindIndex(Settings.Turns, t => t.Value == Settings.Turn), n => Settings.SetTurn(Settings.Turns[n].Value), Array.FindIndex(Settings.Turns, t => t.Value == 0));
    }

    /// <summary>A setting with a few values.</summary>
    /// <param name="usual">Which one it is when nobody touched it.</param>
    private void Choice(string id, string name, string note, string[] values, Func<int> now, Action<int> choose, int usual, string? shows = null) =>
        Menu.Pick(Row(name, note, shows ?? id, () => now() != usual), id, ValueWide, values, now, choose);

    // ---- Controls and keys ----

    private static string KeyHelp => T("Click a key, then press the new one. Right-click: remove.");

    /// <summary>Opens the page on which the keys of an action stand.</summary>
    public void OpenKeys(Act act)
    {
        _part = FirstKeys + Array.FindLastIndex(Keys.Parts, p => p.First <= act);
        Open(Tab.Controls);
    }

    /// <summary>Opens the page of what cannot be changed.</summary>
    public void OpenFixed()
    {
        _part = FixedPart;
        Open(Tab.Controls);
    }

    private void AddControls()
    {
        // The groups stand below each other at the side: a second row of tabs below the first would be hard to read.
        HBoxContainer both = Menu.Row(_page, 24);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer list = Menu.Column(both, 4);
        float listWide = Menu.Tight ? 188 : 208; // "Постоянные клавиши" and "Todas las acciones" stand there with letters of the usual size. With large letters the picture of the controller needs the room
        list.CustomMinimumSize = new Vector2(listWide, 0);
        var group = new ButtonGroup();
        string[] names = [T("General"), T("Mouse"), .. Keys.Parts.Select(p => p.Name), T("Fixed keys"), T("Layout"), T("Buttons"), T("All actions")];
        Pad.KeepMouse = true; // "Mouse" is the name of a page here, also while the controller is in use
        for (int n = 0; n < names.Length; n++)
        {
            int part = n;
            // What follows are pages of keys, and the last one those that nobody can change.
            if (n == FirstKeys) Menu.Tag(list, T("Keys"), Kit.Quiet);
            if (n == PadPart) Menu.Tag(list, T("Controller"), Kit.Quiet);
            Button key = Menu.Key(list, names[n], () => { _part = part; Callable.From(() => Open(Tab.Controls)).CallDeferred(); }, listWide, Kit.Low, size: Kit.Text, option: true);
            (key.ButtonGroup, key.Alignment) = (group, HorizontalAlignment.Left);
            key.SetPressedNoSignal(n == _part);
        }
        Pad.KeepMouse = false;
        VBoxContainer right = Menu.Column(both, 16, true);
        if (_part >= FirstKeys && _part < FixedPart) AddSets(right);
        else if (_part == PadPart + 2) AddPadParts(right);
        if (_part == PadPart + 1) { AddPadKeys(right); return; }
        VBoxContainer[] columns = Columns(right);
        // Below the lines what the one under the mouse does: a keyboard is wide and low. Where the lines leave no room for one that can be read there is none.
        if (HasPicture) right.AddChild(_demo = new Demo { SizeFlagsVertical = SizeFlags.ExpandFill });
        Pad.KeepMouse = _part is 0 or MousePart || _part == FixedPart; // these pages are about the mouse itself
        try { if (_part == 0) AddView(columns); else if (_part == MousePart) AddMouse(columns); else if (_part < FixedPart) AddKeys(_part - FirstKeys, columns); else if (_part == FixedPart) AddFixed(columns); else if (_part == PadPart) AddPad(columns); else AddPadDeeds(columns); }
        finally { Pad.KeepMouse = false; }
    }

    /// <summary>Whether the open page of the controls has a picture below its lines. Without one the panel ends below the last of them.</summary>
    private static bool HasPicture => _part != PadPart + 1 && (_part < FirstKeys || _part >= FixedPart || LinesOf(_part - FirstKeys) <= 6);

    /// <summary>How many lines a group of keys has in each of the two columns.</summary>
    private static int LinesOf(int part) => ((part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length) - (int)Keys.Parts[part].First + 1) / 2;

    /// <summary>What the mouse and the numbers do. It cannot be changed, and says so.</summary>
    private void AddFixed(VBoxContainer[] columns)
    {
        Head(T("Mouse"));
        foreach ((string keys, string text) in (ReadOnlySpan<(string, string)>)[(T("Shift + click"), T("Add a unit, or drop it")), (T("Shift + order"), T("Queue the order")), (T("Ctrl + click"), T("Fire at that place")), (T("Both buttons"), T("Drag a line: a formation"))]) Line(keys, text);
        _rows = columns[1];
        Head(T("Groups"));
        foreach ((string keys, string text) in (ReadOnlySpan<(string, string)>)[(T("Ctrl + 1 to 0"), T("Make a group of what is selected")), (T("1 to 0"), T("Select the group")), (T("Twice"), T("Go to the group"))]) Line(keys, text);
        ShowPicture("fixed"); // no text

        void Line(string keys, string text)
        {
            HBoxContainer row = Row(text, "", "fixed");
            Menu.Cap(row, keys);
        }
    }

    private void AddHabits(params ReadOnlySpan<Habit> habits)
    {
        foreach (Habit habit in habits)
            AddSwitch(Row(Settings.Habits[(int)habit].Name, Settings.Habits[(int)habit].Note, habit.ToString(), () => Settings.Has(habit) != Settings.Habits[(int)habit].First), Settings.Has(habit), on => Settings.Set(habit, on)).Name = $"{habit}Switch";
    }

    private void AddView(VBoxContainer[] columns)
    {
        Head(T("View"));
        AddHabits(Habit.EdgeScroll, Habit.ZoomToMouse, Habit.LowView);
        _rows = columns[1];
        Head(T("Speed", "settings"));
        for (int i = 0; i < Settings.Paces.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Paces[i].Name, T("From half as fast to twice as fast."), "pace" + i, () => Settings.Pace(which) != 1);
            Slider(row, 0.5, 2, 0.25, Settings.Pace(which), value => { Settings.SetPace(which, (float)value); return $"{Settings.Pace(which) * 100:F0}%"; }, $"{Settings.Pace(which) * 100:F0}%", 1);
        }
        ShowPicture(nameof(Habit.EdgeScroll));
    }

    private void AddKeys(int part, VBoxContainer[] columns)
    {
        Act first = Keys.Parts[part].First;
        int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
        int half = (int)first + (end - (int)first + 1) / 2;
        for (int n = (int)first; n < end; n++)
        {
            if (n == half) _rows = columns[1];
            if (n == (int)first || n == half) AddKeyHead();
            var act = (Act)n;
            HBoxContainer row = Row(Keys.Of(act).Name, Keys.Of(act).Note == "" ? KeyHelp : Shown(Keys.Of(act).Note) + ".", "key" + act, () => !Keys.IsStandard(act));
            for (int which = 0; which < 2; which++)
            {
                (Act, int) place = (act, which);
                Button key = _keys[place] = Menu.Key(row, "", () => Ask(place), KeyWide, Kit.Low, size: Kit.Small, option: true);
                key.Name = $"{act}{which}";
                // An empty place shows itself only under the mouse: a whole column of them would hide the keys that are set.
                key.MouseEntered += () => key.SelfModulate = Colors.White;
                key.MouseExited += () => { if (Keys.Get(place.Item1, place.Item2).Code == Godot.Key.None && key.GetThemeColor("font_color") != Kit.Warning) key.SelfModulate = Empty; }; // no text
                key.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { _asks = null; Keys.Set(act, place.Item2, default); ShowKeys(); Explain(Keys.Of(act).Name, Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? T("It has no key now.") : T("It has one key less."), "key" + act); } };
            }
        }
        ShowKeys();
        ShowPicture("keys" + part); // no text
    }

    /// <summary>What the two keys of a line are.</summary>
    private void AddKeyHead()
    {
        HBoxContainer head = Menu.Row(_rows, 8);
        Menu.Gap(head);
        foreach (string column in (ReadOnlySpan<string>)[T("Key"), T("Second key")])
        {
            Label label = Menu.Tag(head, column, Kit.Quiet);
            (label.CustomMinimumSize, label.HorizontalAlignment) = (new Vector2(KeyWide, 0), HorizontalAlignment.Center);
        }
        head.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
    }

    private HBoxContainer Row(string name, string note, string picture, Func<bool>? changed = null)
    {
        HBoxContainer row = Line(name, out PanelContainer back, changed);
        back.MouseEntered += () => { if (_asks == null && (note != "" || _title == null)) Explain(name, note, picture); }; // a name that says it all takes the words of the last one away
        return row;
    }

    private static readonly Color Empty = new(1, 1, 1, 0.22f);

    /// <summary>One line of a page: the name, and at its end the control. A thin line parts it from the next one.</summary>
    /// <param name="changed">Whether it is not as usual: then a dot stands before the name.</param>
    private HBoxContainer Line(string name, out PanelContainer back, Func<bool>? changed = null)
    {
        back = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        back.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = new Color(0.55f, 0.75f, 0.84f, 0.16f), BorderWidthBottom = 2, ContentMarginBottom = 2 });
        _rows.AddChild(back);
        HBoxContainer row = Menu.Row(back, 8);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, RowHigh);
        Label words = Menu.Fitted(Menu.Words(row, name, Kit.Text), Kit.Text);
        if (changed == null) return row;
        // The dot hangs before the edge at which the names and their heading begin.
        var dot = new ChangedDot(changed);
        words.AddChild(dot);
        dot.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        (dot.OffsetLeft, dot.OffsetRight, dot.OffsetTop, dot.OffsetBottom) = (-17, -5, -6, 6);
        return row;
    }

    private void Ask((Act Act, int Which) place)
    {
        _asks = place;
        ShowKeys();
        _keys[place].Text = T("Press a key");
        _keys[place].AddThemeFontSizeOverride("font_size", Menu.Letters(_keys[place].Text, Kit.Small, KeyWide - 18, Look.Strong));
        _keys[place].SetPressedNoSignal(true);
        Explain(Keys.Of(place.Act).Name, T("Press the new key. Esc leaves it as it is."), "key" + place.Act);
    }

    private void ShowKeys()
    {
        foreach (((Act act, int which), Button key) in _keys)
        {
            Combo combo = Keys.Get(act, which);
            bool none = combo.Code == Godot.Key.None;
            string says = none ? "+" : combo.ToString() switch { "," => T("Comma"), "." => T("Full stop"), ";" => T("Semicolon"), string other => other };
            (key.Text, int size) = Look.Fit(KeyWide - 18, Kit.Small, says, none ? says : combo.Short);
            key.AddThemeFontSizeOverride("font_size", size);
            key.SetPressedNoSignal(false);
            key.SelfModulate = none && !key.IsHovered() ? Empty : Colors.White;
            // An action without any key stands out.
            Color colour = !none ? Kit.Rest : Keys.Get(act, 0) == default && Keys.Get(act, 1) == default && Keys.Usual(act, 0) != default ? Kit.Warning : Kit.Quiet;
            if (none && colour == Kit.Warning) key.SelfModulate = Colors.White;
            foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color"]) key.AddThemeColorOverride(state, colour);
        }
    }

    // The new key must come here before the buttons and the menu get it.
    public override void _Input(InputEvent input)
    {
        if (_question != null && input is InputEventKey { Pressed: true, PhysicalKeycode: Godot.Key.Escape }) { GetViewport().SetInputAsHandled(); Again(); return; }
        if (PadHand.Asks && input is InputEventKey { Pressed: true, PhysicalKeycode: Godot.Key.Escape }) { PadHand.Ask(null); ShowPadKeys(); GetViewport().SetInputAsHandled(); return; }
        if (_asks is not { } place || input is not InputEventKey { Echo: false } key) return;
        GetViewport().SetInputAsHandled();
        if (!key.Pressed) return;
        Combo combo = Combo.Of(key);
        string name = Keys.Of(place.Act).Name;
        if (combo.Code == Godot.Key.Escape) { _asks = null; ShowKeys(); ShowPicture("key" + place.Act); return; } // no text
        if (!Keys.CanUse(combo.Code)) { if (combo.Code is >= Godot.Key.Key0 and <= Godot.Key.Key9) Explain(name, T("The numbers are for groups. Press another key, or Esc."), "key" + place.Act); return; }
        _asks = null;
        Act? robbed = Keys.Set(place.Act, place.Which, combo);
        ShowKeys();
        ShowOwnKeys();
        Explain(name, robbed is { } other ? Keys.Get(other, 0) == default && Keys.Get(other, 1) == default
            ? T($"The key is {combo} now. Before it was \"{Keys.Of(other).Name}\", which has no key now.")
            : T($"The key is {combo} now. Before it was \"{Keys.Of(other).Name}\", which still has its other key.") : T($"The key is {combo} now."), "key" + place.Act);
    }

    private static string Share(int which) => Settings.Volume(which) < 0.01f ? T("Off", "sound") : $"{Settings.Volume(which) * 100:F0}%";

    public override void _ExitTree()
    {
        Video.Changed -= Refresh;
        Hdr.Changed -= Refresh;
        Graphics.Holds = false;
        Pad.MousePage = false;
        PadHand.Ask(null);
    }

    public override void _Process(double delta)
    {
        WatchPad();
        if (_rate == null) return;
        _time += delta;
        _frames++;
        if (_time < (_rate.Text == "" ? 0.15 : 0.5)) return; // the first number comes at once
        double rate = _frames / _time;
        _time = _frames = 0;
        // Below 30 a battle is hard to play, from 50 on it feels smooth.
        bool slow = rate < 30, fair = rate < 50;
        int frames = (int)Math.Round(rate, MidpointRounding.AwayFromZero);
        _rate.Text = P(frames, $"{rate:F0} FRAMES A SECOND", $"{rate:F0} FRAMES A SECOND");
        _rate.AddThemeColorOverride("font_color", slow ? Kit.Enemy : fair ? Kit.Changed : Kit.Ally);
        int lower = Math.Max(Video.Preset < 0 ? Video.Nearest : Video.Preset, 0) - 1;
        _help!.Visible = fair && (lower >= 0 || Video.Get(Setting.Resolution) > 0);
        _help.Text = lower >= 0 ? T($"Use {Video.NameOf(Video.Presets[lower])}").Caps() : T("FEWER LINES");
    }

    /// <summary>The button under the picture: one quality lower, or fewer lines when there is no lower one.</summary>
    private void Lower()
    {
        int lower = Math.Max(Video.Preset < 0 ? Video.Nearest : Video.Preset, 0) - 1;
        if (lower >= 0) { Video.SetPreset(lower); ShowPreset(); }
        else { Video.Set(Setting.Resolution, Video.Get(Setting.Resolution) - 1); Explain(Setting.Resolution); }
        Refresh();
    }

    private void AddSetting(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        HBoxContainer row = Line(info.Name, out PanelContainer back, () => Video.IsChanged(setting));
        if (info.Values is ["Off", "On"]) // no text. One switch instead of two arrows
        {
            CheckButton turn = _switches[setting] = AddSwitch(row, Video.Has(setting), on => { Video.Set(setting, on ? 1 : 0); Explain(setting); });
            turn.Name = $"{setting}More";
            if (setting == Setting.Hdr) row.MoveChild(_noHdr = Menu.Words(row, T("Not on this screen"), Kit.Small, Kit.Quiet), turn.GetIndex());
        }
        else if (info.Values[0].EndsWith('%'))
        {
            HSlider slider = null!;
            bool held = false;
            slider = _sliders[setting] = Slider(row, 0, info.Values.Length - 1, 1, Video.Get(setting), value =>
            {
                // The panels must not change their size under the mouse, so this waits until the slider is let go.
                if (!held || setting != Setting.InterfaceSize) Video.Set(setting, (int)value);
                _demo?.QueueRedraw();
                return info.Values[(int)value];
            }, "", info.Usual);
            slider.Name = $"{setting}Slider";
            slider.DragStarted += () => held = true;
            slider.DragEnded += _ => { held = false; if (Video.Get(setting) != (int)slider.Value) Video.Set(setting, (int)slider.Value); };
        }
        else
        {
            _values[setting] = Menu.Pick(row, setting.ToString(), Current == Tab.Graphics ? 246 : ValueWide, [.. info.Values.Take(setting == Setting.Monitor ? DisplayServer.GetScreenCount() : info.Values.Length).Select(Video.NameOf)], // the number of screens differs from computer to computer
                () => Video.Get(setting), n => { Video.Set(setting, n); Explain(setting); });
        }
        back.MouseEntered += () => Explain(setting);
    }

    // ---- What a setting does ----

    /// <summary>The picture alone, as long as the mouse is over no line.</summary>
    private void ShowPicture(string picture, Setting? setting = null)
    {
        if (_title != null) _title.Visible = false;
        if (_note != null) _note.Text = "";
        _facts?.Show(-1, null, -1);
        _demo?.Show(picture, setting);
    }

    private void Explain(string title, string note, string picture)
    {
        ShowPicture(picture);
        Pad.KeepMouse = picture is nameof(Habit.EdgeScroll) or nameof(Habit.ZoomToMouse);
        try { Write(title, note); } finally { Pad.KeepMouse = false; }
    }

    private void Write(string title, string note)
    {
        if (_note == null) return;
        _note.Text = Shown(note);
        if (_title == null) _note.AddThemeFontSizeOverride("font_size", Menu.Letters(note, Kit.Text, _note.Size.X, Look.Letters, true));
        if (_title != null) (_title.Text, _title.Visible) = (Shown(title).Caps(), true);
    }

    private void Explain(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        Write(info.Name, info.Note);
        _facts?.Show(info.Cost, info, Video.Get(setting));
        _demo?.Show(setting.ToString(), setting);
    }

    /// <summary>What a setting can cost, and which value each quality has.</summary>
    private sealed partial class Facts : Control
    {
        private int _cost = -1, _now;
        private SettingInfo? _info;

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public void Show(int cost, SettingInfo? info, int now) { (_cost, _info, _now) = (cost, info, now); Visible = cost >= 0; QueueRedraw(); }

        public override void _Draw()
        {
            Look.Turn(this);
            if (_info is not { Levels: { } levels } info) return;
            Look.Plain(this, new Vector2(0, 22), T("SPEED"), Kit.Small, Kit.Rest, font: Look.Title);
            Color colour = _cost switch { 0 => Kit.Ally, 1 => Kit.Ally, 2 => Kit.Changed, _ => Kit.Enemy };
            float bars = Look.Wide(T("SPEED"), Kit.Small, Look.Title) + 19;
            for (int n = 0; n < 3 && _cost >= 0; n++) DrawRect(new Rect2(bars + n * 30, 9, 26, 13), n < Math.Max(_cost, 0) ? colour : new Color(1, 1, 1, 0.13f));
            // A small table: nothing here can be clicked, so nothing has a frame.
            float wide = Size.X / 4;
            DrawRect(new Rect2(0, 66, Size.X, 1), new Color(0.55f, 0.75f, 0.84f, 0.3f));
            for (int n = 0; n < 4; n++)
            {
                bool on = levels[n] == _now;
                Look.Plain(this, new Vector2(n * wide, 58), Video.NameOf(Video.Presets[n]).Caps(), Kit.Small, on ? Kit.Chosen : Kit.Quiet, font: Look.Title);
                Look.Plain(this, new Vector2(n * wide, 91), Video.NameOf(info.Values[levels[n]]), Kit.Text, on ? Kit.Chosen : Kit.Rest, font: Look.Strong);
            }
        }
    }

    private void Refresh()
    {
        foreach (Button value in _values.Values) value.QueueRedraw();
        if (_noHdr != null && IsInstanceValid(_noHdr)) _noHdr.Visible = !Hdr.Fits;
        foreach ((Setting setting, CheckButton turn) in _switches) turn.SetPressedNoSignal(Video.Has(setting));
        foreach ((Setting setting, HSlider slider) in _sliders)
        {
            slider.SetValueNoSignal(Video.Get(setting));
            ((Label)slider.GetMeta("share")).Text = Video.Of(setting).Values[Video.Get(setting)];
        }
        _demo?.QueueRedraw();
        // The size of a window means nothing on a full screen.
        if (_values.TryGetValue(Setting.WindowSize, out Button? size)) size.Disabled = Video.Get(Setting.Mode) != 2;
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) _presets[level].SetPressedNoSignal(level == preset);
        if (_own != null) _own.Text = preset < 0 ? T("Own mix") : "";
    }
}
