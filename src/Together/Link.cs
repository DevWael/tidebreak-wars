using System.Net;

namespace TidebreakWars.Together;

/// <summary>Messages between two members of a match, whole and in order.</summary>
public abstract class Pipe
{
    public abstract void Send(ReadOnlySpan<byte> message);
    /// <summary>The next message, or null.</summary>
    public abstract byte[]? Read();
    /// <summary>Milliseconds there and back.</summary>
    public virtual int Trip => 0;
    /// <summary>Milliseconds since something was heard.</summary>
    public virtual long Silence(long now) => 0;
    public void Send(Parcel parcel) => Send(parcel.Written);

    /// <summary>The two ends of a pipe inside one program: the one who opened the match plays in it like all others.</summary>
    public static (Pipe, Pipe) Inside()
    {
        Queue<byte[]> there = [], back = [];
        return (new Short(there, back), new Short(back, there));
    }

    private sealed class Short(Queue<byte[]> to, Queue<byte[]> from) : Pipe
    {
        public override void Send(ReadOnlySpan<byte> message) => to.Enqueue(message.ToArray());
        public override byte[]? Read() => from.TryDequeue(out byte[]? next) ? next : null;
    }
}

/// <summary>
/// Makes a sure way out of letters that may be lost. A message is cut into numbered pieces. What the other end has not
/// confirmed yet goes into every new letter as long as it is small, so a lost order comes with the next letter and nobody
/// waits for it. Large things, such as the state of a match, are sent as quickly as the network carries them.
/// </summary>
/// <remarks>A letter: the mark, the kind, the number that the receiver has chosen for this link, the number of the letter, what was heard, the pieces.</remarks>
public sealed class Link(ICarrier carrier, IPEndPoint there, ulong mine, ulong theirs) : Pipe
{
    public const int MostLetter = 1200, MostPiece = 1024, Window = 512;
    private const int MostTogether = 500, Keep = 250; // bytes of old pieces in a new letter; milliseconds between two signs of life
    internal static ReadOnlySpan<byte> Mark => "TBW1"u8;

    private sealed class Piece { public byte[] Bytes = null!; public bool Last; public long SentAt = -1; public bool Got; }

    /// <summary>Where the other end is. It may move: a laptop changes from one network to another.</summary>
    public IPEndPoint There { get; private set; } = there;
    /// <summary>The number that letters to me have to carry. Nobody can guess it.</summary>
    public ulong Mine => mine;
    public ulong Theirs => theirs;
    /// <summary>The longest message that is accepted. It grows only when a large one is awaited.</summary>
    public int MostMessage { get; set; } = 1 << 16;
    /// <summary>So many messages may wait to be read.</summary>
    public int MostUnread { get; set; } = int.MaxValue;
    /// <summary>Large things to several people share this, or null for as much as the network carries.</summary>
    public Share? Share { get; set; }
    /// <summary>The other end has sent more than it may. Nothing is heard of it any more.</summary>
    public bool Broken { get; private set; }
    /// <summary>Since when nobody reads it, or -1.</summary>
    internal long IdleSince { get; set; } = -1;

    private readonly List<Piece> _out = [];             // from _confirmed on
    private int _confirmed, _wanted;                    // the first piece that they have not confirmed, and the first that I miss
    private readonly Dictionary<int, (byte[] Bytes, bool Last)> _early = [];
    private readonly Queue<byte[]> _whole = [];
    private readonly List<byte[]> _half = [];
    private int _halfLength;
    private int _letter, _heardLetter = -1, _pace = 32;
    private long _heardLetterAt, _heard = long.MinValue, _sent = long.MinValue, _slowed = long.MinValue;
    private readonly long[] _sentAt = new long[256];    // when the letters left, by their number
    private bool _owes;
    private double _trip = 100, _wobble = 50;
    private bool _measured;
    private readonly Parcel _parcel = new();

    public override int Trip => _measured ? (int)Math.Ceiling(_trip) : 0;
    public long BytesSent { get; private set; }
    public long BytesHeard { get; private set; }
    public int Waiting => _out.Count;
    /// <summary>Somebody was there just now.</summary>
    public void Met(long now) => _heard = now;
    public override long Silence(long now) => _heard == long.MinValue ? 0 : now - _heard;
    private double Late => Math.Clamp(_trip + 4 * _wobble + 20, 60, 2000);

    public override void Send(ReadOnlySpan<byte> message)
    {
        do
        {
            int length = Math.Min(MostPiece, message.Length);
            _out.Add(new Piece { Bytes = message[..length].ToArray(), Last = length == message.Length });
            message = message[length..];
        } while (message.Length > 0);
    }

    public override byte[]? Read() => _whole.TryDequeue(out byte[]? next) ? next : null;

