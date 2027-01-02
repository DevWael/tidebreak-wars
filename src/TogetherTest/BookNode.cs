using System.Net;
using System.Security.Cryptography;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>One of those who keep the phone book, as small as it can be: for the tests, which do not trouble the real ones. It follows BEP 5 and says how it sees who asks (BEP 42).</summary>
public sealed class BookNode(int seed)
{
    public byte[] Id { get; } = SHA1.HashData(BitConverter.GetBytes(seed));
    private readonly List<(byte[] Id, IPEndPoint At)> _knows = [];
    private readonly Dictionary<string, HashSet<IPEndPoint>> _kept = [];
    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(8);
    private readonly Random _dice = new(seed);
    /// <summary>As the real ones do: each keeps only so many under a name, and tells some of them.</summary>
    public const int MostKept = 500, MostTold = 50;
    /// <summary>He names these too, whatever he is asked for: nobody lives there.</summary>
    public List<IPEndPoint> Lies { get; } = [];
    public int Asked { get; private set; }
    public int Written { get; private set; }

    public void Knows(BookNode other, IPEndPoint at) { if (other != this) _knows.Add((other.Id, at)); }

    public byte[]? Answer(byte[] letter, IPEndPoint from)
    {
        if (Ben.Read(letter) is not { } question || question.GetValueOrDefault("t") is not byte[] key || question.GetValueOrDefault("a") is not Dictionary<string, object> with || question.GetValueOrDefault("q") is not byte[] q) return null;
        Asked++;
        byte[] token = SHA256.HashData([.. _secret, .. from.Address.GetAddressBytes()])[..6];
        (string, object)[]? answer = null;
        switch (System.Text.Encoding.ASCII.GetString(q))
        {
            case "ping": answer = [("id", Id)]; break;
            case "get_peers" when with.GetValueOrDefault("info_hash") is byte[] { Length: 20 } name:
                byte[] near = [.. _knows.Where(k => k.At.Address.GetAddressBytes().Length == from.Address.GetAddressBytes().Length).OrderBy(k => k.Id, Comparer<byte[]>.Create((a, b) => { for (int n = 0; n < 20; n++) if ((a[n] ^ name[n]) != (b[n] ^ name[n])) return (a[n] ^ name[n]).CompareTo(b[n] ^ name[n]); return 0; })).Take(8).SelectMany(k => (byte[])[.. k.Id, .. Small(k.At)])];
                object[] kept = [.. Some(_kept.GetValueOrDefault(Convert.ToHexString(name), [])).Concat(Lies.Where(l => l.AddressFamily == from.AddressFamily)).Select(p => (object)Small(p))];
                answer = [("id", Id), (from.Address.GetAddressBytes().Length == 4 ? "nodes" : "nodes6", near), ("token", token)];
                if (kept.Length > 0) answer = [.. answer, ("values", kept)];
                break;
            case "announce_peer" when with.GetValueOrDefault("info_hash") is byte[] { Length: 20 } name && with.GetValueOrDefault("token") is byte[] told && told.AsSpan().SequenceEqual(token):
                Written++;
                string at = Convert.ToHexString(name);
                if (!_kept.TryGetValue(at, out var list)) _kept[at] = list = [];
                if (list.Count >= MostKept) list.Remove(list.First());
                list.Add(with.GetValueOrDefault("implied_port") is 1L ? from : new IPEndPoint(from.Address, (int)(long)with["port"]));
                answer = [("id", Id)];
                break;
        }
        return answer == null ? null : Ben.Write(new (string, object)[] { ("ip", Small(from)), ("r", answer), ("t", key), ("y", "r") });
    }

    private IEnumerable<IPEndPoint> Some(HashSet<IPEndPoint> all) { if (all.Count <= MostTold) return all; IPEndPoint[] some = [.. all]; _dice.Shuffle(some); return some.Take(MostTold); }

    private static byte[] Small(IPEndPoint at) => [.. at.Address.GetAddressBytes(), (byte)(at.Port >> 8), (byte)at.Port];

    /// <summary>A phone book of so many in a town. Each knows only some of the others.</summary>
    public static (string[] Roots, BookNode[] All) In(Town town, int count = 24, int seed = 1)
    {
        // Short and long addresses have a book each.
        (string[] Roots, BookNode[] All) four = In(town, count, seed, false), six = In(town, count, seed + 500, true);
        return ([.. four.Roots, .. six.Roots], [.. four.All, .. six.All]);
    }

    private static (string[] Roots, BookNode[] All) In(Town town, int count, int seed, bool long6)
    {
        var dice = new Random(seed);
        BookNode[] all = [.. Enumerable.Range(seed * 1000, count).Select(n => new BookNode(n))];
        IPEndPoint[] at = [.. all.Select(n => town.Stand(n.Answer, long6))];
        for (int n = 0; n < count; n++)
        {
            for (int m = 1; m <= 3; m++) all[n].Knows(all[(n + m) % count], at[(n + m) % count]);
            for (int m = 0; m < 8; m++) { int other = dice.Next(count); all[n].Knows(all[other], at[other]); }
        }
        return ([.. at.Take(2).Select(a => a.ToString())], all);
    }
}
