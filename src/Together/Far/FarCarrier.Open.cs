using System.Net;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

// The door for everybody. An open match stands in the phone book under a name that every game can work out, whoever looks for one asks it for its card, and whoever has
// the card comes in without a knock. All who come this way are strangers: they have a key of their own, and less is told to them. docs/open-matches.md
public sealed partial class FarCarrier
{
    private const int UnseatedFor = 6000, MostUnseated = 3, MostVisits = 5, VisitsIn = 20 * 60_000, MostAsks = 24;

    private OpenLetter? _letter;
    private PhoneBook? _openBook;
    private AesGcm? _openKnock;
    private OpenCard? _card;
    private byte[] _openSecret = [];
    private int _openDay, _openName;
    private FarSelf? _openSelf;
    private HashSet<IPAddress> _openNo = [];                        // who was sent away, by his address: a key is drawn anew in a moment
    private readonly Dictionary<IPAddress, List<long>> _visits = [];
    private readonly Dictionary<IPEndPoint, (long At, int Count)> _called = []; // and how often since he has asked last
    private readonly Dictionary<IPAddress, int> _unheard = [];      // letters to an address from which nobody has asked yet, whatever its doors are
    private readonly Dictionary<IPAddress, (long Since, int Count)> _cards = [], _asks = [], _knocksOf = [];
    // The match comes first: so many letters a second go to all who look, however many they are.
    private Measure _cardsLeft = new(25, 50), _otherCards = new(20, 40), _callsLeft = new(12, 24), _knocksLeft = new(20, 40);

    /// <summary>Who of the friends below has a place in the match. The others are at its door still, and hear of nobody.</summary>
    public Func<IPEndPoint, bool>? Seated { get; set; }
    /// <summary>The one who leads this match, as the match itself knows it. Somebody who only says so leads nobody.</summary>
    public IPEndPoint? Follows { get; set; }
    /// <summary>He came by the open door, so nobody here knows him.</summary>
    /// <returns>Nothing when he is gone, and nobody knows any more.</returns>
    public bool? IsStranger(IPEndPoint name) => FriendAt(name)?.Open;
    /// <summary>Where somebody is, whatever he says of himself: all of one address together.</summary>
    public IPAddress? HouseOf(IPEndPoint name) => FriendAt(name)?.Best?.At is { } at ? OpenLetter.HouseOf(at.Address) : null;
    /// <summary>The open match stands in the phone book.</summary>
    public bool IsListed => _openBook is { Written: true };
    /// <summary>For tests: letters that went to those who look.</summary>
    internal long OpenLetters { get; private set; }

    internal const byte SaysFarewell = (byte)Inside.Farewell;

    /// <summary>For tests: a ping of somebody who says that he leads.</summary>
    internal static byte[] SaysHeLeads() => new Parcel().Byte((byte)Inside.Ping).Long(1).Yes(true).Yes(true).Num(0).Num(0).Num(0).Text("").Bytes(new byte[20]).ToArray();

    private bool Plays(Friend friend) => !Leads || Seated?.Invoke(friend.Name) != false;
    private bool MayDecide(Friend friend) => Follows is { } first ? friend.Name.Equals(first) : friend.Leads;
    private FarSelf SelfFor(Friend friend) => friend.Open && !Code.IsOpen ? _openSelf ??= FarSelf.New() : _self;
    private AesGcm? KeyOf(Door door) => door switch { Door.Circle => _circleKnock, Door.Open => _openKnock, _ => _knock };

    /// <summary>What everybody hears who looks for an open match. Without a card the door is shut, and nobody new comes in by it.</summary>
    /// <param name="rules">As <see cref="Pack.Rules"/>.</param>
    public void Show(OpenCard? card, ulong rules)
    {
        if (card == null) { if (_card != null) { _card = null; EndBook(); } return; }
        if (_openKnock == null)
        {
            _openSecret = RandomNumberGenerator.GetBytes(OpenLetter.SecretLength);
            _openKnock = new AesGcm(FarKeys.OfCircle(_openSecret, Day).Knock, FarLock.TagLength);
            _openName = RandomNumberGenerator.GetInt32(OpenLetter.Names);
        }
        _letter ??= new OpenLetter(rules);
        _card = card with { Secret = _openSecret };
    }

    /// <summary>The door is shut for good, and the next time it has another key.</summary>
    private void EndOpen()
    {
        EndBook();
        _openKnock?.Dispose();
        _letter?.Dispose();
        (_openKnock, _letter, _card) = (null, null, null);
    }

    private void EndBook() { _openBook?.End(); _openBook = null; }

    private long _leadsSince = -1;

