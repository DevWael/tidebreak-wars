using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

/// <summary>What happens now on the way to the friends.</summary>
public enum FarStage : byte { Asks, Calls, Here }

/// <summary>
/// Carries the letters of a match between friends who know the same code, wherever they are. To the match it looks like every other carrier, but its addresses are
/// names: each friend has one (<see cref="NameOf"/>), the same for all, and below it the quickest way that works is taken, also when it changes in the middle.
/// Every letter is locked. The code only finds the table: who is new knocks, and the host lets him in or not. docs/far-friends.md
/// </summary>
/// <remarks>On the wire: 0xE1 is a knock, locked with the key of the table, for two who do not know each other yet. 0xE2 is everything else, locked with the key of
/// these two: who sends it, its number, the letter. A letter that begins with "d" is from the phone book.</remarks>
public sealed partial class FarCarrier : ICarrier
{
    private const byte KnockMark = 0xE1, DataMark = 0xE2, Version = 3;
    private const int DataHead = 17, KnockLength = 1 + 12 + 1 + 1 + FarLock.PublicLength + 8 + 8 + 18 + FarLock.TagLength;
    private const int MostFriends = 16, MostWays = 24, MostCalls = 60, MostPlaces = 14;
    private enum Inside : byte { Letter, Ping, Pong, Tell, Carry, Carried, Farewell, Help, Hello, Forget }

    private sealed class Way(IPEndPoint? at, ulong by)
    {
        public bool Proven; public readonly IPEndPoint? At = at;
        public readonly ulong By = by;                              // the friend who passes the letters on, or 0
        public long AnsweredAt = -1, HeardAt = -1, Next;
        public int Tries;
        public double Trip = 1000;
        public bool Direct => At != null;
        public double Score => Trip + (Direct ? 0 : 10_000);        // through another friend only when there is no way of our own
    }

    private sealed class Friend(ulong id, byte[] key, AesGcm outward, AesGcm inward) : IDisposable
    {
        public readonly ulong Id = id;
        public readonly byte[] Key = key;
        public readonly AesGcm Out = outward, In = inward;
        public readonly IPEndPoint Name = NameOf(id);
        public Heard Heard = new();
        public readonly List<Way> Ways = [];
        public readonly Dictionary<ulong, (Way Way, long At)> Asked = [];
        public Way? Best;
        public bool Leads;
        public IPEndPoint[] Places = [];
        public HashSet<ulong> Near = [], NearIn = [];               // whom he reaches himself, and who of them belongs to the table for him
        public (long Minute, int Count) New;                         // addresses that somebody has told of him
        public long HeardAt, LostAt = -1, GoesAt = -1;
        public (long Second, int Bytes) Passed;                     // what I have passed on for him
        public string Print = "", Called = "";                       // who he is, as he has shown or a friend has told
        public long Since;
        public int Proofs;
        public bool OnlyHost;                                       // he leads the other half of a match, and plays nothing here
        public bool IsIn, Hailed;                                   // he belongs to the table; he has said who he is
        public DoorWord Word, Mine;                                 // what the host has said to me, and what I have said as the host
        public long HelloAt = -100_000, HailedAt = -1;
        public byte[]? Signed;                                      // my proof for him
        public KnockKind Knocks;
        public bool Open;                                           // a stranger of an open match: less is told to him, and less is believed
        public long InAt = -1;
        public Measure Sources = new(0.1, 6);                       // so many new addresses may his letters come from
        public void Dispose() { Out.Dispose(); In.Dispose(); }
    }

    private sealed class Call { public ulong Token = Number(), Cookie; public long Since, Next, SentAt, NamedAt; public int Tries; public IPEndPoint? Teller; public Door Door; }
    /// <summary>By which key somebody knocks: that of the code, that of friends from before, or the one that everybody gets who looks for an open match.</summary>
    private enum Door : byte { Code, Circle, Open }

