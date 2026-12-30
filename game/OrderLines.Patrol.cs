using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The two orders that go on. A patrol there and back is a road with two lanes, a circle is one line with arrows one way. An
// escort is a dashed line to the friend, who has a ring around him. What the sea closes is no danger for a patrol: that point is
// left out, and the sign says so.
public sealed partial class OrderLines
{
    /// <summary>What was drawn last, for the self-test: points of patrols with the first one, whether one is a circle, points left out, and friends.</summary>
    public (int Points, bool Circle, int LeftOut, int Friends) StandingShown { get; private set; }

    private static bool GoesOn(Step[] steps) => steps.Any(s => s.Order.Kind is OrderKind.Patrol or OrderKind.Escort);

    /// <summary>To close a circle is a step, but it has no sign and so no number.</summary>
    private static int NumberOf(Step[] steps, int n) => n + 1 - steps.Take(n).Count(s => s.Closes);

    private void DrawStanding(Snapshot now, int[] units, Step[] steps, GroupRoute[] routes, float strength, bool details)
    {
        for (int n = 0; n < steps.Length; n++)
        {
            if (steps[n].Order.Kind == OrderKind.Escort) DrawEscort(now, units, steps, n, strength, details);
            if (steps[n].Order.Kind != OrderKind.Patrol) continue;
            int end = n;
            while (end < steps.Length && steps[end].Order.Kind == OrderKind.Patrol) end++;
            DrawPatrol(now, units, steps, n, end, routes, strength, details);
            n = end - 1;
        }
    }

    private void DrawPatrol(Snapshot now, int[] units, Step[] steps, int from, int to, GroupRoute[] routes, float strength, bool details)
    {
        Color colour = Of(OrderKind.Patrol);
        int start = Battle.StartOf(units, steps, from), last = start, next = from == 0 && Battle.RoundOf(units[0]) is { } round ? round.Next : -1;
        bool circle = steps[from..to].Any(s => s.Closes);
        // The step that closes the circle stands where it was given; more points can come after it. Its way is always the last one.
        foreach (Step step in steps[from..to].OrderBy(s => s.Closes))
        {
            bool known = false;
            foreach (GroupRoute route in routes)
            {
                if (Array.IndexOf(route.Steps, step) is not (>= 0 and var n)) continue;
                known = true;
                if (route.Legs[n].Points.Count == 0) continue; // left out: the way of the next step goes past it
                var line = new List<Vector2>();
                for (int k = 0; k < route.Lines[n].Length; k++)
                {
                    if (k % 3 != 0 && k != route.Lines[n].Length - 1) continue;
                    if (OnScreen(route.Lines[n][k]) is { } at) line.Add(at); else Finish();
                }
                Finish();

                void Finish() { if (line.Count > 1) if (circle) Way(line, colour, strength, false); else Lanes([.. line], colour, strength); line.Clear(); }
            }
            int cell = step.Closes ? start : step.Cell;
            if (!known && OnScreen(Battle.GroundOf(last)) is { } a && OnScreen(Battle.GroundOf(cell)) is { } b) if (circle) Way([a, b], colour, strength * 0.6f, false); else Lanes([a, b], colour, strength * 0.6f);
            last = cell;
        }

        int points = 1, left = 0;
        RouteLeg? closing = null;
        for (int n = from; n < to; n++)
        {
            Step step = steps[n];
            RouteLeg? leg = LegOf(step);
            if (step.Closes) { closing = leg; continue; }
            bool isNext = next == points++;
            if (OnScreen(Battle.GroundOf(step.Cell)) is not { } at) continue;
            bool blocked = leg is { Found: false, Blind: false }, dry = leg is { LeftOut: true };
            if (dry) left++;
            Color ring = blocked ? Bad : dry ? Sea : colour;
            DrawCircle(at, 14, new Color(isNext && !dry && !blocked ? colour : Dark, 0.9f * strength), true, -1, true);
            DrawArc(at, 14, 0, Mathf.Tau, 32, new Color(ring, strength), 2.5f, true);
            if (blocked || dry) Icon(this, blocked ? "blocked" : "wave", at, 18, new Color(ring, strength));
            else Plain(this, at + new Vector2(0, 6.5f), $"{NumberOf(steps, n)}", Kit.Small, new Color(isNext ? Dark : colour, strength), HorizontalAlignment.Center, Strong);
            Explain(at, leg, blocked, dry);
        }
        if (OnScreen(Battle.GroundOf(start)) is { } first)
        {
            // After another order the sign of that order is there already, so this one goes around it.
            bool shared = Battle.PlaceBefore(units, steps, from) >= 0, dry = closing is { LeftOut: true };
            if (dry) left++;
            float wide = shared ? 21 : 16;
            if (Battle.ClosesHere) DrawArc(first, wide + 5 + 3 * Mathf.Sin((float)Clock * 8), 0, Mathf.Tau, 36, new Color(Ink, strength), 3, true);
            if (!shared) DrawCircle(first, wide, new Color(Dark, 0.9f * strength), true, -1, true);
            DrawArc(first, wide, 0, Mathf.Tau, 36, new Color(dry ? Sea : colour, strength), 3, true);
            Vector2 sign = shared ? first + new Vector2(-19, -19) : first;
            if (shared) DrawCircle(sign, 11, new Color(Dark, 0.9f * strength), true, -1, true);
            Icon(this, circle ? "again" : "patrol", sign, shared ? 16 : 21, new Color(dry ? Sea : colour, strength));
            if (dry) Explain(first, closing, false, true);
        }
        StepsShown += points;
        StandingShown = (StandingShown.Points + points, StandingShown.Circle || circle, StandingShown.LeftOut + left, StandingShown.Friends);

        RouteLeg? LegOf(Step step) => routes.Where(r => r.Steps.Contains(step)).Select(r => r.Legs[Array.IndexOf(r.Steps, step)]).OrderByDescending(l => l.LeftOut).ThenByDescending(l => l.Arrive).FirstOrDefault();

        void Explain(Vector2 at, RouteLeg? leg, bool blocked, bool dry)
        {
            string text = blocked ? T("no way there") : dry ? T("skipped: water") : leg is { Blind: false } && leg.Arrive > now.Tick ? T($"in {Minutes(leg.Arrive - now.Tick)}") : "";
            if (text != "" && Speaks(at)) Plate(this, at + new Vector2(28, 6), text, Kit.Mark, new Color(blocked ? Bad : dry ? Sea : Ink, strength));
        }
    }

