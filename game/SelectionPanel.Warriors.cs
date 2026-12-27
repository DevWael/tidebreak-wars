using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the panel says about the warriors of the big arsenal: what one does now, and what it can do that others cannot.
public partial class SelectionPanel
{
    private static int Seconds(int ticks) => (ticks + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond;

    private string? DoingOfWarrior(Snapshot now, int i)
    {
        UnitType Of(int unit) => Battle.Match.World.Types[now.Type[unit]];
        if (now.CopyLeft[i] > 0) return T($"Only a copy: {Seconds(now.CopyLeft[i])} s, or one hit");
        switch (now.Crosses[i])
        {
            case Crossing.Leap: return T("On a jump");
            case Crossing.Climb: return T("Climbing");
            case Crossing.Dig: return T($"Under the ground, up in {Seconds(now.DownIn[i])} s");
            case Crossing.Haul: return T("Pulled by a magnet");
        }
        foreach (CharmView charm in now.Charms)
        {
            if (charm.By == i) return charm.Done ? T($"Controls a {Of(charm.Unit).Name}: stay near") : T($"Takes over a {Of(charm.Unit).Name}");
            if (charm.Unit == i) return charm.Done ? charm.By >= 0 ? T($"Obeys you as long as the {Of(charm.By).Name} lives") : T("Obeys you as long as the one lives")
                : charm.By >= 0 ? T($"A {Of(charm.By).Name} takes it over") : T("Somebody takes it over");
        }
        if (DoingOfVehicle(now, i) is { } vehicle) return vehicle;
        foreach (StormView storm in now.Storms)
            if (now.Place[i].DistanceTo(storm.Place) < storm.Radius && now.Kind[i] != Mover.Air) return storm.Ours ? T("Hidden in the storm") : T("Slow in the enemy's sandstorm");
        if (now.Suffers(i, ConditionLook.Mark)) return T("Marked: takes +25% damage");
        return now.Lies[i] && now.Aim[i] < 0 && !now.Moving[i] ? T("Lies still, hard to see") : null;
    }

    /// <summary>What a unit can do besides driving and shooting, in a word and a number.</summary>
    /// <param name="rest">The ticks until one unit can jump or dig again. Without them it says how far.</param>
    private IEnumerable<(string Name, string Value)> TalentsOf(UnitType type, int rest = 0, Snapshot? now = null, int unit = -1)
    {
        if (type.Charms > 0) yield return (type.Calls ? T("Calls drones") : T("Takes over"), T($"Within {type.Charms / 1000} m"));
        if (type.Cheer != null) yield return (T("Drives on"), T($"Within {type.CheerReach / 1000} m"));
        if (type.Screen > 0) yield return (T("Covers"), T($"Within {type.Screen / 1000} m"));
        if (type.Still > 0) yield return (T("Lies still"), T($"Seen from {Battle.Match.World.FoundNow(type.Still) / 1000} m"));
        if (type.Crosses == Crossing.Leap) yield return (T("Jumps"), rest > 0 ? T($"Again in {Seconds(rest)} s") : T($"{type.CrossReach / 1000} m"));
        if (type.Crosses == Crossing.Climb) yield return (T("Climbs"), T($"Rocks of {type.CrossReach / 1000} m"));
        if (type.Crosses == Crossing.Dig) yield return (T("Digs"), rest > 0 ? T($"Again in {Seconds(rest)} s") : T($"Up to {type.CrossReach / 1000} m"));
        foreach ((string Name, string Value) one in TalentsOfVehicle(type)) yield return one;
        foreach ((string Name, string Value) one in TalentsOfShip(type, now, unit)) yield return one;
        if (type.Ability.Effect is Effect.Decoys or Effect.Storm) yield return (type.Ability.Effect == Effect.Storm ? T("Hides") : T("Copies"), T($"Within {type.Ability.Radius / 1000} m"));
    }
}
