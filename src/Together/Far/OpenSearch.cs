using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>How quick the way to somebody is. Nobody has to read numbers.</summary>
public enum WayKind : byte { Good, Fair, Slow }

/// <summary>An open match that has answered.</summary>
public sealed record OpenMatch(IPEndPoint At, OpenCard Card, WayKind Way)
{
    /// <summary>The same match stays the same one, also when its address changes.</summary>
    public ulong Id { get; } = BitConverter.ToUInt64(Card.Secret);
}

/// <summary>
/// Looks for open matches all over the world. The phone book names addresses and is not believed: each of them gets two small letters, and only what answers stands in the
/// list. It looks through the socket that goes to the table afterwards, because that is the one for which the host has opened his router. docs/open-matches.md
/// </summary>
public sealed class OpenSearch : IDisposable
{
    private const int MostKnown = 600, MostAsked = 64, MostShown = 24, Again = 2500, Renews = 20_000, Forgets = 65_000, AnswersIn = 3000, Hopeless = 600;

    private sealed class Place { public long AskedAt = -1, AnsweredAt = -1, Next; public int Asks, Calls; public double Trip = -1; public OpenCard? Card; public ulong Token; }

    private readonly ICarrier _carrier;
    private readonly Func<long> _clock;
    private readonly FarSettings _settings;
    private readonly OpenLetter _letter;
    private readonly PhoneBook _book;
    private readonly Dictionary<IPEndPoint, Place> _places = [];
    private readonly Dictionary<IPAddress, int> _houses = [];       // so many doors at one address are looked at
    private readonly Dictionary<IPEndPoint, int> _named = [];       // so many addresses each of the phone book has named
    private readonly byte[] _box = new byte[2048];
    private readonly int _day;
    private Measure _questions = new(25, 25);
    private long _began = -1;
    private bool _others, _given;

    /// <summary>Those that can be joined first, and of them the quickest.</summary>
    public IReadOnlyList<OpenMatch> Found { get; private set; } = [];
    /// <summary>The phone book does not answer.</summary>
    public bool IsSilent => _began >= 0 && !_book.Answers && _clock() - _began > 8000;
    /// <summary>It has looked everywhere, and everybody had the time to answer.</summary>
    public bool HasLooked => _began >= 0 && _clock() - _began > 9000;
    /// <summary>Letters that went to addresses that only the phone book has named.</summary>
    internal long Questions { get; private set; }
    public IEnumerable<IPEndPoint> Good => _book.Good;

    /// <param name="rules">As <see cref="Pack.Rules"/>: other versions are not seen at all.</param>
    public OpenSearch(ICarrier carrier, ulong rules, Func<long>? clock = null, FarSettings? settings = null)
    {
        (_carrier, _clock, _settings) = (carrier, clock ?? (() => Environment.TickCount64), (settings ?? FarSettings.Usual) with { Port = carrier.Port });
        _letter = new OpenLetter(rules);
        _day = _settings.Today ?? TableCode.Today;
        _book = new PhoneBook((to, letter) => _carrier.Send(to, letter), (at, teller, _) => Named(at, teller), _ => { }, _settings) { MostNamed = 100 };
    }

    /// <summary>To be called in every frame. Tells whether the list has changed.</summary>
    public bool Look()
    {
        if (_given) return false;
        long now = _clock();
        if (_began < 0)
        {
            _began = now;
            FarNames[] names = [.. Enumerable.Range(0, OpenLetter.Names).Select(n => _letter.NamesOf(_day, n))];
            if (_settings.Roots.Length + _settings.Good.Length > 0) _book.Begin([.. names.Select(n => n.Guest)], [.. names.Select(n => n.Host)], _settings.Here().Any(a => a.AddressFamily == AddressFamily.InterNetworkV6), now);
        }
        // Around midnight somebody has begun yesterday, or has another clock.
        if (!_others && _book.Runs && now - _began > 7000)
        {
            _others = true;
            _book.Also([.. new[] { _day - 1, _day + 1 }.SelectMany(day => Enumerable.Range(0, OpenLetter.Names).Select(n => _letter.NamesOf(day, n).Host))], now);
        }
        for (int n = 0; n < 400 && _carrier.Receive(_box, out IPEndPoint from) is >= 0 and var length; n++)
            try { Hear(_box.AsSpan(0, length), UdpCarrier.Plain(from), now); }
            catch (BadParcelException) { }
        _book.Look(now);
        Ask(now);
        OpenMatch[] list = [.. _places.Where(p => p.Value is { Card: { IsFull: false }, Trip: < Hopeless } && now - p.Value.AnsweredAt < Forgets).DistinctBy(p => BitConverter.ToUInt64(p.Value.Card!.Secret)).Select(p => new OpenMatch(p.Key, p.Value.Card!, WayOf(p.Value.Trip)))
            .OrderBy(m => m.Way).ThenByDescending(m => m.Card.People > 1).ThenBy(m => m.Card.Minutes).ThenBy(m => m.Id).Take(MostShown)];
        if (list.SequenceEqual(Found, Same)) return false;
        Found = list;
        return true;
    }

