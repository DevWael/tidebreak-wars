using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The player's choices for sound, controls and keys. They are kept in settings.cfg in the game's user data folder and apply at once.</summary>
public static class Settings
{
    /// <summary>What each slider is called, the sound channel it moves, and how loud it is at first.</summary>
    public static readonly (string Name, string Bus, float First)[] Volumes =
        [(N("All sound"), "Master", 1), (N("Music"), "Music", 0.6f), (N("Battle effects"), "Effects", 0.9f), (N("Voices"), "Voices", 1), (N("Sea, wind and engines"), "Ambience", 0.8f), (N("Enemy commanders"), "Commanders", 1)]; // no text

    /// <summary>What each switch is called, the key it is saved under, and whether it is on at first.</summary>
    public static readonly (string Name, string Key, bool First)[] Switches =
        [(N("Units answer"), "crews", true), (N("Announcer speaks"), "announcer", true), (N("Silent in the background"), "background", false)];

    /// <summary>How the view and the match behave: name, key, explanation and whether it is on at first. In the order of <see cref="Habit"/>: first those of the view, on the page Controls, then those of the page Gameplay.</summary>
    public static readonly (string Name, string Key, string Note, bool First)[] Habits =
    [
        (N("Scroll at the edge of the screen"), "edge", N("The view moves when the mouse is there."), true),
        (N("Zoom towards the mouse"), "zoom_to_mouse", N("Off: towards the middle of the screen."), true),
        (N("Low camera when near"), "low_view", "", true),
        (N("Health bars on all units"), "health_bars", "", false),
        (N("Hints in the match"), "hints", N("Only until your first tank."), true),
        (N("Bright flashes"), "bright_flashes", N("White screen at a nuclear blast."), true),
        (N("Pause in the background"), "pause_away", N("The match waits until you come back."), false),
        (N("Automatic abilities"), "all_abilities", N("For new units."), false),
        (N("Automatic save every 3 minutes"), "auto_save", N("The newest five are kept."), true),
        (N("Me blue, allies green, enemies red"), "plain_sides", N("Instead of the chosen colours."), false),
        (N("Automatic repairs"), "go_home", N("Hurt units drive home. For new units."), false),
        (N("Camera shake"), "camera_shake", "", true),
        (N("Start and end scenes"), "scenes", "", true),
    ];
    /// <summary>What can be faster or slower, from half to double.</summary>
    public static readonly (string Name, string Key)[] Paces = [(N("Scroll speed"), "scroll_speed"), (N("Zoom speed"), "zoom_speed")];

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

    /// <summary>The first habit on the pages Gameplay and View.</summary>
    public const Habit FirstOfPlay = Habit.HealthBars;
    /// <summary>How fast a new match starts: one of <see cref="Battle.Speeds"/>.</summary>
    public static double GameSpeed { get; private set; } = 1;
    public static void SetGameSpeed(double speed) { GameSpeed = Battle.Speeds.MinBy(s => Math.Abs(s - speed)); Save(); }
    /// <summary>What new units of the player do when they have no orders.</summary>
    public static Stance NewStance { get; private set; } = Stance.Guard;
    /// <summary>The stances to choose from. Units that never shoot are no use as a habit.</summary>
    public static readonly (string Name, Stance Stance)[] Stances = [(N("Guard"), Stance.Guard), (N("Aggressive"), Stance.Aggressive), (N("Hold ground"), Stance.HoldGround)];
    public static void SetNewStance(Stance stance) { NewStance = stance; Save(); }

    /// <summary>What happens with a finished match: it is saved and the result says what is a new best, it is only saved, or nothing.</summary>
    public static readonly (string Name, Recording Recording)[] Recordings = [(N("With praise"), Recording.On), (N("No praise"), Recording.Quiet), (N("Off"), Recording.Off)];
    public static Recording Recording { get; private set; }
    public static void SetRecording(Recording recording) { Recording = recording; Save(); }

    /// <summary>How the enemy commanders speak to the player: as a card with a voice, only as a card, or not at all.</summary>
    public static readonly (string Name, CommanderTalk Talk)[] CommanderTalks = [(N("Voice and text"), CommanderTalk.Voice), (N("Text only"), CommanderTalk.Text), (N("Off"), CommanderTalk.Off)];
    public static CommanderTalk CommanderTalk { get; private set; }
    public static void SetCommanderTalk(CommanderTalk talk) { CommanderTalk = talk; Save(); }

    /// <summary>Whether the enemy commanders bring to a match what they know of the player: see RivalsScreen.</summary>
    /// <summary>The unit card shows all orders, and not only the few that everybody needs.</summary>
    public static bool AllOrders { get; private set; }
    public static void SetAllOrders(bool all) { AllOrders = all; Save(); }
    public static bool RivalsRemember { get; private set; } = true;
    public static void SetRivalsRemember(bool remember) { RivalsRemember = remember; Save(); }

    /// <summary>How much the announcer says: everything that is worth a word, or only what is grave.</summary>
    public static readonly string[] AnnouncerWords = [N("All"), N("Few")];
    public static bool AnnouncerSaysAll { get; private set; } = true;
    public static void SetAnnouncerSaysAll(bool all) { AnnouncerSaysAll = all; Save(); }

