namespace TidebreakWars.Rules;

/// <summary>
/// The stage 2 match. Three vents lie on the flats: dry land at Ebb, sea at Flood. A held vent earns a point a
/// second, and the first side to reach the limit wins. Fresh units arrive every half minute for both sides.
/// </summary>
public sealed class Match
{
    public const int VentRadius = 16_000;           // mm
    public const int CaptureTime = 6 * Tide.TicksPerSecond;
    public const int ReinforceEvery = 30 * Tide.TicksPerSecond;
    public const int ArmyLimit = 36;
    public const int LimitStep = 6;                 // the army limit moves with the size of the waves
    public static readonly string[] VentName = ["West Vent", "Middle Vent", "East Vent"];
    public static readonly int[] VentCell = [96 * Map.Width + 42, 99 * Map.Width + 111, Map.Cells - 1 - (96 * Map.Width + 42)];

    /// <summary>The middle of a vent in mm. The middle vent lies exactly between the bases, on the corner of four cells.</summary>
    public static int VentX(int vent) => vent == 1 ? Map.Width * Map.CellSize / 2 : Map.CentreX(VentCell[vent]);
    public static int VentY(int vent) => vent == 1 ? Map.Height * Map.CellSize / 2 : Map.CentreY(VentCell[vent]);

    // Every reinforcement wave has the same units for both sides.
    private static readonly string[] Units = ["halberd", "skiff-lancer", "lamplighter"];
    private static readonly int[] Wave = [0, 0, 1, 2], Start = [10, 6, 5]; // Units in each wave, and how many of each at the start

    public readonly World World;
    public readonly int PointsToWin;
    public readonly int[] Owner = [-1, -1, -1];
    /// <summary>How far each vent is captured: below 0 towards team 0, above 0 towards team 1.</summary>
    public readonly int[] Capture = new int[3];
    public readonly bool[] Contested = new bool[3];
    public readonly int[] Points = new int[2];      // in ticks: 20 are one point
    public readonly int[] VentsTaken = new int[2];
    public readonly List<(int Tick, Command Command)> Log = [];
    public int Winner { get; private set; } = -1;
    public int LeadChanges { get; private set; }
    public IReadOnlyList<Bot> Bots => _bots;
    internal Roads Roads { get; private set; } = null!;
    private readonly List<Bot> _bots = [];
    private int _leader = -1;
    private readonly int[] _extra = new int[2];     // units more or fewer in each wave
    private readonly ulong _seed;
    private readonly int[] _types;                 // Units, as numbers in the catalogue

    public Match(ulong seed, int pointsToWin = 1000, MapRule rule = MapRule.Hidden)
    {
        PointsToWin = pointsToWin;
        _seed = seed;
        World = new World(seed, 500, WorldSettings.Match);
        _types = [.. Units.Select(World.Types.Find)];
        for (int kind = 0; kind < Start.Length; kind++)
            for (int n = 0; n < Start[kind]; n++)
                for (byte team = 0; team < 2; team++) Add(kind, team);
        World.OpenEyes(rule);
    }

    public void AddBot(byte team, BotLevel level)
    {
        Roads ??= new Roads(World.Map);
        _bots.Add(new Bot(this, team, level, _seed));
        SetSupply(team, level);
    }

    /// <summary>Easy gets a tank less in each wave and may have 30 units, Admiral a unit more and 42. A replay needs this too, as it has no bots.</summary>
    public void SetSupply(int team, BotLevel level) => _extra[team] = Skill.Of(level).Extra;

    public void Give(Command command)
    {
        Log.Add((World.Tick, command));
        World.Give(command);
    }

    public void Step()
    {
        if (Winner >= 0) return;
        // They look at the same moment and take turns in giving orders first, so no side has the edge.
        for (int n = 0; n < _bots.Count; n++) _bots[(n + World.Tick / Tide.TicksPerSecond / 6) % _bots.Count].Think();
        World.Step();
        HoldVents();
        if (World.Tick % ReinforceEvery == 0) Reinforce();
    }

    /// <summary>How many units of a type each side has received by now by the rules of the match. Everybody may know this.</summary>
    public int Supplied(int type)
    {
        int kind = Array.IndexOf(_types, type);
        return kind < 0 ? 0 : Start[kind] + World.Tick / ReinforceEvery * Wave.Count(w => w == kind);
    }

    public int Score(int team) => Points[team] / Tide.TicksPerSecond;

    public int ArmySize(int team)
    {
        int size = 0;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Team[i] == team) size++;
        return size;
    }

    private void Add(int kind, byte team) => World.Add(_types[kind], team, Map.Home(team, World.Types[_types[kind]].Mover));

    private void HoldVents()
    {
        for (int v = 0; v < 3; v++)
        {
            int blue = 0, red = 0;
            for (int i = 0; i < World.Count; i++)
            {
                if (!World.Alive[i]) continue;
                long dx = VentX(v) - World.X[i], dy = VentY(v) - World.Y[i];
                if (dx * dx + dy * dy > (long)VentRadius * VentRadius) continue;
                if (World.Team[i] == 0) blue++; else red++;
            }
            Contested[v] = blue > 0 && red > 0;
            if (!Contested[v] && blue + red > 0)
            {
                Capture[v] = Math.Clamp(Capture[v] + (blue > 0 ? -1 : 1), -CaptureTime, CaptureTime);
                int owner = Capture[v] == -CaptureTime ? 0 : Capture[v] == CaptureTime ? 1 : -1;
                if (owner >= 0 && owner != Owner[v])
                {
                    Owner[v] = owner;
                    VentsTaken[owner]++;
                    if (World.KeepEvents) World.Events.Add(new Event(EventKind.VentTaken, v, owner, VentX(v), VentY(v)));
                }
            }
            if (Owner[v] >= 0) Points[Owner[v]]++;
        }
        int leader = Points[0] == Points[1] ? _leader : Points[0] > Points[1] ? 0 : 1;
        if (leader != _leader) { if (_leader >= 0) LeadChanges++; _leader = leader; }
        int goal = PointsToWin * Tide.TicksPerSecond;
        if (Points[0] < goal && Points[1] < goal) return;
        Winner = Points[0] == Points[1] ? World.Random(2) : Points[0] > Points[1] ? 0 : 1;
    }

    private void Reinforce()
    {
        for (byte team = 0; team < 2; team++)
        {
            int room = ArmyLimit + _extra[team] * LimitStep - ArmySize(team);
            for (int n = Math.Max(0, -_extra[team]); n < Wave.Length + Math.Max(0, _extra[team]); n++)
            {
                // The extra unit is a different one each time.
                int kind = n < Wave.Length ? Wave[n] : World.Tick / ReinforceEvery % Units.Length;
                if (room-- > 0) Add(kind, team);
            }
        }
    }
}