    /// <summary>A letter for this link. Its mark, kind and number were looked at already.</summary>
    public void Hear(Unpacking letter, int length, IPEndPoint from, long now)
    {
        if (Broken) return;
        int number = letter.Num(0), last = letter.Num(-1), held = letter.Num(0), confirmed = letter.Num(0, _confirmed + _out.Count);
        (_heard, BytesHeard) = (now, BytesHeard + length);
        if (number > _heardLetter) (_heardLetter, _heardLetterAt, There) = (number, now, from);
        if (last >= 0 && last < _letter && last >= _letter - _sentAt.Length)
        {
            double trip = Math.Clamp(now - _sentAt[last & 255] - held, 0, 5000);
            if (!_measured) (_trip, _wobble, _measured) = (trip, trip / 2, true);
            else (_wobble, _trip) = (_wobble + (Math.Abs(trip - _trip) - _wobble) / 16, _trip + (trip - _trip) / 8);
        }
        if (confirmed > _confirmed)
        {
            int count = confirmed - _confirmed;
            _pace = Math.Min(Window / 2, _pace + count);
            _out.RemoveRange(0, count);
            _confirmed = confirmed;
        }
        for (int words = letter.Num(0, Window / 64), w = 0; w < words; w++)
        {
            ulong got = letter.Long();
            for (int bit = 0; bit < 64; bit++) if ((got >> bit & 1) != 0 && confirmed + 1 + w * 64 + bit - _confirmed is >= 0 and var n && n < _out.Count) _out[n].Got = true;
        }
        // Pieces behind it have arrived and this one has not: it is lost, and nobody waits any longer for its confirmation.
        int seen = _out.Count - 1;
        while (seen >= 0 && !_out[seen].Got) seen--;
        for (int n = 0; n < seen; n++) if (!_out[n].Got && _out[n].SentAt >= 0 && now - _out[n].SentAt > _trip) _out[n].SentAt = -1;
        while (letter.Left > 0)
        {
            int piece = letter.Num(0);
            bool end = letter.Yes();
            ReadOnlySpan<byte> bytes = letter.Bytes(MostPiece);
            _owes = true;
            if (piece >= _wanted && piece < _wanted + Window && !_early.ContainsKey(piece)) _early.Add(piece, (bytes.ToArray(), end));
        }
        while (_early.Remove(_wanted, out var next))
        {
            _wanted++;
            _half.Add(next.Bytes);
            if ((_halfLength += next.Bytes.Length) > MostMessage || _whole.Count >= MostUnread) { Break(); throw new BadParcelException("More than anybody may send"); }
            if (!next.Last) continue;
            _whole.Enqueue(_half.Count == 1 ? _half[0] : [.. _half.SelectMany(b => b)]);
            _half.Clear();
            _halfLength = 0;
        }
    }

    private void Break()
    {
        Broken = true;
        _early.Clear();
        _whole.Clear();
        _half.Clear();
        _out.Clear();
    }

    /// <summary>Sends what has to leave now. To be called often.</summary>
    public void Flush(long now)
    {
        if (Broken) return;
        // Pieces that nobody has sent yet, and those that are late.
        int most = Math.Min(_out.Count, _pace), at = 0;
        bool late = false;
        for (int letters = 0; letters < 64; letters++)
        {
            while (at < most && !Due(_out[at])) at++;
            if (at == most || Share != null && _out.Count > 12 && !Share.Takes(now, MostLetter)) break;
            late |= _out[at].SentAt >= 0;
            Begin(now);
            // The old ones first, when all of them are small: then a lost letter costs nothing.
            if (letters == 0) for (int n = 0, old = _out.Take(at).Sum(p => p.Got ? 0 : p.Bytes.Length + 6); n < at && old <= MostTogether; n++) if (!_out[n].Got) Put(n);
            do { if (Due(_out[at])) Put(at); at++; } while (at < most && (!Due(_out[at]) || _parcel.Length + _out[at].Bytes.Length + 12 <= MostLetter));
            Leave(now);
        }
        if (late && now - _slowed > 2 * Late && _out.Count > 16) (_pace, _slowed) = (Math.Max(8, _pace * 2 / 3), now);
        if ((_owes && now - _sent >= 20) || now - _sent >= Keep || _sent == long.MinValue) { Begin(now); Leave(now); }

        bool Due(Piece piece) => !piece.Got && (piece.SentAt < 0 || now - piece.SentAt > Late);
        void Put(int n)
        {
            Piece piece = _out[n];
            if (_parcel.Length + piece.Bytes.Length + 12 > MostLetter) return;
            _parcel.Num(_confirmed + n).Yes(piece.Last).Bytes(piece.Bytes);
            piece.SentAt = now;
        }
    }

    /// <summary>The last word, outside of the row: a large thing may still be on its way, and the word behind it would never arrive.</summary>
    public void Farewell() { for (int n = 0; n < 3; n++) carrier.Send(There, new Parcel().Raw(Mark).Byte((byte)Letter.Farewell).Long(theirs).Written); }

    private void Begin(long now)
    {
        _parcel.Clear();
        _parcel.Raw(Mark).Byte((byte)Letter.Data).Long(theirs).Num(_letter).Num(_heardLetter).Num((int)Math.Min(100_000, _heardLetter < 0 ? 0 : now - _heardLetterAt)).Num(_wanted);
        int words = _early.Count == 0 ? 0 : (_early.Keys.Max() - _wanted - 1) / 64 + 1;
        _parcel.Num(words);
        for (int w = 0; w < words; w++)
        {
            ulong got = 0;
            for (int bit = 0; bit < 64; bit++) if (_early.ContainsKey(_wanted + 1 + w * 64 + bit)) got |= 1UL << bit;
            _parcel.Long(got);
        }
    }

    private void Leave(long now)
    {
        _sentAt[_letter++ & 255] = now;
        carrier.Send(There, _parcel.Written);
        (_sent, _owes, BytesSent) = (now, false, BytesSent + _parcel.Length);
    }
}

/// <summary>So many bytes in a second, for all together who use the same one.</summary>
public sealed class Share(int perSecond)
{
    private Measure _left = new(perSecond, perSecond / 8);
    public bool Takes(long now, int bytes) => _left.Take(now, bytes);
}

/// <summary>The kinds of letters.</summary>
public enum Letter : byte { Hello, Welcome, No, Data, Farewell, Where, Here }
