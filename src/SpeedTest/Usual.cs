using TidebreakWars.Rules;

/// <summary>
/// What the modes that count countries play (armies, countries, characters): the usual match of the game, and only what is said differs from it.
/// sea=Normal, seafrom=0, weather=None, day=Night, noplaces, nopowers, nogiants, nowild, rich. "old" is all as these modes had it until December 30, 2026:
/// normal sea from its beginning, no weather, no wild land, and places, powers and giants only when they are named.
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
        return usual with
        {
            Sea = sea, SeaFrom = Said("seafrom") is { } second ? int.Parse(second) : old ? 0 : UsualMatch.BeginsAt(sea, match.Map),
            Weather = Said("weather") is { } sky ? Enum.Parse<WeatherChoice>(sky, true) : old ? WeatherChoice.None : usual.Weather,
            Hour = Said("day") is { } hour ? Enum.Parse<DayChoice>(hour, true) : usual.Hour,
            Landmarks = Has("places", usual.Landmarks), Boons = Has("powers", usual.Boons), Giants = Has("giants", usual.Giants), Wild = Has("wild", usual.Wild),
            UnlimitedMoney = Words.Contains("rich"),
        };
    }

    /// <summary>For the first line of a count.</summary>
    public static string Say(string map)
    {
        MatchSetup it = Of(new MatchSetup(1, [], Map: map, Mode: MatchMode.Bases)), usual = UsualMatch.Of(it);
        string With(bool has, string word) => has ? word : "no " + word;
        return $"{(it == usual ? "The usual match" : "NOT the usual match")}: sea {it.Sea} from second {it.SeaFrom}, weather {it.Weather}, {it.Hour}, {With(it.Landmarks, "places")}, {With(it.Boons, "powers")}, {With(it.Giants, "giants")}, {With(it.Wild, "wild land")}{(it.UnlimitedMoney ? ", money without end" : "")}";
    }
}
