using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The marks of allies, the only thing they ever say. Each has the colour of its player. On my way: an open ring, and arrows
/// that run into it from where the army comes. I am there: a closed ring with a flag. Come and help me: rings that run outwards from a mark
/// of exclamation. The small map shows the same: see Minimap.Allies.cs.
/// </summary>
public sealed partial class AllyMarks(Hud hud) : HudPart(hud)
{
    private const float Radius = 23, LeastPoints = 34; // m on the ground, and on the screen when the camera is far away

    /// <summary>The marks drawn on the ground in this frame, for the self-test.</summary>
    public int Shown { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Shown = 0;
        if (Battle.Asking != Battle.Nobody)
            foreach (WishView wish in now.Wishes) if (Battle.SignAt(wish.Place) is { } at) Wished(this, at, 15, Clock);
        for (int n = 0; n < now.Marks.Count; n++)
        {
            AllyMark mark = now.Marks[n];
            Vector3 place = mark.Target >= 0 && now.Alive[mark.Target] ? Battle.PlaceOf(mark.Target) : Battle.GroundOf(mark.Cell);
            if (Battle.SignAt(place) is not { } middle || !new Rect2(Vector2.Zero, Size).Grow(200).HasPoint(middle) || Battle.SignAt(place + Battle.Camera.GlobalBasis.X * Radius) is not { } side) continue;
            float bigger = Math.Max(1, LeastPoints / Math.Max(1, side.DistanceTo(middle))), radius = (Radius + 5 * Before(now, n) + (mark.Target >= 0 ? Battle.Match.World.Types[now.Type[mark.Target]].Wide : 0)) * bigger;
            Color colour = ColourOf(mark.Player);
            Shown++;
            switch (mark.Kind)
            {
                case MarkKind.Asks:
                    for (int wave = 0; wave < 3; wave++)
                    {
                        float part = (float)((Clock * 0.55 + wave / 3.0) % 1);
                        Arc(place, radius * (0.2f + 1.9f * part), 0, Mathf.Tau, new Color(colour, Mathf.Sqrt(1 - part) * Fades(now, mark)), 5);
                    }
                    Alarm(this, middle, 34, new Color(colour, Fades(now, mark)));
                    break;
                case MarkKind.There:
                    Arc(place, radius, 0, Mathf.Tau, colour);
                    Flag(this, middle, 52, colour);
                    break;
                default:
                    // The gap is where they come from.
                    float from = mark.From < 0 ? 0 : Toward(place, Battle.GroundOf(mark.From));
                    Arc(place, radius, from + 0.55f, from + Mathf.Tau - 0.55f, colour);
                    for (int arrow = 0; arrow < 3; arrow++)
                    {
                        float part = (float)((Clock * 0.45 + arrow / 3.0 + Before(now, n) / 6.0) % 1), far = radius * (2.7f - 2.1f * part);
                        Arrow(place, from, far, radius * 0.26f, new Color(colour, Mathf.Clamp(Math.Min(part * 4, (1 - part) * 5), 0, 1)));
                    }
                    break;
            }
        }
    }

    /// <summary>The colour of a player, light enough for a thin line on dark ground.</summary>
    internal static Color ColourOf(int player) => Sides.ColourOf(player) is var colour && colour.Luminance < 0.3f ? colour.Lightened(0.45f) : colour;

    /// <summary>How many marks stand at the same place already: each further one goes around them.</summary>
    internal static int Before(Snapshot now, int n) => Enumerable.Range(0, n).Count(m => now.Marks[m].Cell == now.Marks[n].Cell);

    /// <summary>How strong a ring still is: it goes away slowly at its end.</summary>
    internal static float Fades(Snapshot now, AllyMark mark) => Mathf.Clamp((Match.RingLasts - now.Tick + mark.Since) / (5f * Tide.TicksPerSecond), 0, 1);

    internal static float Toward(Vector3 place, Vector3 other) => new Vector2(other.X - place.X, other.Z - place.Z).Angle();

    /// <summary>What the player has asked for, only seen while he can take it back.</summary>
    internal static void Wished(CanvasItem on, Vector2 at, float size, double clock)
    {
        for (int n = 0; n < 4; n++)
        {
            float turn = n * Mathf.Pi / 2 + (float)clock * 0.6f;
            on.DrawArc(at, size, turn, turn + 0.9f, 10, new Color(Dark, 0.7f), 5, true);
            on.DrawArc(at, size, turn, turn + 0.9f, 10, Ink, 2.4f, true);
        }
    }

    /// <summary>A small flag that stands at a point: somebody is there.</summary>
    internal static void Flag(CanvasItem on, Vector2 foot, float high, Color colour)
    {
        Vector2 top = foot + Vector2.Up * high;
        Vector2[] cloth = [top, top + new Vector2(high * 0.68f, high * 0.22f), top + new Vector2(0, high * 0.46f)];
        on.DrawLine(foot, top, Dark, high * 0.17f, true);
        on.DrawPolyline([.. cloth, cloth[0]], Dark, high * 0.17f, true);
        on.DrawColoredPolygon(cloth, colour);
        on.DrawLine(foot, top, Ink, high * 0.07f, true);
    }

    /// <summary>A mark of exclamation on a disc: somebody needs help here.</summary>
    internal static void Alarm(CanvasItem on, Vector2 middle, float high, Color colour)
    {
        var dark = new Color(Dark, colour.A);
        on.DrawCircle(middle, high * 0.62f, dark, true, -1, true);
        on.DrawCircle(middle, high * 0.54f, colour, true, -1, true);
        on.DrawLine(middle + Vector2.Up * high * 0.32f, middle + Vector2.Down * high * 0.06f, dark, high * 0.15f, true);
        on.DrawCircle(middle + Vector2.Down * high * 0.27f, high * 0.09f, dark, true, -1, true);
    }

    private void Arc(Vector3 place, float radius, float from, float to, Color colour, float wide = 3.4f)
    {
        var points = new List<Vector2>();
        for (int n = 0; n <= 48; n++)
        {
            Vector2 way = Vector2.FromAngle(from + (to - from) * n / 48) * radius;
            if (Battle.SignAt(Battle.OnLand(place.X + way.X, place.Z + way.Y)) is not { } at) return;
            points.Add(at);
        }
        Stroke([.. points], colour, wide);
    }

    /// <summary>An arrowhead on the ground that points at the middle.</summary>
    private void Arrow(Vector3 place, float from, float far, float size, Color colour)
    {
        Vector2 way = Vector2.FromAngle(from), tip = new Vector2(place.X, place.Z) + way * far, back = tip + way * size, side = way.Orthogonal() * size;
        if (Battle.SignAt(Battle.OnLand(tip.X, tip.Y)) is { } t && Battle.SignAt(Battle.OnLand(back.X + side.X, back.Y + side.Y)) is { } a && Battle.SignAt(Battle.OnLand(back.X - side.X, back.Y - side.Y)) is { } b) Stroke([a, t, b], colour);
    }

    private void Stroke(Vector2[] line, Color colour, float wide = 4)
    {
        DrawPolyline(line, new Color(Dark, 0.6f * colour.A), wide + 3.5f, true);
        DrawPolyline(line, colour, wide, true);
    }
}
