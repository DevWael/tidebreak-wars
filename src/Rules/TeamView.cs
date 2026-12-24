namespace TidebreakWars.Rules;

/// <summary>How much of the battlefield the players know.</summary>
/// <remarks>Hidden: nothing but what their units have seen. MapKnown: the ground from the start, the enemy only in sight.</remarks>
public enum MapRule : byte { Hidden, MapKnown }

/// <summary>
/// What one side knows of a match: the ground it has seen, the enemies it sees now and where it last saw the others.
/// Everything that decides or shows something for a side asks this, never the world itself.
/// </summary>
public sealed class TeamView
{
    // First numbers, from the roadmap; bots and playtests decide.
    public static readonly int[] Sight = [85_000, 100_000, 105_000]; // mm: tank, hovercraft, ship
    /// <summary>150 m on the large maps to come. On this small one that would show half of it at the start.</summary>
    public const int BaseSight = 95_000;
    /// <summary>How high above the ground, or above the water it floats on, a unit has its eyes.</summary>
    public const int EyeHeight = 2000;
    /// <summary>A height that sees over everything, for aircraft, sweeps and flares.</summary>
    public const int FromAbove = int.MaxValue;
    /// <summary>An enemy at the edge of sight stays visible for half a second, so that it does not flicker.</summary>
    public const int Linger = Tide.TicksPerSecond / 2;
    /// <summary>Who shoots at a side shows himself to it for this long.</summary>
    public const int ShotShows = 3 * Tide.TicksPerSecond;
    private const int ShotReach = 8000;

    public readonly byte Team;
    public readonly Vision Vision;
    public readonly Sightlines Land;
    private readonly World _world;
    private readonly int[] _seenAt, _lastX, _lastY, _lastHealth;
    private readonly bool[] _met, _gone;
    private readonly List<(int Source, int Until)> _lights = [];

    /// <param name="land">Shared by both sides, so that smoke blocks everybody.</param>
    public TeamView(World world, byte team, Sightlines land, MapRule rule = MapRule.Hidden)
    {
        (_world, Team, Land, Vision) = (world, team, land, new Vision(land));
        int capacity = world.X.Length;
        (_seenAt, _lastX, _lastY, _lastHealth, _met, _gone) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new bool[capacity], new bool[capacity]);
        Array.Fill(_seenAt, int.MinValue / 2);
        if (rule == MapRule.MapKnown) Vision.KnowAll();
        int home = Map.Home(team, Mover.Tank);
        Light(-1, Map.CentreX(home), Map.CentreY(home), FromAbove, BaseSight, int.MaxValue);
        Look();
    }

    /// <summary>Own units, and enemies in sight.</summary>
    public bool CanSee(int unit) => _world.Alive[unit] && (_world.Team[unit] == Team || Witnessed(unit));

    /// <summary>Like CanSee, but also true for a unit that was in sight when it was lost.</summary>
    public bool Witnessed(int unit) => _world.Team[unit] == Team || _seenAt[unit] >= _world.Tick - Linger;

    /// <summary>An enemy this side has seen, does not see now, and has not found missing from that place.</summary>
    public bool Remembers(int unit) => _met[unit] && !_gone[unit] && !CanSee(unit);

    /// <summary>Whether this side has ever seen the unit, so that it knows what it is.</summary>
    public bool HasMet(int unit) => _world.Team[unit] == Team || _met[unit];

    /// <summary>Where and how an enemy was when it was last in sight.</summary>
    public (int X, int Y, int Health, int Tick) LastSeen(int unit) => (_lastX[unit], _lastY[unit], _lastHealth[unit], _seenAt[unit]);

    /// <summary>Whether this side has ever seen a place. Takes a cell of the Map.</summary>
    public bool Knows(int cell) => Vision.Knows(Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>Whether this side sees a place now. Takes a cell of the Map.</summary>
    public bool Sees(int cell) => Vision.Sees(Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>
    /// Shows a piece of the map for some time: a base, a sweep, a flare. Lights with the same source replace each other;
    /// a source below 0 is never replaced.
    /// </summary>
    public void Light(int source, int x, int y, int height, int reach, int until)
    {
        int free = source < 0 ? -1 : _lights.FindIndex(l => l.Source == source && l.Until > _world.Tick);
        if (free < 0) free = _lights.FindIndex(l => l.Until <= _world.Tick);
        if (free < 0) { free = _lights.Count; _lights.Add(default); }
        _lights[free] = (source, until);
        Vision.Look(_world.X.Length + free, x, y, height, reach);
    }

    /// <summary>An enemy fired at this side: the place he fired from shows for three seconds, even up on a cliff.</summary>
    public void ShotBy(int enemy)
    {
        if (!CanSee(enemy)) Light(enemy, _world.X[enemy], _world.Y[enemy], FromAbove, ShotReach, _world.Tick + ShotShows);
    }

    /// <summary>Height of a unit's eyes in mm. Ships and hovercraft rise with the sea; a tank stands on the ground.</summary>
    public static int EyeOf(World world, int unit)
    {
        int ground = world.Map.Ground[world.CellOf(unit)];
        return (world.Kind[unit] == Mover.Tank ? ground : Math.Max(ground, Tide.Level(world.Tick))) + EyeHeight;
    }

    /// <summary>Looks through all eyes of this side. Call it once a tick.</summary>
    public void Look()
    {
        World world = _world;
        int tick = world.Tick;
        for (int i = 0; i < world.Count; i++)
        {
            if (world.Team[i] != Team) continue;
            if (world.Alive[i]) Vision.Look(i, world.X[i], world.Y[i], EyeOf(world, i), Sight[(int)world.Kind[i]]);
            else Vision.Close(i);
        }
        for (int n = 0; n < _lights.Count; n++) if (_lights[n].Until <= tick) Vision.Close(world.X.Length + n);
        Vision.Combine(tick);
        for (int i = 0; i < world.Count; i++)
        {
            if (world.Team[i] == Team) continue;
            if (world.Alive[i] && Vision.Sees(world.X[i], world.Y[i])) _seenAt[i] = tick;
            if (CanSee(i))
            {
                (_met[i], _gone[i]) = (true, false);
                (_lastX[i], _lastY[i], _lastHealth[i]) = (world.X[i], world.Y[i], world.Health[i]);
            }
            // It was seen to fall, or somebody looked at the place where it was and it is not there any more.
            else if (_met[i] && !_gone[i]) _gone[i] = Witnessed(i) || Vision.Sees(_lastX[i], _lastY[i]);
        }
    }
}
