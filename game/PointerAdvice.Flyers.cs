using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public sealed partial class PointerAdvice
{
    /// <summary>An aircraft with a hook, and a vehicle under the mouse: whether it can lift it, and what comes then.</summary>
    private (string Text, Color Colour)? LiftAdvice(Snapshot now)
    {
        int unit = Battle.HoverUnit;
        if (Battle.Selected.Count == 0 || Battle.SubgroupType is not { Lifts: > 0 } who || Battle.Pending != null) return null;
        if (unit < 0) return Battle.Selected.Any(i => now.Alive[i] && now.Load[i] >= 0 && now.Hook[i] >= 1) ? ("carries it here and puts it down", Good) : null;
        if (!now.Alive[unit] || now.Kind[unit] is not (Mover.Land or Mover.Hover)) return null;
        UnitType prey = Battle.Match.World.Types[now.Type[unit]];
        if (now.Player[unit] == Battle.Player) return Battle.Lifters(unit).Length > 0 ? ("lift it: then right-click where to", Good) : null;
        if (now.Team[unit] == Sides.Own) return null;
        return World.IsLiftable(who, prey) ? ("lift it: 2 s over it, then drop it into the sea", Good) : (prey.Armour == Armour.Heavy ? "too heavy to lift" : "cannot be lifted", Bad);
    }
}
