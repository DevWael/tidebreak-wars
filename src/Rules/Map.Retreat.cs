namespace TidebreakWars.Rules;

// The times to safe ground after the ground has changed. To measure a map of 920,000 cells anew took 100 ms and more, and everything stood still while a bridge fell.
public sealed partial class Map
{
    /// <summary>Searches that have measured only a part of the way to their goal so far.</summary>
    internal readonly List<PathFinder> Measuring = [];

    /// <summary>Call it before the ground, the ice or the sea of this match changes: they measure the rest by what is still true.</summary>
    internal void EndMeasuring() { while (Measuring.Count > 0) Measuring[^1].EndMeasuring(); }

    /// <summary>Cells whose ground changed since the times were measured. A wood that burns down does not measure them, so the next bridge that falls has to know of it.</summary>
    private readonly List<int> _unmeasured = [];
    private bool _basesAreOld; // new ground brought safety nearer, and the times of the bases have not heard of it

    /// <summary>Everything that follows from the ground of these cells: regions, times to safe ground, and the blocks of the searches.</summary>
    private void MeasureAround(ReadOnlySpan<int> cells)
    {
        _unmeasured.AddRange(cells);
        List<int> ring = RingOf(_unmeasured);
        _unmeasured.Clear();
        // Neither asks for the other. The longest come first.
        Parallel.For(0, 2 * _movers.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, n => { if (n % 2 == 0) FindRetreatTimes(_movers[n / 2], ring); else FindRegions(_movers[n / 2]); });
        _basesAreOld = false;
    }

    /// <summary>Some cells and all around them, each once.</summary>
    private List<int> RingOf(List<int> cells)
    {
        var known = new HashSet<int>(cells.Count * 2);
        var ring = new List<int>();
        foreach (int cell in cells)
            for (int y = Math.Max(0, cell / Width - 1); y <= Math.Min(Height - 1, cell / Width + 1); y++)
                for (int x = Math.Max(0, cell % Width - 1); x <= Math.Min(Width - 1, cell % Width + 1); x++)
                    if (known.Add(y * Width + x)) ring.Add(y * Width + x);
        return ring;
    }

    /// <summary>The time from each cell to the nearest safe one.</summary>
    /// <param name="ring">Nothing: everything is measured. Else the times are right but for what changed: the ground of these cells, and which cells are safe.</param>
    /// <param name="changed">Gets the cells with another time than before, and those of the ring.</param>
    private void Measure(Mover mover, int[] time, bool[] safe, List<int>? ring, List<int>? changed = null)
    {
        if (ring == null)
        {
            for (int cell = 0; cell < Cells; cell++) time[cell] = safe[cell] ? 0 : int.MaxValue;
            Spread(mover, time);
            return;
        }
        Tread tread = TreadOf(mover);
        int pace = Pace[Sea(mover)];
        byte[] state = System.Buffers.ArrayPool<byte>.Shared.Rent(Cells); // 1: its time may be wrong. 2: it got a better one
        Array.Clear(state, 0, Cells);
        var wrong = new List<int>(ring);
        foreach (int cell in ring) state[cell] = 1;
        for (int cell = 0; cell < Cells; cell++) if (safe[cell] != (time[cell] == 0) && state[cell] == 0) { state[cell] = 1; wrong.Add(cell); }

        // Whoever had his time from one of those, and from nobody else, has to look for a new one too.
        int first = wrong.Count;
        for (int n = 0; n < wrong.Count; n++)
        {
            int cell = wrong[n];
            for (int way = 0; way < 8; way++)
                if (Beside(cell, way) is >= 0 and var next && state[next] == 0 && time[next] is > 0 and < int.MaxValue && (n < first || Arrival(cell, next, way) == time[next]) && !IsHeld(next)) { state[next] = 1; wrong.Add(next); }
        }
        int[] before = [.. wrong.Select(cell => time[cell])];
        foreach (int cell in wrong) time[cell] = safe[cell] ? 0 : int.MaxValue;

        // They begin with what those beside them tell, whose times are right.
        var begin = new List<(int Time, int Cell)>();
        foreach (int cell in wrong)
        {
            for (int way = 0; way < 8 && time[cell] > 0; way++)
                if (Beside(cell, way) is >= 0 and var from && state[from] != 1) time[cell] = Math.Min(time[cell], Arrival(from, cell, way));
            if (time[cell] < int.MaxValue) begin.Add((time[cell], cell));
        }
        begin.Sort();
        List<int>[] lists = ListsFor(mover, tread);
        for (int now = 0, waiting = 0, at = 0; waiting > 0 || at < begin.Count; now++)
        {
            if (waiting == 0) now = begin[at].Time;
            List<int> list = lists[now % lists.Length];
            for (; at < begin.Count && begin[at].Time == now; at++, waiting++) list.Add(begin[at].Cell);
            foreach (int cell in list)
            {
                if (time[cell] != now) continue;
                for (int way = 0; way < 8; way++)
                {
                    if (Beside(cell, way) is not (>= 0 and var next) || Arrival(cell, next, way) is var arrive && arrive >= time[next]) continue;
                    if (state[next] == 0) { state[next] = 2; changed?.Add(next); }
                    time[next] = arrive;
                    lists[arrive % lists.Length].Add(next);
                    waiting++;
                }
            }
            waiting -= list.Count;
            list.Clear();
        }
        if (changed != null) for (int n = 0; n < wrong.Count; n++) if (n < ring.Count || time[wrong[n]] != before[n]) changed.Add(wrong[n]);
        System.Buffers.ArrayPool<byte>.Shared.Return(state);

        // The cell beside another in one of eight directions, or -1.
        int Beside(int cell, int way)
        {
            int x = cell % Width + (way is 0 or 3 or 5 ? -1 : way is 2 or 4 or 7 ? 1 : 0), y = cell / Width + (way < 3 ? -1 : way > 4 ? 1 : 0);
            return (uint)x >= Width || (uint)y >= Height ? -1 : y * Width + x;
        }

        // When somebody arrives who goes on from there, or never.
        int Arrival(int from, int to, int way)
        {
            if (time[from] == int.MaxValue || !EverOpen(mover, to) || !IsGroundFor(mover, to, from)) return int.MaxValue;
            return time[from] + (way is 0 or 2 or 5 or 7 ? 2828 : 2000) / (pace * SpeedAt(tread, from) / 100) + 1;
        }

        // Whether one whose time is right gives it this time.
        bool IsHeld(int cell)
        {
            for (int way = 0; way < 8; way++) if (Beside(cell, way) is >= 0 and var from && state[from] == 0 && time[from] < time[cell] && Arrival(from, cell, way) == time[cell]) return true;
            return false;
        }
    }

