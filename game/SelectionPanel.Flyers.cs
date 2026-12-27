using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the panel says about the aircraft of the big arsenal, and about who is on a hook or stands on ice.
public partial class SelectionPanel
{
    private string? DoingOfFlyer(Snapshot now, int i)
    {
        UnitType Of(int unit) => Battle.Match.World.Types[now.Type[unit]];
        UnitType type = Of(i);
        if (now.CarriedBy[i] is >= 0 and var by && !now.Young[i]) return now.Team[by] == now.Team[i] ? $"Carried by the {Of(by).Name}" : $"Carried off by a {Of(by).Name}: shoot it down";
        for (int other = 0; other < now.Count; other++)
            if (now.Load[other] == i && now.Alive[other] && now.Team[other] != now.Team[i] && now.Hook[other] is > 0 and < 1) return $"A {Of(other).Name} takes it: shoot it, or drive away";
        if (now.Load[i] >= 0) return now.Hook[i] >= 1 ? now.Team[now.Load[i]] == now.Team[i] ? $"Carries a {Of(now.Load[i]).Name}: right-click where to" : $"Has a {Of(now.Load[i]).Name}: drops it with {Keys.Short(Act.Ability)}" : $"Lifts a {Of(now.Load[i]).Name}";
        if (now.Sits[i] >= 1) return type.Serves > 0 ? "On the ground, repairs who is near" : "On the ground, repairs itself";
        if (now.Sits[i] > 0) return "Lands or rises";
        if (now.Glides[i]) return $"Engine off, heard from {type.Glides / 1000} m";
        if (type.Pops && now.Aim[i] >= 0) return now.Risen[i] ? "Up, shoots" : "Low, out of sight";
        if (type.Circles > 0) return now.Order[i] is OrderKind.Move or OrderKind.AttackMove ? "On its way" : "Circles here";
        if (type.Brood >= 0) return $"{now.Brood[i]} of {type.BroodSize} {Battle.Match.World.Types[type.Brood].Name}s on board or out";
        if (now.Suffers(i, ConditionLook.Supply)) return "Loads faster beside a crate";
        if (now.Suffers(i, ConditionLook.Light)) return "Lit from above: hit harder. Shoot down the Solar Ibis";
        return null;
    }

    /// <summary>What an aircraft can do besides flying and shooting, in a word and a number.</summary>
    private IEnumerable<(string Name, string Value)> TalentsOfFlyer(UnitType type)
    {
        if (type.Brood >= 0) yield return ($"{Battle.Match.World.Types[type.Brood].Name}s", $"{type.BroodSize}, within {type.BroodReach / 1000} m");
        if (type.Lifts > 0) yield return ("Lifts", "Small vehicles");
        if (type.Circles > 0) yield return ("Circles", $"{type.Circles / 1000} m around a place");
        if (type.Pops) yield return ("Hides", "Behind cliffs, comes up to shoot");
        if (type.Low) yield return ("Flies low", "Hills hide it");
        if (type.Glides > 0) yield return ("Glides in", $"Heard from {type.Glides / 1000} m");
        if (type.Dodges > 0) yield return ("Too fast", $"{type.Dodges}% of shots miss");
        if (type.Photo > 0) yield return ("Shows", $"{type.Photo / 1000} m under its way");
        if (type.OverWater != 100) yield return ("Over water", $"+{type.OverWater - 100}% fire");
        if (type.Serves > 0) yield return ("Repairs", $"Within {type.Serves / 1000} m, landed");
        if (type.Aura != null && !type.IsBuilding) yield return (type.Aura.Name, $"Within {type.AuraReach / 1000} m");
        if (type.Jet && type.Shield > 0) yield return ("Flares", $"One missile in {type.Shield / Tide.TicksPerSecond} s");
        if (type.Guns.FirstOrDefault(g => g.Leaves != null) is { } gun) yield return ("Leaves ice", $"{gun.LeavesWide / 1000} m for {gun.LeavesFor / Tide.TicksPerSecond} s");
    }
}
