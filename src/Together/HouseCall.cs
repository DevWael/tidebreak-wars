using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>A match in the same house, as its host tells it.</summary>
/// <param name="At">Where to knock.</param>
/// <param name="Id">Drawn by chance for each match, so that one that is heard on two ways stands in the list once.</param>
/// <param name="People">Who is there, and how many persons it has room for.</param>
/// <param name="Rules">As <see cref="Pack.Rules"/>.</param>
/// <param name="Runs">It has begun already.</param>
/// <param name="Mine">I was in it, and can come back.</param>
/// <param name="Coded">Its host tells the code to whoever wants to come in: <see cref="HouseCall.AskCode"/>.</param>
public sealed record Invitation(IPEndPoint At, ulong Id, string Host, string Map, int People, int Places, ulong Rules, string Version, bool Runs, bool Mine, bool Coded = false);

/// <summary>
/// How matches in the same house find each other. Who looks for one calls into the house, and who has one open answers.
/// Nobody listens who has no match open, and nobody answers to a call from outside the house.
/// </summary>
public static class HouseCall
{
    /// <summary>All call here, whatever port the match itself has.</summary>
    public const int Port = 47815;
    /// <summary>In the place of the map: a war for the coast, and behind it the round.</summary>
    public const string Coast = "coast/"; // no map has such a name
    internal const int MostLetter = 512, MostVersion = 40, MostMap = 60;
    internal static ReadOnlySpan<byte> Mark => "TBWH"u8;
    internal enum Kind : byte { Question, Answer, WithCode, ThatIsMe, AskCode, Code }

    /// <summary>Tells a host that I was in his match, without telling anybody else who I am: with another number each time it looks different.</summary>
    internal static ulong Sign(ulong print, ulong question)
    {
        Span<byte> both = stackalloc byte[16];
        BitConverter.TryWriteBytes(both, print);
        BitConverter.TryWriteBytes(both[8..], question);
        return BitConverter.ToUInt64(SHA256.HashData(both));
    }

