using TidebreakWars.Rules;

/// <summary>
/// What the modes that count countries play (armies, countries, characters): the usual match of the game, and only what is said differs from it.
/// sea=Normal, seafrom=0, weather=None, day=Night, noplaces, nopowers, nogiants, nowild, rich, seats=1-2,7-8, apart (start places as far from each other as possible). "old" is all as these modes had it until December 30, 2026:
/// normal sea from its beginning, no weather, no wild land, places, powers and giants only when they are named, and all as far apart as possible.
/// </summary>
internal static class Usual
{
    private static readonly string[] Words = Environment.GetCommandLineArgs();
    private static string? Said(string name) => Words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];

    public static MatchSetup Of(MatchSetup match)
    {
        bool old = Words.Contains("old");
        // seats=1-2,7-8: one against one on these start places in turn, to find out which pairs are even. seats=3,6 for two against two: the first of four places in a row.
        if (Said("seats") is { } seats && match.Players.Length is (2 or 4))
        {
            int places = MapFile.PlacesOf(match.Map);
            int[][] rows = [.. seats.Split(',').Select(one => match.Players.Length == 2 ? one.Split('-').Select(n => int.Parse(n) - 1).ToArray() : [.. Enumerable.Range(0, 4).Select(n => (int.Parse(one) - 1 + n) % places)])];
            int[] row = rows[match.Seed / 2 % (ulong)rows.Length];
            match = match with { Players = [.. match.Players.Select((p, n) => p with { Start = row[n] })] };
        }
        MatchSetup usual = old || Words.Contains("apart") ? UsualMatch.Of(match) : UsualMatch.Counted(match);
        SeaSpeed sea = Said("sea") is { } speed ? Enum.Parse<SeaSpeed>(speed, true) : old ? SeaSpeed.Normal : usual.Sea;
        bool Has(string word, bool normally) => old ? Words.Contains(word) : normally && !Words.Contains("no" + word);
        return usual with
        {
            Sea = sea, SeaFrom = Said("seafrom") is { } second ? int.Parse(second) : old ? 0 : UsualMatch.BeginsAt(sea, match),
            Weather = Said("weather") is { } sky ? Enum.Parse<WeatherChoice>(sky, true) : old ? WeatherChoice.None : usual.Weather,
            Hour = Said("day") is { } hour ? Enum.Parse<DayChoice>(hour, true) : usual.Hour,
            Landmarks = Has("places", usual.Landmarks), Boons = Has("powers", usual.Boons), Giants = Has("giants", usual.Giants), Wild = Has("wild", usual.Wild),
            UnlimitedMoney = Words.Contains("rich"),
        };
    }

    /// <summary>For the first line of a count.</summary>
    public static string Say(string map, BotLevel level, string teams = "1v1")
    {
        _said = 1;
        return Tell(Of(MatchSetup.Teams(1, map, teams, level)));
    }

    private static int _said;

    /// <summary>Called for each match with a computer in it. The first one tells its rules, unless the mode has said them: so every mode says whether it plays what people play.</summary>
    public static void Note(MatchSetup match)
    {
        if (Interlocked.Exchange(ref _said, 1) == 0) Console.WriteLine(Tell(match));
    }

    /// <summary>The rules of a match, and first of all whether they are those of the game when nobody has changed anything.</summary>
    public static string Tell(MatchSetup it)
    {
        MatchSetup usual = UsualMatch.Of(new MatchSetup(it.Seed, it.Players, Map: it.Map, Mode: MatchMode.Bases));
        bool money = Math.Abs(it.StartMoney - usual.StartMoney) > 100; // some modes tell their matches apart by one more or less
        int[] starts = [.. it.Players.Select(p => p.Start ?? -1)];
        // The places of the game are one of the turns, and either side can have either end.
        MatchSetup free = usual with { Players = [.. it.Players.Select(p => p with { Start = null })] };
        int[][] lists = [.. Enumerable.Range(0, 12).Select(turn => UsualSeats.InTurn(free, (ulong)turn).Players.Select(p => p.Start ?? -1).ToArray()).Where(row => row[0] >= 0)];
        int half = starts.Length / 2;
        bool seated = lists.Any(row => row.SequenceEqual(starts) || row[half..].Concat(row[..half]).SequenceEqual(starts));
        bool same = UsualMatch.Said(it with { StartMoney = money ? it.StartMoney : usual.StartMoney }) == UsualMatch.Said(usual) && (seated || lists.Length == 0);
        string With(bool has, string word) => has ? word : "no " + word;
        string[] more = [.. new[] { it.Mode == MatchMode.Bases ? "" : "a race for vents", it.Survival ? "survival" : "", it.Isle ? "the island" : "", it.Harbour ? "the harbour" : "", it.Mission is { } mission ? $"mission {mission}" : "", it.MapKnown ? "the map is known" : "",
            it.Weapons == usual.Weapons ? "" : $"mass weapons {it.Weapons}", money ? $"start money {it.StartMoney}" : "", it.UnlimitedMoney ? "money without end" : "" }.Where(word => word != "")];
        return $"{(same ? "The usual match" : "NOT the usual match")}: sea {it.Sea} from second {it.SeaFrom}, weather {it.Weather}, {it.Hour}, {With(it.Landmarks, "places")}, {With(it.Boons, "powers")}, {With(it.Giants, "giants")}, {With(it.Wild, "wild land")}{(lists.Length == 0 ? "" : seated ? ", neighbours" : starts.All(s => s < 0) ? ", as far apart as possible" : ", other start places")}{string.Concat(more.Select(word => ", " + word))}";
    }
}
