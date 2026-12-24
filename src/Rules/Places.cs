namespace TidebreakWars.Rules;

/// <summary>
/// Chooses where things lie on a map, by the seed of the match, so that nobody knows it before somebody has looked.
/// Everything comes in pairs that are each other's mirror image: both sides have the same way, the same ground and the
/// same tide to it. Use it for vents, salvage fields and whatever else a match wants to hide.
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
    public static int Mirror(int cell) => Map.Cells - 1 - cell;

    /// <summary>Keeps other places away from here. Mirror pairs only: call it for both.</summary>
    public void Take(int cell) => _taken.Add(cell);

    /// <summary>A cell and its mirror image, or -1 when the map has no room left. The first is the one nearer to side 0.</summary>
    /// <param name="from">Cells that will do. All that are asked about lie on level seabed with room around them, see Seabed.</param>
    /// <param name="gap">Metres to everything that was placed before, and between the two.</param>
    public int Pair(IReadOnlyList<int> from, int gap)
    {
        for (long apart = gap * 1000L; apart > 10_000 && from.Count > 0; apart = apart * 9 / 10)
            for (int tries = 0; tries < 200; tries++)
            {
                int cell = from[_dice.Next(from.Count)], other = Mirror(cell);
                if (World.DistanceTo(cell, other) < apart * apart || _taken.Exists(t => World.DistanceTo(cell, t) < apart * apart)) continue;
                _taken.Add(cell);
                _taken.Add(other);
                int home = Map.Home(0, Mover.Land);
                return World.DistanceTo(cell, home) <= World.DistanceTo(other, home) ? cell : other;
            }
        return -1;
    }

    /// <summary>
    /// Level seabed that tanks can reach at Ebb and ships at Flood, with as much room around it, and that nobody sees from
    /// where the armies start.
    /// </summary>
    /// <param name="room">Metres around the middle.</param>
    public List<int> Seabed(int room)
    {
        const int tankSight = 118_000, shipSight = 131_000; // from the middle of the base and of the fleet: what hovercraft and ships see from the edge
        int cells = room * 1000 / Map.CellSize, dry = map.Region(Mover.Land, Map.Home(0, Mover.Land)), wet = map.Region(Mover.Ship, Map.Home(0, Mover.Ship));
        var found = new List<int>();
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            if (map.Region(Mover.Land, cell) != dry || map.Region(Mover.Ship, cell) != wet || !IsFlats(cell)) continue;
            bool seen = false;
            for (int side = 0; side < 2; side++)
                seen |= World.DistanceTo(cell, Map.Home(side, Mover.Land)) < (long)tankSight * tankSight || World.DistanceTo(cell, Map.Home(side, Mover.Ship)) < (long)shipSight * shipSight;
            if (!seen && HasRoom(cell, cells)) found.Add(cell);
        }
        return found;
    }

    /// <summary>Dry for tanks all through the Ebb, and deep enough for ships all through the Flood.</summary>
    private bool IsFlats(int cell) => map.Ground[cell] is > 0 and < Tide.FloodLevel - Map.ShipDraft - 300 && map.CanPark(Mover.Land, cell);

    private bool HasRoom(int cell, int reach)
    {
        int cx = cell % Map.Width, cy = cell / Map.Width;
        for (int y = cy - reach; y <= cy + reach; y++)
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > reach * reach) continue;
                if (x < 2 || y < 2 || x >= Map.Width - 2 || y >= Map.Height - 2 || !IsFlats(y * Map.Width + x)) return false;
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
        const int middle = 99 * Map.Width + 111, room = Match.VentRadius / 1000, gap = 74;
        List<int> seabed = Seabed(room);
        bool centre = Next(2) == 0;
        if (centre) { Take(middle); Take(Mirror(middle)); }
        int first = Pair(seabed, gap);
        // Two vents need two names, so the second pair lies in another direction.
        int second = centre ? -1 : Pair([.. seabed.Where(c => Wind(c) != Wind(first) && Wind(c) != Wind(Mirror(first)))], gap);
        var vents = new List<Vent> { At(first), At(Mirror(first)) };
        if (second >= 0) vents.InsertRange(1, [At(second), At(Mirror(second))]);
        else vents.Insert(1, new Vent("Middle Vent", middle, Map.Width * Map.CellSize / 2, Map.Height * Map.CellSize / 2));
        return [.. vents];
    }

    private static Vent At(int cell) => new($"{Winds[Wind(cell)]} Vent", cell, Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>In which of eight directions a cell lies from the middle of the map.</summary>
    private static int Wind(int cell)
    {
        int x = 2 * (cell % Map.Width) + 1 - Map.Width, y = 2 * (cell / Map.Width) + 1 - Map.Height, wide = Math.Abs(x), high = Math.Abs(y);
        if (wide * 5 > high * 12) return x > 0 ? 0 : 4;
        if (high * 5 > wide * 12) return y > 0 ? 2 : 6;
        return y > 0 ? x > 0 ? 1 : 3 : x > 0 ? 7 : 5;
    }
}
