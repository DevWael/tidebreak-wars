using System.Reflection;
using System.Runtime.InteropServices;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// The only place that says what of a match is NOT saved. Everything else is found and saved by itself, also a field that
/// somebody adds tomorrow. Think before you add a line: a field may stay out only when a new match with the same set-up
/// makes it again, exactly as it was, at every moment. The tests compare it.
/// </summary>
internal static class LeftOut
{
    private const string Neighbours = "who stands beside whom: filled anew in each tick, before anybody asks";
    private const string SearchOnly = "large, and full of old searches. SearchPart saves what belongs to the search that is under way";

    /// <summary>Static fields of the rules that can change, and why no match depends on them.</summary>
    public static readonly Dictionary<string, string> Statics = new() { ["Builder.ThinksOf"] = "a switch of the match tool, to see what a thought of the computer is worth: null in the game", ["Builder.Plainly"] = "a switch of the match tool, to let the computer of today play against that of yesterday. In the game nobody sets it",
        ["World.Rings"] = "the cells of a square from its middle outwards: only geometry, the same for every match, made when somebody first asks for that size",
        ["Steps._listens"] = "who measures what a tick is made of; it changes nothing in a match",
        ["Builder.Weighed"] = "the match tool writes with it what a computer thinks of each unit. In the game nobody sets it",
        ["Match.Diverted"] = "tests of matches over a network send the orders of a robot around with it. In the game nobody sets it",
        ["Match.AtOnce"] = "the match tool counts with it what the first strike did before it waited for the high water. In the game nobody sets it",
        ["World.Harmed"] = "the match tool counts with it what each type destroys. In the game nobody sets it",
        ["Builder.Unimproved"] = "the same, for a computer that buys no upgrades", ["Builder.WithoutSpies"] = "the same, for a computer that sends no spies", ["Builder.WithoutMines"] = "the same, for a computer that lays no mines", ["Builder.WithoutWalls"] = "the same, for one that builds no walls", ["Builder.Homeless"] = "the same: who leaves the houses alone",
        ["Builder.Landless"] = "the same: who lands nowhere", ["Builder.Unled"] = "the same: whoever leads in the last battle brings his fleet as before", ["Builder.Adrift"] = "the same: whose ships are sent back and forth while the sea falls", ["Builder.Yardless"] = "the same: who builds no early yard on a small coast", ["Builder.Tideless"] = "the same: whose fleet sails at any water", ["Builder.Skyless"] = "the same, for a computer that does not look at the weather and the hour",
        ["BoonMind.Only"] = "the same, for a computer that may choose only some powers or none",
        ["Known._last"] = "the lists of the last matches that stay in memory in the tests: see Known in Map.Land.cs", ["Known._small"] = "the same", ["Map.Keep"] = "how many of them stay, for tests on many maps", ["Map._kept"] = "the land of a map before any match, which nobody changes: every match gets a copy, see Map.Land.cs", ["Map._lands"] = "the same", ["Map._door"] = "the lock before them", ["Map._made"] = "only counts how often a land was worked out",
        ["Builder.Studies"] = "the same: about whom a computer takes notes when no person plays",
        ["Builder.CharacterFor"] = "the same: another character than that of the country",
        ["MapFile._coasts"] = "the plans of coasts that the game has drawn from their number. Nobody changes one, and it can be drawn again: see MapFile.Coast.cs", ["MapFile._climates"] = "the same", ["MapFile._door"] = "the lock of both",
        ["WildPlan._coasts"] = "where the land of a coast does something great. It follows from the land and can be found again: see WildFinder.cs", ["WildPlan._door"] = "its lock",
        ["Builder.Alone"] = "the same, for a computer that neither helps its allies nor asks them" };

