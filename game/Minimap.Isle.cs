using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The walking island: its own outline, the way it goes, and what it will hit.
public sealed partial class Minimap
{
    private void PaintIsle(IsleView isle, Vector2 corner, Vector2 scale)
    {
        Color colour = Sides.Colour(isle.Team);
        Vector2 ahead = isle.Face.Normalized(), side = new(ahead.Y, -ahead.X), middle = corner + isle.Place * scale;
        Vector2 At(float left, float front) => middle + (side * left + ahead * front) * scale;
        float gone = isle.FellAt != 0 ? 0.4f : 1;
        if (isle.FellAt == 0 && isle.State != IsleState.Sleeps)
        {
            // Where it goes: a line of dots that run ahead.
            Vector2 goal = corner + isle.Goal * scale, nose = At(0, IslePlan.Long / 1000f), way = goal - nose;
            float run = isle.State == IsleState.Walks ? (float)(Clock * 9 % 9) : 0;
            for (float d = 5 + run; d < way.Length() - 2; d += 9) DrawCircle(nose + way.Normalized() * d, 1.7f, new Color(Look.Danger, 0.9f), true, -1, true);
        }
        for (int n = 0; n < 6; n++)
            if (isle.Lost[IslePlan.FirstLeg + n] == 0) DrawLine(At(IslePlan.Hips[n].Side / 1000f, IslePlan.Hips[n].Ahead / 1000f), At(IslePlan.Feet[n].Side / 1000f, IslePlan.Feet[n].Ahead / 1000f), new Color(colour, gone), 2.4f, true);
        Vector2[] rim = [.. Enumerable.Range(0, 28).Select(n => n * Mathf.Tau / 28).Select(a => At(Mathf.Cos(a) * IslePlan.Wide / 1000f, Mathf.Sin(a) * IslePlan.Long / 1000f))];
        DrawColoredPolygon(rim, new Color(colour.Darkened(0.35f), 0.85f * gone));
        DrawPolyline([.. rim, rim[0]], new Color(0, 0, 0, 0.8f * gone), 3.4f, true);
        DrawPolyline([.. rim, rim[0]], new Color(colour.Lightened(0.25f), gone), 1.6f, true);
        if (isle.Act == 3 && isle.FellAt == 0) Look.Icon(this, "heart", middle, 12 + 2 * Mathf.Sin((float)Clock * 6), new Color("ffc2a0"));
        foreach (IsleMark mark in isle.Marks)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 8);
            Vector2 a = corner + new Vector2(mark.X, mark.Y) / 1000 * scale;
            if (mark.IsLine) DrawLine(a, corner + new Vector2(mark.ToX, mark.ToY) / 1000 * scale, new Color(Look.Danger, 0.5f + 0.4f * beat), 3, true);
            else DrawArc(a, Math.Max(3, mark.Reach / 1000f * scale.X), 0, Mathf.Tau, 20, new Color(Look.Danger, 0.5f + 0.4f * beat), 1.8f, true);
        }
    }
}
