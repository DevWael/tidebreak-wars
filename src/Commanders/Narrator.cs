namespace TidebreakWars.Commanders;

/// <summary>How much a word of the narrator matters. What stands higher goes first and is heard over what stands lower.</summary>
public enum Matter
{
    /// <summary>Nice to know. It is said into a longer silence, or not at all.</summary>
    Small,
    /// <summary>Worth a word, but not more than three in a minute.</summary>
    News,
    /// <summary>The answer to a click: at once, or not at all.</summary>
    Answer,
    /// <summary>The player has to act, or the match turns. It is always said, and an enemy commander stops for it.</summary>
    Grave,
    /// <summary>The sea turns in ten seconds. It cuts off everything below.</summary>
    Urgent,
    /// <summary>A strike, and the end.</summary>
    First,
}

/// <summary>One thing the narrator can say.</summary>
/// <param name="Name">What the game calls it. Its files are a_COUNTRY_NAME0.ogg, NAME1 and so on.</param>
/// <param name="Count">How many ways to say it there are.</param>
/// <param name="Pause">Seconds until it, or another one of its group, may be said again.</param>
/// <param name="Else">What is said instead where nobody has recorded this one.</param>
/// <param name="Group">Things that are the same news for the player share their pause.</param>
/// <param name="File">The name in the files, when it is another one, and the number of the first of them.</param>
public sealed record Announcement(string Name, int Count, Matter Matter, double Pause, string Else = "", string Group = "", string File = "", int First = 0)
{
    public string PauseKey => Group == "" ? Name : Group;
    /// <summary>"vent_taken0", "vent_taken1", "vent_taken2".</summary>
    public IEnumerable<string> Files => Enumerable.Range(First, Count).Select(n => (File == "" ? Name : File) + n);
}

/// <summary>What the narrator has said, in plain fields: it belongs into a saved match, so that nothing is told twice after loading.</summary>
public sealed class NarratorMemory
{
    /// <summary>Seconds of the player since the match began.</summary>
    public double Clock;
    /// <summary>For each thing or group: when it was said last.</summary>
    public Dictionary<string, double> Last = [];
    /// <summary>Which of its files was played last.</summary>
    public Dictionary<string, int> Way = [];
    /// <summary>When he spoke in the last minute. Answers to clicks do not count.</summary>
    public List<double> Lately = [];
    /// <summary>When he fell silent, and when he answered a click last.</summary>
    public double Quiet = -100, Answered = -100;
    /// <summary>States that were told and still last, such as "no free place for aircraft".</summary>
    public HashSet<string> Lasting = [];
}

/// <summary>
/// Decides what the narrator says, and when. It plays no sound: the game says what happens and whether somebody speaks, and
/// gets the next thing to say. So a test and a count over whole matches use the same rules as the game.
/// </summary>
public sealed class Narrator(NarratorMemory? memory = null)
{
    /// <summary>With so many lines in the last minute there is no room for more news, and for small things.</summary>
    public const int MostNews = 3, MostSmall = 2;
    /// <summary>Seconds of silence before news, before a small thing, and between two answers to clicks.</summary>
    public const double BeforeNews = 8, BeforeSmall = 15, BetweenAnswers = 4;

    private const double Once = 1e9;

