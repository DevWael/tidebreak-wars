using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

// The ways to the friends: which are tried, which one is taken, and what happens when it breaks. docs/far-friends.md
public sealed partial class FarCarrier
{
    private const int Troubled = 900;                               // milliseconds without a word on the way that is taken
    private const int ForgetsAfter = 10 * 60_000;

    private Friend? Know(ReadOnlySpan<byte> key, long now)
    {
        ulong id = FarLock.IdOf(key);
        if (_friends.TryGetValue(id, out Friend? friend)) return friend;
        if (_friends.Count >= MostFriends)
        {
            // Nobody who has shown that he is there has to go for somebody who has not.
            if (_friends.Values.Where(f => f.Best == null).MinBy(f => f.HeardAt) is not { } silent) return null;
            Forget(silent);
        }
        if (_own.With(key, _keys!.Pair) is not { } two) return null;
        friend = new Friend(id, key.ToArray(), two.Out, two.In);
        if (_former.Remove(id, out Heard heard)) friend.Heard = heard;
        _friends.Add(id, friend);
        friend.LostAt = now;
        Note($"{Short(id)} is somebody with the code");
        return friend;
    }

    private void Forget(Friend friend)
    {
        _friends.Remove(friend.Id);
        if (_former.Count > 200) _former.Clear();
        _former[friend.Id] = friend.Heard;
        friend.Dispose();
    }

    private Way WayTo(Friend friend, IPEndPoint? at, ulong by, long now)
    {
        foreach (Way one in friend.Ways) if (one.By == by && (at == null ? one.At == null : at.Equals(one.At))) return one;
        if (friend.Ways.Count >= MostWays) friend.Ways.Remove(friend.Ways.Where(w => w != friend.Best).OrderBy(w => w.AnsweredAt).ThenByDescending(w => w.Tries).First());
        var way = new Way(at, by) { Next = now };
        friend.Ways.Add(way);
        return way;
    }

    private void Learn(Friend friend, IPEndPoint place, long now)
    {
        place = UdpCarrier.Plain(place);
        byte first = place.Address.GetAddressBytes()[0];
        if (IPAddress.IsLoopback(place.Address) || place.AddressFamily == AddressFamily.InterNetwork && first is 0 or >= 224 || place.Address.IsIPv6Multicast || place.Address.IsIPv6LinkLocal) return;
        WayTo(friend, place, 0, now);
    }

    private void SawMe(IPEndPoint me, long now)
    {
        me = UdpCarrier.Plain(me);
        if (_here.Contains(me.Address) || HouseCall.IsOfHouse(me.Address) && !_settings.Everywhere) return;
        if (_seenAs.Count > 20) _seenAs.Remove(_seenAs.MinBy(s => s.Value).Key);
        _seenAs[me] = now;
    }

    private void Answered(Friend friend, Way way, double trip, long now)
    {
        trip = Math.Clamp(trip, 0, 5000);
        way.Trip = way.AnsweredAt < 0 ? trip : way.Trip + (trip - way.Trip) / 4;
        (way.AnsweredAt, way.HeardAt) = (now, now);
        if (way.At != null) _calls.Remove(way.At);
        Choose(friend, now);
    }

    private static bool InTrouble(Way way, long now) => now - Math.Max(way.AnsweredAt, way.HeardAt) > Troubled + Math.Min(1000, 2 * way.Trip);

    // The quickest one that works. Another one has to be clearly better, or the letters would jump from one to the other for ever.
    private void Choose(Friend friend, long now)
    {
        Way? before = friend.Best;
        bool trouble = before == null || InTrouble(before, now);
        Way? best = friend.Ways.Where(w => w.AnsweredAt >= 0 && now - w.AnsweredAt < (trouble ? 1500 + 2 * w.Trip : 12_000) && (w.Direct || _friends.TryGetValue(w.By, out Friend? by) && by.Best is { Direct: true })).MinBy(w => w.Score);
        if (before != null && !trouble && best != null && best != before && before.Direct == best.Direct && best.Trip > before.Trip * 0.7 - 4) best = before;
        if (best == null && before != null && now - Math.Max(before.AnsweredAt, before.HeardAt) < 6000 && (before.Direct || _friends.ContainsKey(before.By))) best = before; // nothing better is there yet
        if (best == before) return;
        friend.Best = best;
        if (best == null) friend.LostAt = now;
        Note(best == null ? $"{Short(friend.Id)} is not reached any more" : $"{Short(friend.Id)} {Kind(best)}, {best.Trip:F0} ms there and back");
    }

