using System.Buffers.Binary;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>
/// The key of this computer for one table: drawn anew each time (ECDH on P-256), so that whoever learns a code later cannot read what was said before, and
/// no friend can speak in the name of another. Everything here is from .NET: ECDH, HKDF and AES-GCM.
/// </summary>
internal sealed class FarLock : IDisposable
{
    public const int PublicLength = 64, TagLength = 16;
    private readonly ECDiffieHellman _own = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    public byte[] Public { get; }
    public ulong Id { get; }

    public FarLock()
    {
        ECPoint q = _own.ExportParameters(false).Q;
        Public = [.. q.X!, .. q.Y!];
        Id = IdOf(Public);
    }

    public static ulong IdOf(ReadOnlySpan<byte> key) => BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(key));

    /// <summary>The two keys between me and somebody else: for my letters and for his. Null when his is none.</summary>
    public (AesGcm Out, AesGcm In)? With(ReadOnlySpan<byte> theirs)
    {
        try
        {
            using var other = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = theirs[..32].ToArray(), Y = theirs[32..].ToArray() } });
            byte[] shared = _own.DeriveKeyFromHash(other.PublicKey, HashAlgorithmName.SHA256), root = HKDF.Extract(HashAlgorithmName.SHA256, shared, "Tidebreak Wars, two friends, 2"u8.ToArray());
            return (new AesGcm(HKDF.Expand(HashAlgorithmName.SHA256, root, 32, [.. Public, .. theirs]), TagLength), new AesGcm(HKDF.Expand(HashAlgorithmName.SHA256, root, 32, [.. theirs, .. Public]), TagLength));
        }
        catch (Exception problem) when (problem is CryptographicException or PlatformNotSupportedException or ArgumentException) { return null; }
    }

    public void Dispose() => _own.Dispose();
}

/// <summary>Which letters of somebody have come already: none is heard twice, whoever sends it again.</summary>
internal struct Heard()
{
    private const int Words = 16;                                   // so many times 64 letters may overtake each other
    private readonly ulong[] _bits = new ulong[Words];
    private ulong _top;                                             // the first number that has not come yet

    public readonly bool Knows(ulong number) => number < _top && (_top - number > (Words - 1) * 64 || (_bits[number / 64 % Words] >> (int)(number % 64) & 1) != 0);

    public void Add(ulong number)
    {
        if (number >= _top)
        {
            ulong from = _top == 0 ? 0 : (_top - 1) / 64 + 1, to = number / 64;
            if (to >= from + Words) Array.Clear(_bits); else for (ulong w = from; w <= to; w++) _bits[w % Words] = 0;
            _top = number + 1;
        }
        _bits[number / 64 % Words] |= 1UL << (int)(number % 64);
    }
}
