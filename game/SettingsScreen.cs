using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// All settings on one panel at the left: graphics, video and sound. Every change works at once: during a match the
/// battle stays visible beside the panel, and the frame rate in the panel tells what a setting costs.
/// </summary>
public partial class SettingsScreen(bool overBattle) : Control
{
    public enum Tab { Graphics, Video, Sound }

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
        foreach (Tab tab in Enum.GetValues<Tab>()) _tabs.Add(Key(tabs, tab.ToString(), () => Open(tab), 180));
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
        _presets.Clear();
        _own = null;
        for (int n = 0; n < _tabs.Count; n++) Paint(_tabs[n], n == (int)tab);
        switch (tab)
        {
            case Tab.Graphics: AddGraphics(); break;
            case Tab.Video: AddList(Setting.Mode, Setting.ShowRate); break;
            case Tab.Sound: AddSound(); break;
        }
        Explain(tab == Tab.Sound ? "Changes work at once and are remembered." : "Point at a setting to see what it does. Changes work at once and are remembered.");
        Refresh();
    }

    private void Reset()
    {
        if (Current == Tab.Sound) { Settings.Reset(); Open(Tab.Sound); } else Video.Reset(Current == Tab.Graphics);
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
