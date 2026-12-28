using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A giant as the player sees it: where its feet stand, and what is left of it. docs/giants.md.</summary>
/// <param name="Feet">For each foot: where it stands or comes down, where it was, and the tick in which it was lifted, or 0.</param>
/// <param name="Parts">What is left of each part, from 0 to 1. 0: it is gone.</param>
/// <param name="Shield">What the shield still swallows, from 0 to 1, and the tick of its last hit.</param>
/// <param name="At">Where its hammer comes down, and Struck the tick in which it struck.</param>
public sealed record GiantView(int Slot, int Id, int WakesAt, int FellAt, Vector3 Fall, (Vector3 To, Vector3 From, int Lifted)[] Feet, float[] Parts, int LostLeg, float Shield, int ShieldHit, int Struck, Vector3 At, bool Cold);

/// <summary>A giant that lies on the ground.</summary>
/// <param name="Left">The parts that it still has, one bit each.</param>
public readonly record struct WreckView(int Number, int Type, int Player, int Team, Vector3 Place, float Heading, Vector3 Fall, int Left, int LostLeg);

// What the player knows of the giants.
public sealed partial class Snapshot
{
    public readonly List<GiantView> Giants = [];
    public readonly List<WreckView> Lying = [];
    /// <summary>Of a dock: how far its giant is, from 0 to 1, or -1. Everybody sees that.</summary>
    public readonly float[] Grows = new float[Capacity];

    private void ReadGiants(Match match, TeamView view, bool all)
    {
        World world = match.World;
        Giants.Clear();
        Lying.Clear();
        foreach (Giant giant in world.Giants)
        {
            if (world.SlotOf(giant.Unit) is not (>= 0 and var i) || !Alive[i]) continue;
            GiantPlan plan = GiantPlan.Of(world.TypeOf(i));
            var feet = new (Vector3, Vector3, int)[plan.Feet.Length];
            for (int n = 0; n < feet.Length; n++) feet[n] = (Under(giant.FootX[n], giant.FootY[n]), Under(giant.FromX[n], giant.FromY[n]), giant.Lifted[n]);
            float[] parts = [.. giant.Parts.Select((p, n) => p / (world.TypeOf(i).Health * (float)plan.Parts[n]))];
            Giants.Add(new GiantView(i, giant.Unit, giant.WakesAt, giant.FellAt, new Vector3(giant.FallX, 0, giant.FallY) / 1000f, feet, parts, giant.LostLeg, plan.Shield > 0 ? giant.Shield / (plan.Shield * 100f) : 0, giant.ShieldHit, giant.Struck, Under(giant.AtX, giant.AtY), world.IsCold(i)));
            Place[i] = Place[i] with { Y = GroundAt(_map, world.X[i], world.Y[i]) };
        }
        for (int n = 0; n < world.GiantWrecks.Count; n++)
        {
            GiantWreck wreck = world.GiantWrecks[n];
            if (!all && !view.Knows(_map.CellAt(wreck.X, wreck.Y))) continue;
            Lying.Add(new WreckView(n, wreck.Type, wreck.Player, world.SideOf(wreck.Player), Under(wreck.X, wreck.Y), Mathf.Atan2(wreck.FaceX, wreck.FaceY), new Vector3(wreck.FallX, 0, wreck.FallY) / 1000f, wreck.Left, wreck.LostLeg));
        }
        if (match.HasGiants)
            for (int i = 0; i < Count; i++)
                if (Alive[i] && Kind[i] == Mover.Fixed && world.TypeOf(i).Role == Role.GiantDock) Grows[i] = match.GiantAt(i) / 1000f;

        // The bed of the sea, and not its surface: they stand on it.
        Vector3 Under(int x, int y) => new(x / 1000f, GroundAt(_map, x, y), y / 1000f);
    }
}
