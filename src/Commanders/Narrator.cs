namespace TidebreakWars.Commanders;

/// <summary>How much a word of the narrator matters. What stands higher goes first and is heard over what stands lower.</summary>
public enum Matter
{
    /// <summary>Nice to know. It is said into a longer silence, or not at all.</summary>
    Small,
    /// <summary>Worth a word, but not more than one in a minute.</summary>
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
    /// <summary>When he told news or something small in the last two minutes. Warnings and answers to clicks do not count.</summary>
    public List<double> Lately = [];
    /// <summary>When he fell silent, and when he answered a click last.</summary>
    public double Quiet = -100, Answered = -100;
    /// <summary>States that were told and still last, such as "a ship is aground".</summary>
    public HashSet<string> Lasting = [];
}

/// <summary>
/// Decides what the narrator says, and when. It plays no sound: the game says what happens and whether somebody speaks, and
/// gets the next thing to say. So a test and a count over whole matches use the same rules as the game.
/// </summary>
public sealed class Narrator(NarratorMemory? memory = null)
{
    /// <summary>Seconds after news or a small thing in which there is no room for more news, and for a small thing. Warnings are not counted: they always come.</summary>
    public const double PerNews = 60, PerSmall = 120;
    /// <summary>Seconds of silence before news, before a small thing, and between two answers to clicks.</summary>
    public const double BeforeNews = 20, BeforeSmall = 20, BetweenAnswers = 4;

    private const double Once = 1e9;

    public static readonly IReadOnlyList<Announcement> All =
    [
        // The start and the end.
        new("welcome", 1, Matter.Grave, 0),
        new("winning", 1, Matter.Grave, Once), new("losing", 1, Matter.Grave, Once), new("victory", 1, Matter.First, 0), new("defeat", 1, Matter.First, 0),
        // The sea.
        new("flood_soon", 1, Matter.Urgent, 0), new("ebb_soon", 1, Matter.Urgent, 0), new("flood", 1, Matter.News, 0), new("ebb", 1, Matter.News, 0),
        new("tide_risk", 1, Matter.Grave, 45), new("ship_risk", 1, Matter.Grave, 45), new("ice_risk", 1, Matter.Grave, 45, "tide_risk"), new("ice_ship_risk", 1, Matter.Grave, 45, "ship_risk"),
        new("ship_aground", 1, Matter.Grave, 60), new("tank_drowned", 1, Matter.News, 45, Group: "sunk"), new("ice_broken", 1, Matter.News, 45, "tank_drowned", "sunk"),
        new("sea_stopped", 1, Matter.News, Once), new("bridge_down", 1, Matter.News, 60), // the first of them: until the sea has gone, see Renew
        // The vents.
        new("vent_taken", 2, Matter.News, 60), new("vent_lost", 2, Matter.News, 60), new("vent_threat", 1, Matter.News, 120),
        // The fight.
        new("attacked", 1, Matter.News, 180), new("base_attacked", 1, Matter.Grave, 90, "attacked"), new("hq_danger", 1, Matter.Grave, 60), new("air_raid", 1, Matter.News, 240), new("submarine", 1, Matter.News, 240),
        new("unit_lost", 1, Matter.Small, 120, Group: "lost"), new("ship_lost", 1, Matter.Small, 120, "unit_lost", "lost"), new("air_lost", 1, Matter.Small, 120, "unit_lost", "lost"),
        new("building_lost", 1, Matter.Grave, 60), new("command_lost", 1, Matter.Grave, 0, "building_lost"), new("capturing", 1, Matter.Grave, 20), new("captured", 1, Matter.News, 5),
        new("hacked", 1, Matter.Grave, 30),
        // The base.
        new("special_ready", 1, Matter.News, Once), new("ready", 1, Matter.News, 30),
        new("low_power", 1, Matter.Grave, 120), new("no_money", 1, Matter.News, 240),
        // The great weapons.
        new("enemy_power", 1, Matter.Grave, 10), new("power_ready", 1, Matter.Grave, 0), new("enemy_ready", 1, Matter.Grave, 10),
        new("launched", 1, Matter.First, 0), new("strike", 1, Matter.First, 0), new("strike_stopped", 1, Matter.Grave, 0), new("our_strike_stopped", 1, Matter.Grave, 0),
        // Answers to clicks and keys.
        new("job_cancelled", 1, Matter.Answer, 20), new("sold", 1, Matter.Answer, 15), new("repair_start", 1, Matter.Answer, 30),
        new("bad_place", 1, Matter.Answer, 6), new("choose_target", 1, Matter.Answer, 20),
    ];

