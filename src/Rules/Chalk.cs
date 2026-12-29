namespace TidebreakWars.Rules;

/// <summary>What a drawing on the map says: go there, hold this, or not here. The shape says it: an open line, a closed one, a cross.</summary>
public enum PlanKind : byte { Go, Hold, Avoid }

/// <summary>
/// Reads the shape of what somebody has drawn with the mouse. It works with whole numbers, in mm, so the screen that shows the line while it is
/// drawn and the rules that follow it always see the same. docs/war-plan.md
/// </summary>
public static class Chalk
{
    /// <summary>So many places a drawing has at most, and so short is none.</summary>
    public const int MostPoints = 48, Shortest = 24_000;
    private const int Straight = 78;                // a line of a cross is so straight at least: from end to end, in percent of its length

    private static int Far((int X, int Y) a, (int X, int Y) b) => Numbers.Sqrt((long)(a.X - b.X) * (a.X - b.X) + (long)(a.Y - b.Y) * (a.Y - b.Y));

    public static int Length(IReadOnlyList<(int X, int Y)> line)
    {
        int sum = 0;
        for (int n = 1; n < line.Count; n++) sum += Far(line[n - 1], line[n]);
        return sum;
    }

    /// <summary>What the strokes say together, with the places that are kept of them, or null when they are too short to say anything.</summary>
    /// <remarks>Go: the line. Hold: the line around it, without its first place at the end. Avoid: the ends of the two strokes, one after the other.</remarks>
    public static (PlanKind Kind, (int X, int Y)[] Points)? Read(IReadOnlyList<IReadOnlyList<(int X, int Y)>> drawn)
    {
        (int X, int Y)[][] strokes = [.. drawn.TakeLast(2).Select(Calm)];
        if (strokes.Length >= 2 && Cross(strokes[^2], strokes[^1]) is { } cross) return (PlanKind.Avoid, cross);
        if (strokes.Length == 0 || strokes[^1] is not { Length: >= 2 } line || Length(line) is var length && length < Shortest) return null;
        if (CrossInOne(line, length) is { } one) return (PlanKind.Avoid, one);
        if (Around(line, length) is { } ring) return (PlanKind.Hold, Fewer(ring, MostPoints));
        return Far(line[0], line[^1]) < Shortest / 2 ? null : (PlanKind.Go, Fewer(line, MostPoints)); // a scribble says nothing
    }

    /// <summary>The line without the trembling of the hand, which makes it longer than it looks.</summary>
    private static (int X, int Y)[] Calm(IReadOnlyList<(int X, int Y)> line)
    {
        if (line.Count < 3) return [.. line];
        int wide = Math.Max(line.Max(p => p.X) - line.Min(p => p.X), line.Max(p => p.Y) - line.Min(p => p.Y));
        return Bent(line, Math.Max(1500, wide / 32));
    }

    /// <summary>Two rather straight strokes that cut each other near their middles.</summary>
    private static (int X, int Y)[]? Cross(IReadOnlyList<(int X, int Y)> one, IReadOnlyList<(int X, int Y)> two)
    {
        if (one.Count < 2 || two.Count < 2) return null;
        (int X, int Y) a = one[0], b = one[^1], c = two[0], d = two[^1];
        int first = Far(a, b), second = Far(c, d);
        if (Math.Min(first, second) < Shortest / 2 || Math.Max(first, second) > 3L * Math.Min(first, second)) return null;
        if (first * 100L < Length(one) * (long)Straight || second * 100L < Length(two) * (long)Straight) return null;
        return Cut(a, b, c, d) is { One: > 150 and < 850, Two: > 150 and < 850 } ? [a, b, c, d] : null;
    }

    /// <summary>A cross that is drawn without letting go: along one line, over to the other one and back through the first. The corners lie at its ends.</summary>
    private static (int X, int Y)[]? CrossInOne(IReadOnlyList<(int X, int Y)> line, int length)
    {
        if (line.Count < 4) return null;
        List<(int X, int Y)> few = [.. Bent(line, length / 14)];
        for (int n = few.Count - 2; n > 0; n--) if (Off(few[n], few[n - 1], few[n + 1]) < length / 14) few.RemoveAt(n); // a place in the middle of a straight piece
        return few.Count == 4 && Cross([few[0], few[1]], [few[2], few[3]]) is { } cross && Far(few[1], few[2]) * 2 < 3 * Math.Max(Far(few[0], few[1]), Far(few[2], few[3])) ? cross : null;
    }

