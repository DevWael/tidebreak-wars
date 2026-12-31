namespace TidebreakWars.Rules;

/// <summary>The stage 1 speed test: a crowd of units and stand-in players that keep sending squads around the map.</summary>
public sealed class Crowd
{
    private Map Map => World.Map;
    private const int SquadSize = 10;
    public readonly World World;

    /// <summary>
    /// The speed test of the game plays this crowd for one tide cycle and must end with Expected on every computer. A rules test
    /// compares it, so whoever changes the rules on purpose sees it there first, with the new number.
    /// </summary>
    public const int ProofUnits = 300;
    public const ulong ProofSeed = 1961, Expected = 0xAF506D1B8DC01DD5;

    public int OrdersGiven { get; private set; }
    private readonly int[] _timer;

    /// <param name="buildings">Buildings of both sides that stand in the way, as in a long match.</param>
    public Crowd(int units, ulong seed, int buildings = 0, Map? map = null)
    {
        units = units / SquadSize * SquadSize;
        World = new World(seed, units + buildings, WorldSettings.Crowd, map: map ?? new Map(Map.WaddenSea));
        int tank = World.Types.Find("halberd"), skiff = World.Types.Find("skiff-lancer"), ship = World.Types.Find("lamplighter");
        for (int i = 0; i < units; i++)
        {
            int squad = i / SquadSize, type = (squad / 2 % 5) switch { 3 => skiff, 4 => ship, _ => tank };
            World.Add(type, (byte)(squad % 2), World.Map.Home(squad % 2, World.Types[type].Mover));
        }
        for (int n = 0; n < buildings; n++) Build(_base[n / 2 % _base.Length], (byte)(n % 2));
        _timer = new int[units / SquadSize];
        for (int s = 0; s < _timer.Length; s++) _timer[s] = 1 + World.Random(200);
    }

    // A whole base: some of it on high ground, some on the lowland and the flats, and yards and floating buildings in the harbour.
    private static readonly string[] _base = ["harbour-command", "fusion-plant", "brine-extractor", "war-hangar", "naval-yard", "fusion-plant", "sentinel-turret", "brine-extractor", "radar-uplink", "war-hangar",
        "sentinel-turret", "fusion-plant", "brine-extractor", "sentinel-turret", "naval-yard", "war-hangar", "fusion-plant", "sentinel-turret", "brine-extractor", "fusion-plant"];

    /// <summary>Puts a building at the nearest place to the base that the rules allow. Every third one goes out onto the flats.</summary>
    private void Build(string id, byte side)
    {
        int type = World.Types.Find(id), start = _built[side]++ % 3 == 2 ? World.Map.Vents[^1].Cell : World.Map.Home(0, Mover.Land);
        for (int ring = 0; ring < 110; ring++)
            for (int n = 0; n < Math.Max(1, 8 * ring); n++)
            {
                (int x, int y) = ring == 0 ? (0, 0) : (n / (2 * ring)) switch { 0 => (n - ring, -ring), 1 => (ring, n - 3 * ring), 2 => (5 * ring - n, ring), _ => (-ring, 7 * ring - n) };
                (x, y) = (x + start % Map.Width, y + start / Map.Width);
                if ((uint)x >= Map.Width || (uint)y >= Map.Height) continue;
                int cell = side == 0 ? y * Map.Width + x : World.Map.Mirror(y * Map.Width + x);
                bool legs = World.Map.FootingOf(World.Types[type], cell) is Footing.Floods or Footing.Deep;
                if (!World.CanPlace(type, cell, legs)) continue;
                World.Add(type, side, cell, legs);
                Buildings++;
                return;
            }
    }

    private readonly int[] _built = new int[2];
    public int Buildings { get; private set; }

    public void Step()
    {
        for (int squad = 0; squad < _timer.Length; squad++)
        {
            if (--_timer[squad] > 0) continue;
            _timer[squad] = 800 + World.Random(1000);
            int first = squad * SquadSize, target = -1;
            Mover kind = World.Kind[first];
            byte team = World.Team[first];
            int type = World.Type[first], speed = World.TypeOf(first).Speed;
            int region = World.Map.Region(kind, World.CellOf(first));
            for (int tries = 0; tries < 50 && target < 0; tries++)
            {
                int cell = World.Random(World.Map.High) * Map.Width + World.Random(World.Map.Wide);
                if (World.Map.Region(kind, cell) != region || !World.Map.CanPark(kind, cell) || World.Map.IsClosed(kind, cell, World.Tick)) continue;
                long dx = Map.CentreX(cell) - World.X[first], dy = Map.CentreY(cell) - World.Y[first];
                int trip = Numbers.Sqrt(dx * dx + dy * dy) * 3 / 2 / speed;
                // A sensible player does not send units to ground that floods before they can use it and leave.
                if (!World.IsTrap(team, type, cell, World.Tick) && (World.Map.NeverCloses(kind, cell) ||
                    World.Map.UntilClosed(kind, cell, World.Tick) > trip + World.Map.RetreatTime(team, kind, speed, cell) * 2 + 800)) target = cell;
            }
            if (target < 0) continue;
            int[] units = [.. Enumerable.Range(first, SquadSize)];
            OrdersGiven += SquadSize;
            World.Give(new Command(team, OrderKind.Move, target, -1, units, Cautious: true));
        }
        World.Step();
    }
}
