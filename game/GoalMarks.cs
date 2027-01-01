using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The mark of a goal on the ground: a ring, an arrow over its middle, and an arrow at the edge of the picture when it lies beyond. It lies below
/// all plates and cards: what one reads is never struck through. A press on the arrow at the edge goes there.
/// </summary>
public sealed partial class GoalMarks(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    /// <summary>Whether the mark on the ground is in the picture.</summary>
    public bool Marked { get; private set; }
    /// <summary>The arrow at the edge as it is drawn now, for the self-test.</summary>
    public Rect2? AtEdge { get; private set; }

    protected override void Paint(Snapshot now)
    {
        (Marked, AtEdge) = (false, null);
        if (now.Winner >= 0) return;
        if (now.Sight is { } sight) PaintMark(sight, 18);
        if (now.Duty is not { } goal) return;
        if (goal.Place is { } place && now.Sight == null) PaintMark(place, goal.Reach);
        // Somebody has to be brought there. Until he is on his way an arrow stands over him.
        if (Hud.Part<GoalPanel>().Waits(now, goal)) PaintWard(now.Place[goal.Ward]);
    }

    private void PaintWard(Vector3 place)
    {
        if (Battle.SignAt(place + Vector3.Up * 5) is { } above && new Rect2(Vector2.Zero, Size).Grow(-60).HasPoint(above)) GoalPanel.Arrow(this, above + Vector2.Up * (10 + 9 * Mathf.Abs(Mathf.Sin((float)Clock * 2.6f))), Vector2.Down, 22);
        else PaintEdge(place, 20);
    }

    private void PaintEdge(Vector3 place, float size)
    {
        if (Hud.EdgeTo(place) is not { } edge) return;
        GoalPanel.Arrow(this, edge.At, edge.Way, size);
        AtEdge = new Rect2(edge.At - edge.Way * size * 0.7f, Vector2.Zero).Grow(size * 1.3f);
        Button(AtEdge.Value, _ => Battle.LookAt(new Vector2(place.X, place.Z)));
    }

    // A ring on the ground and an arrow that comes down on its middle. Beyond the edge of the picture the arrow stands at the edge and points there.
    private void PaintMark(Vector3 place, float reach)
    {
        var points = new Vector2[49];
        bool whole = true;
        for (int n = 0; n <= 48 && whole; n++)
        {
            Vector2 way = Vector2.FromAngle(n * Mathf.Tau / 48 + (float)Clock * 0.15f) * reach;
            if (Battle.SignAt(Battle.OnLand(place.X + way.X, place.Z + way.Y)) is { } at) points[n] = at; else whole = false;
        }
        if (whole)
            for (int n = 0; n < 48; n += 4)
            {
                DrawPolyline(points[n..(n + 3)], new Color(Dark, 0.55f), 6, true);
                DrawPolyline(points[n..(n + 3)], new Color(Gold, 0.9f), 2.8f, true);
            }
        Rect2 seen = new Rect2(Vector2.Zero, Size).Grow(-60);
        if (Battle.SignAt(place + Vector3.Up * 26) is { } above && seen.HasPoint(above))
        {
            Marked = true;
            // Not over the plate that says whose the place is.
            foreach (Rect2 plate in Hud.Part<VentLabels>().Boxes.Concat(Hud.Part<PlaceLabels>().Plates.Values.Select(p => p.Box)))
                if (plate.GrowIndividual(16, 0, 16, 34).HasPoint(above)) above.Y = plate.Position.Y + 3;
            GoalPanel.Arrow(this, above + Vector2.Up * (10 + 9 * Mathf.Abs(Mathf.Sin((float)Clock * 2.6f))), Vector2.Down, 17);
            return;
        }
        PaintEdge(place, 15);
    }
}
