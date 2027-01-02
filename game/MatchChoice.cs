using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player chose on the start screen. It is kept in match.cfg in the game's user data folder for the next time.</summary>
public static partial class MatchChoice
{
    /// <summary>In place of the enemy's country: chance picks one of the other union.</summary>
    public const string Any = "any";

    private const string Path = "user://match.cfg";
    private static bool _loaded;

    public static string Country { get; private set; } = "egypt";
    /// <summary>Whose announcer speaks where nobody has a country: that of the country that the player had last.</summary>
    public static string Announcer => Nation.Find(Country) != null ? Country : "usa";
    public static string Enemy => Lone?.Country ?? Other(_enemy);
    private static string _enemy = Any;
    /// <summary>With a base for each side, or for the vents with free units.</summary>
    public static bool Bases => _bases || Survival || Isle;
    private static bool _bases = true;
    /// <summary>The ground shows from the start, the enemy still does not.</summary>
    public static bool MapKnown { get; private set; }
    public static BotLevel Level => Lone?.Level ?? _level;
    private static BotLevel _level = BotLevel.Easy;
    public static MassWeapons Weapons { get; private set; } = MassWeapons.All;
    /// <summary>Nobody runs out of money, the computer included. Only a match with bases has money.</summary>
    public static bool UnlimitedMoney { get; private set; }
    /// <summary>Neutral places to capture. Only the large maps have them, in a match with bases.</summary>
    public static bool Places { get; private set; } = true;
    /// <summary>Whether gold and oil are in the next match: see Match.HasGold.</summary>
    public static bool HasGold => Bases && !UnlimitedMoney && Plan.Starts.Length > 2;
    /// <summary>Powers of commanders: points from battle, and two choices. Only a match with bases has them.</summary>
    public static bool Boons { get; private set; } = true;
    /// <summary>One walking fortress for each player who can pay it. Only a match with bases has them.</summary>
    public static bool Giants { get; private set; } = true;
    /// <summary>Wild land: once or twice in a match the land does something great. See docs/wild.md.</summary>
    public static bool Wild { get; private set; } = true;
    /// <summary>Whether the land of the map of the moment can do something great: it needs bases, and a match against others, not against waves.</summary>
    public static bool HasWild => Bases && !Survival && !Isle && WildPlan.IsThere(Map);
    public static bool HasPlaces => Bases && !Isle && Plan is { Practice: false, Starts.Length: > 2 };

    /// <summary>How fast the sea comes and goes. The rules know the normal tide first, but players found that too fast.</summary>
    public const SeaSpeed UsualSea = UsualMatch.Sea;
    public static SeaSpeed Sea { get => Isle ? SeaSpeed.Normal : _sea; private set => _sea = value; } // the island lives by a tide of its own
    private static SeaSpeed _sea = UsualSea;
    /// <summary>What he has chosen for the matches in which it can be chosen.</summary>
    public static SeaSpeed OwnSea => _sea;
    /// <summary>What each speed is called, and what to expect of it.</summary>
    public static readonly (SeaSpeed Speed, string Name, string About)[] Seas =
    [
        (SeaSpeed.Normal, N("Normal"), N("8 minutes")),
        (SeaSpeed.Slow, N("Slow"), N("16 minutes")),
        (SeaSpeed.VerySlow, N("Very slow"), N("32 minutes")),
        (SeaSpeed.LowWater, N("Low water, no tide"), ""),
        (SeaSpeed.HighWater, N("High water, no tide"), ""),
    ];
    /// <summary>How often fog, rain, snow or sand come. Which of them depends on the map.</summary>
    public static WeatherChoice Weather { get; private set; } = WeatherChoice.Sometimes;
    public static void SetWeather(WeatherChoice weather) { Weather = weather; Save(); }

    /// <summary>By day, at dusk, at night, or with the time going on.</summary>
    public static DayChoice Day { get; private set; } = DayChoice.Day;
    public static void SetDay(DayChoice day) { Day = day; Save(); }

    public static string NameOf(SeaSpeed speed) => Seas[(int)speed].Name;
    /// <summary>The levels of a computer, in the order of <see cref="BotLevel"/>. In English, as in the record: who shows one gives it to T.</summary>
    public static readonly string[] LevelNames = [N("Easy"), N("Medium"), N("Hard"), N("Admiral")];
    public static string NameOf(BotLevel level) => LevelNames[(int)level];

    /// <summary>For development pictures: --sea=LowWater and so on.</summary>
    public static SeaSpeed? SeaOption => Enum.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--sea="))?[6..], out SeaSpeed speed) ? speed : null;