    public static readonly IReadOnlyList<Announcement> All =
    [
        // The start and the end.
        new("welcome", 1, Matter.Grave, 0), new("start_search", 1, Matter.Grave, Once), new("start_vents", 1, Matter.Grave, Once), new("still_sea", 1, Matter.Grave, Once),
        new("winning", 1, Matter.Grave, Once), new("losing", 1, Matter.Grave, Once), new("victory", 1, Matter.First, 0), new("defeat", 1, Matter.First, 0),
        new("enemy_out", 1, Matter.Grave, 3), new("ally_out", 1, Matter.Grave, 3),
        // The sea.
        new("flood_soon", 1, Matter.Urgent, 0), new("ebb_soon", 1, Matter.Urgent, 0), new("flood", 1, Matter.News, 0), new("ebb", 1, Matter.News, 0),
        new("tide_risk", 1, Matter.Grave, 45), new("ship_risk", 1, Matter.Grave, 45), new("ice_risk", 1, Matter.Grave, 45, "tide_risk"), new("ice_ship_risk", 1, Matter.Grave, 45, "ship_risk"),
        new("ship_aground", 1, Matter.Grave, 60), new("tank_drowned", 2, Matter.News, 45, Group: "sunk"), new("ice_broken", 1, Matter.News, 45, "tank_drowned", "sunk"),
        new("sea_stopped", 1, Matter.News, 60), new("building_back", 1, Matter.Small, 60), new("bridge_down", 1, Matter.News, 15), new("bridge_up", 1, Matter.Small, 30),
        // The vents.
        new("vent_taken", 3, Matter.News, 30), new("vent_lost", 3, Matter.News, 30), new("vent_lost_unknown", 1, Matter.News, 60, "vent_lost"), new("vent_found", 1, Matter.News, 60), new("vent_threat", 1, Matter.News, 60),
        // The places to capture.
        new("place_taken", 1, Matter.News, 60), new("place_lost", 1, Matter.News, 60),
        // The fight.
        new("attacked", 3, Matter.News, 90), new("base_attacked", 2, Matter.Grave, 90, "attacked"), new("hq_danger", 1, Matter.Grave, 60), new("air_raid", 1, Matter.News, 150), new("submarine", 1, Matter.News, 180),
        new("unit_lost", 2, Matter.Small, 90, Group: "lost"), new("ship_lost", 1, Matter.Small, 90, "unit_lost", "lost"), new("air_lost", 1, Matter.Small, 90, "unit_lost", "lost"),
        new("building_lost", 1, Matter.Grave, 30), new("command_lost", 1, Matter.Grave, 0, "building_lost"), new("capturing", 1, Matter.Grave, 20), new("captured", 1, Matter.News, 5),
        new("hacked", 1, Matter.Grave, 30), new("hack_over", 1, Matter.News, 20), new("promoted", 1, Matter.Small, 90),
        // Gold, oil and base vehicles.
        new("truck_hit", 1, Matter.Small, 90), new("base_unfolded", 1, Matter.News, 20, "built"), new("oil_burns", 1, Matter.Grave, 30, "building_lost"),
        // Survival.
        new("wave_coming", 1, Matter.News, 60), new("great_wave", 1, Matter.Grave, 60, "wave_coming"), new("goal_reached", 1, Matter.First, 0, "victory"),
        // The base.
        new("arrived", 1, Matter.Small, 60, Group: "arrived"), new("vehicles", 1, Matter.Small, 60, Group: "arrived", File: "arrived", First: 1), new("arrived_ship", 1, Matter.Small, 60, "arrived", "arrived"), new("arrived_air", 1, Matter.Small, 60, "arrived", "arrived"),
        new("special_ready", 1, Matter.News, 120, "arrived"), new("ready", 2, Matter.News, 30), new("built", 2, Matter.Small, 60),
        new("low_power", 1, Matter.Grave, 60), new("power_back", 1, Matter.News, 60), new("no_money", 1, Matter.News, 240),
        new("map_full", 1, Matter.News, 90), new("no_pad", 1, Matter.News, 90), new("waits_ebb", 1, Matter.News, 90),
        // The great weapons.
        new("power_built", 1, Matter.Grave, 0), new("enemy_power", 1, Matter.Grave, 10), new("power_ready", 1, Matter.Grave, 0), new("enemy_ready", 1, Matter.Grave, 10), new("strike_soon", 1, Matter.Grave, 30),
        new("launched", 1, Matter.First, 0), new("strike", 1, Matter.First, 0), new("strike_stopped", 1, Matter.Grave, 0), new("our_strike_stopped", 1, Matter.Grave, 0),
        new("strike_hit", 1, Matter.Grave, 20), new("strike_over", 1, Matter.News, 20), new("power_held", 1, Matter.News, 60),
        // Answers to clicks and keys.
        new("build_start", 2, Matter.Small, 60, Group: "ordered"), new("unit_order", 1, Matter.Small, 60, Group: "ordered"), new("job_cancelled", 1, Matter.Answer, 20), new("sold", 1, Matter.Answer, 15), new("repair_start", 1, Matter.Answer, 30), new("no_damage", 1, Matter.Answer, 10),
        new("bad_place", 2, Matter.Answer, 6), new("place_blocked", 1, Matter.Answer, 6), new("place_far", 1, Matter.Answer, 6), new("place_vent", 1, Matter.Answer, 6), new("place_water", 1, Matter.Answer, 6), new("place_legs", 1, Matter.Answer, 6),
        new("needs_building", 1, Matter.Answer, 8), new("queue_full", 1, Matter.Answer, 15), new("only_one", 1, Matter.Answer, 15),
        new("no_weapon", 1, Matter.Answer, 15), new("power_wait", 1, Matter.Answer, 15), new("choose_target", 1, Matter.Answer, 20), new("bad_target", 1, Matter.Answer, 6), new("own_risk", 1, Matter.Answer, 20),
        new("paused", 1, Matter.Answer, 60), new("go", 1, Matter.Answer, 60), new("planning", 1, Matter.Answer, 60), new("planning_go", 1, Matter.Answer, 60),
    ];

