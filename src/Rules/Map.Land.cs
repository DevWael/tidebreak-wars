namespace TidebreakWars.Rules;

// Working out the land is most of the work of a new match: where everybody can go, when the sea closes each cell, how far it
// is to safe ground. It depends on the map and on the speed of the sea alone. So it is done once and kept, and every match
// gets a copy of its own. The menu lets it be made while the player still chooses: see GetReady.
public sealed partial class Map
{
    /// <summary>
    /// What was worked out on a land before anybody built there: how far it is from a start place to every cell, and the like. All matches on the
    /// land use the same lists, so nobody may write into one. It goes when no match needs it any more.
    /// </summary>
    private sealed class Known
    {
        private sealed class Entry { public readonly WeakReference<object> Value = new(null!); }
        private readonly System.Collections.Concurrent.ConcurrentDictionary<object, Entry> _all = [];
        private static readonly Queue<object> _last = [];

        public T Of<T>(object what, Func<T> work) where T : class
        {
            Entry entry = _all.GetOrAdd(what, _ => new Entry());
            lock (entry)
            {
                if (entry.Value.TryGetTarget(out object? known)) return (T)known;
                T made = work();
                entry.Value.SetTarget(made);
                if (Keep > 1) lock (_last) { _last.Enqueue(made); while (_last.Count > 16 * Keep) _last.Dequeue(); }
                return made;
            }
        }
    }

    private readonly Known _known;
    private bool _changed; // something was built, or a bridge fell

    /// <summary>Something that follows from the untouched land alone: from the last match that asked for it, or worked out now.</summary>
    /// <param name="what">What it is, with all that it depends on besides the land and the speed of its sea. A sea that is not at its beginning in the first tick is another one.</param>
    internal T Once<T>(object what, Func<T> work) where T : class => _changed || Clock.From > 0 ? work() : _known.Of(what, work);

    private static readonly Lock _door = new();
    private static readonly Dictionary<(string Name, SeaSpeed Sea), WeakReference<Lazy<Map>>> _lands = [];
    private static readonly List<(string Name, List<Lazy<Map>> Lands)> _kept = []; // the last maps stay in memory for certain
    private static int _made;

    /// <summary>How often a land was worked out since the program began, for the watch over the time of loading.</summary>
    public static int LandsMade => _made;

    /// <summary>Works out the land of a map, if that is not done yet, so that a match on it starts sooner.</summary>
    public static void GetReady(string name, SeaSpeed sea) => Land(name, sea);

    /// <summary>How many maps stay. One is enough for a player, and one of a large map takes 90 MB. Tests play on many maps side by side and set it higher.</summary>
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
            // The match for the first save plays on the smallest map, and must not push out the land that is ready.
            int at = _kept.FindIndex(k => k.Name == name);
            if (_kept.Count < Keep || at >= 0 || name != PracticeBases)
            {
                // A race at another speed of the sea needs the land of the normal one too, for its vents. So the last two of a map stay.
                List<Lazy<Map>> own = at >= 0 ? _kept[at].Lands : [];
                if (at >= 0) _kept.RemoveAt(at);
                own.Remove(land);
                own.Add(land);
                if (own.Count > 2) own.RemoveAt(0);
                _kept.Add((name, own));
                if (_kept.Count > Keep) _kept.RemoveAt(0);
            }
        }
        return land.Value;
    }

    /// <summary>A copy with everything that a match can change.</summary>
    private Map(Map land)
    {
        Clock = new SeaClock(land.Clock.Speed); // of its own: somebody can hold the sea of one match
        _known = land._known;
        (Plan, Wide, High, Width, Height, Cells) = (land.Plan, land.Wide, land.High, land.Width, land.Height, land.Cells);
        (Ground, Floor, Kind) = (Copy(land.Ground), Copy(land.Floor), Copy(land.Kind));
        (_closedFrom, _closedTo) = (CopyAll(land._closedFrom), CopyAll(land._closedTo));
        (_blocked, _tight, _reached, _road, _wall) = (new bool[Cells], new byte[Cells], new int[Cells], new int[Cells], new int[Cells]);
        (_ramp, _ice, _quick, _deck) = (Copy(land._ramp), Copy(land._ice), Copy(land._quick), Copy(land._deck));
        (HasIce, HasQuicksand) = (land.HasIce, land.HasQuicksand);
        Bridges = [.. land.Bridges.Select(b => new Bridge(b.Plan, [.. b.Cells]))];
        (_region, _steps, _retreat, _barred, _open, _speed) = (CopyAll(land._region), CopyAll(land._steps), CopyAll(land._retreat), CopyAll(land._barred), CopyAll(land._open), CopyAll(land._speed));
        for (int lane = 0; lane < _regionSize.Length; lane++) _regionSize[lane].AddRange(land._regionSize[lane]);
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
