namespace TidebreakWars.NewCoast;

/// <summary>What a stroke lays down. Ford is not for the player: the game wades it through deep water when a way is missing. Tanks cross it at low water, ships at any time.</summary>
public enum Brush : byte { Sea, Flats, Land, Cliff, Wood, Ford }

/// <summary>Into how many parts a stroke is repeated, so that everybody gets the same: not at all, left and right, above and below, turned by a half, turned by quarters.</summary>
public enum Fair : byte { None, Sides, Ends, Half, Quarters }

/// <summary>A place on the drawing, in steps of 8 m from the corner in the north-west.</summary>
public readonly record struct Peg(int X, int Y)
{
    public const int Step = 8;
    /// <summary>From m.</summary>
    public static Peg At(float x, float z) => new((int)MathF.Round(x / Step), (int)MathF.Round(z / Step));
}

/// <summary>One pull of the brush.</summary>
/// <param name="Size">Which of <see cref="Drawing.Sizes"/>.</param>
public sealed record Stroke(Brush Brush, int Size, Fair Fair, Peg[] Line)
{
    public bool Same(Stroke other) => Brush == other.Brush && Size == other.Size && Fair == other.Fair && Line.AsSpan().SequenceEqual(other.Line);
}

/// <summary>A fortress that the player has put down.</summary>
public readonly record struct Keep(Peg At, bool Great);

/// <summary>Vents or salvage that belong together, as the rules know them: one for each start in their order, or one alone.</summary>
/// <param name="Kind">Of <see cref="Judge.Names"/>. Salvage is the last one.</param>
public sealed record Veins(int Kind, Peg[] At);

/// <summary>
/// A coast that a player has drawn: strokes on paper, and what stands on it. It never changes; whoever draws gets a new one, so going back costs nothing. Everything the land needs is in
/// here, and <see cref="Code"/> writes all of it as a short word. What is null the game lays itself.
/// </summary>
public sealed record Drawing
{
    /// <summary>Half the width of the brushes, in m.</summary>
    public static readonly int[] Sizes = [16, 28, 46, 74, 116, 180];
    /// <summary>The sides of the papers that one can begin with, in m.</summary>
    public static readonly int[] Papers = [1200, 1600, 2000];
    public const int LeastSide = 100, MostSide = 250, MostStrokes = 400, MostPoints = 250, MostInAll = 4000 /* points of all strokes together */, MostName = 24, MostKeeps = 8, MostVillages = 12;

    /// <summary>The size of the map, in steps of 8 m.</summary>
    public int Wide { get; init; } = 200;
    public int High { get; init; } = 200;
    /// <summary>Which of the climates of <see cref="Climates"/>.</summary>
    public int Climate { get; init; }
    /// <summary>How many start places the game looks for as long as nobody has put one down.</summary>
    public int Places { get; init; } = 4;
    /// <summary>Another number gives the same drawing other bays, rocks and trees.</summary>
    public int Luck { get; init; }
    /// <summary>What lies under the first stroke: 0 the empty sea, else a new coast with this number, or below 0 a map made by hand.</summary>
    public int Under { get; init; }
    public string Name { get; init; } = "";

    public IReadOnlyList<Stroke> Strokes { get; init; } = [];
    public IReadOnlyList<Peg>? Starts { get; init; }
    public IReadOnlyList<Keep>? Forts { get; init; }
    public IReadOnlyList<Peg>? Villages { get; init; }
    public IReadOnlyList<Veins>? Vents { get; init; }

    /// <summary>In the order in which the page shows them.</summary>
    public static readonly string[] Climates = ["coral", "storm", "delta", "desert", "north", "autumn", "ash"];

    public int WideM => Wide * Peg.Step;
    public int HighM => High * Peg.Step;
    public int Count => Starts?.Count ?? Places;

