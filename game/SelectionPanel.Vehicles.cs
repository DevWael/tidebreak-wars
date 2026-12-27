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
            if (hold.By == i) return T($"Holds a {Of(hold.Unit).Name} for {Seconds(hold.Ticks)} s");
            if (hold.Unit == i) return T($"Held {Seconds(hold.Ticks)} s: destroy the crane");
        }
        foreach (ChargeView charge in now.Charges)
            if (charge.By == i) return charge.Pulls ? charge.At < 0 ? T("Aims at a place") : T($"Aims at a {Of(charge.At).Name}") : T($"Charges: {(int)(charge.Part * 100)}%");
        if (type.Poses && now.Lies[i]) return T("Hidden: nobody shoots at it");
        if (now.Joined[i] > 0) return T($"Joined: {now.Joined[i] * type.Joint}% less damage");
        if (type.Buried > 0 && now.Aim[i] < 0) return now.Afloat[i] ? T("Swims, closed") : T("Closed: takes little damage");
        return now.Afloat[i] ? T("Swims: slow, easy to hit") : null;
    }

    private static IEnumerable<(string Name, string Value)> TalentsOfVehicle(UnitType type)
    {
        if (type.Poses) yield return (T("Hides"), T("Looks like a tree"));
        if (type.Ambush > 0) yield return (T("First shot"), $"+{type.Ambush}%");
        if (type.Mirrors > 0) yield return (T("Throws back"), T($"{type.Mirrors}% of beams"));
        if (type.Joins > 0) yield return (T("Joins armour"), T($"Within {type.Joins / 1000} m"));
        if (type.Tends > 0) yield return (T("Repairs"), T($"Within {type.Tends / 1000} m"));
        if (type.Paves) yield return (T("Freezes"), T("A road over water"));
        if (type.Swims > 0) yield return (T("Swims"), T($"At {type.Swims}% speed"));
        if (type.Stilts) yield return (T("Wades"), T("Through any sea"));
        foreach (Weapon gun in type.Guns)
        {
            if (gun.Pierces) yield return (T("Goes through"), T("All in a line"));
            if (gun.Pulls) yield return (T("Pulls"), T($"For {Seconds(gun.Puts!.Lasts)} s"));
            if (gun.Embers > 0) yield return (T("Burns ground"), T($"For {Seconds(gun.Embers)} s"));
            if (gun.Around) yield return (T("Flames"), T("On all sides"));
        }
    }
}