    public static void SetSea(SeaSpeed speed) { Sea = speed; Save(); }
    public static void SetCountry(string id) { MakeRoom(id); Country = id; Save(); }
    /// <summary>Of the computer in a match of two.</summary>
    public static void SetEnemy(string id)
    {
        // The one that is left can stand in any row. It takes its place and its colour along to the first.
        if (Lone != null && Array.FindIndex(Seats, s => s.Level != null) is > 0 and var n && !Survival) (_seats[0], _seats[n]) = (_seats[n], _seats[0] with { Level = null, Start = null, Colour = null });
        else if (Lone != null && Survival) { int one = Array.FindIndex(Seats, s => s.Level != null); _seats[one] = _seats[one] with { Country = id }; }
        (_level, _enemy, _several) = (Level, id, _several && Survival);
        Save();
    }
    public static void SetBases(bool bases) { (_bases, Survival, Harbour, Isle) = (bases, false, false, false); Save(); }
    public static void SetMapKnown(bool known) { MapKnown = known; Save(); }
    /// <summary>For every computer that plays on this map.</summary>
    public static void SetLevel(BotLevel level)
    {
        _level = level;
        for (int n = 0; n < Room - 1; n++) if (_seats[n].Level != null) _seats[n] = _seats[n] with { Level = level };
        Save();
    }
    public static void SetWeapons(MassWeapons weapons) { Weapons = weapons; Save(); }
    /// <summary>All rules as they are for a new player.</summary>
    public static void SetUsualRules() { (Sea, Weather, Day, MapKnown, UnlimitedMoney, Weapons, Boons, Giants, Wild, Places) = (UsualSea, UsualMatch.Weather, UsualMatch.Hour, UsualMatch.MapKnown, UsualMatch.UnlimitedMoney, UsualMatch.Weapons, UsualMatch.Boons, UsualMatch.Giants, UsualMatch.Wild, UsualMatch.Places); Save(); }
    /// <summary>Whether nobody has changed a rule or chosen a start place. The countries, the coast and the level are no rules, and how fast the sea moves is a matter of taste.</summary>
    public static bool IsUsual => Sea <= SeaSpeed.VerySlow && (Weather, Day, MapKnown, UnlimitedMoney, Weapons, Boons, Giants, Wild, Places, Harbour, _start) == (UsualMatch.Weather, UsualMatch.Hour, UsualMatch.MapKnown, UsualMatch.UnlimitedMoney, UsualMatch.Weapons, UsualMatch.Boons, UsualMatch.Giants, UsualMatch.Wild, UsualMatch.Places, false, null) && Seats.All(s => s.Level == null || s.Start == null);
    public static void SetBoons(bool on) { Boons = on; Save(); }
    public static void SetGiants(bool on) { Giants = on; Save(); }
    public static void SetWild(bool on) { Wild = on; Save(); }
    public static void SetPlaces(bool on) { Places = on; Save(); }
    public static void SetUnlimitedMoney(bool unlimited) { UnlimitedMoney = unlimited; Save(); }

    /// <summary>All maps, also those that nobody can choose any more: the record, saved matches and tests know them. Every one works for both kinds of match.</summary>
    public static readonly MapPlan[] Maps = [.. MapFile.All.Where(m => !m.Practice)];
    /// <summary>The maps made by hand to choose from: the big ones, with room for more than two bases. A new coast comes on top: see OnCoast.</summary>
    public static readonly MapPlan[] Open = [.. Maps.Where(m => m.Starts.Length > 2)];
    /// <summary>The map of a new player, and of one whose map cannot be chosen any more. It is the smallest of the big ones.</summary>
    public static readonly string FirstMap = "Storm Coast"; // no text
    /// <summary>The title of the map.</summary>
    public static string Map { get => Isle ? NewCoast.SkerryBay.Title : _map; private set => _map = value; }
    private static string _map = FirstMap;
    public static void SetMap(string title)
    {
        Map = title;
        if (NewCoast.Coast.NumberOf(title) is { } number) CoastNumber = number;
        else if (OnOwn) _own = title;
        Save();
    }
    /// <summary>For development: any map, and only until the game ends.</summary>
    public static void UseMap(string title) => Map = title;

    /// <summary>The match as the rules want it. Chance decides the enemy now, when the player left it open.</summary>
    /// <param name="together">For a table with other people: nobody gets the easier match of a beginner there.</param>
    public static MatchSetup Setup(ulong seed, bool together = false)
    {
        if (Survival) return Waves(seed);
        if (Isle) return Island(seed);
        MatchSetup match = Many ? Together(seed) : (Bases ? MatchSetup.Bases(seed, red: Level) : MatchSetup.Duel(seed, red: Level)).With(Country, Enemy == Any ? Someone(seed) : Enemy);
        MatchSetup wished = Wished(match with { Map = Map, MapKnown = MapKnown, Weapons = Weapons, UnlimitedMoney = UnlimitedMoney, Sea = Sea, Weather = Weather, Hour = Day, Landmarks = Places && HasPlaces, Boons = Boons && Bases, Giants = Giants && Bases, Wild = Wild && HasWild, Harbour = Harbour, SeaFrom = SeaBegins(match) });
        return Near(together ? wished : Newcomer.Ease(wished));
    }

