using System.Net;

namespace TidebreakWars.Together;

// The door of a table. A code can be guessed, so whoever is new knocks, and before the host has said yes he knows the name of the host and nothing else. docs/far-friends.md
public sealed partial class FarCarrier
{
    private enum DoorWord : byte { None, Waits, In, No }

    private const int MostKnocks = 3, HelloEvery = 400, ChoosesAfter = 1500;

    // --- The host ---

    private long _noWayAt = -1, _mayHelpUntil = -1;
    private bool _noHelp;

    /// <summary>Who waits at my door. Never more than three: the others wait behind them.</summary>
    public FarKnock[] Knocks
    {
        get
        {
            if (!Leads) return [];
            FarKnock[] all = [.. _friends.Values.Where(Knocking).OrderBy(f => f.HailedAt).Take(MostKnocks).Select(f => new FarKnock(f.Id, f.Called, f.Knocks))];
            return all.Length == 0 && _noWayAt >= 0 && !_noHelp && _clock() >= _mayHelpUntil ? [new FarKnock(0, "", KnockKind.NoWay)] : all;
        }
    }
    private static bool Knocking(Friend f) => f is { IsIn: false, Hailed: true, Mine: DoorWord.Waits, GoesAt: < 0, Best: not null };

    /// <summary>After many times no only known friends may come. This opens it for all again.</summary>
    public bool OnlyKnown => Leads && _guests.OnlyKnown;
    public void OpenAgain() => _guests.OpenAgain();

    /// <summary>The host says yes or no.</summary>
    public void Answer(ulong id, bool yes)
    {
        long now = _clock();
        if (id == 0)
        {
            (_noWayAt, _noHelp) = (-1, !yes);
            if (yes) (_mayHelpUntil, _askedHelp) = (now + CallsFor, -100_000);
            return;
        }
        if (!_friends.TryGetValue(id, out Friend? friend) || !Knocking(friend)) return;
        Note($"{Short(id)} {(yes ? "is let in" : "is not let in")}");
        if (yes) LetIn(friend, true);
        else { _guests.No(friend.Print, friend.Best?.At?.Address); friend.Mine = DoorWord.No; }
        SayHello(friend, now);
    }

    /// <summary>The host has sent somebody away from the table. He hears it, and his key opens nothing any more.</summary>
    public void SendAway(IPEndPoint name)
    {
        if (FriendAt(name) is not { } friend) return;
        _guests.No(friend.Print, null, false);
        friend.GoesAt = _clock() + 3000;
    }

    /// <summary>I have let him in myself, so nobody else has to agree that he plays with us.</summary>
    public bool IsFriend(IPEndPoint name) => FriendAt(name) is { } friend && _guests.IsFriend(friend.Print);

    private void LetIn(Friend friend, bool byHost)
    {
        (friend.IsIn, friend.Mine) = (true, DoorWord.In);
        if (byHost) _guests.Keep(friend.Print, friend.Called, true); else _guests.ForTonight(friend.Print);
        foreach (Way way in friend.Ways) way.Next = Math.Min(way.Next, _clock()); // now he may know where I am
    }

    private void Decide(Friend friend, IPEndPoint? from)
    {
        if (friend.IsIn) { friend.Mine = DoorWord.In; return; }
        if (_settings.LetsAllIn || _guests.MayCome(friend.Print)) { LetIn(friend, false); return; }
        // A no to an address is one to the whole house, so it comes behind those who are known.
        if (_guests.IsRefused(friend.Print, from?.Address)) { friend.Mine = DoorWord.No; return; }
        if (Near && from != null && HouseCall.IsBeside(from.Address)) { LetIn(friend, false); return; }
        if (_guests.OnlyKnown) { friend.Mine = DoorWord.No; return; }
        if (friend.Mine != DoorWord.Waits) { Note($"{Short(friend.Id)} knocks"); (friend.Mine, friend.HailedAt) = (DoorWord.Waits, _clock()); }
        friend.Knocks = _guests.IsAnother(friend.Called, friend.Print) ? KnockKind.OtherKey : KnockKind.New;
    }

    // Somebody stands in the phone book and does not hear me, for a while already.
    private bool NeedsHelp(long now) => _friends.Values.Any(f => f.IsIn && f.Best != null) && _calls.Any(c => !_guessed.Contains(c.Key) && now - c.Value.Since is > 6000 and < CallsFor && now - c.Value.NamedAt < 10_000);

    // --- Is the code free? ---

    private bool _checks, _taken;
    private long _checkedAt;
    private int _drawn4;

    /// <summary>Before it is shown a new code is looked up: perhaps somebody else has drawn the same one.</summary>
    public bool Checks { get => _checks; init => _checks = value; }
    /// <summary>The code can be shown.</summary>
    public bool IsCodeReady => !_checks;

    private void Check(long now, bool wants)
    {
        if (_taken && _drawn4++ < 5) { Note("somebody else has this code"); Change(TableCode.Draw()); return; }
        // A table with no open chair, or without the phone book, has nothing to look up.
        if (_settings.Roots.Length + _settings.Good.Length > 0 && (wants ? !_book.HasLooked && now - _checkedAt < 5000 : now - _began < 1000)) return;
        _checks = false;
    }

    /// <summary>Another code for the same table. Whoever sits there stays, and his game learns the new one.</summary>
    public void NewCode() { (_drawn4, _checks) = (0, true); Change(TableCode.Draw()); }

    private void Change(TableCode code)
    {
        Code = code;
        (_making, _keys, _taken, _checkedAt) = (code.Keys(Day), null, false, _clock());
        _settings.Works?.Invoke(_making);
        _knock?.Dispose();
        _knock = null;
        if (_book.Runs) _book.End();
        _role = 0;
        _calls.Clear();
    }