    public static readonly Dictionary<(Type Owner, string Field), string> Fields = new()
    {
        [(typeof(World), "_lists")] = "how to empty and read the lists of the units, made by the constructor. The lists themselves are saved: each is a field of the world",
        [(typeof(World), "_hoverers")] = "found again when somebody asks", [(typeof(World), "_hoverersAt")] = "-1 after loading, so they are found again",
        [(typeof(TeamView), "_foundBy")] = "who is asked first. The answer is the same", [(typeof(TeamView), "_overheadOf")] = "the same",
        [(typeof(Sightlines), "_past")] = "only saves looking again",
        [(typeof(Vision), "_rest")] = "what those who rest see together. After loading nobody rests, and soon they do again", [(typeof(Vision), "_holes")] = "the same", [(typeof(Vision), "_calm")] = "the same", [(typeof(Vision), "_eyes")] = "everybody looks again in the first tick after loading; those that nobody moves are in _lamps", [(typeof(Vision), "_ownTurns")] = "only tells that it was loaded", [(typeof(Vision), "Looks")] = "only for measuring",
        [(typeof(Sightlines), "_highest")] = "found again when it is first asked for", [(typeof(Sightlines), "_highestIsKnown")] = "false after loading, so it is",
        [(typeof(TeamView), "_eyes")] = "follows from _watch", [(typeof(TeamView), "_eyesAreThere")] = "false after loading, so it is made again",
        [(typeof(TeamView), "_hiders")] = "found again when somebody asks", [(typeof(TeamView), "_hidersAreKnown")] = "false after loading, so they are found again", [(typeof(TeamView), "_hidersHaveGifts")] = "goes with it",
        [(typeof(World), "_roomX")] = Neighbours, [(typeof(World), "_behind")] = Neighbours, [(typeof(World), "_roomY")] = Neighbours, [(typeof(World), "_flyers")] = Neighbours, [(typeof(Match), "_byVent")] = "follows from the map", [(typeof(Match), "_ventParts")] = "the same",
        [(typeof(World), "_knownGuns")] = "only for those who look for a way in the same tick, and empty after that",
        [(typeof(World), "_bucketOf")] = Neighbours, [(typeof(World), "_crowd")] = Neighbours, [(typeof(World), "_crowdReach")] = Neighbours, [(typeof(World), "_crowdFrom")] = Neighbours, [(typeof(World), "_crowdTo")] = Neighbours,
        [(typeof(Map), "_known")] = "what follows from the untouched land, for all matches on it: worked out again when it is not there", [(typeof(Map), "_knownAtEverySpeed")] = "the same",
        [(typeof(PathFinder), "_far")] = "what is not measured yet. It is measured to its end before a save, see SearchPart", [(typeof(PathFinder), "_farSize")] = "the same", [(typeof(PathFinder), "_plan")] = "the same", [(typeof(PathFinder), "_levels")] = "the same", [(typeof(PathFinder), "_moments")] = "the same", [(typeof(Map), "Measuring")] = "the same",
        [(typeof(Map).Assembly.GetType("TidebreakWars.Rules.Blocks")!, "_sketches")] = "made again when somebody asks",
        [(typeof(PathFinder), "_measured")] = "only says which rows of _field have to be wiped. Without it all of them are",
        [(typeof(Map).Assembly.GetType("TidebreakWars.Rules.Blocks")!, "_joined")] = "follows from the blocks, and is found again when somebody asks",
        [(typeof(Map).Assembly.GetType("TidebreakWars.Rules.Blocks")!, "_measured")] = "the same",
        [(typeof(PathFinder), "_wayAt")] = "follows from the way that it follows", [(typeof(PathFinder), "_wayIsKnown")] = "false after loading, so it is found again",
        [(typeof(PathFinder), "_paces")] = "filled anew whenever a search begins or goes on",
        [(typeof(PathFinder), "_near")] = SearchOnly, [(typeof(PathFinder), "_heap")] = SearchOnly,
        [(typeof(PathFinder), "_field")] = "every search that needs it fills it anew. SearchPart saves it while such a search is under way",
        [(NotesPart.Notes, "_nodes")] = "NotesPart saves the pages that are in use. The rest is left from older searches",
    };
}

/// <summary>Something about a type that needs more than its fields one by one. It has to bring all that LeftOut leaves out, also for an object that comes in the middle of a match.</summary>
internal abstract class Part
{
    public abstract void Write(Pen pen, object owner);
    public abstract void Read(Reading from, object owner);
    public abstract string? Differs(object one, object other);

