using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the panel says about the aircraft of the big arsenal, and about who is on a hook or stands on ice.
public partial class SelectionPanel
{
    private string? DoingOfFlyer(Snapshot now, int i)
    {
        UnitType Of(int unit) => Battle.Match.World.Types[now.Type[unit]];
        UnitType type = Of(i);
        if (now.CarriedBy[i] is >= 0 and var by && !now.Young[i]) return now.Team[by] == now.Team[i] ? T($"Carried by the {Of(by).Name}") : T($"Shoot down the {Of(by).Name}");
        for (int other = 0; other < now.Count; other++)
            if (now.Slung[other] == i && now.Alive[other] && now.Team[other] != now.Team[i] && now.Hook[other] is > 0 and < 1) return T($"{Of(other).Name}: drive away");
        if (now.Slung[i] >= 0) return now.Hook[i] >= 1 ? now.Team[now.Slung[i]] == now.Team[i] ? (MouseWays.LeftGives ? T($"Carries a {Of(now.Slung[i]).Name}: click where to") : T($"Carries a {Of(now.Slung[i]).Name}: right-click where to")) : T($"Has a {Of(now.Slung[i]).Name}: drop it with {Keys.Short(Act.Ability)}") : T($"Lifts a {Of(now.Slung[i]).Name}");
        if (now.Sits[i] >= 1) return type.Serves > 0 ? T("Landed. Repairs units nearby") : T("Landed. Repairs itself");
        if (now.Sits[i] > 0) return T("Lands or rises");
        if (now.Glides[i]) return T($"Engine off, heard from {Battle.Match.World.FoundNow(type.Glides) / 1000} m");
        if (type.Pops && now.Aim[i] >= 0) return now.Risen[i] ? T("Up, shoots") : T("Low, out of sight");
        if (type.Circles > 0) return now.Order[i] is OrderKind.Move or OrderKind.AttackMove ? T("On its way") : T("Circles here");
        if (type.Brood >= 0) return T($"{now.Brood[i]} of {type.BroodSize} {Battle.Match.World.Types[type.Brood].Name}s");
        if (now.Suffers(i, ConditionLook.Supply)) return T("Loads faster");
        if (now.Suffers(i, ConditionLook.Light)) return T("Shoot down the Solar Ibis");
        return null;
    }

    /// <summary>What an aircraft can do besides flying and shooting, in a word and a number.</summary>
    private IEnumerable<(string Name, string Value)> TalentsOfFlyer(UnitType type)
    {
        if (type.Brood >= 0) yield return (Language.IsEnglish ? $"{Battle.Match.World.Types[type.Brood].Name}s" : T(Battle.Match.World.Types[type.Brood].Name), // no text
                T($"{type.BroodSize}, within {type.BroodReach / 1000} m"));
        if (type.Seats > 0) yield return (T("Carries"), T($"{type.Seats} squads or {type.Seats / World.VehicleSeats} vehicles"));
        if (type.Lifts > 0) yield return (T("Lifts"), T("Small vehicles"));
        if (type.Circles > 0) yield return (T("Circles"), T($"{type.Circles / 1000} m around a place"));
        if (type.Pops) yield return (T("Hides"), T("Behind cliffs"));
        if (type.Low) yield return (T("Flies low"), T("Hills hide it"));
        if (type.Glides > 0) yield return (T("Glides in"), T($"Heard from {Battle.Match.World.FoundNow(type.Glides) / 1000} m"));
        if (type.Dodges > 0) yield return (T("Too fast"), T($"{type.Dodges}% of shots miss"));
        if (type.Photo > 0) yield return (T("Shows"), T($"{type.Photo / 1000} m under its way"));
        if (type.OverWater != 100) yield return (T("Over water"), T($"+{type.OverWater - 100}% fire"));
        if (type.Serves > 0) yield return (T("Repairs"), T($"Within {type.Serves / 1000} m, landed"));
        if (type.Aura != null && !type.IsBuilding) yield return (type.Aura.Name, T($"Within {type.AuraReach / 1000} m"));
        if (type.Jet && type.Shield > 0) yield return (T("Flares"), T($"One missile in {type.Shield / Tide.TicksPerSecond} s"));
        if (type.Guns.FirstOrDefault(g => g.Leaves != null) is { } gun) yield return (T("Leaves ice"), T($"{gun.LeavesWide / 1000} m for {gun.LeavesFor / Tide.TicksPerSecond} s"));
    }
}
