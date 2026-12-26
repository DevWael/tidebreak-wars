using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Unit crews answer clicks and orders, and Harbour Control announces what matters. A crew never talks over itself, and
/// announcements wait for each other; one that waited too long is dropped, because old news is wrong news.
/// </summary>
public partial class Voices : Node
{
    private static readonly string[] Crews = ["tank", "hover", "ship", "infantry", "engineer", "pilot", "drone", "redfoot", "redtank", "redboat", "redpilot", "sub"];
    private static readonly (string Action, int Count)[] Actions = [("select", 5), ("move", 5), ("attack", 5), ("ability", 3), ("retreat", 3)];
    // The special unit of each country has a crew of its own. For its ability it says what the others say.
    private static readonly (string Action, int Count)[] CountryActions = [("select", 4), ("move", 3), ("attack", 3), ("retreat", 2)];
    /// <summary>Announcements: how many versions there are, and how many seconds must pass before the same one is said again.</summary>
    private static readonly Dictionary<string, (int Count, double Pause)> News = new()
    {
        ["welcome"] = (1, 0), ["flood_soon"] = (1, 0), ["ebb_soon"] = (1, 0), ["flood"] = (1, 0), ["ebb"] = (1, 0), ["vent_taken"] = (3, 4), ["vent_lost"] = (3, 4),
        ["attacked"] = (3, 25), ["capturing"] = (1, 15), ["captured"] = (1, 3), ["building_lost"] = (1, 8), ["air_raid"] = (1, 75), ["arrived"] = (2, 0), ["vehicles"] = (2, 0), ["tank_drowned"] = (2, 12), ["unit_lost"] = (2, 50), ["winning"] = (1, 999), ["losing"] = (1, 999), ["victory"] = (1, 0), ["defeat"] = (1, 0),
        ["power_built"] = (1, 0), ["enemy_power"] = (1, 0), ["power_ready"] = (1, 0), ["enemy_ready"] = (1, 0), ["strike_soon"] = (1, 30), ["launched"] = (1, 0), ["strike"] = (1, 0),
    };
    private static readonly string[] Urgent = ["flood_soon", "ebb_soon", "victory", "defeat", "strike", "launched"];
    private const double StaleAfter = 5;

    private readonly Dictionary<string, AudioStream[]> _lines = [];
    private readonly Dictionary<string, int> _lastPick = [];
    private readonly Dictionary<string, double> _lastNews = [];
    private readonly List<(string Name, double Asked)> _waiting = [];
    private readonly AudioStreamPlayer _crew = new() { Bus = "Voices", VolumeDb = -3 }, _control = new() { Bus = "Voices", VolumeDb = -3 };
    private double _clock, _crewStarted = -10;
    private string _crewSaid = "";

    /// <summary>How many lines were spoken, for the self-test.</summary>
    public int CrewLines { get; private set; }
    public int NewsLines { get; private set; }
    /// <summary>The announcer speaks, or is about to.</summary>
    public bool IsAnnouncing => _control.Playing || _waiting.Count > 0;
    /// <summary>What was asked to be announced so far, also when it waited too long, for the self-test.</summary>
    public List<string> Asked { get; } = [];

    public override void _Ready()
    {
        foreach (string crew in Crews)
            foreach ((string action, int count) in Actions) _lines[$"v_{crew}_{action}"] = [.. Enumerable.Range(0, count).Select(n => Sounds.Load($"v_{crew}_{action}{n}"))];
        foreach (Country country in Country.All)
            foreach ((string action, int count) in CountryActions) _lines[$"v_{country.Id}_{action}"] = [.. Enumerable.Range(0, count).Select(n => Sounds.Load($"v_{country.Id}_{action}{n}"))];
        foreach ((string name, (int count, _)) in News)
        {
            string file = name == "vehicles" ? "a_arrived" : "a_" + name;
            _lines["a_" + name] = count == 1 ? [Sounds.Load(file)] : [.. Enumerable.Range(0, count).Select(n => Sounds.Load($"{file}{n}"))];
        }
        // "New crews, ready for orders" fits everybody, "New vehicles have landed" only what drives.
        _lines["a_arrived"] = [_lines["a_arrived"][0]];
        AddChild(_crew);
        AddChild(_control);
    }

    /// <summary>Whose voice a type of unit has.</summary>
    public static string CrewOf(UnitType type) => type.Army == "soviet" && !type.IsDrone
        ? type.Mover switch { Mover.Foot => type.Repairs || type.Hacks > 0 ? "engineer" : "redfoot", Mover.Ship => "redboat", Mover.Air => "redpilot", _ => "redtank" }
        : type.Mover switch { Mover.Foot => type.Repairs || type.Hacks > 0 ? "engineer" : "infantry", Mover.Hover => "hover", Mover.Ship => type.Dives > 0 ? "sub" : "ship", Mover.Air => type.Jet ? "pilot" : "drone", _ => "tank" };

    /// <summary>The name of the lines that a type of unit speaks for an action.</summary>
    public static string SpeakerOf(UnitType type, string action) => $"v_{(Country.Find(type.Army) != null && CountryActions.Any(a => a.Action == action) ? type.Army : CrewOf(type))}_{action}";

    /// <summary>A crew answers. Fast clicking does not cut a crew off in the middle of a word, but a new kind of order may.</summary>
    public void Answer(UnitType type, string action)
    {
        if (!Settings.CrewsAnswer || type.IsBuilding) return; // buildings have no crew that answers
        string name = SpeakerOf(type, action);
        if (_crew.Playing && (name == _crewSaid || action == "select" || _clock - _crewStarted < 0.45)) return;
        _crewSaid = name;
        _crewStarted = _clock;
        _crew.Stream = Pick(name);
        _crew.Play();
        CrewLines++;
    }

    /// <summary>What the narrator says about units that have just come. A building that was placed is no arrival.</summary>
    public static string? ArrivalOf(UnitType[] came)
    {
        UnitType[] units = [.. came.Where(t => !t.IsBuilding)];
        return units.Length == 0 ? null : units.All(t => t.Mover is Mover.Tank or Mover.Hover) ? "vehicles" : "arrived";
    }

    public void Announce(string name)
    {
        Asked.Add(name);
        if (!Settings.AnnouncerSpeaks) return;
        double rest = News[name].Pause;
        if (_lastNews.TryGetValue(name, out double last) && _clock - last < rest || _waiting.Any(w => w.Name == name)) return;
        if (Urgent.Contains(name)) { _waiting.Clear(); _waiting.Add((name, _clock)); _control.Stop(); return; }
        _waiting.Add((name, _clock));
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        _waiting.RemoveAll(w => _clock - w.Asked > StaleAfter);
        if (_control.Playing || _waiting.Count == 0) return;
        string name = _waiting[0].Name;
        _waiting.RemoveAt(0);
        _lastNews[name] = _clock;
        _control.Stream = Pick("a_" + name);
        _control.Play();
        NewsLines++;
    }

    private AudioStream Pick(string name)
    {
        AudioStream[] lines = _lines[name];
        int pick = GD.RandRange(0, lines.Length - 1);
        if (_lastPick.TryGetValue(name, out int last) && pick == last) pick = (pick + 1) % lines.Length;
        _lastPick[name] = pick;
        return lines[pick];
    }
}