    public static readonly Dictionary<Type, Part> Of = new() { [typeof(PathFinder)] = new SearchPart(), [NotesPart.Notes] = new NotesPart() };
}

/// <summary>
/// A search for a way can go on over many ticks. Its tables have three entries for each cell of the map, and nearly all are
/// left from older searches: they count only when they carry the number of the present one. On a large map the tables are
/// empty. There the search keeps its notes on pages (PathFinder.Far.cs), for which there is NotesPart, and only the heap and
/// the distances to the goal come from here.
/// </summary>
internal sealed class SearchPart : Part
{
    private static readonly At<PathFinder, int[]> _near = Fields.At<PathFinder, int[]>("_near");
    // The four numbers of an entry, as in PathFinder.cs.
    private const int Entry = 4, Time = 0, Parent = 1, Seen = 2, Over = 3, Waited = 1 << 30;
    private static readonly At<PathFinder, Map> _map = Fields.At<PathFinder, Map>("map");
    private static readonly At<PathFinder, long[]> _heap = Fields.At<PathFinder, long[]>("_heap");
    private static readonly At<PathFinder, int> _heapSize = Fields.At<PathFinder, int>("_heapSize"), _search = Fields.At<PathFinder, int>("_search");

    private static readonly At<PathFinder, (int, int, int)[]> _field = Fields.At<PathFinder, (int, int, int)[]>("_field");
    private static readonly At<PathFinder, List<int>?> _measured = Fields.At<PathFinder, List<int>?>("_measured");
    private static readonly FieldInfo _look = Fields.Of(typeof(PathFinder)).First(f => f.Name == "_look");

    /// <summary>The distances of each part of a large map to the goal: only one kind of search asks for them, and nobody does when it is over.</summary>
    private static Span<(int, int, int)> FarOf(PathFinder finder) => _heapSize(ref finder) > 0 && _look.GetValue(finder)!.ToString() == "Field" ? _field(ref finder) : [];

    public override void Write(Pen pen, object owner)
    {
        var finder = (PathFinder)owner;
        finder.EndMeasuring();
        Span<byte> far = Plain.Bytes(FarOf(finder));
        pen.Int(far.Length);
        pen.Bytes(far);
        int search = _search(ref finder);
        int[] near = _near(ref finder);
        pen.Int(near.Length / Entry);
        pen.Int(_heap(ref finder).Length);
        for (int n = 0; n < _heapSize(ref finder); n++) pen.Long(_heap(ref finder)[n]);
        // Whatever is done was seen before in the same search. Before its first search a finder has the number 0, as has every entry.
        for (int at = 0; search > 0 && at < near.Length; at += Entry)
        {
            if (near[at + Seen] != search) continue;
            pen.Int(at / Entry);
            pen.Int(near[at + Time]);
            pen.Int(near[at + Parent]);
            pen.Byte((byte)(near[at + Over] == search ? 1 : 0));
        }
        pen.Int(-1);
    }

    public override void Read(Reading from, object owner)
    {
        var finder = (PathFinder)owner;
        int far = from.Int(), one = Plain.Bytes(new (int, int, int)[1].AsSpan()).Length;
        if (far < 0 || far > from.Left || far % one != 0) throw new BrokenSaveException("A search for a way has a wrong size");
        _field(ref finder) = new (int, int, int)[far / one];
        from.Bytes(far).CopyTo(Plain.Bytes(_field(ref finder).AsSpan()));
        _measured(ref finder) = null;
        int length = from.Int(), cells = _map(ref finder)?.Cells ?? 0;
        if (cells == 0 || length < 0 || length > 8L * cells || length % cells != 0) throw new BrokenSaveException("A search for a way has no map");
        // A side that begins to search in the middle of a match gets its finder then.
        if (_near(ref finder) == null) (_near(ref finder), _heap(ref finder)) = (new int[length * Entry], []);
        if (_near(ref finder).Length != length * Entry) throw new BrokenSaveException("A search for a way is for another map");
        int search = _search(ref finder), size = _heapSize(ref finder), room = from.Int();
        int[] near = _near(ref finder);
        if (size < 0 || size > room || size > from.Left / 8 || room is < 1 or > 1 << 26 || search < 0) throw new BrokenSaveException("A search for a way has a wrong size");
        if (_heap(ref finder).Length != room) _heap(ref finder) = new long[room];
        long states = length > 0 ? length : 8L * cells;
        for (int n = 0; n < size; n++)
        {
            long item = _heap(ref finder)[n] = from.Long();
            if ((uint)item >= states) throw new BrokenSaveException("A search for a way leaves the map");
        }
        for (int at = from.Int(), last = -1; at != -1; last = at, at = from.Int())
        {
            if (at <= last || at >= length) throw new BrokenSaveException("A search for a way leaves the map");
            int time = from.Int(), parent = from.Int();
            if ((uint)(parent & ~Waited) >= (uint)length) throw new BrokenSaveException("A search for a way leaves the map");
            (near[at * Entry + Time], near[at * Entry + Parent], near[at * Entry + Seen], near[at * Entry + Over]) = (time, parent, search, (from.Byte() & 1) != 0 ? search : 0);
        }
    }

