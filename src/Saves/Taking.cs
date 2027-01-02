using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

namespace TidebreakWars.Saves;

/// <summary>
/// The state of a match is taken at one moment, and the match stands still for it. So only what the next tick may change is copied then, and by several processors:
/// one goes through all objects, and the others compare the large lists with the beginning of the match. What can never change, such as the orders of the past, is
/// only noted and written afterwards, and then everything is put in its order: the bytes are those that one processor would have written at that moment. See docs/lighter-two.md.
/// </summary>
internal sealed class Taking
{
    /// <summary>From so many bytes on a list is given to whoever has time. From so many things on a list of what never changes is written later.</summary>
    internal const int Shared = 1 << 14, Many = 128;
    private const int Pieces = 64, Chunk = 1 << 20; // one of the others looks at so many pieces at a time; what it finds lies in chunks

    // Who helps, besides the one that goes through the objects. One processor stays free for the picture.
    private static readonly int _hands = Math.Clamp(Environment.ProcessorCount - 2, 1, 4);

    private static readonly ConcurrentBag<byte[]> _chunks = []; // what older saves were written into
    private static List<Mark>? _oldMarks;

    /// <summary>Something in the bytes that is only known at the end. When <see cref="Thing"/> is an array <see cref="To"/> says where it ends, and <see cref="Last"/> which notes were made inside it: up to this one.</summary>
    private readonly record struct Mark(Kind What, int At, int To, object? Thing, int Last = 0);
    private enum Kind : byte { New, Before, List, Later }

    /// <summary>A large list that the others look through. Every part of it has its own place.</summary>
    private sealed class Job(Source from, ulong[] prints)
    {
        public readonly Source From = from;
        public readonly ulong[] Prints = prints;
        public readonly (byte[]? Chunk, int At, int Length)[] Found = new (byte[]?, int, int)[(prints.Length + Pieces - 1) / Pieces];
    }

    /// <summary>The bytes of a list, wherever the memory has moved it.</summary>
    internal abstract class Source { public abstract Span<byte> Bytes { get; } }

    /// <summary>Things that never change, in the order in which they stood in a list.</summary>
    internal abstract class Waiting { public abstract void Write(Pen pen); }

    private readonly List<Mark> _marks = Interlocked.Exchange(ref _oldMarks, null) ?? new(1 << 12);
    private readonly ConcurrentQueue<(Job? Of, int Part)> _work = new();
    private readonly List<byte[]> _used = [];
    private readonly Func<ulong> _number;
    private int _numberTaken, _parts, _done;
    private bool _all;
    private ulong _print;
    private Exception? _problem;

    /// <param name="number">The number of the match, which is worked out beside everything else.</param>
    public Taking(Func<ulong> number)
    {
        _number = number;
        _parts = 1;
        for (int n = 0; n < _hands; n++) Task.Run(Help);
    }

    // ---- While the match stands still ----

    /// <summary>A new object begins here. The answer is for <see cref="EndOf"/>.</summary>
    public int New(Pen pen, object thing)
    {
        _marks.Add(new(Kind.New, pen.Length, 0, thing is Array ? thing : null)); // only arrays can be a part of what never changes, and so be known already
        return _marks.Count - 1;
    }
    public void EndOf(int mark, Pen pen) { if (_marks[mark].Thing != null) _marks[mark] = _marks[mark] with { To = pen.Length, Last = _marks.Count }; }
    /// <summary>The number of an object that was there before follows. It can get another one.</summary>
    public void Before(Pen pen) => _marks.Add(new(Kind.Before, pen.Length, 0, null));
    public void Later(Pen pen, Waiting things) => _marks.Add(new(Kind.Later, pen.Length, 0, things));

    public void Compare(Pen pen, Source list, ulong[] prints)
    {
        var job = new Job(list, prints);
        _marks.Add(new(Kind.List, pen.Length, 0, job));
        Interlocked.Add(ref _parts, job.Found.Length);
        for (int n = 0; n < job.Found.Length; n++) _work.Enqueue((job, n));
    }

    /// <summary>All objects are written. When this comes back nothing is read any more that the match could change.</summary>
    /// <returns>The number of the match.</returns>
    public ulong Finish()
    {
        Volatile.Write(ref _all, true);
        Help();
        var spin = new SpinWait();
        while (Volatile.Read(ref _done) < Volatile.Read(ref _parts)) spin.SpinOnce(-1);
        if (_problem != null) ExceptionDispatchInfo.Throw(_problem);
        return _print;
    }

    private void Help()
    {
        byte[]? chunk = null;
        int at = 0;
        for (var spin = new SpinWait(); ;)
        {
            bool numbers = Interlocked.Exchange(ref _numberTaken, 1) == 0;
            (Job? Of, int Part) next = default;
            if (!numbers && !_work.TryDequeue(out next))
            {
                if (Volatile.Read(ref _all)) return;
                spin.SpinOnce(-1);
                continue;
            }
            spin.Reset();
            try { if (numbers) _print = _number(); else Look(next.Of!, next.Part, ref chunk, ref at); }
            catch (Exception problem) { _problem = problem; }
            finally { Interlocked.Increment(ref _done); } // whoever waits counts them
        }
    }

