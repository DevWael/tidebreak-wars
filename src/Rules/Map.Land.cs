using TidebreakWars.NewCoast;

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
        private static readonly Queue<object> _last = [], _small = []; // for tests: a list for each cell of a large map takes 4 MB, others hardly anything

        public T Of<T>(object what, Func<T> work) where T : class
        {
            Entry entry = _all.GetOrAdd(what, _ => new Entry());
            lock (entry)
            {
                if (entry.Value.TryGetTarget(out object? known)) return (T)known;
                T made = work();
                entry.Value.SetTarget(made);
                if (Keep > 1) lock (_last)
                    {
                        (Queue<object> row, int most) = made is Array { Length: < 400_000 } ? (_small, 2000) : (_last, 160);
                        row.Enqueue(made);
                        while (row.Count > most) row.Dequeue();
                    }
                return made;
            }
        }
    }

    private readonly Known _known, _knownAtEverySpeed; // the second is the same for all lands whose seas move
    private bool _changed; // something was built, or a bridge fell

    /// <summary>Something that follows from the untouched land alone: from the last match that asked for it, or worked out now.</summary>
    /// <param name="what">What it is, with all that it depends on besides the land and the speed of its sea. Where its tide begins is a part of it, and a sea that was held is not remembered.</param>
    /// <param name="atEverySpeed">It does not ask how fast the sea comes and goes: nor how long ago it left the mud.</param>
    internal T Once<T>(object what, Func<T> work, bool atEverySpeed = false) where T : class =>
        _changed || Clock is { From: > 0, WasHeld: true } ? work() : atEverySpeed ? _knownAtEverySpeed.Of(what, work) : _known.Of(Clock.From > 0 ? (Clock.From, what) : what, work);

    private static readonly Lock _door = new();
    private static readonly Dictionary<(string Name, SeaSpeed Sea), WeakReference<Lazy<Map>>> _lands = [];
    private static readonly List<(string Name, List<Lazy<Map>> Lands)> _kept = []; // the last maps stay in memory for certain
    private static int _made;

    /// <summary>How often a land was worked out since the program began, for the watch over the time of loading.</summary>
    public static int LandsMade => _made;

    /// <summary>Works out the land of a map, if that is not done yet, so that a match on it starts sooner.</summary>
    /// <returns>The land that every match gets a copy of: only to read.</returns>
    public static Map GetReady(string name, SeaSpeed sea) => Land(name, sea);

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
                _lands[(name, sea)] = new(land = new Lazy<Map>(() => Make(name, sea)));
            // The match for the first save plays on the smallest map, and must not push out the land that is ready.
            int at = _kept.FindIndex(k => k.Name == name);
            if (_kept.Count < Keep || Keep > 1 || at >= 0 || name != PracticeBases)
            {
                // A race at another speed of the sea needs the land of the normal one too, for its vents. So the last two of a map stay.
                List<Lazy<Map>> own = at >= 0 ? _kept[at].Lands : [];
                if (at >= 0) _kept.RemoveAt(at);
                own.Remove(land);
                own.Add(land);
                if (own.Count > (Keep > 1 ? 5 : 2)) own.RemoveAt(0);
                _kept.Add((name, own));
                // Of coasts there are as many as there are numbers, and hardly two tests ask for the same one.
                if (_kept.Count > Keep) _kept.RemoveAt(0);
                else if (Keep > 1 && _kept.Count(k => Coast.Knows(k.Name)) > 3) _kept.RemoveAt(_kept.FindIndex(k => Coast.Knows(k.Name)));
            }
        }
        return land.Value;
    }

    private static Map Make(string name, SeaSpeed sea)
    {
        // A slower sea closes every cell at the same moments of the tide. So the land is the same but for its clock: LandTests compares them.
        if (sea is SeaSpeed.Slow or SeaSpeed.VerySlow) return new Map(Land(name, SeaSpeed.Normal), sea);
        Interlocked.Increment(ref _made);
        var land = new Map(name, sea);
        // Where many lands stay, one of a sea that stands still takes half the room: most lists are those of the normal one.
        if (Keep > 1 && sea != SeaSpeed.Normal) land.Share(Land(name, SeaSpeed.Normal));
        return land;
    }

    private void Share(Map with)
    {
        Same(_closedFrom, with._closedFrom);
        Same(_closedTo, with._closedTo);
        Same(_region, with._region);
        Same(_open, with._open);
        Same(_steps, with._steps);
        Same(_barred, with._barred);
        static void Same<T>(T[][] mine, T[][] others) { for (int n = 0; n < mine.Length; n++) if (mine[n] != null && others[n] != null && mine[n].AsSpan().SequenceEqual(others[n])) mine[n] = others[n]; }
    }

    /// <summary>The land for a slower sea, which nobody changes either: with the same lists.</summary>
    private Map(Map land, SeaSpeed sea)
    {
        Clock = new SeaClock(sea);
        (_known, _knownAtEverySpeed) = (new Known(), land._knownAtEverySpeed);
        (Plan, Wide, High, Width, Height, Cells, _oneRow) = (land.Plan, land.Wide, land.High, land.Width, land.Height, land.Cells, land._oneRow);
        (Ground, Floor, Kind, _closedFrom, _closedTo) = (land.Ground, land.Floor, land.Kind, land._closedFrom, land._closedTo);
        (_blocked, _tight, _reached, _road, _wall) = (land._blocked, land._tight, land._reached, land._road, land._wall);
        (_ramp, _ice, _quick, _deck) = (land._ramp, land._ice, land._quick, land._deck);
        (HasIce, HasQuicksand, Bridges) = (land.HasIce, land.HasQuicksand, land.Bridges);
        (_region, _steps, _retreat, _barred, _open, _speed, _regionSize) = (land._region, land._steps, land._retreat, land._barred, land._open, land._speed, land._regionSize);
        (_home, _own, _sideAt, Houses, _houseAt, _knownTimes) = (land._home, land._own, land._sideAt, land.Houses, land._houseAt, land._knownTimes);
        LookAtBridges();
        Blocks = land.Blocks;
        (Vents, Salvage) = ([], []);
    }

    /// <summary>A copy with everything that a match can change.</summary>
    private Map(Map land)
    {
        Clock = new SeaClock(land.Clock.Speed); // of its own: somebody can hold the sea of one match
        (_known, _knownAtEverySpeed) = (land._known, land._knownAtEverySpeed);
        (Plan, Wide, High, Width, Height, Cells, _oneRow) = (land.Plan, land.Wide, land.High, land.Width, land.Height, land.Cells, land._oneRow);
        (Ground, Floor, Kind) = (Copy(land.Ground), Copy(land.Floor), Copy(land.Kind));
        (_closedFrom, _closedTo) = (CopyAll(land._closedFrom), CopyAll(land._closedTo));
        (_blocked, _tight, _reached, _road, _wall) = (new bool[Cells], new byte[Cells], new int[Cells], new int[Cells], new int[Cells]);
        (_ramp, _ice, _quick, _deck) = (Copy(land._ramp), Copy(land._ice), Copy(land._quick), Copy(land._deck));
        (HasIce, HasQuicksand) = (land.HasIce, land.HasQuicksand);
        Bridges = [.. land.Bridges.Select(b => new Bridge(b.Plan, [.. b.Cells]))];
        LookAtBridges();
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