    public override string? Differs(object one, object other)
    {
        (var a, var b) = ((PathFinder)one, (PathFinder)other);
        a.EndMeasuring();
        b.EndMeasuring();
        int search = _search(ref a);
        if (!FarOf(a).SequenceEqual(FarOf(b))) // number by number: there are holes between them, see Plain.HasHoles
            return "_field";
        if (!_heap(ref a).AsSpan(0, _heapSize(ref a)).SequenceEqual(_heap(ref b).AsSpan(0, _heapSize(ref b)))) return "_heap";
        int[] here = _near(ref a), there = _near(ref b);
        for (int at = 0; search > 0 && at < here.Length; at += Entry)
        {
            bool seen = here[at + Seen] == search;
            if (seen != (there[at + Seen] == search)) return $"_near[{at}], seen";
            if (!seen && here[at + Over] == search) return $"_near[{at}], done without being seen";
            if (seen && (here[at + Time], here[at + Parent], here[at + Over] == search) != (there[at + Time], there[at + Parent], there[at + Over] == search)) return $"_near[{at}]";
        }
        return null;
    }
}

/// <summary>The notes of a search on a large map. They lie on pages that are filled one after the other, and only those in use count.</summary>
internal sealed class NotesPart : Part
{
    public static readonly Type Notes = typeof(PathFinder).GetNestedType("Notes", BindingFlags.NonPublic)!;
    private static readonly FieldInfo _nodes = Of("_nodes"), _used = Of("_used"), _page = Of("_page");
    private static readonly int _onPage = (int)Notes.GetField("Page", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
    private static readonly Type _node = _nodes.FieldType.GetElementType()!;
    private static readonly int _size = Marshal.SizeOf(_node); // two whole numbers

    private static new FieldInfo Of(string name) => Fields.Of(Notes).First(f => f.Name == name);

    private static Span<byte> InUse(object notes)
    {
        var nodes = (Array)_nodes.GetValue(notes)!;
        long used = (long)((List<int>)_used.GetValue(notes)!).Count * _onPage;
        return used <= nodes.Length ? MemoryMarshal.CreateSpan(ref MemoryMarshal.GetArrayDataReference(nodes), (int)used * _size) : throw new BrokenSaveException("The notes of a search have a wrong size");
    }

    public override void Write(Pen pen, object owner)
    {
        pen.Int(((Array)_nodes.GetValue(owner)!).Length);
        pen.Bytes(InUse(owner));
    }

    public override void Read(Reading from, object owner)
    {
        int length = from.Int(), pages = ((int[])_page.GetValue(owner)!).Length;
        if (length < _onPage || length % _onPage != 0 || length > Math.Max(64L, 2L * pages) * _onPage) throw new BrokenSaveException("The notes of a search have a wrong size");
        _nodes.SetValue(owner, Array.CreateInstance(_node, length));
        Span<byte> used = InUse(owner);
        from.Bytes(used.Length).CopyTo(used);
    }

    public override string? Differs(object one, object other) => InUse(one).SequenceEqual(InUse(other)) ? null : "_nodes";
}
