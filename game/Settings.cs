using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The player's choices for sound, controls and keys. They are kept in settings.cfg in the game's user data folder and apply at once.</summary>
public static class Settings
{
    /// <summary>What each slider is called, the sound channel it moves, and how loud it is at first.</summary>
    public static readonly (string Name, string Bus, float First)[] Volumes =
        [("All sound", "Master", 1), ("Music", "Music", 0.6f), ("Battle effects", "Effects", 0.9f), ("Voices", "Voices", 1), ("Sea, wind and engines", "Ambience", 0.8f), ("Enemy commanders", "Commanders", 1)];

    /// <summary>What each switch is called, the key it is saved under, and whether it is on at first.</summary>
    public static readonly (string Name, string Key, bool First)[] Switches =
        [("Unit crews answer clicks and orders", "crews", true), ("Announcer speaks", "announcer", true), ("Silent in the background", "background", false)];

    /// <summary>How the view and the match behave: name, key, explanation and whether it is on at first. In the order of <see cref="Habit"/>: first those of the view, on the page Controls, then those of the page Gameplay.</summary>
    public static readonly (string Name, string Key, string Note, bool First)[] Habits =
    [
        ("Scroll at the edge of the screen", "edge", "The view moves when the mouse is there.", true),
        ("Zoom towards the mouse", "zoom_to_mouse", "Off: towards the middle of the screen.", true),
        ("Lower the camera when you zoom in", "low_view", "So that you see the horizon.", true),
        ("Health bars on all units", "health_bars", "Also on units that are not hurt.", false),
        ("Hints in the match", "hints", "They show the way to your first tank. After that they stop by themselves.", true),
        ("Bright flashes", "bright_flashes", "A nuclear blast fills the screen with white. Off makes it faint.", true),
        ("Pause when another window is in front", "pause_away", "The match waits until you come back.", false),
        ("Units use every ability by themselves", "all_abilities", "Also those that hold them back, such as Lock Down of the tanks. For new units.", false),
        ("Save by itself every three minutes", "auto_save", "The five newest are kept. A match is also saved when you leave it, whatever stands here.", true),
        ("Me blue, allies green, enemies red", "plain_sides", "Instead of the colours that were chosen before the match. The signs of the teams stay.", false),
    ];
    /// <summary>What can be faster or slower, from half to double.</summary>
    public static readonly (string Name, string Key)[] Paces = [("Scroll speed", "scroll_speed"), ("Zoom speed", "zoom_speed")];

    private static readonly bool[] _habit = [.. Habits.Select(h => h.First)];
    private static readonly float[] _pace = [.. Paces.Select(_ => 1f)];
    public static bool Has(Habit habit) => _habit[(int)habit];
    /// <summary>For development pictures: as if it were on, and nothing is saved.</summary>
    internal static void Pretend(Habit habit) => _habit[(int)habit] = true;
    public static void Set(Habit habit, bool on) { _habit[(int)habit] = on; Save(); }
    public static float ScrollSpeed => _pace[0];
    public static float ZoomSpeed => _pace[1];
    public static float Pace(int which) => _pace[which];
    public static void SetPace(int which, float pace) { _pace[which] = Math.Clamp(pace, 0.5f, 2); Save(); }

    /// <summary>The first habit on the page Gameplay.</summary>
    public const Habit FirstOfPlay = Habit.HealthBars;
    /// <summary>How fast a new match starts: one of <see cref="Battle.Speeds"/>.</summary>
    public static double GameSpeed { get; private set; } = 1;
    public static void SetGameSpeed(double speed) { GameSpeed = Battle.Speeds.MinBy(s => Math.Abs(s - speed)); Save(); }
    /// <summary>What new units of the player do when they have no orders.</summary>
    public static Stance NewStance { get; private set; } = Stance.Guard;
    /// <summary>The stances to choose from. Units that never shoot are no use as a habit.</summary>
    public static readonly (string Name, Stance Stance)[] Stances = [("Guard", Stance.Guard), ("Aggressive", Stance.Aggressive), ("Hold ground", Stance.HoldGround)];
    public static void SetNewStance(Stance stance) { NewStance = stance; Save(); }

