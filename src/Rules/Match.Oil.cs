namespace TidebreakWars.Rules;

/// <summary>Something that burns on the ground and hurts whoever is near it.</summary>
public readonly record struct Blaze(int X, int Y, int Reach, int Until, int By);

// Oil refineries: steady money out of the base. Each further one in the same base earns less, so a second base is worth
// more than a fifth refinery. When one falls it burns, and hurts what stands beside it.
public sealed partial class Match
{
    public const int BlazeTicks = 9 * Tide.TicksPerSecond;
    private const int BlazeEvery = 10;
    private const int BlazeReach = 13_000;          // mm from its walls
    private const int BlastBuildings = 350, BlastUnits = 180, BurnsBuildings = 60, BurnsUnits = 45; // hit points: at once, and in a second
    private static readonly int[] _oilShares = [100, 75, 55, 40, 30]; // percent, for the first one of a base, the second and so on; the last for all others

    /// <summary>The fires of this moment.</summary>
    public readonly List<Blaze> Blazes = [];
    private readonly int[] _oilShare;               // of a building: what percent of its income it earns

    /// <summary>What an oil refinery earns now, in percent of the first one in a base.</summary>
    public int OilShareOf(int slot) => World.TypeOf(slot).Role == Role.OilRefinery ? _oilShare[slot] == 0 ? _oilShares[0] : _oilShare[slot] : 100;

    /// <summary>What the next oil refinery with its middle at a cell would earn a player, in percent.</summary>
    public int NextOilShare(int player, int cell)
    {
        int home = OilBase(player, Map.CentreX(cell), Map.CentreY(cell)), before = 0;
        for (int i = 0; i < World.Count; i++) if (Owns(player, i) && World.TypeOf(i).Role == Role.OilRefinery && OilBase(player, World.X[i], World.Y[i]) == home) before++;
        return _oilShares[Math.Min(before, _oilShares.Length - 1)];
    }

    /// <summary>The base building to which a place belongs: the nearest one of the player, or -1.</summary>
    private int OilBase(int player, int x, int y)
    {
        int best = -1;
        long nearest = long.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || World.TypeOf(i).Role != Role.Command) continue;
            long dx = World.X[i] - x, dy = World.Y[i] - y, far = dx * dx + dy * dy;
            if (far < nearest) (nearest, best) = (far, i);
        }
        return best;
    }

    /// <summary>Counts the refineries of each base, the oldest first.</summary>
    private void ShareOil()
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.TypeOf(i).Role != Role.OilRefinery) continue;
            int player = World.Player[i], home = OilBase(player, World.X[i], World.Y[i]), before = 0;
            for (int o = 0; o < World.Count; o++)
                if (o != i && Owns(player, o) && World.TypeOf(o).Role == Role.OilRefinery && (World.Born[o] < World.Born[i] || World.Born[o] == World.Born[i] && o < i) && OilBase(player, World.X[o], World.Y[o]) == home) before++;
            _oilShare[i] = _oilShares[Math.Min(before, _oilShares.Length - 1)];
        }
    }

    /// <summary>How far from its middle the fire of a fallen refinery reaches, in mm.</summary>
    public static int BlazeReachOf(UnitType type) => BlazeReach + type.Wide * Map.CellSize / 2;

    private void RunOil()
    {
        if (!HasGold) return;
        // One that burns can light the next: that one bursts in the next tick.
        (int, int, int, int)[] fell = [.. World.Burst];
        World.Burst.Clear();
        foreach ((int type, int x, int y, int by) in fell)
        {
            int reach = BlazeReachOf(World.Types[type]);
            Blazes.Add(new Blaze(x, y, reach, World.Tick + BlazeTicks, by));
            Scorch(x, y, reach, BlastBuildings * 100, BlastUnits * 100, by);
            if (World.KeepEvents) World.Events.Add(new Event(EventKind.OilBurst, type, by, x, y));
        }
        if (Blazes.Count > 0 && World.Tick % BlazeEvery == 0)
        {
            foreach (Blaze fire in Blazes) Scorch(fire.X, fire.Y, fire.Reach, BurnsBuildings * 100 * BlazeEvery / Tide.TicksPerSecond, BurnsUnits * 100 * BlazeEvery / Tide.TicksPerSecond, fire.By);
            Blazes.RemoveAll(f => World.Tick >= f.Until);
        }
        if (World.Tick % Tide.TicksPerSecond == 0) ShareOil();
    }

    /// <summary>Hurts everything on the ground around a place. One that falls by it can burst in turn, in the next tick.</summary>
    private void Scorch(int x, int y, long reach, int buildings, int units, int by)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Air || World.TypeOf(i).IsOfPlace) continue;
            bool building = World.Kind[i] == Mover.Fixed;
            int halfX = building ? World.TypeOf(i).Wide * Map.CellSize / 2 : 0, halfY = building ? World.TypeOf(i).Deep * Map.CellSize / 2 : 0;
            long dx = Math.Max(0, Math.Abs(World.X[i] - x) - halfX), dy = Math.Max(0, Math.Abs(World.Y[i] - y) - halfY);
            if (dx * dx + dy * dy < reach * reach) World.Harm(i, building ? buildings : units, by);
        }
    }

    private void AddOil(ref Hash hash)
    {
        foreach (Blaze fire in Blazes) { hash.Add((long)fire.X << 32 | (uint)fire.Y); hash.Add((long)fire.Until << 32 | (uint)fire.Reach); }
    }
}
