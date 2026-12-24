using Godot;

namespace TidebreakWars.Game;

/// <summary>The player's choices for sound, controls and keys. They are kept in settings.cfg in the game's user data folder and apply at once.</summary>
public static class Settings
{
    /// <summary>What each slider is called, the sound channel it moves, and how loud it is at first.</summary>
    public static readonly (string Name, string Bus, float First)[] Volumes =
        [("All sound", "Master", 1), ("Music", "Music", 0.6f), ("Battle effects", "Effects", 0.9f), ("Voices", "Voices", 1), ("Sea, wind and engines", "Ambience", 0.8f)];

    /// <summary>What each switch is called, the key it is saved under, and whether it is on at first.</summary>
    public static readonly (string Name, string Key, bool First)[] Switches =
        [("Unit crews answer clicks and orders", "crews", true), ("Announcer speaks", "announcer", true), ("Silence when another window is in front", "background", false)];

    /// <summary>The match option "map known": the ground shows from the start, the enemy still does not.</summary>
    public static bool MapKnown { get; private set; }

    /// <summary>The next match: with a base for each side, or for the vents with free units.</summary>
    public static bool WithBases { get; private set; } = true;
    public static void SetWithBases(bool bases) { WithBases = bases; Save(); }

    public static void SetMapKnown(bool known)
    {
        MapKnown = known;
        Save();
    }

    /// <summary>How the screen and the view behave: name, key, explanation and whether it is on at first. In the order of <see cref="Habit"/>.</summary>
    public static readonly (string Name, string Key, string Note, bool First)[] Habits =
    [
        ("Scroll at the edge of the screen", "edge", "The view moves while the mouse is at the edge.", true),
        ("Zoom towards the mouse", "zoom_to_mouse", "The wheel goes towards the place under the mouse, not the middle of the screen.", true),
        ("Look from lower down when close", "low_view", "Close to the ground the view tips up, so that you see faces, waves and the horizon.", true),
        ("Health bars on all units", "health_bars", "Also on units that are not hurt.", false),
        ("Hints in the match", "hints", "Shows the way from the first power plant to the first tank. After that it switches itself off.", true),
    ];
    /// <summary>What can be faster or slower, from half to double.</summary>
    public static readonly (string Name, string Key)[] Paces = [("Scroll speed", "scroll_speed"), ("Zoom speed", "zoom_speed")];

    private static readonly bool[] _habit = [.. Habits.Select(h => h.First)];
    private static readonly float[] _pace = [.. Paces.Select(_ => 1f)];
    public static bool Has(Habit habit) => _habit[(int)habit];
    public static void Set(Habit habit, bool on) { _habit[(int)habit] = on; Save(); }
    public static float ScrollSpeed => _pace[0];
    public static float ZoomSpeed => _pace[1];
    public static float Pace(int which) => _pace[which];
    public static void SetPace(int which, float pace) { _pace[which] = Math.Clamp(pace, 0.5f, 2); Save(); }

    public static void ResetControls()
    {
        for (int i = 0; i < _habit.Length; i++) _habit[i] = Habits[i].First;
        Array.Fill(_pace, 1);
        Keys.Reset();
    }

    private const string Path = "user://settings.cfg";
    private static readonly float[] _volume = [.. Volumes.Select(v => v.First)];
    private static readonly bool[] _on = [.. Switches.Select(s => s.First)];
    private static bool _loaded;

    public static bool CrewsAnswer => _on[0];
    public static bool AnnouncerSpeaks => _on[1];
    public static bool SilentInBackground => _on[2];

    public static float Volume(int which) => _volume[which];
    public static bool IsOn(int which) => _on[which];

    /// <summary>Reads the saved choices once and sets every channel. Broken or missing values keep their first setting.</summary>
    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        var file = new ConfigFile();
        if (file.Load(Path) == Error.Ok)
        {
            for (int i = 0; i < _volume.Length; i++)
            {
                float saved = file.GetValue("volume", Volumes[i].Bus, _volume[i]).AsSingle();
                if (float.IsFinite(saved)) _volume[i] = Math.Clamp(saved, 0, 1);
            }
            MapKnown = file.GetValue("match", "map_known", false).AsBool();
            WithBases = file.GetValue("match", "bases", true).AsBool();
            for (int i = 0; i < _habit.Length; i++) _habit[i] = file.GetValue("controls", Habits[i].Key, _habit[i]).AsBool();
            for (int i = 0; i < _pace.Length; i++) if (file.GetValue("controls", Paces[i].Key, 1f).AsSingle() is var pace && float.IsFinite(pace)) _pace[i] = Math.Clamp(pace, 0.5f, 2);
            Keys.Read(file);
            for (int i = 0; i < _on.Length; i++) _on[i] = file.GetValue("sound", Switches[i].Key, _on[i]).AsBool();
        }
        for (int i = 0; i < _volume.Length; i++) Apply(i);
    }

    public static void SetVolume(int which, float volume)
    {
        _volume[which] = Math.Clamp(volume, 0, 1);
        Apply(which);
        Save();
    }

    public static void Switch(int which, bool on)
    {
        _on[which] = on;
        Save();
    }

    public static void Reset()
    {
        for (int i = 0; i < _volume.Length; i++) { _volume[i] = Volumes[i].First; Apply(i); }
        for (int i = 0; i < _on.Length; i++) _on[i] = Switches[i].First;
        Save();
    }

    private static void Apply(int which)
    {
        int bus = AudioServer.GetBusIndex(Volumes[which].Bus);
        AudioServer.SetBusMute(bus, _volume[which] < 0.01f);
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Math.Max(0.01f, _volume[which])));
    }

    internal static void Save()
    {
        var file = new ConfigFile();
        for (int i = 0; i < _volume.Length; i++) file.SetValue("volume", Volumes[i].Bus, _volume[i]);
        for (int i = 0; i < _on.Length; i++) file.SetValue("sound", Switches[i].Key, _on[i]);
        file.SetValue("match", "map_known", MapKnown);
        file.SetValue("match", "bases", WithBases);
        for (int i = 0; i < _habit.Length; i++) file.SetValue("controls", Habits[i].Key, _habit[i]);
        for (int i = 0; i < _pace.Length; i++) file.SetValue("controls", Paces[i].Key, _pace[i]);
        Keys.Write(file);
        if (file.Save(Path) != Error.Ok) GD.PushWarning("The settings could not be saved.");
    }
}

public enum Habit { EdgeScroll, ZoomToMouse, LowView, HealthBars, Hints }
