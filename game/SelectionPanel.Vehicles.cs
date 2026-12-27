using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the panel says about the vehicles of the big arsenal: what one does now, and what it can do that others cannot.
public partial class SelectionPanel
{
    private string? DoingOfVehicle(Snapshot now, int i)
    {
        UnitType Of(int unit) => Battle.Match.World.Types[now.Type[unit]];
        UnitType type = Of(i);
        foreach (HoldView hold in now.Holds)
        {
            if (hold.By == i) return $"Holds a {Of(hold.Unit).Name} for {Seconds(hold.Ticks)} s";
            if (hold.Unit == i) return $"Held by a magnet for {Seconds(hold.Ticks)} s: destroy the crane";
        }
        foreach (ChargeView charge in now.Charges)
            if (charge.By == i) return charge.Pulls ? charge.At < 0 ? "Reaches for a place" : $"Reaches for a {Of(charge.At).Name}" : $"Charges: {(int)(charge.Part * 100)}%";
        if (type.Poses && now.Lies[i]) return "Looks like something else: nobody shoots at it";
        if (now.Joined[i] > 0) return $"Joined with {now.Joined[i]}: direct shots do {now.Joined[i] * type.Joint}% less";
        if (type.Buried > 0 && now.Aim[i] < 0) return now.Afloat[i] ? "Swims, closed" : "Closed: takes little damage";
        return now.Afloat[i] ? "Swims: slow, and easy to hit" : null;
    }

    private static IEnumerable<(string Name, string Value)> TalentsOfVehicle(UnitType type)
    {
        if (type.Poses) yield return ("Hides", "Looks like a tree");
        if (type.Ambush > 0) yield return ("First shot", $"+{type.Ambush}%");
        if (type.Mirrors > 0) yield return ("Throws back", $"{type.Mirrors}% of light");
        if (type.Joins > 0) yield return ("Joins armour", $"Within {type.Joins / 1000} m");
        if (type.Tends > 0) yield return ("Repairs", $"Within {type.Tends / 1000} m");
        if (type.Paves) yield return ("Freezes", "A road over the flats");
        if (type.Swims > 0) yield return ("Swims", $"At {type.Swims}% speed");
        if (type.Stilts) yield return ("Wades", "Through any sea");
        foreach (Weapon gun in type.Guns)
        {
            if (gun.Pierces) yield return ("Goes through", "All in a line");
            if (gun.Pulls) yield return ("Pulls", $"For {Seconds(gun.Puts!.Lasts)} s");
            if (gun.Embers > 0) yield return ("Burns ground", $"For {Seconds(gun.Embers)} s");
            if (gun.Around) yield return ("Flames", "On all sides");
        }
    }
}