    internal static ulong Draw() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));

    internal static Socket Open(int port, bool share)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            if (share) socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); // two matches on one computer both hear the call
            (socket.EnableBroadcast, socket.Blocking) = (true, false);
            socket.Bind(new IPEndPoint(IPAddress.Any, port));
            return socket;
        }
        catch { socket.Dispose(); throw; }
    }

    internal static int Receive(Socket socket, byte[] into, out IPEndPoint from)
    {
        EndPoint who = new IPEndPoint(IPAddress.Any, 0);
        for (int n = 0; n < 16; n++)
            try
            {
                if (!socket.Poll(0, SelectMode.SelectRead)) break; // Available is 0 for an empty letter too, and that would block the door for ever
                int length = socket.ReceiveFrom(into, SocketFlags.None, ref who);
                from = (IPEndPoint)who;
                return length;
            }
            catch (SocketException) { } // too long, or an earlier letter found nobody
        from = null!;
        return -1;
    }

    internal static void Send(Socket socket, IPEndPoint to, Parcel parcel)
    {
        try { socket.SendTo(parcel.Written, SocketFlags.None, to); }
        catch (SocketException) { } // this way is closed. There are others
    }

    /// <summary>An address that only a house has: nobody on the internet can send from one.</summary>
    public static bool IsOfHouse(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        byte[] a = address.GetAddressBytes();
        return a.Length == 4 && (a[0] == 10 || a[0] == 172 && a[1] is >= 16 and < 32 || a[0] == 192 && a[1] == 168 || a[0] == 169 && a[1] == 254);
    }

    private static IEnumerable<(UnicastIPAddressInformation Address, bool Leads)> Ways()
    {
        NetworkInterface[] all;
        try { all = NetworkInterface.GetAllNetworkInterfaces(); } catch (NetworkInformationException) { yield break; }
        foreach (NetworkInterface one in all)
        {
            if (one.OperationalStatus != OperationalStatus.Up || one.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            IPInterfaceProperties has;
            try { has = one.GetIPProperties(); } catch (NetworkInformationException) { continue; }
            bool leads = false;
            try { leads = has.GatewayAddresses.Any(g => !g.Address.Equals(IPAddress.Any)); } catch (PlatformNotSupportedException) { }
            foreach (UnicastIPAddressInformation address in has.UnicastAddresses) if (address.Address.AddressFamily == AddressFamily.InterNetwork) yield return (address, leads);
        }
    }

    /// <summary>The address of this computer in the house, or null without a network: what a host tells his friends.</summary>
    public static IPAddress? Own() => Ways().OrderBy(w => w.Leads ? 0 : 1).ThenBy(w => IsOfHouse(w.Address.Address) && w.Address.Address.GetAddressBytes()[0] != 169 ? 0 : 1).FirstOrDefault().Address?.Address;

    /// <summary>
    /// Somebody at a cable or a radio of this computer itself. That an address looks like one of a house is not enough: behind a provider who shares one address, strangers
    /// have such addresses too, and a door that the router has opened lets them come. A private network between friends (100.64, one address for each) counts as the house.
    /// </summary>
    public static bool IsBeside(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        byte[] a = address.GetAddressBytes();
        foreach ((byte[] own, byte[] mask) in Here().Nets)
        {
            if (own[0] == 100 && own[1] is >= 64 and < 128) { if (mask.All(m => m == 255) && a[0] == 100 && a[1] is >= 64 and < 128) return true; continue; }
            if (mask[0] != 0 && IsOfHouse(address) && Enumerable.Range(0, 4).All(n => (own[n] & mask[n]) == (a[n] & mask[n]))) return true;
        }
        return false;
    }

    private sealed record Place(IPAddress[] Own, (byte[] Own, byte[] Mask)[] Nets);
    private static Place? _here;
    private static long _hereAt;
    private static Task? _looks;

    // To ask the system for its networks can take longer than a picture, so it is asked beside the game, every five seconds at most.
    private static Place Here()
    {
        if (_here == null) { (_hereAt, _here) = (Environment.TickCount64, Ask()); return _here; }
        if (Environment.TickCount64 - Volatile.Read(ref _hereAt) > 5000 && _looks is null or { IsCompleted: true })
        {
            Volatile.Write(ref _hereAt, Environment.TickCount64);
            _looks = Task.Run(() => Volatile.Write(ref _here, Ask()));
            FarSettings.Usual.Works?.Invoke(_looks);
        }
        return _here;

        static Place Ask()
        {
            try { return new Place([.. AllOwn()], [.. Ways().Select(w => { try { return (w.Address.Address.GetAddressBytes(), w.Address.IPv4Mask.GetAddressBytes()); } catch (PlatformNotSupportedException) { return ([0, 0, 0, 0], [0, 0, 0, 0]); } })]); }
            catch (NetworkInformationException) { return new Place([], []); }
        }
    }

    /// <summary>The addresses of this computer, as they were a moment ago.</summary>
    internal static IPAddress[] OwnNow() => Here().Own;

    /// <summary>All addresses under which this computer may be reached: those of the house, of a private network, and the long ones that count everywhere.</summary>
    private static IEnumerable<IPAddress> AllOwn()
    {
        foreach (NetworkInterface one in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (one.OperationalStatus != OperationalStatus.Up || one.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            foreach (UnicastIPAddressInformation way in one.GetIPProperties().UnicastAddresses)
                if (way.Address.AddressFamily == AddressFamily.InterNetwork ? way.Address.GetAddressBytes() is not [169, 254, ..] : !way.Address.IsIPv6LinkLocal && !way.Address.IsIPv6SiteLocal && !way.Address.IsIPv6Multicast && !IPAddress.IPv6Loopback.Equals(way.Address)) yield return way.Address;
        }
    }

    /// <summary>Somebody has typed the address of a friend: his computer is asked for the code of its table. Null when nobody there tells it.</summary>
    public static async Task<TableCode?> AskCode(IPEndPoint at)
    {
        ulong question = Draw();
        try
        {
            using var way = new UdpClient(at.AddressFamily);
            way.Connect(at);
            for (int n = 0; n < 4; n++)
            {
                using var late = new CancellationTokenSource(300);
                await way.SendAsync(FarCarrier.AskForCode(question).ToArray()).ConfigureAwait(false);
                try { if (Code((await way.ReceiveAsync(late.Token).ConfigureAwait(false)).Buffer) is { } code) return code; }
                catch (OperationCanceledException) { }
            }
        }
        catch (SocketException) { }
        return null;

        TableCode? Code(byte[] bytes)
        {
            try { var letter = new Unpacking(bytes); return letter.Raw(4).SequenceEqual(Mark) && letter.One<Kind>() == Kind.Code && letter.Long() == question ? TableCode.Read(letter.Text(20)) : null; }
            catch (BadParcelException) { return null; }
        }
    }

    internal static IPAddress[] Everybody()
    {
        List<IPAddress> all = [IPAddress.Broadcast, IPAddress.Loopback, new([127, 255, 255, 255])];
        foreach ((UnicastIPAddressInformation way, _) in Ways())
        {
            byte[] address = way.Address.GetAddressBytes(), mask;
            try { mask = way.IPv4Mask.GetAddressBytes(); } catch (PlatformNotSupportedException) { continue; }
            if (mask.All(m => m == 0)) continue;
            all.Add(new IPAddress([.. address.Select((a, n) => (byte)(a | ~mask[n]))]));
        }
        return [.. all.Distinct()];
    }

    /// <summary>
    /// The address that somebody has typed: "192.168.1.20", "192.168.1.20:47816", "[2001:db8::1]:47816" or a name. Null when it is none.
    /// It never throws, and asks for a name in the network only when it is one.
    /// </summary>
    public static async Task<IPEndPoint?> Find(string text)
    {
        text = text.Trim();
        if (text.Length is 0 or > 250) return null;
        int port = UdpCarrier.UsualPort;
        // One colon parts the port. Several belong to a long address, which has its port behind the bracket.
        int colon = text.LastIndexOf(':');
        if (colon >= 0 && (text.IndexOf(':') == colon || text[colon - 1] == ']'))
        {
            if (!int.TryParse(text[(colon + 1)..], System.Globalization.NumberStyles.None, null, out port) || port is < 1 or > 65535) return null;
            text = text[..colon];
        }
        text = text.Trim('[', ']');
        if (text == "" || text.Any(char.IsWhiteSpace)) return null; // an empty name would be this computer
        if (IPAddress.TryParse(text, out IPAddress? address)) return address.Equals(IPAddress.Any) || address.Equals(IPAddress.Broadcast) ? null : new IPEndPoint(address, port);
        try { return (await Dns.GetHostAddressesAsync(text)).OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).FirstOrDefault() is { } found ? new IPEndPoint(found, port) : null; }
        catch (Exception problem) when (problem is SocketException or ArgumentException) { return null; }
    }
}

