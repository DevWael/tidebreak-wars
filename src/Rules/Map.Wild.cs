namespace TidebreakWars.Rules;

// The wild land changes the ground in the middle of a match: lava flows over it and becomes rock.
public sealed partial class Map
{
    private readonly List<int> _lava = [];

    /// <summary>Lava flows here. Nobody drives into it and nothing can be built, but whoever is in it gets out.</summary>
    public bool IsLava(int cell) => _lava.Count > 0 && _lava.Contains(cell);

    /// <summary>Lava comes over some cells.</summary>
    internal void Pour(ReadOnlySpan<int> cells)
    {
        foreach (int cell in cells) { _blocked[cell] = true; _lava.Add(cell); }
        Renew(cells);
    }

    /// <summary>A building that burnt down has opened its cells: lava closes them again.</summary>
    internal void KeepLava()
    {
        foreach (int cell in _lava) if (!_blocked[cell]) { _blocked[cell] = true; Renew([cell]); }
    }

    /// <summary>The lava is rock now, and carries. Ways, regions and the way to safety are measured anew.</summary>
    /// <param name="tops">How high each cell is now, in mm.</param>
    internal void Harden(int[] cells, int[] tops)
    {
        byte rock = (byte)Array.FindIndex(GroundKind.All, g => g.Id == "gravel");
        for (int n = 0; n < cells.Length; n++)
        {
            int cell = cells[n];
            (Ground[cell], Kind[cell], _blocked[cell], _ice[cell], _quick[cell]) = (tops[n], rock, false, false, false);
            Floor[cell] = FloorOf(cell);
            for (int lane = 0; lane < Lanes; lane++) _barred[lane][cell] = false;
            for (int m = 0; m < 4; m++) CloseTimes((Mover)m, cell);
        }
        _lava.Clear();
        foreach (int cell in cells) foreach (Mover mover in _movers) for (int n = 0; n < 9; n++) FindSteps(mover, cell + (n / 3 - 1) * Width + n % 3 - 1);
        foreach (int cell in cells) for (int n = 0; n < 9; n++) { int near = cell + (n / 3 - 1) * Width + n % 3 - 1; _ramp[near] = _deck[near] > 0 || IsSlope(near); }
        Parallel.ForEach(_movers, FindRegions);
        if (Plan.Starts.Length == 2) FindRetreatTimes(); else Parallel.ForEach(_movers, mover => NearerSafety(mover, cells));
        RenewBlocks(cells);
    }

    /// <summary>A wood has burnt down: open ground, on which nobody hides and hovercraft drive too.</summary>
    internal void Scorch(int[] cells)
    {
        byte open = (byte)Array.FindIndex(GroundKind.All, g => g.Id == "plain");
        foreach (int cell in cells)
        {
            Kind[cell] = open;
            for (int lane = 0; lane < Lanes; lane++) _barred[lane][cell] = false;
        }
        Parallel.ForEach(_movers, FindRegions);
        Renew(cells);
    }

    /// <summary>New ground can only bring safety nearer, so the times are mended from there on and not all measured anew. For ships the ground is gone.</summary>
    private void NearerSafety(Mover mover, int[] cells)
    {
        int[] time = _open[Lane(mover)];
        if (mover == Mover.Ship) { foreach (int cell in cells) if (!EverOpen(mover, cell)) time[cell] = int.MaxValue; return; }
        var safe = new List<int>();
        foreach (int cell in cells) if (IsSafeGround(mover, cell)) { time[cell] = 0; safe.Add(cell); }
        Spread(mover, time, touched: safe);
    }

    private void Renew(ReadOnlySpan<int> cells)
    {
        foreach (int cell in cells) foreach (Mover mover in _movers) for (int n = 0; n < 9; n++) FindSteps(mover, cell + (n / 3 - 1) * Width + n % 3 - 1);
        RenewBlocks(cells);
    }

    private void RenewBlocks(ReadOnlySpan<int> cells)
    {
        if (Blocks == null || cells.Length == 0) return;
        (int left, int top, int right, int bottom) = (Width, Height, 0, 0);
        foreach (int cell in cells) (left, top, right, bottom) = (Math.Min(left, cell % Width), Math.Min(top, cell / Width), Math.Max(right, cell % Width), Math.Max(bottom, cell / Width));
        Blocks.Renew(left - 1, top - 1, right + 1, bottom + 1);
    }
}
