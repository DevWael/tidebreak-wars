using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Unit crews answer clicks and orders, and Harbour Control, the narrator, announces what matters with the voice of the
/// player's country. A crew never talks over him. <see cref="Narrator"/> decides what is announced and when.
/// </summary>
public partial class Voices : Node
{
    private static readonly string[] Crews = ["tank", "hover", "ship", "infantry", "engineer", "pilot", "drone", "redfoot", "redtank", "redboat", "redpilot", "sub"];
    private static readonly string[] Actions = ["select", "move", "attack", "ability", "retreat"]; // no text
    // The special unit of each country has a crew of its own. For its ability it says what the others say.
    private static readonly string[] CountryActions = ["select", "move", "attack", "retreat"]; // no text
    private readonly Dictionary<string, (string File, AudioStream Sound)[]> _lines = [];
    private readonly Dictionary<string, int> _lastPick = [];
    private readonly AudioStreamPlayer _crew = new() { Bus = "Voices", VolumeDb = -3 }, _control = new() { Bus = "Voices", VolumeDb = -3 }; // no text
    private double _clock, _crewStarted = -BetweenCrews;

    /// <summary>Seconds between two answers of crews. They answered every click, and that was the most repeated thing in the game.</summary>
    public const double BetweenCrews = 10;

    /// <summary>How many lines were spoken, for the self-test.</summary>
    public int CrewLines { get; private set; }
    public bool CrewSpeaks => _crew.Playing;
    public int NewsLines => Said.Count;
    /// <summary>The rules of the narrator, with what he has said in this match.</summary>
    public Narrator Narrator { get; private set; } = new();
    /// <summary>The country whose voice he has, or "" for the one voice of a match without countries.</summary>
    public string Country { get; private set; } = "";
    /// <summary>An enemy commander speaks. Then the narrator waits, or makes him stop.</summary>
    public bool CommanderSpeaks { get; set; }
    /// <summary>The narrator speaks, or is about to.</summary>
    public bool IsAnnouncing => IsSpeaking || Narrator.Waits;
    public bool IsSpeaking => Rehearses ? _clock < _until : _control.Playing;
    /// <summary>Development only: time runs faster than the sound, so the length of each line is counted instead.</summary>
    public bool Rehearses { get; set; }
    private double _until; // when he falls silent
    /// <summary>What was asked to be announced so far, also when it was dropped, and the files that were played with their second. For the tests.</summary>
    public List<string> Asked { get; } = [];
    public List<(double At, string Name, string File)> Said { get; } = [];

    /// <summary>Before the match begins: whose voice it is, and what was said already in a loaded one.</summary>
    public void Use(Narrator narrator, string country) => (Narrator, Country) = (narrator, country);

    private readonly Dictionary<string, (string File, AudioStream Sound)[]> _news = [];

    /// <summary>The files for an announcement, in the language of the voices: those of the country, else the old ones that fit everybody, else those of what comes nearest to it. Empty when nobody has recorded anything: then he is silent.</summary>
    public static string[] FilesFor(string country, Announcement what)
    {
        foreach (string prefix in country == "" ? (string[])["a_"] : [$"a_{country}_", "a_"])
        {
            string[] there = [.. what.Files.Select(f => prefix + f).Where(Exists)];
            if (there.Length > 0) return there;
            // The old files have no number when there is only one.
            if (prefix == "a_" && what.File == "" && Exists("a_" + what.Name)) return ["a_" + what.Name];
        }
        return what.Else == "" ? [] : FilesFor(country, Narrator.Of(what.Else));

        static bool Exists(string file) => Language.IsRecorded(file);
    }

    /// <summary>What a crew says instead when nobody has recorded any line for an action. It stays the same speaker and the same language.</summary>
    private static string[] InsteadOf(string action) => action switch { "select" => ["move"], "move" => ["select"], _ => ["move", "select"] }; // no text

    /// <summary>The files that a crew has for an action. Empty when it has none that would fit: then it is silent.</summary>
    public static string[] FilesFor(string crew, string action)
    {
        foreach (string way in (string[])[action, .. InsteadOf(action)])
        {
            string[] there = [.. Enumerable.Range(0, Most).Select(n => $"v_{crew}_{way}{n}").Where(Language.IsRecorded)];
            if (there.Length > 0) return there;
        }
        return [];
    }

    private const int Most = 5; // lines for one action

    /// <summary>A line of the announcer to hear how the voices sound, or null: that of the country, else that of any.</summary>
    public static string? Sample() => ((string[])[MatchChoice.Announcer, .. Rules.Country.All.Select(c => c.Id)]).SelectMany(c => FilesFor(c, Narrator.Of("vent_taken"))).FirstOrDefault();

    public override void _Ready()
    {
        LoadLines();
        AddChild(_crew);
        AddChild(_control);
    }

    private string _language = ""; // of the lines that are loaded

