namespace TidebreakWars.Rules;

/// <summary>One thing that is different in an order: what one has too much of, or what is missing.</summary>
internal enum Twist { None, NoTanks, Afloat, LongGuns, OneGiant, Night, Fog, Hunted, Stolen, FewBest }

/// <summary>A situation: a beginning, a turn in the middle, and an end that looks back at the beginning. There is a file for each.</summary>
internal abstract class Situation
{
    public static readonly Situation[] All = [new LastShip(), new WrongWay(), new ItSwims(), new RedLight(), new TwoVoices(), new TheTap(), new SevenTrucks(), new TowRope(), new BothAreRight(), new ThreeTenants(), new SameAccount(), new TheBailiff(), new LetHimSleep(), new TheTable()];

    public abstract string Id { get; }
    /// <summary>What may be different in it.</summary>
    public abstract Twist[] Twists { get; }
    /// <summary>It can be twice as long, with a slow sea.</summary>
    public virtual bool CanBeLong => false;
    /// <summary>Lays it on the coast of the draft. False: this coast has no ground for it.</summary>
    public abstract bool Lay(OrderDraft d);
}

/// <summary>An order while it is being made. The situations write into it: places, people, what happens when.</summary>
internal sealed class OrderDraft
{
    public readonly OrderCode Code;
    public readonly CoastGround Coast;
    public readonly Twist Twist;
    /// <summary>Countries: the one that the player leads, his friend, the enemy, and one more.</summary>
    public readonly string You, Pal, Foe, Third;
    /// <summary>The sea is twice as slow, and there are more enemies: twice as long.</summary>
    public readonly bool Long;
    public Random64 Dice;
    private readonly int _number;
    private readonly Situation _situation;

    public readonly Dictionary<string, int[]> Places = [];
    public readonly List<MissionGroup> Units = [];
    public readonly List<MissionGoal> Goals = [];
    public readonly List<MissionEvent> Events = [];
    public readonly List<MissionThing> Things = [];
    public readonly List<MissionPlayer> Players = [];
    public readonly List<string> Forbidden = [];
    public int SeaFrom, Money, Minutes = 10;
    /// <summary>The forts of the map can be held, and their guns shoot for whoever has them.</summary>
    public bool Forts;
    public MissionQuiet? Quiet;
    public MissionTruce? Truce;
    public DayChoice Hour = DayChoice.Day;
    public WeatherChoice Weather = WeatherChoice.None;
    public int[]? Look;
    /// <summary>In an order for two: what each does, and which goals are not those of the second.</summary>
    public string[]? Parts;

    public static readonly string[] Countries = ["usa", "france", "germany", "pakistan", "ukraine", "russia", "china", "egypt", "north-korea", "iran"];
    private static readonly string[] _nato = ["usa", "france", "germany", "pakistan", "ukraine"];
    public static bool IsNato(string country) => _nato.Contains(country);

    public OrderDraft(int number, OrderCode code, Situation situation, ref Random64 dice)
    {
        (_number, Code, _situation) = (number, code, situation);
        Coast = CoastGround.All[dice.Next(CoastGround.All.Length)];
        List<string> people = [.. Countries];
        string Take(ref Random64 d) { int n = d.Next(people.Count); string one = people[n]; people.RemoveAt(n); return one; }
        (You, Pal, Foe, Third) = (Take(ref dice), Take(ref dice), Take(ref dice), Take(ref dice));
        Twist = situation.Twists[dice.Next(situation.Twists.Length)];
        Long = dice.Next(5) < 2 && situation.CanBeLong;
        Hour = Twist == Twist.Night ? DayChoice.Night : (DayChoice)new[] { (int)DayChoice.Day, (int)DayChoice.Day, (int)DayChoice.Day, (int)DayChoice.Dusk }[dice.Next(4)];
        if (Twist == Twist.Fog) Weather = WeatherChoice.Often;
        Dice = dice;
        Players.Add(new(0, You, Colour: 1));
        Players.Add(new(0, Pal, Colour: 5));
        Players.Add(new(1, Foe, Colour: 0));
    }

    public int Roll(int limit) => Dice.Next(limit);
    public T Any<T>(IReadOnlyList<T> of) => of[Dice.Next(of.Count)];

    /// <summary>One of those that fit, by chance, or null.</summary>
    public T? Some<T>(IEnumerable<T> of) where T : class { T[] all = [.. of]; return all.Length == 0 ? null : all[Dice.Next(all.Length)]; }

