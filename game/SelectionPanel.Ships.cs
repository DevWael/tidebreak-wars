using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the ships of the countries can do, in a word and a number.
public partial class SelectionPanel
{
    private static IEnumerable<(string Name, string Value)> TalentsOfShip(UnitType type)
    {
        if (type.IsBuilding || type.Mover != Mover.Ship) yield break;
        if (type.Foils) yield return ("On wings", "No torpedo hits it");
        if (type.Dome > 0) yield return ("Dome", $"Within {type.Dome / 1000} m");
        if (type.Settles > 0) yield return ("On the ground", $"Takes {type.Settles}% of hits");
        if (type.Plugs > 0) yield return ("Power", $"+{type.Power} within {type.Plugs / 1000} m");
        if (type.Aura != null) yield return ("Ice", $"Within {type.AuraReach / 1000} m");
        if (type.Breaks >= 0) yield return ("Breaks into", $"{type.Parts} ships");
        if (type.Boats >= 0) yield return ("Boats", $"{type.BoatCount}, one each {type.BoatTicks / Tide.TicksPerSecond} s");
    }

    /// <summary>The same for one that is on the field: what it does right now.</summary>
    private string? NowOfShip(Snapshot now, int unit, string talent)
    {
        UnitType type = Battle.Match.World.Types[now.Type[unit]];
        if (type.Mover != Mover.Ship) return null;
        return talent switch
        {
            "Dome" => now.Dome[unit] ? $"{now.Store[unit] * type.Store:0} left" : $"Charges: {now.Store[unit] * 100:0}%",
            "Power" => now.Plugged[unit] ? $"+{type.Power} for the base" : "Stop near your base",
            "On wings" => now.Winged[unit] ? "Torpedoes miss" : "Only while it sails",
            _ => null,
        };
    }
}