/// <summary>Answers to those who look for a match, as long as this computer has one. It opens its door by itself when the session is that of the host, and closes it when the match is over.</summary>
public sealed class HouseDoor(Session session, int port = HouseCall.Port) : IDisposable
{
    private const int MostAnswers = 40;                         // in a second: nobody needs more, and a flood stays small
    private readonly ulong _id = HouseCall.Draw();
    private readonly byte[] _letter = new byte[HouseCall.MostLetter];
    private Socket? _socket;
    private long _triedAt = -100_000, _second;
    private int _answers;
    private readonly HashSet<ulong> _shown = [];
    public bool IsOpen => _socket != null;
    /// <summary>What stands as <see cref="Invitation.Id"/> in its answers.</summary>
    public ulong Id => _id;

    /// <summary>To be called in every frame.</summary>
    public void Look(long? clock = null)
    {
        long now = clock ?? Environment.TickCount64;
        if (!session.IsHost || session.Stage is not (Stage.Table or Stage.Loading or Stage.Playing)) { Dispose(); return; }
        if (_socket == null)
        {
            // Another program can have the port. The match is still found by its address.
            if (now - _triedAt < 5000) return;
            _triedAt = now;
            try { _socket = HouseCall.Open(port, true); } catch (SocketException) { return; }
        }
        for (int n = 0; n < 100 && HouseCall.Receive(_socket, _letter, out IPEndPoint from) is >= 0 and var length; n++)
            try { Answer(_letter.AsSpan(0, length), from, now); }
            catch (BadParcelException) { }
    }

