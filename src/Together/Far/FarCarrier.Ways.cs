using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

// The ways to the friends: which are tried, which one is taken, and what happens when it breaks. docs/far-friends.md
public sealed partial class FarCarrier
{
    private const int Troubled = 900;                               // milliseconds without a word on the way that is taken
    private const int ForgetsAfter = 10 * 60_000;

    private const int MostStrangers = 12, MostFromOne = 3;

    /// <param name="shown">He has answered from this address himself. Of whom only somebody tells nobody has to go for him.</param>
    private Friend? Know(ReadOnlySpan<byte> key, long now, IPAddress? shown, bool open = false)
    {
        ulong id = FarLock.IdOf(key);
        if (_friends.TryGetValue(id, out Friend? friend)) return friend;
        // A new key costs a piece of a millisecond, and one computer could draw them by the thousand.
        if (_drawn.Second != now / 1000) { _drawn = (now / 1000, 0); _drawnBy.Clear(); }
        IPAddress by = shown ?? IPAddress.None;
        if (_drawn.Keys >= 16 || _drawnBy.GetValueOrDefault(by) >= (shown == null ? 6 : 2)) return null;
        _drawn.Keys++;
        _drawnBy[by] = _drawnBy.GetValueOrDefault(by) + 1;
        // Who belongs to the table never goes for a stranger, and strangers have few places. One address has only some of them.
        Friend[] strangers = [.. _friends.Values.Where(f => !f.IsIn)];
        if (shown != null && !_settings.LetsAllIn && strangers.Count(f => f.Ways.Any(w => shown.Equals(w.At?.Address))) >= MostFromOne) return null;
        if (strangers.Length >= MostStrangers || _friends.Count >= MostFriends + MostStrangers)
        {
            // Whoever is shown to the host stays. Of the others the one goes who has been here the longest: a friend needs his place only for a moment, to show who he is.
            ulong[] seen = [.. Knocks.Select(k => k.Id), _chosen];
            if (shown == null || strangers.Where(f => !seen.Contains(f.Id)).MinBy(f => f.Best == null ? 0 : f.Since) is not { } old) return null;
            Forget(old);
        }
        if (_own.With(key) is not { } two) return null;
        friend = new Friend(id, key.ToArray(), two.Out, two.In) { Open = open || Code.IsOpen };
        if (_former.Remove(id, out Heard heard)) friend.Heard = heard;
        friend.Since = now;
        _friends.Add(id, friend);
        friend.LostAt = now;
        Note($"{Short(id)} comes");
        return friend;
    }

