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
/// <param name="Levels">The value for Low, Medium, High and Ultra, or nothing if the presets leave it alone.</param>
public sealed record SettingInfo(string Name, string Note, string[] Values, int Usual, int[]? Levels = null);

/// <summary>The picture settings: their values, the presets and the file that remembers them.</summary>
public static class Video
{
    public static readonly string[] Presets = ["Low", "Medium", "High", "Ultra"];
    private static readonly int[] Limits = [0, 30, 60, 90, 120, 144];
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3200, 1800)];
    private const float SmallestScale = 0.5f;

    private static readonly Dictionary<Setting, SettingInfo> Infos = new()
    {
        [Setting.Mode] = new("Display mode", "Full screen is usually the fastest. A window lets you see other programs.", ["Full screen", "Large window", "Window"], 0),
        [Setting.WindowSize] = new("Window size", "Only for Window. A smaller window is faster.", [.. Sizes.Select(s => $"{s.X} x {s.Y}")], 2),
        [Setting.Monitor] = new("Screen", "Which screen shows the game.", ["1", "2", "3", "4"], 0),
        [Setting.VSync] = new("V-Sync", "Stops the picture from tearing. Without it the game may run faster than the screen and use more power.", ["Off", "On"], 1),
        [Setting.FrameLimit] = new("Frame limit", "The most frames a second. A limit keeps the computer cool and quiet.", ["None", .. Limits.Skip(1).Select(l => $"{l}")], 0),
        [Setting.InterfaceSize] = new("Text and panels", "The size of everything drawn over the battle.", ["80%", "90%", "100%", "110%", "120%"], 2),
        [Setting.Brightness] = new("Brightness", "The brightness of the battle, not of the panels.", ["80%", "90%", "100%", "110%", "120%", "130%"], 2),
        [Setting.ShowRate] = new("Show frame rate", "Shows the frames a second in a corner while you play.", ["Off", "On"], 0),
        [Setting.Resolution] = new("Resolution scale", "The biggest help for a slow computer: draws the battle with fewer points and enlarges it. Panels stay sharp.",
            ["50%", "60%", "70%", "80%", "90%", "100%"], 5, [2, 4, 5, 5]),
        [Setting.Upscaling] = new("Enlarging", "How a smaller picture is enlarged. Sharp costs almost nothing. It does nothing at 100%.", ["Soft", "Sharp"], 1, [1, 1, 1, 1]),
        [Setting.Smoothing] = new("Edge smoothing", "Removes the steps along edges. Fast is almost free; 4x and 8x are cleaner and slower. On many Macs 8x is the same as 4x.", ["Off", "Fast", "2x", "4x", "8x"], 3, [1, 3, 3, 4]),
        [Setting.Shadows] = new("Shadows", "Sharper and softer shadows. Off is much faster, but the battle looks flat.", ["Off", "Low", "Medium", "High", "Ultra"], 3, [1, 2, 3, 4]),
        [Setting.Water] = new("Water", "Full adds rolling waves, whitecaps and light on the seabed. Both show the depth the same way.", ["Simple", "Full"], 1, [0, 1, 1, 1]),
        [Setting.Shade] = new("Contact shading", "Darkens corners and the ground under units and rocks.", ["Off", "On", "Fine"], 1, [0, 0, 1, 2]),
        [Setting.Glow] = new("Glow", "Light around fire, lamps and vents.", ["Off", "On"], 1, [0, 1, 1, 1]),
        [Setting.Filtering] = new("Ground sharpness", "Keeps the ground sharp where you see it at an angle.", ["2x", "4x", "8x", "16x"], 1, [0, 1, 1, 3]),
        [Setting.UnitDetail] = new("Unit detail", "How early units switch to simpler models when they are far away.", ["Low", "Medium", "High", "Ultra"], 2, [0, 1, 2, 3]),
        [Setting.Scenery] = new("Scenery", "How many plants, pebbles and small rocks there are. They never block units.", ["Few", "Some", "All"], 2, [0, 1, 2, 2]),
        [Setting.Effects] = new("Effects", "How much smoke, fire and spray there is.", ["Low", "Medium", "High"], 2, [0, 1, 2, 2]),
        [Setting.KeepSmooth] = new("Keep the game smooth", "If the computer cannot keep up, the game lowers the resolution scale by itself, and then the preset.", ["Off", "On"], 1),
    };

    private static readonly int[] Chosen = [.. Enum.GetValues<Setting>().Select(s => Infos[s].Usual)];
    private static string _file = "user://graphics.cfg";
    // What the game lowered by itself. It is kept apart, so that the player's own choice is never lost.
    private static int[]? _lowered;
    /// <summary>How far the game itself lowered the resolution: 1 is not at all.</summary>
    public static float Ease { get; private set; } = 1;
    public static event Action? Changed;
    /// <summary>The player changed a graphics setting, or nothing for a whole preset. True: the game had lowered them before.</summary>
    public static event Action<Setting?, bool>? Chose;
    private static bool IsLowered => _lowered != null || Ease < 1;

    public static SettingInfo Of(Setting setting) => Infos[setting];
    /// <summary>The value in use now.</summary>
    public static int Get(Setting setting) => (_lowered ?? Chosen)[(int)setting];
    public static bool Has(Setting setting) => Get(setting) > 0;

    /// <summary>0 to 3 for a preset, or -1 when the player mixed their own.</summary>
    public static int Preset
    {
        get
        {
            for (int level = 0; level < Presets.Length; level++)
                if (Infos.All(i => i.Value.Levels == null || i.Value.Levels[level] == Get(i.Key))) return level;
            return -1;
        }
    }

    public static float ResolutionScale => SmallestScale + 0.1f * Get(Setting.Resolution);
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
        Ease = 1;
    }

    /// <summary>The computer is too slow: draw a smaller picture. The player's own choice stays in the file.</summary>
    public static void LowerResolution(float ease)
    {
        Ease = ease;
        Save();
        Changed?.Invoke();
    }

    /// <summary>
    /// The computer is still too slow: go to the next lower preset. No value ever goes up, so an own mix that is
    /// already light only loses what is left to lose. False when nothing is left.
    /// </summary>
    public static bool LowerPreset()
    {
        float before = ResolutionScale * Ease;
        int[] now = [.. _lowered ?? Chosen];
        for (int level = (Preset >= 0 ? Preset : Presets.Length) - 1; level >= 0; level--)
        {
            int[] next = [.. now];
            foreach ((Setting setting, SettingInfo info) in Infos) if (info.Levels != null) next[(int)setting] = Math.Min(next[(int)setting], info.Levels[level]);
            // A lower resolution alone is the other method's work.
            if (Infos.Keys.All(s => s == Setting.Resolution || next[(int)s] == now[(int)s])) continue;
            _lowered = next;
            LowerResolution(Math.Min(1, before / ResolutionScale)); // as many points as before, not more
            return true;
        }
        return false;
    }

    /// <summary>What the player chose in an earlier game. Unknown or broken values fall back to the usual ones.</summary>
    public static void Load(string? file = null)
    {
        _file = file ?? _file;
        using var saved = new ConfigFile();
        bool found = saved.Load(_file) == Error.Ok;
        Read(saved, found, "video", Chosen);
        _lowered = null;
        // A computer that was too slow last time starts where it ended, instead of stuttering again.
        float ease = found ? saved.GetValue("lowered", "Ease", 1f).AsSingle() : 1;
        Ease = float.IsFinite(ease) ? Math.Clamp(ease, 0.5f, 1) : 1;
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
        settings.SetValue("lowered", "Ease", Ease);
        settings.SetValue("lowered", "Preset", _lowered != null);
        if (_lowered != null) foreach (Setting setting in Infos.Keys) settings.SetValue("lowered", setting.ToString(), _lowered[(int)setting]);
        settings.Save(_file);
    }
}
