using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace TidebreakWars.Together;

/// <summary>
/// Asks the router of the house to let the letters of the match in: in the three languages that routers speak (PCP, NAT-PMP, UPnP), all at once. The
/// door is closed again at the end, and when the game is gone the router closes it by itself after an hour where it can. Everything runs beside the game.
/// </summary>
internal sealed partial class HomeDoor
{
    private const int Lasts = 3600;                                 // seconds
    private readonly int _port;
    private readonly Action<string> _note;
    private readonly CancellationTokenSource _end = new();
    private readonly byte[] _nonce = RandomNumberGenerator.GetBytes(12);
    private readonly Task _all;
    private readonly List<Func<Task>> _close = [];

    /// <summary>The address outside that leads to this computer, or null. Another thread writes it.</summary>
    public IPEndPoint? Outside => Volatile.Read(ref _outside);
    private IPEndPoint? _outside;
    /// <summary>The way has an address that the router has told.</summary>
    private void Opened(string how, IPEndPoint outside)
    {
        if (Interlocked.CompareExchange(ref _outside, outside, null) == null) _note($"the router has opened a door ({how})");
    }

    private HomeDoor(int port, Action<string> note, IPAddress[] gateways) { (_port, _note) = (port, note); _all = Task.WhenAll([.. gateways.Select(g => Guard(() => ByPort(g))), Guard(() => ByUpnp(gateways))]); }

