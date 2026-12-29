using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The hand that draws the plan: while the key is held the mouse is a piece of chalk, on the ground as on the small map. Left draws, right takes back.
/// And what stands beside a drawing: the time until low water on an arrow that waits, and who comes along. docs/war-plan.md
/// </summary>
public sealed partial class PlanPen(Hud hud) : HudPart(hud)
{
    private const float Near = 24;                  // points on the screen
    private bool _onMap, _took;
    private double _since = -1;
    private Vector2? _tapped;

    /// <summary>The signs in this picture, for the self-test: the time on arrows that wait, and friends who come along.</summary>
    public int Times { get; private set; }
    public int Friends { get; private set; }

    private Minimap SmallMap => Hud.Part<Minimap>();
    private Vector2? PlaceAt(Vector2 point, bool map) => map ? SmallMap.PlaceNear(point) is var far ? new Vector2(far.X, far.Z) : null : Battle.GroundUnder(point) is { } ground ? new Vector2(ground.X, ground.Z) : null;

    public override void _Input(InputEvent input)
    {
        if (!IsVisibleInTree() || Battle.Paused || input is not InputEventMouse || !Battle.PenDown && !_took && !Battle.Draws) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press when Battle.Draws:
                _onMap = SmallMap.PlaceAt(press.Position) != null;
                if (!_onMap && Hud.Covers(press.Position)) return; // a panel
                _took = true;
                if (PlaceAt(press.Position, _onMap) is { } begin) Battle.PenAt(begin, true);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when _took: _took = false; Battle.PenUp(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } wipe when Battle.Draws:
                bool map = SmallMap.PlaceAt(wipe.Position) != null;
                if (wipe.Pressed) Battle.WipeAt(PlaceAt(wipe.Position, map), map ? SmallMap.Metres(9) : MetresFor(wipe.Position));
                break;
            case InputEventMouseMotion motion when Battle.PenDown: if (PlaceAt(motion.Position, _onMap) is { } place) Battle.PenAt(place, false); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>How many metres of the ground lie under some points of the screen there.</summary>
    private float MetresFor(Vector2 point) => Battle.GroundUnder(point) is { } a && Battle.GroundUnder(point + new Vector2(Near, 0)) is { } b ? a.DistanceTo(b) : 10;

    public override void _Process(double delta)
    {
        // A tap of the key is the sign "look here" for friends, as long as nothing was drawn meanwhile.
        bool holds = Battle.CanSign && !Battle.Paused && Keys.Holds(Act.Draw);
        if (holds && _since < 0) (_since, _tapped) = (Clock, Hud.Mouse);
        else if (holds && Battle.PenDown) _tapped = null;
        else if (!holds && _since >= 0)
        {
            if (Clock - _since < 0.2 && _tapped is { } point) Battle.ShowSign(Together.SignKind.Look, SmallMap.PlaceAt(point) ?? (Battle.PointerOnScreen ? null : Battle.GroundUnder(point)));
            (_since, _tapped) = (-1, null);
        }
        base._Process(delta);
    }

    protected override void Paint(Snapshot now)
    {
        (Times, Friends) = (0, 0);
        foreach (Battle.Sketch sketch in Battle.Sketches)
        {
            if (sketch.View is not { } plan || Battle.StrengthOf(sketch) is not (> 0.02f and var strength)) continue;
            if (Battle.Waits(sketch) && Middle(sketch) is { } middle) PaintTime(middle, plan.Due - now.Tick, AllyMarks.ColourOf(plan.Player), strength);
            if (plan.Coming != 0 && Foot(sketch) is { } foot) PaintFriends(foot, plan, strength);
        }
    }

    /// <summary>The place on the line that is nearest to its middle and can be seen.</summary>
    private Vector2? Middle(Battle.Sketch sketch)
    {
        float gone = 0;
        Vector2? best = null;
        float least = float.MaxValue;
        for (int n = 1; n < sketch.Points.Length; n++)
        {
            Vector2 a = sketch.Points[n - 1], b = sketch.Points[n];
            float piece = a.DistanceTo(b);
            for (float far = 0; far < piece; far += 12)
            {
                Vector2 at = a.Lerp(b, far / piece);
                float off = Math.Abs(gone + far - sketch.Length / 2);
                if (off < least && Battle.SignAt(Battle.OnLand(at.X, at.Y)) is { } point && new Rect2(Vector2.Zero, Size).HasPoint(point) && !Hud.IsUnderPanel(new Rect2(point - new Vector2(64, 24), new Vector2(128, 48)))) (best, least) = (point, off);
            }
            gone += piece;
        }
        return best;
    }

    private Vector2? Foot(Battle.Sketch sketch)
    {
        Vector2 at = sketch.Kind == PlanKind.Go ? sketch.Points[^1] : sketch.Points.MaxBy(p => p.Y);
        if (Battle.SignAt(Battle.OnLand(at.X, at.Y)) is not { } point) return null;
        // Beyond the tip, so that it does not cover where the arrow points.
        var beside = new Vector2(0, 20);
        if (sketch.Kind == PlanKind.Go && at.MoveToward(sketch.Points[^2], 10) is var back && Battle.SignAt(Battle.OnLand(back.X, back.Y)) is { } before) beside = (point - before).Normalized() * new Vector2(62, 34);
        return point + beside is var place && new Rect2(Vector2.Zero, Size).HasPoint(place) && !Hud.IsUnderPanel(new Rect2(place - new Vector2(40, 20), new Vector2(80, 40))) ? place : null;
    }

    /// <summary>The sign for waiting for the sea, and how long.</summary>
    private void PaintTime(Vector2 middle, int left, Color colour, float strength)
    {
        Times++;
        string time = Minutes(left + Tide.TicksPerSecond - 1);
        float wide = Wide(time, Kit.Title, Title) + 56;
        var plate = new Rect2(middle - new Vector2(wide / 2, 19), new Vector2(wide, 38));
        bool soon = left < 10 * Tide.TicksPerSecond;
        Plate(plate, new Color(Dark, 0.86f * strength), new Color(soon ? Gold : colour, strength));
        Icon(this, "o-wait", new Vector2(plate.Position.X + 25, middle.Y), 27, new Color(soon ? Gold : Sea, strength));
        Plain(this, new Vector2(plate.Position.X + 43, middle.Y + 10), time, Kit.Title, new Color(soon ? Gold : Ink, strength), font: Title);
    }

    /// <summary>Who comes along: a flag in his colour when he is there, and arrows as long as he is on his way.</summary>
    private void PaintFriends(Vector2 foot, PlanView plan, float strength)
    {
        int count = System.Numerics.BitOperations.PopCount((uint)plan.Coming), n = 0;
        for (int p = 0; p < World.MostPlayers; p++)
        {
            if ((plan.Coming >> p & 1) == 0) continue;
            Friends++;
            Vector2 at = foot + new Vector2((n++ - (count - 1) / 2f) * 36, 0);
            Comes(this, at, 15, AllyMarks.ColourOf(p) with { A = strength }, (plan.There >> p & 1) != 0, (float)Clock);
        }
    }

    internal static void Comes(CanvasItem on, Vector2 at, float radius, Color colour, bool there, float clock)
    {
        var dark = new Color(Dark, colour.A);
        on.DrawCircle(at, radius + 2.5f, colour, true, -1, true);
        on.DrawCircle(at, radius, dark, true, -1, true);
        if (there) { AllyMarks.Flag(on, at + new Vector2(-radius * 0.36f, radius * 0.62f), radius * 1.3f, colour); return; }
        float part = radius / 15;
        for (int k = 0; k < 2; k++)
        {
            float x = (k * 7 - 7) * part;
            on.DrawPolyline([at + new Vector2(x, -6 * part), at + new Vector2(x + 6 * part, 0), at + new Vector2(x, 6 * part)], colour with { A = colour.A * (0.72f + 0.28f * Mathf.Sin(clock * 6 - k * 1.5f)) }, 2.8f * part, true);
        }
    }

    private void Plate(Rect2 box, Color inside, Color edge)
    {
        float round = box.Size.Y / 2;
        Vector2 a = box.Position + new Vector2(round, round), b = box.End - new Vector2(round, round);
        DrawCircle(a, round + 2, edge, true, -1, true);
        DrawCircle(b, round + 2, edge, true, -1, true);
        DrawRect(new Rect2(a.X, box.Position.Y - 2, b.X - a.X, box.Size.Y + 4), edge);
        DrawCircle(a, round, inside with { A = edge.A }, true, -1, true);
        DrawCircle(b, round, inside with { A = edge.A }, true, -1, true);
        DrawRect(new Rect2(a.X, box.Position.Y, b.X - a.X, box.Size.Y), inside with { A = edge.A });
    }
}

// The same on the small map.
public sealed partial class Minimap
{
    /// <summary>The ground under a point of the screen, or the nearest place of the map when the hand has slipped off it.</summary>
    internal Vector3 PlaceNear(Vector2 point) => OnMap(point) is var at ? new Vector3(at.X, 0, at.Y) : default;
    /// <summary>So many metres are some points of the small map.</summary>
    internal float Metres(float points) => points * _size.X / MapBox.Size.X;

