using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the panel says about the warriors of the big arsenal: what one does now, and what it can do that others cannot.
public partial class SelectionPanel
{
    private static int Seconds(int ticks) => (ticks + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond;

    private string? DoingOfWarrior(Snapshot now, int i)
    {
        UnitType Of(int unit) => Battle.Match.World.Types[now.Type[unit]];
        if (now.CopyLeft[i] > 0) return $"Only a copy: {Seconds(now.CopyLeft[i])} s, or one hit";
        switch (now.Crosses[i])
        {
            case Crossing.Leap: return "On a jump";
            case Crossing.Climb: return "Climbing";
            case Crossing.Dig: return $"Under the ground, up in {Seconds(now.DownIn[i])} s";
            case Crossing.Haul: return "Pulled by a magnet";
        }
        foreach (CharmView charm in now.Charms)
        {
            if (charm.By == i) return charm.Done ? $"Controls a {Of(charm.Unit).Name}: stay near" : $"Takes over a {Of(charm.Unit).Name}";
            if (charm.Unit == i) return charm.Done ? $"Obeys you as long as the {(charm.By >= 0 ? Of(charm.By).Name : "one")} lives" : $"A {(charm.By >= 0 ? Of(charm.By).Name : "somebody")} takes it over";
        }
        if (DoingOfVehicle(now, i) is { } vehicle) return vehicle;
        foreach (StormView storm in now.Storms)
            if (now.Place[i].DistanceTo(storm.Place) < storm.Radius && now.Kind[i] != Mover.Air) return storm.Ours ? "Hidden in the storm" : "Slow in the enemy's sandstorm";
        if (now.Suffers(i, ConditionLook.Mark)) return "Marked: takes +25% damage";
        return now.Lies[i] && now.Aim[i] < 0 && !now.Moving[i] ? "Lies still, hard to see" : null;
    }

    private IEnumerable<(string Name, string Value)> FactsOfWarrior(Snapshot now, UnitType type, int unit)
    {
        foreach ((string name, string value) in TalentsOf(type).Concat(TalentsOfFlyer(type)))
            yield return NowOfShip(now, unit, name) is { } stands ? (name, stands) : (name, type.Crosses is Crossing.Leap or Crossing.Dig && name is "Jumps" or "Digs" && now.CrossRest[unit] > 0 ? $"Again in {Seconds(now.CrossRest[unit])} s" : value);
    }

    /// <summary>What a unit can do besides driving and shooting, in a word and a number.</summary>
    private static IEnumerable<(string Name, string Value)> TalentsOf(UnitType type)
    {
        if (type.Charms > 0) yield return (type.Calls ? "Calls drones" : "Takes over", $"Within {type.Charms / 1000} m");
        if (type.Cheer != null) yield return ("Drives on", $"Within {type.CheerReach / 1000} m");
        if (type.Screen > 0) yield return ("Covers", $"Within {type.Screen / 1000} m");
        if (type.Still > 0) yield return ("Lies still", $"Seen from {type.Still / 1000} m");
        if (type.Crosses == Crossing.Leap) yield return ("Jumps", $"{type.CrossReach / 1000} m");
        if (type.Crosses == Crossing.Climb) yield return ("Climbs", $"Rocks of {type.CrossReach / 1000} m");
        if (type.Crosses == Crossing.Dig) yield return ("Digs", $"Up to {type.CrossReach / 1000} m");
        foreach ((string Name, string Value) one in TalentsOfVehicle(type)) yield return one;
        foreach ((string Name, string Value) one in TalentsOfShip(type)) yield return one;
        if (type.Ability.Effect is Effect.Decoys or Effect.Storm) yield return (type.Ability.Effect == Effect.Storm ? "Hides" : "Copies", $"Within {type.Ability.Radius / 1000} m");
    }
}
