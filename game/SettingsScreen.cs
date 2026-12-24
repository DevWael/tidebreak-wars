using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Display and graphics settings on a panel at the left. Every change shows at once: during a match the battle stays
/// visible beside the panel, and the frame rate in the panel tells what a setting costs.
/// </summary>
public partial class SettingsScreen : Control
{
    private static readonly Color Ink = new("eaf4f8"), Quiet = new("a9bfca"), Gold = new("f5b041"), Dark = new(0.03f, 0.07f, 0.10f, 0.94f);
    private const int Wide = 1000;

    public event Action? Closed;
    /// <summary>Pressed: measure this computer and choose the best preset.</summary>
    public event Action? Measure;

    private readonly Dictionary<Setting, Label> _values = [];
    private readonly List<Button> _presets = [];
    private Label _rate = null!, _note = null!, _own = null!;
    private double _time;
    private int _frames;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Dark, ContentMarginLeft = 40, ContentMarginRight = 40, ContentMarginTop = 26, ContentMarginBottom = 26 });
        panel.SetAnchorsPreset(LayoutPreset.LeftWide);
        panel.CustomMinimumSize = new Vector2(Wide, 0);
        AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);

        HBoxContainer head = Line(box);
        Words(head, "GRAPHICS AND VIDEO", 36, Ink).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rate = Words(head, "", 24, Gold);

        HBoxContainer row = Line(box);
        Words(row, "Preset", 22, Ink).CustomMinimumSize = new Vector2(150, 0);
        for (int level = 0; level < Video.Presets.Length; level++)
        {
            int which = level;
            _presets.Add(Key(row, Video.Presets[level], () => Video.SetPreset(which), 130));
        }
        _own = Words(row, "", 18, Quiet);

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        box.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(list);
        Words(list, "GRAPHICS", 18, Gold);
        for (Setting setting = Setting.Resolution; setting <= Setting.KeepSmooth; setting++) AddSetting(list, setting);
        Words(list, "DISPLAY", 18, Gold);
        for (Setting setting = Setting.Mode; setting <= Setting.ShowRate; setting++)
            if (setting != Setting.Monitor || DisplayServer.GetScreenCount() > 1) AddSetting(list, setting);

        _note = Words(box, "", 18, Quiet);
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note.CustomMinimumSize = new Vector2(Wide - 80, 52);
        row = Line(box);
        Key(row, "Back", () => Closed?.Invoke(), 170, true);
        Key(row, "Find the best for me", () => Measure?.Invoke(), 270);
        Key(row, "Reset to defaults", Video.Reset, 230);
        Video.Changed += Refresh;
        Refresh();
        Explain("Point at a setting to see what it does. Changes work at once.");
    }

    public override void _ExitTree() => Video.Changed -= Refresh;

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
        _values[Setting.WindowSize].Modulate = new Color(1, 1, 1, Video.Has(Setting.Mode) ? 1 : 0.35f);
        int preset = Video.Preset;
        for (int level = 0; level < _presets.Count; level++) Paint(_presets[level], level == preset);
        _own.Text = preset < 0 ? "Your own mix" : "";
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