    /// <summary>The way there and back: two lanes with arrows, each on its right side.</summary>
    private void Lanes(Vector2[] points, Color colour, float strength)
    {
        if (points.Length < 2) return;
        const float apart = 4.5f, gap = 58;
        DrawPolyline(points, new Color(0, 0.03f, 0.05f, 0.6f * strength), 15, true);
        foreach (bool back in (ReadOnlySpan<bool>)[false, true])
        {
            Vector2[] way = back ? [.. points.Reverse()] : points;
            var lane = new Vector2[way.Length];
            for (int n = 0; n < way.Length; n++) lane[n] = way[n] - (way[Math.Min(n + 1, way.Length - 1)] - way[Math.Max(n - 1, 0)]).Normalized().Orthogonal() * apart;
            DrawPolyline(lane, new Color(colour, 0.9f * strength), 2.2f, true);
            float next = (float)(Clock * 40 % gap);
            for (int n = 1; n < lane.Length; n++)
            {
                Vector2 ahead = lane[n] - lane[n - 1];
                float length = ahead.Length();
                if (length < 0.01f) continue;
                ahead /= length;
                foreach (float along in OnPicture(GetViewportRect().Grow(40), lane[n - 1], ahead, length, gap, ref next))
                {
                    Vector2 at = lane[n - 1] + ahead * along, side = ahead.Orthogonal() * 4.5f;
                    DrawColoredPolygon([at - ahead * 5 + side, at + ahead * 6, at - ahead * 5 - side], new Color(colour.Lightened(0.35f), strength));
                }
            }
        }
    }