    /// <summary>For tests in one program, which have no phone book: somebody of this computer may have an open match.</summary>
    public void Hint(int port) => _places[new IPEndPoint(IPAddress.Loopback, port)] = new Place { Next = _clock() };

    private static readonly IEqualityComparer<OpenMatch> Same = EqualityComparer<OpenMatch>.Create((a, b) => a!.At.Equals(b!.At) && a.Way == b.Way && a.Card with { Secret = [] } == b.Card with { Secret = [] } && a.Id == b.Id);
    internal static WayKind WayOf(double trip) => trip < 110 ? WayKind.Good : trip < 230 ? WayKind.Fair : WayKind.Slow;

    private void Named(IPEndPoint at, IPEndPoint teller)
    {
        if (!_settings.MayBeOutside(at) || _places.ContainsKey(at) || _places.Count >= MostKnown) return;
        // One of the phone book who lies cannot fill the list alone, and nobody gets more than a few letters whatever is said about him.
        int named = _named.GetValueOrDefault(teller), doors = _houses.GetValueOrDefault(OpenLetter.HouseOf(at.Address));
        if (named >= MostKnown / 4 || doors >= 4) return;
        (_named[teller], _houses[OpenLetter.HouseOf(at.Address)]) = (named + 1, doors + 1);
        _places[at] = new Place { Next = _clock() };
    }

    private void Ask(long now)
    {
        int waits = _places.Values.Count(p => p.AskedAt >= 0 && p.AnsweredAt < p.AskedAt && now - p.AskedAt < AnswersIn);
        foreach ((IPEndPoint at, Place place) in _places)
        {
            if (now < place.Next || waits >= MostAsked) continue;
            bool known = place.AnsweredAt >= 0;
            if (known ? now - place.AnsweredAt > Forgets : place.Asks >= 2) { place.Next = long.MaxValue; place.Card = null; continue; }
            if (!_questions.Take(now)) break;
            waits++;
            place.Token = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));
            (place.AskedAt, place.Next) = (now, now + (known ? Renews : Again));
            place.Asks++;
            Questions++;
            _carrier.Send(at, _letter.Question(place.Token));
        }
    }

    private void Hear(ReadOnlySpan<byte> letter, IPEndPoint from, long now)
    {
        if (letter.Length < 2) return;
        if (letter[0] == (byte)'d') { _book.Hear(letter, from, now); return; }
        if (letter[0] != OpenLetter.Mark || _letter.Open(letter) is not { } plain) return;
        if (plain[0] == (byte)OpenLetter.Kind.Call)
        {
            // A host has opened his router for me. He is asked at once, but a wrong sender makes me ask only twice.
            if (!_places.TryGetValue(from, out Place? called)) { Named(from, from); if (!_places.TryGetValue(from, out called)) return; }
            if (called.AnsweredAt >= 0 || called.Calls++ >= 2) return;
            (called.Next, called.Asks) = (now, Math.Min(called.Asks, 1));
            return;
        }
        if (plain[0] != (byte)OpenLetter.Kind.Card || !_places.TryGetValue(from, out Place? place) || place.Token == 0 || place.Token != OpenLetter.TokenOf(plain)) return;
        place.Token = 0;
        OpenCard card = OpenLetter.Read(plain);
        double trip = now - place.AskedAt;
        (place.Card, place.AnsweredAt, place.Trip) = (card, now, place.Trip < 0 ? trip : (place.Trip + trip) / 2);
    }

    /// <summary>Goes to this match, on the way that is open already. Afterwards nobody is looked for here any more.</summary>
    /// <remarks>He is a stranger there, so he has another key than for his friends, and nobody there is remembered.</remarks>
    public FarCarrier To(OpenMatch match)
    {
        _given = true;
        _book.End();
        return new FarCarrier(_carrier, TableCode.OfOpen(match.Card.Secret), _clock, _settings with { Self = FarSelf.New(), Guests = new FarGuests(), LetsAllIn = false, CallsHouse = false }, [match.At]) { Quiet = true };
    }

    public void Dispose()
    {
        _letter.Dispose();
        if (_given) return;
        _given = true;
        _book.End();
        _carrier.Dispose();
    }
}