    private static int PauseAfter(int tries) => tries < 8 ? 250 : tries < 20 ? 500 : 1000;
    private const int CallsFor = 25_000;

    /// <summary>Somebody with the code may be at this address. He is called until he answers, or for 25 seconds.</summary>
    public void KnockAt(IPEndPoint at)
    {
        at = UdpCarrier.Plain(at);
        long now = _clock();
        if (_calls.TryGetValue(at, out Call? known)) { if (now - known.Since > CallsFor) _calls[at] = new Call { Since = now, Next = now }; return; }
        if (_friends.Values.Any(f => f.Ways.Any(w => at.Equals(w.At) && w.AnsweredAt >= 0 && now - w.AnsweredAt < 20_000))) return;
        if (_calls.Count >= MostCalls) _calls.Remove(_calls.MinBy(c => c.Value.Since).Key);
        _calls[at] = new Call { Since = now, Next = now };
    }

    private void FoundInBook(IPEndPoint at)
    {
        if (_book.Seen.Contains(at) || at.Equals(_door?.Outside)) { if (!_settings.Everywhere) return; }
        if (!_calls.ContainsKey(at)) Note($"the phone book names {Mask(at)}");
        Found = true;
        KnockAt(at);
        // Some routers open a new door for everybody, and count: the next ones are the numbers behind the last one.
        if (!_doors.TryGetValue(at.Address, out var doors)) { if (_doors.Count > 50) _doors.Clear(); _doors[at.Address] = doors = []; }
        if (!doors.Add(at.Port) || doors.Count < 3 || doors.Max - doors.Min > 64) return;
        for (int next = doors.Max + 1; next <= Math.Min(65535, doors.Max + 12); next++) KnockAt(new IPEndPoint(at.Address, next));
    }

    private readonly Dictionary<IPAddress, SortedSet<int>> _doors = [];

    // --- All the time ---

    private void Tend(long now)
    {
        if (now - _tended < 15) return;
        _tended = now;
        if (_began < 0) _began = now;
        if (_keys == null)
        {
            if (!_making.IsCompletedSuccessfully) return;
            _keys = _making.Result;
            _knock = new AesGcm(_keys.Knock, FarLock.TagLength);
            Note("the key of the code is made");
        }
        if (now / 1000 != _second) { _second = now / 1000; _answered.Clear(); }
        if (now - _hereAt > 5000) { _hereAt = now; _here = _settings.Here(); }
        TendBook(now);
        CallHouse(now);
        foreach ((IPEndPoint at, Call call) in _calls.ToArray())
        {
            if (now < call.Next) continue;
            if (now - call.Since > CallsFor) { if (now - call.Since > 2 * CallsFor) _calls.Remove(at); continue; }
            call.Next = now + PauseAfter(call.Tries++);
            SendKnock(at, false, call.Token, 0);
        }
        foreach (Friend friend in _friends.Values.ToArray()) TendFriend(friend, now);
        if (now - _told1 >= 200) { _told1 = now; Introduce(now); }
    }

    private long _askedHelp = -100_000, _helpsUntil = -1;

    private void TendBook(long now)
    {
        bool alone = !_friends.Values.Any(f => f.Best != null);
        bool wants = Seeks && (Leads || alone) && (_settings.Roots.Length > 0 || _settings.Good.Length > 0);
        // The host cannot reach somebody who stands in the book. Perhaps another friend can: he writes himself down beside the host, and the letters go through him.
        if (Leads && wants && now - _askedHelp > 5000 && _calls.Values.Any(c => now - c.Since is > 3000 and < CallsFor))
        {
            _askedHelp = now;
            foreach (Friend friend in _friends.Values) if (friend.Best is { } way) Tell(friend, way, Inside.Help, []);
        }
        bool helps = !Leads && !wants && now < _helpsUntil && (_settings.Roots.Length > 0 || _settings.Good.Length > 0);
        wants |= helps;
        if (wants && !_book.Runs) _book.Begin(Leads || helps ? _keys!.HostName : _keys!.GuestName, Leads || helps ? _keys.GuestName : _keys.HostName, _here.Any(a => a.AddressFamily == AddressFamily.InterNetworkV6), now);
        else if (!wants && _book.Runs) _book.End();
        if (wants && _settings.AsksRouter && !_doorAsked) { _doorAsked = true; _door = HomeDoor.Ask(Port, NoteLater); }
        while (_later.TryDequeue(out string? said)) Note(said);
        if (_door?.Outside is { } outside && !_doorKnown) { _doorKnown = true; _book.Door = outside.Port; _book.SayAgain(); }
        // Somebody of the house whom a friend far away cannot reach: for that one he has to know how he looks from outside.
        if (!_book.Runs && !_seenAs.Keys.Concat(_book.Seen).Any() && (_settings.Roots.Length > 0 || _settings.Good.Length > 0) && _friends.Values.Any(f => f.Best is not { Direct: true } && f.Ways.Any(w => w.Tries > 6 && w.At != null && _settings.MayBeOutside(w.At)))) _book.Greet(now);
        _book.Look(now);
    }

