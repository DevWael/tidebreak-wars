using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The marks of allies on the small map: the same signs as on the ground, see AllyMarks.cs.
public sealed partial class Minimap
{
    /// <summary>The marks drawn in this frame, for the self-test.</summary>
    public int AllyMarksShown { get; private set; }

    private void PaintAllies(Snapshot now, Rect2 box, Vector2 scale)
    {
        AllyMarksShown = now.Marks.Count;
        Vector2 At(Vector3 place) => box.Position + new Vector2(place.X, place.Z) * scale;
        // What was asked for stays here until somebody is on the way there, or else nobody knows whether it still stands.
        foreach (WishView wish in now.Wishes) if (Battle.ShowsWishes || !now.Marks.Exists(m => m.Cell == wish.Cell)) AllyMarks.Wished(this, At(wish.Place), 8, Clock);
        for (int n = 0; n < now.Marks.Count; n++)
        {
            AllyMark mark = now.Marks[n];
            Vector2 at = At(Battle.GroundOf(mark.Cell));
            Color colour = AllyMarks.ColourOf(mark.Player);
            float radius = 11 + 4 * AllyMarks.Before(now, n);
            if (mark.Kind == MarkKind.Asks)
            {
                for (int wave = 0; wave < 3; wave++)
                {
                    float part = (float)((Clock * 0.55 + wave / 3.0) % 1);
                    Round(at, 4 + 28 * part, 0, Mathf.Tau, new Color(colour, Mathf.Sqrt(1 - part) * AllyMarks.Fades(now, mark)));
                }
                AllyMarks.Alarm(this, at, 15, new Color(colour, AllyMarks.Fades(now, mark)));
                continue;
            }
            if (mark.Kind == MarkKind.There) { Round(at, radius, 0, Mathf.Tau, colour); AllyMarks.Flag(this, at + new Vector2(-2, 6), 15, colour); continue; }
            Vector2 army = mark.From < 0 ? at : At(Battle.GroundOf(mark.From)), way = army - at;
            float from = way.Length() < 1 ? 0 : way.Angle();
            Round(at, radius, from + 0.6f, from + Mathf.Tau - 0.6f, colour);
            // A thin line from the army, with arrows that run along it.
            float length = way.Length() - radius;
            if (length < 6) continue;
            way = way.Normalized();
            DrawLine(at + way * radius, army, new Color(Dark, 0.7f), 5, true);
            DrawLine(at + way * radius, army, new Color(colour, 0.9f), 1.8f, true);
            for (float far = 14 - (float)(Clock * 14 % 14); far < length; far += 14)
            {
                Vector2 tip = at + way * (radius + far), side = way.Orthogonal() * 3.6f;
                DrawPolyline([tip + way * 4 + side, tip, tip + way * 4 - side], colour, 2.4f, true);
            }
        }

        void Round(Vector2 middle, float radius, float from, float to, Color colour)
        {
            DrawArc(middle, radius, from, to, 32, new Color(Dark, 0.8f * colour.A), 6, true);
            DrawArc(middle, radius, from, to, 32, colour, 2.8f, true);
        }
    }
}
