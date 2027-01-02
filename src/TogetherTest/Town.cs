using System.Net;
using System.Net.Sockets;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>How a router treats the letters of the houses behind it.</summary>
/// <remarks>
/// Open: no router at all. Wide: whoever knows the door comes in. Known: who was called comes in, from any door. Usual: only the door that was called comes in, as with most.
/// Counting and Each: a new door for everybody who is called, the next number or any. Provider: a usual one, and behind it one of the provider, which shares one address among many.
/// Deaf: lets no such letters through.
/// </remarks>
public enum RouterKind { Open, Wide, Known, Usual, Counting, Each, Provider, ProviderEach, Deaf }

/// <summary>Houses with routers and an internet between them, in one program and with a clock of its own. docs/far-friends.md</summary>
public sealed class Town(Func<long> clock, int seed = 1, int delay = 25, int wobble = 0, int lost = 0)
{
    internal sealed record Packet(IPEndPoint From, IPEndPoint To, byte[] Letter);

    /// <summary>Everybody in it hears everybody. What is for somebody else goes to the gate.</summary>
    internal sealed class Net
    {
        public readonly Dictionary<IPAddress, Action<Packet>> At = [];
        public Action<Packet>? Gate;
        public void Carry(Packet one) { if (At.TryGetValue(one.To.Address, out var there)) there(one); else Gate?.Invoke(one); }
    }

    private readonly Random _dice = new(seed);
    private readonly PriorityQueue<Action, (long, long)> _under = new();
    private long _number;
    private int _nextAddress = 10;
    internal readonly Net Internet = new();
    public int Delay { get; set; } = delay;
    public int Lost { get; set; } = lost;
    /// <summary>Letters that left for the internet.</summary>
    public long Letters { get; private set; }

    /// <summary>What is on its way until now arrives.</summary>
    public void Look() { while (_under.TryPeek(out _, out var at) && at.Item1 <= clock()) _under.Dequeue()(); }

    private void Far(Packet one)
    {
        Letters++;
        if (_dice.Next(1000) < Lost) return;
        _under.Enqueue(() => { if (Internet.At.TryGetValue(one.To.Address, out var there)) there(one); }, (clock() + Delay + _dice.Next(wobble + 1), _number++));
    }

    /// <summary>A letter with any sender: nobody on the internet looks whether it is true.</summary>
    internal void Throw(IPEndPoint from, IPEndPoint to, byte[] letter) => Far(new Packet(from, to, letter));

    private IPAddress Address() => new([(byte)(20 + _nextAddress % 60), 7, (byte)(_nextAddress / 250), (byte)(1 + _nextAddress++ % 250)]);

    /// <summary>A house with a router of this kind. Long addresses need no router, but nobody comes in who was not called.</summary>
    public House Build(RouterKind kind, bool six = false, bool hairpin = false) => new(this, kind, six, hairpin);

    /// <summary>A provider with one address for many houses.</summary>
    public Provider Share(RouterKind kind = RouterKind.Usual, bool hairpin = true) { var inside = new Net(); _ = new Router(this, kind, hairpin, Internet, Address(), inside, Far); return new Provider(this, inside); }
    public sealed class Provider
    {
        private readonly Town _town; internal readonly Net Inside; private int _next = 2;
        internal Provider(Town town, Net inside) => (_town, Inside) = (town, inside);
        internal IPAddress Address() => new([100, 64, 0, (byte)_next++]);
        public House Build(RouterKind kind, bool hairpin = false) => new(_town, kind, false, hairpin, this);
    }

    public sealed class House
    {
        private readonly Town _town;
        internal readonly Net Inside;
        private readonly bool _open, _six;
        private readonly IPAddress _six64;
        private readonly Dictionary<(IPEndPoint, IPEndPoint), long> _called = [];
        private int _next = 2;

