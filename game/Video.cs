using Godot;

namespace TidebreakWars.Game;

/// <summary>Everything the player can set about the picture. The order is the order on the screen.</summary>
public enum Setting
{
    // Display
    Mode, WindowSize, Monitor, SharpText, VSync, FrameLimit, InterfaceSize, Brightness, ShowRate,
    // Graphics
    Resolution, Upscaling, Smoothing, Shadows, Water, Shade, Glow, Hdr, Filtering, UnitDetail, Scenery, Effects, Weather,
    // Help
    KeepSmooth,
}

/// <param name="Note">What it does and what it costs, in one sentence.</param>
/// <param name="Cost">How much speed it can cost at its highest value: 0 nothing, 3 much. Less than 0: it has nothing to do with speed.</param>
/// <param name="Levels">The value for Low, Medium, High and Ultra, or nothing if the presets leave it alone.</param>
public sealed record SettingInfo(string Name, string Note, string[] Values, int Usual, int[]? Levels = null, int Cost = -1);

/// <summary>The picture settings: their values, the presets and the file that remembers them.</summary>
public static class Video
{
    public static readonly string[] Presets = [N("Low"), N("Medium"), N("High"), N("Ultra")];
    private static readonly int[] Limits = [0, 30, 60, 90, 120, 144];
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3200, 1800)];
    /// <summary>How many lines the 3D picture has, if the screen is 16 wide and 9 high. Other screens get as many points in another shape.</summary>
    public static readonly int[] Lines = [540, 720, 900, 1080, 1260, 1440, 1800, 2160];
    public const int FewestLines = 540;
    // 1 kept the resolution as a part of the window; before 3 High had contact shading; before 4 a battle took much longer to draw;
    // before 5 the game lowered what a player had chosen, and the file did not say that he had.
    private const int FileVersion = 5;

    private static readonly Dictionary<Setting, SettingInfo> Infos = new()
    {
        [Setting.Mode] = new(N("Display mode"), N("Full screen is usually the fastest. A window lets you see other programs."), [N("Full screen"), N("Large window"), N("Window")], 0),
        [Setting.WindowSize] = new(N("Window size"), N("Only when the display mode is Window. A smaller window is faster"), [.. Sizes.Select(s => $"{s.X} x {s.Y}")], 2),
        [Setting.Monitor] = new(N("Screen"), N("Which screen shows the game."), ["1", "2", "3", "4"], 0),
        [Setting.SharpText] = new(N("Sharpest text"), N("Slower on this large screen. From the next start."), [N("Off"), N("On")], 0),
        [Setting.VSync] = new(N("V-Sync"), N("Stops torn pictures."), [N("Off"), N("On")], 1),
        [Setting.FrameLimit] = new(N("Frame limit"), N("A limit keeps the computer quiet."), [N("None"), .. Limits.Skip(1).Select(l => $"{l}")], 0),
        [Setting.InterfaceSize] = new(N("Size of text and panels"), N("In the menus and over the battle. It changes when you let the slider go."), ["80%", "90%", "100%", "110%", "120%"], 2),
        [Setting.Brightness] = new(N("Brightness"), N("How bright the battle is. The panels stay as they are."), ["80%", "90%", "100%", "110%", "120%", "130%"], 2),
        [Setting.ShowRate] = new(N("Show frame rate"), N("Shows the frames a second in a corner while you play."), [N("Off"), N("On")], 0),
        [Setting.Resolution] = new(N("3D resolution"), N("Lower is much faster."),
            [.. Lines.Select(l => $"{l}p")], 5, [3, 4, 5, 7], 3),
        [Setting.Upscaling] = new(N("Upscaling"), N("Sharp looks better and costs almost nothing."), [N("Soft"), N("Sharp")], 1, [1, 1, 1, 1], 0),
        [Setting.Smoothing] = new(N("Anti-aliasing"), N("Smooth edges. 4x and 8x are slower."), [N("Off"), N("Fast"), "2x", "4x", "8x"], 3, [1, 3, 3, 4], 2),
        [Setting.Shadows] = new(N("Shadows"), N("Off is much faster."), [N("Off"), N("Low"), N("Medium"), N("High"), N("Ultra")], 3, [1, 2, 3, 4], 3),
        [Setting.Water] = new(N("Water"), N("Full has waves."), [N("Simple"), N("Full")], 1, [0, 1, 1, 1], 2),
        [Setting.Shade] = new(N("Ambient occlusion"), N("Small shadows in corners. Slow."), [N("Off"), N("On"), N("Fine")], 0, [0, 0, 0, 2], 3),
        [Setting.Glow] = new(N("Bloom"), N("A glow around fire, lamps and vents."), [N("Off"), N("On")], 1, [0, 1, 1, 1], 1),
        [Setting.Hdr] = new(N("HDR"), "", [N("Off"), N("On")], 0),
        [Setting.Filtering] = new(N("Texture filtering"), N("Keeps the ground sharp far away."), ["2x", "4x", "8x", "16x"], 1, [0, 1, 1, 3], 1),
        [Setting.UnitDetail] = new(N("Unit detail"), N("How detailed far units are."), [N("Low"), N("Medium"), N("High"), N("Ultra")], 2, [0, 1, 2, 3], 1),
        [Setting.Scenery] = new(N("Scenery"), N("How many plants and small rocks."), [N("Few"), N("Some"), N("All")], 2, [0, 1, 2, 2], 1),
        [Setting.Effects] = new(N("Effects"), N("How much smoke, fire and spray there is."), [N("Low"), N("Medium"), N("High")], 2, [0, 1, 2, 2], 1),
        [Setting.Weather] = new(N("Weather"), N("Calm shows less fog, rain and snow. The rules stay the same."), [N("Calm"), N("Full")], 1),
        [Setting.KeepSmooth] = new(N("Keep the game smooth"), N("Lowers the quality when the game is slow."), [N("Off"), N("On")], 1),
    };

    private static readonly int[] Chosen = [.. Enum.GetValues<Setting>().Select(s => Infos[s].Usual)];
    private static string _file = "user://graphics.cfg";
    // What the game lowered by itself. It is kept apart, so that the player's own choice is never lost.
    private static int[]? _lowered;
    // How many lines the 3D picture has at most since the game lowered it. A number of lines means the same in every window.
    private const float NoLimit = 100_000;
    private static float _most = NoLimit;
    public static event Action? Changed;
    /// <summary>
    /// The player chose something of the graphics once. Then it stays: the game may only take a little that nobody misses while a
    /// battle is too slow, and gives it back. See Graphics.
    /// </summary>
    public static bool Picked { get; internal set; }
    private static bool IsLowered => _lowered != null || _most < NoLimit;

    /// <summary>What a value or a preset is called on the screen. "Medium" is a quality here and not how well a computer plays.</summary>
    public static string NameOf(string value) => value == "Medium" ? T("Medium", "quality") : Shown(value); // no text

    public static SettingInfo Of(Setting setting) => Infos[setting];
    /// <summary>The value in use now.</summary>
    public static int Get(Setting setting) => (_lowered ?? Chosen)[(int)setting];
    public static bool Has(Setting setting) => Get(setting) > 0;
    /// <summary>The value that the settings show: without what the game took for a moment from somebody who chose.</summary>
    public static int Own(Setting setting) => Picked ? Chosen[(int)setting] : Get(setting);

    /// <summary>0 to 3 for a preset, or -1 when the player mixed their own. A preset stays the same preset with another 3D resolution.</summary>
    public static int Preset
    {
        get
        {
            for (int level = 0; level < Presets.Length; level++)
                if (Matches(level)) return level;
            return -1;
        }
    }

    /// <summary>Not as it comes: with the preset, or with the nearest one for whoever mixes their own.</summary>
    public static bool IsChanged(Setting setting) => Own(setting) != (Infos[setting].Levels is { } levels ? levels[Preset < 0 ? Nearest : Preset] : Infos[setting].Usual);

    private static bool Matches(int level) => Infos.All(i => i.Key == Setting.Resolution || i.Value.Levels == null || i.Value.Levels[level] == Own(i.Key));

    /// <summary>The most lines that make sense in the window. Graphics keeps it up to date.</summary>
    public static float Room { get; set; } = Lines[^1];
    /// <summary>How many lines the 3D picture would have without the game lowering it.</summary>
    public static float Wanted => Math.Min(Lines[Get(Setting.Resolution)], Room);
    /// <summary>How many lines the 3D picture has now.</summary>
    public static float DrawnLines => Math.Min(Wanted, _most);
    /// <summary>The same for a preset as it comes.</summary>
    public static float LinesOf(int level) => Math.Min(Lines[Infos[Setting.Resolution].Levels![level]], Room);
    public static float InterfaceScale => 0.8f + 0.1f * Get(Setting.InterfaceSize);
    public static float BrightnessScale => 0.8f + 0.1f * Get(Setting.Brightness);
    public static int FrameLimit => Limits[Get(Setting.FrameLimit)];
    public static Vector2I WindowSize => Sizes[Get(Setting.WindowSize)];

    public static void Set(Setting setting, int value, bool save = true)
    {
        value = Math.Clamp(value, 0, Infos[setting].Values.Length - 1);
        if (Get(setting) == value) return;
        if (Infos[setting].Levels != null) KeepLowered(save); // the player goes on from what the screen shows
        Chosen[(int)setting] = value;
        if (_lowered != null) _lowered[(int)setting] = value;
        if (save) Save();
        Changed?.Invoke();
    }

    public static void SetPreset(int level, bool save = true)
    {
        KeepLowered(save);
        foreach ((Setting setting, SettingInfo info) in Infos) if (info.Levels != null) Chosen[(int)setting] = info.Levels[level];
        if (save) Save();
        Changed?.Invoke();
    }

    /// <param name="graphics">The graphics part, or else the display part.</param>
    public static void Reset(bool graphics)
    {
        if (graphics) KeepLowered(true);
        foreach ((Setting setting, SettingInfo info) in Infos)
            if (setting >= Setting.Resolution == graphics)
            {
                Chosen[(int)setting] = info.Usual;
                if (_lowered != null) _lowered[(int)setting] = info.Usual;
            }
        Save();
        Changed?.Invoke();
    }

    /// <param name="picks">The player does it, and not a test.</param>
    private static void KeepLowered(bool picks)
    {
        Easing.Settle();
        if (_lowered != null && !Picked) _lowered.CopyTo(Chosen, 0);
        Picked |= picks;
        _lowered = null;
        _most = NoLimit;
    }

    /// <summary>The lowest preset that has everything the player set at least as high. For a preset, that preset.</summary>
    public static int Nearest
    {
        get
        {
            for (int level = 0; level < Presets.Length; level++)
                if (Infos.All(i => i.Key == Setting.Resolution || i.Value.Levels == null || i.Value.Levels[level] >= Get(i.Key))) return level;
            return Presets.Length - 1;
        }
    }

    /// <summary>What the game took for a moment comes back. Nothing for a computer on which nobody chose anything: what it lost stays lost.</summary>
    public static void GiveBack()
    {
        if (!Picked || !IsLowered) return;
        (_lowered, _most) = (null, NoLimit);
        Easing.Settle();
        Changed?.Invoke();
    }

    public enum Lowering { Nothing, Lines, Settings }

    /// <summary>
    /// The computer is too slow: use a lower preset, or stay at this one, and draw this many lines. No value ever goes up, so
    /// an own mix that is already light only loses what is left to lose. The player's own choice stays in the file.
    /// </summary>
    /// <returns>What is lower now.</returns>
    public static Lowering LowerTo(int level, float lines)
    {
        int[] values = Values;
        if (level < Nearest)
            foreach ((Setting setting, SettingInfo info) in Infos) if (info.Levels != null && setting != Setting.Resolution) values[(int)setting] = Math.Min(values[(int)setting], info.Levels[level]);
        return LowerTo(new Easing.Look(values, lines));
    }

    /// <summary>The same for a preset, with the rest as it is.</summary>
    public static int[] ValuesOf(int level) => [.. Enum.GetValues<Setting>().Select(s => Infos[s].Levels?[level] ?? Get(s))];

    /// <summary>All values in use now, by the number of the setting.</summary>
    public static int[] Values => [.. _lowered ?? Chosen];

    /// <summary>The same with single settings.</summary>
    public static Lowering LowerTo(Easing.Look look)
    {
        var done = Lowering.Nothing;
        if (look.Lines < DrawnLines - 1) (_most, done) = (look.Lines, Lowering.Lines);
        int[] now = Values, next = [.. now.Zip(look.Values, Math.Min)];
        next[(int)Setting.Resolution] = now[(int)Setting.Resolution]; // the lines are kept apart, so a lower preset brings no more of them
        if (!next.SequenceEqual(now))
        {
            Easing.Thin(now[(int)Setting.Scenery] - next[(int)Setting.Scenery]);
            (_lowered, done) = (next, Lowering.Settings);
        }
        if (done == Lowering.Nothing) return done;
        if (!Picked) Save();
        Changed?.Invoke();
        return done;
    }

    /// <summary>What the player chose in an earlier game. Unknown or broken values fall back to the usual ones.</summary>
    public static void Load(string? file = null)
    {
        _file = file ?? _file;
        using var saved = new ConfigFile();
        bool found = saved.LoadWhole(_file);
        Read(saved, found, "video", Chosen);
        _lowered = null;
        _most = NoLimit;
        Easing.Settle();
        int version = saved.GetValue("video", "Version", found ? 1 : FileVersion).AsInt32();
        // An older file does not say whether somebody chose. It is taken as chosen, or his High would be lowered once more.
        Picked = found && saved.GetValue("video", "Picked", version < 5).AsBool();
        if (version < 3 && Chosen[(int)Setting.Shade] == 1)
        {
            // It was a part of High. Whoever added it to something else keeps it.
            Chosen[(int)Setting.Shade] = 0;
            if (!Matches((int)Quality.High)) Chosen[(int)Setting.Shade] = 1;
        }
        if (version < 2)
        {
            // The resolution meant something else, and what the game had lowered was measured with that.
            int level = Preset;
            Chosen[(int)Setting.Resolution] = level >= 0 ? Infos[Setting.Resolution].Levels![level] : Chosen[(int)Setting.Resolution] >= 4 ? 5 : 3;
            Changed?.Invoke();
            return;
        }
        found &= version == FileVersion && !Picked; // the game is faster now, so what it had to lower before says nothing any more
        // A computer that was too slow last time starts where it ended, instead of stuttering again.
        float most = found ? saved.GetValue("lowered", "Lines", NoLimit).AsSingle() : NoLimit;
        _most = float.IsFinite(most) ? Math.Max(most, 200) : NoLimit;
        if (found && saved.GetValue("lowered", "Preset", false).AsBool()) Read(saved, true, "lowered", _lowered = new int[Chosen.Length]);
        Changed?.Invoke();
    }

    private static void Read(ConfigFile saved, bool found, string section, int[] into)
    {
        foreach ((Setting setting, SettingInfo info) in Infos)
        {
            Variant value = found ? saved.GetValue(section, setting.ToString(), info.Usual) : info.Usual;
            into[(int)setting] = value.VariantType == Variant.Type.Int && value.AsInt32() >= 0 && value.AsInt32() < info.Values.Length ? value.AsInt32() : info.Usual;
        }
    }

    private static void Save()
    {
        using var settings = new ConfigFile();
        foreach (Setting setting in Infos.Keys) settings.SetValue("video", setting.ToString(), Chosen[(int)setting]);
        settings.SetValue("video", "Version", FileVersion);
        settings.SetValue("video", "Picked", Picked);
        settings.SetValue("lowered", "Lines", Picked ? NoLimit : _most);
        settings.SetValue("lowered", "Preset", !Picked && _lowered != null);
        if (!Picked && _lowered != null) foreach (Setting setting in Infos.Keys) settings.SetValue("lowered", setting.ToString(), _lowered[(int)setting]);
        if (!settings.SaveWhole(_file)) GD.PushWarning("The graphics settings could not be saved.");
    }
}