    /// <summary>Files that are there and that nothing plays, each with the reason.</summary>
    public static readonly IReadOnlyDictionary<string, string> Unused = new Dictionary<string, string>();

    private static readonly Dictionary<string, Announcement> _byName = All.ToDictionary(a => a.Name);
    public static Announcement Of(string name) => _byName[name];

    public NarratorMemory Memory { get; } = memory ?? new();
    private readonly List<(Announcement What, double Asked)> _waiting = [];
    private Matter _speaks;

    /// <summary>He only says what is grave.</summary>
    public bool Few { get; set; }
    public bool Waits => _waiting.Count > 0;
    /// <summary>Something grave waits for an enemy commander to stop.</summary>
    public bool NeedsSilence { get; private set; }

    /// <summary>How long a thing may wait for its turn. Old news is wrong news.</summary>
    private static double Patience(Matter matter) => matter switch { Matter.Small => 0, Matter.Answer => 0.2, Matter.News => 2, Matter.Urgent => 4, _ => 6 };

    /// <summary>Something has happened. Returns whether it may still be said.</summary>
    public bool Ask(string name)
    {
        Announcement what = Of(name);
        if (Few && what.Matter < Matter.Grave || Rests(what) || _waiting.Exists(w => w.What.PauseKey == what.PauseKey)) return false;
        _waiting.Add((what, Memory.Clock));
        return true;
    }

    /// <summary>Something that lasts. It is told when it begins, and only again after it was over.</summary>
    public bool Begins(string name, bool now)
    {
        if (!now) { Memory.Lasting.Remove(name); return false; }
        return Memory.Lasting.Add(name);
    }

    private bool Rests(Announcement what) => Memory.Last.TryGetValue(what.PauseKey, out double last) && Memory.Clock - last < what.Pause;

    /// <summary>Time goes on.</summary>
    /// <param name="speaks">He is still speaking.</param>
    /// <param name="commander">An enemy commander speaks. The two never do at the same time.</param>
    /// <returns>What he has to say now, over what he was saying, or nothing.</returns>
    public Announcement? Next(double delta, bool speaks, bool commander)
    {
        NarratorMemory memory = Memory;
        memory.Clock += delta;
        double now = memory.Clock;
        NeedsSilence = false;
        if (speaks) memory.Quiet = now;
        memory.Lately.RemoveAll(t => now - t >= 60);
        // The gravest first, and of equal ones the oldest.
        int best = -1;
        for (int n = 0; n < _waiting.Count; n++) if (best < 0 || _waiting[n].What.Matter > _waiting[best].What.Matter) best = n;
        Announcement? said = null;
        if (best >= 0 && _waiting[best].What is var what && (!speaks || what.Matter >= Matter.Urgent && what.Matter > _speaks) && HasRoom(what.Matter, now))
        {
            if (commander) NeedsSilence = what.Matter >= Matter.Grave;
            else
            {
                said = what;
                _waiting.RemoveAt(best);
                if (what.Matter >= Matter.Urgent) _waiting.RemoveAll(w => w.What.Matter < Matter.Grave);
                if (what.Matter == Matter.First && what.Name is "victory" or "defeat") _waiting.Clear();
            }
        }
        _waiting.RemoveAll(w => now - w.Asked >= Patience(w.What.Matter));
        if (said == null) return null;
        _speaks = said.Matter;
        memory.Last[said.PauseKey] = now;
        memory.Quiet = now;
        if (said.Matter == Matter.Answer) memory.Answered = now; else memory.Lately.Add(now);
        return said;
    }

    private bool HasRoom(Matter matter, double now) => matter switch
    {
        Matter.Small => now - Memory.Quiet >= BeforeSmall && Memory.Lately.Count < MostSmall,
        Matter.News => now - Memory.Quiet >= BeforeNews && Memory.Lately.Count < MostNews,
        Matter.Answer => now - Memory.Answered >= BetweenAnswers,
        _ => true,
    };

    /// <summary>Which of several ways to say it: one after the other, so the same one never comes twice.</summary>
    public int Way(string name, int count)
    {
        int way = Memory.Way.TryGetValue(name, out int last) ? (last + 1) % count : 0;
        return Memory.Way[name] = way;
    }

    /// <summary>Whether a memory that came out of a file can be used.</summary>
    public static bool Fits(NarratorMemory? memory) => memory is { Last: not null, Way: not null, Lately: not null, Lasting: not null } && double.IsFinite(memory.Clock) && double.IsFinite(memory.Quiet) && double.IsFinite(memory.Answered)
        && memory.Last.Values.All(double.IsFinite) && memory.Lately.All(double.IsFinite) && memory.Way.Values.All(w => w is >= 0 and < 100);
}