    /// <summary>The seed of the next match. The page before it shows where everybody will stand, so START takes this one, and then another comes.</summary>
    internal static ulong Coming { get { if (_coming == 0) _coming = Main.NewSeed(); return _coming; } }
    private static ulong _coming;
    internal static MatchSetup Begun() { MatchSetup match = Setup(Coming); _coming = 0; return match; }

    private static string Someone(ulong seed)
    {
        Rules.Country[] others = [.. Rules.Country.All.Where(c => c.Union != Rules.Country.Find(Country)!.Union)];
        return others[seed % (ulong)others.Length].Id;
    }

    /// <summary>For the self-test: as when the game starts anew.</summary>
    public static void LoadAgain() { _loaded = false; Load(); }

    /// <summary>Reads the saved choice once. What is broken or no longer exists keeps its first value.</summary>
    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        CoastNumber = SomeNumber();
        var file = new ConfigFile();
        if (!file.LoadWhole(Path)) return;
        if (Rules.Country.Find(file.GetValue("match", "country", "").AsString()) is { } own) Country = own.Id;
        string enemy = file.GetValue("match", "enemy", Any).AsString();
        _enemy = Rules.Country.Find(enemy)?.Id ?? Any;
        _bases = file.GetValue("match", "bases", true).AsBool();
        MapKnown = file.GetValue("match", "map_known", false).AsBool();
        UnlimitedMoney = file.GetValue("match", "unlimited_money", false).AsBool();
        Places = file.GetValue("match", "places", true).AsBool();
        Boons = file.GetValue("match", "powers", true).AsBool();
        Giants = file.GetValue("match", "giants", true).AsBool();
        Wild = file.GetValue("match", "wild", true).AsBool();
        string map = file.GetValue("match", "map", Map).AsString();
        if (file.GetValue("match", "coast", 0).AsInt32() is > 0 and <= NewCoast.Coast.MostNumber and var number) (CoastNumber, _typedCoast) = (number, file.GetValue("match", "coast_typed", false).AsBool());
        Map = NewCoast.Coast.IsTitle(map) ? NewCoast.Coast.TitleOf(CoastNumber) : NewCoast.OwnCoast.Of(map) != null || Open.Any(m => m.Title == map) ? map : FirstMap; // the small ones were there once
        _own = file.GetValue("match", "own_coast", "").AsString();
        _level = Read("level", _level);
        _rivalLevel = Enum.TryParse(file.GetValue("match", "rival_level", "").AsString(), out BotLevel rival) && Enum.IsDefined(rival) ? rival : null;
        Weapons = Read("weapons", Weapons);
        Sea = Read("sea", _sea);
        Weather = Read("weather", Weather);
        Day = Read("day", Day);
        Survival = file.GetValue("match", "survival", false).AsBool();
        Isle = !Survival && file.GetValue("match", "isle", false).AsBool();
        Harbour = _bases && !Survival && !Isle && file.GetValue("match", "harbour", false).AsBool();
        Friend = Enum.TryParse(file.GetValue("match", "friend", "").AsString(), out BotLevel friend) && Enum.IsDefined(friend) ? friend : null;
        ReadSeats(file.GetValue("match", "players", "").AsString());
        _several = file.GetValue("match", "many", false).AsBool();
        _start = file.GetValue("match", "start", -1).AsInt32() is >= 0 and < World.MostPlayers and var start ? start : null;
        if (file.GetValue("match", "colour", 0).AsInt32() is >= 0 and < Sides.Colours and var colour) Colour = colour;

        T Read<T>(string key, T first) where T : struct, Enum => Enum.TryParse(file.GetValue("match", key, "").AsString(), out T saved) && Enum.IsDefined(saved) ? saved : first;
    }

    private static void Save()
    {
        var file = new ConfigFile();
        foreach ((string key, Variant value) in (ReadOnlySpan<(string, Variant)>)[("country", Country), ("isle", Isle), ("enemy", _enemy), ("bases", _bases), ("map", _map), ("coast", CoastNumber), ("own_coast", _own), ("coast_typed", _typedCoast), ("map_known", MapKnown), ("level", _level.ToString()), ("rival_level", _rivalLevel?.ToString() ?? ""), ("weapons", Weapons.ToString()), ("unlimited_money", UnlimitedMoney), ("places", Places), ("powers", Boons), ("giants", Giants), ("wild", Wild), ("sea", _sea.ToString()), ("weather", Weather.ToString()), ("day", Day.ToString()), ("many", _several), ("survival", Survival), ("harbour", Harbour), ("friend", Friend?.ToString() ?? "none"), ("start", _start ?? -1), ("colour", Colour), ("players", WriteSeats())])
            file.SetValue("match", key, value);
        if (!file.SaveWhole(Path)) GD.PushWarning("The choice of match could not be saved.");
    }
}
