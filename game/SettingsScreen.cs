using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// All settings in one panel at the left, and beside it what the one under the mouse does and costs: graphics, video, sound
/// and controls. Every page fits without scrolling, also with large text. Every change works at once: during a match the battle stays visible, and the frame rate tells what a setting costs.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound, Controls }

    private const int Wide = 730, NameWide = 340;
    /// <summary>Short pages have more room for each line.</summary>
    private static bool Long => Current == Tab.Graphics || Current == Tab.Controls && _part > 0;
    private static int RowHigh => (Menu.Tight, Long) switch { (true, true) => 32, (true, false) => 42, (false, true) => 38, _ => 50 };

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
    private readonly Dictionary<Setting, HSlider> _sliders = [];
    private readonly VBoxContainer _page = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Dictionary<(Act Act, int Which), Button> _keys = [];
    private (Act Act, int Which)? _asks; // the button that waits for a key
    private Label _rate = null!, _title = null!, _note = null!;
    private Label? _own;
    private Button[] _sizeKeys = [];
    private HBoxContainer _foot = null!;
    private Preview? _preview;
    private Facts _facts = null!;
    private static int _part; // of the controls: 0 for the view and the hints, then the groups of keys
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        (Control root, VBoxContainer body) = Menu.Screen("flood", "Settings", "Changes work at once and are remembered", overBattle, overBattle ? Menu.OverBattle : 0.34f);
        AddChild(root);
        HBoxContainer tabs = Menu.Row(body, 8);
        foreach (Tab tab in Enum.GetValues<Tab>()) _tabs.Add(Menu.Key(tabs, tab.ToString(), () => Open(tab), 180, 42, size: 20, option: true));
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, 10, Wide, sides: 24, above: Menu.Tight ? 14 : 20);
        _page.AddThemeConstantOverride("separation", Menu.Tight ? 3 : 6);
        panel.AddChild(_page);
        // During a match the battle itself shows what a setting does, so there the panel is small and has no picture.
        VBoxContainer about = Menu.Panel(both, Menu.Tight ? 8 : 12, 440, !overBattle, 26, Menu.Tight ? 16 : 24);
        if (overBattle) about.GetParent<Control>().SizeFlagsVertical = SizeFlags.ShrinkBegin;
        else about.AddChild(_preview = new Preview { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 170) });
        _title = Menu.Heading(about, "", 30, Menu.Gold);
        _title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note = Menu.Words(about, "", 20, wrap: 380);
        _note.AddThemeConstantOverride("line_spacing", 5);
        _note.CustomMinimumSize = new Vector2(380, overBattle ? 0 : 92);
        about.AddChild(_facts = new Facts { CustomMinimumSize = new Vector2(0, 118) });
        _rate = Menu.Words(about, "", 18, new Color("c9dae2"));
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
        _values.Clear();
        _switches.Clear();
        _keys.Clear();
        _asks = null;
        _presets.Clear();
        _own = null;
        _sliders.Clear();
        _sizeKeys = [];
        for (int n = 0; n < _tabs.Count; n++) _tabs[n].SetPressedNoSignal(n == (int)tab);
        _rate.Visible = tab == Tab.Graphics;
        AddFoot(tab);
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); ExplainPreset(); break;
            case Tab.Video: AddVideo(); Explain(Setting.Mode); break;
            case Tab.Sound: AddSound(); Explain("Sound", "You hear each part while you move its slider.", "sound"); break;
            case Tab.Controls: AddControls(); break;
        }
        Refresh();
    }

    private void AddFoot(Tab tab)
    {
        foreach (Node old in _foot.GetChildren()) { _foot.RemoveChild(old); old.QueueFree(); }
        Menu.Key(_foot, "Back", GoBack, 170, 56, size: 22, icon: "back");
        Menu.Key(_foot, $"Reset {tab}", Reset, 0, 56, size: 22, icon: "again");
        if (tab != Tab.Graphics || overBattle) return; // measuring would end the match
        Menu.Gap(_foot);
        Menu.Key(_foot, "Speed test", () => Measure?.Invoke(false), 0, 56, size: 22, icon: "clock");
        Menu.Key(_foot, "Find the best for me", () => Measure?.Invoke(true), 0, 56, size: 22, icon: "check");
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); }
        else if (Current == Tab.Controls) { Settings.ResetControls(); Open(Tab.Controls); }
        else { Video.Reset(Current == Tab.Graphics); if (Current == Tab.Graphics) ExplainPreset(); }
    }

    private void Head(string name)
    {
        Label head = Menu.Heading(_page, name, 21, Menu.Gold);
        (head.CustomMinimumSize, head.VerticalAlignment) = (new Vector2(0, (Menu.Tight ? 25 : 34) + (Long ? 0 : 10)), VerticalAlignment.Bottom);
    }

    private void AddGraphics()
    {
        HBoxContainer row = Menu.Row(_page, 6);
        Menu.Tag(row, "Quality", Menu.Ink, 21).CustomMinimumSize = new Vector2(84, 0);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            _presets.Add(Menu.Key(row, Video.Presets[level], () => { Video.SetPreset(which); Refresh(); ExplainPreset(); }, 112, 40, size: 19, option: true));
        }
        _own = Menu.Words(row, "", 18, Menu.Sea, Look.Strong);
        Head("Sharpness");
        AddList(Setting.Resolution, Setting.Smoothing);
        Head("Light and water");
        AddList(Setting.Shadows, Setting.Glow);
        Head("Detail");
        AddList(Setting.Filtering, Setting.KeepSmooth);
    }

    private void AddVideo()
    {
        Head("Screen");
        AddList(Setting.Mode, Setting.FrameLimit);
        Head("What you see");
        AddList(Setting.InterfaceSize, Setting.ShowRate);
    }

    private void AddList(Setting first, Setting last)
    {
        for (Setting setting = first; setting <= last; setting++)
            if (setting != Setting.Monitor || DisplayServer.GetScreenCount() > 1) AddSetting(setting);
    }

    private static readonly string[] VolumeNotes =
        ["Everything together.", "In the menus and in the battle. It follows the fight: calm while you build, louder when both sides shoot.", "Guns, explosions and machines.", "The crews of your units and the announcer.", "The sea, the wind and running engines."];
    private static readonly string[] SwitchNotes =
        ["The crew says a few words when you select a unit or give it an order.", "A voice tells you what happens, also when you look somewhere else.", "No sound from the game while you use another program."];

    private void AddSound()
    {
        Head("How loud");
        for (int i = 0; i < Settings.Volumes.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Volumes[i].Name, VolumeNotes[i], "sound" + i);
            Slider(row, 0, 1, 0.05, Settings.Volume(i), value => { Settings.SetVolume(which, (float)value); Sample?.Invoke(Settings.Volumes[which].Bus); return Share(which); }, Share(which));
        }
        Head("Who speaks, and when");
        for (int i = 0; i < Settings.Switches.Length; i++)
        {
            int which = i;
            Menu.Switch(Row(Settings.Switches[i].Name, SwitchNotes[i], i == 2 ? "sound" : "sound3"), Settings.IsOn(i), on => Settings.Switch(which, on));
        }
    }

    /// <param name="moved">Takes the new value and says how it is written.</param>
    private static HSlider Slider(HBoxContainer row, double from, double to, double step, double now, Func<double, string> moved, string written = "")
    {
        var slider = new HSlider { MinValue = from, MaxValue = to, Step = step, Value = now, CustomMinimumSize = new Vector2(214, RowHigh), FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Pass };
        slider.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(slider);
        Label share = Menu.Words(row, "", 20, Menu.Ink, Look.Strong);
        share.CustomMinimumSize = new Vector2(62, 0);
        share.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += value => share.Text = moved(value);
        slider.SetMeta("share", share);
        if (written != "") share.Text = written;
        return slider;
    }

    private static string AboutPreset(int preset) => preset switch
    {
        0 => "For laptops and old computers. Fewer lines, simple water, coarse shadows and fewer plants.",
        1 => "For a good laptop. Rolling water and smooth edges, a little less sharp than High.",
        2 => "For a recent graphics card. Full water, fine shadows and smooth edges. Only ambient occlusion is off.",
        3 => "For the strongest graphics cards. Adds ambient occlusion, the finest shadows and up to 2160 lines.",
        _ => "You changed some settings yourself. Choose a quality to start again from there.",
    };

    private void ExplainPreset()
    {
        Explain(Video.Preset < 0 ? "Your own mix" : $"Quality: {Video.Presets[Video.Preset]}", AboutPreset(Video.Preset), "all");
        _facts.Show(-1, Video.Of(Setting.Resolution), Video.Get(Setting.Resolution), true);
    }

    // ---- Controls and keys ----

    private const string KeyHelp = "Click a key and press the new one, alone or with Ctrl, Alt or Shift. A right-click takes a key away. Numbers are for groups, Esc is for the menu.";

    /// <summary>Opens the page on which the keys of an action stand.</summary>
    public void OpenKeys(Act act)
    {
        _part = Array.FindLastIndex(Keys.Parts, p => p.First <= act) + 1;
        Open(Tab.Controls);
    }

    private void AddControls()
    {
        Menu.Choice(_page, ["General", .. Keys.Parts.Select(p => p.Name)], _part, n => { _part = n; Callable.From(() => Open(Tab.Controls)).CallDeferred(); }, high: 38, size: 18);
        if (_part == 0) AddHabits(); else AddKeys(_part - 1);
    }

    private void AddHabits()
    {
        Head("View and help");
        for (int i = 0; i < Settings.Habits.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Habits[i].Name, Settings.Habits[i].Note, "keys");
            Menu.Switch(row, Settings.Has((Habit)which), on => Settings.Set((Habit)which, on)).Name = $"{(Habit)which}Switch";
        }
        Head("Speed");
        for (int i = 0; i < Settings.Paces.Length; i++)
        {
            int which = i;
            HBoxContainer row = Row(Settings.Paces[i].Name, "From half to double.", "keys");
            Slider(row, 0.5, 2, 0.25, Settings.Pace(which), value => { Settings.SetPace(which, (float)value); return $"{Settings.Pace(which) * 100:F0}%"; }, $"{Settings.Pace(which) * 100:F0}%");
        }
        Explain("Controls", "What the view does by itself, and which hints you get. The other pages have the keys.", "keys");
    }

    private void AddKeys(int part)
    {
        (string name, Act first) = Keys.Parts[part];
        int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
        AddKeyHead(name);
        for (int n = (int)first; n < end; n++)
        {
            var act = (Act)n;
            HBoxContainer row = Row(Keys.Of(act).Name, Keys.Of(act).Note == "" ? KeyHelp : Keys.Of(act).Note + ".", "keys");
            for (int which = 0; which < 2; which++)
            {
                (Act, int) place = (act, which);
                Button key = _keys[place] = Menu.Key(row, "", () => Ask(place), 146, RowHigh - 2, size: 18, option: true);
                key.Name = $"{act}{which}";
                key.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { _asks = null; Keys.Set(act, place.Item2, default); ShowKeys(); Explain(Keys.Of(act).Name, Keys.Get(act, 0) == default && Keys.Get(act, 1) == default ? "It has no key now." : "It has one key less.", "keys"); } };
            }
        }
        ShowKeys();
        Explain("Keys", KeyHelp, "keys");
    }

    /// <summary>The name of a group, and what the two columns of keys are.</summary>
    private void AddKeyHead(string name)
    {
        HBoxContainer head = Menu.Row(_page, 8);
        head.CustomMinimumSize = new Vector2(0, Menu.Tight ? 26 : 38);
        Menu.Heading(head, name, 22, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (string column in (ReadOnlySpan<string>)["Key", "Second key"])
        {
            Label label = Menu.Tag(head, column);
            label.CustomMinimumSize = new Vector2(146, 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        head.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
    }

    private HBoxContainer Row(string name, string note, string picture)
    {
        PanelContainer back = Menu.Field(_page, 14, Menu.Tight ? 0 : 2);
        HBoxContainer row = Menu.Row(back, 8);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, RowHigh);
        Label label = Menu.Words(row, name, 20);
        (label.CustomMinimumSize, label.ClipText) = (new Vector2(NameWide, 0), true);
        back.MouseEntered += () => { if (_asks == null) Explain(name, note, picture); };
        return row;
    }

    private void Ask((Act Act, int Which) place)
    {
        _asks = place;
        ShowKeys();
        _keys[place].Text = "Press a key";
        _keys[place].SetPressedNoSignal(true);
        Explain(Keys.Of(place.Act).Name, "Press the new key. Esc leaves it as it is.", "keys");
    }

    private void ShowKeys()
    {
        foreach (((Act act, int which), Button key) in _keys)
        {
            Combo combo = Keys.Get(act, which);
            bool none = combo.Code == Godot.Key.None;
            key.Text = none ? "Add" : combo.ToString() switch { "," => "Comma", "." => "Full stop", ";" => "Semicolon", string other => other };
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
        if (combo.Code == Godot.Key.Escape) { _asks = null; ShowKeys(); Explain("Keys", KeyHelp, "keys"); return; }
        if (!Keys.CanUse(combo.Code)) { if (combo.Code is >= Godot.Key.Key0 and <= Godot.Key.Key9) Explain(name, "The numbers are for groups. Press another key, or Esc.", "keys"); return; }
        _asks = null;
        Act? robbed = Keys.Set(place.Act, place.Which, combo);
        ShowKeys();
        Explain(name, robbed is { } other ? $"The key is {combo} now. Before it was \"{Keys.Of(other).Name}\"{(Keys.Get(other, 0) == default && Keys.Get(other, 1) == default ? ", which has no key now." : ", which still has its other key.")}" : $"The key is {combo} now.", "keys");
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

    private void AddSetting(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        PanelContainer back = Menu.Field(_page, 14, Menu.Tight ? 0 : 2);
        HBoxContainer row = Menu.Row(back, 8);
        row.MouseFilter = MouseFilterEnum.Pass;
        row.CustomMinimumSize = new Vector2(0, RowHigh);
        Menu.Words(row, info.Name, 20).CustomMinimumSize = new Vector2(NameWide, 0);
        if (info.Values is ["Off", "On"]) // one switch instead of two arrows
        {
            CheckButton turn = _switches[setting] = Menu.Switch(row, Video.Has(setting), on => { Video.Set(setting, on ? 1 : 0); Explain(setting); });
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
                _preview?.QueueRedraw();
                return info.Values[(int)value];
            });
            slider.Name = $"{setting}Slider";
            slider.DragStarted += () => held = true;
            slider.DragEnded += _ => { held = false; if (Video.Get(setting) != (int)slider.Value) Video.Set(setting, (int)slider.Value); };
        }
        else
        {
            Button less = Menu.Key(row, "", () => Step(setting, -1), 44, Math.Min(RowHigh, 42) - 2, icon: "left");
            less.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            less.Name = $"{setting}Less";
            Label value = _values[setting] = Menu.Words(row, "", 20, font: Look.Strong);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            value.CustomMinimumSize = new Vector2(176, 0);
            Button more = Menu.Key(row, "", () => Step(setting, 1), 44, Math.Min(RowHigh, 42) - 2, icon: "right");
            more.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            more.Name = $"{setting}More";
            if (setting == Setting.WindowSize) _sizeKeys = [less, more];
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
        (_title.Text, _note.Text) = (title.ToUpper(), note);
        _facts.Show(-1, null, -1);
        _preview?.Show(picture, null);
    }

    private void Explain(Setting setting)
    {
        SettingInfo info = Video.Of(setting);
        (_title.Text, _note.Text) = (info.Name.ToUpper(), info.Note);
        _facts.Show(info.Cost, info, Video.Get(setting));
        _preview?.Show(setting.ToString(), setting);
    }

    /// <summary>What a setting can cost, and which value each quality has.</summary>
    private sealed partial class Facts : Control
    {
        private static readonly string[] Costs = ["costs almost nothing", "costs a little", "costs some speed", "costs much speed"];
        private int _cost = -1, _now;
        private SettingInfo? _info;

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public void Show(int cost, SettingInfo? info, int now, bool all = false) { (_cost, _info, _now) = (cost, info, now); Visible = cost >= 0 || all; QueueRedraw(); }

        public override void _Draw()
        {
            if (_info is not { Levels: { } levels } info) return;
            if (_cost < 0) Look.Plain(this, new Vector2(0, 24), "3D RESOLUTION OF EACH QUALITY", 19, Menu.Ink, font: Look.Title);
            else Look.Plain(this, new Vector2(0, 22), "SPEED", 19, Menu.Ink, font: Look.Title);
            Color colour = _cost switch { 0 => Look.Good, 1 => Look.Good, 2 => Menu.Gold, _ => Look.Bad };
            for (int n = 0; n < 3 && _cost >= 0; n++) DrawRect(new Rect2(62 + n * 30, 9, 26, 13), n < Math.Max(_cost, 0) ? colour : new Color(1, 1, 1, 0.13f));
            if (_cost >= 0) Look.Plain(this, new Vector2(164, 22), $"At its highest it {Costs[_cost]}.", 18, new Color("d3e2ea"));
            float wide = (Size.X - 18) / 4;
            for (int n = 0; n < 4; n++)
            {
                var box = new Rect2(n * (wide + 6), 44, wide, 66);
                bool on = levels[n] == _now;
                Look.Part(this, box, on ? new Color("1f5f86") : new Color(0.55f, 0.78f, 0.90f, 0.07f), on ? Menu.Sea : new Color(0.55f, 0.75f, 0.84f, 0.24f), on ? 2 : 1);
                Look.Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 25), Video.Presets[n].ToUpper(), 18, new Color("c3d5de"), HorizontalAlignment.Center, Look.Title);
                Look.Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 52), info.Values[levels[n]], 19, Menu.Ink, HorizontalAlignment.Center, Look.Strong);
            }
        }
    }

    /// <summary>A part of a picture of the game in which the setting can be seen. For lines, upscaling and brightness it shows the value itself.</summary>
    private sealed partial class Preview : Control
    {
        private readonly TextureRect _picture = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
        private readonly ShaderMaterial _look = new() { Shader = _shader ??= new Shader { Code = Code } };
        private static Shader? _shader;
        private Setting? _setting;
        private Vector3 _at; // the middle of the part in points of the picture, and how high the part is

        private const string Code = """
            shader_type canvas_item;
            uniform vec4 part;
            uniform float lines = 0.0;
            uniform float soft = 0.0;
            uniform float light = 1.0;
            void fragment() {
                vec2 at = part.xy + UV * part.zw;
                vec3 c;
                if (lines > 0.0) {
                    // As if the battle had only so many lines of points.
                    vec2 grid = vec2(lines * 16.0 / 9.0, lines), cell = at * grid - 0.5, low = floor(cell), way = cell - low;
                    way = mix(smoothstep(0.32, 0.68, way), way, soft);
                    vec3 a = texture(TEXTURE, (low + vec2(0.5)) / grid).rgb, b = texture(TEXTURE, (low + vec2(1.5, 0.5)) / grid).rgb;
                    vec3 d = texture(TEXTURE, (low + vec2(0.5, 1.5)) / grid).rgb, e = texture(TEXTURE, (low + vec2(1.5)) / grid).rgb;
                    c = mix(mix(a, b, way.x), mix(d, e, way.x), way.y);
                } else c = texture(TEXTURE, at).rgb;
                COLOR = vec4(c * light, 1.0);
            }
            """;

        private static readonly Dictionary<string, (string Picture, float X, float Y, float High)> Places = new()
        {
            ["all"] = ("flood", 960, 400, 640), ["keys"] = ("ebb", 560, 520, 600), ["sound"] = ("ebb", 1050, 270, 540), ["sound0"] = ("ebb", 1050, 270, 540), ["sound1"] = ("ebb", 960, 420, 640), ["sound2"] = ("flood", 720, 400, 250), ["sound3"] = ("flood", 1255, 120, 170), ["sound4"] = ("flood", 1270, 500, 420),
            [nameof(Setting.Resolution)] = ("flood", 1020, 490, 200), [nameof(Setting.Upscaling)] = ("flood", 1020, 490, 200), [nameof(Setting.Smoothing)] = ("flood", 660, 560, 220),
            [nameof(Setting.Shadows)] = ("flood", 1120, 200, 280), [nameof(Setting.Water)] = ("flood", 1250, 560, 420), [nameof(Setting.Shade)] = ("flood", 1440, 210, 220), [nameof(Setting.Glow)] = ("flood", 850, 80, 160),
            [nameof(Setting.Filtering)] = ("flood", 1310, 90, 170), [nameof(Setting.UnitDetail)] = ("flood", 1040, 520, 260), [nameof(Setting.Scenery)] = ("flood", 1080, 210, 320), [nameof(Setting.Effects)] = ("flood", 720, 410, 240),
        };

        public override void _Ready()
        {
            (MouseFilter, ClipContents) = (MouseFilterEnum.Ignore, true);
            _picture.Material = _look;
            _picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(_picture);
            var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
            edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(edge);
        }

        public void Show(string what, Setting? setting)
        {
            (string picture, float x, float y, float high) = Places.GetValueOrDefault(what, Places["all"]);
            (_setting, _at) = (setting, new Vector3(x, y, high));
            _picture.Texture = GD.Load<Texture2D>($"res://assets/menu/{picture}.webp");
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_picture.Texture == null || Size.Y <= 0) return;
            Vector2 whole = _picture.Texture.GetSize();
            var part = new Vector2(_at.Z * Size.X / Size.Y, _at.Z);
            part *= Math.Min(1, Math.Min(whole.X / part.X, whole.Y / part.Y) * 0.999f);
            Vector2 from = (new Vector2(_at.X, _at.Y) - part / 2).Clamp(Vector2.Zero, whole - part);
            _look.SetShaderParameter("part", new Vector4(from.X / whole.X, from.Y / whole.Y, part.X / whole.X, part.Y / whole.Y));
            bool lines = _setting is Setting.Resolution or Setting.Upscaling;
            _look.SetShaderParameter("lines", _setting == Setting.Upscaling ? 540 : lines ? Video.Lines[Video.Get(Setting.Resolution)] : 0);
            _look.SetShaderParameter("soft", Video.Has(Setting.Upscaling) ? 0 : 1);
            _look.SetShaderParameter("light", _setting == Setting.Brightness ? 0.8f + 0.1f * Video.Get(Setting.Brightness) : 1);
        }
    }

    private void Refresh()
    {
        foreach ((Setting setting, Label value) in _values) value.Text = Video.Of(setting).Values[Video.Get(setting)];
        foreach ((Setting setting, CheckButton turn) in _switches) turn.SetPressedNoSignal(Video.Has(setting));
        foreach ((Setting setting, HSlider slider) in _sliders)
        {
            slider.SetValueNoSignal(Video.Get(setting));
            ((Label)slider.GetMeta("share")).Text = Video.Of(setting).Values[Video.Get(setting)];
        }
        _preview?.QueueRedraw();
        // The size of a window means nothing on a full screen.
        if (_values.TryGetValue(Setting.WindowSize, out Label? size))
        {
            bool window = Video.Get(Setting.Mode) == 2;
            size.Modulate = new Color(1, 1, 1, window ? 1 : 0.35f);
            foreach (Button key in _sizeKeys) key.Disabled = !window;
        }
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) _presets[level].SetPressedNoSignal(level == preset);
        if (_own != null) _own.Text = preset < 0 ? "Own mix" : "";
    }
}
