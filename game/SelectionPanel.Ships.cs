using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the ships of the countries can do, in a word and a number.
public partial class SelectionPanel
{
    /// <param name="now">With <paramref name="unit"/>: one that is on the field, so it says what it does right now.</param>
    private static IEnumerable<(string Name, string Value)> TalentsOfShip(UnitType type, Snapshot? now = null, int unit = -1)
    {
        if (type.IsBuilding || type.Mover != Mover.Ship) yield break;
        if (type.Foils) yield return (T("On wings"), now == null ? T("No torpedo hits it") : now.Winged[unit] ? T("Torpedoes miss") : T("Only while it sails"));
        if (type.Dome > 0) yield return (T("Dome"), now == null ? T($"Within {type.Dome / 1000} m") : now.Dome[unit] ? T($"{now.Store[unit] * type.Store:0} left") : T($"Charges: {now.Store[unit] * 100:0}%"));
        if (type.Settles is > 0 and < 100) yield return (T("On the ground"), T($"Takes {type.Settles}% of hits"));
        if (type.Plugs > 0) yield return (T("Power"), now == null ? T($"+{type.Power} within {type.Plugs / 1000} m") : now.Plugged[unit] ? T($"+{type.Power} for the base") : T("Stop near your base"));
        if (type.Aura != null) yield return (T("Ice"), T($"Within {type.AuraReach / 1000} m"));
        if (type.Breaks >= 0) yield return (T("Breaks into"), P(type.Parts, $"{type.Parts} ships", $"{type.Parts} ships"));
        if (type.Boats >= 0) yield return (T("Boats"), T($"{type.BoatCount}, one each {type.BoatTicks / Tide.TicksPerSecond} s"));
    }
}