    // ---- Places ----

    public void Put(string name, int x, int y, int reach) => Places[name] = [x, y, reach];
    public void Put(string name, Spot spot, int reach = 0) => Put(name, spot.X, spot.Y, reach > 0 ? reach : Math.Clamp(spot.Room, 16, 30));
    public static double Far(Spot a, Spot b) => Math.Sqrt((a.X - b.X) * (double)(a.X - b.X) + (a.Y - b.Y) * (double)(a.Y - b.Y));

    /// <summary>Whether two places lie on different sides of a third one.</summary>
    public static bool Apart(Spot middle, Spot a, Spot b, double least = 0.3)
    {
        double ax = a.X - middle.X, ay = a.Y - middle.Y, bx = b.X - middle.X, by = b.Y - middle.Y;
        return (ax * bx + ay * by) / Math.Max(1, Math.Sqrt(ax * ax + ay * ay) * Math.Sqrt(bx * bx + by * by)) < least;
    }

    // ---- Armies ----

    private static readonly Dictionary<string, string> _own = new()
    {
        ["usa"] = "longhorn", ["france"] = "cuirassier", ["germany"] = "panther", ["pakistan"] = "indus", ["ukraine"] = "wagon-fort", ["russia"] = "icebreaker", ["china"] = "clay-guard", ["egypt"] = "sun-chariot", ["north-korea"] = "turtle", ["iran"] = "mirror-tank",
    };
    private static readonly Dictionary<string, string> _people = new()
    {
        ["usa"] = "exo-ranger", ["france"] = "blade-dancer", ["germany"] = "shield-bearer", ["pakistan"] = "summit-guard", ["ukraine"] = "wind-rider", ["russia"] = "frost-walker", ["china"] = "clay-guard", ["egypt"] = "volt-trooper", ["north-korea"] = "stoker", ["iran"] = "stoker",
    };

    /// <summary>A kind of unit in the army of a country.</summary>
    public static string Kind(string country, string role) => role switch
    {
        "own" => _own[country],
        "people" => _people[country],
        _ when IsNato(country) => role switch { "tank" => country == "germany" ? "panther" : "halberd", "rifles" => "riflemen", "rockets" => "missile-team", "engineer" => "engineers", "hover" => "skiff-lancer", "walker" => "strider", "guns" => country == "france" ? "gun-truck" : "refractor", "truck" => "gold-runner", "ferry" => "drawbridge", "giant" => "longhorn", "long" => "siege-mortar", "warship" => "lamplighter", _ => throw new ArgumentException(role) },
        _ => role switch { "tank" => "bulwark", "rifles" => "conscripts", "rockets" => "grenadiers", "engineer" => "sappers", "hover" => "mule", "walker" => "coil-crawler", "guns" => "thunderhead", "truck" => "gold-crawler", "ferry" => "oxcart", "giant" => "colossus", "long" => "siege-mortar", "warship" => "pike", _ => throw new ArgumentException(role) },
    };

    public static int Cost(string type) => Catalogue.Standard[Catalogue.Standard.Find(type)].Cost;

    // What an army is made of, in parts of its money.
    private static readonly (string Role, int Part)[] _mixed = [("tank", 46), ("rifles", 14), ("rockets", 16), ("own", 24)], _foot = [("rifles", 30), ("rockets", 36), ("people", 34)], _swift = [("hover", 62), ("own", 20), ("rifles", 18)],
        _afloat = [("hover", 100)], _long = [("guns", 62), ("rifles", 20), ("rockets", 18)], _heavy = [("tank", 70), ("own", 30)], _best = [("own", 70), ("people", 30)];

    /// <summary>Who comes for so much money: at least one of somebody.</summary>
    public static List<(string Type, int Count)> Army(string country, int money, (string Role, int Part)[] parts)
    {
        List<(string, int)> army = [];
        int over = 0;
        foreach ((string role, int part) in parts)
        {
            string type = Kind(country, role);
            int has = money * part / 100 + over, count = has / Cost(type);
            over = has - count * Cost(type);
            if (count > 0) army.Add((type, count));
        }
        if (army.Count == 0) army.Add((Kind(country, "rifles"), 1));
        return army;
    }