    private void Answer(ReadOnlySpan<byte> bytes, IPEndPoint from, long now)
    {
        var letter = new Unpacking(bytes);
        if (!HouseCall.IsOfHouse(from.Address) || !letter.Raw(4).SequenceEqual(HouseCall.Mark)) return;
        HouseCall.Kind kind = letter.One<HouseCall.Kind>();
        if (kind is not (HouseCall.Kind.Question or HouseCall.Kind.WithCode)) return;
        ulong question = letter.Long();
        if (kind == HouseCall.Kind.WithCode)
        {
            // He has typed the code. Nobody else hears that a match is open here.
            ReadOnlySpan<byte> shown = letter.Raw(32);
            letter.End();
            if (Enough(now) || !_shown.Add(question)) return;       // the same one again is from somebody who has only listened
            if (_shown.Count > 5000) _shown.Clear();
            if (session.HouseSign(question) is { } right && CryptographicOperations.FixedTimeEquals(right, shown)) HouseCall.Send(_socket!, from, new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.ThatIsMe).Long(question).Num(session.Port));
            return;
        }
        ulong sign = letter.Long();
        letter.End();
        if (Enough(now)) return;
        bool runs = session.Setup != null;
        Chair[] chairs = session.Table?.Chairs ?? [];
        int people = runs ? session.Persons.Count(p => p.Presence != Presence.Led) : chairs.Count(c => c.Kind == ChairKind.Person), places = runs ? session.Persons.Count : people + chairs.Count(c => c.Kind == ChairKind.Open);
        string host = (runs ? session.PersonOf(session.HostNumber)?.Name : chairs.FirstOrDefault()?.Name) ?? "", map = session.War != null ? $"{HouseCall.Coast}{session.War.War.Round}" : NewCoast.OwnCoast.Short(session.Setup?.Map ?? session.Table?.Frame.Map ?? ""); // a letter to the house is short
        bool mine = runs && session.Persons.Any(p => HouseCall.Sign(p.Key, question) == sign);
        if (!session.Near && !mine) return;                         // only with the code. Who was in it has kept it
        HouseCall.Send(_socket!, from, new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.Answer).Long(question).Long(_id).Num(session.Port).Text(host).Text(map).Num(people).Num(places).Long(session.Rules).Text(session.Version).Yes(runs).Yes(mine).Yes(session.Near && session.Code != null));
    }

    // Only whole questions count: nonsense keeps nobody from his answer.
    private bool Enough(long now)
    {
        if (now / 1000 != _second) (_second, _answers) = (now / 1000, 0);
        return ++_answers > MostAnswers;
    }

    public void Dispose() { _socket?.Dispose(); _socket = null; }
}

/// <summary>Looks for matches in the house. Once a second it calls, and who does not answer any more is taken from the list.</summary>
public sealed class HouseSearch(Passport me, int port = HouseCall.Port) : IDisposable
{
    private const int Every = 1000, Forgets = 3500, Most = 50;
    private readonly byte[] _letter = new byte[HouseCall.MostLetter];
    private readonly Dictionary<ulong, (Invitation Invitation, long At)> _found = [];
    private readonly Queue<ulong> _questions = new();
    private Socket? _socket;
    private long _askedAt = -100_000;

    /// <summary>The matches of the house: first those that wait for me, then those that still have a place.</summary>
    public IReadOnlyList<Invitation> Found { get; private set; } = [];

    /// <summary>To be called in every frame. Tells whether the list has changed.</summary>
    public bool Look(long? clock = null)
    {
        long now = clock ?? Environment.TickCount64;
        if (now - _askedAt >= Every)
        {
            _askedAt = now;
            try { _socket ??= HouseCall.Open(0, false); } catch (SocketException) { return false; }
            ulong question = HouseCall.Draw();
            _questions.Enqueue(question);
            if (_questions.Count > 3) _questions.Dequeue();
            Parcel call = new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.Question).Long(question).Long(HouseCall.Sign(me.Print, question));
            foreach (IPAddress address in HouseCall.Everybody()) HouseCall.Send(_socket, new IPEndPoint(address, port), call);
        }
        for (int n = 0; _socket != null && n < 200 && HouseCall.Receive(_socket, _letter, out IPEndPoint from) is >= 0 and var length; n++)
            try { Hear(_letter.AsSpan(0, length), from, now); }
            catch (BadParcelException) { }
        foreach (ulong old in _found.Where(f => now - f.Value.At > Forgets).Select(f => f.Key).ToArray()) _found.Remove(old);
        Invitation[] list = [.. _found.Values.Select(f => f.Invitation).OrderBy(i => i.Mine ? 0 : i.Runs ? 2 : 1).ThenBy(i => i.Host, StringComparer.Ordinal).ThenBy(i => i.Id)];
        if (list.SequenceEqual(Found)) return false;
        Found = list;
        return true;
    }

    private void Hear(ReadOnlySpan<byte> bytes, IPEndPoint from, long now)
    {
        var letter = new Unpacking(bytes);
        if (!letter.Raw(4).SequenceEqual(HouseCall.Mark) || letter.One<HouseCall.Kind>() != HouseCall.Kind.Answer || !_questions.Contains(letter.Long())) return;
        ulong id = letter.Long();
        var at = new IPEndPoint(from.Address, letter.Num(1, 65535));
        var invitation = new Invitation(at, id, letter.Text(Post.MostName), letter.Text(HouseCall.MostMap), letter.Num(0, 8), letter.Num(0, 8), letter.Long(), letter.Text(HouseCall.MostVersion), letter.Yes(), letter.Yes(), letter.Yes());
        letter.End();
        // The same match can answer on two ways. The first one stays, or the list would twitch.
        if (_found.TryGetValue(id, out var known)) invitation = invitation with { At = known.Invitation.At };
        else if (_found.Count >= Most) return;
        _found[id] = (invitation, now);
    }

    public void Dispose() => _socket?.Dispose();
}
