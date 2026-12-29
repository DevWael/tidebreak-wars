namespace TidebreakWars.Rules;

/// <summary>What a building would stand on.</summary>
/// <remarks>
/// Dry: high ground that never floods. Floods: lowland and flats, land at Ebb and water at Flood. Deep: water at every
/// tide. Uneven: a slope, a cliff, or half on land and half in deep water.
/// </remarks>
public enum Footing : byte { Dry, Floods, Deep, Uneven }

/// <summary>Whether a building may stand at a place, and if not, why.</summary>
public enum Site : byte { Fine, Unseen, TooFar, Uneven, Taken, OnRamp, NearVent, NeedsVent, NeedsWater, NeedsLegs, UnderWater, ShutsIn, NoMoney, OnIce, NeedsLand, NearPlace, NoWay, OnGold }

// Where buildings may stand, and that they never shut anybody in.
public sealed partial class Map
{
    /// <summary>Between two buildings of a tidy base stay at least this many cells: a road for one tank or ship.</summary>
    public const int Street = 3;
    private const int Gap = 1;                  // and this many where somebody builds as close as he likes
    private const int Slope = 1100, Rise = 3000; // the ground under such a building, in mm: how much it may rise within two cells, and from its lowest to its highest cell
    private const int RampRoom = 4;             // cells in front of a ramp that stay free
    private const int Corner = 16;              // a corner of this many cells is not worth keeping open
    private readonly int[] _reached;
    private readonly List<Queue<int>> _floods = [];   // what each arc still has to look at
    private readonly List<int> _around = [], _arcs = [], _of = [], _size = []; // _of: the arc that has taken over another one, or itself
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

    private bool IsGentle(int cell)
    {
        int x = cell % Width, y = cell / Width;
        return x > 0 && x < Wide - 1 && y > 0 && y < High - 1 && Math.Abs(Floor[cell + 1] - Floor[cell - 1]) < Slope && Math.Abs(Floor[cell + Width] - Floor[cell - Width]) < Slope;
    }

    /// <summary>What a building with its middle at a cell would stand on. Other buildings do not count.</summary>
    /// <param name="rough">A gentle slope will do as well: the building gets a foundation.</param>
    public Footing FootingOf(UnitType building, int cell, bool rough = false)
    {
        int covered = 0, deep = 0, floods = 0, low = int.MaxValue, high = int.MinValue;
        foreach (int under in Under(building, cell))
        {
            covered++;
            (low, high) = (Math.Min(low, Floor[under]), Math.Max(high, Floor[under]));
            if (_ice[under] || _quick[under]) return Footing.Uneven;
            if (NeverCloses(Mover.Ship, under)) deep++;
            else if (!IsLevel(under) && !(rough && IsGentle(under))) return Footing.Uneven;
            else if (!NeverCloses(Mover.Land, under)) floods++;
        }
        if (covered < building.Wide * building.Deep || deep > 0 && deep < covered || rough && deep == 0 && high - low > Rise) return Footing.Uneven;
        return deep > 0 ? Footing.Deep : floods > 0 ? Footing.Floods : Footing.Dry;
    }

    /// <summary>Whether something stands on a place or too near to it. Then SiteFor never says Fine: whoever tries hundreds of places asks this first, because it costs little.</summary>
    public bool IsBuiltOn(UnitType building, int cell)
    {
        foreach (int near in Under(building, cell, Street)) if (_blocked[near] || _wall[near] != 0) return true;
        return false;
    }

