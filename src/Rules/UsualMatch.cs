namespace TidebreakWars.Rules;

/// <summary>
/// The rules of a match as they are when a player has changed nothing. The game offers them (game/MatchChoice.cs), and the match tool plays with them
/// when nobody says otherwise: on December 30, 2026 the countries had been balanced on a quicker sea than the one people play on.
/// </summary>
public static class UsualMatch
{
    public const SeaSpeed Sea = SeaSpeed.Slow;
    /// <summary>The second of the normal tide at which it begins: docs/middle-game.md. On a coast for two the way is short and an army is there sooner, so there the sea leaves
    /// already as the match begins, and the low ground is open from minute 2 to 7. With 300 NATO won 38% there on Hard and 30% on Medium, with 420 55% and 54%.
    /// Against Easy it stays 300: the unions are as even with both, and somebody who builds up slowly won 27 of 48 and not 4.</summary>
    public const int SeaAtFirst = 300, SeaAtFirstForTwo = 420;
    public const WeatherChoice Weather = WeatherChoice.Sometimes;
    public const DayChoice Hour = DayChoice.Day;
    public const MassWeapons Weapons = MassWeapons.All;
    public const bool MapKnown = false, UnlimitedMoney = false, Boons = true, Giants = true, Wild = true, Places = true;

    /// <summary>A quicker sea is dry again soon enough, and in one of 32 minutes a late beginning would close the way until minute 12. The others stand still.</summary>
    public static int BeginsAt(SeaSpeed sea, MatchSetup match) => sea != Sea ? 0 : IsForTwo(match.Map) && !IsEasy(match) ? SeaAtFirstForTwo : SeaAtFirst;

    /// <summary>Whether there are computers in it, and none is stronger than Easy.</summary>
    private static bool IsEasy(MatchSetup match) => match.Players.Any(p => p.Computer != null) && match.Players.All(p => p.Computer is null or BotLevel.Easy);

    private static bool IsForTwo(string map) => MapFile.PlacesOf(map) <= 2;

    /// <summary>A match with bases on a coast, with these rules. Places are only on coasts with more than two starts, and wild land only where there is some.</summary>
    public static MatchSetup Of(MatchSetup match) => match with
    {
        Sea = Sea, SeaFrom = BeginsAt(Sea, match), Weather = Weather, Hour = Hour, Weapons = Weapons, MapKnown = MapKnown, UnlimitedMoney = UnlimitedMoney, Boons = Boons, Giants = Giants,
        Wild = Wild && WildPlan.IsThere(match.Map), Landmarks = Places && !IsForTwo(match.Map),
    };
}