    /// <summary>How far away the view starts, in the numbers of Battle.Zoom, how steeply it looks down, and how far it is turned to the right, both in degrees.</summary>
    public static readonly (string Name, float Value)[] Zooms = [(N("Very near"), 100), (N("Near"), 150), (N("Normal"), Battle.NormalZoom), (N("Far"), 265), (N("Very far"), 330)];
    public static readonly (string Name, float Value)[] Tilts = [(N("Very low"), 40), (N("Low"), 47), (N("Normal"), Battle.NormalTilt), (N("Steep"), 62), (N("Very steep"), 70), (N("From above"), 80)];
    public static readonly (string Name, float Value)[] Turns = [(N("Normal"), 0), (N("45° right"), 45), (N("90° right"), 90), (N("135° right"), 135), (N("Half round"), 180), (N("135° left"), -135), (N("90° left"), -90), (N("45° left"), -45)];
    /// <summary>What a tilt is called on the screen. The file has the name in <see cref="Tilts"/>.</summary>
    public static string NameOfTilt(string name) => name == "Low" ? T("Low", "camera") : Shown(name); // no text
    public static float Zoom { get; private set; } = Battle.NormalZoom;
    public static float Tilt { get; private set; } = Battle.NormalTilt;
    public static float Turn { get; private set; }
    public static void SetTurn(float turn) { Turn = turn; Save(); }
    /// <summary>How many things each building of the player makes at the same time.</summary>
    public static readonly (string Name, int Count)[] Makes = [(N("One at a time"), 1), (N("Two at once"), 2), (N("Three at once"), 3), (N("All at once"), Match.LongestQueue)];
    public static int AtOnce { get; private set; } = 1;
    public static void SetAtOnce(int count) { AtOnce = count; Save(); }
    public static void SetZoom(float zoom) { Zoom = zoom; Save(); }
    public static void SetTilt(float tilt) { Tilt = tilt; Save(); }

    /// <summary>What stands on the page View, and not on the page Gameplay.</summary>
    private static readonly Habit[] _looks = [Habit.PlainSides, Habit.HealthBars, Habit.Hints, Habit.BrightFlashes, Habit.CameraShake, Habit.Scenes];

    public static void ResetView()
    {
        foreach (Habit habit in _looks) _habit[(int)habit] = Habits[(int)habit].First;
        (Zoom, Tilt, Turn) = (Battle.NormalZoom, Battle.NormalTilt, 0);
        Save();
    }

    public static void ResetGameplay()
    {
        for (int i = (int)FirstOfPlay; i < _habit.Length; i++) if (!_looks.Contains((Habit)i)) _habit[i] = Habits[i].First;
        MatchChoice.SetSea(MatchChoice.UsualSea);
        (GameSpeed, NewStance, AtOnce, Recording, CommanderTalk) = (1, Stance.Guard, 1, Recording.On, CommanderTalk.Voice);
        (RivalsRemember, AllOrders) = (true, false);
        Save();
    }

    /// <summary>Only what stands on the page General of the controls.</summary>
    public static void ResetScrolling()
    {
        for (int i = 0; i < (int)FirstOfPlay; i++) _habit[i] = Habits[i].First;
        Array.Fill(_pace, 1);
        Save();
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
        bool there = file.LoadWhole(Path);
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
            AllOrders = file.GetValue("gameplay", "all_orders", false).AsBool();
            RivalsRemember = file.GetValue("gameplay", "rivals_remember", true).AsBool();
            // Saved by name, so that a later version can still move them a little.
            (Zoom, Tilt, Turn) = (Named("zoom", Zooms, Zoom), Named("tilt", Tilts, Tilt), Named("turn", Turns, Turn));
            float Named(string key, (string Name, float Value)[] choices, float first) => Array.FindIndex(choices, c => c.Name == file.GetValue("gameplay", key, "").AsString()) is >= 0 and var n ? choices[n].Value : first;
            Keys.Read(file);
            MouseWays.Read(file);
            Pad.Read(file);
            for (int i = 0; i < _on.Length; i++) _on[i] = file.GetValue("sound", Switches[i].Key, _on[i]).AsBool();
            AnnouncerSaysAll = file.GetValue("sound", "announcer_words", AnnouncerWords[0]).AsString() != AnnouncerWords[1];
        }
        for (int i = 0; i < _volume.Length; i++) Apply(i);
    }

    /// <summary>For the self-test: reads the file again, as after a new start of the game.</summary>
    internal static void Reread() { _loaded = false; Load(); }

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
        file.SetValue("gameplay", "all_orders", AllOrders);
        file.SetValue("gameplay", "rivals_remember", RivalsRemember);
        file.SetValue("gameplay", "zoom", Zooms.First(z => z.Value == Zoom).Name);
        file.SetValue("gameplay", "tilt", Tilts.First(t => t.Value == Tilt).Name);
        file.SetValue("gameplay", "turn", Turns.First(t => t.Value == Turn).Name);
        file.SetValue("language", "texts", Language.Now.Id);
        file.SetValue("language", "voices", VoiceLanguage);
        Keys.Write(file);
        MouseWays.Write(file);
        Pad.Write(file);
        if (!file.SaveWhole(Path)) GD.PushWarning("The settings could not be saved.");
    }
}

/// <summary>What is done with a finished match. Quiet: it is saved, but the result does not speak of a new best.</summary>
public enum Recording { On, Quiet, Off }

/// <summary>How the enemy commanders speak. Text: the card comes without a voice.</summary>
public enum CommanderTalk { Voice, Text, Off }

public enum Habit { EdgeScroll, ZoomToMouse, LowView, HealthBars, Hints, BrightFlashes, PauseAway, AllAbilities, AutoSave, PlainSides, GoHome, CameraShake, Scenes }