    private void LoadLines()
    {
        _language = Language.Voice.Id;
        foreach (string crew in Crews)
            foreach (string action in Actions) _lines[$"v_{crew}_{action}"] = Of(crew, action);
        foreach (Country country in Rules.Country.All)
            foreach (string action in CountryActions) _lines[$"v_{country.Id}_{action}"] = Of(country.Id, action);
        foreach (Announcement what in Narrator.All) _news[what.Name] = [.. FilesFor(Country, what).Select(f => (f, Sounds.Load(f)))];

        static (string, AudioStream)[] Of(string crew, string action) => [.. FilesFor(crew, action).Select(f => (f, Sounds.Load(f)))];
    }

    /// <summary>What was said last, in the language of the texts, when the voices speak another one: for <see cref="VoiceLine"/>. "Until" is in the time of <see cref="Clock"/>.</summary>
    public (string Text, bool Announcer, double Until) Written { get; private set; } = ("", false, -1);
    public double Clock => _clock;

    private void Write(string file, AudioStream sound, bool announcer)
    {
        if (!Language.WritesVoices || Language.Said(file) is not { } text) return;
        if (!announcer && Written.Announcer && _clock < Written.Until) return; // the announcer goes first
        Written = (text, announcer, _clock + sound.GetLength() + 1.2);
    }

    /// <summary>Whose voice a type of unit has.</summary>
    public static string CrewOf(UnitType type) => type.Army == "soviet" && !type.IsDrone
        ? type.Mover switch { Mover.Foot => type.Repairs || type.Hacks > 0 ? "engineer" : "redfoot", Mover.Ship => "redboat", Mover.Air => "redpilot", _ => "redtank" }
        : type.Role == Role.Vehicle ? type.Mover == Mover.Foot ? "drone" : "tank" // all of them drive on the ground; nobody sits in a guard of clay, so who leads it speaks
        : type.Mover switch { Mover.Foot => type.Repairs || type.Hacks > 0 ? "engineer" : "infantry", Mover.Hover => "hover", Mover.Ship => type.Dives > 0 ? "sub" : "ship", Mover.Air => type.Jet && !type.IsDrone || type.Role == Role.Flyer && !type.IsDrone ? "pilot" : "drone", _ => "tank" };

    /// <summary>The name of the lines that a type of unit speaks for an action.</summary>
    public static string SpeakerOf(UnitType type, string action) => $"v_{(Rules.Country.Find(type.Army) != null && CountryActions.Contains(action) ? type.Army : CrewOf(type))}_{action}";

    /// <summary>A crew answers, once in ten seconds at most and never while the narrator or a commander speaks. The sound of the click comes every time.</summary>
    public void Answer(UnitType type, string action)
    {
        if (!Settings.CrewsAnswer || type.IsBuilding) return; // buildings have no crew that answers
        if (_clock - _crewStarted < BetweenCrews || IsAnnouncing || CommanderSpeaks) return;
        string speaker = SpeakerOf(type, action);
        if (_lines[speaker].Length == 0) return;
        _crewStarted = _clock;
        (string file, _crew.Stream) = Pick(speaker);
        _crew.Play();
        Write(file, _crew.Stream, false);
        CrewLines++;
    }

    /// <summary>Whether somebody has recorded it, for this country or for all.</summary>
    public bool HasVoice(string name) => _news[name].Length > 0;

    /// <summary>Something has happened that he may tell. Returns whether he will: if not, a sound can do it.</summary>
    public bool Announce(string name)
    {
        Asked.Add(name);
        return Settings.AnnouncerSpeaks && HasVoice(name) && !(CommanderSpeaks && Narrator.Of(name).Matter < Matter.Grave) && Narrator.Ask(name);
    }

    /// <summary>A state that lasts, asked again and again: it is announced once when it begins.</summary>
    public void AnnounceWhile(string name, bool now) { if (Narrator.Begins(name, now)) Announce(name); }

    public override void _Process(double delta) => Follow(delta);

    internal void Follow(double delta)
    {
        _clock += delta;
        if (_language != Language.Voice.Id) LoadLines(); // the player has chosen another one in the settings
        Narrator.Few = !Settings.AnnouncerSaysAll;
        if (_crew.Playing && (IsSpeaking || CommanderSpeaks)) _crew.Stop();
        if (Narrator.Next(delta, IsSpeaking, CommanderSpeaks) is not { } what) return;
        (string File, AudioStream Sound)[] ways = _news[what.Name];
        if (ways.Length == 0) return; // the player has just chosen a language that does not have it
        (string file, AudioStream sound) = ways[Narrator.Way(what.Name, ways.Length)];
        Said.Add((Narrator.Memory.Clock, what.Name, file));
        if (Rehearses) { _until = _clock + sound.GetLength(); return; }
        _crew.Stop();
        _control.Stream = sound;
        _control.Play();
        Write(file, sound, true);
    }

    private (string File, AudioStream Sound) Pick(string name)
    {
        (string, AudioStream)[] lines = _lines[name];
        int pick = GD.RandRange(0, lines.Length - 1);
        if (_lastPick.TryGetValue(name, out int last) && pick == last) pick = (pick + 1) % lines.Length;
        _lastPick[name] = pick;
        return lines[pick];
    }
}