    private readonly ICarrier _inner;
    private readonly Func<long> _clock;
    private readonly FarSettings _settings;
    private Task<FarKeys> _making;
    private readonly FarLock _own = new();
    private readonly FarSelf _self;
    private readonly FarGuests _guests;
    private readonly Dictionary<ulong, Friend> _friends = [];
    private readonly Dictionary<ulong, Heard> _former = [];         // what was heard of those who are forgotten: an old letter stays an old one
    private readonly Dictionary<IPEndPoint, Call> _calls = [];
    private readonly Dictionary<(ulong, ulong), (int Times, long Next)> _told = [];
    private readonly Dictionary<IPEndPoint, long> _seenAs = [];     // my addresses, as friends see them
    private readonly Dictionary<IPAddress, int> _answered = [];     // knocks in this second
    private readonly byte[] _box = new byte[2048], _open = new byte[2048];
    private readonly PhoneBook _book;
    private HomeDoor? _door;
    private bool _doorAsked, _doorKnown;
    private FarKeys? _keys;
    private AesGcm? _knock;
    private ulong _letters;                                         // my letters have one row of numbers, whoever gets them: so none is ever used twice with a key
    private long _second = -1, _tended = -1, _began = -1, _told1 = -1;
    private IPAddress[] _here = [];
    private long _hereAt = -100_000;
    private bool _gone;
    private HashSet<string> _atTable = [], _sentAway = [];          // who belongs to this table, and who does not any more: also for whoever leads it next

    public TableCode Code { get; private set; }
    public int Port => _inner.Port;
    /// <summary>My name for the others.</summary>
    public IPEndPoint Me { get; }
    /// <summary>I am the host of this table.</summary>
    public bool Leads { get; set; }
    /// <summary>How I am called at the door. Empty when I have not chosen a name.</summary>
    public string Called { get; set; } = "";
    /// <summary>Everybody in the same house may come: whoever asks from there is told the code, and nobody from there has to knock.</summary>
    public bool Near { get; set; }
    /// <summary>Somebody is missing, so the phone book is asked. Only the one who leads, or who has nobody yet, needs that.</summary>
    public bool Seeks { get; set; }
    /// <summary>I have taken a match of my own house out of the list: nobody outside is asked, before a friend from outside is at the table.</summary>
    public bool Quiet { get; init; }
    /// <summary>Two halves of a match can have a host each. This is the one whom I want to go to.</summary>
    public IPEndPoint? Prefers { get; init; }
    /// <summary>Somebody of this match is missing, and perhaps he leads it on without me.</summary>
    public bool MissesHost { get; set; }
    /// <summary>Others who lead a match at this table.</summary>
    public IEnumerable<IPEndPoint> OtherHosts => _friends.Values.Where(f => f.IsIn && !f.Open && f.Leads && f.GoesAt < 0 && f.Best != null).Select(f => f.Name);
    /// <summary>Somebody has answered a call, or stands in the phone book.</summary>
    public bool Found { get; private set; }

    /// <summary>The code opens nothing before its key is made, which takes a third of a second beside the game.</summary>
    public FarCarrier(ICarrier inner, TableCode code, Func<long>? clock = null, FarSettings? settings = null, IEnumerable<IPEndPoint>? knocks = null)
    {
        (_inner, Code, _clock, _settings) = (inner, code, clock ?? (() => Environment.TickCount64), (settings ?? FarSettings.Usual) with { Port = inner.Port });
        (_self, _guests) = (_settings.Self ?? FarSelf.New(), _settings.Guests ?? new FarGuests());
        _settings = _settings with { Self = _self, Guests = _guests }; // the same ones after a break
        _making = code.Keys(Day);
        _settings.Works?.Invoke(_making);
        Me = NameOf(_own.Id);
        _book = new PhoneBook((to, letter) => _inner.Send(to, letter), FoundInBook, Note, _settings);
        foreach (IPEndPoint at in knocks ?? []) KnockAt(at);
    }

    /// <summary>The keys of the code are made. Before that nobody can be looked for.</summary>
    public bool IsReady => _keys != null;
    private int Day => _settings.Today ?? TableCode.Today;

