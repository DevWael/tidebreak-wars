using System.Buffers.Binary;
using System.Net;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>An open match, as its host tells it to whoever looks for one. All of it is written by a stranger: docs/open-matches.md.</summary>
/// <param name="Secret">What opens the door of this match. Everybody gets it who asks.</param>
/// <param name="Map">The title of the coast, or nothing when this game does not know it.</param>
/// <param name="Free">So many armies that a computer leads can be taken.</param>
/// <param name="Minutes">So long it runs, or -1 at the table.</param>
/// <param name="Watch">Whoever wants no army may look on.</param>
public sealed record OpenCard(byte[] Secret, string Host, string Map, int People, int Computers, int Free, int Minutes, bool Watch)
{
    public bool Runs => Minutes >= 0;
    public bool IsFull => Free == 0 && !(Watch && Runs);
}

/// <summary>The names under which open matches stand in the phone book, and the three letters that are written about them.</summary>
/// <remarks>All three are locked with a key that everybody has who has the same game: it keeps out whoever throws nonsense, and no secret. A question is as long as its
/// answer, so a host cannot be used against somebody else. Whoever asks with a wrong sender makes the host send him one letter and no more.</remarks>
internal sealed class OpenLetter : IDisposable
{
    public const byte Mark = 0xE3;
    /// <summary>So many names there are for the matches of a day: one place of the phone book holds only some of them.</summary>
    public const int Names = 4;
    public const int SecretLength = 32;
    internal const int Plain = 216;
    public const int Length = 1 + 12 + Plain + FarLock.TagLength, CallLength = 1 + 12 + 1 + FarLock.TagLength;
    private const int MostMap = 60;
    public enum Kind : byte { Call, Question, Card }

    private readonly byte[] _root;
    private readonly AesGcm _key;

    /// <param name="rules">As <see cref="Pack.Rules"/>: other versions stand under other names and have another key.</param>
    public OpenLetter(ulong rules)
    {
        _root = HKDF.Extract(HashAlgorithmName.SHA256, BitConverter.GetBytes(rules), "Tidebreak Wars, open matches, 1"u8.ToArray());
        _key = new AesGcm(FarKeys.From(_root, "letters", 32), FarLock.TagLength);
    }

    public void Dispose() => _key.Dispose();

    /// <summary>The hosts of a day stand under one of these, and whoever looks for a match under the other one.</summary>
    public FarNames NamesOf(int day, int which) => new(FarKeys.From(_root, $"day {day}, {which}", 32)); // no text

    internal byte[] Seal(ReadOnlySpan<byte> plain)
    {
        var letter = new byte[1 + 12 + plain.Length + FarLock.TagLength];
        letter[0] = Mark;
        RandomNumberGenerator.Fill(letter.AsSpan(1, 12));
        _key.Encrypt(letter.AsSpan(1, 12), plain, letter.AsSpan(13, plain.Length), letter.AsSpan(13 + plain.Length), letter.AsSpan(0, 1));
        return letter;
    }

    /// <summary>What is in a letter, or nothing. The first byte is its kind.</summary>
    public byte[]? Open(ReadOnlySpan<byte> letter)
    {
        if (letter.Length is not (Length or CallLength) || letter[0] != Mark) return null;
        var plain = new byte[letter.Length - 13 - FarLock.TagLength];
        try { _key.Decrypt(letter.Slice(1, 12), letter.Slice(13, plain.Length), letter[^FarLock.TagLength..], plain, letter[..1]); }
        catch (CryptographicException) { return null; }
        return plain[0] <= (byte)Kind.Card && plain[0] == (byte)Kind.Call == (plain.Length == 1) ? plain : null;
    }

    /// <summary>The host sends it to whoever looks: the letter itself opens his router for the question.</summary>
    public byte[] Call() => Seal([(byte)Kind.Call]);

    public byte[] Question(ulong token)
    {
        var plain = new byte[Plain];
        plain[0] = (byte)Kind.Question;
        BinaryPrimitives.WriteUInt64LittleEndian(plain.AsSpan(1), token);
        return Seal(plain);
    }

    public static ulong TokenOf(ReadOnlySpan<byte> plain) => BinaryPrimitives.ReadUInt64LittleEndian(plain[1..]);

    public byte[] Answer(ulong token, OpenCard card)
    {
        Parcel parcel = new Parcel().Byte((byte)Kind.Card).Long(token).Raw(card.Secret).Text(card.Host).Text(card.Map).Num(card.People).Num(card.Computers).Num(card.Free).Num(card.Minutes).Yes(card.Watch);
        var plain = new byte[Plain];
        if (parcel.Length <= Plain) parcel.Written.CopyTo(plain);
        return Seal(plain);
    }

    /// <summary>A card with a limit for everything, or an error when it is none.</summary>
    public static OpenCard Read(ReadOnlySpan<byte> plain)
    {
        var from = new Unpacking(plain[9..]);
        var card = new OpenCard(from.Raw(SecretLength).ToArray(), from.Text(Post.MostName), from.Text(MostMap), from.Num(1, 8), from.Num(0, 8), from.Num(0, 8), from.Num(-1, 100_000), from.Yes());
        return card.People + card.Computers > 8 || card.Free > 8 ? throw new BadParcelException("More than eight play there") : card with { Map = Rules.MapFile.Knows(card.Map) && !NewCoast.OwnCoast.IsTitle(card.Map) ? card.Map : "" };
    }

    /// <summary>All who share an address, or half of a long one, count as one.</summary>
    public static IPAddress HouseOf(IPAddress at) => at.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? at : new IPAddress([.. at.GetAddressBytes().AsSpan(0, 8), 0, 0, 0, 0, 0, 0, 0, 0]);
}

/// <summary>So much may be done in a while, and no more. What was not used is kept up to a limit.</summary>
internal struct Measure(double perSecond, double most)
{
    private readonly double _perSecond = perSecond, _most = most;
    private double _has = most;
    private long _at = long.MinValue;
    public bool Take(long now, double much = 1)
    {
        Fill(now);
        if (_has < much) return false;
        _has -= much;
        return true;
    }
    /// <summary>As <see cref="Take"/>, but whatever is there is enough for a large thing: the debt is paid later.</summary>
    public bool Owe(long now, double much)
    {
        Fill(now);
        if (_has <= 0) return false;
        _has -= much;
        return true;
    }
    private void Fill(long now)
    {
        if (_at != long.MinValue && now > _at) _has = Math.Min(_most, _has + (now - _at) * _perSecond / 1000);
        _at = now;
    }
}
