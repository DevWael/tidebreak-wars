namespace TidebreakWars.Rules;

// Walls on the map. They are not under _blocked and change no step: whose wall it is decides who gets through, and everybody
// gets through the wall of an enemy, after a while. So the ways over the blocks of a large map stay as they are, and only
// the search from cell to cell asks (PathFinder.Walls.cs).
public sealed partial class Map
{
    private readonly int[] _wall;               // the number of the piece on a cell plus one, times 16, plus 8 for a gate, plus the side; 0: none
    /// <summary>Whether any wall was built in this match. Until then nobody asks for one.</summary>
    public bool HasWalls { get; private set; }

    /// <summary>The number of the piece of a wall on a cell, or -1.</summary>
    public int WallAt(int cell) => (_wall[cell] >> 4) - 1;
    /// <summary>Whether a wall or a closed gate stands in the way of a side: its own gates let it through.</summary>
    public bool IsWalled(int side, int cell) => _wall[cell] is not 0 and var wall && (wall & 15) != (side | 8);
    /// <summary>The same for a wall that belongs to somebody else: it can be broken.</summary>
    public bool IsEnemyWall(int side, int cell) => _wall[cell] is not 0 and var wall && (wall & 7) != side;

    /// <summary>Whether a cell of an open gate touches the wall beside it.</summary>
    internal bool IsGateEdge(int side, int cell) =>
        cell > Width && cell < Cells - Width && (IsWalled(side, cell - 1) || IsWalled(side, cell + 1) || IsWalled(side, cell - Width) || IsWalled(side, cell + Width));

    internal void SetWall(int corner, int piece, int side, bool gate)
    {
        HasWalls = true;
        int mark = piece < 0 ? 0 : piece + 1 << 4 | (gate ? 8 : 0) | side;
        _wall[corner] = _wall[corner + 1] = _wall[corner + Width] = _wall[corner + Width + 1] = mark;
    }

    /// <summary>Whether a wall could be built on the ground of a cell: somebody can drive there at some time, on a slope too, and it is no wood, bridge, ice or quicksand.</summary>
    internal Site WallGround(int cell)
    {
        if (!Has(cell) || !EverOpen(Mover.Land, cell) || IsBarred(Mover.Land, cell) || _deck[cell] > 0) return Site.Uneven;
        if (_ice[cell]) return Site.OnIce;
        if (_quick[cell]) return Site.Uneven;
        if (Hides(cell) || _blocked[cell]) return Site.Taken;
        return _steps[Lane(Mover.Hover)][cell] == 0 ? Site.Uneven : Site.Fine;
    }

    // ---- Nobody is shut in ----

    /// <summary>For tests: cells that all looks have opened so far.</summary>
    internal int WallSpread { get; private set; }
    private const int Nook = 6;                 // cells that nobody misses, such as the corner between a wall and a cliff
    private readonly List<int> _edge = [], _whole = [], _parts = [], _still = [], _much = [], _first = [];
    private readonly Queue<int> _spreads = new();

    /// <summary>
    /// Whether new pieces would cut ground apart that belongs together now, for whoever drives, swims or sails, and also for
    /// tanks at high water. A gate does not cut. Of an enemy's walls it is supposed that they can be broken.
    /// </summary>
    /// <param name="solid">The north-west cells of the new pieces without the gates.</param>
    internal bool CutsWalls(int side, List<int> solid) =>
        solid.Count > 0 && (CutsWalls(side, solid, Mover.Land, false) || !Clock.Still && CutsWalls(side, solid, Mover.Land, true) || CutsWalls(side, solid, Mover.Hover, false) || CutsWalls(side, solid, Mover.Ship, false));

