using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TidebreakWars.Saves;

/// <summary>What is inside an object: the fields of a class, or the things in a list.</summary>
internal abstract class Body : Form
{
    private static readonly ConcurrentDictionary<Type, Body> _all = new();
    public static Body Of(Type type) => _all.GetOrAdd(type, Choose);

    /// <summary>A part of it is left out, so only the start of a match can make one.</summary>
    public virtual bool OnlyFromOrigin => false;
    public virtual void WriteSize(Pen pen, object thing) { }
    /// <summary>Whether an object that is there already has the size of the one in the file.</summary>
    public virtual void CheckSize(Reading from, object thing) { }
    /// <summary>An empty one of the size that the file says.</summary>
    public abstract object New(Reading from);
    public abstract void Write(Pen pen, object thing);
    public abstract void Read(Reading from, object thing);
    public abstract string? Differs(Twins twins, object one, object other);
    public abstract void Visit(Origin origin, object thing);

    private static Body Choose(Type type)
    {
        if (type.IsArray)
        {
            Type element = type.GetElementType()!;
            if (type.GetArrayRank() == 1) return (Body)Make(Fields.IsPlain(element) ? typeof(NumbersBody<>) : typeof(ArrayBody<>), element);
            if (Fields.IsPlain(element)) return (Body)Make(typeof(GridBody<>), element);
        }
        if (type.IsGenericType)
        {
            Type kind = type.GetGenericTypeDefinition();
            Type? body = kind == typeof(List<>) ? typeof(ListBody<>) : kind == typeof(Queue<>) ? typeof(QueueBody<>) : kind == typeof(HashSet<>) ? typeof(SetBody<>) : kind == typeof(Dictionary<,>) ? typeof(DictionaryBody<,>) : null;
            if (body != null) return (Body)Make(body, type.GetGenericArguments());
        }
        if (type.IsClass && !type.IsAbstract && IsOurs(type) && !typeof(Delegate).IsAssignableFrom(type)) return (Body)Make(typeof(ClassBody<>), type);
        throw new NotSupportedException($"{type.Name} cannot be saved");
    }
}

internal sealed class ClassBody<T> : Body where T : class
{
    private readonly FieldForm<T>[] _fields = FieldForm<T>.All();
    private readonly Part? _more = Part.Of.GetValueOrDefault(typeof(T));
    // "I know that already" is not saved. A loaded match was a new one a moment ago, and that one has looked around before its first tick.
    private readonly At<T, bool>[] _known = [.. Fields.Of(typeof(T)).Where(f => f.FieldType == typeof(bool) && LeftOut.Fields.ContainsKey((f.DeclaringType!, Fields.NameOf(f)))).Select(Fields.At<T, bool>)];
    public override bool OnlyFromOrigin { get; } = !Part.Of.ContainsKey(typeof(T)) && LeftOut.Fields.Keys.Any(k => k.Owner.IsAssignableFrom(typeof(T)));

    public override object New(Reading from) => RuntimeHelpers.GetUninitializedObject(typeof(T));

    public override void Write(Pen pen, object thing)
    {
        var owner = (T)thing;
        foreach (var field in _fields) field.Write(pen, ref owner);
        _more?.Write(pen, thing);
    }

    public override void Read(Reading from, object thing)
    {
        var owner = (T)thing;
        foreach (var field in _fields) field.Read(from, ref owner);
        foreach (var known in _known) known(ref owner) = false;
        _more?.Read(from, thing);
    }

    public override string? Differs(Twins twins, object one, object other)
    {
        (var a, var b) = ((T)one, (T)other);
        foreach (var field in _fields) if (field.Differs(twins, ref a, ref b) is { } way) return $".{field.Name}{way}";
        return _more?.Differs(one, other) is { } more ? $".{more}" : null;
    }

    public override void Visit(Origin origin, object thing)
    {
        var owner = (T)thing;
        foreach (var field in _fields) field.Visit(origin, ref owner);
    }
}

/// <summary>A list of plain numbers. A large one that is there from the start is only saved where it has changed since, and another large one only where it is not zero.</summary>
internal sealed class NumbersBody<T> : Body
{
    private static readonly bool _hasHoles = Plain.HasHoles(typeof(T));
    private static Span<byte> BytesOf(object thing) => Plain.Bytes(((T[])thing).AsSpan());

