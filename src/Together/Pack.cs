using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>Makes a state small for its way, and tells whether two games have the same rules.</summary>
public static class Pack
{
    public static byte[] Small(byte[] bytes)
    {
        using var small = new MemoryStream();
        small.Write(BitConverter.GetBytes(bytes.Length));
        using (var zip = new DeflateStream(small, CompressionLevel.Fastest, true)) zip.Write(bytes);
        return small.ToArray();
    }

    public static byte[] Large(ReadOnlySpan<byte> small)
    {
        int length = small.Length < 4 ? -1 : BitConverter.ToInt32(small);
        if (length < 0 || length > Post.MostState || length / 1100 > small.Length) throw new BadParcelException("The state has a wrong size");
        try
        {
            var bytes = new byte[length];
            using var zip = new DeflateStream(new MemoryStream(small[4..].ToArray()), CompressionMode.Decompress);
            zip.ReadExactly(bytes);
            return zip.ReadByte() < 0 ? bytes : throw new BadParcelException("The state has a wrong size");
        }
        catch (Exception problem) when (problem is InvalidDataException or EndOfStreamException) { throw new BadParcelException("The state is damaged"); }
    }

    private static ulong? _rules;
    /// <summary>
    /// The same number means the same rules: it is made from the code of the rules, of the coasts, of the war for the coast and of the saves, and from all data. The
    /// number of the build does not do, because the game for a Mac and that for Windows may be built one after the other.
    /// </summary>
    public static ulong Rules => _rules ??= PrintOf(typeof(Match).Assembly, typeof(NewCoast.Coast).Assembly, typeof(Saves.MatchState).Assembly, typeof(Conquest.War).Assembly, typeof(Pack).Assembly);

    private static ulong PrintOf(params Assembly[] all)
    {
        using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        const BindingFlags every = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (Assembly assembly in all)
        {
            foreach (Type type in assembly.GetTypes().OrderBy(t => t.MetadataToken))
            {
                sum.AppendData(Encoding.UTF8.GetBytes(type.FullName ?? type.Name));
                foreach (MethodBase method in type.GetMethods(every).Cast<MethodBase>().Concat(type.GetConstructors(every)).OrderBy(m => m.MetadataToken))
                {
                    sum.AppendData(Encoding.UTF8.GetBytes(method.Name));
                    if (method.GetMethodBody()?.GetILAsByteArray() is { } code) sum.AppendData(code);
                }
            }
            foreach (string name in assembly.GetManifestResourceNames().Order(StringComparer.Ordinal))
            {
                using Stream data = assembly.GetManifestResourceStream(name)!;
                sum.AppendData(Encoding.UTF8.GetBytes(name));
                sum.AppendData(SHA256.HashData(data));
            }
        }
        return BitConverter.ToUInt64(sum.GetHashAndReset());
    }
}
