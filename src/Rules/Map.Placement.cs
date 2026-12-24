namespace TidebreakWars.Rules;

/// <summary>What a building would stand on.</summary>
/// <remarks>
/// Dry: high ground that never floods. Floods: lowland and flats, land at Ebb and water at Flood. Deep: water at every
/// tide. Uneven: a slope, a cliff, or half on land and half in deep water.
/// </remarks>
public enum Footing : byte { Dry, Floods, Deep, Uneven }

/// <summary>Whether a building may stand at a place, and if not, why.</summary>
public enum Site : byte { Fine, Unseen, TooFar, Uneven, Taken, OnRamp, NearVent, NeedsVent, NeedsWater, NeedsLegs, UnderWater, ShutsIn, NoMoney, OnIce, NeedsLand }

// Where buildings may stand, and that they never shut anybody in.
public sealed partial class Map
{
    /// <summary>Between two buildings stay at least this many cells: a road for one tank or ship.</summary>
    public const int Street = 3;
    private const int RampRoom = 4;             // cells in front of a ramp that stay free
    private const int Corner = 16;              // a corner of this many cells is not worth keeping open
    private readonly int[] _reached = new int[Cells];
    private readonly Queue<int> _flood = new();
    private readonly List<int> _around = [], _arcs = [], _large = [];
    private int _search;

    /// <summary>Whether a cell is part of a way up to high ground.</summary>
    public bool IsRamp(int cell) => _ramp[cell];

    private bool IsSlope(int cell)
    {
        int x = cell % Width, y = cell / Width;
        if (x == 0 || x >= Wide - 1 || y == 0 || y >= High - 1 || Ground[cell] < 1750) return false; // the edge of the beach is no ramp
        int across = Math.Abs(Ground[cell + 1] - Ground[cell - 1]), along = Math.Abs(Ground[cell + Width] - Ground[cell - Width]);
        return Math.Max(across, along) >= 450 && StepsFrom(Mover.Hover, cell) == 0xFF;
    }

    /// <summary>What a building with its middle at a cell would stand on. Other buildings do not count.</summary>
    public Footing FootingOf(UnitType building, int cell)
    {
        int covered = 0, deep = 0, floods = 0;
        foreach (int under in Under(building, cell))
        {
            covered++;
            if (_ice[under] || _quick[under]) return Footing.Uneven;
            if (NeverCloses(Mover.Ship, under)) deep++;
            else if (!IsLevel(under)) return Footing.Uneven;
            else if (!NeverCloses(Mover.Land, under)) floods++;
        }
        if (covered < building.Wide * building.Deep || deep > 0 && deep < covered) return Footing.Uneven;
        return deep > 0 ? Footing.Deep : floods > 0 ? Footing.Floods : Footing.Dry;
    }

    /// <summary>Whether the ground and what stands on it allow a building with its middle at a cell. Who may build there is another question: see Match.CheckPlace.</summary>
    public Site SiteFor(UnitType building, int cell, bool legs, int tick)
    {
        bool onVent = false;
        foreach (Vent vent in Vents)
        {
            if (building.OnVent) { onVent |= vent.Cell == cell; continue; }
            if (Math.Abs(vent.X - MiddleX(building, cell)) < Match.VentRadius + building.Wide * CellSize / 2 && Math.Abs(vent.Y - MiddleY(building, cell)) < Match.VentRadius + building.Deep * CellSize / 2) return Site.NearVent;
        }
        if (building.OnVent && !onVent) return Site.NeedsVent;
        if (HasIce) foreach (int under in Under(building, cell)) if (_ice[under]) return Site.OnIce;
        foreach (int under in Under(building, cell)) if (Hides(under)) return Site.Taken; // a wood
        switch (FootingOf(building, cell))
        {
            case Footing.Uneven: return Site.Uneven;
            case Footing.Deep:
                if (building.OnWater) break;
                if (building.MakesLandUnits) return Site.NeedsLand; // they would drive into the sea
                if (!legs) return Site.NeedsLegs;
                break;
            case var footing:
                if (building.OnWater) return Site.NeedsWater;
                if (footing == Footing.Floods && !legs && IsClosed(Mover.Land, cell, tick)) return Site.UnderWater;
                break;
        }
        foreach (int near in Under(building, cell, Street)) if (_blocked[near]) return Site.Taken;
        foreach (int near in Under(building, cell, RampRoom)) if (_ramp[near]) return Site.OnRamp;
        for (int mover = 0; mover < 3; mover++) if (Cuts((Mover)mover, building, cell)) return Site.ShutsIn;
        return Site.Fine;
    }

