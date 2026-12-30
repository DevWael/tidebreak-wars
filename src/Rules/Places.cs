namespace TidebreakWars.Rules;

/// <summary>
/// Chooses where things lie on a map, by the seed of the match, so that nobody knows it before somebody has looked.
/// Everything comes in pairs, one for each side. On a map that is exactly the same when turned they are mirror images. On
/// natural land the partner of a place is the one near the mirror image that takes the other side just as long to reach,
/// for tanks at Ebb and when the sea comes and goes, and for ships at Flood. Use it for vents, salvage fields and whatever else a match wants to hide.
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
    private const int Late = 7 * Tide.TicksPerSecond * 16;  // and the time by which one may be back later after the Flood
    private const int Off = 5 * Tide.TicksPerSecond;        // and how much further from dry ground a place may lie, in ticks for a tank
    private readonly int[,][] _time = new int[map.Plan.Starts.Length, 4][];  // in 1/16 ticks: for each start place its ways, see Way

    /// <summary>
    /// What has to be equal. A tank at Ebb and a ship at Flood are not enough: when the sea has risen by a third, the short
    /// way of one side can be under water while the other still drives. And when the sea falls, one low place on its way
    /// lets a side come back to its own vent later than the other, at every tide.
    /// </summary>
    internal enum Way { TankAtEbb, ShipAtFlood, TankAtRising, TankAtFalling }

    /// <summary>What a side needs to get to a place: a tank at Ebb, or a ship at Flood.</summary>
    public int TimeTo(int side, bool ship, int cell) => TimeTo(side, ship ? Way.ShipAtFlood : Way.TankAtEbb, cell);

    internal int TimeTo(int side, Way way, int cell) => (_time[side, (int)way] ??= map.Once(("the ways to a vent", side, way), () => Measure(side, way)))[cell];

    private const int Tank = 325, Boat = 400; // mm per tick, today's Halberd and Lamplighter

    private int[] Measure(int side, Way way)
    {
        bool ship = way == Way.ShipAtFlood, waits = way == Way.TankAtFalling;
        Tread tread = ship ? Tread.Keel : Tread.Tracks;
        Mover mover = ship ? Mover.Ship : Mover.Land;
        int start = map.Home(side, mover), tick = way switch
        {
            Way.ShipAtFlood or Way.TankAtFalling => Tide.FloodAt, // who waits for the way to open is there before it does
            Way.TankAtRising => (Tide.RisingAt * 2 + Tide.FloodAt) / 3,
            _ => 0,
        };
        var time = new int[map.Cells];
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
                int turn = bit < 4 ? bit : bit + 1, next = cell + (turn / 3 - 1) * map.Width + turn % 3 - 1, from = far.So, now = waits ? tick + from / 16 : tick;
                if (time[next] <= from) continue; // half of them are nearer already, and need no asking
                if (map.IsClosed(mover, next, now))
                {
                    if (!waits) continue;
                    int wait = map.UntilOpen(mover, next, now);
                    (from, now) = (from + wait * 16, now + wait);
                }
                int arrive = from + (turn % 2 == 0 ? 2828 : 2000) * 16 / PathFinder.SpeedOn(map, tread, ship ? Boat : Tank, next, now);
                if (arrive < time[next]) queue.Enqueue(next, (time[next] = arrive, next));
            }
        }
        return time;
    }

    /// <summary>What a tank needs from a place to the nearest dry ground, whoever holds it.</summary>
    internal int ToDry(int cell)
    {
        int least = int.MaxValue;
        for (int start = 0; start < map.Plan.Starts.Length; start++) least = Math.Min(least, map.RetreatTime(start, Mover.Land, Tank, cell));
        return least;
    }

    /// <summary>
    /// How unequal two places are for the two sides, in percent: each side's way to its own, and to the other's. After the
    /// Flood both have waited long, so there only seconds count: Late is as bad as Unfair. And who has its vent nearer to dry
    /// ground holds it better through the Flood: tanks on the shore reach it, stay longer and come back first.
    /// </summary>
    /// <param name="side">The start place that the first one is for, and that of the second.</param>
    /// <param name="cross">Also compares the ways to the vent of the other one. On a coast for many nobody can lie equally far from the vents of all others.</param>
    public int Difference(int mine, int theirs, int side = 0, int otherSide = 1, bool cross = true)
    {
        int worst = (int)Math.Min(int.MaxValue, Math.Abs((long)ToDry(mine) - ToDry(theirs)) * Unfair / Off);
        for (Way way = 0; way <= Way.TankAtFalling; way++)
            foreach ((int a, int b) in cross ? (ReadOnlySpan<(int, int)>)[(mine, theirs), (theirs, mine)] : [(mine, theirs)])
            {
                long one = TimeTo(side, way, a), other = TimeTo(otherSide, way, b);
                if (way >= Way.TankAtRising && one == int.MaxValue && other == int.MaxValue) continue; // the sea stops both
                if (one == int.MaxValue || other == int.MaxValue) return int.MaxValue;
                long whole = way == Way.TankAtFalling ? Late * 100 / Unfair : Math.Max(1, Math.Min(one, other));
                worst = Math.Max(worst, (int)(Math.Abs(one - other) * 100 / whole));
            }
        return worst;
    }

    /// <summary>The place that is for side 1 what a cell is for side 0, or -1 when there is none that is fair.</summary>
    /// <param name="fits">Which cells will do.</param>
    /// <param name="off">How much further from dry ground it may lie, in ticks for a tank.</param>
    public int Partner(int cell, Func<int, bool> fits, int off = Off)
    {
        int there = map.Mirror(cell);
        if (map.Plan.Mirror) return there;
        int best = -1, least = Unfair + 1, reach = 14, x = there % map.Width, y = there / map.Width;
        for (int cy = Math.Max(0, y - reach); cy <= Math.Min(map.High - 1, y + reach); cy += 2)
            for (int cx = Math.Max(0, x - reach); cx <= Math.Min(map.Wide - 1, x + reach); cx += 2)
            {
                int other = cy * map.Width + cx;
                if (fits(other) && Math.Abs(ToDry(cell) - ToDry(other)) <= off && Difference(cell, other) is var so && so < least) (least, best) = (so, other);
            }
        return best;
    }

    /// <summary>Keeps other places away from here. Call it for both of a pair.</summary>
    public void Take(int cell) => _taken.Add(cell);

    /// <summary>A cell and its partner for the other side, or -1 when the map has no room left. The first is the one nearer to side 0.</summary>
    /// <param name="from">Cells that will do. All that are asked about lie on level seabed with room around them, see Seabed.</param>
    /// <param name="gap">Metres to everything that was placed before, and between the two.</param>
    /// <param name="off">How much further from dry ground one may lie than the other, in ticks for a tank.</param>
    /// <param name="least">When there is no room for the gap it shrinks, but not below this.</param>
    public (int Mine, int Theirs) Pair(IReadOnlyList<int> from, int gap, int off = Off, int least = 10)
    {
        var fit = new HashSet<int>(from); // only asked, never gone through
        for (long apart = gap * 1000L; apart > least * 1000L && from.Count > 0; apart = apart * 9 / 10)
            for (int tries = 0; tries < 200; tries++)
            {
                int cell = from[_dice.Next(from.Count)];
                if (_taken.Exists(t => map.Between(cell, t) < apart * apart)) continue;
                int home = map.Home(0, Mover.Land), other = Partner(cell, fit.Contains, off);
                if (other < 0 || map.Between(cell, other) < apart * apart || _taken.Exists(t => map.Between(other, t) < apart * apart)) continue;
                _taken.Add(cell);
                _taken.Add(other);
                return map.Between(cell, home) <= map.Between(other, home) ? (cell, other) : (other, cell);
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
        for (int cell = 0; cell < map.Cells; cell++)
        {
            if (map.Region(Mover.Land, cell) != dry || map.Region(Mover.Ship, cell) != wet || !IsFlats(cell)) continue;
            bool seen = false;
            for (int side = 0; side < 2; side++)
                seen |= map.Between(cell, map.Home(side, Mover.Land)) < (long)tankSight * tankSight || map.Between(cell, map.Home(side, Mover.Ship)) < (long)shipSight * shipSight;
            if (!seen && HasRoom(cell, cells)) found.Add(cell);
        }
        return found;
    }

    /// <summary>Dry for tanks all through the Ebb, and deep enough for ships all through the Flood.</summary>
    // On a map with more sea than land also reefs that tanks wade over at Ebb.
    private bool IsFlats(int cell) => map.Ground[cell] > (map.Plan.Wet ? -1000 : 0) && map.Ground[cell] < Tide.FloodLevel - Map.ShipDraft - 300 && map.CanPark(Mover.Land, cell);

    private bool HasRoom(int cell, int reach)
    {
        int cx = cell % map.Width, cy = cell / map.Width;
        for (int y = cy - reach; y <= cy + reach; y++)
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach) continue;
                if (x < 2 || y < 2 || x >= map.Wide - 2 || y >= map.High - 2 || !IsFlats(y * map.Width + x)) return false;
            }
        return true;
    }

    // ---- Vents ----

    private static readonly string[] Winds = ["East", "South-East", "South", "South-West", "West", "North-West", "North", "North-East"];

    /// <summary>
    /// Three or four vents: a pair and one exactly between the bases, or two pairs and nothing in the middle. Nobody can hold
    /// two of them from one place. In the order
    /// that Map.Vents needs: vent n of one side is vent Length - 1 - n of the other.
    /// </summary>
    public Vent[] Vents()
    {
        const int room = Match.VentRadius / 1000;
        int gap = map.Plan.Mirror ? 74 : 90, x = map.Wide * Map.CellSize / 2, y = map.High * Map.CellSize / 2, middle = map.CellAt(x - 1, y - 1);
        List<int> seabed = Seabed(room);
        if (!map.Plan.Mirror) (middle, x, y) = Middle(seabed) is >= 0 and var fair ? (fair, map.CentreX(fair), map.CentreY(fair)) : (-1, 0, 0);
        bool centre = Next(2) == 0 && middle >= 0;
        if (centre) { Take(middle); Take(map.Mirror(middle)); }
        (int first, int turned) = Find(seabed);
        if (first < 0) return middle >= 0 ? [new Vent("Middle Vent", middle, x, y)] : []; // a drawn coast without flats: see Map.Vents.cs
        // Two vents need two names, so the second pair lies in another direction. On a narrow strait both may lie the same way.
        (int second, int last) = centre ? (-1, -1) : Find([.. seabed.Where(c => Wind(c) != Wind(first) && Wind(c) != Wind(turned))], seabed);
        if (second < 0) centre = middle >= 0; // no room for a second pair, as in the narrow mouth of the Nile
        var vents = new List<Vent> { At(first), At(turned) };
        if (second >= 0) vents.InsertRange(1, [At(second), At(last)]);
        else if (centre) vents.Insert(1, new Vent("Middle Vent", middle, x, y));
        return Named(vents);

        // As fair as the map allows: only where there is no such pair, one may lie further from dry ground than the other.
        (int, int) Find(params List<int>[] choices)
        {
            foreach (int off in (ReadOnlySpan<int>)[Off / 2, Off])
                foreach (List<int> cells in choices)
                    if (Pair(cells, gap, off, 2 * room + 4) is (>= 0, _) and var pair) return pair;
            return (-1, -1);
        }
    }

    /// <summary>The place nearest to the middle of natural land that both sides reach equally fast, or -1.</summary>
    private int Middle(List<int> seabed)
    {
        int centre = map.CellAt(map.Wide * Map.CellSize / 2, map.High * Map.CellSize / 2), best = -1;
        foreach (int cell in seabed)
            if (map.Between(cell, centre) < 40_000L * 40_000 && Difference(cell, cell) <= Unfair && (best < 0 || map.Between(cell, centre) < map.Between(best, centre))) best = cell;
        return best;
    }

    /// <summary>On natural land two vents can lie in the same direction. Then the nearer one to the middle is called so.</summary>
    private static Vent[] Named(List<Vent> vents)
    {
        for (int a = 0; a < vents.Count; a++)
            for (int b = 0; b < a; b++) if (vents[a].Name == vents[b].Name) vents[a] = vents[a] with { Name = "Outer " + vents[a].Name };
        return [.. vents];
    }

    private Vent At(int cell) => new($"{Winds[Wind(cell)]} Vent", cell, map.CentreX(cell), map.CentreY(cell));

    /// <summary>In which of eight directions a cell lies from the middle of the map.</summary>
    private int Wind(int cell)
    {
        int x = 2 * (cell % map.Width) + 1 - map.Wide, y = 2 * (cell / map.Width) + 1 - map.High, wide = Math.Abs(x), high = Math.Abs(y);
        if (wide * 5 > high * 12) return x > 0 ? 0 : 4;
        if (high * 5 > wide * 12) return y > 0 ? 2 : 6;
        return y > 0 ? x > 0 ? 1 : 3 : x > 0 ? 7 : 5;
    }
}