    public override void WriteSize(Pen pen, object thing) => pen.Int(((T[])thing).Length);

    public override void CheckSize(Reading from, object thing)
    {
        if (from.Int() is var length && length != ((T[])thing).Length) throw new BrokenSaveException($"A list has {length} numbers instead of {((T[])thing).Length}");
    }

    private const int Few = 64; // bytes

    public override object New(Reading from)
    {
        int length = from.Int();
        long bytes = (long)length * Unsafe.SizeOf<T>();
        if (length < 0 || !(bytes >= Origin.Large ? from.Grant(bytes) : bytes <= from.Left)) throw new BrokenSaveException($"There are {length} numbers in a list");
        return new T[length];
    }

    public override void Write(Pen pen, object thing)
    {
        Span<byte> bytes = BytesOf(thing);
        if (pen.Origin?.Prints.TryGetValue(thing, out ulong[]? prints) != true)
        {
            if (bytes.Length < Origin.Large) { pen.Bytes(bytes); return; }
            for (int at = 0; bytes[at..].IndexOfAnyExcept((byte)0) is >= 0 and var next; )
            {
                at = (at + next) / Few * Few;
                Span<byte> piece = bytes.Slice(at, Math.Min(Few, bytes.Length - at));
                pen.Int(at);
                pen.Bytes(piece);
                at += piece.Length;
            }
            pen.Int(-1);
            return;
        }
        // A large map has 120 MB of them, and a match stands still meanwhile: several processors look at the largest lists.
        bool[]? changed = null;
        if (bytes.Length > 1 << 20)
        {
            bool[] found = changed = new bool[prints!.Length];
            Parallel.For(0, (prints.Length + 63) / 64, part =>
            {
                for (int n = part * 64; n < Math.Min(prints.Length, part * 64 + 64); n++) found[n] = Origin.Print(Origin.Piece(BytesOf(thing), n)) != prints[n];
            });
        }
        if (changed != null)
        {
            // They also take it away together: most of the time goes into fetching it from the memory.
            int[] which = [.. Enumerable.Range(0, changed.Length).Where(n => changed[n])];
            int full = Origin.Piece(bytes, 0).Length + 4, all = bytes.Length;
            Memory<byte> into = pen.Take(which.Sum(n => 4 + Math.Min(full - 4, all - n * (full - 4)))); // only the last one can be shorter, and it comes last
            Parallel.For(0, (which.Length + 63) / 64, part =>
            {
                for (int k = part * 64; k < Math.Min(which.Length, part * 64 + 64); k++)
                {
                    Span<byte> place = into.Span[(k * full)..];
                    System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(place, which[k]);
                    Origin.Piece(BytesOf(thing), which[k]).CopyTo(place[4..]);
                }
            });
            pen.Int(-1);
            return;
        }
        for (int n = 0; n < prints!.Length; n++)
        {
            Span<byte> piece = Origin.Piece(bytes, n);
            if (Origin.Print(piece) == prints[n]) continue;
            pen.Int(n);
            pen.Bytes(piece);
        }
        pen.Int(-1);
    }

    public override void Read(Reading from, object thing)
    {
        Span<byte> bytes = BytesOf(thing);
        if (from.Origin?.Prints.TryGetValue(thing, out ulong[]? prints) != true)
        {
            if (bytes.Length < Origin.Large) from.Bytes(bytes.Length).CopyTo(bytes);
            else
            {
                bytes.Clear();
                for (int at = from.Int(), last = -1; at != -1; last = at, at = from.Int())
                {
                    if (at <= last || at >= bytes.Length || at % Few != 0) throw new BrokenSaveException("A piece of a list lies outside of it");
                    Span<byte> piece = bytes.Slice(at, Math.Min(Few, bytes.Length - at));
                    from.Bytes(piece.Length).CopyTo(piece);
                }
            }
        }
        else
            for (int n = from.Int(), last = -1; n != -1; last = n, n = from.Int())
            {
                if (n <= last || n >= prints!.Length) throw new BrokenSaveException("A piece of a list lies outside of it");
                Span<byte> piece = Origin.Piece(bytes, n);
                from.Bytes(piece.Length).CopyTo(piece);
            }
        if (typeof(T) == typeof(bool) && bytes.ContainsAnyExceptInRange((byte)0, (byte)1)) throw new BrokenSaveException("A yes or no is neither");
    }

