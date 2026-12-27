namespace TidebreakWars.Rules;

/// <summary>One piece of a wall: two by two cells of the map. Walls are no units: they lie on the map like bridges, so a hundred of them cost a tick next to nothing.</summary>
/// <remarks>A piece keeps its number for the whole match, because orders and shots name it. The number of one that is gone is used again when nobody believes in it any more.</remarks>
public sealed class Wall
{
    /// <summary>How many cells a piece is wide.</summary>
    public const int Wide = 2;
    /// <summary>Hit points of a piece.</summary>
    public const int Full = 900;
    /// <summary>What a piece costs, and how much more a gate is.</summary>
    public const int Price = 25, GatePrice = 75;
    /// <summary>The longest line of one order, in pieces.</summary>
    public const int Longest = 40;
    /// <summary>Pieces that one gate takes: three tanks fit beside each other.</summary>
    public const int GateWide = 3;
    /// <summary>Ticks until a new piece has all of its health.</summary>
    public const int RisesFor = 3 * Tide.TicksPerSecond;

    /// <summary>The cell in its north-west corner. Both numbers of it are even.</summary>
    public int Cell { get; internal set; }
    public byte Player { get; internal set; }
    public byte Side { get; internal set; }
    /// <summary>All pieces with this number were built together, and are sold together.</summary>
    public int Line { get; internal set; }
    /// <summary>It opens for its own side.</summary>
    public bool Gate { get; internal set; }
    /// <summary>In 1/100 of a hit point.</summary>
    public int Health { get; internal set; }
    /// <summary>Ticks for which it still grows, or is repaired. More than RisesFor: its turn comes after the others of the line.</summary>
    public int Rises { get; internal set; }
    /// <summary>Health that is still to come while it grows or is repaired: no more than what was paid for.</summary>
    internal int Due;
    /// <summary>The tick of the last hit. Nobody repairs under fire.</summary>
    internal int HitAt;
    /// <summary>For each side how it looked when that side last saw it: its health times two, plus one for a gate.</summary>
    private readonly int[] _looks = new int[World.MostPlayers];
    internal void ShowTo(int side) => _looks[side] = Health << 1 | (Gate ? 1 : 0);
    /// <summary>How a side saw it last.</summary>
    public (int Health, bool Gate) SeenAs(int side) => (_looks[side] >> 1, (_looks[side] & 1) != 0);
    /// <summary>What a whole piece like this one has cost: a gate has its share of the price for gates.</summary>
    public int Cost => Price + (Gate ? GatePrice / GateWide : 0);

    /// <summary>It has been broken or sold. Whoever did not see that still believes in it.</summary>
    public bool Gone { get; internal set; }
    /// <summary>The sides that have seen it, one bit for each.</summary>
    public int SeenBy { get; internal set; }

    /// <summary>Whether a side thinks that it stands there.</summary>
    public bool IsKnownTo(int side) => (SeenBy >> side & 1) != 0 || side == Side && !Gone;

    /// <summary>The north-west cell of the piece that a cell would belong to.</summary>
    public static int Corner(int width, int cell) => (cell / width & ~1) * width + (cell % width & ~1);

    /// <summary>
    /// The pieces of a line between two cells, in order. A line that is not straight gets one corner: it goes the longer way
    /// first. What is only one piece aside counts as straight, so that a hand need not be steady.
    /// </summary>
    public static List<int> Between(int width, int from, int to)
    {
        int x = from % width / Wide, y = from / width / Wide, dx = to % width / Wide - x, dy = to / width / Wide - y;
        if (Math.Abs(dx) <= 1 && Math.Abs(dy) >= 3) dx = 0;
        if (Math.Abs(dy) <= 1 && Math.Abs(dx) >= 3) dy = 0;
        var line = new List<int> { At(x, y) };
        bool across = Math.Abs(dx) >= Math.Abs(dy);
        for (int leg = 0; leg < 2; leg++, across = !across)
            for (int left = Math.Abs(across ? dx : dy); left > 0 && line.Count < Longest; left--)
            {
                if (across) x += Math.Sign(dx); else y += Math.Sign(dy);
                line.Add(At(x, y));
            }
        return line;
        int At(int px, int py) => py * Wide * width + px * Wide;
    }
}

/// <summary>One piece of a line that somebody is about to build.</summary>
/// <param name="Cell">Its north-west cell.</param>
/// <param name="Site">Why it cannot stand there. Such a piece is left out, and the others are built.</param>
/// <param name="There">A piece of his own stands there already.</param>
public readonly record struct WallPiece(int Cell, Site Site, bool Gate, bool There);

/// <summary>What a line would be: its pieces, what it costs and how long it is.</summary>
/// <param name="Problem">Why nothing at all can be built. Fine: something can.</param>
/// <param name="Metres">The length of what will be built.</param>
public sealed record WallPlan(WallPiece[] Pieces, int Price, int Metres, Site Problem);
