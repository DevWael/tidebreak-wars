namespace TidebreakWars.Rules;

/// <summary>A gate in a ridge of soft sand, which a dune can bury. Gates are in pairs: of two that follow each other in the list one is always buried. All numbers in mm.</summary>
/// <param name="Place">Its middle.</param>
/// <param name="Way">The direction of whoever drives through it, x and y, 1000 long.</param>
/// <param name="Half">Half of its width.</param>
/// <param name="High">How high the dune in it stands above the ground.</param>
public sealed record DuneGate(int[] Place, int[] Way, int Half, int High);

/// <summary>One dune as it lies in its gate: which cells it changes, how high they are then, and how high they are without it.</summary>
public sealed class Dune
{
    /// <summary>How far the dune goes from its crest towards the wind and behind it, in mm.</summary>
    private const int Back = 54_000, Lee = 30_000, Soft = 1500;

    public readonly DuneGate Gate;
    public readonly int[] Cells, Tops, Flat;
    /// <summary>Which of the cells are soft sand while it lies there. The rim is only a slope.</summary>
    public readonly bool[] IsDeep;
    /// <summary>The kinds of ground without it.</summary>
    private readonly byte[] _kinds;

    internal Dune(Map map, DuneGate gate, int number)
    {
        Gate = gate;
        var found = new List<(int Cell, int Top)>();
        int reach = (Back + 34_000) / Map.CellSize, middle = map.CellAt(gate.Place[0], gate.Place[1]), cx = middle % map.Width, cy = middle / map.Width;
        for (int y = Math.Max(1, cy - reach); y < Math.Min(map.High - 1, cy + reach); y++)
            for (int x = Math.Max(1, cx - reach); x < Math.Min(map.Wide - 1, cx + reach); x++)
            {
                int cell = y * map.Width + x;
                long dx = map.CentreX(cell) - gate.Place[0], dy = map.CentreY(cell) - gate.Place[1];
                int along = (int)((dx * gate.Way[0] + dy * gate.Way[1]) / 1000), across = (int)((dy * gate.Way[0] - dx * gate.Way[1]) / 1000);
                // Its crest winds a little, and it leans on the ridge at both ends.
                int behind = along - WildClock.Noise((uint)(number * 7 + 3), map.CentreX(cell), map.CentreY(cell), 24_000) * 7;
                long part = behind < 0 ? 1000 + behind * 1000L / Back : 1000 - behind * 1000L / Lee, side = Math.Clamp((gate.Half + 46_000 - Math.Abs(across)) / 20L, 0, 1000);
                if (part <= 0 || side <= 0) continue;
                part = behind < 0 ? part * (600 + part * 2 / 5) / 1000 : part;
                int top = map.Ground[middle] + (int)(gate.High * part / 1000 * side / 1000) + WildClock.Noise((uint)(number * 7 + 5), map.CentreX(cell), map.CentreY(cell), 11_000) * 3 / 10 * (int)part / 1000;
                // Where the slope of the ridge stands higher already only its sand gets soft, or there would be a way around the dune.
                if (top > map.Ground[cell] + 120 || map.Ground[cell] > map.Ground[middle] + Soft && map.Kind[cell] != _drift) found.Add((cell, Math.Max(top, map.Ground[cell])));
            }
        (Cells, Tops, Flat) = ([.. found.Select(f => f.Cell)], [.. found.Select(f => f.Top)], [.. found.Select(f => map.Ground[f.Cell])]);
        IsDeep = [.. found.Select(f => f.Top > map.Ground[middle] + Soft)];
        _kinds = [.. Cells.Select(c => map.Kind[c])];
    }

    /// <summary>What kind of ground a cell is, with the dune or without it.</summary>
    internal byte KindOf(int n, bool lies) => lies && IsDeep[n] ? _drift : _kinds[n];
    private static readonly byte _drift = (byte)Array.FindIndex(GroundKind.All, g => g.Id == "drift");
}