    /// <summary>Where two lines cut each other, in thousandths of each, or null when they do not.</summary>
    private static (int One, int Two)? Cut((int X, int Y) a, (int X, int Y) b, (int X, int Y) c, (int X, int Y) d)
    {
        long rx = b.X - a.X, ry = b.Y - a.Y, sx = d.X - c.X, sy = d.Y - c.Y, whole = rx * sy - ry * sx;
        if (whole == 0) return null;
        long one = ((c.X - a.X) * sy - (c.Y - a.Y) * sx) * 1000 / whole, two = ((c.X - a.X) * ry - (c.Y - a.Y) * rx) * 1000 / whole;
        return one is >= 0 and <= 1000 && two is >= 0 and <= 1000 ? ((int)one, (int)two) : null;
    }

    /// <summary>The part of a line that closes: it comes back to where it was, or its end lies near its beginning. A way there and back is none, because there is nothing inside.</summary>
    private static List<(int X, int Y)>? Around(IReadOnlyList<(int X, int Y)> line, int length)
    {
        var ring = new List<(int X, int Y)>(line);
        // Whoever closes a ring mostly draws a little too far: what sticks out over the place where the line meets itself goes.
        for (int n = 0; n < line.Count - 3 && n < line.Count / 2; n++)
            for (int m = line.Count - 1; m > n + 2 && m > line.Count / 2; m--)
                if (Cut(line[n], line[n + 1], line[m - 1], line[m]) is { } cut)
                {
                    (int X, int Y) meets = (line[n].X + (int)((long)(line[n + 1].X - line[n].X) * cut.One / 1000), line[n].Y + (int)((long)(line[n + 1].Y - line[n].Y) * cut.One / 1000));
                    ring = [meets, .. line.Skip(n + 1).Take(m - n - 1)];
                    (n, m) = (line.Count, 0);
                }
        if (ring.Count == line.Count && Far(line[0], line[^1]) * 100L > length * 24L) return null;
        long area = 0;
        for (int n = 0; n < ring.Count; n++) { (int X, int Y) a = ring[n], b = ring[(n + 1) % ring.Count]; area += (long)a.X * b.Y - (long)b.X * a.Y; }
        long around = Length(ring) + Far(ring[0], ring[^1]);
        return around >= Shortest && Math.Abs(area) / 2 * 100 > around * around * 28 / 10 ? ring : null; // a circle has 7.96
    }

    /// <summary>The corners of a line: what lies nearer than so much to the line between two others goes.</summary>
    private static (int X, int Y)[] Bent(IReadOnlyList<(int X, int Y)> line, int near)
    {
        var keep = new bool[line.Count];
        keep[0] = keep[^1] = true;
        var parts = new Stack<(int From, int To)>();
        parts.Push((0, line.Count - 1));
        while (parts.TryPop(out (int From, int To) part))
        {
            int worst = -1, most = near;
            for (int n = part.From + 1; n < part.To; n++) if (Off(line[n], line[part.From], line[part.To]) is var off && off > most) (worst, most) = (n, off);
            if (worst < 0) continue;
            keep[worst] = true;
            parts.Push((part.From, worst));
            parts.Push((worst, part.To));
        }
        return [.. line.Where((_, n) => keep[n])];
    }

    /// <summary>How far a place is from the line between two others.</summary>
    internal static int Off((int X, int Y) p, (int X, int Y) a, (int X, int Y) b)
    {
        long dx = b.X - a.X, dy = b.Y - a.Y, whole = dx * dx + dy * dy;
        if (whole == 0) return Far(p, a);
        long part = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) * 1000 / whole, 0, 1000);
        return Far(p, (a.X + (int)(dx * part / 1000), a.Y + (int)(dy * part / 1000)));
    }

    /// <summary>The same line with no more places than there may be: first only what one would not miss goes.</summary>
    public static (int X, int Y)[] Fewer(IReadOnlyList<(int X, int Y)> line, int most)
    {
        (int X, int Y)[] few = [.. line];
        for (int near = 1200; few.Length > most || near == 1200; near *= 2) few = Bent(line, near);
        return few;
    }
}