    /// <summary>The army of the player, as this order wants it.</summary>
    public void Own(string at, int money, string tag = "", bool engineers = true, string? country = null)
    {
        string whose = country ?? (Twist == Twist.Stolen ? Foe : You);
        // Who has less to choose from gets more of it.
        (string, int)[] parts = Twist switch { Twist.NoTanks => _foot, Twist.Afloat => _afloat, Twist.LongGuns => _long, Twist.FewBest => _best, _ => _mixed };
        int share = Twist switch { Twist.LongGuns => 125, Twist.NoTanks => 115, Twist.Stolen => 110, _ => 100 };
        if (Twist == Twist.OneGiant) { Units.Add(new("colossus", 0, at, Tag: tag)); money = money * 35 / 100; parts = _foot; }
        foreach ((string type, int count) in Army(whose, money * share / 100, parts)) Units.Add(new(type, 0, at, All(count), tag));
        if (engineers) Units.Add(new(Kind(whose, "engineer"), 0, at, All(2), tag));
    }

    public static ByLevel All(int n) => new(n, n, n, n);

    /// <summary>How strong the enemies are, in percent.</summary>
    public int Strength => 52 + Code.Hard * 9 + Code.Mood switch { 1 => 8, 3 => 24, _ => 0 };

    /// <summary>Enemies for so much money in the middle of all levels.</summary>
    public MissionDeed[] Foes(string at, int money, string to, string tag = "", MissionTask task = MissionTask.Attack, bool bold = false, int player = 2, bool swims = false, bool exact = false, (string, int)[]? parts = null)
    {
        string country = Players[player].Country!;
        parts ??= swims ? _afloat : Roll(4) switch { 0 => _foot, 1 => _heavy, 2 => _swift, _ => _mixed };
        if (Twist == Twist.Hunted && task == MissionTask.Attack) task = MissionTask.Hunt;
        return [.. Army(country, exact ? money : money * Strength / 100, parts).Select(a => new MissionDeed(Send: new(a.Type, player, at, All(a.Count), tag, task, task == MissionTask.Hunt ? null : to, Bold: bold)))];
    }

    /// <summary>Those who stand there from the start.</summary>
    public void Guards(string at, int money, string tag = "", int player = 2, bool calm = false, (string, int)[]? parts = null)
    {
        foreach ((string type, int count) in Army(Players[player].Country!, money * Strength / 100, parts ?? (Roll(2) == 0 ? _foot : _mixed))) Units.Add(new(type, player, at, All(count), tag, Calm: calm));
    }

    public static readonly (string, int)[] Foot = _foot, Mixed = _mixed, Swift = _swift, Heavy = _heavy;

    // ---- What happens ----

    public static MissionQuestion After(string id, int seconds = 0) => new(After: id, Seconds: seconds > 0 ? All(seconds) : null);
    public static MissionQuestion Not(string id) => new(Not: id);
    public static MissionQuestion Near(string place, int least = 1, string who = "own") => new(Near: place, Who: who, Least: least);
    public static MissionQuestion None(string place, string who = "own", int most = 0) => new(Near: place, Who: who, Most: most);
    public static MissionQuestion Left(string tag, int? least = null, int? most = null) => new(Alive: tag, Least: least, Most: most);
    public static MissionQuestion Sea(TidePhase phase) => new(Tide: phase);

    public void On(string id, MissionQuestion[] when, params MissionDeed[] does) => Events.Add(new(id, does, when));
    public void Later(string id, MissionQuestion[] when, int wait, params MissionDeed[] does) => Events.Add(new(id, does, when, All(wait)));
    public void Often(string id, MissionQuestion[] when, int every, int times, string? until, params MissionDeed[] does) => Events.Add(new(id, does, when, Every: All(every), Times: times, Until: until));

    /// <summary>Waves one after the other, each with other people, from the places in turn.</summary>
    public void Waves(string id, string after, int first, int every, int times, int money, string[] from, string to, string? until, int grows = 12, bool swims = false, int player = 2, MissionQuestion? also = null)
    {
        if (Long) times = times * 2;
        for (int n = 0; n < times; n++)
            Events.Add(new($"{id}{n}", Foes(from[n % from.Length], money * (100 + grows * n / (Long ? 2 : 1)) / 100, to, "raiders", player: player, swims: swims), also == null ? [After(after, first + n * every)] : [After(after, first + n * every), also], Until: until));
    }