    /// <summary>Null when this computer is behind no router.</summary>
    public static HomeDoor? Ask(int port, Action<string> note)
    {
        IPAddress[] gateways;
        try
        {
            gateways = [.. NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).SelectMany(n => n.GetIPProperties().GatewayAddresses)
                .Select(g => g.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork && HouseCall.IsOfHouse(a)).Distinct().Take(3)];
        }
        catch (Exception problem) when (problem is NetworkInformationException or PlatformNotSupportedException) { return null; }
        return gateways.Length == 0 ? null : new HomeDoor(port, note, gateways);
    }

    private async Task Guard(Func<Task> work)
    {
        try { await work().ConfigureAwait(false); }
        catch (Exception problem) when (problem is SocketException or IOException or HttpRequestException or OperationCanceledException or XmlException or ObjectDisposedException or FormatException or InvalidOperationException or ArgumentException) { }
    }

    // --- PCP and NAT-PMP: a few bytes to the router itself ---

    private async Task ByPort(IPAddress router)
    {
        using var way = new UdpClient(AddressFamily.InterNetwork);
        way.Connect(router, 5351);
        IPAddress own = ((IPEndPoint)way.Client.LocalEndPoint!).Address;
        while (!_end.IsCancellationRequested)
        {
            if (await Said(way, Pcp(own, Lasts)).ConfigureAwait(false) is { } answer)
            {
                if (answer.Length >= 60 && answer[0] == 2 && answer[1] == 0x81 && answer[3] == 0 && answer.AsSpan(24, 12).SequenceEqual(_nonce))
                {
                    Opened("PCP", UdpCarrier.Plain(new IPEndPoint(new IPAddress(answer.AsSpan(44, 16)), BinaryPrimitives.ReadUInt16BigEndian(answer.AsSpan(42)))));
                    Closes(() => Alone(router, Pcp(own, 0)));
                }
                else if (answer.Length >= 4 && answer[0] == 0) await ByOldWords(way, router).ConfigureAwait(false); // it speaks only the older one
            }
            else await ByOldWords(way, router).ConfigureAwait(false);
            if (Outside == null) return;
            await Task.Delay(Lasts / 2 * 1000, _end.Token).ConfigureAwait(false);
        }
    }

    private byte[] Pcp(IPAddress own, int lasts)
    {
        var letter = new byte[60];
        (letter[0], letter[1]) = (2, 1);
        BinaryPrimitives.WriteInt32BigEndian(letter.AsSpan(4), lasts);
        own.MapToIPv6().TryWriteBytes(letter.AsSpan(8), out _);
        _nonce.CopyTo(letter, 24);
        letter[36] = 17;
        BinaryPrimitives.WriteUInt16BigEndian(letter.AsSpan(40), (ushort)_port);
        BinaryPrimitives.WriteUInt16BigEndian(letter.AsSpan(42), (ushort)(lasts == 0 ? 0 : _port));
        IPAddress.Any.MapToIPv6().TryWriteBytes(letter.AsSpan(44), out _);
        return letter;
    }

    private async Task ByOldWords(UdpClient way, IPAddress router)
    {
        if (await Said(way, [0, 0]).ConfigureAwait(false) is not { Length: >= 12 } where || where[1] != 128 || where[3] != 0) return;
        if (await Said(way, Old(Lasts)).ConfigureAwait(false) is not { Length: >= 16 } door || door[1] != 129 || door[3] != 0) return;
        Opened("NAT-PMP", new IPEndPoint(new IPAddress(where.AsSpan(8, 4)), BinaryPrimitives.ReadUInt16BigEndian(door.AsSpan(10))));
        Closes(() => Alone(router, Old(0)));

        byte[] Old(int lasts)
        {
            var letter = new byte[12];
            letter[1] = 1;
            BinaryPrimitives.WriteUInt16BigEndian(letter.AsSpan(4), (ushort)_port);
            BinaryPrimitives.WriteUInt16BigEndian(letter.AsSpan(6), (ushort)(lasts == 0 ? 0 : _port));
            BinaryPrimitives.WriteInt32BigEndian(letter.AsSpan(8), lasts);
            return letter;
        }
    }

    // The way of before is closed by then.
    private static async Task Alone(IPAddress router, byte[] letter)
    {
        using var way = new UdpClient(AddressFamily.InterNetwork);
        way.Connect(router, 5351);
        await Said(way, letter).ConfigureAwait(false);
    }

    private static async Task<byte[]?> Said(UdpClient way, byte[] letter)
    {
        for (int wait = 250; wait <= 1000; wait *= 2)
        {
            using var late = new CancellationTokenSource(wait);
            try
            {
                await way.SendAsync(letter).ConfigureAwait(false);
                return (await way.ReceiveAsync(late.Token).ConfigureAwait(false)).Buffer;
            }
            catch (OperationCanceledException) { }
            catch (SocketException) { return null; } // nobody listens there
        }
        return null;
    }

    // --- UPnP: a call into the house, a page about the router, and a question to it ---

    private static readonly HttpClient Web = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(2) }) { Timeout = TimeSpan.FromSeconds(4), MaxResponseContentBufferSize = 1 << 18 };
    [GeneratedRegex(@"^LOCATION:\s*(http://\S+)\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)] private static partial Regex Page();

    private async Task ByUpnp(IPAddress[] routers)
    {
        using var call = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
        HashSet<string> pages = [];
        for (int round = 0; round < 2 && Outside == null; round++)
        {
            foreach (string what in new[] { "urn:schemas-upnp-org:device:InternetGatewayDevice:1", "urn:schemas-upnp-org:device:InternetGatewayDevice:2" })
            {
                byte[] letter = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: {what}\r\n\r\n");
                foreach (IPAddress to in routers.Append(new IPAddress([239, 255, 255, 250]))) try { await call.SendAsync(letter, new IPEndPoint(to, 1900)).ConfigureAwait(false); } catch (SocketException) { }
            }
            using var late = CancellationTokenSource.CreateLinkedTokenSource(_end.Token);
            late.CancelAfter(1500);
            try
            {
                while (pages.Count < 8 && Outside == null)
                {
                    UdpReceiveResult answer = await call.ReceiveAsync(late.Token).ConfigureAwait(false);
                    // Only the router itself may say where its page is: nobody in the house can send us anywhere else.
                    if (Page().Match(Encoding.ASCII.GetString(answer.Buffer)) is { Success: true } page && Uri.TryCreate(page.Groups[1].Value, UriKind.Absolute, out Uri? at) && IPAddress.TryParse(at.Host, out IPAddress? host) && host.Equals(answer.RemoteEndPoint.Address) && routers.Contains(host) && pages.Add(at.ToString()))
                        await Guard(() => Open(at, host)).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) { }
        }
    }

    private async Task Open(Uri page, IPAddress router)
    {
        XmlDocument about = Read(await Web.GetStringAsync(page, _end.Token).ConfigureAwait(false));
        foreach (XmlNode service in about.SelectNodes("//*[local-name()='service']")!)
        {
            string type = service.SelectSingleNode("*[local-name()='serviceType']")?.InnerText.Trim() ?? "", where = service.SelectSingleNode("*[local-name()='controlURL']")?.InnerText.Trim() ?? "";
            if (!type.StartsWith("urn:schemas-upnp-org:service:WANIPConnection:") && !type.StartsWith("urn:schemas-upnp-org:service:WANPPPConnection:") || !Uri.TryCreate(page, where, out Uri? control) || control.Scheme != "http" || control.Host != page.Host) continue;
            if ((await Tell(control, type, "GetExternalIPAddress").ConfigureAwait(false))?.SelectSingleNode("//*[local-name()='NewExternalIPAddress']")?.InnerText is not { } told || !IPAddress.TryParse(told.Trim(), out IPAddress? outside) || outside.Equals(IPAddress.Any)) continue;
            IPAddress own = OwnFor(router);
            foreach ((int door, int lasts) in new[] { (_port, Lasts), (_port, 0), (20000 + RandomNumberGenerator.GetInt32(40000), 0) })
            {
                string client = $"<NewInternalPort>{_port}</NewInternalPort><NewInternalClient>{own}</NewInternalClient><NewEnabled>1</NewEnabled><NewPortMappingDescription>Tidebreak Wars</NewPortMappingDescription><NewLeaseDuration>{lasts}</NewLeaseDuration>";
                string name = $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{door}</NewExternalPort><NewProtocol>UDP</NewProtocol>";
                if (await Tell(control, type, "AddPortMapping", name + client).ConfigureAwait(false) == null) continue;
                Opened("UPnP", new IPEndPoint(outside, door));
                Closes(() => Tell(control, type, "DeletePortMapping", name));
                while (lasts > 0) { await Task.Delay(Lasts / 2 * 1000, _end.Token).ConfigureAwait(false); await Tell(control, type, "AddPortMapping", name + client).ConfigureAwait(false); }
                return;
            }
        }
    }

    private static async Task<XmlDocument?> Tell(Uri control, string type, string what, string with = "")
    {
        using var letter = new HttpRequestMessage(HttpMethod.Post, control) { Content = new StringContent($"<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:{what} xmlns:u=\"{type}\">{with}</u:{what}></s:Body></s:Envelope>", Encoding.UTF8, "text/xml") };
        letter.Headers.TryAddWithoutValidation("SOAPAction", $"\"{type}#{what}\"");
        using HttpResponseMessage answer = await Web.SendAsync(letter).ConfigureAwait(false);
        return answer.IsSuccessStatusCode ? Read(await answer.Content.ReadAsStringAsync().ConfigureAwait(false)) : null;
    }

    private static XmlDocument Read(string text)
    {
        var page = new XmlDocument { XmlResolver = null };
        using var reader = XmlReader.Create(new StringReader(text), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1 << 18 });
        page.Load(reader);
        return page;
    }

    private static IPAddress OwnFor(IPAddress router)
    {
        using var way = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        way.Connect(router, 1900); // nothing is sent: it only shows which address of this computer leads there
        return ((IPEndPoint)way.LocalEndPoint!).Address;
    }

    private void Closes(Func<Task> how) { lock (_close) { if (_close.Count < 4) _close.Add(how); } }

    /// <summary>Closes the door again, beside the game. Who quits the game waits for it a moment: <see cref="LastOnes"/>.</summary>
    public Task? Close()
    {
        if (_end.IsCancellationRequested) return null;
        _end.Cancel();
        Task work = Task.Run(async () =>
        {
            await _all.ConfigureAwait(false); // a door that is just being opened has to be closed too
            Func<Task>[] close;
            lock (_close) close = [.. _close];
            foreach (Func<Task> one in close) await Guard(one).ConfigureAwait(false);
        });
        lock (Closing) { Closing.RemoveAll(t => t.IsCompleted); Closing.Add(work); }
        return work;
    }

    private static readonly List<Task> Closing = [];
    /// <summary>When the game ends: the routers still hear that the doors can be closed.</summary>
    public static void LastOnes(int milliseconds = 1500) { Task[] all; lock (Closing) all = [.. Closing]; try { Task.WaitAll(all, milliseconds); } catch (AggregateException) { } }
}
