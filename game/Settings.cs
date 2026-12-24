using Godot;

namespace TidebreakWars.Game;

/// <summary>The player's sound choices. They are kept in settings.cfg in the game's user data folder and apply at once.</summary>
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

    public static void SetMapKnown(bool known)
    {
        MapKnown = known;
        Save();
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

    private static void Save()
    {
        var file = new ConfigFile();
        for (int i = 0; i < _volume.Length; i++) file.SetValue("volume", Volumes[i].Bus, _volume[i]);
        for (int i = 0; i < _on.Length; i++) file.SetValue("sound", Switches[i].Key, _on[i]);
        file.SetValue("match", "map_known", MapKnown);
        if (file.Save(Path) != Error.Ok) GD.PushWarning("The settings could not be saved.");
    }
}
