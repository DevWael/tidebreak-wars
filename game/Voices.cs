using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Unit crews answer clicks and orders, and Harbour Control, the narrator, announces what matters with the voice of the
/// player's country. A crew never talks over itself. <see cref="Narrator"/> decides what is announced and when.
/// </summary>
public partial class Voices : Node
{
    private static readonly string[] Crews = ["tank", "hover", "ship", "infantry", "engineer", "pilot", "drone", "redfoot", "redtank", "redboat", "redpilot", "sub"];
    private static readonly (string Action, int Count)[] Actions = [("select", 5), ("move", 5), ("attack", 5), ("ability", 3), ("retreat", 3)];
    // The special unit of each country has a crew of its own. For its ability it says what the others say.
    private static readonly (string Action, int Count)[] CountryActions = [("select", 4), ("move", 3), ("attack", 3), ("retreat", 2)];
    private readonly Dictionary<string, (string File, AudioStream Sound)[]> _lines = [];
    private readonly Dictionary<string, int> _lastPick = [];
    private readonly AudioStreamPlayer _crew = new() { Bus = "Voices", VolumeDb = -3 }, _control = new() { Bus = "Voices", VolumeDb = -3 };
    private double _clock, _crewStarted = -10;
    private string _crewSaid = "";

    /// <summary>How many lines were spoken, for the self-test.</summary>
    public int CrewLines { get; private set; }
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
    private double _until;
    /// <summary>What was asked to be announced so far, also when it was dropped, and the files that were played with their second. For the tests.</summary>
    public List<string> Asked { get; } = [];
    public List<(double At, string Name, string File)> Said { get; } = [];

    /// <summary>Before the match begins: whose voice it is, and what was said already in a loaded one.</summary>
    public void Use(Narrator narrator, string country) => (Narrator, Country) = (narrator, country);

    private readonly Dictionary<string, (string File, AudioStream Sound)[]> _news = [];

    /// <summary>The files for an announcement: those of the country, else the old ones that fit everybody, else those of what comes nearest to it. Empty when nobody has recorded anything.</summary>
    public static string[] FilesFor(string country, Announcement what)
    {
        foreach (string prefix in country == "" ? (string[])["a_"] : [$"a_{country}_", "a_"])
        {
            string[] there = [.. what.Files.Select(f => prefix + f).Where(Exists)];
            if (there.Length > 0) return Language.Spoken(there);
            // The old files have no number when there is only one.
            if (prefix == "a_" && what.File == "" && Exists("a_" + what.Name)) return ["a_" + what.Name];
        }
        return what.Else == "" ? [] : FilesFor(country, Narrator.Of(what.Else));

        static bool Exists(string file) => ResourceLoader.Exists($"res://sounds/{file}.ogg");
    }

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
            foreach ((string action, int count) in Actions) _lines[$"v_{crew}_{action}"] = Of($"v_{crew}_{action}", count);
        foreach (Country country in Rules.Country.All)
            foreach ((string action, int count) in CountryActions) _lines[$"v_{country.Id}_{action}"] = Of($"v_{country.Id}_{action}", count);
        foreach (Announcement what in Narrator.All) _news[what.Name] = [.. FilesFor(Country, what).Select(f => (f, Sounds.Load(f)))];

        static (string, AudioStream)[] Of(string name, int count) => [.. Language.Spoken([.. Enumerable.Range(0, count).Select(n => name + n)]).Select(f => (f, Sounds.Load(f)))];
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
        : type.Mover switch { Mover.Foot => type.Repairs || type.Hacks > 0 ? "engineer" : "infantry", Mover.Hover => "hover", Mover.Ship => type.Dives > 0 ? "sub" : "ship", Mover.Air => type.Jet ? "pilot" : "drone", _ => "tank" };

    /// <summary>The name of the lines that a type of unit speaks for an action.</summary>
    public static string SpeakerOf(UnitType type, string action) => $"v_{(Rules.Country.Find(type.Army) != null && CountryActions.Any(a => a.Action == action) ? type.Army : CrewOf(type))}_{action}";

    /// <summary>A crew answers. Fast clicking does not cut a crew off in the middle of a word, but a new kind of order may.</summary>
    public void Answer(UnitType type, string action)
    {
        if (!Settings.CrewsAnswer || type.IsBuilding) return; // buildings have no crew that answers
        string name = SpeakerOf(type, action);
        if (_crew.Playing && (name == _crewSaid || action == "select" || _clock - _crewStarted < 0.45)) return;
        _crewSaid = name;
        _crewStarted = _clock;
        (string file, _crew.Stream) = Pick(name);
        _crew.Play();
        Write(file, _crew.Stream, false);
        CrewLines++;
    }

    /// <summary>What the narrator says about units that have just come. A building that was placed is no arrival.</summary>
    /// <param name="country">The country of the player: its special unit has words of its own.</param>
    public static string? ArrivalOf(UnitType[] came, string country = "")
    {
        UnitType[] units = [.. came.Where(t => !t.IsBuilding)];
        if (units.Length == 0) return null;
        if (country != "" && units.Any(t => t.Army == country)) return "special_ready";
        return units.All(t => t.Mover is Mover.Tank or Mover.Hover) ? "vehicles" : units.All(t => t.Mover == Mover.Ship) ? "arrived_ship" : units.All(t => t.Mover == Mover.Air) ? "arrived_air" : "arrived";
    }

    /// <summary>Whether somebody has recorded it, for this country or for all.</summary>
    public bool HasVoice(string name) => _news[name].Length > 0;

    public void Announce(string name)
    {
        Asked.Add(name);
        if (Settings.AnnouncerSpeaks && HasVoice(name)) Narrator.Ask(name);
    }

    /// <summary>A state that lasts, asked again and again: it is announced once when it begins.</summary>
    public void AnnounceWhile(string name, bool now) { if (Narrator.Begins(name, now)) Announce(name); }

    public override void _Process(double delta) => Follow(delta);

    internal void Follow(double delta)
    {
        _clock += delta;
        if (_language != Language.Voice.Id) LoadLines(); // the player has chosen another one in the settings
        Narrator.Few = !Settings.AnnouncerSaysAll;
        if (Narrator.Next(delta, IsSpeaking, CommanderSpeaks) is not { } what) return;
        (string File, AudioStream Sound)[] ways = _news[what.Name];
        (string file, AudioStream sound) = ways[Narrator.Way(what.Name, ways.Length)];
        Said.Add((Narrator.Memory.Clock, what.Name, file));
        if (Rehearses) { _until = _clock + sound.GetLength(); return; }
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