        internal House(Town town, RouterKind kind, bool six, bool hairpin, Provider? provider = null)
        {
            (_town, _open, _six, Inside) = (town, kind == RouterKind.Open, six, new Net());
            int number = town._nextAddress++;
            _six64 = new IPAddress([0x2A, 0x01, 0, (byte)(number >> 8), (byte)number, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
            if (_open) { Inside.Gate = town.Far; return; }
            if (kind is RouterKind.Provider or RouterKind.ProviderEach) { provider = town.Share(kind == RouterKind.Provider ? RouterKind.Usual : RouterKind.Each); kind = RouterKind.Usual; }
            _ = provider == null ? new Router(town, kind, hairpin, town.Internet, town.Address(), Inside, town.Far) : new Router(town, kind, hairpin, provider.Inside, provider.Address(), Inside, provider.Inside.Carry);
        }

        /// <summary>The computers that are in this house already.</summary>
        public IPEndPoint[] Neighbours() => _open ? [] : [.. Inside.At.Keys.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => new IPEndPoint(a, 47816))];

        /// <summary>A computer in this house.</summary>
        public ICarrier Computer(out FarSettings settings, string[] roots)
        {
            IPAddress own = _open ? _town.Address() : new IPAddress([192, 168, 1, (byte)_next]);
            List<IPAddress> all = [own];
            byte[] six = _six64.GetAddressBytes();
            six[15] = (byte)_next++;
            if (_six) all.Add(new IPAddress(six));
            settings = new FarSettings { LetsAllIn = true, Own = () => all, Everywhere = true, Roots = roots };
            return new Home(this, all, 47816);
        }

        private sealed class Home : ICarrier
        {
            private readonly Queue<Packet> _box = new();
            private readonly House _house;
            private readonly List<IPAddress> _own;
            public int Port { get; }

            public Home(House house, List<IPAddress> own, int port)
            {
                (_house, _own, Port) = (house, own, port);
                foreach (IPAddress one in own)
                {
                    bool outside = house._open || one.AddressFamily == AddressFamily.InterNetworkV6;
                    (outside ? house._town.Internet : house.Inside).At[one] = packet =>
                    {
                        if (packet.To.Port != Port) return;
                        if (one.AddressFamily == AddressFamily.InterNetworkV6 && !house._open && !SameHouse(packet.From.Address, one) && !(house._called.TryGetValue((packet.To, packet.From), out long at) && house._town.Clock - at < 60_000)) return;
                        _box.Enqueue(packet);
                    };
                }
            }

            private static bool SameHouse(IPAddress a, IPAddress b) => a.AddressFamily == b.AddressFamily && a.GetAddressBytes().AsSpan(0, 8).SequenceEqual(b.GetAddressBytes().AsSpan(0, 8));

            public void Send(IPEndPoint to, ReadOnlySpan<byte> letter)
            {
                if (_own.Find(a => a.AddressFamily == to.AddressFamily) is not { } own) return;
                var packet = new Packet(new IPEndPoint(own, Port), to, letter.ToArray());
                if (to.AddressFamily == AddressFamily.InterNetwork) { _house.Inside.Carry(packet); return; }
                _house._called[(packet.From, to)] = _house._town.Clock;
                _house._town.Far(packet);
            }

            public int Receive(Span<byte> into, out IPEndPoint from)
            {
                from = null!;
                if (!_box.TryDequeue(out Packet? next)) return -1;
                from = next.From;
                next.Letter.CopyTo(into);
                return next.Letter.Length;
            }

            public void Dispose() { foreach (IPAddress one in _own) { _house.Inside.At.Remove(one); _house._town.Internet.At.Remove(one); } }
        }
    }

    internal long Clock => clock();

    /// <summary>A computer of its own on the internet, for the phone book.</summary>
    internal IPEndPoint Stand(Func<byte[], IPEndPoint, byte[]?> answers, bool six = false)
    {
        var here = new IPEndPoint(six ? new IPAddress([0x2A, 0x02, 0, (byte)_nextAddress++, .. new byte[11], 1]) : Address(), 6881);
        Internet.At[here.Address] = packet => { if (packet.To.Port == here.Port && answers(packet.Letter, packet.From) is { } answer) Far(new Packet(here, packet.From, answer)); };
        return here;
    }

    private sealed class Router
    {
        private sealed class Door { public IPEndPoint Inside = null!; public IPEndPoint? For; public int Number; public long At; public readonly HashSet<IPEndPoint> Called = []; }
        private const int Keeps = 30_000;                           // milliseconds after the last letter from inside
        private readonly List<Door> _doors = [];
        private readonly Town _town; private readonly RouterKind _kind; private readonly IPAddress _outside; private readonly Net _inside; private readonly Action<Packet> _on; private readonly bool _hairpin;
        private int _count = 30_000;

        public Router(Town town, RouterKind kind, bool hairpin, Net outer, IPAddress outside, Net inside, Action<Packet> on)
        {
            (_town, _kind, _hairpin, _outside, _inside, _on) = (town, kind, hairpin, outside, inside, on);
            inside.Gate = Out;
            outer.At[outside] = In;
        }

        private void Out(Packet one)
        {
            if (_kind == RouterKind.Deaf) return;
            _doors.RemoveAll(d => _town.Clock - d.At > Keeps);
            bool each = _kind is RouterKind.Each or RouterKind.Counting;
            Door? door = _doors.Find(d => d.Inside.Equals(one.From) && (!each || one.To.Equals(d.For)));
            if (door == null)
            {
                int number = _kind == RouterKind.Counting ? _count += 1 : _kind == RouterKind.Each || _doors.Any(d => d.Number == one.From.Port) ? _town._dice.Next(1024, 65536) : one.From.Port;
                _doors.Add(door = new Door { Inside = one.From, For = each ? one.To : null, Number = number });
            }
            door.At = _town.Clock;
            door.Called.Add(one.To);
            var outside = one with { From = new IPEndPoint(_outside, door.Number) };
            if (one.To.Address.Equals(_outside)) { if (_hairpin) In(outside); return; }
            _on(outside);
        }

        private void In(Packet one)
        {
            if (_doors.Find(d => d.Number == one.To.Port && _town.Clock - d.At <= Keeps) is not { } door) return;
            if (_kind == RouterKind.Known && !door.Called.Any(c => c.Address.Equals(one.From.Address)) || _kind is RouterKind.Usual or RouterKind.Each or RouterKind.Counting && !door.Called.Contains(one.From)) return;
            _inside.Carry(one with { To = door.Inside });
        }
    }
}
