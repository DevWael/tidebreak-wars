using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The parts of the walking island under the mouse: they are high above the ground, so a building's way of being found is not theirs.
public partial class Battle
{
    /// <summary>How far the mouse is from a part, or float.MaxValue when it is not on it. A leg is found on its whole length.</summary>
    private float OffPart(int unit, Vector2 screen)
    {
        UnitType type = Match.World.Types[Now.Type[unit]];
        if (Now.Isle is not { } isle || Array.IndexOf(isle.Slots, unit) is not (>= 0 and var part)) return float.MaxValue;
        IslePart kind = IslePlan.Parts[part].Kind;
        if (kind == IslePart.Heart && isle.Act < 3) return float.MaxValue; // still in its rock
        Vector3 low = PlaceOf(unit), high = low;
        if (kind == IslePart.Leg) { low.Y = isle.Feet[part - IslePlan.FirstLeg].To.Y + 3; high.Y = low.Y + 34; }
        if (Camera.IsPositionBehind(low) || Camera.IsPositionBehind(high)) return float.MaxValue;
        float metre = Camera.UnprojectPosition(low + Camera.GlobalBasis.X * 10).DistanceTo(Camera.UnprojectPosition(low)) / 10;
        float off = Geometry2D.GetClosestPointToSegment(screen, Camera.UnprojectPosition(low), Camera.UnprojectPosition(high)).DistanceTo(screen);
        return off <= Math.Max(16, metre * (kind == IslePart.Leg ? 9 : Math.Max(type.Wide, 9))) ? off : float.MaxValue;
    }

    /// <summary>The selected units go against this part of it.</summary>
    public void AttackPart(int unit)
    {
        if (Selected.Count == 0 || unit < 0 || !Now.Alive[unit]) return;
        Give(OrderKind.Attack, CellAt(Now.Place[unit]), unit, false);
        Mark(Now.Place[unit], new Color("ff6a50"));
    }
}