    private (long Second, int Keys) _drawn;
    private readonly Dictionary<IPAddress, int> _drawnBy = [];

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
        if (!friend.IsIn && friend.Ways.Count(w => w.AnsweredAt < 0) > 4) return way; // a stranger has not so many: this one is not kept
        friend.Ways.Add(way);
        return way;
    }

    private void Learn(Friend friend, IPEndPoint place, long now)
    {
        place = UdpCarrier.Plain(place);
        if (friend.Ways.Any(w => place.Equals(w.At)) || !MayBeCalled(place)) return;
        // Nobody needs many addresses in a minute. Else a friend could send me against half the internet.
        if (friend.New.Minute != now / 60_000) friend.New = (now / 60_000, 0);
        if (++friend.New.Count > 40) return;
        WayTo(friend, place, 0, now);
    }

    // An address of a house is one only when this computer is in it, and no service of anybody is called.
    private bool MayBeCalled(IPEndPoint place) => _settings.Everywhere ? !IPAddress.IsLoopback(place.Address) : _settings.MayBeOutside(place) || place.Port >= 1024 && !IPAddress.IsLoopback(place.Address) && HouseCall.IsBeside(place.Address);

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
        (way.AnsweredAt, way.HeardAt, way.Tries) = (now, now, 0);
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
    private const int CallsFor = 25_000, CallsSlowly = 3000;

    /// <summary>Somebody with the code may be at this address. He is called until he answers: quickly for 25 seconds, then every three seconds as long as somebody names him.</summary>
    public void KnockAt(IPEndPoint at) => KnockAt(at, null);

    private bool KnockAt(IPEndPoint at, IPEndPoint? teller, Door door = Door.Code)
    {
        at = UdpCarrier.Plain(at);
        long now = _clock();
        if (_calls.TryGetValue(at, out Call? known)) { known.NamedAt = now; return true; }
        if (_friends.Values.Any(f => f.Ways.Any(w => at.Equals(w.At) && w.AnsweredAt >= 0 && now - w.AnsweredAt < 20_000))) return false;
        // A liar in the phone book gets six, and not the place of those whom others name.
        if (teller != null && _calls.Values.Count(c => teller.Equals(c.Teller)) >= 6) return false;
        if (_calls.Count >= MostCalls)
        {
            if (_calls.Where(c => now - c.Value.Since > CallsFor).ToArray() is not { Length: > 0 } old) return false;
            _calls.Remove(old.MinBy(c => c.Value.NamedAt).Key);
        }
        _calls[at] = new Call { Since = now, Next = now, NamedAt = now, Teller = teller, Door = door };
        return true;
    }

    private void FoundInBook(IPEndPoint at, IPEndPoint teller, byte[] name)
    {
        IsNamed = true;
        if (_role == 4) { _taken = true; return; }
        if (!_settings.Everywhere && at.AddressFamily == AddressFamily.InterNetworkV6 && _here.Any(h => h.AddressFamily == AddressFamily.InterNetworkV6 && h.GetAddressBytes().AsSpan(0, 8).SequenceEqual(at.Address.GetAddressBytes().AsSpan(0, 8)))) return; // into the own house nobody is sent by a stranger
        if (!_calls.ContainsKey(at) && _doors.GetValueOrDefault(at.Address)?.Contains(at.Port) != true) Note($"the phone book names {Mask(at)}");
        Found = true;
        Door door = _circle != null && _circleOthers.Prepend(_circle.Names).Any(n => n.Guest.AsSpan().SequenceEqual(name)) ? Door.Circle : Door.Code;
        if (!KnockAt(at, teller, door)) return;
        // Some routers open a new door for everybody, and count: the next ones are the numbers behind the last one.
        if (!_doors.TryGetValue(at.Address, out var doors)) { if (_doors.Count > 50) _doors.Clear(); _doors[at.Address] = doors = []; }
        if (!doors.Add(at.Port) || doors.Count is < 3 or > 12 || doors.Max - doors.Min > 64 || _guessed.Any(_calls.ContainsKey) && !_guessFor.Equals(at.Address)) return;
        _guessFor = at.Address;                                     // one router at a time
        foreach (IPEndPoint old in _guessed.Where(_calls.ContainsKey).Where(g => g.Address.Equals(at.Address) && g.Port <= doors.Max)) _calls.Remove(old);
        for (int next = doors.Max + 1; next <= Math.Min(65535, doors.Max + 12); next++) { var guess = new IPEndPoint(at.Address, next); if (_guessed.Count < 200) _guessed.Add(guess); KnockAt(guess, null, door); }
    }

    private IPAddress _guessFor = IPAddress.None;
    private readonly HashSet<IPEndPoint> _guessed = [];
    private readonly Dictionary<IPAddress, SortedSet<int>> _doors = [];

    // --- All the time ---

    private void Tend(long now)
    {
        if (now - _tended < 15) return;
        _tended = now;
        if (_began < 0) _began = now;
        // While the keys of another code are made the friends at the table go on.
        if (_keys == null && !_making.IsCompletedSuccessfully)
        {
            foreach (Friend friend in _friends.Values.ToArray()) TendFriend(friend, now);
            return;
        }
        if (_keys == null)
        {
            _keys = _making.Result;
            _knock = new AesGcm(_keys.Knock, FarLock.TagLength);
            Note("the key of the code is made");
        }
        if (now / 1000 != _second) { _second = now / 1000; _answered.Clear(); }
        if (now - _hereAt > 5000) { _hereAt = now; _here = _settings.Here(); }
        TendBook(now);
        CallHouse(now);
        TendOpen(now);
        foreach ((IPEndPoint at, Call call) in _calls.ToArray())
        {
            if (now < call.Next) continue;
            bool slow = now - call.Since > CallsFor;
            if (slow && now - call.NamedAt > 30_000) { _calls.Remove(at); continue; }
            if (!MayTry(now)) break;
            call.Next = now + (slow ? CallsSlowly : PauseAfter(call.Tries++));
            call.SentAt = now;
            SendKnock(at, false, call.Token, call.Cookie, call.Door);
        }
        foreach (Friend friend in _friends.Values.ToArray()) { TendFriend(friend, now); TendDoor(friend, now); }
        if (now - _told1 >= 200) { _told1 = now; Introduce(now); }
    }

    private int _role;
    private bool _asksOthers;
    private Task<FarNames[]>? _others;
    private FarNames[] _circleOthers = [];
    private FarKeys? _circle;
    private AesGcm? _circleKnock;
    private const int HelpsOn = 180_000;                            // so long letters are passed on for somebody at the door: the host may be slow with his answer
    private long _askedHelp = -100_000, _helpsUntil = -1;

    private void TendBook(long now)
    {
        bool wants = Seeks && (Leads || Host == null) && (!Quiet || HasFar) && (_settings.Roots.Length > 0 || _settings.Good.Length > 0);
        // The host cannot reach somebody who stands in the book. Perhaps another friend can: he writes himself down beside the host, and the letters go through him.
        // Then whoever wants to come sees his address, so the host is asked first.
        if (Leads && wants && now - _askedHelp > 5000 && (now < _mayHelpUntil || _settings.LetsAllIn && NeedsHelp(now)))
        {
            _askedHelp = now;
            foreach (Friend friend in _friends.Values) if (friend is { IsIn: true, Best: { } way }) Tell(friend, way, Inside.Help, []);
        }
        bool helps = !Leads && !wants && now < _helpsUntil && (_settings.Roots.Length > 0 || _settings.Good.Length > 0);
        wants |= helps;
        // Who becomes the host stands under another name from then on. And who misses somebody in the middle of a match looks for another host too: perhaps the match goes on there.
        int role = !wants ? 0 : Leads ? MissesHost ? 2 : _checks ? 4 : 1 : helps ? 1 : 3;
        if (role != _role && _book.Runs) _book.End();
        _role = role;
        if (wants && !_book.Runs)
        {
            bool six = _here.Any(a => a.AddressFamily == AddressFamily.InterNetworkV6);
            FarNames today = _keys!.Names;
            (_checkedAt, _taken) = (now, false);
            // Those whom I know already look for me under a name of their own.
            FarNames? friends = role is 1 or 2 && Leads ? (_circle = FarKeys.OfCircle(_guests.OwnCircle, Day)).Names : null;
            _circleKnock?.Dispose();
            _circleKnock = friends == null ? null : new AesGcm(_circle!.Knock, FarLock.TagLength);
            _book.Begin([.. role switch { 3 => [today.Guest], 4 => [], _ => new[] { today.Host } }, .. friends != null ? [friends.Host] : Array.Empty<byte[]>()],
                [.. role switch { 1 => [today.Guest], 2 => [today.Guest, today.Host], _ => new[] { today.Host } }, .. friends != null ? [friends.Guest] : Array.Empty<byte[]>()],
                six, now);
            _asksOthers = false;
        }
        else if (!wants && _book.Runs) _book.End();
        if (wants && _settings.AsksRouter && !_doorAsked) { _doorAsked = true; _door = new HomeDoor(Port, NoteLater); }
        while (_later.TryDequeue(out string? said)) Note(said);
        if (_door?.Outside is { } outside && !_doorKnown) { _doorKnown = true; _book.Door = outside.Port; _book.SayAgain(); }
        // Somebody of the house whom a friend far away cannot reach: for that one he has to know how he looks from outside.
        if (!_book.Runs && !_seenAs.Keys.Concat(_book.Seen).Any() && (_settings.Roots.Length > 0 || _settings.Good.Length > 0) && _friends.Values.Any(f => f.Best is not { Direct: true } && f.Ways.Any(w => w.Tries > 6 && w.At != null && _settings.MayBeOutside(w.At)))) _book.Greet(now);
        // Nobody is found: perhaps a clock is wrong, or the evening began yesterday.
        if (role is 1 or 2 or 3 && _book.Runs && !_asksOthers && _book.Since(now) > 6000)
        {
            if (_others == null) { _others = Code.Others(Day); _settings.Works?.Invoke(_others); }
            if (_others.IsCompletedSuccessfully)
            {
                _asksOthers = true;
                _circleOthers = role == 3 || _circle == null ? [] : FarKeys.OthersOfCircle(_guests.OwnCircle, Day);
                _book.Also([.. _others.Result.Select(n => role == 3 ? n.Host : n.Guest), .. _circleOthers.Select(n => n.Guest)], now);
            }
        }
        _book.Look(now);
        if (_checks) Check(now, wants);
    }

    // So many letters leave in a second at most for addresses where nobody has answered yet, whoever has named them.
    private (long Second, int Count) _tries;
    private bool MayTry(long now)
    {
        if (_tries.Second != now / 1000) _tries = (now / 1000, 0);
        return ++_tries.Count <= 90;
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
            if (!known && (!friend.IsIn || friend.Open) && way.Tries > 24) continue;
            if (!known && friend.Open && !way.Proven && way.At is { } unknown && way.Next <= now && !MayAsk(unknown.Address)) { way.Next = now + 5000; continue; }
            if (hurry && known && way.Next - now > 250) way.Next = now;
            if (now < way.Next || way.At == null && !(_friends.TryGetValue(way.By, out Friend? by) && by.Best is { Direct: true })) continue;
            if (!known && !MayTry(now)) break;
            Ping(friend, way, now);
            way.Tries++;
            way.Next = now + (way == friend.Best && !hurry ? 1000 : known && !hurry ? 4000 : known && now - way.AnsweredAt < 30_000 ? 250
                : way.Tries < 12 ? 250 : way.Tries < 40 && friend.Best is not { Direct: true } ? 500 : friend.Best is { Direct: true } ? 20_000 : 3000);
        }
        // He may have forgotten me, or has never heard of me: then only a knock tells him who I am.
        if (friend.Best == null && now - friend.HeardAt > 2000) foreach (Way way in friend.Ways) if (way.At is { } at && way.Tries is > 4 and < 60 && (!friend.Open || way.AnsweredAt >= 0)) { if (!_calls.ContainsKey(at)) KnockAt(at, null, friend.Open && !Code.IsOpen ? Door.Open : Door.Code); }
    }

    /// <summary>Two friends who do not reach each other hear of each other, both at the same moment.</summary>
    private void Introduce(long now)
    {
        Friend[] here = [.. _friends.Values.Where(f => f.GoesAt < 0 && (!f.Open || Leads && Plays(f)) && (Leads ? f.IsIn && !f.OnlyHost && f.Best != null : f.Best is { Direct: true }))];
        bool helps = !Leads && now < _helpsUntil + HelpsOn;
        foreach (Friend one in here)
            foreach (Friend other in here)
            {
                if (one.Id >= other.Id || !(one.IsIn && other.IsIn || helps && (one.IsIn && one.Leads || other.IsIn && other.Leads)) || (one.IsIn && other.IsIn ? one.NearIn.Contains(other.Id) && other.NearIn.Contains(one.Id) : one.Near.Contains(other.Id) && other.Near.Contains(one.Id))) continue;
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
        // Strangers hear only where somebody has really answered, and nothing of the inside of a house.
        bool open = to.Open || about.Open;
        IEnumerable<IPEndPoint> all = to.IsIn && !open ? about.Places : [];
        if (about.Best!.At is { } at && !(open && HouseCall.IsOfHouse(at.Address) && !_settings.Everywhere)) all = all.Prepend(at);
        // Somebody in my house whom nobody outside has seen yet: most routers keep the number of the door.
        if (about.Best.At is { } home && HouseCall.IsOfHouse(home.Address)) all = all.Concat(_seenAs.Keys.Concat(_book.Seen).Where(s => s.AddressFamily == AddressFamily.InterNetwork).Select(s => s.Address).Distinct().Take(1).Select(a => new IPEndPoint(a, home.Port)));
        IPEndPoint[] places = [.. all.Distinct().Take(MostPlaces + 1)];
        var parcel = new Parcel().Raw(about.Key).Yes(about.Leads).Yes(about.IsIn).Raw(about.Print == "" ? new byte[FarSelf.PrintLength] : Convert.FromHexString(about.Print)).Text(to.IsIn ? about.Called : "").Num(places.Length);
        foreach (IPEndPoint place in places) parcel.Put(place);
        Tell(to, to.Best!, Inside.Tell, parcel.Written);
    }
}