    private static Tread TreadOf(Mover mover) => mover switch { Mover.Land => Tread.Tracks, Mover.Hover => Tread.Hover, Mover.Ship => Tread.Keel, _ => Tread.Foot };

    /// <summary>One list for each time. No step takes longer than there are lists, so they can be used in turn.</summary>
    private List<int>[] ListsFor(Mover mover, Tread tread)
    {
        int slowest = Pace[Sea(mover)];
        foreach (int percent in _speed[(int)tread]) slowest = Math.Min(slowest, Pace[Sea(mover)] * percent / 100);
        var lists = new List<int>[2828 / Math.Max(1, slowest) + 2];
        for (int n = 0; n < lists.Length; n++) lists[n] = [];
        return lists;
    }

    /// <summary>For the tests: the first time to safe ground that is not what it would be if everything were measured anew, or nothing.</summary>
    internal string? WrongTime()
    {
        string? found = null;
        int[]?[] retreat = [.. _retreat.Select(t => (int[]?)t?.Clone())], open = [.. _open.Select(t => (int[]?)t?.Clone())];
        Box?[] own = [.. _own];
        FindRetreatTimes();
        for (int n = 0; n < retreat.Length; n++) for (int cell = 0; retreat[n] != null && cell < Cells; cell++) if (_retreat[n][cell] != retreat[n]![cell]) found ??= $"retreat {n}, cell {cell}: {retreat[n]![cell]} and not {_retreat[n][cell]}";
        for (int n = 0; n < open.Length; n++) for (int cell = 0; open[n] != null && cell < Cells; cell++) if (_open[n][cell] != open[n]![cell]) found ??= $"open {n}, cell {cell}: {open[n]![cell]} and not {_open[n][cell]}";
        for (int n = 0; n < own.Length; n++)
            if ((own[n] == null) != (_own[n] == null) || own[n] is { } a && _own[n] is { } b && ((a.Left, a.Top, a.Wide, a.High) != (b.Left, b.Top, b.Wide, b.High) || !a.Times.AsSpan().SequenceEqual(b.Times))) found ??= $"the times of base {n / Lanes} for lane {n % Lanes}";
        return found;
    }
}
