using System.Net;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>
/// By this the games of friends know each other again: a pair of keys, drawn once and kept (ECDSA on P-256). Each signs the fresh keys of the two with it, so
/// nobody in between can be both of them, and nobody can come in the name of another.
/// </summary>
public sealed class FarSelf
{
    private readonly ECDsa _key;
    internal byte[] Public { get; }
    internal string Print { get; }

    private FarSelf(ECDsa key)
    {
        _key = key;
        ECPoint q = key.ExportParameters(false).Q;
        Public = [.. q.X!, .. q.Y!];
        Print = PrintOf(Public);
    }

    public static FarSelf New() => new(ECDsa.Create(ECCurve.NamedCurves.nistP256));

    /// <summary>To be kept in a file of the player, and never shown.</summary>
    public string Kept => Convert.ToBase64String(_key.ExportPkcs8PrivateKey());

    public static FarSelf? From(string kept)
    {
        if (kept == "") return null;
        ECDsa key = ECDsa.Create();
        try { key.ImportPkcs8PrivateKey(Convert.FromBase64String(kept), out _); return key.KeySize == 256 ? new FarSelf(key) : null; }
        catch (Exception problem) when (problem is CryptographicException or FormatException) { key.Dispose(); return null; }
    }

    internal static string PrintOf(ReadOnlySpan<byte> key) => Convert.ToHexString(SHA256.HashData(key).AsSpan(0, PrintLength));
    internal const int PrintLength = 16, SignLength = 64;

    private static byte[] Said(ReadOnlySpan<byte> his, ReadOnlySpan<byte> mine) => [.. "Tidebreak Wars, that is me, 1"u8, .. his, .. mine];
    /// <param name="fresh">My key for this table.</param>
    /// <param name="other">The one of him to whom I say it.</param>
    internal byte[] Sign(ReadOnlySpan<byte> fresh, ReadOnlySpan<byte> other) { lock (_key) return _key.SignData(Said(fresh, other), HashAlgorithmName.SHA256); }

    internal static bool IsRight(ReadOnlySpan<byte> key, ReadOnlySpan<byte> fresh, ReadOnlySpan<byte> other, ReadOnlySpan<byte> sign)
    {
        try
        {
            using ECDsa his = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = key[..32].ToArray(), Y = key[32..].ToArray() } });
            return his.VerifyData(Said(fresh, other), sign, HashAlgorithmName.SHA256);
        }
        catch (Exception problem) when (problem is CryptographicException or PlatformNotSupportedException or ArgumentException) { return false; }
    }
}

/// <summary>Why somebody stands at the door.</summary>
public enum KnockKind : byte
{
    /// <summary>Somebody new.</summary>
    New,
    /// <summary>His name is one that I know, but his key is another one: a new computer, or somebody else.</summary>
    OtherKey,
    /// <summary>Somebody with the code does not get through to me. Another friend could pass his letters on, and then he sees the address of that friend.</summary>
    NoWay,
}

/// <summary>Somebody waits at the door, and the host says yes or no.</summary>
public readonly record struct FarKnock(ulong Id, string Name, KnockKind Kind);

/// <summary>A table with the typed code. Two can have the same one, and then the name of the host says which is the right one.</summary>
public readonly record struct FarTable(ulong Id, string Host, bool OtherKey);

/// <summary>Whom this game knows, whom the host has let in and whom not. One for the whole game: a no holds for the evening, and who was let in once is known for ever.</summary>
public sealed class FarGuests
{
    private const int MostKnown = 200, MostNo = 5;
    private readonly Lock _door = new();
    private readonly List<(string Print, string Name, bool LetIn)> _known = []; // the newest last
    private readonly HashSet<string> _evening = [], _no = [];
    private readonly HashSet<IPAddress> _noAt = [];
    private int _noes;

    /// <summary>After many times no the table takes only known friends, until the host opens it again.</summary>
    public bool OnlyKnown { get { lock (_door) return _noes >= MostNo; } }
    public void OpenAgain() { lock (_door) _noes = 0; }
    /// <summary>Grows when there is something to keep.</summary>
    public int Changes { get; private set; }

    /// <summary>For the file of the player: no address, and no key with which somebody could come in his name.</summary>
    public string[] Kept
    {
        get { lock (_door) return [.. _known.Select(k => $"{k.Print} {(k.LetIn ? "in" : "met")} {k.Name}")]; } // no text
        init
        {
            foreach (string line in value.TakeLast(MostKnown))
                if (line.Split(' ', 3) is [{ Length: 2 * FarSelf.PrintLength } print, "in" or "met", _] parts && print.All(char.IsAsciiHexDigitUpper)) _known.Add((print, parts[2], parts[1] == "in"));
        }
    }

    internal bool MayCome(string print) { lock (_door) return !_no.Contains(print) && (_evening.Contains(print) || _known.Any(k => k.LetIn && k.Print == print)); }
    /// <summary>He has sat at a table with me, but perhaps I have never let him in myself.</summary>
    internal bool HasMet(string print) { lock (_door) return !_no.Contains(print) && (_evening.Contains(print) || _known.Any(k => k.Print == print)); }
    internal bool IsRefused(string print, IPAddress? at) { lock (_door) return _no.Contains(print) || at != null && _noAt.Contains(at); }
    internal bool IsAnother(string name, string print) { lock (_door) return name != "" && _known.Any(k => k.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) && _known.All(k => k.Print != print); }

    /// <summary>For this evening he comes in without a question.</summary>
    internal void ForTonight(string print) { lock (_door) _evening.Add(print); }

    internal void Keep(string print, string name, bool letIn)
    {
        lock (_door)
        {
            _evening.Add(print);
            int at = _known.FindIndex(k => k.Print == print);
            if (at >= 0 && _known[at] is var old && old.Name == name && (old.LetIn || !letIn)) return;
            if (at >= 0) { letIn |= _known[at].LetIn; _known.RemoveAt(at); }
            _known.Add((print, name, letIn));
            if (_known.Count > MostKnown) _known.RemoveAt(0);
            Changes++;
        }
    }

    internal void No(string print, IPAddress? at, bool counts = true)
    {
        lock (_door)
        {
            if (print != "") { _no.Add(print); _evening.Remove(print); if (_known.RemoveAll(k => k.Print == print) > 0) Changes++; }
            if (at != null) _noAt.Add(at);
            if (counts) _noes++;
        }
    }
}
