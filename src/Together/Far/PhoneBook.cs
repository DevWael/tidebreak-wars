using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>
/// Looks up and writes down who belongs to a code, in the public network of the torrents (Mainline DHT, BEP 5, and BEP 32 for long addresses). It only asks: it says so
/// (BEP 43), so nobody puts it into his list, and it keeps nothing for others. It speaks through the socket of the match, so what is written down is the door that
/// the router has opened for the match itself.
/// </summary>
/// <remarks>A search goes from computer to computer, each time nearer to the name that is looked for. The eight nearest keep what stands under it. Afterwards
/// one of them in turn is asked every two seconds: nothing else is needed to see a friend come.</remarks>
internal sealed class PhoneBook(Action<IPEndPoint, byte[]> send, Action<IPEndPoint, IPEndPoint, byte[]> found, Action<string> note, FarSettings settings)
{
    private const int Beside = 4, Nearest = 8, MostAsked = 90, MostKnown = 400, AnswersIn = 1500, SlowAfter = 500, AsksEvery = 2000, SaysEvery = 12 * 60_000, LooksAnew = 6 * 60_000;

    private sealed class Node(IPEndPoint at)
    {
        public readonly IPEndPoint At = at;
        public byte[] Id = [];                                       // nobody knows that of the first ones
        public long AskedAt = -1, SaidAt = -1;
        public bool Answered, Dead;
        public byte[]? Token;
        public int Silent;
    }

    private sealed class Search(byte[] name, bool says, bool six, bool later = false)
    {
        public readonly byte[] Name = name;
        public readonly bool Says = says, Six = six, Later = later;
        public readonly List<Node> Nodes = [];                      // the nearest first
        public readonly HashSet<IPAddress> Known = [];              // one for each house: nobody can be all eight of them
        public int Asked, Turn;
        public long Began, DoneAt = -1, PolledAt;
        public bool Empty => Nodes.Count == 0;
    }

    /// <summary>So many addresses are read out of one answer. Under the name of a table stand a few, under that of open matches many.</summary>
    public int MostNamed { get; init; } = 20;
    private readonly byte[] _me = RandomNumberGenerator.GetBytes(20);
    private readonly List<Search> _all = [];
    private readonly Dictionary<uint, (Search? Search, Node Node, long At, bool Says)> _asked = [];
    private readonly ConcurrentQueue<IPEndPoint> _roots = new();
    private readonly List<IPEndPoint> _first = [];
    private readonly Dictionary<IPAddress, IPEndPoint> _good = [];
    private readonly Dictionary<IPEndPoint, IPEndPoint> _seen = []; // how each of them sees me
    private bool _rootsAsked, _told;
    private long _began = -1;