    public override string? Differs(Twins twins, object one, object other)
    {
        (var a, var b) = ((T[])one, (T[])other);
        if (a.Length != b.Length) return $" has {a.Length} and {b.Length} numbers";
        if (BytesOf(a).SequenceEqual(BytesOf(b))) return null;
        for (int n = 0; n < a.Length; n++) if (!EqualityComparer<T>.Default.Equals(a[n], b[n])) return $"[{n}] is {a[n]} and {b[n]}";
        return null;
    }

    // Two new matches could get different prints of a list with holes, and then the one would refuse the save of the other.
    public override void Visit(Origin origin, object thing) { if (!_hasHoles) origin.Note(thing, BytesOf(thing)); }
}

/// <summary>A table of numbers with rows and columns.</summary>
internal sealed class GridBody<T> : Body
{
    private static Span<T> NumbersOf(object thing) => MemoryMarshal.CreateSpan(ref Unsafe.As<byte, T>(ref MemoryMarshal.GetArrayDataReference((Array)thing)), ((Array)thing).Length);

    public override void WriteSize(Pen pen, object thing)
    {
        var grid = (Array)thing;
        pen.Int(grid.Rank);
        for (int n = 0; n < grid.Rank; n++) pen.Int(grid.GetLength(n));
    }

    private static int[] Sizes(Reading from)
    {
        int rank = from.Int();
        if (rank is < 2 or > 8) throw new BrokenSaveException($"A table has {rank} dimensions");
        var sizes = new int[rank];
        long all = Unsafe.SizeOf<T>();
        for (int n = 0; n < rank; n++)
        {
            sizes[n] = from.Int();
            if (sizes[n] < 0 || (all *= Math.Max(1, sizes[n])) > int.MaxValue) throw new BrokenSaveException("A table is too large");
        }
        return sizes.Contains(0) || all <= from.Left ? sizes : throw new BrokenSaveException("A table is larger than its file");
    }

    public override void CheckSize(Reading from, object thing)
    {
        if (!Sizes(from).SequenceEqual(Enumerable.Range(0, ((Array)thing).Rank).Select(((Array)thing).GetLength))) throw new BrokenSaveException("A table has another size");
    }

    public override object New(Reading from) => Array.CreateInstance(typeof(T), Sizes(from));
    public override void Write(Pen pen, object thing) => pen.Bytes(Plain.Bytes(NumbersOf(thing)));
    public override void Read(Reading from, object thing) => from.Bytes(Plain.Bytes(NumbersOf(thing)).Length).CopyTo(Plain.Bytes(NumbersOf(thing)));

    public override string? Differs(Twins twins, object one, object other)
    {
        Span<T> a = NumbersOf(one), b = NumbersOf(other);
        if (a.Length != b.Length) return " has two sizes";
        for (int n = 0; n < a.Length; n++) if (!EqualityComparer<T>.Default.Equals(a[n], b[n])) return $"[number {n}] is {a[n]} and {b[n]}";
        return null;
    }

    public override void Visit(Origin origin, object thing) { }
}

internal sealed class ArrayBody<T> : Body
{
    private readonly Form<T> _form = Form<T>.The;

    public override void WriteSize(Pen pen, object thing) => pen.Int(((T[])thing).Length);
    public override void CheckSize(Reading from, object thing) { if (from.Int() != ((T[])thing).Length) throw new BrokenSaveException("A list has another length"); }
    public override object New(Reading from) => new T[from.Count()];
    public override void Write(Pen pen, object thing) { foreach (ref T item in ((T[])thing).AsSpan()) _form.Write(pen, ref item); }
    public override void Read(Reading from, object thing) { foreach (ref T item in ((T[])thing).AsSpan()) _form.Read(from, ref item); }
    public override void Visit(Origin origin, object thing) { foreach (ref T item in ((T[])thing).AsSpan()) _form.Visit(origin, ref item); }

    public override string? Differs(Twins twins, object one, object other)
    {
        (var a, var b) = ((T[])one, (T[])other);
        if (a.Length != b.Length) return $" has {a.Length} and {b.Length} things";
        for (int n = 0; n < a.Length; n++) if (_form.Differs(twins, ref a[n], ref b[n]) is { } way) return $"[{n}]{way}";
        return null;
    }
}