/// <summary>
/// Dunes that walk. On a map with gates of soft sand one gate of each pair is buried. In every storm a dune walks from one gate of a pair to the
/// other: the sand closes the one that was open, and when the air clears the other one is free. The seed decides which gates begin, which pair is
/// first and when. It is a part of the land, so no switch turns it off.
/// </summary>
public static class DunePlan
{
    private const int First = 4 * 60 + 20, FirstRoom = 100, Between = 4 * 60 + 15, Room = 60, Last = 75 * 60; // seconds
    /// <summary>In seconds after the storm has come: when the sand begins to close a gate, when it is closed, and when the other one is free.</summary>
    public const int Closes = 36, Closed = 62, Opens = 70;
    public const int Danger = Opens, Lasts = 118;
    /// <summary>How far around the middle of a gate it is dangerous, in m.</summary>
    public const int Reach = 66;

    /// <summary>A place for each gate: the one that gets buried. Its gold is what lies in the other gate of the pair.</summary>
    internal static WildPlan Of(MapPlan map)
    {
        DuneGate[] gates = map.Dunes!;
        return new WildPlan(WildKind.Dunes, [.. gates.Select((gate, n) => new WildPlace([gate.Place[0] / 1000, gate.Place[1] / 1000], Reach, [[new(-60, 700, 0, 0, 0), new(1980, 700, 0, 0, 80)]], 0, [gates[n ^ 1].Place[0] / 1000, gates[n ^ 1].Place[1] / 1000], [1, 0]))]);
    }

    /// <summary>Which gates are buried when the match begins, and which one each storm buries and when, in seconds.</summary>
    internal static (int[] Buried, (int Gate, int From)[] Storms) Draw(int gates, ref Random64 dice)
    {
        int[] buried = [.. Enumerable.Range(0, gates / 2).Select(_ => 0)];
        for (int n = 0; n < buried.Length; n++) buried[n] = n * 2 + dice.Next(2);
        int[] now = [.. buried];
        var storms = new List<(int, int)>();
        for (int from = First + dice.Next(FirstRoom + 1), pair = dice.Next(buried.Length); from < Last; from += Between + dice.Next(Room + 1), pair = (pair + 1) % buried.Length) storms.Add((now[pair] ^= 1, from));
        return (buried, [.. storms]);
    }
}

// Ground that the wind takes away and brings.
public sealed partial class Map
{
    private readonly HashSet<int> _gate = [];
    /// <summary>In a gate nobody builds and nobody waits, buried or not: as on a ramp.</summary>
    internal void KeepFree(Dune dune)
    {
        foreach (int cell in dune.Cells) { _gate.Add(cell); _ramp[cell] = true; }
    }

    /// <summary>A dune lies down in one gate and has left another. Ways, regions and the way to safety are measured once for both.</summary>
    internal void Shift(Dune? comes, Dune? goes)
    {
        EndMeasuring();
        List<int> all = [];
        foreach ((Dune? dune, bool lies) in ((Dune?, bool)[])[(goes, false), (comes, true)])
        {
            if (dune == null) continue;
            for (int n = 0; n < dune.Cells.Length; n++)
            {
                int cell = dune.Cells[n];
                (Ground[cell], Kind[cell], _blocked[cell]) = (lies ? dune.Tops[n] : dune.Flat[n], dune.KindOf(n, lies), false);
                Floor[cell] = FloorOf(cell);
                for (int lane = 0; lane < Lanes; lane++) _barred[lane][cell] = GroundKind.All[Kind[cell]].Speed[(int)(Tread)LaneTread[lane]] == 0;
                for (int m = 0; m < 4; m++) CloseTimes((Mover)m, cell);
            }
            all.AddRange(dune.Cells);
        }
        _lava.Clear();
        int[] cells = [.. all];
        FindStepsAround(cells);
        foreach (int cell in cells) for (int n = 0; n < 9; n++) { int near = cell + (n / 3 - 1) * Width + n % 3 - 1; _ramp[near] = _deck[near] > 0 || _gate.Contains(near) || IsSlope(near); }
        MeasureAround(cells);
        RenewBlocks(cells);
    }

    private static readonly Tread[] LaneTread = [Tread.Tracks, Tread.Hover, Tread.Keel, Tread.Foot];
}
