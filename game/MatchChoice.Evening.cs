using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The host of an evening has gone, and this player goes on in his place: the choices of that table become his for as long as he sits there.
// docs/evening.md
public static partial class MatchChoice
{
    internal sealed record Wish(string Map, bool MapKnown, MassWeapons Weapons, bool UnlimitedMoney, SeaSpeed Sea, WeatherChoice Weather, DayChoice Day, bool Places, bool Boons, bool Giants, bool Wild);

    /// <summary>What he had chosen for himself.</summary>
    internal static Wish Own => new(_map, MapKnown, Weapons, UnlimitedMoney, _sea, Weather, Day, Places, Boons, Giants, Wild);

    internal static void GiveBack(Wish own)
    {
        (MapKnown, Weapons, UnlimitedMoney, Sea, Weather, Day, Places, Boons, Giants, Wild) = (own.MapKnown, own.Weapons, own.UnlimitedMoney, own.Sea, own.Weather, own.Day, own.Places, own.Boons, own.Giants, own.Wild);
        SetMap(own.Map);
    }

    /// <summary>The kind of the match has to be set already: what only a match with bases has is not known in the others.</summary>
    internal static void Adopt(MatchSetup frame)
    {
        if (frame.Isle) { (MapKnown, Weapons, UnlimitedMoney, Weather, Day, Boons, Giants) = (frame.MapKnown, frame.Weapons, frame.UnlimitedMoney, frame.Weather, frame.Hour, frame.Boons, frame.Giants); Save(); return; } // it has a coast and a sea of its own
        if (Open.Any(m => m.Title == frame.Map) || NewCoast.Coast.IsTitle(frame.Map) || NewCoast.OwnCoast.Of(frame.Map) != null) SetMap(frame.Map);
        (MapKnown, Weapons, UnlimitedMoney, Sea, Weather, Day) = (frame.MapKnown, frame.Weapons, frame.UnlimitedMoney, frame.Sea, frame.Weather, frame.Hour);
        if (Bases) (Boons, Giants) = (frame.Boons, frame.Giants);
        if (HasPlaces) Places = frame.Landmarks;
        if (HasWild) Wild = frame.Wild;
        Save();
    }
}