    /// <summary>
    /// Whether a building would cut ground into parts that cannot reach each other any more. Every road counts only where
    /// a tank fits through. All open ground was joined before, so it is enough to look at the ring of cells around the
    /// building: when that falls into several arcs, a flood from one of them must reach the others.
    /// </summary>
    private bool Cuts(Mover mover, UnitType building, int cell)
    {
        int left = cell % Width - building.Wide / 2 - 2, top = cell / Width - building.Deep / 2 - 2, wide = building.Wide + 4, deep = building.Deep + 4;
        // The ring, once around.
        _around.Clear();
        for (int x = 0; x < wide - 1; x++) Put(left + x, top);
        for (int y = 0; y < deep - 1; y++) Put(left + wide - 1, top + y);
        for (int x = wide - 1; x > 0; x--) Put(left + x, top + deep - 1);
        for (int y = deep - 1; y > 0; y--) Put(left, top + y);
        _arcs.Clear();
        for (int n = 0; n < _around.Count; n++)
        {
            int here = _around[n], before = _around[(n + _around.Count - 1) % _around.Count];
            if (here >= 0 && (before < 0 || !Joined(before, here))) _arcs.Add(here);
        }
        // Without a gap the ring is one arc. Without an open cell the building stands in a hole.
        if (_arcs.Count == 0) return mover == (building.OnWater ? Mover.Ship : Mover.Hover) && _around.All(c => c < 0);
        _large.Clear();
        while (_arcs.Count > 0)
        {
            int start = _arcs[0], region = Region(mover, start), wanted = _arcs.Count(a => Region(mover, a) == region), found = 0, size = 0;
            bool second = _large.Contains(region); // a large part of the same ground cannot be reached from here
            _search++;
            _flood.Clear();
            Visit(start);
            // It ends when all arcs of this ground are found. A second part only has to show that it is no small corner.
            while ((second ? size <= Corner : found < wanted) && _flood.TryDequeue(out int at))
            {
                size++;
                if (_arcs.Contains(at)) found++;
                int x = at % Width, y = at / Width;
                if (x > 0 && Joined(at, at - 1)) Visit(at - 1);
                if (x < Width - 1 && Joined(at, at + 1)) Visit(at + 1);
                if (y > 0 && Joined(at, at - Width)) Visit(at - Width);
                if (y < Height - 1 && Joined(at, at + Width)) Visit(at + Width);
            }
            if (size > Corner && second) return true;
            if (size > Corner) _large.Add(region);
            _arcs.RemoveAll(a => _reached[a] == _search);
        }
        return false;

        void Put(int x, int y) => _around.Add((uint)x < Width && (uint)y < Height && Free(y * Width + x) ? y * Width + x : -1);
        bool Free(int c)
        {
            if (_tight[c] > 0 || !EverOpen(mover, c)) return false;
            int dx = c % Width - left, dy = c / Width - top;
            return dx < 1 || dy < 1 || dx > wide - 2 || dy > deep - 2;
        }
        bool Joined(int a, int b) => Free(b) && CanStep(mover, a, b) && CanStep(mover, b, a);
        void Visit(int c) { if (_reached[c] == _search) return; _reached[c] = _search; _flood.Enqueue(c); }
    }
}