    public bool Runs => _all.Count > 0;
    /// <summary>A door that the router has opened on purpose: it is written down too.</summary>
    public int Door { get; set; }
    public int Letters { get; private set; }
    /// <summary>Somebody of the phone book has answered.</summary>
    public bool Answers { get; private set; }
    /// <summary>My name stands in it.</summary>
    public bool Written { get; private set; }
    public long Since(long now) => _began < 0 ? 0 : now - _began;
    /// <summary>Those who have answered: the next search begins with them.</summary>
    public IEnumerable<IPEndPoint> Good => _good.Values;
    /// <summary>My address as the others see it, the most frequent first. One alone may be a liar.</summary>
    public IEnumerable<IPEndPoint> Seen => _seen.Values.GroupBy(p => p).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).Select(g => g.Key);
    /// <summary>Everybody sees me at another door: the router opens a new one for each.</summary>
    public bool? EachAnotherDoor => _seen.Count(s => s.Key.AddressFamily == AddressFamily.InterNetwork) < 3 ? null : _seen.Where(s => s.Key.AddressFamily == AddressFamily.InterNetwork).Select(s => s.Value.Port).Distinct().Count() > 2;

    /// <summary>What was looked up has been found, or nobody knows it.</summary>
    public bool HasLooked => Runs && _all.Where(a => !a.Later && !a.Six).All(a => a.DoneAt >= 0);

    /// <summary>Writes me down under one name and looks who stands under the others.</summary>
    public void Begin(byte[][] says, byte[][] reads, bool six, long now)
    {
        if (Runs) return;
        _began = now;
        (Written, _told) = (false, false);
        foreach (bool way in six ? new[] { false, true } : [false])
        {
            foreach (byte[] name in reads) _all.Add(new Search(name, false, way) { Began = now });
            foreach (byte[] name in says) _all.Add(new Search(name, true, way) { Began = now });
        }
        if (!_rootsAsked) { _rootsAsked = true; Task roots = AskRoots(); settings.Works?.Invoke(roots); }
        note("the phone book is asked");
    }

    /// <summary>More names to look up, which are hardly ever needed: they are asked for less often.</summary>
    public void Also(byte[][] reads, long now) { foreach (bool six in _all.Select(a => a.Six).Distinct().ToArray()) foreach (byte[] name in reads) _all.Add(new Search(name, false, six, true) { Began = now }); }

    public void End() { if (Runs) note($"the phone book is closed after {Letters} letters"); _all.Clear(); _asked.Clear(); _began = -1; }

    /// <summary>The door to the outside is another one now: the old entry helps nobody.</summary>
    public void SayAgain() { foreach (Search one in _all) foreach (Node node in one.Nodes) node.SaidAt = -1; }

    private bool _greets;
    private int _greetings;
    private long _greetedAt = -100_000;

    /// <summary>Only asks a few of them how I look from outside. Nothing is looked up, and nothing written down.</summary>
    public void Greet(long now)
    {
        if (_greets || _greetings > 0) return;
        _greets = true;
        if (!_rootsAsked) { _rootsAsked = true; Task roots = AskRoots(); settings.Works?.Invoke(roots); }
        note("the phone book is asked how this computer looks from outside");
    }

    private async Task AskRoots()
    {
        foreach (IPEndPoint good in settings.Good) _roots.Enqueue(good);
        await Task.WhenAll(settings.Roots.Select(async root =>
        {
            int colon = root.LastIndexOf(':');
            if (colon < 0 || !int.TryParse(root[(colon + 1)..], out int port)) return;
            if (IPAddress.TryParse(root[..colon].Trim('[', ']'), out IPAddress? plain)) { _roots.Enqueue(new IPEndPoint(plain, port)); return; }
            try { foreach (IPAddress address in (await Dns.GetHostAddressesAsync(root[..colon]).ConfigureAwait(false)).Take(6)) _roots.Enqueue(new IPEndPoint(address, port)); }
            catch (Exception problem) when (problem is SocketException or ArgumentException) { }
        })).ConfigureAwait(false);
    }

    public void Look(long now)
    {
        if (!Runs && !_greets) return;
        while (_roots.TryDequeue(out IPEndPoint? root)) _first.Add(root);
        foreach ((uint key, var asked) in _asked.Where(a => now - a.Value.At > AnswersIn).ToArray())
        {
            _asked.Remove(key);
            if (++asked.Node.Silent >= (asked.Node.Answered ? 3 : 1)) { asked.Node.Dead = true; asked.Search?.Nodes.Remove(asked.Node); }
        }
        foreach (Search one in _all) Go(one, now);
        if (_greets && !Runs && _first.Count > 0 && now - _greetedAt > 1000)
        {
            foreach (IPEndPoint root in _first.Where(r => r.AddressFamily == AddressFamily.InterNetwork).Skip(3 * _greetings).Take(3).ToArray())
                send(root, Ben.Write(new (string, object)[] { ("a", new (string, object)[] { ("id", _me) }), ("q", "ping"), ("ro", 1), ("t", BitConverter.GetBytes(Number(null, new Node(root), false, now))), ("y", "q") }));
            (_greetedAt, _greets) = (now, _seen.Count == 0 && ++_greetings < 6);
        }
        if (!_told && !Answers && now - _began > 8000) { _told = true; note("nobody of the phone book answers"); }
    }

    private void Go(Search one, long now)
    {
        foreach (IPEndPoint root in _first) Learn(one, root, []);
        if (one.DoneAt < 0)
        {
            int waits = _asked.Values.Count(a => a.Search == one && now - a.At < SlowAfter);
            Node[] near = [.. one.Nodes.Take(Nearest)];
            foreach (Node next in near.Where(n => n.AskedAt < 0).Concat(one.Nodes.Where(n => n.AskedAt < 0 && n.Id.Length == 0)).ToArray())
            {
                if (waits >= Beside || one.Asked >= MostAsked) break;
                if (next.AskedAt >= 0) continue;
                (waits, one.Asked) = (waits + 1, one.Asked + 1);
                Ask(one, next, now);
            }
            // The entry is written as soon as the nearest ones are known. One who is slow holds nobody up for long.
            if (near.Length > 0 && near.All(n => n.Answered || now - n.AskedAt > SlowAfter && n.AskedAt >= 0) && near.Any(n => n.Answered) || one.Asked >= MostAsked && !_asked.Values.Any(a => a.Search == one))
            {
                (one.DoneAt, one.PolledAt) = (now, now);
            }
            else if (one.Nodes.Count == 0 && now - one.Began > 10_000) Anew(one, now); // the network was not there yet
        }
        if (one.DoneAt < 0) return;
        // Somebody nearer may have been slow, or those who seemed the nearest were not there at all: the search goes on until the eight nearest have answered.
        if (one.Asked < MostAsked && _asked.Values.Count(a => a.Search == one) < Beside && one.Nodes.Take(Nearest).FirstOrDefault(n => n.AskedAt < 0) is { } missing) { one.Asked++; Ask(one, missing, now); }
        Node[] keepers = [.. one.Nodes.Where(n => n.Answered).Take(Nearest)];
        if (one.Says)
        {
            for (int n = 0; n < keepers.Length; n++)
                if (keepers[n] is { Token: not null } keeper && (keeper.SaidAt < 0 || now - keeper.SaidAt > SaysEvery)) Say(one, keeper, n % 2 == 1 && Door > 0, now);
        }
        else if (keepers.Length > 0 && now - one.PolledAt >= (one.Later ? 4 * AsksEvery : AsksEvery)) { one.PolledAt = now; Ask(one, keepers[one.Turn++ % keepers.Length], now); }
        if (keepers.Length < 3 && now - one.DoneAt > 15_000 || now - one.DoneAt > LooksAnew) Anew(one, now);
    }

    private void Anew(Search one, long now)
    {
        Node[] old = [.. one.Nodes.Where(n => n.Answered)];
        one.Nodes.Clear();
        one.Known.Clear();
        (one.DoneAt, one.Began, one.Asked) = (-1, now, 0);
        foreach (Node node in old.Take(20)) { one.Known.Add(House(node.At.Address)); one.Nodes.Add(new Node(node.At) { Id = node.Id, SaidAt = node.SaidAt }); }
    }

    private void Learn(Search one, IPEndPoint at, byte[] id)
    {
        if (at.AddressFamily == AddressFamily.InterNetworkV6 != one.Six || one.Nodes.Count >= MostKnown || !settings.MayBeOutside(at) || !one.Known.Add(House(at.Address))) return;
        // Who has rented a street of addresses is still one: two of it are enough.
        if (!settings.Everywhere && id.Length > 0 && !one.Six && one.Nodes.Count(n => n.Id.Length > 0 && n.At.Address.GetAddressBytes().AsSpan(0, 3).SequenceEqual(at.Address.GetAddressBytes().AsSpan(0, 3))) >= 2) return;
        one.Nodes.Add(new Node(at) { Id = id });
        if (id.Length > 0) Sort(one);
    }

    // Whoever has one long address has many: half of it is the same.
    private static IPAddress House(IPAddress address) => address.AddressFamily == AddressFamily.InterNetwork ? address : new IPAddress([.. address.GetAddressBytes().AsSpan(0, 8), 0, 0, 0, 0, 0, 0, 0, 0]);

    private static void Sort(Search one) => one.Nodes.Sort((a, b) =>
    {
        if (a.Id.Length == 0 || b.Id.Length == 0) return b.Id.Length.CompareTo(a.Id.Length);
        for (int n = 0; n < 20; n++) if ((a.Id[n] ^ one.Name[n]).CompareTo(b.Id[n] ^ one.Name[n]) is not 0 and var way) return way;
        return 0;
    });

    private uint Number(Search? one, Node node, bool says, long now)
    {
        uint key;
        do key = BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)); while (_asked.ContainsKey(key));
        _asked[key] = (one, node, now, says);
        Letters++;
        return key;
    }

    private void Ask(Search one, Node node, long now)
    {
        node.AskedAt = now;
        byte[] key = BitConverter.GetBytes(Number(one, node, false, now));
        (string, object)[] about = one.Six ? [("id", _me), ("info_hash", one.Name), ("want", new object[] { "n6" })] : [("id", _me), ("info_hash", one.Name), ("want", _all.Any(a => a.Six) ? ["n4", "n6"] : new object[] { "n4" })];
        send(node.At, Ben.Write(new (string, object)[] { ("a", about), ("q", "get_peers"), ("ro", 1), ("t", key), ("y", "q") }));
    }

    private void Say(Search one, Node node, bool door, long now)
    {
        node.SaidAt = now;
        byte[] key = BitConverter.GetBytes(Number(one, node, true, now));
        // "implied_port": what counts is the door through which this letter comes, and nobody here knows its number.
        send(node.At, Ben.Write(new (string, object)[] { ("a", new (string, object)[] { ("id", _me), ("implied_port", door ? 0 : 1), ("info_hash", one.Name), ("port", door ? Door : settings.Port), ("token", node.Token!) }), ("q", "announce_peer"), ("ro", 1), ("t", key), ("y", "q") }));
    }

    /// <summary>A letter that begins like one of the phone book. Only answers to my own questions are read, from whom I have asked.</summary>
    public void Hear(ReadOnlySpan<byte> bytes, IPEndPoint from, long now)
    {
        if (_asked.Count == 0 || Ben.Read(bytes) is not { } letter || letter.GetValueOrDefault("t") is not byte[] { Length: 4 } key || !_asked.TryGetValue(BitConverter.ToUInt32(key), out var asked) || !asked.Node.At.Equals(from)) return;
        _asked.Remove(BitConverter.ToUInt32(key));
        if (letter.GetValueOrDefault("r") is not Dictionary<string, object> said) { asked.Node.Silent++; if (asked.Says) asked.Node.Token = null; return; }
        Node node = asked.Node;
        if (!Answers) { Answers = true; note($"the phone book answers after {now - _began} ms"); }
        if (letter.GetValueOrDefault("ip") is byte[] mine && Point(mine) is { } seen && _seen.Count < 200) _seen[from] = seen;
        node.Silent = 0;
        if (asked.Search is not { } one) return;
        if (asked.Says) { if (!Written) { Written = true; note($"my name stands in the phone book after {now - _began} ms and {Letters} letters"); } return; }
        if (said.GetValueOrDefault("id") is byte[] { Length: 20 } id && !id.AsSpan().SequenceEqual(node.Id)) { node.Id = id; Sort(one); }
        node.Answered = true;
        if (said.GetValueOrDefault("token") is byte[] { Length: < 100 } token) node.Token = token;
        if (_good.Count < 60) _good[from.Address] = from;
        foreach (Search other in _all)
        {
            // Everybody tells about his neighbours, and the other search is glad about the first of them too.
            if (other != one && other.DoneAt >= 0) continue;
            if (said.GetValueOrDefault(other.Six ? "nodes6" : "nodes") is not byte[] near) continue;
            int size = other.Six ? 38 : 26;
            for (int n = 0; n + size <= near.Length && n < 16 * size; n += size) if (Point(near.AsSpan(n + 20, size - 20)) is { } at) Learn(other, at, near[n..(n + 20)]);
        }
        if (!one.Says && said.GetValueOrDefault("values") is List<object> values)
            foreach (object value in values.Take(MostNamed)) if (value is byte[] there && Point(there) is { } at && settings.MayBeOutside(at)) found(at, from, one.Name);
    }

    private static IPEndPoint? Point(ReadOnlySpan<byte> bytes) => bytes.Length is 6 or 18 && (bytes[^2] << 8 | bytes[^1]) is > 0 and var port ? UdpCarrier.Plain(new IPEndPoint(new IPAddress(bytes[..^2]), port)) : null;
}
