using System.Net;
using System.Net.Sockets;

namespace TidebreakWars.Together;

/// <summary>Carries small letters. They may be late, come twice, in the wrong order or never: see <see cref="Link"/>.</summary>
public interface ICarrier : IDisposable
{
    int Port { get; }
    void Send(IPEndPoint to, ReadOnlySpan<byte> letter);
    /// <summary>The length of the next letter, or -1 when none is there.</summary>
    int Receive(Span<byte> into, out IPEndPoint from);
}

/// <summary>Letters over the real network.</summary>
public sealed class UdpCarrier : ICarrier
{
    /// <summary>Where a match is looked for first. Whoever opens a match to the internet lets this one through his router.</summary>
    public const int UsualPort = 47816;
    private readonly Socket _socket;
    private readonly bool _six;
    public int Port => ((IPEndPoint)_socket.LocalEndPoint!).Port;

    /// <param name="port">0 for any that is free.</param>
    public UdpCarrier(int port = 0, bool onlyHere = false)
    {
        try { (_socket, _six) = (Bound(true), true); }
        catch (SocketException) when (Socket.OSSupportsIPv4) { (_socket, _six) = (Bound(false), false); }

        Socket Bound(bool six)
        {
            var socket = new Socket(six ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                if (six) socket.DualMode = true;
                socket.Blocking = false;
                socket.ReceiveBufferSize = socket.SendBufferSize = 1 << 20;
                socket.Bind(new IPEndPoint(onlyHere ? six ? IPAddress.Loopback.MapToIPv6() : IPAddress.Loopback : six ? IPAddress.IPv6Any : IPAddress.Any, port));
                return socket;
            }
            catch { socket.Dispose(); throw; }
        }
    }

    /// <summary>The usual port, or one of the next ones when another program has it.</summary>
    public static UdpCarrier AtUsualPort()
    {
        for (int n = 0; n < 8; n++)
            try { return new UdpCarrier(UsualPort + n); }
            catch (SocketException) { }
        return new UdpCarrier();
    }

    public void Send(IPEndPoint to, ReadOnlySpan<byte> letter)
    {
        try { _socket.SendTo(letter, SocketFlags.None, _six && to.AddressFamily == AddressFamily.InterNetwork ? new IPEndPoint(to.Address.MapToIPv6(), to.Port) : to); }
        catch (SocketException) { } // a letter that cannot leave is a letter that is lost
    }

    public int Receive(Span<byte> into, out IPEndPoint from)
    {
        EndPoint who = new IPEndPoint(_six ? IPAddress.IPv6Any : IPAddress.Any, 0);
        // An error here speaks of an earlier letter that found nobody. A few of them are skipped.
        for (int n = 0; n < 16; n++)
            try
            {
                if (!_socket.Poll(0, SelectMode.SelectRead)) break; // Available is 0 for an empty letter too, and nothing behind it would ever be read
                int length = _socket.ReceiveFrom(into, SocketFlags.None, ref who);
                from = Plain((IPEndPoint)who);
                return length;
            }
            catch (SocketException) { }
        from = null!;
        return -1;
    }

    /// <summary>One address has one form only.</summary>
    internal static IPEndPoint Plain(IPEndPoint point) => point.Address.IsIPv4MappedToIPv6 ? new IPEndPoint(point.Address.MapToIPv4(), point.Port) : point;

    public void Dispose() => _socket.Dispose();
}

/// <summary>How bad a network is that the tests make.</summary>
/// <param name="Delay">Milliseconds one way.</param>
/// <param name="Wobble">Up to so many more, by chance: so letters overtake each other.</param>
/// <param name="Lost">How many of 1000 never come.</param>
/// <param name="Twice">How many of 1000 come twice.</param>
public sealed record Weather(int Delay = 0, int Wobble = 0, int Lost = 0, int Twice = 0);

/// <summary>Makes a good carrier a bad one, for tests.</summary>
public sealed class BadCarrier(ICarrier inner, Weather weather, int seed, Func<long> clock) : ICarrier
{
    private readonly Random _dice = new(seed);
    private readonly PriorityQueue<(IPEndPoint To, byte[] Letter), (long, long)> _under = new();
    private long _number;
    /// <summary>The cable is out: nothing comes through.</summary>
    public bool Cut { get; set; }
    public int Port => inner.Port;
    public long Sent { get; private set; }

    public void Send(IPEndPoint to, ReadOnlySpan<byte> letter)
    {
        Sent += letter.Length;
        if (Cut || _dice.Next(1000) < weather.Lost) return;
        for (int n = _dice.Next(1000) < weather.Twice ? 2 : 1; n > 0; n--) _under.Enqueue((to, letter.ToArray()), (clock() + weather.Delay + _dice.Next(weather.Wobble + 1), _number++));
        Carry();
    }

    private void Carry()
    {
        while (_under.TryPeek(out _, out var at) && at.Item1 <= clock()) { (IPEndPoint to, byte[] letter) = _under.Dequeue(); if (!Cut) inner.Send(to, letter); }
    }

    public int Receive(Span<byte> into, out IPEndPoint from)
    {
        Carry();
        int length = inner.Receive(into, out from);
        return Cut && length >= 0 ? Receive(into, out from) : length;
    }

    /// <summary>What is on its way arrives, as in a real network.</summary>
    public void Dispose()
    {
        while (_under.TryDequeue(out var last, out _)) if (!Cut) inner.Send(last.To, last.Letter);
        inner.Dispose();
    }
}

/// <summary>A network inside one program, for tests without a socket.</summary>
public sealed class Village
{
    private readonly Dictionary<IPEndPoint, Queue<(IPEndPoint, byte[])>> _boxes = [];
    private int _next = 1;

    public ICarrier House()
    {
        var here = new IPEndPoint(IPAddress.Loopback, _next++);
        _boxes[here] = [];
        return new Home(this, here);
    }

    private sealed class Home(Village village, IPEndPoint here) : ICarrier
    {
        public int Port => here.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) { if (village._boxes.TryGetValue(to, out var box) && village._boxes.ContainsKey(here)) box.Enqueue((here, letter.ToArray())); }
        public int Receive(Span<byte> into, out IPEndPoint from)
        {
            from = null!;
            if (!village._boxes.TryGetValue(here, out var box) || !box.TryDequeue(out var next)) return -1;
            from = next.Item1;
            next.Item2.CopyTo(into);
            return next.Item2.Length;
        }
        public void Dispose() => village._boxes.Remove(here);
    }
}