    /// <summary>What happens with a finished match: it is saved and the result says what is a new best, it is only saved, or nothing.</summary>
    public static readonly (string Name, Recording Recording)[] Recordings = [("On", Recording.On), ("On, no praise", Recording.Quiet), ("Off", Recording.Off)];
    public static Recording Recording { get; private set; }
    public static void SetRecording(Recording recording) { Recording = recording; Save(); }

    /// <summary>How the enemy commanders speak to the player: as a card with a voice, only as a card, or not at all.</summary>
    public static readonly (string Name, CommanderTalk Talk)[] CommanderTalks = [("Voice and text", CommanderTalk.Voice), ("Text only", CommanderTalk.Text), ("Off", CommanderTalk.Off)];
    public static CommanderTalk CommanderTalk { get; private set; }
    public static void SetCommanderTalk(CommanderTalk talk) { CommanderTalk = talk; Save(); }

    /// <summary>How much the announcer says: everything that is worth a word, or only what is grave.</summary>
    public static readonly string[] AnnouncerWords = ["All", "Few"];
    public static bool AnnouncerSaysAll { get; private set; } = true;
    public static void SetAnnouncerSaysAll(bool all) { AnnouncerSaysAll = all; Save(); }

    /// <summary>How far away the view starts, in the numbers of Battle.Zoom, how steeply it looks down, and how far it is turned to the right, both in degrees.</summary>
    public static readonly (string Name, float Value)[] Zooms = [("Very near", 100), ("Near", 150), ("Normal", Battle.NormalZoom), ("Far", 265), ("Very far", 330)];
    public static readonly (string Name, float Value)[] Tilts = [("Very low", 40), ("Low", 47), ("Normal", Battle.NormalTilt), ("Steep", 62), ("Very steep", 70), ("From above", 80)];
    public static readonly (string Name, float Value)[] Turns = [("Normal", 0), ("45° right", 45), ("90° right", 90), ("135° right", 135), ("Half round", 180), ("135° left", -135), ("90° left", -90), ("45° left", -45)];
    public static float Zoom { get; private set; } = Battle.NormalZoom;
    public static float Tilt { get; private set; } = Battle.NormalTilt;
    public static float Turn { get; private set; }
    public static void SetTurn(float turn) { Turn = turn; Save(); }
    /// <summary>How many things each building of the player makes at the same time.</summary>
    public static readonly (string Name, int Count)[] Makes = [("One at a time", 1), ("Two at once", 2), ("Three at once", 3), ("All at once", Match.LongestQueue)];
    public static int AtOnce { get; private set; } = 1;
    public static void SetAtOnce(int count) { AtOnce = count; Save(); }
    public static void SetZoom(float zoom) { Zoom = zoom; Save(); }
    public static void SetTilt(float tilt) { Tilt = tilt; Save(); }

    public static void ResetGameplay()
    {
        for (int i = (int)FirstOfPlay; i < _habit.Length; i++) _habit[i] = Habits[i].First;
        MatchChoice.SetSea(MatchChoice.UsualSea);
        (GameSpeed, NewStance, AtOnce, Zoom, Tilt, Turn, Recording, CommanderTalk) = (1, Stance.Guard, 1, Battle.NormalZoom, Battle.NormalTilt, 0, Recording.On, CommanderTalk.Voice);
        Save();
    }

    public static void ResetControls()
    {
        for (int i = 0; i < (int)FirstOfPlay; i++) _habit[i] = Habits[i].First;
        Array.Fill(_pace, 1);
        Keys.Reset();
    }

