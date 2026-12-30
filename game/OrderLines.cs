using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Shows what the selected units will do next: the real way of each group, a sign at every step with the time of arrival, and
/// red wherever the sea gets there first or cuts off the way back.
/// </summary>
public sealed partial class OrderLines(Hud hud) : HudPart(hud)
{
    private const float Fresh = 2.5f; // seconds that a new order stays clear

    /// <summary>What was drawn last, for the self-test.</summary>
    public int StepsShown { get; private set; }
    public bool RedShown { get; private set; }

    protected override void Paint(Snapshot now)
    {
        StepsShown = 0;
        RedShown = false;
        StandingShown = default;
        bool details = Battle.ShowsPlans;
        float fresh = Mathf.Clamp((Fresh - (float)Battle.SinceOrder) / 0.6f, 0, 1);
        var signs = new List<(Step Step, int Number, RouteLeg? Leg)>();
        foreach (IGrouping<long, int> group in Battle.Selected.Where(i => Battle.Book.Of(i).Count > 0).GroupBy(Battle.Book.KeyOf))
        {
            Step[] steps = [.. Battle.Book.Of(group.First())];
            GroupRoute[] routes = [.. Battle.Routes.Groups.Where(r => r.Steps.Length > 0 && group.Contains(r.Units[0]))];
            bool danger = routes.Any(r => r.Legs.Any(l => l.Risk != Risk.None));
            float strength = details ? 1 : Math.Max(fresh, GoesOn(steps) ? 0.92f : danger ? 0.75f : steps.Length > 1 ? 0.5f : 0);
            if (strength < 0.02f) continue;
            foreach (GroupRoute route in routes) DrawRoute(route, steps, strength);
            if (routes.Length == 0) DrawStraight(group, steps, strength); // the answer is not back yet
            DrawStanding(now, [.. group], steps, routes, strength, details);
            for (int n = 0; n < steps.Length; n++)
            {
                if (steps[n].Order.Kind is OrderKind.Patrol or OrderKind.Escort) continue; // see OrderLines.Patrol.cs
                // The slowest type decides when the step is done.
                RouteLeg? leg = routes.Where(r => r.Steps.Contains(steps[n])).Select(r => r.Legs[Array.IndexOf(r.Steps, steps[n])]).MaxBy(l => l.Arrive);
                if (signs.All(s => s.Step != steps[n])) signs.Add((steps[n], NumberOf(steps, n), leg));
            }
            foreach ((Step step, int number, RouteLeg? leg) in signs) DrawSign(now, step, number, leg, Battle.PlaceBefore([.. group], steps, Array.IndexOf(steps, step)), steps.Length > 1, details, strength);
            StepsShown += signs.Count;
            signs.Clear();
        }
        DrawTrail(now);
    }

    /// <summary>The signs say what, their colour how it stands. The words are there for all with the key for plans, else only for the sign under the mouse.</summary>
    // Beside the mouse stands what a click would do: two at one place cannot be read.
    private bool Speaks(Vector2 sign) => Battle.ShowsPlans || Hud.Part<PointerAdvice>().Said == "" && !Battle.PointerOnScreen && sign.DistanceTo(Hud.Mouse) < 40;

    private Vector2? OnScreen(Vector3 place) => Battle.SignAt(place);

