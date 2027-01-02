using System.Text.Json;
using System.Text.Json.Serialization;

namespace TidebreakWars.Rules;

/// <summary>A number that may differ from level to level. In the file: 4, or [3, 4, 5, 6] for Easy to Admiral.</summary>
[JsonConverter(typeof(ByLevelReader))]
public readonly record struct ByLevel(int Easy, int Medium, int Hard, int Admiral)
{
    public int At(BotLevel level) => level switch { BotLevel.Easy => Easy, BotLevel.Medium => Medium, BotLevel.Hard => Hard, _ => Admiral };

    private sealed class ByLevelReader : JsonConverter<ByLevel>
    {
        public override ByLevel Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number) return reader.GetInt32() is var all ? new(all, all, all, all) : default;
            int[] four = JsonSerializer.Deserialize<int[]>(ref reader, options)!;
            return four.Length == 4 ? new(four[0], four[1], four[2], four[3]) : throw new JsonException("A number for each level needs four of them");
        }

        public override void Write(Utf8JsonWriter writer, ByLevel value, JsonSerializerOptions options) => throw new NotSupportedException();
    }
}

/// <summary>Somebody who takes part in a mission. The first one is the player.</summary>
/// <param name="Base">He starts with a base. Without one he only has what the mission gives him, and nobody thinks for him but the mission.</param>
/// <param name="Most">His computer makes no more units than this, so that a partner helps and does not win alone.</param>
/// <param name="Level">How well his computer plays, 0 to 3. Left out: as the player chose.</param>
public sealed record MissionPlayer(byte Side, string? Country = null, string? Army = null, int? Start = null, int? Colour = null, bool Base = false, ByLevel? Level = null, ByLevel? Most = null);

/// <summary>What somebody says.</summary>
/// <param name="Who">The id of his country, or "nine" for the machine.</param>
/// <param name="Mood">For whoever records it: tools/sounds/voices/missions.py makes the list.</param>
public sealed record MissionLine(string Who, string Text, string Mood = "");

/// <summary>Units or buildings of one type that come together. "Tag" is a name to speak of them later; several groups can share one.</summary>
/// <param name="Order">What they do: see <see cref="Task"/>. Left out: they stand on guard.</param>
/// <param name="Legs">A building that stands in the sea.</param>
/// <param name="Health">In percent.</param>
/// <param name="Name">What they are called in this mission, when that is not the name of their type. It counts for all with the same tag.</param>
/// <param name="Asleep">A giant that sits there until somebody wakes it.</param>
/// <param name="Calm">They shoot at nobody.</param>
/// <param name="Least">They never have less than so many percent of their health: the story still needs them.</param>
/// <param name="Blind">They do not shoot while the weather is bad.</param>
/// <param name="Bold">They never look at the sea: it can catch them.</param>
/// <param name="Model">What they look like, when that is not their type: a model of game/assets/scenery. Rules know nothing of it.</param>
public sealed record MissionGroup(string Type, int Player, string At, ByLevel? Count = null, string Tag = "", MissionTask Order = MissionTask.Guard, string? To = null, bool Legs = false, ByLevel? Health = null, string? Name = null,
    bool Asleep = false, bool Calm = false, int Least = 0, bool Blind = false, bool Bold = false, string? Model = null);

/// <summary>Guard: stay. Move: go there and fight only on the way when shot at. Attack: go there, fight all on the way, and then hunt. Hold: the same, but stay there. Hunt: go for the nearest enemy, again and again. Inside: soldiers go into the house or wall nearest to To. Stand: stop where they are. Lamps: go to the last lamp in the list of things that burns. Serves: sells tea wherever most people stand still, whoever they are.</summary>
public enum MissionTask : byte { Guard, Move, Attack, Hold, Hunt, Inside, Stand, Lamps, Serves }