    /// <summary>Where a place comes to lie in each part of a fair drawing, itself first.</summary>
    public static IEnumerable<Peg> Copies(Peg at, Fair fair, int wide, int high)
    {
        yield return at;
        switch (fair)
        {
            case Fair.Sides: yield return new(wide - at.X, at.Y); break;
            case Fair.Ends: yield return new(at.X, high - at.Y); break;
            case Fair.Half: yield return new(wide - at.X, high - at.Y); break;
            case Fair.Quarters:
                // Around the middle. On paper that is no square the long side leans over the short one.
                int x = 2 * at.X - wide, y = 2 * at.Y - high;
                yield return new((wide - y) / 2, (high + x) / 2);
                yield return new(wide - at.X, high - at.Y);
                yield return new((wide + y) / 2, (high - x) / 2);
                break;
        }
    }
    public static int Parts(Fair fair) => fair switch { Fair.None => 1, Fair.Quarters => 4, _ => 2 };

    /// <summary>With the starts in the order of the match.</summary>
    public Drawing Round() => Layout.Round(this);
    /// <summary>The same without what nobody sees, when the land stays the same: what is fair about the strokes decides where the game looks for starts.</summary>
    public Drawing Short()
    {
        Drawing less = Tidy();
        static Fair? Way(Drawing d) => d.Under == 0 && d.Strokes.Count > 0 && d.Strokes.All(s => s.Fair == d.Strokes[0].Fair) ? d.Strokes[0].Fair : null;
        return Starts != null || Way(this) == Way(less) ? less : this;
    }

    /// <summary>With a stroke more.</summary>
    public Drawing With(Stroke stroke) => this with { Strokes = [.. Strokes, stroke] };

    /// <summary>
    /// A line as the hand has drawn it, with only the points that matter: what is left out lies nearer than `off` to the line through the others (Douglas and Peucker). In m; the line that comes back in steps.
    /// </summary>
    public static Peg[] Thin(IReadOnlyList<(float X, float Z)> hand, float off)
    {
        var keep = new bool[hand.Count];
        keep[0] = keep[^1] = true;
        var parts = new Stack<(int, int)>([(0, hand.Count - 1)]);
        while (parts.TryPop(out var part))
        {
            (int a, int b) = part;
            float most = off, bx = hand[b].X - hand[a].X, bz = hand[b].Z - hand[a].Z, length = bx * bx + bz * bz;
            int at = -1;
            for (int n = a + 1; n < b; n++)
            {
                float px = hand[n].X - hand[a].X, pz = hand[n].Z - hand[a].Z, t = length > 0 ? Math.Clamp((px * bx + pz * bz) / length, 0, 1) : 0;
                float far = MathF.Sqrt((px - t * bx) * (px - t * bx) + (pz - t * bz) * (pz - t * bz));
                if (far > most) (most, at) = (far, n);
            }
            if (at < 0) continue;
            keep[at] = true;
            parts.Push((a, at));
            parts.Push((at, b));
        }
        var line = new List<Peg>();
        for (int n = 0; n < hand.Count; n++) if (keep[n] && Peg.At(hand[n].X, hand[n].Z) is var spot && (line.Count == 0 || line[^1] != spot)) line.Add(spot);
        while (line.Count > MostPoints) for (int n = line.Count - 2; n > 0 && line.Count > MostPoints; n -= 2) line.RemoveAt(n);
        return [.. line];
    }

    /// <summary>The same picture with less in it: strokes of which nothing is to be seen any more go.</summary>
    public Drawing Tidy()
    {
        if (Strokes.Count < 2) return this;
        // Whose paint lies on top, cell by cell; from the last stroke to the first.
        var paper = new Paper(this, empty: true);
        var seen = new bool[paper.Kind.Length];
        var keep = new List<Stroke>();
        int left = seen.Length;
        for (int n = Strokes.Count - 1; n >= 0; n--)
        {
            bool any = false;
            paper.Under(Strokes[n], cell => { if (seen[cell]) return; any = true; if (Strokes[n].Brush != Brush.Ford) { seen[cell] = true; left--; } });
            if (any) keep.Add(Strokes[n]);
        }
        keep.Reverse();
        // When the whole paper is covered, nothing of the coast below is to be seen either.
        return keep.Count == Strokes.Count && left > 0 ? this : this with { Strokes = keep, Under = left == 0 ? 0 : Under };
    }
}