    private void DrawEscort(Snapshot now, int[] units, Step[] steps, int n, float strength, bool details)
    {
        Step step = steps[n];
        int friend = step.Order.Target;
        if (step.Gone || !now.Alive[friend]) return;
        Color colour = Of(OrderKind.Escort);
        UnitType type = Battle.Match.World.Types[now.Type[friend]];
        Vector3 place = Battle.PlaceOf(friend);
        // A ring on the ground around him.
        float reach = (type.IsBuilding ? Math.Max(type.Wide, type.Deep) : type.Reach / 1000f) + 1.5f;
        Vector2?[] around = [.. Enumerable.Range(0, 33).Select(k => OnScreen(place + new Vector3(Mathf.Cos(k * Mathf.Tau / 32), 0, Mathf.Sin(k * Mathf.Tau / 32)) * reach))];
        if (around.Any(p => p == null) || OnScreen(place) is not { } middle) return;
        Vector2[] ring = [.. around.Select(p => p!.Value)];
        int before = Battle.PlaceBefore(units, steps, n);
        Vector3[] starts = before >= 0 ? [Battle.GroundOf(before)] : [.. units.Where(i => i != friend).OrderBy(i => now.Place[i].DistanceSquaredTo(place)).Take(12).Select(Battle.PlaceOf)];
        foreach (Vector3 start in starts)
        {
            if (OnScreen(start) is not { } from) continue;
            Vector2 to = ring.MinBy(p => p.DistanceSquaredTo(from));
            if (from.DistanceTo(middle) > to.DistanceTo(middle) + 8) Dashes(from, to, colour, strength);
        }
        DrawPolyline(ring, new Color(0, 0.03f, 0.05f, 0.5f * strength), 6, true);
        DrawPolyline(ring, new Color(colour, strength), 2.5f, true);
        Vector2 sign = ring.MaxBy(p => p.X + p.Y) + new Vector2(8, 8);
        DrawCircle(sign, 15, new Color(Dark, 0.9f * strength), true, -1, true);
        DrawArc(sign, 15, 0, Mathf.Tau, 32, new Color(colour, strength), 2.5f, true);
        Icon(this, "escort", sign, 20, new Color(colour, strength));
        if (steps.Length > 1)
        {
            Vector2 corner = sign + new Vector2(13, -13);
            DrawCircle(corner, 9, new Color(colour, strength), true, -1, true);
            Plain(this, corner + new Vector2(0, 5.5f), $"{NumberOf(steps, n)}", Kit.Mark, new Color(Dark, strength), HorizontalAlignment.Center, Strong);
        }
        if (Speaks(sign)) Plate(this, sign + new Vector2(30, 6), T($"stay with {type.Name}"), Kit.Mark, new Color(Ink, strength));
        StepsShown++;
        StandingShown = StandingShown with { Friends = StandingShown.Friends + 1 };
    }

    private void Dashes(Vector2 from, Vector2 to, Color colour, float strength)
    {
        const float dash = 13, gap = 22;
        float length = from.DistanceTo(to);
        Vector2 way = (to - from) / Math.Max(0.01f, length);
        float next = (float)(Clock * 30 % gap) - gap;
        foreach (float at in OnPicture(GetViewportRect().Grow(40), from, way, length, gap, ref next))
        {
            Vector2 a = from + way * Math.Max(0, at), b = from + way * Math.Clamp(at + dash, 0, length);
            if (a.DistanceTo(b) < 1) continue;
            DrawLine(a, b, new Color(0, 0.03f, 0.05f, 0.5f * strength), 6, true);
            DrawLine(a, b, new Color(colour, 0.95f * strength), 2.8f, true);
        }
    }

    /// <summary>While the next point of a patrol is looked for: from the last one to the mouse.</summary>
    private void DrawTrail(Snapshot now)
    {
        if (Battle.Pending != OrderKind.Patrol || Battle.Intent() is not { Kind: OrderKind.Patrol, Cell: >= 0 } aim) return;
        foreach (IGrouping<long, int> group in Battle.Selected.Where(i => now.Kind[i] != Mover.Fixed).GroupBy(i => aim.Later || Battle.ClosesHere ? Battle.Book.KeyOf(i) : 0))
        {
            int[] units = [.. group];
            Step[] steps = aim.Later || Battle.ClosesHere ? [.. Battle.Book.Of(units[0])] : [];
            int from = steps.LastOrDefault() is { Order.Kind: OrderKind.Patrol } && steps.LastOrDefault(s => !s.Closes) is { } last ? last.Cell : Battle.StartOf(units, steps, steps.Length), run = steps.Length;
            while (run > 0 && steps[run - 1].Order.Kind == OrderKind.Patrol) run--;
            int to = Battle.ClosesHere ? Battle.StartOf(units, steps, run) : aim.Cell;
            if (OnScreen(Battle.GroundOf(from)) is { } a && OnScreen(Battle.GroundOf(to)) is { } b) Dashes(a, b, Of(OrderKind.Patrol), 0.6f);
        }
    }
}