    /// <summary>Whether the ground and what stands on it allow a building with its middle at a cell. Who may build there is another question: see Match.CheckPlace.</summary>
    /// <param name="rough">Closer together, on gentle slopes and beside ramps. Nobody is shut in either way.</param>
    public Site SiteFor(UnitType building, int cell, bool legs, int tick, bool rough = false)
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
        switch (FootingOf(building, cell, rough))
        {
            case Footing.Uneven: return Site.Uneven;
            case Footing.Deep:
                if (building.OnWater) break;
                if (building.MakesLandUnits) return Site.NeedsLand; // they would drive into the sea
                if (!legs) return Site.NeedsLegs;
                break;
            case var footing:
                if (building.OnWater) return Site.NeedsWater;
                if (footing == Footing.Floods && (!legs || building.Role == Role.GoldRefinery) && IsClosed(Mover.Land, cell, tick)) return Site.UnderWater;
                break;
        }
        foreach (int near in Under(building, cell, rough ? Gap : Street)) if (_blocked[near] || _wall[near] != 0) return Site.Taken;
        if (!rough) foreach (int near in Under(building, cell, RampRoom)) if (_ramp[near]) return Site.OnRamp;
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
        // Every arc floods the ground from its own place, all at the same time, until they meet. So it ends as soon as the
        // smaller part is full or both are joined, and nobody goes through a whole sea to find out about a pond.
        int arcs = _arcs.Count, first = _search + 1;
        _search += arcs;
        while (_floods.Count < arcs) _floods.Add(new Queue<int>());
        _of.Clear();
        _size.Clear();
        for (int n = 0; n < arcs; n++) { _of.Add(n); _size.Add(0); _floods[n].Clear(); }
        for (int n = 0; n < arcs; n++) Visit(n, _arcs[n]);
        for (int one = 0; one < arcs; one++)
        {
            int region = Region(mover, _arcs[one]);
            if (Enumerable.Range(0, one).Any(n => Region(mover, _arcs[n]) == region)) continue; // looked at already
            // Of this ground: the parts that still grow, and whether one is full that is no small corner.
            bool full = false;
            while (true)
            {
                int growing = 0;
                bool large = false;
                for (int n = one; n < arcs; n++)
                {
                    if (_of[n] != n || _floods[n].Count == 0 || Region(mover, _arcs[n]) != region) continue;
                    growing++;
                    large |= _size[n] > Corner;
                }
                if (growing == 0 || growing == 1 && !full) break;
                if (full && large) return true;
                for (int n = one; n < arcs; n++)
                {
                    if (_of[n] != n || Region(mover, _arcs[n]) != region) continue;
                    for (int steps = 0; steps < 8 && _of[n] == n && _floods[n].TryDequeue(out int at); steps++)
                    {
                        _size[n]++;
                        int x = at % Width, y = at / Width;
                        if (x > 0 && Joined(at, at - 1)) Visit(n, at - 1);
                        if (x < Width - 1 && Joined(at, at + 1)) Visit(n, at + 1);
                        if (y > 0 && Joined(at, at - Width)) Visit(n, at - Width);
                        if (y < Height - 1 && Joined(at, at + Width)) Visit(n, at + Width);
                        if (Part(n) != n) break;
                        if (_floods[n].Count > 0 || _size[n] <= Corner) continue;
                        if (full) return true;
                        full = true;
                    }
                }
            }
        }
        return false;

        void Put(int x, int y) => _around.Add((uint)x < Width && (uint)y < Height && Free(y * Width + x) ? y * Width + x : -1);
        bool Free(int c)
        {
            if (_tight[c] > 0 || _wall[c] is > 0 and var wall && (wall & 8) == 0 || !EverOpen(mover, c)) return false;
            int dx = c % Width - left, dy = c / Width - top;
            return dx < 1 || dy < 1 || dx > wide - 2 || dy > deep - 2;
        }
        bool Joined(int a, int b) => Free(b) && CanStep(mover, a, b) && CanStep(mover, b, a);
int Part(int n) { while (_of[n] != n) n = _of[n]; return n; }
        void Visit(int from, int c)
        {
            int part = Part(from);
            if (_reached[c] < first) { _reached[c] = first + part; _floods[part].Enqueue(c); return; }
            int other = Part(_reached[c] - first);
            if (other == part) return;
            // They have met. The one with more to do takes over the other.
            if (_floods[other].Count > _floods[part].Count) (part, other) = (other, part);
            _of[other] = part;
            _size[part] += _size[other];
            while (_floods[other].TryDequeue(out int rest)) _floods[part].Enqueue(rest);
        }
    }
}