/// <summary>What the player has to do now. There is one on the screen at a time.</summary>
/// <param name="Text">A few words.</param>
/// <param name="At">The place with the mark, or the tag of who has it.</param>
/// <param name="Money">How much money it needs. Then the goal shows how far he is.</param>
/// <param name="Until">A phase of the sea: the goal shows how long it still takes to come.</param>
/// <param name="Seconds">Or so many seconds: the goal shows how many are left.</param>
/// <param name="Carry">The tag of what has to get there. Only for the pilot of the tests: the army goes first, and these follow.</param>
/// <param name="By">The tag of the transports that bring the army there, also only for the pilot. They go to Dock.</param>
/// <param name="Stay">A place that the pilot does not leave: a third of the army stays there.</param>
/// <param name="Hidden">The mark is only shown after so many seconds: the player has to look for the place.</param>
/// <param name="Who">The goal shows how many with this tag are at At, and Need how many it wants there.</param>
/// <param name="Storm">Only for the pilot: it goes on only while the weather is bad.</param>
/// <param name="Fell">The goal shows how many of this tag are gone, of Need.</param>
/// <param name="Counts">The goal shows this number, of Need. Of is as in a question.</param>
/// <param name="Lures">Only for the pilot: soldiers stand still at the mark, so that whoever has this tag comes there. The others follow him.</param>
/// <param name="Choice">The player has to decide where to go: no mark, and the pilot knows it.</param>
/// <param name="Runs">Only for the pilot: nobody stops to fight on the way.</param>
/// <param name="There">Who is counted is counted at this place, and the mark stands at At.</param>
/// <param name="Escort">Only for the pilot: most of the army stays with whoever has this tag, and only a few go to the mark.</param>
public sealed record MissionGoal(string Id, string Text, string? At = null, ByLevel? Money = null, TidePhase? Until = null, ByLevel? Seconds = null, string? Carry = null, string? By = null, string? Dock = null, string? Stay = null, ByLevel? Hidden = null,
    string? Who = null, ByLevel? Need = null, bool Storm = false, string? Escort = null, string? Fell = null,
    MissionCount? Counts = null, string? Of = null, string? Lures = null, bool Choice = false, string? There = null, bool Runs = false);

/// <summary>Something that has to be so. One question for each entry: the first of Near, Alive, Vent, Place, Tide, Money, After, Not that is there says which.</summary>
/// <param name="Near">So many of Who are within a place, or within Reach m of the first one who has this tag.</param>
/// <param name="Out">Whoever still sits in a boat or an aircraft does not count.</param>
/// <param name="Alive">So many of these are there: a tag, or as Who.</param>
/// <param name="Who">"own", "ours" (with allies), "theirs", or a tag.</param>
/// <param name="Type">Only units or buildings of this type.</param>
/// <param name="Vent">The vent nearest to a place belongs to Side.</param>
/// <param name="Place">The place to capture nearest to a place belongs to Side.</param>
/// <param name="Money">The player has so much.</param>
/// <param name="After">An event has happened, at least Seconds ago.</param>
/// <param name="Not">An event has not happened.</param>
/// <param name="Opened">So many parcels are open.</param>
/// <param name="Isle">The walking island does this now.</param>
/// <param name="Ahead">There are at least Least more of this tag than of Of.</param>
/// <param name="Counts">Something that is counted is at Least or at Most so much: see MissionCount. Of is the tag or the event that it asks for.</param>
public sealed record MissionQuestion(string? Near = null, string? Alive = null, string Who = "own", string? Type = null, int? Least = null, int? Most = null, string? Vent = null, string? Place = null, int Side = 0,
    TidePhase? Tide = null, ByLevel? Money = null, string? After = null, string? Not = null, ByLevel? Seconds = null, int? Opened = null, int Reach = 0, MissionCount? Counts = null, string? Of = null, IsleState? Isle = null, bool Out = false, string? Ahead = null);

