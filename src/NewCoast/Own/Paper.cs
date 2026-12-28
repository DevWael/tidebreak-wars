namespace TidebreakWars.NewCoast;

/// <summary>
/// The strokes as an area: for each 4 m what lies there. Whole numbers only. The page paints on one while the hand moves, and the maker of the land asks one for its shores.
/// </summary>
public sealed class Paper
{
    public const int Cell = 4;
    public int Wide { get; }
    public int High { get; }
    /// <summary>A <see cref="Brush"/> for each cell, row by row.</summary>
    public byte[] Kind { get; }
    private readonly int _stepsWide, _stepsHigh;

    public Paper(Drawing drawing, bool empty = false)
    {
        (_stepsWide, _stepsHigh) = (drawing.Wide, drawing.High);
        (Wide, High) = (drawing.WideM / Cell, drawing.HighM / Cell);
        Kind = new byte[Wide * High];
        if (empty) return;
        if (drawing.Under != 0) Below.Lay(drawing.Under, this);
        foreach (Stroke stroke in drawing.Strokes) Lay(stroke);
    }

    private Paper(Paper other) => (_stepsWide, _stepsHigh, Wide, High, Kind) = (other._stepsWide, other._stepsHigh, other.Wide, other.High, [.. other.Kind]);
    public Paper Copy() => new(this);

    public void Lay(Stroke stroke) => Under(stroke, cell => Lay(stroke.Brush, cell));

    private void Lay(Brush brush, int cell) { if (brush != Brush.Ford || Kind[cell] == (byte)Brush.Sea) Kind[cell] = (byte)brush; }

    /// <summary>A piece of a stroke that is still being drawn, in m. The page calls it with every move of the hand.</summary>
    public void Dab(Brush brush, int size, Fair fair, float x0, float z0, float x1, float z1)
    {
        // In steps of 2 m, so that the middle of a cell is a whole number.
        foreach (var (a, b) in Pairs(new((int)(x0 / 2), (int)(z0 / 2)), new((int)(x1 / 2), (int)(z1 / 2)), fair, 4)) Pull(a.X, a.Y, b.X, b.Y, Drawing.Sizes[size] / 2, cell => Lay(brush, cell));
    }

    private IEnumerable<(Spot, Spot)> Pairs(Spot a, Spot b, Fair fair, int fine)
    {
        using var one = Drawing.Copies(a, fair, _stepsWide * fine, _stepsHigh * fine).GetEnumerator();
        using var two = Drawing.Copies(b, fair, _stepsWide * fine, _stepsHigh * fine).GetEnumerator();
        while (one.MoveNext() && two.MoveNext()) yield return (one.Current, two.Current);
    }

    /// <summary>Every cell under a stroke, and some of them more than once.</summary>
    public void Under(Stroke stroke, Action<int> cell)
    {
        Spot[] soft = Soft(stroke.Line);
        for (int n = 0; n < Math.Max(1, soft.Length - 1); n++)
            foreach (var (a, b) in Pairs(soft[n], soft[Math.Min(n + 1, soft.Length - 1)], stroke.Fair, 4)) Pull(a.X, a.Y, b.X, b.Y, Drawing.Sizes[stroke.Size] / 2, cell);
    }

    /// <summary>A soft line through the points (Catmull and Rom), in steps of 2 m.</summary>
    private static Spot[] Soft(Spot[] line)
    {
        const int fine = Spot.Step / 2;
        if (line.Length < 3) return [.. line.Select(p => new Spot(p.X * fine, p.Y * fine))];
        var soft = new List<Spot>(line.Length * 4);
        for (int k = 0; k + 1 < line.Length; k++)
        {
            Spot b = line[k], c = line[k + 1], a = k > 0 ? line[k - 1] : new(2 * b.X - c.X, 2 * b.Y - c.Y), d = k + 2 < line.Length ? line[k + 2] : new(2 * c.X - b.X, 2 * c.Y - b.Y);
            for (int t = 0; t < 4; t++) soft.Add(new(On(a.X, b.X, c.X, d.X, t), On(a.Y, b.Y, c.Y, d.Y, t)));
        }
        soft.Add(new(line[^1].X * fine, line[^1].Y * fine));
        return [.. soft];

        // t in quarters: everything 128 times as large, then rounded.
        static int On(int a, int b, int c, int d, int t) => (((2 * b * 64 + (c - a) * t * 16 + (2 * a - 5 * b + 4 * c - d) * t * t * 4 + (3 * b - a - 3 * c + d) * t * t * t) * fine) + (1 << 20) * 128 + 64) / 128 - (1 << 20);
    }

    /// <summary>All cells whose middle is nearer than `reach` to a line. Everything in steps of 2 m.</summary>
    private void Pull(int x0, int y0, int x1, int y1, int reach, Action<int> cell)
    {
        int left = Math.Max(0, (Math.Min(x0, x1) - reach) / 2 - 1), right = Math.Min(Wide - 1, (Math.Max(x0, x1) + reach) / 2 + 1), top = Math.Max(0, (Math.Min(y0, y1) - reach) / 2 - 1), low = Math.Min(High - 1, (Math.Max(y0, y1) + reach) / 2 + 1);
        long bx = x1 - x0, by = y1 - y0, length = bx * bx + by * by, wide = (long)reach * reach;
        for (int r = top; r <= low; r++)
            for (int c = left; c <= right; c++)
            {
                long px = 2 * c + 1 - x0, py = 2 * r + 1 - y0, along = px * bx + py * by;
                bool on = along <= 0 || length == 0 ? px * px + py * py <= wide : along >= length ? (px - bx) * (px - bx) + (py - by) * (py - by) <= wide : (px * by - py * bx) * (px * by - py * bx) <= wide * length;
                if (on) cell(r * Wide + c);
            }
    }
}
