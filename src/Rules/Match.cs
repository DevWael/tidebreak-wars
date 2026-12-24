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
    public static readonly string[] VentName = ["West Vent", "Middle Vent", "East Vent"];
    public static readonly int[] VentCell = [96 * Map.Width + 42, 100 * Map.Width + 112, Map.Cells - 1 - (96 * Map.Width + 42)];

    // Every reinforcement wave has the same units for both sides.
    private static readonly Mover[] Wave = [Mover.Tank, Mover.Tank, Mover.Hover, Mover.Ship];
    private static readonly int[] Start = [10, 6, 5]; // tanks, hovercraft, ships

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
    private readonly List<Bot> _bots = [];
    private int _leader = -1;
    private readonly bool[] _shortWaves = new bool[2]; // an Easy computer gets one tank less in each wave

    public Match(ulong seed, int pointsToWin = 1000)
    {
        PointsToWin = pointsToWin;
        World = new World(seed, 500, WorldSettings.Match);
        for (int kind = 0; kind < 3; kind++)
            for (int n = 0; n < Start[kind]; n++)
                for (byte team = 0; team < 2; team++) World.Add((Mover)kind, team, Map.Home(team, (Mover)kind));
    }

    public void AddBot(byte team, BotLevel level)
    {
        _bots.Add(new Bot(this, team, level));
        _shortWaves[team] = level == BotLevel.Easy;
    }

    public void Give(Command command)
    {
        Log.Add((World.Tick, command));
        World.Give(command);
    }

    public void Step()
    {
        if (Winner >= 0) return;
        foreach (Bot bot in _bots) bot.Think();
        World.Step();
        HoldVents();
        if (World.Tick % ReinforceEvery == 0) Reinforce();
    }

    public int Score(int team) => Points[team] / Tide.TicksPerSecond;

    public int ArmySize(int team)
    {
        int size = 0;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Team[i] == team) size++;
        return size;
    }

    private void HoldVents()
    {
        for (int v = 0; v < 3; v++)
        {
            int blue = 0, red = 0;
            for (int i = 0; i < World.Count; i++)
            {
                if (!World.Alive[i]) continue;
                long dx = Map.CentreX(VentCell[v]) - World.X[i], dy = Map.CentreY(VentCell[v]) - World.Y[i];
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
                    if (World.KeepEvents) World.Events.Add(new Event(EventKind.VentTaken, v, owner, Map.CentreX(VentCell[v]), Map.CentreY(VentCell[v])));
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
            int room = ArmyLimit - ArmySize(team);
            foreach (Mover kind in _shortWaves[team] ? Wave.Skip(1) : Wave)
                if (room-- > 0) World.Add(kind, team, Map.Home(team, kind));
        }
    }
}
