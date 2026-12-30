namespace TidebreakWars.Rules;

/// <summary>
/// The rules of a match as they are when a player has changed nothing. The game offers them (game/MatchChoice.cs), and the match tool plays with them
/// when nobody says otherwise: on December 30, 2026 the countries had been balanced on a quicker sea than the one people play on.
/// </summary>
public static class UsualMatch
{
    public const SeaSpeed Sea = SeaSpeed.Slow;
    /// <summary>The second of the normal tide at which it begins: docs/middle-game.md.</summary>
    public const int SeaAtFirst = 300;
    public const WeatherChoice Weather = WeatherChoice.Sometimes;
    public const DayChoice Hour = DayChoice.Day;
    public const MassWeapons Weapons = MassWeapons.All;
    public const bool MapKnown = false, UnlimitedMoney = false, Boons = true, Giants = true, Wild = true, Places = true;

    /// <summary>A quicker sea is dry again soon enough, and in one of 32 minutes a late beginning would close the way until minute 12. The others stand still.</summary>
    public static int BeginsAt(SeaSpeed sea) => sea == Sea ? SeaAtFirst : 0;

    /// <summary>A match with bases on a coast, with these rules. Places are only on coasts with more than two starts, and wild land only where there is some.</summary>
    public static MatchSetup Of(MatchSetup match) => match with
    {
        Sea = Sea, SeaFrom = SeaAtFirst, Weather = Weather, Hour = Hour, Weapons = Weapons, MapKnown = MapKnown, UnlimitedMoney = UnlimitedMoney, Boons = Boons, Giants = Giants,
        Wild = Wild && WildPlan.IsThere(match.Map), Landmarks = Places && MapFile.PlacesOf(match.Map) > 2,
    };
}