/// <summary>Something that happens. One thing for each entry.</summary>
/// <param name="Say">Who speaks: Text are his words, Mood how he says them.</param>
/// <param name="Goal">This is the goal now.</param>
/// <param name="Done">This goal is reached.</param>
/// <param name="Send">Units come.</param>
/// <param name="Mines">Mines of Player lie on the line from this place to To.</param>
/// <param name="Sea">They wait for ships.</param>
/// <param name="Calm">The sea stands still for so many seconds. 0: it goes on.</param>
/// <param name="Skip">The high or low water that is now is so many seconds shorter.</param>
/// <param name="Order">A tag that gets a new Task, with To for where.</param>
/// <param name="Join">All of these units (a tag, or "player:2") belong to Player from now on.</param>
/// <param name="Pay">The player pays so much.</param>
/// <param name="Give">Player gets so much money.</param>
/// <param name="Look">The player sees a place for Seconds.</param>
/// <param name="Ask">The computer of Player is asked to go to At, as with the key for allies.</param>
/// <param name="Take">The place to capture nearest to a place belongs to Player.</param>
/// <param name="Peace">The enemies of the mission stop, and nobody can lose any more: before the last words.</param>
/// <param name="Gone">Whoever has this tag is not there any more. With At only those who are at that place.</param>
/// <param name="Weather">It comes in WeatherComes seconds and lasts for Lasts.</param>
/// <param name="Wake">A giant that sleeps stands up.</param>
/// <param name="Sleep">A giant sits down and does nothing any more.</param>
/// <param name="Dark">The light of the giants that sleep is out, or it shines again.</param>
/// <param name="Morning">The night ends.</param>
/// <param name="Frail">Whoever had a Least can be lost from now on.</param>
/// <param name="Safe">Nobody can harm those of this tag any more who are at At.</param>
/// <param name="Fights">Whoever was Calm shoots from now on.</param>
/// <param name="Holds">These do not shoot any more, until Fights.</param>
/// <param name="Sits">The walking island sits down for good, and does no more harm.</param>
/// <param name="Dive">For the eye only: the camera goes under the sea and looks at this place, for Seconds. It has to be after Peace.</param>
/// <param name="Mirror">Player gets the same army that the player has made himself, so many percent of it: it comes at At and attacks To.</param>
/// <param name="End">"won", or "lost" with Text for why.</param>
/// <param name="For">In a mission for two: the goal is only for the first person (0) or for the second (1), and words are said to this one. Left out: both.</param>
public sealed record MissionDeed(string? Say = null, string? Text = null, string Mood = "", string? Goal = null, string? Done = null, MissionGroup? Send = null, string? Order = null, MissionTask Task = MissionTask.Attack, string? To = null,
    string? Join = null, int Player = 0, ByLevel? Pay = null, ByLevel? Give = null, string? Look = null, int Seconds = 0, bool Ask = false, string? At = null, string? Take = null, bool Peace = false, string? End = null, string? Mines = null, bool Sea = false, ByLevel? Calm = null, ByLevel? Skip = null, string? Gone = null,
    WeatherKind? Weather = null, ByLevel? Lasts = null, string? Wake = null, string? Sleep = null, bool? Dark = null, bool Morning = false, string? Frail = null, string? Fights = null, string? Safe = null, string? Holds = null, int? For = null, bool Sits = false, string? Dive = null, int Mirror = 0)
{
    /// <summary>Seconds from the order to the first gust: so long the sign beside the clock says it.</summary>
    public const int WeatherComes = 30;
}

/// <summary>Something that happens once all of When is so, and Wait seconds later.</summary>
/// <param name="Every">It happens again after so many seconds, as often as When is so.</param>
/// <param name="Times">How often at most.</param>
/// <param name="Until">An event after which it never happens any more.</param>
public sealed record MissionEvent(string Id, MissionDeed[] Do, MissionQuestion[]? When = null, ByLevel? Wait = null, ByLevel? Every = null, int Times = 1, string? Until = null);