    private void DrawRoute(GroupRoute route, Step[] steps, float strength)
    {
        Snapshot now = Battle.Now;
        for (int n = 0; n < route.Legs.Count; n++)
        {
            RouteLeg leg = route.Legs[n];
            if (!steps.Contains(route.Steps[n]) || leg.Points.Count == 0 || leg.Kind is OrderKind.Patrol or OrderKind.Escort) continue;
            Color colour = Of(leg.Kind);
            // The first part of the first leg is behind the unit already.
            int from = 0;
            if (n == 0)
            {
                Vector3 here = now.Place[route.Units[0]];
                int near = Math.Min(leg.Points.Count, 1 + (now.Tick - route.Tick) / 2);
                from = Enumerable.Range(0, near + 1).MinBy(k => new Vector2(route.Lines[0][k].X - here.X, route.Lines[0][k].Z - here.Z).LengthSquared());
            }
            var line = new List<Vector2>();
            Risk risk = Risk.None;
            for (int k = from; k < route.Lines[n].Length; k++)
            {
                Risk next = leg.Points[Math.Min(k, leg.Points.Count - 1)].Risk;
                bool turns = k > from && next != risk;
                // A long way needs no point for every two metres, and nobody has to ask where the others are on the screen.
                if (!turns && k != from && k != route.Lines[n].Length - 1 && (k - from) % 3 != 0) continue;
                if (OnScreen(route.Lines[n][k]) is not { } at) { Finish(); risk = next; continue; }
                line.Add(at);
                if (turns) { Finish(); line.Add(at); }
                risk = next;
            }
            Finish();
            if (leg.WaitAt >= 0 && OnScreen(route.Lines[n][leg.WaitAt]) is { } waits)
            {
                DrawCircle(waits, 13, new Color(Dark, 0.85f * strength));
                Icon(this, "wait", waits, 17, new Color(Gold, strength));
                if (Speaks(waits)) Plate(this, waits + new Vector2(24, 6), T($"waits {Minutes(leg.Wait)} for the sea"), Kit.Mark, new Color(Gold, strength));
            }

            void Finish()
            {
                if (line.Count > 1) Way(line, risk == Risk.None ? colour : Danger, strength, risk != Risk.None);
                if (line.Count > 1 && risk != Risk.None) RedShown = true;
                line.Clear();
            }
        }
    }

    /// <summary>A line with a dark edge and arrows that run along it, so that the direction is clear.</summary>
    private void Way(List<Vector2> line, Color colour, float strength, bool danger)
    {
        Vector2[] points = [.. line];
        DrawPolyline(points, new Color(0, 0.03f, 0.05f, 0.5f * strength), danger ? 7 : 6, true);
        DrawPolyline(points, new Color(colour, 0.9f * strength), danger ? 3.5f : 2.5f, true);
        const float gap = 64;
        float next = (float)(Clock * 46 % gap);
        for (int n = 1; n < points.Length; n++)
        {
            Vector2 way = points[n] - points[n - 1];
            float length = way.Length();
            if (length < 0.01f) continue;
            way /= length;
            foreach (float along in OnPicture(GetViewportRect().Grow(40), points[n - 1], way, length, gap, ref next))
            {
                Vector2 at = points[n - 1] + way * along, side = way.Orthogonal() * 5;
                DrawPolyline([at - way * 5 + side, at + way * 2, at - way * 5 - side], new Color(colour.Lightened(0.35f), strength), 2.5f, true);
            }
        }
    }

    /// <summary>
    /// Where arrows stand on a piece of a line: only those that are on the picture. A place just before the eye lies millions of points away
    /// on the screen, and an arrow for each 64 of them stopped the game for minutes.
    /// </summary>
    /// <param name="next">Where the first one stands, and afterwards where the first one of the next piece does.</param>
    internal static List<float> OnPicture(Rect2 picture, Vector2 from, Vector2 way, float length, float gap, ref float next)
    {
        List<float> all = [];
        double first = Math.Max(0, next), last = length;
        for (int axis = 0; axis < 2; axis++)
        {
            double low = picture.Position[axis] - (double)from[axis], high = picture.End[axis] - (double)from[axis];
            if (Math.Abs(way[axis]) < 0.0001f) { if (low > 0 || high < 0) last = -1; continue; }
            first = Math.Max(first, Math.Min(low / way[axis], high / way[axis]));
            last = Math.Min(last, Math.Max(low / way[axis], high / way[axis]));
        }
        for (double at = next + Math.Ceiling(Math.Max(0, first - next) / gap) * gap; at <= last && at < length; at += gap) all.Add((float)at);
        next = (float)(next + Math.Ceiling(Math.Max(0, (double)length - next) / gap) * gap - length);
        return all;
    }

