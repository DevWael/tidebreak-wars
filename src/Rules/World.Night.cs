namespace TidebreakWars.Rules;

// What the dark does to units, and where there is light. What time it is stands in DayClock. By day nothing here does anything.
public sealed partial class World
{
    /// <summary>The time of day of the match. Set it before the first tick.</summary>
    public DayClock Day { get; internal set; } = new(DayChoice.Day);
    /// <summary>What the dark leaves now.</summary>
    public Gloom Gloom { get; private set; } = Gloom.None;

    /// <summary>mm: how far the lamps of a building light the ground, those of a lighthouse, those of Egypt's Pharos, and a flare.</summary>
    public const int LampReach = 45_000, BeaconReach = 150_000, TowerReach = 80_000, FlareReach = 45_000;
    /// <summary>Whoever has fired can be seen by his fire for so long.</summary>
    private const int FlashShows = 3 * Tide.TicksPerSecond;
    private const int LeastSight = 45;              // percent: fog at night leaves so much
    private const int LitCell = 16_000;             // mm
    private readonly bool[] _dark;                  // players without enough power: their lamps are out
    private readonly int[] _flashAt;                // the tick after the last shot of a unit, in a match with a night
    private bool[] _lit = [];                       // the ground with light on it, on a grid of 16 m
    private readonly List<(int X, int Y, int Until)> _flares = [];

    private readonly List<(int X, int Y)> _beacons = []; // lighthouses to capture. Their lamp turns for everybody, whoever holds them
    internal void AddBeacon(int x, int y) => _beacons.Add((x, y));

    private int LitWide => (Map.Width * Map.CellSize + LitCell - 1) / LitCell;

    /// <summary>The lamps of a player go out when he has too little power.</summary>
    internal void SetPower(int player, bool enough) => _dark[player] = !enough;

    /// <summary>Whether a building has light in its windows and lamps. The sea, a hacker or too little power put them out.</summary>
    public bool HasLamps(int i) => Kind[i] == Mover.Fixed && !IsStopped(i) && !_dark[Player[i]];

    /// <summary>Works out how dark it is, and once a second where the light falls.</summary>
    private void FeelNight()
    {
        if (Day.Choice == DayChoice.Day) return;
        Gloom = Gloom.Of(Day.At(Tick));
        if (_lit.Length != 0 && Tick % Tide.TicksPerSecond != 0) return;
        if (_lit.Length == 0) _lit = new bool[LitWide * ((Map.Height * Map.CellSize + LitCell - 1) / LitCell)];
        Array.Clear(_lit);
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            if (HasLamps(i)) Shine(X[i], Y[i], TypeOf(i).Id == "pharos" ? TowerReach : LampReach);
            else if (IsSweeping(i) && Kind[i] == Mover.Air) Shine(X[i], Y[i], TypeOf(i).Ability.Radius);
        }
        foreach ((int x, int y) in _beacons) Shine(x, y, BeaconReach);
        _flares.RemoveAll(f => f.Until <= Tick);
        foreach ((int x, int y, _) in _flares) Shine(x, y, FlareReach);
    }

    private void Shine(int x, int y, int reach)
    {
        int wide = LitWide, high = _lit.Length / wide;
        for (int cy = Math.Max(0, (y - reach) / LitCell); cy <= Math.Min(high - 1, (y + reach) / LitCell); cy++)
            for (int cx = Math.Max(0, (x - reach) / LitCell); cx <= Math.Min(wide - 1, (x + reach) / LitCell); cx++)
            {
                long dx = cx * LitCell + LitCell / 2 - x, dy = cy * LitCell + LitCell / 2 - y;
                if (dx * dx + dy * dy < (long)reach * reach) _lit[cy * wide + cx] = true;
            }
    }

    /// <summary>A flare burns over a place.</summary>
    private void Burn(int x, int y, int until) { if (Day.Choice != DayChoice.Day) _flares.Add((x, y, until)); }

    /// <summary>Whether light falls on a place: lamps, a lighthouse, a flare, or a scout drone that searches.</summary>
    public bool IsLit(int x, int y) => _lit.Length > 0 && x >= 0 && y >= 0 && y / LitCell * LitWide + x / LitCell is var at && at < _lit.Length && _lit[at];

    /// <summary>Whether a pilot sees a unit as well as by day: light falls on it, or it has just fired.</summary>
    public bool IsLit(int i) => _flashAt[i] != 0 && Tick - _flashAt[i] < FlashShows || HasLamps(i) || IsLit(X[i], Y[i]);

    /// <summary>From how near somebody who hides is seen now, for the screen.</summary>
    /// <param name="near">By day.</param>
    public int FoundNow(int near) => near * Gloom.Finds / 100;

    /// <summary>What the dark leaves of the fire of an aircraft at a unit, in percent. Those in the air see each other.</summary>
    private int AimInDark(int i, int enemy) => Gloom.Aircraft == 100 || Kind[i] != Mover.Air || Kind[enemy] == Mover.Air || IsLit(enemy) ? 100 : Gloom.Aircraft;

    /// <summary>The same for a place.</summary>
    private int AimInDark(int i, int x, int y) => Gloom.Aircraft == 100 || Kind[i] != Mover.Air || IsLit(x, y) ? 100 : Gloom.Aircraft;

    /// <summary>How far one sees in the dark and in the weather. One after the other notices that night comes: all in one tick would make that tick slow.</summary>
    /// <param name="sight">In this weather.</param>
    /// <param name="clear">Without weather.</param>
    private int InDark(int i, int sight, int clear)
    {
        if (Day.Choice == DayChoice.Day || HasLamps(i)) return sight;
        int left = Gloom.Of(Day.At(Math.Max(0, Tick - i * 7 % EyesTake))).Sight;
        return left == 100 ? sight : Math.Min(sight, Math.Max(sight * left / 100, clear * LeastSight / 100));
    }
}
