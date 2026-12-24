using Godot;

namespace TidebreakWars.Game;

/// <summary>Everything the player can set about the picture. The order is the order on the screen.</summary>
public enum Setting
{
    // Display
    Mode, WindowSize, Monitor, VSync, FrameLimit, InterfaceSize, Brightness, ShowRate,
    // Graphics
    Resolution, Upscaling, Smoothing, Shadows, Water, Shade, Glow, Filtering, UnitDetail, Scenery, Effects,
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
    public static readonly string[] Presets = ["Low", "Medium", "High", "Ultra"];
    private static readonly int[] Limits = [0, 30, 60, 90, 120, 144];
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3200, 1800)];
    /// <summary>How many lines the 3D picture has, if the screen is 16 wide and 9 high. Other screens get as many points in another shape.</summary>
    public static readonly int[] Lines = [540, 720, 900, 1080, 1260, 1440, 1800, 2160];
    public const int FewestLines = 540;
    private const int FileVersion = 3; // 1 kept the resolution as a part of the window; before 3 High had contact shading

    private static readonly Dictionary<Setting, SettingInfo> Infos = new()
    {
        [Setting.Mode] = new("Display mode", "Full screen is usually the fastest. A window lets you see other programs.", ["Full screen", "Large window", "Window"], 0),
        [Setting.WindowSize] = new("Window size", "Only when the display mode is Window. A smaller window is faster.", [.. Sizes.Select(s => $"{s.X} x {s.Y}")], 2),
        [Setting.Monitor] = new("Screen", "Which screen shows the game.", ["1", "2", "3", "4"], 0),
        [Setting.VSync] = new("V-Sync", "Stops the picture from tearing. Without it the game may run faster than the screen and use more power.", ["Off", "On"], 1),
        [Setting.FrameLimit] = new("Frame limit", "The most frames a second. A limit keeps the computer cool and quiet.", ["None", .. Limits.Skip(1).Select(l => $"{l}")], 0),
        [Setting.InterfaceSize] = new("Size of text and panels", "The size of everything that is drawn over the battle, and of the menus. It changes when you let the slider go.", ["80%", "90%", "100%", "110%", "120%"], 2),
        [Setting.Brightness] = new("Brightness", "How bright the battle is. The panels stay as they are.", ["80%", "90%", "100%", "110%", "120%", "130%"], 2),
        [Setting.ShowRate] = new("Show frame rate", "Shows the frames a second in a corner while you play.", ["Off", "On"], 0),
        [Setting.Resolution] = new("3D resolution", "How many lines of points the battle has. Fewer lines are the biggest help for a slow computer. The panels stay sharp. It is never finer than the window.",
            [.. Lines.Select(l => $"{l}p")], 5, [3, 4, 5, 7], 3),
        [Setting.Upscaling] = new("Upscaling", "How a battle with fewer lines is made as large as the screen. Sharp keeps edges clear and costs almost nothing.", ["Soft", "Sharp"], 1, [1, 1, 1, 1], 0),
        [Setting.Smoothing] = new("Anti-aliasing", "Removes the steps along edges. Fast (FXAA) is almost free. 4x and 8x (MSAA) are cleaner and slower. On many Macs 8x is the same as 4x.", ["Off", "Fast", "2x", "4x", "8x"], 3, [1, 3, 3, 4], 2),
        [Setting.Shadows] = new("Shadows", "How sharp and how soft shadows are. Off is much faster, but the battle looks flat.", ["Off", "Low", "Medium", "High", "Ultra"], 3, [1, 2, 3, 4], 3),
        [Setting.Water] = new("Water", "Full adds rolling waves, whitecaps and light on the seabed. Both show the depth in the same way.", ["Simple", "Full"], 1, [0, 1, 1, 1], 2),
        [Setting.Shade] = new("Ambient occlusion", "Darkens corners and the ground under units and rocks. You see it only from near, and it is slow. So only Ultra has it.", ["Off", "On", "Fine"], 0, [0, 0, 0, 2], 3),
        [Setting.Glow] = new("Bloom", "A glow around fire, lamps and vents.", ["Off", "On"], 1, [0, 1, 1, 1], 1),
        [Setting.Filtering] = new("Texture filtering", "Anisotropic filtering. It keeps units, buildings and trees sharp where you see them at an angle.", ["2x", "4x", "8x", "16x"], 1, [0, 1, 1, 3], 1),
        [Setting.UnitDetail] = new("Unit detail", "How far away units may be before they get a simpler model.", ["Low", "Medium", "High", "Ultra"], 2, [0, 1, 2, 3], 1),
        [Setting.Scenery] = new("Scenery", "How many plants, pebbles and small rocks there are. They never block units.", ["Few", "Some", "All"], 2, [0, 1, 2, 2], 1),
        [Setting.Effects] = new("Effects", "How much smoke, fire and spray there is.", ["Low", "Medium", "High"], 2, [0, 1, 2, 2], 1),
        [Setting.KeepSmooth] = new("Keep the game smooth", "If the computer cannot keep up, the game lowers the 3D resolution and the quality by itself.", ["Off", "On"], 1),
    };

    private static readonly int[] Chosen = [.. Enum.GetValues<Setting>().Select(s => Infos[s].Usual)];
    private static string _file = "user://graphics.cfg";
    // What the game lowered by itself. It is kept apart, so that the player's own choice is never lost.
    private static int[]? _lowered;
    // How many lines the 3D picture has at most since the game lowered it. A number of lines means the same in every window.
    private const float NoLimit = 100_000;
    private static float _most = NoLimit;
    public static event Action? Changed;
    /// <summary>The player changed a graphics setting, or nothing for a whole preset. True: the game had lowered them before.</summary>
    public static event Action<Setting?, bool>? Chose;
    private static bool IsLowered => _lowered != null || _most < NoLimit;

    public static SettingInfo Of(Setting setting) => Infos[setting];
    /// <summary>The value in use now.</summary>
    public static int Get(Setting setting) => (_lowered ?? Chosen)[(int)setting];
    public static bool Has(Setting setting) => Get(setting) > 0;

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

    private static bool Matches(int level) => Infos.All(i => i.Key == Setting.Resolution || i.Value.Levels == null || i.Value.Levels[level] == Get(i.Key));

    /// <summary>The most lines that make sense in the window. Graphics keeps it up to date.</summary>
    public static float Room { get; set; } = Lines[^1];
    /// <summary>How many lines the 3D picture would have without the game lowering it.</summary>
    private static float Wanted => Math.Min(Lines[Get(Setting.Resolution)], Room);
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
        bool wasLowered = IsLowered;
        if (Infos[setting].Levels != null) KeepLowered(); // the player goes on from what the screen shows
        Chosen[(int)setting] = value;
        if (_lowered != null) _lowered[(int)setting] = value;
        if (save) Save();
        if (save && (Infos[setting].Levels != null || setting == Setting.KeepSmooth)) Chose?.Invoke(setting, wasLowered);
        Changed?.Invoke();
    }

    public static void SetPreset(int level, bool save = true)
    {
        bool wasLowered = IsLowered;
        KeepLowered();
        foreach ((Setting setting, SettingInfo info) in Infos) if (info.Levels != null) Chosen[(int)setting] = info.Levels[level];
        if (save) Save();
        if (save) Chose?.Invoke(null, wasLowered);
        Changed?.Invoke();
    }

    /// <param name="graphics">The graphics part, or else the display part.</param>
    public static void Reset(bool graphics)
    {
        bool wasLowered = IsLowered;
        if (graphics) KeepLowered();
        foreach ((Setting setting, SettingInfo info) in Infos)
            if (setting >= Setting.Resolution == graphics)
            {
                Chosen[(int)setting] = info.Usual;
                if (_lowered != null) _lowered[(int)setting] = info.Usual;
            }
        Save();
        if (graphics) Chose?.Invoke(null, wasLowered);
        Changed?.Invoke();
    }

    private static void KeepLowered()
    {
        if (_lowered != null) _lowered.CopyTo(Chosen, 0);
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

    public enum Lowering { Nothing, Lines, Settings }

    /// <summary>
    /// The computer is too slow: use a lower preset, or stay at this one, and draw this many lines. No value ever goes up, so
    /// an own mix that is already light only loses what is left to lose. The player's own choice stays in the file.
    /// </summary>
    /// <returns>What is lower now.</returns>
    public static Lowering LowerTo(int level, float lines)
    {
        var done = Lowering.Nothing;
        if (lines < DrawnLines - 1) (_most, done) = (lines, Lowering.Lines);
        else _most = DrawnLines; // a lower preset must not bring more lines than now
        if (level < Nearest)
        {
            _lowered = [.. _lowered ?? Chosen];
            foreach ((Setting setting, SettingInfo info) in Infos) if (info.Levels != null && setting != Setting.Resolution) _lowered[(int)setting] = Math.Min(_lowered[(int)setting], info.Levels[level]);
            done = Lowering.Settings;
        }
        if (done == Lowering.Nothing) return done;
        Save();
        Changed?.Invoke();
        return done;
    }

    /// <summary>What the player chose in an earlier game. Unknown or broken values fall back to the usual ones.</summary>
    public static void Load(string? file = null)
    {
        _file = file ?? _file;
        using var saved = new ConfigFile();
        bool found = saved.Load(_file) == Error.Ok;
        Read(saved, found, "video", Chosen);
        _lowered = null;
        _most = NoLimit;
        int version = saved.GetValue("video", "Version", found ? 1 : FileVersion).AsInt32();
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
        found &= version == FileVersion; // the game is faster now, so what it had to lower before says nothing any more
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
        settings.SetValue("lowered", "Lines", _most);
        settings.SetValue("lowered", "Preset", _lowered != null);
        if (_lowered != null) foreach (Setting setting in Infos.Keys) settings.SetValue("lowered", setting.ToString(), _lowered[(int)setting]);
        settings.Save(_file);
    }
}