    public MissionDeed Say(string who, string moment, string? situation = null)
    {
        OrderLine line = OrderWords.Pick(situation ?? _situation.Id, moment, who, ref Dice);
        return new(Say: who, Text: line.Text, Mood: line.Mood);
    }

    public string Words(string moment) => OrderWords.Pick(_situation.Id, moment, "", ref Dice).Text;

    public static MissionDeed Goal(string id) => new(Goal: id);
    public static MissionDeed Done(string id) => new(Done: id);
    public static MissionDeed Show(string place, int seconds) => new(Look: place, Seconds: seconds);

    public void Aim(MissionGoal goal) => Goals.Add(goal);

    /// <summary>The fight is over, then a few words, and it is won.</summary>
    public void End(MissionQuestion[] when, params MissionDeed[] words)
    {
        On("over", when, [.. Goals.Count > 0 ? (MissionDeed[])[Done(Goals[^1].Id)] : [], new(Peace: true), words[0]]);
        for (int n = 1; n < words.Length; n++) On($"last{n}", [After("over", n * 5)], words[n]);
        On("won", [After("over", words.Length * 5 + 1)], new MissionDeed(End: "won"));
    }

    public void Lost(string id, string moment, params MissionQuestion[] when) => Later(id, [.. when, Not("over")], 6, new MissionDeed(End: "lost", Text: Words(moment)));

    /// <summary>Whoever has hardly anybody left gets somebody: a mission cannot become impossible.</summary>
    public void Help(string at, int money, string until = "over")
    {
        int times = Code.Hard < 4 ? 3 : Code.Hard < 7 ? 2 : 1;
        List<(string, int)> army = Army(You, money, Twist == Twist.Afloat ? _afloat : _foot);
        Often("help", [Left("own", most: 3)], 50, times, until, [.. army.Select(a => new MissionDeed(Send: new(a.Item1, 0, at, All(a.Item2)))), Say(Pal, "help", "any")]);
    }

    // ---- The plan ----

    private static readonly Dictionary<Twist, (string Sign, string Words)> _special = new()
    {
        [Twist.NoTanks] = ("soldiers", "No tanks"), [Twist.Afloat] = ("waves", "Everything floats"), [Twist.LongGuns] = ("range", "Long guns, few guards"), [Twist.OneGiant] = ("heavy", "One giant tank"), [Twist.Night] = ("moon", "Night"),
        [Twist.Fog] = ("fog", "Bad weather"), [Twist.Hunted] = ("eye", "They find you everywhere"), [Twist.Stolen] = ("swap", "Their own tanks"), [Twist.FewBest] = ("star", "Few, but the best"),
    };
    public static IEnumerable<string> SpecialWords => _special.Values.Select(v => v.Words);

    /// <summary>What is different, when the situation itself is it.</summary>
    public (string Sign, string Words)? Special;

    public MissionPlan? Finish(bool two)
    {
        if (two && Parts == null) return null;
        (string sign, string words) = Special ?? (_special.TryGetValue(Twist, out (string, string) s) ? s : ("", ""));
        string mood = Code.Mood switch { 1 => "beaten", 2 => "won", 3 => "twice", _ => "first" };
        MissionDeed greets = Say(Foe, mood, "any"), asks = Say(Pal, "order");
        return new MissionPlan(FieldOrder.IdOf(_number, two), "orders", 0, Words("title"), Coast.Map, Long ? Minutes * 2 : Minutes, [new(Pal, asks.Text!, asks.Mood), new(Foe, greets.Text!, greets.Mood)], [.. Players], Places, [.. Goals], [.. Events], [.. Units],
            Sea: Long ? SeaSpeed.Slow : SeaSpeed.Normal, Hour: Hour, Weather: Weather, Landmarks: Forts, Money: Money > 0 ? All(Money) : null, Forbidden: Forbidden.Count > 0 ? [.. Forbidden] : null, Seed: Code.Seed + 1, Things: Things.Count > 0 ? [.. Things] : null, SeaFrom: SeaFrom, Look: Look, Quiet: Quiet, Truce: Truce,
            Friend: two ? 1 : 0, Of: two ? FieldOrder.IdOf(_number) : null, Parts: two ? Parts : null, Order: new(_number, _situation.Id, Code.Hard, Code.Mood, Code.Wear, sign, words, Foe, Pal, Coast.Number));
    }
}