    private void Look(Job job, int part, ref byte[]? chunk, ref int at)
    {
        Span<byte> bytes = job.From.Bytes;
        int first = -1;
        for (int n = part * Pieces; n < Math.Min(job.Prints.Length, (part + 1) * Pieces); n++)
        {
            Span<byte> piece = Origin.Piece(bytes, n);
            if (Origin.Print(piece) == job.Prints[n]) continue;
            if (first < 0)
            {
                if (chunk == null || chunk.Length - at < Pieces * (Origin.PieceSize + 4))
                {
                    if (!_chunks.TryTake(out chunk)) chunk = new byte[Chunk];
                    at = 0;
                    lock (_used) _used.Add(chunk);
                }
                first = at;
            }
            BinaryPrimitives.WriteInt32LittleEndian(chunk.AsSpan(at), n);
            piece.CopyTo(chunk.AsSpan(at + 4));
            at += 4 + piece.Length;
        }
        if (first >= 0) job.Found[part] = (chunk, first, at - first);
    }

    // ---- When it goes on ----

    /// <summary>Gives everything in its order, in pieces.</summary>
    public void Write(ReadOnlySpan<byte> written, Origin origin, Action<ReadOnlySpan<byte>> into)
    {
        // What was noted for later comes in between, so the objects behind it get higher numbers, and an array that was new may have been there before.
        var late = new Pen(origin);
        var numbers = new List<int>(_marks.Count);
        Span<byte> four = stackalloc byte[4];
        int from = 0;
        for (int m = 0; m < _marks.Count; m++)
        {
            Mark mark = _marks[m];
            switch (mark.What)
            {
                case Kind.New when mark.Thing is { } array && late.Met.TryGetValue(array, out int known):
                    into(written[from..mark.At]);
                    into([(byte)LinkKind.Before]);
                    BinaryPrimitives.WriteInt32LittleEndian(four, known);
                    into(four);
                    numbers.Add(known);
                    // Whatever lies in it came with it.
                    for (; m + 1 < mark.Last; m++) if (_marks[m + 1] is { What: Kind.New, Thing: { } inside }) numbers.Add(late.Met[inside]);
                    from = mark.To;
                    break;
                case Kind.New:
                    numbers.Add(late.Count);
                    if (mark.Thing != null) late.Met.Add(mark.Thing, late.Count);
                    late.Count++;
                    break;
                case Kind.Before:
                    into(written[from..mark.At]);
                    BinaryPrimitives.WriteInt32LittleEndian(four, numbers[BinaryPrimitives.ReadInt32LittleEndian(written[mark.At..])]);
                    into(four);
                    from = mark.At + 4;
                    break;
                case Kind.List:
                    into(written[from..mark.At]);
                    from = mark.At;
                    foreach ((byte[]? chunk, int at, int length) in ((Job)mark.Thing!).Found) if (chunk != null) into(chunk.AsSpan(at, length));
                    BinaryPrimitives.WriteInt32LittleEndian(four, -1);
                    into(four);
                    break;
                case Kind.Later:
                    into(written[from..mark.At]);
                    from = mark.At;
                    late.Empty();
                    ((Waiting)mark.Thing!).Write(late);
                    into(late.Written);
                    break;
            }
        }
        into(written[from..]);
    }

    /// <summary>The next save finds its room again: fresh memory took more time than all the writing.</summary>
    public void Leave()
    {
        foreach (byte[] chunk in _used) _chunks.Add(chunk);
        _used.Clear();
        _marks.Clear();
        Volatile.Write(ref _oldMarks, _marks);
    }

    /// <summary>Room for so many bytes that have changed, before the first save.</summary>
    public static void MakeRoom(long bytes)
    {
        while ((long)_chunks.Count * Chunk < bytes)
        {
            var chunk = new byte[Chunk];
            for (int at = 0; at < chunk.Length; at += 4096) chunk[at] = 1; // now it is really there
            _chunks.Add(chunk);
        }
    }
}

/// <summary>Things of one list that can never change, only be replaced. Their places were copied, and they are written when the match goes on already.</summary>
internal sealed class WaitingRow<T> : Taking.Waiting
{
    private T[]? _things;
    private readonly int _count;

    public WaitingRow(ReadOnlySpan<T> things)
    {
        _things = ArrayPool<T>.Shared.Rent(_count = things.Length);
        things.CopyTo(_things);
    }

    /// <summary>Can be done once.</summary>
    public override void Write(Pen pen)
    {
        T[] things = _things!;
        _things = null;
        foreach (ref T thing in things.AsSpan(0, _count)) Form<T>.The.Write(pen, ref thing);
        ArrayPool<T>.Shared.Return(things, clearArray: true);
    }
}

/// <summary>The bytes of a list of numbers.</summary>
internal sealed class NumbersSource<T>(T[] list) : Taking.Source
{
    public override Span<byte> Bytes => Plain.Bytes(list.AsSpan());
}