/// <summary>A building of the story that only stands there: nobody shoots at it, and nobody drives through it.</summary>
/// <param name="Type">A building, or "parcel": a crate that lies there until somebody of the player's comes near, or that is carried, or "lever": while one of the player's stands beside it the sea moves, and otherwise it stands still, or "lamp": it burns while somebody stands beside it, or "chair": it belongs to the side that stood there last without the other one, or "door": it opens after Then.</param>
/// <param name="Then">After this event it wears the colour of the player. A lever moves the sea by itself from then on.</param>
/// <param name="On">The tag of who carries the parcel.</param>
public sealed record MissionThing(string Type, string? At = null, int Player = 0, string? Then = null, string? On = null)
{
    /// <summary>A crate on the ground, which can be opened.</summary>
    public bool Opens => Type == Parcel && On == null;
    public const string Parcel = "parcel", Lever = "lever", Lamp = "lamp", Chair = "chair", Door = "door";
    /// <summary>It has no walls, and no type in the tables.</summary>
    public bool IsSmall => Type is Parcel or Lever or Lamp or Chair or Door;
}

/// <summary>The place to capture nearest to a place cannot be taken before an event has happened.</summary>
public sealed record MissionLock(string Place, string Until);

/// <summary>Somebody sleeps at a place. Every so many shots that are fired or fall there light a window, and no window goes dark again.</summary>
/// <param name="Shots">How many for each window.</param>
/// <param name="Windows">With this one everybody is awake.</param>
public sealed record MissionQuiet(string Place, ByLevel Shots, int Windows = 5);

/// <summary>Within Reach m of whoever has this tag nobody shoots and nobody is hurt, on both sides.</summary>
/// <param name="Until">An event after which it is over.</param>
public sealed record MissionTruce(string Who, int Reach, string? Until = null);

/// <summary>The walking island of a mission. The place "isle" is the foot of its right ramp, wherever it is.</summary>
/// <param name="At">Where it sleeps at the start: deep sea.</param>
/// <param name="Harm">What its guns do, in percent of a usual match against it, and Money what it sends.</param>
public sealed record MissionIsle(string At, ByLevel Harm, ByLevel Money);

