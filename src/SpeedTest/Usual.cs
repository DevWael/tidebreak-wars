using TidebreakWars.Rules;

/// <summary>
/// What the modes that count countries play (armies, countries, characters): the usual match of the game, and only what is said differs from it.
/// sea=Normal, seafrom=0, weather=None, day=Night, noplaces, nopowers, nogiants, nowild, rich, apart (start places as far from each other as possible). "old" is all as these modes had it until December 30, 2026:
/// normal sea from its beginning, no weather, no wild land, places, powers and giants only when they are named, and all as far apart as possible.
/// </summary>
internal static class Usual
{
    private static readonly string[] Words = Environment.GetCommandLineArgs();
    private static string? Said(string name) => Words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];

    public static MatchSetup Of(MatchSetup match)
    {
        bool old = Words.Contains("old");
        MatchSetup usual = UsualMatch.Of(match);
        SeaSpeed sea = Said("sea") is { } speed ? Enum.Parse<SeaSpeed>(speed, true) : old ? SeaSpeed.Normal : usual.Sea;
        bool Has(string word, bool normally) => old ? Words.Contains(word) : normally && !Words.Contains("no" + word);
        if (!old && !Words.Contains("apart")) usual = UsualSeats.InTurn(usual, usual.Seed / 2);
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
        MatchSetup it = Of(MatchSetup.Teams(1, map, teams, level)), usual = UsualSeats.InTurn(UsualMatch.Of(it), 0);
        bool seated = it.Players.All(p => p.Start != null), lists = usual.Players.All(p => p.Start != null);
        string With(bool has, string word) => has ? word : "no " + word;
        return $"{(it with { Players = usual.Players } == usual && (seated || !lists) ? "The usual match" : "NOT the usual match")}: sea {it.Sea} from second {it.SeaFrom}, weather {it.Weather}, {it.Hour}, {With(it.Landmarks, "places")}, {With(it.Boons, "powers")}, {With(it.Giants, "giants")}, {With(it.Wild, "wild land")}{(!lists ? "" : seated ? ", neighbours" : ", as far apart as possible")}{(it.UnlimitedMoney ? ", money without end" : "")}";
    }
}