    /// <summary>The language of the voices, which can be another one than that of the texts. "" means the same as the texts.</summary>
    public static string VoiceLanguage { get; private set; } = "";
    public static void SetVoiceLanguage(string id) { VoiceLanguage = id; Save(); }
    public static void SetLanguage(Language.Tongue tongue) { Language.Use(tongue); Save(); }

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
        bool there = file.Load(Path) == Error.Ok;
        // The first time in the language of the computer, if the game has all of it. Development only: --language=ar.
        string wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--language="))?[11..] ?? file.GetValue("language", "texts", Language.Find(OS.GetLocaleLanguage()) is { Complete: true } own ? own.Id : "en").AsString();
        VoiceLanguage = file.GetValue("language", "voices", "").AsString();
        Language.Use(Language.Find(wanted) is { } tongue && Language.HasTexts(tongue) ? tongue : Language.All[0]);
        if (there)
        {
            for (int i = 0; i < _volume.Length; i++)
            {
                float saved = file.GetValue("volume", Volumes[i].Bus, _volume[i]).AsSingle();
                if (float.IsFinite(saved)) _volume[i] = Math.Clamp(saved, 0, 1);
            }
            for (int i = 0; i < _habit.Length; i++) _habit[i] = file.GetValue("controls", Habits[i].Key, _habit[i]).AsBool();
            for (int i = 0; i < _pace.Length; i++) if (file.GetValue("controls", Paces[i].Key, 1f).AsSingle() is var pace && float.IsFinite(pace)) _pace[i] = Math.Clamp(pace, 0.5f, 2);
            if (file.GetValue("gameplay", "speed", 1.0).AsDouble() is var speed && Battle.Speeds.Contains(speed)) GameSpeed = speed;
            if (Enum.TryParse(file.GetValue("gameplay", "stance", "").AsString(), out Stance stance) && Stances.Any(s => s.Stance == stance)) NewStance = stance;
            if (file.GetValue("gameplay", "at_once", 1).AsInt32() is var count && Makes.Any(m => m.Count == count)) AtOnce = count;
            if (Enum.TryParse(file.GetValue("gameplay", "record", "").AsString(), out Recording recording) && Enum.IsDefined(recording)) Recording = recording;
            if (Enum.TryParse(file.GetValue("gameplay", "commanders", "").AsString(), out CommanderTalk talk) && Enum.IsDefined(talk)) CommanderTalk = talk;
            // Saved by name, so that a later version can still move them a little.
            (Zoom, Tilt, Turn) = (Named("zoom", Zooms, Zoom), Named("tilt", Tilts, Tilt), Named("turn", Turns, Turn));
            float Named(string key, (string Name, float Value)[] choices, float first) => Array.FindIndex(choices, c => c.Name == file.GetValue("gameplay", key, "").AsString()) is >= 0 and var n ? choices[n].Value : first;
            Keys.Read(file);
            for (int i = 0; i < _on.Length; i++) _on[i] = file.GetValue("sound", Switches[i].Key, _on[i]).AsBool();
            AnnouncerSaysAll = file.GetValue("sound", "announcer_words", AnnouncerWords[0]).AsString() != AnnouncerWords[1];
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
        AnnouncerSaysAll = true;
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
        file.SetValue("sound", "announcer_words", AnnouncerWords[AnnouncerSaysAll ? 0 : 1]);
        for (int i = 0; i < _habit.Length; i++) file.SetValue("controls", Habits[i].Key, _habit[i]);
        for (int i = 0; i < _pace.Length; i++) file.SetValue("controls", Paces[i].Key, _pace[i]);
        file.SetValue("gameplay", "speed", GameSpeed);
        file.SetValue("gameplay", "stance", NewStance.ToString());
        file.SetValue("gameplay", "at_once", AtOnce);
        file.SetValue("gameplay", "record", Recording.ToString());
        file.SetValue("gameplay", "commanders", CommanderTalk.ToString());
        file.SetValue("gameplay", "zoom", Zooms.First(z => z.Value == Zoom).Name);
        file.SetValue("gameplay", "tilt", Tilts.First(t => t.Value == Tilt).Name);
        file.SetValue("gameplay", "turn", Turns.First(t => t.Value == Turn).Name);
        file.SetValue("language", "texts", Language.Now.Id);
        file.SetValue("language", "voices", VoiceLanguage);
        Keys.Write(file);
        if (file.Save(Path) != Error.Ok) GD.PushWarning("The settings could not be saved.");
    }
}

/// <summary>What is done with a finished match. Quiet: it is saved, but the result does not speak of a new best.</summary>
public enum Recording { On, Quiet, Off }

/// <summary>How the enemy commanders speak. Text: the card comes without a voice.</summary>
public enum CommanderTalk { Voice, Text, Off }

public enum Habit { EdgeScroll, ZoomToMouse, LowView, HealthBars, Hints, BrightFlashes, PauseAway, AllAbilities, AutoSave, PlainSides }