/// <summary>Everything that is a row of things and is filled one by one.</summary>
internal abstract class RowBody<TRow, T> : Body where TRow : class, IReadOnlyCollection<T>, new()
{
    private readonly Form<T> _form = Form<T>.The;

    protected abstract void Clear(TRow row);
    protected abstract void Add(TRow row, T item);

    public override object New(Reading from) => new TRow();

    public override void Write(Pen pen, object thing)
    {
        var row = (TRow)thing;
        if (ReferenceEquals(thing, pen.Hollow)) { pen.Int(0); return; }
        pen.Int(row.Count);
        foreach (T item in row) { T copy = item; _form.Write(pen, ref copy); }
    }

    public override void Read(Reading from, object thing)
    {
        var row = (TRow)thing;
        Clear(row);
        for (int left = from.Count(); left > 0; left--)
        {
            T item = default!;
            _form.Read(from, ref item);
            Add(row, item);
        }
    }

    public override string? Differs(Twins twins, object one, object other)
    {
        (var a, var b) = ((TRow)one, (TRow)other);
        if (a.Count != b.Count) return $" has {a.Count} and {b.Count} things";
        int n = 0;
        foreach ((T left, T right) in a.Zip(b))
        {
            (T l, T r) = (left, right);
            if (_form.Differs(twins, ref l, ref r) is { } way) return $"[{n}]{way}";
            n++;
        }
        return null;
    }

    public override void Visit(Origin origin, object thing) { foreach (T item in (TRow)thing) { T copy = item; _form.Visit(origin, ref copy); } }
}

internal sealed class ListBody<T> : RowBody<List<T>, T>
{
    protected override void Clear(List<T> row) => row.Clear();
    protected override void Add(List<T> row, T item) => row.Add(item);
}

internal sealed class QueueBody<T> : RowBody<Queue<T>, T>
{
    protected override void Clear(Queue<T> row) => row.Clear();
    protected override void Add(Queue<T> row, T item) => row.Enqueue(item);
}

/// <summary>The order of a set is not a part of it: the rules may not go through one, see docs/threads.md.</summary>
internal sealed class SetBody<T> : RowBody<HashSet<T>, T>
{
    protected override void Clear(HashSet<T> row) => row.Clear();
    protected override void Add(HashSet<T> row, T item) { if (item is null || !row.Add(item)) throw new BrokenSaveException("A set has something twice"); }

    // What is taken out leaves a gap that the next one fills, and a loaded set has none: so the same set comes in another order. Things with twins are compared in their order.
    public override string? Differs(Twins twins, object one, object other)
    {
        if (!typeof(T).IsValueType) return base.Differs(twins, one, other);
        (var a, var b) = ((HashSet<T>)one, (HashSet<T>)other);
        if (a.Count != b.Count) return $" has {a.Count} and {b.Count} things";
        foreach (T item in a) if (!b.Contains(item)) return $" has {item} in only one of them";
        return null;
    }
}

internal sealed class DictionaryBody<TKey, T> : RowBody<Dictionary<TKey, T>, KeyValuePair<TKey, T>> where TKey : notnull
{
    protected override void Clear(Dictionary<TKey, T> row) => row.Clear();
    protected override void Add(Dictionary<TKey, T> row, KeyValuePair<TKey, T> item) { if (item.Key is null || !row.TryAdd(item.Key, item.Value)) throw new BrokenSaveException("A table has a key twice"); }

    // As with a set, nobody may go through one, so its order counts for nothing. It changes when something is taken out and put in again.
    public override string? Differs(Twins twins, object one, object other)
    {
        (var a, var b) = ((Dictionary<TKey, T>)one, (Dictionary<TKey, T>)other);
        if (a.Count != b.Count) return $" has {a.Count} and {b.Count} things";
        foreach ((TKey key, T value) in a)
        {
            if (!b.TryGetValue(key, out T? found)) return $"[{key}] is only in one of them";
            (T l, T r) = (value, found);
            if (Form<T>.The.Differs(twins, ref l, ref r) is { } way) return $"[{key}]{way}";
        }
        return null;
    }
}