    /// <summary>
    /// Not used: files that are there and that nothing plays, each with the reason. The game said too much. To bring one back,
    /// take it out of here, give it a row above (or its row one more way to say it) and announce it where it happens.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Unused = new (string Files, string Why)[]
    {
        ("start_search0 start_vents0 still_sea0", "said in every match, and the hints and the clock show it"),
        ("tank_drowned1 vent_taken2 vent_lost2 attacked1 attacked2 base_attacked1 unit_lost1 ready1 bad_place1", "one way to say it is enough, and this one is longer or harder to understand"),
        ("vent_lost_unknown0", "nobody can do anything about it"), ("vent_found0", "the small map and a sound show it"),
        ("building_back0 bridge_up0 power_back0 hack_over0 promoted0", "good news that one sees, and a sound tells it"),
        ("arrived0 arrived1 arrived_ship0 arrived_air0 built0 built1 build_start0 build_start1 unit_order0", "the player has just ordered or placed it"),
        ("map_full0 no_pad0 waits_ebb0 power_held0", "the menu or the panel says why it waits"),
        ("power_built0 strike_soon0 strike_hit0 strike_over0", "the countdown and the strike are on the screen"),
        ("place_blocked0 place_far0 place_vent0 place_water0 place_legs0", "bad_place is enough: the reason stands beside the mouse"),
        ("needs_building0 queue_full0 only_one0 no_weapon0 power_wait0 bad_target0 no_damage0 own_risk0", "the screen says it, with a sound"),
        ("paused0 go0 planning0 planning_go0", "the player has just pressed the key"),
    }.SelectMany(row => row.Files.Split(' ').Select(file => (file, row.Why))).ToDictionary(f => f.file, f => f.Why);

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

    /// <summary>Something has happened. Returns whether he will say it. If not, the game may tell it with a sound.</summary>
    public bool Ask(string name)
    {
        Announcement what = Of(name);
        if (Few && what.Matter < Matter.Grave || Rests(what) || _waiting.Exists(w => w.What.PauseKey == what.PauseKey)) return false;
        if (what.Matter <= Matter.News && (!HasRoom(what.Matter, Memory.Clock) || _waiting.Exists(w => w.What.Matter >= what.Matter && w.What.Matter != Matter.Answer))) return false;
        _waiting.Add((what, Memory.Clock));
        return true;
    }

    /// <summary>Something that lasts. It is told when it begins, and only again after it was over.</summary>
    public bool Begins(string name, bool now)
    {
        if (!now) { Memory.Lasting.Remove(name); return false; }
        return Memory.Lasting.Add(name);
    }

    /// <summary>A new time has begun for it: from now on it may be said again.</summary>
    public void Renew(string name) => Memory.Last.Remove(Of(name).PauseKey);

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
        memory.Lately.RemoveAll(t => now - t >= PerSmall);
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
        if (said.Matter == Matter.Answer) memory.Answered = now; else if (said.Matter <= Matter.News) memory.Lately.Add(now);
        return said;
    }

    private bool HasRoom(Matter matter, double now) => matter switch
    {
        Matter.Small => now - Memory.Quiet >= BeforeSmall && !Memory.Lately.Exists(t => now - t < PerSmall),
        Matter.News => now - Memory.Quiet >= BeforeNews && !Memory.Lately.Exists(t => now - t < PerNews),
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