    private void TendFriend(Friend friend, long now)
    {
        if (friend.GoesAt >= 0) { if (now >= friend.GoesAt) Forget(friend); return; }
        // Through every friend who reaches him there is a way too.
        foreach (Friend between in _friends.Values) if (between != friend && between.Best is { Direct: true } && between.Near.Contains(friend.Id)) WayTo(friend, null, between.Id, now);
        if (friend.Best is { } taken && InTrouble(taken, now)) Choose(friend, now);
        if (friend.Best == null && now - Math.Max(friend.LostAt, friend.HeardAt) > ForgetsAfter) { Forget(friend); return; }
        bool hurry = friend.Best == null || InTrouble(friend.Best, now);
        foreach (Way way in friend.Ways)
        {
            bool known = way.AnsweredAt >= 0;
            if (hurry && known && way.Next - now > 250) way.Next = now;
            if (now < way.Next || way.At == null && !(_friends.TryGetValue(way.By, out Friend? by) && by.Best is { Direct: true })) continue;
            Ping(friend, way, now);
            way.Tries++;
            way.Next = now + (way == friend.Best && !hurry ? 1000 : known && !hurry ? 4000 : known && now - way.AnsweredAt < 30_000 ? 250
                : way.Tries < 12 ? 250 : way.Tries < 40 && friend.Best is not { Direct: true } ? 500 : friend.Best is { Direct: true } ? 20_000 : 3000);
        }
        // He may have forgotten me, or has never heard of me: then only a knock tells him who I am.
        if (friend.Best == null && now - friend.HeardAt > 2000) foreach (Way way in friend.Ways) if (way.At is { } at && way.Tries is > 4 and < 60) { if (!_calls.ContainsKey(at)) KnockAt(at); }
    }

    /// <summary>Two friends who do not reach each other hear of each other, both at the same moment.</summary>
    private void Introduce(long now)
    {
        Friend[] here = [.. _friends.Values.Where(f => f.GoesAt < 0 && f.Best is { Direct: true })];
        foreach (Friend one in here)
            foreach (Friend other in here)
            {
                if (one.Id >= other.Id || one.Near.Contains(other.Id) && other.Near.Contains(one.Id)) continue;
                var told = _told.GetValueOrDefault((one.Id, other.Id));
                if (now < told.Next) continue;
                if (_told.Count > 500) _told.Clear();
                _told[(one.Id, other.Id)] = (told.Times + 1, now + (told.Times < 20 ? 1000 : 10_000));
                TellOf(one, other);
                TellOf(other, one);
            }
    }

    private void TellOf(Friend to, Friend about)
    {
        IEnumerable<IPEndPoint> all = about.Places.Prepend(about.Best!.At!);
        // Somebody in my house whom nobody outside has seen yet: most routers keep the number of the door.
        if (HouseCall.IsOfHouse(about.Best!.At!.Address)) all = all.Concat(_seenAs.Keys.Concat(_book.Seen).Where(s => s.AddressFamily == AddressFamily.InterNetwork).Select(s => s.Address).Distinct().Take(1).Select(a => new IPEndPoint(a, about.Best.At.Port)));
        IPEndPoint[] places = [.. all.Distinct().Take(MostPlaces + 1)];
        var parcel = new Parcel().Raw(about.Key).Yes(about.Leads).Num(places.Length);
        foreach (IPEndPoint place in places) parcel.Put(place);
        Tell(to, to.Best!, Inside.Tell, parcel.Written);
    }
}