    /// <summary>The address that stands for a friend: one that nobody has in a real network. All have the same for him.</summary>
    internal static IPEndPoint NameOf(ulong id)
    {
        Span<byte> address = stackalloc byte[16];
        ((ReadOnlySpan<byte>)[0xFD, (byte)'T', (byte)'B', (byte)'W', 0, 0, 0, 1]).CopyTo(address); // fd: one that is never sent into the internet
        BinaryPrimitives.WriteUInt64LittleEndian(address[8..], id);
        return new IPEndPoint(new IPAddress(address), 1);
    }

    private static ulong Number() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));

    // --- What the match sees ---

    /// <summary>The name of the host, or null while nobody knows him.</summary>
    public IPEndPoint? Host => Leads ? null : Prefers is { } first && (FriendAt(first) is { IsIn: true, Leads: true, Best: not null } || _clock() - _began < 6000) ? FriendAt(first) is { IsIn: true, Leads: true, Best: not null } ? first : null : _friends.Values.Where(f => f.IsIn && f.Leads && f.GoesAt < 0 && f.Best != null).MaxBy(f => f.HeardAt)?.Name;
    public FarStage Stage => _friends.Values.Any(f => f.Best != null) ? FarStage.Here : Found || _friends.Count > 0 ? FarStage.Calls : FarStage.Asks;
    /// <summary>The phone book is silent: nobody far away can find this table.</summary>
    public bool BookIsSilent => _book.Runs && !_book.Answers && _book.Since(_clock()) > 8000 && !_friends.Values.Any(f => f.Best != null);
    /// <summary>For tools/far_check.sh: what the phone book and the router have said.</summary>
    internal bool IsWritten => _book.Written;
    internal bool BookAnswers => _book.Answers;
    internal bool IsNamed { get; private set; }
    internal bool? EachAnotherDoor => _book.EachAnotherDoor;
    internal bool HasDoor => _door?.Outside != null;
    /// <summary>Those of the phone book who have answered. The next match begins with them.</summary>
    public IEnumerable<IPEndPoint> Good => _book.Good;
    /// <summary>How the way to a friend goes: for the page and the report.</summary>
    public bool IsThroughFriend(IPEndPoint name) => FriendAt(name)?.Best is { Direct: false };
    /// <summary>Somebody is reached who is not in this house.</summary>
    public bool HasFar => _friends.Values.Any(f => f.IsIn && f.Best is { } way && (way.At == null || !HouseCall.IsOfHouse(way.At.Address)));
    public bool IsReached(IPEndPoint name) => FriendAt(name)?.Best != null;

    /// <summary>How many of these friends somebody cannot reach by himself. Who reaches all is the best next host.</summary>
    public int Misses(IPEndPoint name, IEnumerable<IPEndPoint> others) => FriendAt(name) is not { } friend ? 0 : others.Count(o => !o.Equals(name) && !friend.Near.Contains(IdOf(o)));

    private static ulong IdOf(IPEndPoint name) => name.Address.GetAddressBytes() is { Length: 16 } all ? BinaryPrimitives.ReadUInt64LittleEndian(all.AsSpan(8)) : 0;
    private Friend? FriendAt(IPEndPoint name) => name.Port == 1 && _friends.TryGetValue(IdOf(name), out Friend? friend) && friend.Name.Equals(name) ? friend : null;

    public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) { if (FriendAt(to) is { IsIn: true, Best: { } way } friend) Tell(friend, way, Inside.Letter, letter); }

    public int Receive(Span<byte> into, out IPEndPoint from)
    {
        long now = _clock();
        Tend(now);
        // Letters that are nothing for the match are not counted by it. So many of them at once are a flood, and the game goes on drawing.
        for (int n = 0; n < 400 && _inner.Receive(_box, out IPEndPoint at) is >= 0 and var length; n++)
            try { if (Hear(_box.AsSpan(0, length), at, now, into, out from) is >= 0 and var found) return found; }
            catch (BadParcelException) { }
        from = null!;
        return -1;
    }

    public void Dispose()
    {
        if (_gone) return;
        _gone = true;
        foreach (Friend friend in _friends.Values) if (friend.Best is { } way) Tell(friend, way, Inside.Farewell, []);
        foreach (Friend friend in _friends.Values) friend.Dispose();
        _friends.Clear();
        _book.End();
        _house?.Dispose();
        if (_door?.Close() is { } closing) _settings.Works?.Invoke(closing);
        _inner.Dispose();
        _own.Dispose();
        _knock?.Dispose();
        _circleKnock?.Dispose();
        EndOpen();
    }

    /// <summary>Two friends meet in no network at all, beside the game. The first time all of this runs it takes thirty milliseconds, and nobody shall see them.</summary>
    public static void Warm()
    {
        _ = HouseCall.OwnNow();
        var village = new Village();
        TableCode code = TableCode.Draw();
        code.Make();
        using var one = new FarCarrier(village.House(), code, settings: new FarSettings { LetsAllIn = true }) { Leads = true };
        using var other = new FarCarrier(village.House(), code, settings: new FarSettings { LetsAllIn = true }, knocks: [new IPEndPoint(IPAddress.Loopback, 1)]);
        var box = new byte[2048];
        for (int n = 0; n < 100 && other.Host == null; n++) { one.Receive(box, out _); other.Receive(box, out _); Thread.Sleep(20); }
        one.Send(other.Me, "x"u8);
        other.Receive(box, out _);
    }

    /// <summary>When the game ends: a moment for the routers, to close what they have opened.</summary>
    public static void LastWords(int milliseconds = 1500) => HomeDoor.LastOnes(milliseconds);

    /// <summary>The same table once more, after a break: it begins with the addresses where everybody was.</summary>
    public FarCarrier Again(ICarrier inner, IPEndPoint? host = null) => new(inner, Code, _clock, _settings, _friends.Values.SelectMany(f => f.Ways.Where(w => w.AnsweredAt >= 0 && w.At != null).Select(w => w.At!)).Take(MostCalls)) { Seeks = Seeks, Prefers = host, _atTable = _atTable, _sentAway = _sentAway, _openNo = _openNo };

    /// <summary>For a test: somebody with a changed program says what he likes, with the right lock.</summary>
    internal void Shout(ReadOnlySpan<byte> inside) { foreach (Friend friend in _friends.Values) if (friend.Best is { } way) Tell(friend, way, (Inside)inside[0], inside[1..]); }

    // --- Letters go out ---

    private byte[] Seal(Friend friend, Inside kind, ReadOnlySpan<byte> what)
    {
        var letter = new byte[DataHead + 1 + what.Length + FarLock.TagLength];
        letter[0] = DataMark;
        BinaryPrimitives.WriteUInt64LittleEndian(letter.AsSpan(1), _own.Id);
        BinaryPrimitives.WriteUInt64LittleEndian(letter.AsSpan(9), _letters);
        Span<byte> nonce = stackalloc byte[12];
        BinaryPrimitives.WriteUInt64LittleEndian(nonce[4..], _letters++);
        Span<byte> plain = letter.AsSpan(DataHead, 1 + what.Length);
        plain[0] = (byte)kind;
        what.CopyTo(plain[1..]);
        friend.Out.Encrypt(nonce, plain, plain, letter.AsSpan(DataHead + plain.Length), letter.AsSpan(0, DataHead));
        return letter;
    }

    private void Tell(Friend friend, Way way, Inside kind, ReadOnlySpan<byte> what)
    {
        byte[] letter = Seal(friend, kind, what);
        if (way.At is { } at) { _inner.Send(at, letter); return; }
        if (!_friends.TryGetValue(way.By, out Friend? between) || between.Best is not { At: { } there }) return;
        _inner.Send(there, Seal(between, Inside.Carry, new Parcel().Long(friend.Id).Raw(letter).Written));
    }

    private void Ping(Friend friend, Way way, long now)
    {
        ulong token = Number();
        if (friend.Asked.Count > 200) foreach (ulong old in friend.Asked.Where(a => now - a.Value.At > 5000).Select(a => a.Key).ToArray()) friend.Asked.Remove(old);
        friend.Asked[token] = (way, now);
        // To an address from which nobody has answered goes no more than the question: somebody can have written a wrong sender on his letter.
        bool whole = way.AnsweredAt >= 0 || friend.Best == null && !friend.Open;
        // Who stands at the door hears of nobody. Only whoever passes letters on for him names the host, and him to the host.
        ulong[] near = !whole || friend.Open && !Plays(friend) ? [] : [.. _friends.Values.Where(f => f.GoesAt < 0 && (!f.Open || Plays(f)) && f.Best is { Direct: true } && (friend.IsIn ? f.IsIn || friend.Leads : f.IsIn && f.Leads)).OrderBy(f => f.IsIn ? 0 : 1).Select(f => f.Id)];
        IPEndPoint[] places = whole && friend is { IsIn: true, Open: false } ? Places() : [];
        var parcel = new Parcel().Long(token).Yes(Leads).Yes(whole).Num(near.Length).Num(near.Count(n => _friends[n].IsIn));
        foreach (ulong one in near) parcel.Long(one);
        parcel.Num(places.Length);
        foreach (IPEndPoint place in places) parcel.Put(place);
        parcel.Text(Leads && whole && friend is { IsIn: true, Open: false } ? Code.Text : "");
        parcel.Bytes(new byte[Math.Max(0, 28 - parcel.Length)]);     // the answer is never longer than the question
        Tell(friend, way, Inside.Ping, parcel.Written);
    }

    /// <summary>Where I may be found: in the house, in a private network, and outside as the router, the phone book and the friends say.</summary>
    private IPEndPoint[] Places()
    {
        IEnumerable<IPEndPoint> all = _here.Select(a => new IPEndPoint(a, Port));
        if (_door?.Outside is { } door) all = all.Append(door);
        return [.. all.Concat(_seenAs.OrderByDescending(s => s.Value).Select(s => s.Key).Take(4)).Concat(_book.Seen.Where(_settings.MayBeOutside).Take(3)).Distinct().Take(MostPlaces)];
    }

    private void SendKnock(IPEndPoint to, bool answer, ulong token, ulong echo, Door door)
    {
        if (KeyOf(door) is not { } key) return;
        var letter = new byte[KnockLength];
        letter[0] = KnockMark;
        RandomNumberGenerator.Fill(letter.AsSpan(1, 12));
        Span<byte> plain = letter.AsSpan(13, KnockLength - 13 - FarLock.TagLength);
        (plain[0], plain[1]) = (Version, (byte)((answer ? 1 : 0) | (Leads ? 2 : 0)));
        _own.Public.CopyTo(plain[2..]);
        Span<byte> rest = plain[(2 + FarLock.PublicLength)..];
        BinaryPrimitives.WriteUInt64LittleEndian(rest, token);
        BinaryPrimitives.WriteUInt64LittleEndian(rest[8..], echo);
        to.Address.MapToIPv6().TryWriteBytes(rest[16..], out _);     // so he learns how he looks from here
        BinaryPrimitives.WriteUInt16LittleEndian(rest[32..], (ushort)to.Port);
        key.Encrypt(letter.AsSpan(1, 12), plain, plain, letter.AsSpan(KnockLength - FarLock.TagLength), letter.AsSpan(0, 1));
        _inner.Send(to, letter);
    }

    // --- Letters come in ---

    /// <summary>The length of a letter for the match, or -1.</summary>
    private int Hear(ReadOnlySpan<byte> letter, IPEndPoint from, long now, Span<byte> into, out IPEndPoint name)
    {
        name = null!;
        if (letter.Length < 2 || _keys == null && letter[0] != DataMark) return -1;
        switch (letter[0])
        {
            case DataMark: return HearData(letter, from, null, now, into, out name);
            case OpenLetter.Mark: HearOpen(letter, from, now); break;
            case KnockMark when letter.Length == KnockLength: HearKnock(letter, from, now); break;
            case (byte)'d': _book.Hear(letter, from, now); _openBook?.Hear(letter, from, now); break;
            case (byte)'T': AnswerHouse(letter, from, now); break;
        }
        return -1;
    }

    private void HearKnock(ReadOnlySpan<byte> letter, IPEndPoint from, long now)
    {
        Span<byte> plain = stackalloc byte[KnockLength - 13 - FarLock.TagLength];
        Door door = Opens(_knock, letter, plain) ? Door.Code : Opens(_circleKnock, letter, plain) ? Door.Circle : Door.Open;
        if (door == Door.Open && (!Opens(_openKnock, letter, plain) || !MayKnock(from))) return;                       // he has no key. He hears nothing
        if (plain[0] != Version) return;
        bool answer = (plain[1] & 1) != 0, leads = (plain[1] & 2) != 0;
        ReadOnlySpan<byte> key = plain.Slice(2, FarLock.PublicLength), rest = plain[(2 + FarLock.PublicLength)..];
        if (FarLock.IdOf(key) == _own.Id) { _calls.Remove(from); return; } // I have called myself
        ulong token = BinaryPrimitives.ReadUInt64LittleEndian(rest), echo = BinaryPrimitives.ReadUInt64LittleEndian(rest[8..]);
        if (answer)
        {
            if (!_calls.TryGetValue(from, out Call? call) || call.Token != echo) return;
            call.Cookie = token;                                    // the next knock shows it, and then he knows me too
            call.Next = now;
            if (Know(key, now, from.Address, door == Door.Open) is not { } friend) return;
            (Found, friend.Leads) = (true, leads);
            if (!friend.Open && (friend.IsIn || !Leads && !_joined)) SawMe(new IPEndPoint(new IPAddress(rest.Slice(16, 16)), BinaryPrimitives.ReadUInt16LittleEndian(rest[32..])), now);
            Way proven = WayTo(friend, from, 0, now);
            proven.Proven = true;
            Answered(friend, proven, now - call.SentAt, now);
            return;
        }
        // The answer is as long as the question, and nobody gets many: a wrong sender cannot use me against somebody else.
        // And who sits at a table is silent for strangers: they have to go to the host.
        if (!Leads && _joined && now >= _helpsUntil && !_friends.ContainsKey(FarLock.IdOf(key))) return;
        if (MayAnswer(from.Address)) SendKnock(from, true, Cookie(from, key, now / 20_000), token, door);
        // A knock that somebody has recorded and sends again gets this answer, and leaves nothing behind. Only who has read an answer of mine at this address is somebody.
        if (echo == 0 || echo != Cookie(from, key, now / 20_000) && echo != Cookie(from, key, now / 20_000 - 1) || Know(key, now, from.Address, door == Door.Open) is not { } known) return;
        (Found, known.Leads) = (true, leads);
        WayTo(known, from, 0, now).Proven = true;                   // he has read what was sent to this address
    }

    private static bool Opens(AesGcm? key, ReadOnlySpan<byte> letter, Span<byte> plain)
    {
        if (key == null) return false;
        try { key.Decrypt(letter.Slice(1, 12), letter.Slice(13, plain.Length), letter[^FarLock.TagLength..], plain, letter[..1]); return true; }
        catch (CryptographicException) { return false; }
    }

    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(32);
    private ulong Cookie(IPEndPoint from, ReadOnlySpan<byte> key, long when) => BitConverter.ToUInt64(HMACSHA256.HashData(_secret, (byte[])[.. from.Address.GetAddressBytes(), .. BitConverter.GetBytes(from.Port), .. key, .. BitConverter.GetBytes(when)])) | 1;

    private int HearData(ReadOnlySpan<byte> letter, IPEndPoint? from, Friend? by, long now, Span<byte> into, out IPEndPoint name)
    {
        name = null!;
        int length = letter.Length - DataHead - FarLock.TagLength;
        if (length < 1 || length > _open.Length || !_friends.TryGetValue(BinaryPrimitives.ReadUInt64LittleEndian(letter[1..]), out Friend? friend)) return -1;
        ulong number = BinaryPrimitives.ReadUInt64LittleEndian(letter[9..]);
        if (number == ulong.MaxValue || friend.Heard.Knows(number)) return -1;
        Span<byte> nonce = stackalloc byte[12], open = _open.AsSpan(0, length);
        BinaryPrimitives.WriteUInt64LittleEndian(nonce[4..], number);
        try { friend.In.Decrypt(nonce, letter.Slice(DataHead, length), letter[^FarLock.TagLength..], open, letter[..DataHead]); }
        catch (CryptographicException) { return -1; }
        friend.Heard.Add(number);
        friend.HeardAt = now;
        if (from != null) _calls.Remove(from);                     // he knows me
        if (friend.Open && from != null && !friend.Ways.Any(w => from.Equals(w.At)) && !friend.Sources.Take(now)) return -1; // the address of a sender can be a wrong one, and each new one is asked back
        Way way = WayTo(friend, from, by?.Id ?? 0, now);
        way.HeardAt = now;
        ReadOnlySpan<byte> what = open[1..];
        switch ((Inside)open[0])
        {
            case Inside.Letter:
                if (what.Length > into.Length || !friend.IsIn || friend.OnlyHost && Leads) return -1;
                what.CopyTo(into);
                name = friend.Name;
                return what.Length;
            case Inside.Ping: HearPing(friend, way, new Unpacking(what), now); break;
            case Inside.Pong:
                if (what.Length < 8 || !friend.Asked.Remove(BinaryPrimitives.ReadUInt64LittleEndian(what), out var asked)) break;
                var pong = new Unpacking(what[8..]);
                if (pong.Yes() && Post.ReadPoint(ref pong) is var seen && friend is { IsIn: true, Open: false }) SawMe(seen, now);
                // Some routers answer from another door than the one that was called: then that one is tried by itself.
                if (asked.Way == way) Answered(friend, way, now - asked.At, now);
                break;
            case Inside.Tell: HearOf(friend, new Unpacking(what), now); break;
            case Inside.Forget when friend.IsIn && MayDecide(friend) && !Leads: HearForget(new Unpacking(what), now); break;
            case Inside.Hello: HearHello(friend, new Unpacking(what), now); break;
            case Inside.Carry when by == null: PassOn(friend, what, now); break;
            case Inside.Carried when by == null && what.Length > 8:
                byte[] inside = what.ToArray();                     // the box is needed for it
                if (inside[0] != DataMark || BinaryPrimitives.ReadUInt64LittleEndian(inside.AsSpan(1)) == friend.Id) break;
                return HearData(inside, null, friend, now, into, out name);
            case Inside.Help when friend is { IsIn: true, Open: false } && MayDecide(friend): _helpsUntil = now + CallsFor; break;
            case Inside.Farewell:                                   // his last words for the match may still be on their way behind it
                if (friend.GoesAt < 0) { friend.GoesAt = now + 3000; Note($"{Short(friend.Id)} has gone"); }
                break;
        }
        return -1;
    }

    private long _changedAt = -100_000;
    private ulong _toldHost;                                        // the one host of whom somebody has told me who is not at the table

    private bool MayAnswer(IPAddress at)
    {
        int count = _answered.GetValueOrDefault(at);
        if (count >= 6 || _answered.Count >= 200) return false;
        _answered[at] = count + 1;
        return true;
    }

    private void HearPing(Friend friend, Way way, Unpacking from, long now)
    {
        ulong token = from.Long();
        friend.Leads = from.Yes();
        bool whole = from.Yes();
        HashSet<ulong> near = [], nearIn = [];
        for (int n = 0, all = from.Num(0, MostFriends), isIn = from.Num(0, MostFriends); n < all; n++) { ulong one = from.Long(); near.Add(one); if (n < isIn) nearIn.Add(one); }
        var places = new IPEndPoint[from.Num(0, MostPlaces)];
        for (int n = 0; n < places.Length; n++) places[n] = Post.ReadPoint(ref from);
        string code = from.Text(20);
        from.Bytes(64);
        from.End();
        if (friend.OnlyHost && !friend.Leads) (friend.IsIn, friend.OnlyHost) = (false, false); // he is no host any more: then he knocks like everybody
        if (whole) (friend.Near, friend.NearIn) = (near, nearIn);
        if (!Leads && friend.Name.Equals(Host) && _making.IsCompleted && now - _changedAt > 10_000 && TableCode.Read(code) is { } other && !other.Is(Code)) { _changedAt = now; Change(other); } // the host has drawn another one
        // A stranger sends me nowhere.
        if (whole && friend is { IsIn: true, Open: false }) { friend.Places = places; foreach (IPEndPoint place in places) Learn(friend, place, now); }
        // Nobody has answered from this address yet, and it can be a wrong one.
        if (way is { At: { } shown, AnsweredAt: < 0 } && !MayAnswer(shown.Address)) return;
        var pong = new Parcel().Long(token).Yes(way.At != null);
        if (way.At != null) pong.Put(way.At);
        Tell(friend, way, Inside.Pong, pong.Written);
    }

    /// <summary>A friend tells about another one whom I do not reach yet, and tells him about me at the same time: so both call at once, and both routers open.</summary>
    private void HearOf(Friend teller, Unpacking from, long now)
    {
        ReadOnlySpan<byte> key = from.Raw(FarLock.PublicLength);
        bool leads = from.Yes(), isIn = from.Yes();
        string print = Convert.ToHexString(from.Raw(FarSelf.PrintLength)), called = from.Text(Post.MostName);
        var places = new IPEndPoint[from.Num(0, MostPlaces + 1)];
        for (int n = 0; n < places.Length; n++) places[n] = Post.ReadPoint(ref from);
        from.End();
        // Who is not at the table yet hears only of the host, and nobody is let in by another one than the host.
        ulong id = FarLock.IdOf(key);
        if (id == _own.Id || _sentAway.Contains(print)) return;
        // In an open match only the host tells of others, and only where he has heard them himself. Nobody is sent to many addresses.
        if (teller.Open) { if (Leads || !teller.IsIn || !MayDecide(teller)) return; places = [.. places.Take(2)]; }
        if (!teller.IsIn)
        {
            if (!leads || Leads || _joined || _toldHost != 0 && _toldHost != id) return;
            _toldHost = id;
        }
        if (Know(key, now, null, teller.Open) is not { } friend) return;
        if (friend.HeardAt == 0) friend.Leads = leads;
        if (teller.IsIn && MayDecide(teller) && isIn && !Leads && !friend.IsIn && (!friend.Hailed || friend.Print == print))
        {
            (friend.IsIn, friend.Print, friend.Called) = (true, print, called);
            _atTable.Add(print);                                    // when I have to lead the match on he comes back to me. He shows himself who he is
        }
        foreach (IPEndPoint place in places) Learn(friend, place, now);
    }

    private const int MostPassedOpen = 40_000;
    private const int MostPassed = 400_000;                         // bytes in a second for each friend: a whole state in a few seconds, and no more
    private void PassOn(Friend friend, ReadOnlySpan<byte> what, long now)
    {
        if (what.Length < 8 + DataHead || !_friends.TryGetValue(BinaryPrimitives.ReadUInt64LittleEndian(what), out Friend? to) || to == friend || to.Best is not { Direct: true } way || !(friend.IsIn && to.IsIn || now < _helpsUntil + HelpsOn && (friend is { IsIn: true, Leads: true } || to is { IsIn: true, Leads: true }))) return;
        what = what[8..];
        if (what[0] != DataMark || BinaryPrimitives.ReadUInt64LittleEndian(what[1..]) != friend.Id) return; // only what is his own
        if (friend.Passed.Second != now / 1000) friend.Passed = (now / 1000, 0);
        if ((friend.Passed.Bytes += what.Length) > (friend.Open ? MostPassedOpen : MostPassed)) return;
        Tell(to, way, Inside.Carried, what);
    }
}
