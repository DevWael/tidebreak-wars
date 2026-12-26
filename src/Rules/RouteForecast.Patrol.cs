namespace TidebreakWars.Rules;

// The forecast of a patrol: one leg for each of its steps, in both directions the same way.
public sealed partial class RouteForecast
{
    private const int LongWait = 15 * Tide.TicksPerSecond; // as in World.Patrol.cs: for longer than this nobody waits for the sea

    /// <summary>One round of a patrol. Afterwards start is its first point, and tick the end of the round.</summary>
    /// <param name="cells">The points after the first one. -1 closes the circle.</param>
    private List<RouteLeg> GoRound(int team, UnitType type, ref int start, ref int tick, int[] cells, Round? running, Func<int, bool>? knows, ref bool unsure)
    {
        int first = running?.Start ?? start;
        int[] points = [first, .. cells.Where(c => c >= 0)];
        bool circle = cells.Contains(-1) && points.Length > 2;
        int count = points.Length;
        int[] arrives = new int[count], stands = new int[count]; // when it comes to each point, and the cell where it is then
        stands[0] = start;
        bool[] left = new bool[count];
        var ways = new RouteLeg?[count + 1]; // the way to each point from the one before, and at the end the way back to the first
        int at = start, from = running == null ? 0 : -1, now = tick;
        bool blind = unsure, never = false;
        foreach (int next in Visits(count, circle, running))
        {
            if (left[next] || next == from) continue;
            int edge = from < 0 ? -1 : circle && next < from ? count : Math.Max(from, next);
            if (edge >= 0 && ways[edge] is { } known) { (at, from, now) = (stands[next], next, now + known.Arrive); continue; } // the same way back
            RouteLeg leg = Step(team, type, at, now, OrderKind.Patrol, points[next]) with { From = at };
            if (knows != null) leg = Veil(leg, knows, blind);
            else if (blind) leg = leg with { Blind = true };
            blind |= leg.Blind;
            int end = leg.Points.Count > 0 ? leg.Points[^1].Cell : at;
            if (!leg.Blind && (!leg.Found || leg.Wait > LongWait || world.IsTrap(team, type.Index, end, leg.Arrive)))
            {
                left[next] = true;
                never |= !leg.Found;
                if (next > 0) ways[next] ??= leg with { Points = [], LeftOut = leg.Found, Wait = 0, WaitAt = -1 };
                continue;
            }
            if (arrives[next] == 0) arrives[next] = leg.Arrive;
            if (edge >= 0)
            {
                bool turned = !circle && next < from;
                RoutePoint[] way = [.. leg.Points.Select(p => p with { Risk = Risk.None })];
                if (turned && way.Length > 0) way = [.. way.SkipLast(1).Reverse(), new RoutePoint(at, now, Risk.None)];
                // Here Arrive is how long it takes. The true time comes below.
                ways[edge] = leg with { Points = way, From = turned ? end : at, Arrive = leg.Arrive - now, Wait = 0, WaitAt = -1 };
            }
            (at, from, now) = (stands[next] = end, next, leg.Arrive);
        }
        // Without a circle it goes the same way back.
        int lasts = circle || running != null ? now - tick : 2 * (now - tick);
        var legs = new List<RouteLeg>();
        int point = 0;
        foreach (int cell in cells)
        {
            int n = cell >= 0 ? ++point : count;
            int arrive = n < count ? arrives[n] : arrives[0];
            RouteLeg leg = (n < count || circle ? ways[n] : null) ?? new RouteLeg(OrderKind.Patrol, cell, true, [], tick, tick, 0, -1);
            legs.Add(leg with { Goal = n < count ? points[n] : first, Arrive = arrive > 0 ? arrive : tick, Done = tick + lasts, LeftOut = n < count ? leg.LeftOut : left[0] && !never });
        }
        (start, unsure) = (first, blind);
        tick += lasts;
        return legs;
    }

    /// <summary>The points in the order in which it comes to them, until it has gone every part of the way.</summary>
    private static IEnumerable<int> Visits(int count, bool circle, Round? running)
    {
        if (running is not { } now)
        {
            for (int n = 1; n < count; n++) yield return n;
            if (circle) yield return 0;
            yield break;
        }
        int next = Math.Clamp(now.Next, 0, count - 1);
        if (circle) { for (int n = 0; n <= count; n++) yield return (next + n) % count; yield break; }
        bool back = now.Back || next == 0;
        for (int n = next; back ? n >= 0 : n < count; n += back ? -1 : 1) yield return n;
        for (int n = back ? 1 : count - 2; back ? n < count : n >= 0; n += back ? 1 : -1) yield return n;
    }
}
