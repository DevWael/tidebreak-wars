namespace TidebreakWars.Rules;

/// <summary>
/// Chooses where things lie on a map, by the seed of the match, so that nobody knows it before somebody has looked.
/// Everything comes in pairs, one for each side. On a map that is exactly the same when turned they are mirror images. On
/// natural land the partner of a place is the one near the mirror image that takes the other side just as long to reach,
/// for tanks at Ebb and when the sea comes, and for ships at Flood. Use it for vents, salvage fields and whatever else a match wants to hide.
/// </summary>
public sealed class Places(Map map, ulong seed)
{
    private Random64 _dice = Start(seed);
    private readonly List<int> _taken = [];

    private static Random64 Start(ulong seed)
    {
        // Two matches that start a second apart have seeds that differ by one. A few throws pull them apart.
        var dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 1702);
        for (int n = 0; n < 8; n++) dice.Next(2);
        return dice;
    }

    public int Next(int limit) => _dice.Next(limit);

    private const int Unfair = 5;               // percent by which the ways of the two sides may differ
    private readonly int[][] _time = new int[6][];  // in 1/16 ticks: for each side its three ways, see Way

    /// <summary>
    /// The ways that have to be equal. A tank at Ebb and a ship at Flood are not enough: when the sea has risen by a third,
    /// the short way of one side can be under water while the other still drives. That side then loses its own vent.
    /// </summary>
    private enum Way { TankAtEbb, TankAtRising, ShipAtFlood }

    /// <summary>What a side needs to get to a place: a tank at Ebb, or a ship at Flood.</summary>
    public int TimeTo(int side, bool ship, int cell) => TimeTo(side, ship ? Way.ShipAtFlood : Way.TankAtEbb, cell);

    private int TimeTo(int side, Way way, int cell) => (_time[side * 3 + (int)way] ??= Measure(side, way))[cell];

    private int[] Measure(int side, Way kind)
    {
        bool ship = kind == Way.ShipAtFlood;
        const int tank = 325, boat = 400; // mm per tick, today's Halberd and Lamplighter
        Tread tread = ship ? Tread.Keel : Tread.Tracks;
        Mover mover = ship ? Mover.Ship : Mover.Land;
        int tick = ship ? Tide.FloodAt : kind == Way.TankAtRising ? (Tide.RisingAt * 2 + Tide.FloodAt) / 3 : 0, start = map.Home(side, mover);
        var time = new int[Map.Cells];
        Array.Fill(time, int.MaxValue);
        var queue = new PriorityQueue<int, (int, int)>();
        queue.Enqueue(start, (time[start] = 0, start));
        while (queue.TryDequeue(out int cell, out (int So, int) far))
        {
            if (far.So != time[cell]) continue;
            int steps = map.StepsFrom(mover, cell);
            for (int bit = 0; bit < 8; bit++)
            {
                if ((steps >> bit & 1) == 0) continue;
                int way = bit < 4 ? bit : bit + 1, next = cell + (way / 3 - 1) * Map.Width + way % 3 - 1;
                if (map.IsClosed(mover, next, tick)) continue;
                int arrive = far.So + (way % 2 == 0 ? 2828 : 2000) * 16 / PathFinder.SpeedOn(map, tread, ship ? boat : tank, next, tick);
                if (arrive < time[next]) queue.Enqueue(next, (time[next] = arrive, next));
            }
        }
        return time;
    }

    /// <summary>How unequal two places are for the two sides, in percent: each side's way to its own, and to the other's.</summary>
    public int Difference(int mine, int theirs)
    {
        int worst = 0;
        foreach (Way way in (ReadOnlySpan<Way>)[Way.TankAtEbb, Way.ShipAtFlood, Way.TankAtRising])
            foreach ((int a, int b) in (ReadOnlySpan<(int, int)>)[(mine, theirs), (theirs, mine)])
            {
                long one = TimeTo(0, way, a), other = TimeTo(1, way, b);
                if (way == Way.TankAtRising && one == int.MaxValue && other == int.MaxValue) continue; // the sea stops both
                if (one == int.MaxValue || other == int.MaxValue) return int.MaxValue;
                worst = Math.Max(worst, (int)(Math.Abs(one - other) * 100 / Math.Max(1, Math.Min(one, other))));
            }
        return worst;
    }

    /// <summary>The place that is for side 1 what a cell is for side 0, or -1 when there is none that is fair.</summary>
    /// <param name="fits">Which cells will do.</param>
    public int Partner(int cell, Func<int, bool> fits)
    {
        int there = map.Mirror(cell);
        if (map.Plan.Mirror) return there;
        int best = -1, least = Unfair + 1, reach = 14, x = there % Map.Width, y = there / Map.Width;
        for (int cy = Math.Max(0, y - reach); cy <= Math.Min(map.High - 1, y + reach); cy += 2)
            for (int cx = Math.Max(0, x - reach); cx <= Math.Min(map.Wide - 1, x + reach); cx += 2)
            {
                int other = cy * Map.Width + cx;
                if (fits(other) && Difference(cell, other) is var so && so < least) (least, best) = (so, other);
            }
        return best;
    }

    /// <summary>Keeps other places away from here. Call it for both of a pair.</summary>
    public void Take(int cell) => _taken.Add(cell);

    /// <summary>A cell and its partner for the other side, or -1 when the map has no room left. The first is the one nearer to side 0.</summary>
    /// <param name="from">Cells that will do. All that are asked about lie on level seabed with room around them, see Seabed.</param>
    /// <param name="gap">Metres to everything that was placed before, and between the two.</param>
    public (int Mine, int Theirs) Pair(IReadOnlyList<int> from, int gap)
    {
        var fit = new HashSet<int>(from); // only asked, never gone through
        for (long apart = gap * 1000L; apart > 10_000 && from.Count > 0; apart = apart * 9 / 10)
            for (int tries = 0; tries < 200; tries++)
            {
                int cell = from[_dice.Next(from.Count)];
                if (_taken.Exists(t => World.DistanceTo(cell, t) < apart * apart)) continue;
                int home = map.Home(0, Mover.Land), other = Partner(cell, fit.Contains);
                if (other < 0 || World.DistanceTo(cell, other) < apart * apart || _taken.Exists(t => World.DistanceTo(other, t) < apart * apart)) continue;
                _taken.Add(cell);
                _taken.Add(other);
                return World.DistanceTo(cell, home) <= World.DistanceTo(other, home) ? (cell, other) : (other, cell);
            }
        return (-1, -1);
    }

    /// <summary>
    /// Level seabed that tanks can reach at Ebb and ships at Flood, with as much room around it, and that nobody sees from
    /// where the armies start.
    /// </summary>
    /// <param name="room">Metres around the middle.</param>
    public List<int> Seabed(int room)
    {
        const int tankSight = 118_000, shipSight = 131_000; // from the middle of the base and of the fleet: what hovercraft and ships see from the edge
        int cells = room * 1000 / Map.CellSize, dry = map.Region(Mover.Land, map.Home(0, Mover.Land)), wet = map.Region(Mover.Ship, map.Home(0, Mover.Ship));
        var found = new List<int>();
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            if (map.Region(Mover.Land, cell) != dry || map.Region(Mover.Ship, cell) != wet || !IsFlats(cell)) continue;
            bool seen = false;
            for (int side = 0; side < 2; side++)
                seen |= World.DistanceTo(cell, map.Home(side, Mover.Land)) < (long)tankSight * tankSight || World.DistanceTo(cell, map.Home(side, Mover.Ship)) < (long)shipSight * shipSight;
            if (!seen && HasRoom(cell, cells)) found.Add(cell);
        }
        return found;
    }

    /// <summary>Dry for tanks all through the Ebb, and deep enough for ships all through the Flood.</summary>
    // On a map with more sea than land also reefs that tanks wade over at Ebb.
    private bool IsFlats(int cell) => map.Ground[cell] > (map.Plan.Wet ? -1000 : 0) && map.Ground[cell] < Tide.FloodLevel - Map.ShipDraft - 300 && map.CanPark(Mover.Land, cell);

    private bool HasRoom(int cell, int reach)
    {
        int cx = cell % Map.Width, cy = cell / Map.Width;
        for (int y = cy - reach; y <= cy + reach; y++)
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach) continue;
                if (x < 2 || y < 2 || x >= map.Wide - 2 || y >= map.High - 2 || !IsFlats(y * Map.Width + x)) return false;
            }
        return true;
    }

    // ---- Vents ----

    private static readonly string[] Winds = ["East", "South-East", "South", "South-West", "West", "North-West", "North", "North-East"];

    /// <summary>
    /// Three or four vents: a pair and one exactly between the bases, or two pairs and nothing in the middle. In the order
    /// that Map.Vents needs: vent n of one side is vent Length - 1 - n of the other.
    /// </summary>
    public Vent[] Vents()
    {
        const int room = Match.VentRadius / 1000;
        int gap = map.Plan.Mirror ? 74 : 90, x = map.Wide * Map.CellSize / 2, y = map.High * Map.CellSize / 2, middle = Map.CellAt(x - 1, y - 1);
        List<int> seabed = Seabed(room);
        if (!map.Plan.Mirror) (middle, x, y) = Middle(seabed) is >= 0 and var fair ? (fair, Map.CentreX(fair), Map.CentreY(fair)) : (-1, 0, 0);
        bool centre = Next(2) == 0 && middle >= 0;
        if (centre) { Take(middle); Take(map.Mirror(middle)); }
        (int first, int turned) = Pair(seabed, gap);
        // Two vents need two names, so the second pair lies in another direction.
        (int second, int last) = centre ? (-1, -1) : Pair([.. seabed.Where(c => Wind(c) != Wind(first) && Wind(c) != Wind(turned))], gap);
        if (second < 0 && !centre) (second, last) = Pair(seabed, gap); // on a narrow strait both pairs may lie the same way
        var vents = new List<Vent> { At(first), At(turned) };
        if (second >= 0) vents.InsertRange(1, [At(second), At(last)]);
        else if (centre) vents.Insert(1, new Vent("Middle Vent", middle, x, y));
        return Named(vents);
    }

    /// <summary>The place nearest to the middle of natural land that both sides reach equally fast, or -1.</summary>
    private int Middle(List<int> seabed)
    {
        int centre = Map.CellAt(map.Wide * Map.CellSize / 2, map.High * Map.CellSize / 2), best = -1;
        foreach (int cell in seabed)
            if (World.DistanceTo(cell, centre) < 40_000L * 40_000 && Difference(cell, cell) <= Unfair && (best < 0 || World.DistanceTo(cell, centre) < World.DistanceTo(best, centre))) best = cell;
        return best;
    }

    /// <summary>On natural land two vents can lie in the same direction. Then the nearer one to the middle is called so.</summary>
    private static Vent[] Named(List<Vent> vents)
    {
        for (int a = 0; a < vents.Count; a++)
            for (int b = 0; b < a; b++) if (vents[a].Name == vents[b].Name) vents[a] = vents[a] with { Name = "Outer " + vents[a].Name };
        return [.. vents];
    }

    private Vent At(int cell) => new($"{Winds[Wind(cell)]} Vent", cell, Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>In which of eight directions a cell lies from the middle of the map.</summary>
    private int Wind(int cell)
    {
        int x = 2 * (cell % Map.Width) + 1 - map.Wide, y = 2 * (cell / Map.Width) + 1 - map.High, wide = Math.Abs(x), high = Math.Abs(y);
        if (wide * 5 > high * 12) return x > 0 ? 0 : 4;
        if (high * 5 > wide * 12) return y > 0 ? 2 : 6;
        return y > 0 ? x > 0 ? 1 : 3 : x > 0 ? 7 : 5;
    }
}
