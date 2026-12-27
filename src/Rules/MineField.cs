namespace TidebreakWars.Rules;

/// <summary>A mine that lies on the ground or in the water.</summary>
/// <param name="Sea">It waits for ships. The others wait for everybody who drives or walks.</param>
/// <param name="Born">The tick in which it was laid.</param>
/// <param name="Known">The sides that know where it lies, one bit each.</param>
public readonly record struct Mine(int X, int Y, byte Player, byte Side, bool Sea, int Born, int Known)
{
    public bool IsKnownTo(int side) => (Known >> side & 1) != 0;
}

/// <summary>What became of a mine that did not go off under somebody.</summary>
public enum MineEnd : byte { Washed, Cleared, Old, Shot }

/// <summary>Where the mines of one order go. The screen asks the same before the order is given.</summary>
public static class MineField
{
    /// <summary>mm between two mines of a field: nobody drives between them.</summary>
    public const int LandGap = 7_000, SeaGap = 12_000;
    /// <summary>How many one order lays at most, and how many of a player can lie at the same time.</summary>
    public const int MostAtOnce = 24, Most = 60;
    public const int LandPrice = 50, SeaPrice = 100;

    /// <summary>Whether a mine can lie on a cell at a tick: on dry ground, or in water that carries ships.</summary>
    public static bool CanLieAt(Map map, bool sea, int cell, int tick) => cell >= 0 && map.Has(cell) && !map.IsBlocked(cell) && !map.IsDeck(cell) && map.EverOpen(sea ? Mover.Ship : Mover.Land, cell) && !map.IsClosed(sea ? Mover.Ship : Mover.Land, cell, tick);

    public static int PriceOf(bool sea) => sea ? SeaPrice : LandPrice;

    /// <summary>The places between two cells: on a line, or in the rectangle between them with every second row moved by half a gap. One cell alone gives a small patch.</summary>
    public static List<int> Places(Map map, bool sea, int from, int to, bool area)
    {
        int gap = sea ? SeaGap : LandGap, ax = map.CentreX(from), ay = map.CentreY(from), bx = map.CentreX(to), by = map.CentreY(to);
        long wide = Math.Abs(bx - ax), high = Math.Abs(by - ay);
        var places = new List<int>();
        if (wide < gap && high < gap)
        {
            Put(ax, ay);
            foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(-1, -1), (1, -1), (1, 1), (-1, 1)]) Put(ax + x * gap * 7 / 10, ay + y * gap * 7 / 10);
        }
        else if (!area)
        {
            int count = Math.Min(MostAtOnce, (Numbers.Sqrt(wide * wide + high * high) + gap / 2) / gap + 1);
            long length = Math.Max(1, Numbers.Sqrt(wide * wide + high * high)), all = Math.Min(length, (count - 1L) * gap);
            for (int n = 0; n < count; n++) Put((int)(ax + (bx - ax) * all * n / (count - 1) / length), (int)(ay + (by - ay) * all * n / (count - 1) / length));
        }
        else
        {
            int left = Math.Min(ax, bx), top = Math.Min(ay, by), columns = (int)(wide / gap) + 1, rows = (int)(high / gap) + 1;
            for (int row = 0; row < rows; row++)
                for (int n = 0; n < columns; n++)
                {
                    int column = row % 2 == 0 ? n : columns - 1 - n, x = left + column * gap + (row % 2 == 1 ? gap / 2 : 0); // there and back, so nobody walks an empty row
                    if (x <= left + wide + gap / 4) Put(x, top + row * gap);
                }
        }
        return places;

        void Put(int x, int y)
        {
            if (places.Count >= MostAtOnce || x < 0 || y < 0 || x >= map.Wide * Map.CellSize || y >= map.High * Map.CellSize) return;
            int cell = map.CellAt(x, y);
            if (!places.Contains(cell)) places.Add(cell);
        }
    }
}