    private void PaintPlans(Rect2 box, Vector2 scale)
    {
        foreach (Battle.Sketch way in Battle.Threats)
            if (way.Gone == null) ChalkMap.Paint(this, [.. ChalkLine.Smooth(way.Points, false).Select(p => box.Position + p * scale)], PlanKind.Go, Battle.ChalkOf(way.Player) with { A = 0.9f }, 1, Battle.ThreatFill, 2.2f, 0.35f, 0.75f);
        foreach (Battle.Sketch sketch in Battle.Sketches)
        {
            float strength = Battle.StrengthOf(sketch), grown = Math.Min(1, Battle.GrownOf(sketch));
            if (strength < 0.02f || sketch.Points.Length < 2) continue;
            Vector2[] line = [.. (sketch.Kind is PlanKind.Go or PlanKind.Hold ? ChalkLine.Smooth(sketch.Points, sketch.Kind == PlanKind.Hold) : sketch.Points).Select(p => box.Position + p * scale)];
            ChalkMap.Paint(this, line, sketch.Kind, Battle.ChalkOf(sketch.Player) with { A = strength }, grown, Battle.Waits(sketch) ? Battle.FillOf(sketch) : 1);
        }
    }
}

/// <summary>A drawing of the plan on a picture of the map: on the small map of the battle, and before the match on that of the coast.</summary>
internal static class ChalkMap
{
    public static void Paint(CanvasItem on, Vector2[] line, PlanKind? kind, Color colour, float grown, float fill, float wide = 2.6f, float rim = 0.72f, float hollow = 0.42f, float edge = 3)
    {
        Color chalk = colour.Lerp(Colors.White, 0.22f) with { A = colour.A }, dark = new(Dark, rim * colour.A);
        if (kind == PlanKind.Avoid) { Stroke([line[0], line[1]]); Stroke([line[2], line[3]]); return; }
        if (kind == PlanKind.Hold && line.Length > 3) on.DrawColoredPolygon(line[..^1], new Color(chalk, 0.16f * colour.A));
        Vector2[] seen = Part(line, grown);
        if (seen.Length < 2) return;
        Vector2[][] head = kind == PlanKind.Go && grown > 0.98f ? [Side(0.62f), Side(-0.62f)] : [];
        on.DrawPolyline(seen, dark, wide + edge, true);
        foreach (Vector2[] side in head) on.DrawPolyline(side, dark, wide + edge, true);
        if (fill < 1)
        {
            // Hollow, and what is full grows from its foot.
            on.DrawPolyline(seen, chalk with { A = hollow * colour.A }, wide * 0.7f, true);
            if (Part(line, fill * grown) is { Length: > 1 } full) on.DrawPolyline(full, chalk, wide + 0.6f, true);
        }
        else on.DrawPolyline(seen, chalk, wide, true);
        foreach (Vector2[] side in head) on.DrawPolyline(side, chalk with { A = colour.A }, wide, true);

        void Stroke(Vector2[] one) { on.DrawPolyline(one, dark, wide + edge + 0.4f, true); on.DrawPolyline(one, chalk, wide + 0.4f, true); }

        Vector2[] Side(float turn)
        {
            Vector2 tip = line[^1], back = tip;
            for (int n = line.Length - 2; n >= 0 && back.DistanceTo(tip) < 7; n--) back = line[n];
            return [tip, tip + (back - tip).Normalized().Rotated(turn) * wide * 4];
        }
    }

    /// <summary>The beginning of a line, so much of it.</summary>
    private static Vector2[] Part(Vector2[] line, float share)
    {
        if (share >= 1) return line;
        float whole = 0;
        for (int n = 1; n < line.Length; n++) whole += line[n].DistanceTo(line[n - 1]);
        float left = whole * share;
        var part = new List<Vector2> { line[0] };
        for (int n = 1; n < line.Length && left > 0; n++)
        {
            float piece = line[n].DistanceTo(line[n - 1]);
            part.Add(piece <= left || piece < 0.01f ? line[n] : line[n - 1].Lerp(line[n], left / piece));
            left -= piece;
        }
        return part.Count > 1 ? [.. part] : [];
    }
}
