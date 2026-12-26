using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// The only place that says what of a match is NOT saved. Everything else is found and saved by itself, also a field that
/// somebody adds tomorrow. Think before you add a line: a field may stay out only when a new match with the same set-up
/// makes it again, exactly as it was, at every moment. The tests compare it.
/// </summary>
internal static class LeftOut
{
    private const string SearchOnly = "large, and full of old searches. SearchPart saves what belongs to the search that is under way";

    /// <summary>Static fields of the rules that can change, and why no match depends on them.</summary>
    public static readonly Dictionary<string, string> Statics = new() { ["Builder.Plainly"] = "a switch of the match tool, to let the computer of today play against that of yesterday. In the game nobody sets it" };

    public static readonly Dictionary<(Type Owner, string Field), string> Fields = new()
    {
        [(typeof(World), "_lists")] = "how to empty and read the lists of the units, made by the constructor. The lists themselves are saved: each is a field of the world",
        [(typeof(PathFinder), "_time")] = SearchOnly, [(typeof(PathFinder), "_parent")] = SearchOnly, [(typeof(PathFinder), "_seen")] = SearchOnly,
        [(typeof(PathFinder), "_done")] = SearchOnly, [(typeof(PathFinder), "_waited")] = SearchOnly, [(typeof(PathFinder), "_heap")] = SearchOnly,
    };
}

/// <summary>Something about a type that needs more than its fields one by one. It has to bring all that LeftOut leaves out, also for an object that comes in the middle of a match.</summary>
internal abstract class Part
{
    public abstract void Write(Pen pen, object owner);
    public abstract void Read(Reading from, object owner);
    public abstract string? Differs(object one, object other);

    public static readonly Dictionary<Type, Part> Of = new() { [typeof(PathFinder)] = new SearchPart() };
}

/// <summary>
/// A search for a way can go on over many ticks. Its tables have three entries for each cell of the map, and nearly all are
/// left from older searches: they count only when they carry the number of the present one.
/// </summary>
internal sealed class SearchPart : Part
{
    private static readonly At<PathFinder, int[]> _time = Fields.At<PathFinder, int[]>("_time"), _parent = Fields.At<PathFinder, int[]>("_parent"), _seen = Fields.At<PathFinder, int[]>("_seen"), _done = Fields.At<PathFinder, int[]>("_done");
    private static readonly At<PathFinder, Map> _map = Fields.At<PathFinder, Map>("map");
    private static readonly At<PathFinder, bool[]> _waited = Fields.At<PathFinder, bool[]>("_waited");
    private static readonly At<PathFinder, long[]> _heap = Fields.At<PathFinder, long[]>("_heap");
    private static readonly At<PathFinder, int> _heapSize = Fields.At<PathFinder, int>("_heapSize"), _search = Fields.At<PathFinder, int>("_search");

    public override void Write(Pen pen, object owner)
    {
        var finder = (PathFinder)owner;
        int search = _search(ref finder);
        int[] time = _time(ref finder), parent = _parent(ref finder), seen = _seen(ref finder), done = _done(ref finder);
        bool[] waited = _waited(ref finder);
        pen.Int(seen.Length);
        pen.Int(_heap(ref finder).Length);
        for (int n = 0; n < _heapSize(ref finder); n++) pen.Long(_heap(ref finder)[n]);
        // Whatever is done was seen before in the same search. Before its first search a finder has the number 0, as has every entry.
        for (int at = 0; search > 0 && at < seen.Length; at++)
        {
            int next = seen.AsSpan(at).IndexOf(search);
            if (next < 0) break;
            at += next;
            pen.Int(at);
            pen.Int(time[at]);
            pen.Int(parent[at]);
            pen.Byte((byte)((done[at] == search ? 1 : 0) | (waited[at] ? 2 : 0)));
        }
        pen.Int(-1);
    }

    public override void Read(Reading from, object owner)
    {
        var finder = (PathFinder)owner;
        int length = from.Int(), cells = _map(ref finder)?.Cells ?? 0;
        if (cells == 0 || length < cells || length > 8L * cells || length % cells != 0) throw new BrokenSaveException("A search for a way has no map");
        // A side that begins to search in the middle of a match gets its finder then.
        if (_seen(ref finder) == null)
        {
            foreach (var table in (ReadOnlySpan<At<PathFinder, int[]>>)[_time, _parent, _seen, _done]) table(ref finder) = new int[length];
            (_waited(ref finder), _heap(ref finder)) = (new bool[length], []);
        }
        if (_seen(ref finder).Length != length) throw new BrokenSaveException("A search for a way is for another map");
        int search = _search(ref finder), size = _heapSize(ref finder), room = from.Int();
        int[] time = _time(ref finder), parent = _parent(ref finder), seen = _seen(ref finder), done = _done(ref finder);
        bool[] waited = _waited(ref finder);
        if (size < 0 || size > room || size > from.Left / 8 || room is < 1 or > 1 << 26 || search < 0) throw new BrokenSaveException("A search for a way has a wrong size");
        if (_heap(ref finder).Length != room) _heap(ref finder) = new long[room];
        for (int n = 0; n < size; n++)
        {
            long item = _heap(ref finder)[n] = from.Long();
            if ((uint)item >= (uint)seen.Length) throw new BrokenSaveException("A search for a way leaves the map");
        }
        for (int at = from.Int(), last = -1; at != -1; last = at, at = from.Int())
        {
            if (at <= last || at >= seen.Length) throw new BrokenSaveException("A search for a way leaves the map");
            time[at] = from.Int();
            parent[at] = from.Int();
            if ((uint)parent[at] >= (uint)seen.Length) throw new BrokenSaveException("A search for a way leaves the map");
            byte flags = from.Byte();
            seen[at] = search;
            done[at] = (flags & 1) != 0 ? search : 0;
            waited[at] = (flags & 2) != 0;
        }
    }

    public override string? Differs(object one, object other)
    {
        (var a, var b) = ((PathFinder)one, (PathFinder)other);
        int search = _search(ref a);
        if (!_heap(ref a).AsSpan(0, _heapSize(ref a)).SequenceEqual(_heap(ref b).AsSpan(0, _heapSize(ref b)))) return "_heap";
        for (int at = 0; search > 0 && at < _seen(ref a).Length; at++)
        {
            bool seen = _seen(ref a)[at] == search;
            if (seen != (_seen(ref b)[at] == search)) return $"_seen[{at}]";
            if (!seen && _done(ref a)[at] == search) return $"_done[{at}] without _seen";
            if (seen && (_time(ref a)[at], _parent(ref a)[at], _waited(ref a)[at], _done(ref a)[at] == search) != (_time(ref b)[at], _parent(ref b)[at], _waited(ref b)[at], _done(ref b)[at] == search)) return $"_time[{at}]";
        }
        return null;
    }
}