    // --- The guest ---

    private ulong _chosen;
    private long _firstTableAt = -1;
    private bool _refused;

    private IEnumerable<Friend> Tables => _friends.Values.Where(f => f is { Leads: true, Hailed: true, IsIn: false, Best: not null, GoesAt: < 0 } && f.Word != DoorWord.No);

    /// <summary>More than one table has this code. The player says to whom he wants to go.</summary>
    public FarTable[] Choices => Leads || _chosen != 0 || Host != null || _firstTableAt < 0 || _clock() - _firstTableAt < ChoosesAfter ? [] : Tables.ToArray() is { Length: > 1 } all ? [.. all.OrderBy(t => t.Id).Select(TableOf)] : [];
    private FarTable TableOf(Friend f) => new(f.Id, f.Called, _guests.IsAnother(f.Called, f.Print));
    public void Choose(ulong id) { if (_friends.ContainsKey(id)) _chosen = id; }

    /// <summary>I stand at this door, and the host has not said anything yet.</summary>
    public FarTable? AtDoor => !Leads && Host == null && _friends.TryGetValue(_chosen, out Friend? friend) && friend is { IsIn: false, Word: DoorWord.Waits, Best: not null } ? TableOf(friend) : null;
    /// <summary>The host does not want me at his table.</summary>
    public bool IsRefused => !Leads && _refused && Host == null;

    private void TendDoor(Friend friend, long now)
    {
        if (Leads && !friend.Leads && NeedsHelp(now)) _noWayAt = now; else if (_noWayAt >= 0 && now - _noWayAt > 10_000) _noWayAt = -1;
        if (friend.IsIn || friend.Best == null || friend.GoesAt >= 0) return;
        if (!Leads)
        {
            if (!friend.Leads) return;                              // nobody but the host can let me in
            if (_chosen != 0 && !_friends.ContainsKey(_chosen)) _chosen = 0;
            if (friend.Hailed && _firstTableAt < 0) _firstTableAt = now;
            // Whom I know already, and who was named to me, is the right one. Else a moment is waited, whether there is another table with this code.
            if (_chosen == 0 && friend.Hailed && friend.Word != DoorWord.No && (Quiet || friend.Name.Equals(Prefers) || _guests.HasMet(friend.Print) || now - _firstTableAt >= ChoosesAfter && Tables.Count() == 1)) _chosen = friend.Id;
            if (friend.Hailed && _chosen != friend.Id) return;      // he does not hear who I am
        }
        else if (friend is { Hailed: true, Leads: false }) return;  // he asks again until he is in
        if (now - friend.HelloAt >= HelloEvery) SayHello(friend, now);
    }

    private void SayHello(Friend friend, long now)
    {
        if (friend.Best is not { } way) return;
        friend.HelloAt = now;
        // A guest says who he is only to the host he goes to. Before that he only asks whose table it is.
        bool tells = Leads || _chosen == friend.Id;
        DoorWord word = Leads && !friend.Leads ? friend.Mine : DoorWord.None;
        var parcel = new Parcel().Yes(tells).Byte((byte)word);
        if (tells) parcel.Raw(_self.Public).Raw(friend.Signed ??= _self.Sign(_own.Public, friend.Key)).Text(Called);
        if (word == DoorWord.In) parcel.Raw(_guests.IsFriend(friend.Print) ? _guests.OwnCircle : new byte[FarGuests.CircleLength]); // so he finds me the next time without a code
        Tell(friend, way, Inside.Hello, parcel.Written);
    }

    private (long Second, int Count) _proofs;

    private void HearHello(Friend friend, IPEndPoint? from, Unpacking letter, long now)
    {
        bool tells = letter.Yes();
        DoorWord word = letter.One<DoorWord>();
        if (tells)
        {
            ReadOnlySpan<byte> key = letter.Raw(FarLock.PublicLength), sign = letter.Raw(FarSelf.SignLength);
            string called = letter.Text(Post.MostName), print = FarSelf.PrintOf(key);
            if (!friend.Hailed)
            {
                // A proof costs a piece of a millisecond, so nobody gets many of them.
                if (_proofs.Second != now / 1000) _proofs = (now / 1000, 0);
                if (++_proofs.Count > 10) return;
                if (!FarSelf.IsRight(key, friend.Key, _own.Public, sign)) { Note($"{Short(friend.Id)} is not who he says"); return; }
                (friend.Hailed, friend.Print, friend.Called, friend.HailedAt) = (true, print, called, now);
            }
            else if (print != friend.Print) return;                 // nobody becomes somebody else
        }
        if (Leads)
        {
            if (friend.Leads) { if (friend.Hailed && !friend.IsIn && (_settings.LetsAllIn || _guests.HasMet(friend.Print))) friend.IsIn = true; return; }
            if (friend.Hailed) Decide(friend, from);
            if (now - friend.HelloAt >= HelloEvery / 2 || friend.Mine == DoorWord.In) SayHello(friend, now);
            return;
        }
        if (!friend.Leads || !friend.Hailed || _chosen != friend.Id) return;
        if (friend.Word != word && word is DoorWord.Waits or DoorWord.No) Note($"{Short(friend.Id)}, the host, {(word == DoorWord.No ? "says no" : "was asked")}");
        friend.Word = word;
        if (word == DoorWord.No) _refused = true;
        if (word != DoorWord.In || friend.IsIn) return;
        friend.IsIn = true;
        _guests.Keep(friend.Print, friend.Called, true);            // next time he may come to me as well
        if (letter.Raw(FarGuests.CircleLength) is var secret && secret.ContainsAnyExcept((byte)0)) _guests.KeepCircle(friend.Print, secret);
        foreach (Way way in friend.Ways) way.Next = Math.Min(way.Next, now);
    }
}