    private void DrawStraight(IEnumerable<int> group, Step[] steps, float strength)
    {
        Vector3 middle = group.Aggregate(Vector3.Zero, (sum, i) => sum + Battle.PlaceOf(i)) / group.Count();
        Vector2? from = OnScreen(middle);
        foreach (Step step in steps)
        {
            if (step.Order.Kind == OrderKind.Patrol) { from = OnScreen(Battle.GroundOf(Battle.PlaceBefore([.. group], steps, Array.IndexOf(steps, step) + 1))); continue; }
            if (step.Cell < 0 || step.OnTheSpot) continue;
            Vector2? to = OnScreen(Battle.GroundOf(step.Cell));
            if (step.Order.Kind == OrderKind.Escort) { from = to; continue; }
            if (from is { } a && to is { } b) Way([a, b], Of(step.Order.Kind), strength * 0.6f, false);
            from = to;
        }
    }

    private void DrawSign(Snapshot now, Step step, int number, RouteLeg? leg, int before, bool many, bool details, float strength)
    {
        // Some steps have no place of their own: they happen where the one before ends.
        int cell = step.OnTheSpot ? leg is { Blind: false } ? leg.Goal : before : step.Order.Kind == OrderKind.Retreat ? leg is { Found: true, Blind: false } ? leg.Goal : -1 : step.Cell;
        if (cell < 0) return;
        Color colour = leg is { Found: false } || leg?.Risk is Risk.SeaFirst or Risk.NoWayBack ? Danger : Of(step.Order.Kind);
        if (step.Order.CellEnd >= 0 && OnScreen(Battle.GroundOf(step.Order.Cell)) is { } a && OnScreen(Battle.GroundOf(step.Order.CellEnd)) is { } b)
        {
            DrawLine(a, b, new Color(0, 0.03f, 0.05f, 0.5f * strength), 7, true);
            DrawLine(a, b, new Color(colour, strength), 3, true);
        }
        if (OnScreen(Battle.GroundOf(cell)) is not { } at) return;
        if (step.OnTheSpot) at.Y -= 38;
        DrawCircle(at, 15, new Color(Dark, 0.85f * strength), true, -1, true);
        DrawArc(at, 15, 0, Mathf.Tau, 32, new Color(colour, strength), 2.5f, true);
        Icon(this, leg is { Found: false } ? "blocked" : Icons.Of(step.Order.Kind), at, 19, new Color(colour, strength));
        if (many)
        {
            Vector2 corner = at + new Vector2(13, -13);
            DrawCircle(corner, 9, new Color(colour, strength), true, -1, true);
            Plain(this, corner + new Vector2(0, 5.5f), $"{number}", Kit.Mark, new Color(Dark, strength), HorizontalAlignment.Center, Strong);
        }
        bool sea = step.Order.Kind == OrderKind.AwaitTide; // that time is known to everybody
        if (sea)
        {
            // Counted from now, because the time of arrival would tell how far an unknown way is.
            int turns = Battle.Tides.Still ? 0 : Battle.Tides.TicksUntil((TidePhase)step.Order.Cell, now.Tick);
            if (turns > 0 && Speaks(at)) Plate(this, at + new Vector2(30, 1), T($"{TideClock.NameOf((TidePhase)step.Order.Cell)} in {Minutes(turns)}"), Kit.Mark, new Color(Ink, strength));
            return;
        }
        if (leg == null || leg.Blind || !Speaks(at)) return;
        Plate(this, at + new Vector2(30, 1), leg.Found ? T($"in {Minutes(Math.Max(0, leg.Arrive - now.Tick))}") : T("no way there"), Kit.Mark, new Color(leg.Found ? Ink : Bad, strength));
        if (Warning(leg) is { } warning) Plate(this, at + new Vector2(30, 24), warning, Kit.Mark, new Color(leg.Risk == Risk.SeaFirst && leg.Wait > 0 ? Gold : Bad, strength)); // who waits is not lost
    }

    private string? Warning(RouteLeg leg) => leg.Risk switch
    {
        Risk.NoWayBack => T("no way back before the sea turns"),
        Risk.SeaFirst when leg.Wait > 0 => T("waits for the sea"),
        Risk.SeaFirst => T("crosses closed water"),
        _ => null,
    };
}
