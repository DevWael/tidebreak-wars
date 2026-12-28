namespace TidebreakWars.Rules;

// Working out the land is most of the work of a new match: where everybody can go, when the sea closes each cell, how far it
// is to safe ground. It depends on the map and on the speed of the sea alone. So it is done once and kept, and every match
// gets a copy of its own. The menu lets it be made while the player still chooses: see GetReady.
public sealed partial class Map
{
    private static readonly Lock _door = new();
    private static readonly Dictionary<(string Name, SeaSpeed Sea), WeakReference<Lazy<Map>>> _lands = [];
    private static readonly List<Lazy<Map>> _kept = []; // the last ones stay in memory for certain
    private static int _made;

    /// <summary>How often a land was worked out since the program began, for the watch over the time of loading.</summary>
    public static int LandsMade => _made;

    /// <summary>Works out the land of a map, if that is not done yet, so that a match on it starts sooner.</summary>
    public static void GetReady(string name, SeaSpeed sea) => Land(name, sea);

    /// <summary>How many lands stay. One is enough for a player, and one of a large map takes 90 MB. Tests play on many maps side by side and set it higher.</summary>
    internal static int Keep { private get; set; } = 1;

    /// <summary>For tests: the land, worked out anew and never copied.</summary>
    internal static Map WorkedOut(string name, SeaSpeed sea) => new(name, sea);

    private static Map Land(string name, SeaSpeed sea)
    {
        Lazy<Map>? land;
        lock (_door)
        {
            if (!_lands.TryGetValue((name, sea), out var known) || !known.TryGetTarget(out land))
                _lands[(name, sea)] = new(land = new Lazy<Map>(() => { Interlocked.Increment(ref _made); return new Map(name, sea); }));
            // The match for the first save plays on a practice map, and must not push out the land that is ready.
            if (_kept.Count < Keep || _kept.Contains(land) || !MapFile.Plan(name).Practice)
            {
                _kept.Remove(land);
                _kept.Add(land);
                if (_kept.Count > Keep) _kept.RemoveAt(0);
            }
        }
        return land.Value;
    }

    /// <summary>A copy with everything that a match can change.</summary>
    private Map(Map land)
    {
        Clock = new SeaClock(land.Clock.Speed); // of its own: somebody can hold the sea of one match
        (Plan, Wide, High, Width, Height, Cells) = (land.Plan, land.Wide, land.High, land.Width, land.Height, land.Cells);
        (Ground, Floor, Kind) = (Copy(land.Ground), Copy(land.Floor), Copy(land.Kind));
        (_closedFrom, _closedTo) = (CopyAll(land._closedFrom), CopyAll(land._closedTo));
        (_blocked, _tight, _reached, _road, _wall) = (new bool[Cells], new byte[Cells], new int[Cells], new int[Cells], new int[Cells]);
        (_ramp, _ice, _quick, _deck) = (Copy(land._ramp), Copy(land._ice), Copy(land._quick), Copy(land._deck));
        (HasIce, HasQuicksand) = (land.HasIce, land.HasQuicksand);
        Bridges = [.. land.Bridges.Select(b => new Bridge(b.Plan, [.. b.Cells]))];
        (_region, _steps, _retreat, _barred, _open, _speed) = (CopyAll(land._region), CopyAll(land._steps), CopyAll(land._retreat), CopyAll(land._barred), CopyAll(land._open), CopyAll(land._speed));
        (_home, _own, _sideAt) = ([.. land._home], [.. land._own], [.. land._sideAt]);
        // A house never changes. What happens to it stands in the world.
        (Houses, _houseAt) = ([.. land.Houses], Copy(land._houseAt));
        foreach (var time in land._knownTimes) _knownTimes.Add(time.Key, time.Value);
        if (land.Blocks != null) Blocks = new Blocks(this, land.Blocks);
        (Vents, Salvage) = ([], []); // the seed chooses them

        static T[] Copy<T>(T[] list) => list.AsSpan().ToArray();
        static T[][] CopyAll<T>(T[][] lists) => [.. lists.Select(l => l == null ? null! : Copy(l))];
    }
}
