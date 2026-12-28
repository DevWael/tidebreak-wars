namespace TidebreakWars.NewCoast;

// A coast that a player has drawn is a coast like the others: the rules and the picture ask for the same things. Only its title is another one.
public sealed partial class Coast
{
    /// <summary>What the player has drawn, or null on a coast from a number.</summary>
    public Drawing? Drawing { get; }
    /// <summary>What is unfair or cannot be reached on a drawn coast.</summary>
    public IReadOnlyList<Mark> Marks { get; } = [];
    /// <summary>Everything that stands on it as it came to lie, also what the game has laid itself: so the page can show it and the player can take hold of it.</summary>
    public Peg[] LaidStarts { get; } = [];
    public Keep[] LaidForts { get; } = [];
    public Peg[] LaidVillages { get; } = [];
    public Veins[] LaidVents { get; } = [];
    private readonly Func<int, Drawing>? _repair;

    /// <param name="pause">Called now and then between the steps. What it throws ends the work.</param>
    /// <param name="mend">Somebody may ask for <see cref="Repair"/>. The judge needs a lot of memory for that, so it is only kept then.</param>
    public Coast(Drawing drawing, Action? pause = null, bool mend = false)
    {
        var layout = new Layout(drawing);
        var land = new Raise(new Plan(layout, pause));
        var judge = new Judge(land);
        // Behind hills all around nobody ever meets anybody, not even with hovercraft, and the match would never end. That is the one thing the game does not leave as it was drawn: it opens a pass.
        for (int go = 0; go < 3 && judge.Shut; go++)
        {
            layout = new Layout(judge.Repaired(0));
            land = new Raise(new Plan(layout, pause));
            judge = new Judge(land);
        }
        Measure m = judge.M;
        (Drawing, Places, Story, Climate, Wrong, Tries, Marks) = (drawing, layout.Bases.Length, Story.Drawn, land.Climate.Name, [], 1, judge.Marks);
        (Wide, High, Ground, Kind) = (m.Wide, m.High_, [.. m.Ground.Select(g => (short)g)], [.. m.Kind.Select(k => (byte)k)]);
        Starts = [.. Enumerable.Range(0, Places).Select(s => (Mm(judge.Homes[s]), Mm(judge.Seas[s]), Mm(judge.Harbours[s]), Mm(judge.Fronts[s])))];
        Vents = [.. judge.Groups.Where(g => g.Kind != Judge.Salvage).Select(g => (g.Cells.Length == 1 ? [$"{Judge.Names[g.Kind]} Vent"] : Enumerable.Range(1, Places).Select(n => $"{Judge.Names[g.Kind]} Vent {n}").ToArray(), new[] { g.Cells.Select(Mm).ToArray() }))];
        Salvage = [.. judge.Groups.Where(g => g.Kind == Judge.Salvage).Select(g => new[] { g.Cells.Select(Mm).ToArray() })];
        Bridges = [];
        int great = 0;
        Forts = [.. land.Forts.Select(f => (f.Great && great++ > 0 ? "Lighthouse Fort" : NameOf(f), Mm(m.Cell(f.Middle)), Exact.Floor(f.Stamp.Reach / 2 + 0.5f), f.Great, f.Holes.Where(h => !h.Gap || h.At != f.Weak.At).Select(h => Mm(m.Cell(h.At))).ToArray(), Mm(m.Cell(f.Weak.At))))];
        Peg At(int cell) => Peg.At(cell % Wide * 2 + 1, cell / Wide * 2 + 1);
        LaidStarts = [.. layout.Bases.Select(b => Peg.At(b.X, b.Z))];
        LaidForts = [.. layout.Forts.Select(f => new Keep(Peg.At(f.At.X, f.At.Z), f.Great))];
        LaidVillages = [.. layout.Villages.Select(v => Peg.At(v.X, v.Z))];
        LaidVents = [.. judge.Groups.Select(g => new Veins(g.Kind, [.. g.Cells.Select(At)]))];
        _land = land;
        _view = new(() => { var view = new View(_land!); _land = null; return view; });
        if (mend && Marks.Count > 0) _repair = judge.Repaired;
    }

    /// <summary>The drawing with what is wrong on this coast put right, as far as one look can say. It takes a second or two.</summary>
    public Drawing Repair(int round = 0) => _repair?.Invoke(round) ?? Drawing!;

    /// <summary>The same until nothing is wrong any more, or until it does not get better.</summary>
    public static Drawing RepairAll(Drawing drawing, Action? pause = null)
    {
        Drawing best = drawing;
        float least = float.MaxValue;
        for (int go = 0, round = 0; go < 10 && round < 7; go++, round++)
        {
            var coast = new Coast(drawing, pause, mend: true);
            float wrong = coast.Marks.Sum(m => m.Fault is Fault.NoWay ? 100 : m.Fault is Fault.NoSea ? 60 : 5);
            // From the best one on, and from the newest when it is as good: then something else may be left over.
            // What has helped may be tried again.
            if (wrong < least && round > 3) round = 0;
            if (wrong <= least) (best, least) = (drawing, wrong); else drawing = best;
            if (wrong == 0) break;
            Drawing next = coast.Repair(round);
            if (!Code.Fits(next)) next = next.Tidy();
            if (!Code.Fits(next)) break; // no room for more strokes
            if (wrong > least && Code.Write(next) == Code.Write(best)) break;
            drawing = next.Round();
        }
        return best;
    }

    // ---- By title: a number or a drawing ----

    /// <summary>Whether the title is of a coast that this version can draw, from a number or from a drawing.</summary>
    public static bool Knows(string? title) => NumberOf(title) != null || OwnCoast.Of(title) != null;
    /// <summary>The number of start places without drawing the coast.</summary>
    public static int PlacesOf(string title) => NumberOf(title) is { } number ? PlacesOf(number) : OwnCoast.Of(title)?.Count ?? 0;

    private static readonly List<(string Title, Lazy<Coast> Coast)> _own = [];

    /// <summary>The coast of a title that is known. Of the drawn ones the last two stay in memory.</summary>
    public static Coast Of(string title)
    {
        if (NumberOf(title) is { } number) return Of(number);
        Lazy<Coast> coast;
        lock (_door)
        {
            int at = _own.FindIndex(c => c.Title == title);
            coast = at >= 0 ? _own[at].Coast : new Lazy<Coast>(() => new Coast(OwnCoast.Of(title) ?? throw new ArgumentException("There is no such coast", nameof(title))));
            if (at >= 0) _own.RemoveAt(at);
            _own.Add((title, coast));
            if (_own.Count > 2) _own.RemoveAt(0);
        }
        try { return coast.Value; }
        catch
        {
            lock (_door) _own.RemoveAll(c => c.Coast == coast);
            throw;
        }
    }

    /// <summary>A coast that is there already, so that nobody draws it twice.</summary>
    public static void Keep(string title, Coast coast)
    {
        lock (_door)
        {
            _own.RemoveAll(c => c.Title == title);
            _own.Add((title, new Lazy<Coast>(coast)));
            if (_own.Count > 2) _own.RemoveAt(0);
        }
    }

    private static void KeepOwn(string title) { lock (_door) _own.RemoveAll(c => c.Title != title); }
}