/// <summary>A mission: a file in data/missions. docs/missions.md describes it.</summary>
/// <param name="Campaign">The id of the campaign, and Number its place in it, from 1 on.</param>
/// <param name="Places">Names for places: x and y in m, and how far they go.</param>
/// <param name="Briefing">Three sentences before it begins.</param>
/// <param name="Minutes">How long it usually takes.</param>
/// <param name="Known">The ground can be seen from the start.</param>
/// <param name="SeaFrom">The second of the normal tide at which it begins: 0 low water, 150 the sea comes, 240 high water, 390 it leaves.</param>
/// <param name="Aim">A sharp battle: what has to be done, as a sign with a number.</param>
/// <param name="Stars">A sharp battle: what the second and the third star are for. The first is for winning.</param>
/// <param name="Look">Where the camera begins: x and y in m, and how far it sees. Left out: the first units of the player.</param>
/// <param name="Quiet">Somebody sleeps there.</param>
/// <param name="Truce">Nobody shoots near somebody.</param>
/// <param name="Isle">The walking island comes. It belongs to the last player.</param>
/// <param name="Of">A mission for two: the id of the one that it is made from. See MissionPlan.Two.cs.</param>
/// <param name="Friend">The player whom the second person leads, or 0.</param>
/// <param name="Parts">What each of the two does, in a few words for the table.</param>
/// <param name="Order">It was made by the game itself, from a number: docs/field-orders.md.</param>
/// <param name="Tight">It is laid out so closely that vehicles stand where they are sent, and do not find themselves room (Wit.Parks).</param>
/// <param name="Lasts">Minutes that two need on each level, for the table. Left out: Minutes.</param>
public sealed partial record MissionPlan(string Id, string Campaign, int Number, string Title, string Map, int Minutes, MissionLine[] Briefing, MissionPlayer[] Players, Dictionary<string, int[]> Places, MissionGoal[] Goals, MissionEvent[] Events,
    MissionGroup[]? Units = null, SeaSpeed Sea = SeaSpeed.Slow, DayChoice Hour = DayChoice.Day, WeatherChoice Weather = WeatherChoice.None, bool Known = true, bool Landmarks = false, ByLevel? Money = null, MassWeapons Weapons = MassWeapons.None, string[]? Forbidden = null, int Seed = 1, MissionLock? Lock = null, MissionThing[]? Things = null,
    int SeaFrom = 0, MissionAim? Aim = null, MissionStar[]? Stars = null, int[]? Look = null, string? Of = null, int Friend = 0, string[]? Parts = null, ByLevel? Lasts = null,
    MissionQuiet? Quiet = null, MissionTruce? Truce = null, MissionIsle? Isle = null, bool Tight = false, MissionOrder? Order = null)
{
    /// <summary>All missions, campaign by campaign and in their order.</summary>
    public static readonly MissionPlan[] All = [.. typeof(MissionPlan).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("missions/") && n.EndsWith(".json")).Order(StringComparer.Ordinal)
        .Select(n => Read(Catalogue.BuiltIn(n))).OrderBy(m => m.Campaign, StringComparer.Ordinal).ThenBy(m => m.Number)];

    /// <summary>The sharp battles, from easy to hard: docs/sharp-battles.md. They belong to no campaign.</summary>
    public static readonly MissionPlan[] Sharp = [.. typeof(MissionPlan).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("sharp/") && n.EndsWith(".json")).Select(n => Read(Catalogue.BuiltIn(n))).OrderBy(m => m.Number)];

    public bool IsSharp => Stars != null;

    public static MissionPlan Read(string text)
    {
        var options = new JsonSerializerOptions // made for each file: StateTests cannot look into a shared one
        {
            PropertyNameCaseInsensitive = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, ReadCommentHandling = JsonCommentHandling.Skip, Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        };
        MissionPlan plan = JsonSerializer.Deserialize<MissionPlan>(text, options)!;
        return Wrong(plan) is { } wrong ? throw new FormatException($"The mission {plan.Id}: {wrong}") : plan;
    }

    /// <summary>Missions that are not in the list: for tests.</summary>
    internal static readonly List<MissionPlan> Extra = [];

    public static MissionPlan? Find(string? id) => id == null ? null : FieldOrder.Is(id) ? FieldOrder.Find(id) : Named(id); // most matches are none, and ask in each tick
    private static MissionPlan? Named(string id) => All.FirstOrDefault(m => m.Id == id) ?? Sharp.FirstOrDefault(m => m.Id == id) ?? Two.FirstOrDefault(m => m.Id == id) ?? Extra.Find(m => m.Id == id);

    /// <summary>The next one of the campaign, or null after the last.</summary>
    public MissionPlan? Next => IsTwo ? Two.FirstOrDefault(m => m.Campaign == Campaign && m.Number > Number) : (IsSharp ? Sharp : All).FirstOrDefault(m => m.Campaign == Campaign && m.Number == Number + 1);

    /// <summary>Where the way leads after a victory: the next one, and after the last of a campaign the first of the next campaign. Null after the very last.</summary>
    public MissionPlan? Onward => Next ?? (IsTwo || IsSharp ? null : All.SkipWhile(m => m.Id != Id).Skip(1).FirstOrDefault());

    /// <summary>The match in which it is played.</summary>
    /// <param name="player">A computer in the place of the player, for tests. In a mission for two in the place of both.</param>
    public MatchSetup Setup(BotLevel level, BotLevel? player = null) => new((ulong)Seed,
        [.. Players.Select((p, n) => new PlayerSetup(p.Side, IsPerson(n) ? player : p.Level is { } own ? (BotLevel)own.At(level) : level, Country: p.Country, Army: p.Army == null ? null : Enum.Parse<Union>(p.Army, true), Start: p.Start, Colour: p.Colour))],
        StartMoney: Money?.At(level) ?? 0, MapKnown: Known, Map: Map, Mode: MatchMode.Bases, Forbidden: Forbidden, Weapons: Weapons, Sea: Sea, Landmarks: Landmarks, Weather: Weather, Hour: Hour, Mission: Id);

    /// <summary>All who stand there at the start or come later, in the order of the file.</summary>
    internal IEnumerable<MissionGroup> Groups => (Units ?? []).Concat(Events.SelectMany(e => e.Do).Select(d => d.Send).OfType<MissionGroup>());

    /// <summary>Its gold trucks carry the post: they have a name of their own.</summary>
    public bool HasPost => Groups.Any(g => g is { Type: "gold-runner", Name: not null });

    /// <summary>All lines of it with where they are said, in the order of the file.</summary>
    public IEnumerable<(string Name, MissionLine Line)> Lines
    {
        get
        {
            for (int n = 0; n < Briefing.Length; n++) yield return ($"m_{Id}_briefing{n}", Briefing[n]);
            foreach (MissionEvent e in Events)
                for (int n = 0; n < e.Do.Length; n++) if (e.Do[n] is { Say: { } who, Text: { } text } deed) yield return ($"m_{Id}_{e.Id}{n}", new(who, text, deed.Mood));
        }
    }

    /// <summary>The first mistake in a file, in words, or null. A name that is spelt wrongly must not wait for the player to find it.</summary>
    internal static string? Wrong(MissionPlan plan)
    {
        if (plan.Players.Length is < 2 or > World.MostPlayers) return "needs 2 to 8 players";
        if (plan.Players[0].Side != 0 || plan.Players.Any(p => p.Side > (plan.Order == null ? 1 : 2)) || plan.Players.All(p => p.Side == 0)) return "the player is on side 0, and there is a side 1";
        if (plan.Of != null && (plan.Friend <= 0 || plan.Friend >= plan.Players.Length || plan.Players[plan.Friend].Side != 0 || plan.Parts?.Length != 2)) return "a mission for two has a friend on side 0 and says what each does";
        if (plan.Order == null && plan.Briefing.Length != (plan.IsSharp ? 1 : 3)) return "a briefing has three sentences, and a sharp battle one";
        if (plan.IsSharp && (plan.Aim == null || plan.Stars!.Length != 2)) return "a sharp battle has an aim and two more stars";
        if (plan.Players.Where((p, n) => n > 0 && !p.Base && p.Country == null && p.Army == null).Any()) return "who has no country needs an army";
        if (!MapFile.Knows(plan.Map)) return $"there is no map '{plan.Map}'";
        foreach ((string name, int[] at) in plan.Places) if (at.Length != 3) return $"the place '{name}' needs x, y and how far it goes, in m";
        if (plan.Events.Select(e => e.Id).Concat(plan.Goals.Select(g => g.Id)).GroupBy(id => id).FirstOrDefault(g => g.Count() > 1) is { } twice) return $"two events or goals are called '{twice.Key}'";
        MissionGroup[] groups = [.. plan.Groups];
        var tags = groups.Select(g => g.Tag).Where(t => t != "").ToHashSet();
        bool Place(string? name) => name != null && plan.Places.ContainsKey(name);
        if (plan.Quiet != null && !Place(plan.Quiet.Place) || plan.Truce != null && !tags.Contains(plan.Truce.Who) || plan.Truce?.Until != null && plan.Events.All(e => e.Id != plan.Truce.Until)) return "somebody sleeps, or has peace around him, who is not there";
        if (plan.Isle != null && (!Place(plan.Isle.At) || !Place("isle") || plan.Players.SkipLast(1).Any(p => p.Side != 0) || plan.Players[^1].Side == 0 || plan.Players[^1].Base)) return "the walking island needs its place and 'isle', and it is the last player and the only one on side 1";
        bool Happens(string? id) => id == null || plan.Events.Any(e => e.Id == id);
        bool Who(string? name) => name is "own" or "ours" or "theirs" || plan.IsTwo && name is "first" or "second" || name != null && (tags.Contains(name) || name.StartsWith("player:") && int.TryParse(name.AsSpan(7), out int player) && player < plan.Players.Length);
        bool parcels = plan.Things?.Any(t => t.Opens) == true;
        foreach (MissionGroup g in groups)
        {
            if (Catalogue.Standard.Find(g.Type) < 0) return $"there is no unit '{g.Type}'";
            if (!Place(g.At) && !(g.At == "opened" && parcels) || g.To != null && !Place(g.To)) return $"a group of {g.Type} has no place '{g.At}' or '{g.To}'";
            if (g.Order is MissionTask.Move or MissionTask.Attack or MissionTask.Hold or MissionTask.Inside && g.To == null) return $"a group of {g.Type} has to go somewhere: To is missing";
            if ((uint)g.Player >= plan.Players.Length) return $"a group of {g.Type} belongs to nobody";
        }
        if (groups.Any(g => g.Asleep && !Catalogue.Standard[Catalogue.Standard.Find(g.Type)].IsGiant)) return "only a giant can be asleep";
        if (groups.Any(g => g.Name != null && g.Tag == "")) return "who has a name of his own needs a tag";
        foreach (MissionGoal goal in plan.Goals) if ((goal.Carry ?? goal.By) != null && !tags.Contains((goal.Carry ?? goal.By)!)) return $"the goal {goal.Id} carries '{goal.Carry ?? goal.By}', and nobody has that name";
        foreach (MissionGoal goal in plan.Goals) if (goal.Escort != null && !tags.Contains(goal.Escort)) return $"the goal {goal.Id} looks after '{goal.Escort}', and nobody has that name";
        foreach (MissionGoal goal in plan.Goals) if (goal.By != null && !Place(goal.Dock) || goal.Stay != null && !Place(goal.Stay)) return $"the goal {goal.Id} has no place for its transports, or for who stays";
        foreach (MissionGoal goal in plan.Goals) if (goal.Who != null && (!Who(goal.Who) || !Place(goal.There ?? goal.At) || goal.Need == null)) return $"the goal {goal.Id} counts '{goal.Who}', and does not say where or how many";
        foreach (MissionGoal goal in plan.Goals) if (goal.At != null && !Place(goal.At) && !(goal.At == "parcels" && parcels) && !(goal.At == "chairs" && plan.Things?.Any(t => t.Type == MissionThing.Chair) == true) && !tags.Contains(goal.At)) return $"the goal {goal.Id} is at '{goal.At}', and that is nowhere";
        foreach (MissionEvent e in plan.Events)
        {
            if (!Happens(e.Until)) return $"{e.Id} ends with '{e.Until}', which never happens";
            foreach (MissionQuestion q in e.When ?? [])
            {
                bool one = q.Near != null || q.Alive != null || q.Vent != null || q.Place != null || q.Tide != null || q.Money != null || q.After != null || q.Not != null || q.Opened != null && parcels || q.Counts != null || q.Isle != null && plan.Isle != null || q.Ahead != null;
                if (q.Ahead != null && (!tags.Contains(q.Ahead) || q.Of == null || !tags.Contains(q.Of))) return $"{e.Id} compares '{q.Ahead}' with '{q.Of}', and one of them is not there";
                if (!one) return $"{e.Id} asks for nothing";
                if (q.Near != null && !Place(q.Near) && !(tags.Contains(q.Near) && q.Reach > 0) || q.Vent != null && !Place(q.Vent) || q.Place != null && !Place(q.Place)) return $"{e.Id} asks about a place that is not there";
                if (!Who(q.Who) || q.Alive != null && !Who(q.Alive)) return $"{e.Id} asks about '{q.Alive ?? q.Who}', and nobody has that name";
                if (q.Counts == MissionCount.Chairs ? q.Of is not ("own" or "theirs") : q.Ahead != null ? false : q.Of != null ? q.Counts == null || !(q.Counts == MissionCount.Happened ? Happens(q.Of) : tags.Contains(q.Of)) : q.Counts is MissionCount.Left or MissionCount.Fell or MissionCount.Happened or MissionCount.Glasses) return $"{e.Id} counts '{q.Of}', and nobody has that name";
                if (!Happens(q.After) || !Happens(q.Not)) return $"{e.Id} waits for '{q.After ?? q.Not}', which never happens";
                if (q.Type != null && Catalogue.Standard.Find(q.Type) < 0) return $"there is no unit '{q.Type}'";
                if (((q.Near ?? q.Alive) != null || q.Counts != null) && q.Least == null && q.Most == null) return $"{e.Id} does not say how many: Least or Most";
            }
            foreach (MissionDeed d in e.Do)
            {
                if ((d.Goal ?? d.Done) is { } goal && plan.Goals.All(g => g.Id != goal)) return $"{e.Id} speaks of the goal '{goal}', which is not there";
                if (d.Say != null && d.Text == null || d.End == "lost" && d.Text == null) return $"{e.Id} has no words";
                if (d.End is not (null or "won" or "lost")) return $"{e.Id} ends with '{d.End}': won or lost";
                if (d.For is not null && (!plan.IsTwo || d.For is not (0 or 1) || d.Goal == null && d.Say == null)) return $"{e.Id} is for somebody who is not there";
                if (d.Mines != null && (!Place(d.Mines) || d.To == null)) return $"{e.Id} lays mines from '{d.Mines}' to '{d.To}', and that is no line";
                if (d.Dive != null && !Place(d.Dive) || (d.Look ?? d.Take ?? d.To) is { } place && !Place(place) || (d.Ask || d.Safe != null || d.Gone != null && d.At != null) && !Place(d.At)) return $"{e.Id} has a place that is not there";
                if ((d.Order ?? d.Join ?? d.Gone ?? d.Wake ?? d.Sleep ?? d.Frail ?? d.Fights ?? d.Safe ?? d.Holds) is { } who && !Who(who)) return $"{e.Id} speaks of '{who}', and nobody has that name";
                if (d.Order != null && d.Task is MissionTask.Move or MissionTask.Attack or MissionTask.Hold && d.Order != null && d.To == null) return $"{e.Id} sends '{d.Order}' nowhere";
                if (d.Weather != null && d.Lasts == null) return $"{e.Id} does not say how long the weather lasts";
                if (d.Mirror > 0 && (!Place(d.At) || d.To == null)) return $"{e.Id} sends the same army nowhere";
                if ((uint)d.Player >= plan.Players.Length) return $"{e.Id} speaks of a player who is not there";
            }
        }
        foreach (MissionGoal goal in plan.Goals) if (goal.Fell != null && (!tags.Contains(goal.Fell) || goal.Need == null)) return $"the goal {goal.Id} counts who is gone of '{goal.Fell}', and does not say how many";
        foreach (MissionGoal goal in plan.Goals) if (goal.Counts != null && goal.Need == null || goal.Lures != null && !tags.Contains(goal.Lures)) return $"the goal {goal.Id} counts something and does not say how many, or waits for nobody";
        foreach (MissionStar star in plan.Stars ?? [])
            if (star.Least == null == (star.Most == null) || star.Of != null && !(star.Count == MissionCount.Happened ? plan.Events.Any(e => e.Id == star.Of) : tags.Contains(star.Of)) || star.Count is MissionCount.Left or MissionCount.Happened && star.Of == null) return $"the star '{star.Text}' does not say what it wants";
        foreach (MissionThing thing in plan.Things ?? [])
            if (!thing.IsSmall && Catalogue.Standard.Find(thing.Type) < 0 || !(thing.On is { } on ? tags.Contains(on) : Place(thing.At)) || (uint)thing.Player >= plan.Players.Length || !Happens(thing.Then)) return $"a {thing.Type} stands at '{thing.At}' until '{thing.Then}', and one of these is not there";
        if (plan.Lock is { } shut && (!Place(shut.Place) || !Happens(shut.Until))) return "locks a place that is not there, or for ever";
        foreach (MissionEvent peace in plan.Events.Where(e => e.Do.Any(d => d.Peace)))
            if (!plan.Events.Any(e => e.Do.Any(d => d.End == "won") && (e == peace || (e.When ?? []).Any(q => q.After == peace.Id)))) return $"after {peace.Id} nothing happens but what comes after it, so it is never won";
        return plan.Events.Any(e => e.Do.Any(d => d.End == "won")) ? null : "nobody can win it";
    }
}