    // All open cells around the pieces spread at the same time, one ring after the other. Whoever was joined through the
    // pieces has to meet again on another way. It ends as soon as all have met, or when two of them can never do so.
    private bool CutsWalls(int side, List<int> solid, Mover mover, bool dry)
    {
        int inside = ++_search;                 // marks the cells under the pieces
        foreach (int corner in solid) for (int n = 0; n < 4; n++) _reached[corner + n / 2 * Width + n % 2] = inside;
        // The open cells beside them. What touches the same open ground under the pieces belongs together.
        _edge.Clear(); _whole.Clear();
        int first = _search + 1;
        foreach (int corner in solid)
            for (int n = 0; n < 4; n++)
            {
                int cell = corner + n / 2 * Width + n % 2;
                if (!Open(cell)) continue;
                foreach (int next in (ReadOnlySpan<int>)[cell - 1, cell + 1, cell - Width, cell + Width])
                {
                    if (!InGrid(next) || _reached[next] == inside || _reached[next] >= first || !Open(next) || !Joined(cell, next)) continue;
                    _reached[next] = first + _edge.Count;
                    _edge.Add(next);
                }
            }
        _search += _edge.Count;
        if (_edge.Count < 2) return false;
        for (int n = 0; n < _edge.Count; n++) _whole.Add(n);
        // Under the pieces, from cell to cell: two edges with open ground between them.
        int under = 0;
        foreach (int corner in solid)
            for (int n = 0; n < 4; n++)
            {
                int cell = corner + n / 2 * Width + n % 2;
                if (_reached[cell] != inside || !Open(cell)) continue;
                int one = -1, here = _search + ++under;
                _spreads.Clear();
                _spreads.Enqueue(cell);
                _reached[cell] = here;
                while (_spreads.TryDequeue(out int at))
                    foreach (int next in (ReadOnlySpan<int>)[at - 1, at + 1, at - Width, at + Width])
                    {
                        if (!InGrid(next) || _reached[next] == here || !Joined(at, next)) continue;
                        if (_reached[next] == inside) { if (Open(next)) { _reached[next] = here; _spreads.Enqueue(next); } }
                        else if (_reached[next] >= first && _reached[next] < first + _edge.Count)
                        {
                            int edge = Root(_whole, _reached[next] - first);
                            if (one < 0) one = edge; else _whole[edge] = Root(_whole, one);
                        }
                    }
            }
        _search += under;
        // Now everybody spreads.
        _parts.Clear(); _still.Clear(); _much.Clear(); _spreads.Clear();
        for (int n = 0; n < _edge.Count; n++) { _parts.Add(n); _still.Add(1); _much.Add(0); _spreads.Enqueue(_edge[n]); }
        if (!IsApart()) return false;
        while (_spreads.TryDequeue(out int at))
        {
            int part = Root(_parts, _reached[at] - first);
            WallSpread++;
            _still[part]--;
            _much[part]++;
            bool met = false;
            foreach (int next in (ReadOnlySpan<int>)[at - 1, at + 1, at - Width, at + Width])
            {
                if (!InGrid(next)) continue;
                int mark = _reached[next];
                if (mark >= first && mark < first + _edge.Count)
                {
                    int other = Root(_parts, mark - first);
                    if (other == part || !Joined(at, next) || !Joined(next, at)) continue;
                    _parts[other] = part;
                    _still[part] += _still[other];
                    _much[part] += _much[other];
                    met = true;
                }
                else if (mark < first && mark != inside && Open(next) && Joined(at, next) && Joined(next, at))
                {
                    _reached[next] = first + part;
                    _still[part]++;
                    _spreads.Enqueue(next);
                }
            }
            if ((met || _still[part] == 0) && !IsApart()) return false;
            if ((met || _still[part] == 0 || _much[part] == Nook + 1) && _much[part] > Nook && IsCut(part)) return true;
        }
        return false;

        bool Open(int cell) => !_blocked[cell] && EverOpen(mover, cell) && !IsBarred(mover, cell) && (!dry || NeverCloses(mover, cell)) && !(_wall[cell] is not 0 and var wall && (wall & 15) == side);
        bool Joined(int a, int b) => CanStep(mover, a, b) && CanStep(mover, b, a);
        bool IsApart()
        {
            // A nook that is full counts as met: nobody waits for it.
            _first.Clear();
            for (int n = 0; n < _edge.Count; n++) _first.Add(-1);
            for (int n = 0; n < _edge.Count; n++)
            {
                int part = Root(_parts, n), whole = Root(_whole, n);
                if (_still[part] == 0 && _much[part] <= Nook) continue;
                if (_first[whole] < 0) _first[whole] = part; else if (_first[whole] != part) return true;
            }
            return false;
        }
        // A part that cannot grow any more, and another one that belongs to it, both larger than a corner that nobody needs.
        bool IsCut(int part)
        {
            for (int n = 0; n < _edge.Count; n++)
            {
                if (Root(_parts, n) != part) continue;
                for (int m = 0; m < _edge.Count; m++)
                    if (Root(_whole, m) == Root(_whole, n) && Root(_parts, m) is var other && other != part && _much[other] > Nook && (_still[other] == 0 || _still[part] == 0)) return true;
            }
            return false;
        }
        static int Root(List<int> of, int n) { while (of[n] != n) n = of[n]; return n; }
    }
}