    private void TendOpen(long now)
    {
        if (!Leads) _leadsSince = -1; else if (_leadsSince < 0) _leadsSince = now;
        if (_card == null || _letter == null) return;
        if (_settings.Roots.Length + _settings.Good.Length > 0)
        {
            if (_openBook != null && _openDay != Day) EndBook();
            if (_openBook == null)
            {
                _openDay = Day;
                FarNames name = _letter.NamesOf(_openDay, _openName);
                _openBook = new PhoneBook((to, letter) => _inner.Send(to, letter), (at, _, _) => CallWhoLooks(at), Note, _settings with { Good = [.. _settings.Good.Concat(_book.Good).Distinct().Take(40)] }) { MostNamed = 100 };
                _openBook.Begin([name.Host], [name.Guest], _here.Any(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6), now);
                if (_settings.AsksRouter && !_doorAsked) { _doorAsked = true; _door = new HomeDoor(Port, NoteLater); }
            }
            if (_door?.Outside is { } outside && _openBook.Door != outside.Port) { _openBook.Door = outside.Port; _openBook.SayAgain(); }
            _openBook.Look(now);
        }
        // Whoever has come in and takes no place makes room for the next one.
        foreach (Friend friend in _friends.Values.ToArray()) if (Leads && friend is { Open: true, IsIn: true, GoesAt: < 0 } && !Plays(friend) && now - friend.InAt > UnseatedFor && now - _leadsSince > 25_000) friend.GoesAt = now + 2000; // after the host has left all of them have to find the new one first
        if (_cards.Count > 4000) _cards.Clear();
        if (_called.Count > 4000) _called.Clear();
        if (_unheard.Count > 4000) _unheard.Clear();
        if (_knocksOf.Count > 4000) _knocksOf.Clear();
        if (Leads && _openNo.Count > 0 && now - _bansToldAt > 20_000) TellBans(now);
    }

    // Most routers let in only who was called. So whoever looks for a match writes himself down too, and gets one small letter: it opens the door for his question.
    private void CallWhoLooks(IPEndPoint at)
    {
        long now = _clock();
        if (_letter == null || _openNo.Contains(OpenLetter.HouseOf(at.Address)) || _called.TryGetValue(at, out var last) && (now - last.At < 45_000 || last.Count >= 2) || _unheard.GetValueOrDefault(OpenLetter.HouseOf(at.Address)) >= 8 || !_callsLeft.Take(now)) return;
        _unheard[OpenLetter.HouseOf(at.Address)] = _unheard.GetValueOrDefault(OpenLetter.HouseOf(at.Address)) + 1;
        _called[at] = (now, last.Count + 1);                        // whoever never asks is not somebody who looks
        OpenLetters++;
        _inner.Send(at, _letter.Call());
    }

    private void HearOpen(ReadOnlySpan<byte> letter, IPEndPoint from, long now)
    {
        if (_card == null || _letter == null || letter.Length != OpenLetter.Length) return;
        IPAddress house = OpenLetter.HouseOf(from.Address);
        if (_openNo.Contains(house) || _letter.Open(letter) is not { } plain || plain[0] != (byte)OpenLetter.Kind.Question || Often(_cards, house, now, 6)) return;
        // Who stands in the phone book has a share of his own, so letters with invented senders do not take the place of those who really look.
        bool stands = _called.TryGetValue(from, out var called);
        if (stands ? !_cardsLeft.Take(now) : !_otherCards.Take(now)) return;
        if (stands) _called[from] = called with { Count = 0 };
        _unheard.Remove(house);
        OpenLetters++;
        _inner.Send(from, _letter.Answer(OpenLetter.TokenOf(plain), _card));
    }

    // More than so many from one address in ten seconds.
    private static bool Often(Dictionary<IPAddress, (long Since, int Count)> all, IPAddress at, long now, int most)
    {
        var known = all.GetValueOrDefault(at);
        if (known.Count == 0 || now - known.Since > 10_000) known = (now, 0);
        if (known.Count >= most) return true;
        all[at] = known with { Count = known.Count + 1 };
        return false;
    }

    private bool MayKnock(IPEndPoint from) => _openKnock != null && _card != null && !_openNo.Contains(OpenLetter.HouseOf(from.Address)) && !Often(_knocksOf, OpenLetter.HouseOf(from.Address), _clock(), 30) && _knocksLeft.Take(_clock());

    /// <summary>To an address that has not shown that he is there go so many letters in a minute, and to so many of them.</summary>
    private bool MayAsk(IPAddress at)
    {
        long now = _clock();
        foreach ((IPAddress old, var asked) in _asks) if (now - asked.Since > 60_000) _asks.Remove(old);
        var known = _asks.GetValueOrDefault(OpenLetter.HouseOf(at), (now, 0));
        if (known.Item2 >= MostAsks || known.Item2 == 0 && _asks.Count >= 16) return false;
        _asks[OpenLetter.HouseOf(at)] = (known.Item1, known.Item2 + 1);
        return true;
    }

    // Everybody may come in, but not again and again, and not as many at once.
    private bool MayVisit(Friend friend)
    {
        if (_card == null) return false;
        long now = _clock();
        IPAddress house = OpenLetter.HouseOf(friend.Best!.At!.Address);
        if (_openNo.Contains(house) || _friends.Values.Count(f => f is { Open: true, IsIn: true, GoesAt: < 0 } && !Plays(f)) >= MostUnseated) return false;
        if (!_visits.TryGetValue(house, out List<long>? all)) { if (_visits.Count > 500) _visits.Clear(); _visits[house] = all = []; }
        all.RemoveAll(v => now - v > VisitsIn);
        if (all.Count >= MostVisits) return false;
        all.Add(now);
        return true;
    }
}
