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
            FarKnock[] all = [.. _friends.Values.Where(Knocking).OrderBy(f => f.HailedAt).DistinctBy(f => f.Best!.At?.Address ?? IPAddress.None).Take(MostKnocks).Select(f => new FarKnock(f.Id, f.Called, f.Knocks))];
            return all.Length == 0 && _noWayAt >= 0 && !_noHelp && _clock() >= _mayHelpUntil ? [new FarKnock(0, "", KnockKind.NoWay)] : all;
        }
    }
    private static bool Knocking(Friend f) => f is { IsIn: false, Open: false, Hailed: true, Mine: DoorWord.Waits, GoesAt: < 0, Best: not null };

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
        else
        {
            _guests.No(friend.Print, friend.Best?.At?.Address);
            if (friend.Best is { Direct: false }) _noHelp = true;   // he has no address here. Nobody else is connected by a friend this evening
            // Perhaps others of the same address wait behind him, or the door is shut for all now.
            foreach (Friend other in _friends.Values.Where(f => Knocking(f) && f != friend).ToArray()) { Decide(other); if (other.Mine == DoorWord.No) Refuse(other, now); }
            Refuse(friend, now);
            return;
        }
        SayHello(friend, now);
    }

    /// <summary>The host has sent somebody away from the table. He hears it, and his key opens nothing any more.</summary>
    public void SendAway(IPEndPoint name)
    {
        if (FriendAt(name) is not { } friend) return;
        if (friend.Open) { if (friend.Best?.At is { } from) _openNo.Add(OpenLetter.HouseOf(from.Address)); }
        else _guests.No(friend.Print, null, false);
        _sentAway.Add(friend.Print);
        _atTable.Remove(friend.Print);
        friend.GoesAt = _clock() + 3000;
        // The others know him too, and one of them may lead the match on.
        foreach (Friend other in _friends.Values)
        {
            if (other == friend || other is not { IsIn: true, Best: { } way }) continue;
            Tell(other, way, Inside.Forget, new Parcel().Raw(Convert.FromHexString(friend.Print)).Bytes(friend.Open && friend.Best?.At is { } his ? OpenLetter.HouseOf(his.Address).GetAddressBytes() : []).Written);
            SayHello(other, _clock());                              // and they get the new secret that leads to my tables
        }
    }

    /// <summary>Somebody who was sent away and is gone already: at least his address stays out.</summary>
    public void Ban(IPAddress house) { _openNo.Add(house); TellBans(_clock()); }

    // Whoever sits here may lead the match one day, also who came after it. A letter can be lost, so it is told again and again.
    private void TellBans(long now)
    {
        _bansToldAt = now;
        foreach (Friend other in _friends.Values.Where(f => f is { IsIn: true, GoesAt: < 0, Best: not null } && Plays(f)))
            foreach (IPAddress house in _openNo.TakeLast(20)) Tell(other, other.Best!, Inside.Forget, new Parcel().Raw(new byte[FarSelf.PrintLength]).Bytes(house.GetAddressBytes()).Written);
    }
    private long _bansToldAt;

    private void HearForget(Unpacking letter, long now)
    {
        string print = Convert.ToHexString(letter.Raw(FarSelf.PrintLength));
        if (letter.Bytes(16) is { Length: 4 or 16 } at && _openNo.Count < 100) _openNo.Add(new IPAddress(at)); // whoever leads the match next does not let him in either
        letter.End();
        if (print == _self.Print) return;
        _sentAway.Add(print);
        _atTable.Remove(print);
        foreach (Friend friend in _friends.Values) if (friend.Print == print && !friend.Leads && friend.GoesAt < 0) friend.GoesAt = now + 3000;
    }

    private void Refuse(Friend friend, long now)
    {
        friend.Mine = DoorWord.No;
        SayHello(friend, now);
        friend.GoesAt = now + 3000;                                 // his place is free again
    }

    /// <summary>I have let him in myself, so nobody else has to agree that he plays with us.</summary>
    public bool IsFriend(IPEndPoint name) => FriendAt(name) is { Hailed: true } friend && _guests.IsFriend(friend.Print);

    private void LetIn(Friend friend, bool byHost)
    {
        (friend.IsIn, friend.Mine, friend.InAt) = (true, DoorWord.In, _clock());
        _atTable.Add(friend.Print);
        if (byHost) _guests.Keep(friend.Print, friend.Called, true);
        foreach (Way way in friend.Ways) way.Next = Math.Min(way.Next, _clock()); // now he may know where I am
    }

    // Only the way on which he has answered tells where he is: what stands on a letter can be wrong.
    private void Decide(Friend friend)
    {
        IPAddress? at = friend.Best is { At: { } there, AnsweredAt: >= 0 } ? there.Address : null;
        if (friend.IsIn) { friend.Mine = DoorWord.In; return; }
        if (_sentAway.Contains(friend.Print)) { friend.Mine = DoorWord.No; return; }
        if (friend.Open && friend.Best is not { At: not null, AnsweredAt: >= 0 }) { friend.Mine = DoorWord.Waits; return; } // where he is counts, and it is not known yet
        if (friend.Open) { if (MayVisit(friend)) LetIn(friend, false); else friend.Mine = DoorWord.No; return; }
        if (_settings.LetsAllIn || _guests.MayCome(friend.Print) || _atTable.Contains(friend.Print) && !_guests.IsRefused(friend.Print, null)) { LetIn(friend, false); return; }
        // A no to an address is one to the whole house, so it comes behind those who are known.
        if (_guests.IsRefused(friend.Print, at)) { friend.Mine = DoorWord.No; return; }
        if (Near && at != null && HouseCall.IsBeside(at)) { LetIn(friend, false); return; }
        if (_guests.OnlyKnown) { friend.Mine = DoorWord.No; return; }
        if (friend.Mine != DoorWord.Waits) { Note($"{Short(friend.Id)} knocks"); (friend.Mine, friend.HailedAt) = (DoorWord.Waits, _clock()); }
        friend.Knocks = _guests.IsAnother(friend.Called, friend.Print) ? KnockKind.OtherKey : KnockKind.New;
    }

    // Somebody stands in the phone book and does not hear me, for a while already.
    private bool NeedsHelp(long now) => _friends.Values.Any(f => f.IsIn && f.Best != null) && _calls.Any(c => !_guessed.Contains(c.Key) && now - c.Value.Since is > 4000 and < CallsFor && now - c.Value.NamedAt < 10_000);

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
    public void NewCode()
    {
        (_drawn4, _checks) = (0, true);
        foreach (Friend stranger in _friends.Values.Where(f => !f.IsIn).ToArray()) Forget(stranger);
        Change(TableCode.Draw());
    }

    private void Change(TableCode code)
    {
        Code = code;
        _others = null;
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
    private bool _refused, _joined;                                 // the host has said no; I have been at the table: from then on nobody new is taken for the host

    private IEnumerable<Friend> Tables => _friends.Values.Where(f => f is { Leads: true, Hailed: true, IsIn: false, Best: not null, GoesAt: < 0 } && f.Word != DoorWord.No && (Code.HostPrint == "" || Code.HostPrint == f.Print) && (!_joined || _atTable.Contains(f.Print) || _guests.HasMet(f.Print)));

    /// <summary>More than one table has this code, or the host has a name that I know and another key. The player says to whom he wants to go.</summary>
    public FarTable[] Choices => Leads || _chosen != 0 || Host != null || _firstTableAt < 0 || _clock() - _firstTableAt < ChoosesAfter ? [] : Tables.ToArray() is { Length: > 0 } all && (all.Length > 1 || TableOf(all[0]).OtherKey) ? [.. all.OrderBy(t => t.Id).Select(TableOf)] : [];
    private FarTable TableOf(Friend f) => new(f.Id, f.Called, _guests.IsAnother(f.Called, f.Print));
    public void Choose(ulong id) { if (_friends.ContainsKey(id)) _chosen = id; }

    /// <summary>I stand at this door, and the host has not said anything yet.</summary>
    public FarTable? AtDoor => !Leads && Host == null && _friends.TryGetValue(_chosen, out Friend? friend) && friend is { IsIn: false, Word: DoorWord.Waits, Best: not null } ? TableOf(friend) : null;
    /// <summary>The host does not want me at his table.</summary>
    public bool IsRefused => !Leads && _refused && Host == null;

    private void TendDoor(Friend friend, long now)
    {
        if (Leads && !friend.Leads && NeedsHelp(now)) _noWayAt = now; else if (_noWayAt >= 0 && now - _noWayAt > 10_000) _noWayAt = -1;
        if (friend.Best == null || friend.GoesAt >= 0) return;
        // Two guests of whom the host has told each other show once who they are.
        if (friend.IsIn && !Leads && !friend.Leads && !friend.Hailed && friend.Proofs < 5 && now - friend.HelloAt > 2000) { friend.Proofs++; SayHello(friend, now); }
        if (friend.IsIn || Leads && friend.Leads && !MissesHost) return;
        if (!Leads)
        {
            // I sit at a table, and he is nobody for me. At the door of the host he can knock.
            if (_joined && now > _helpsUntil + HelpsOn && !_atTable.Contains(friend.Print) && now - friend.LostAt > 10_000) { Forget(friend); return; }
            if (!friend.Leads) return;                              // nobody but the host can let me in
            if (_chosen != 0 && !_friends.ContainsKey(_chosen)) _chosen = 0;
            if (friend.Hailed && _firstTableAt < 0) _firstTableAt = now;
            // Whom I know already, and who was named to me, is the right one. Else a moment is waited, whether there is another table with this code.
            if (_chosen == 0 && friend.Hailed && Tables.Contains(friend) && (_guests.HasMet(friend.Print) || !TableOf(friend).OtherKey && (Quiet || friend.Name.Equals(Prefers) || now - _firstTableAt >= ChoosesAfter && Tables.Count() == 1))) _chosen = friend.Id;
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
        bool tells = Leads || friend.IsIn || _chosen == friend.Id;
        DoorWord word = Leads && !friend.Leads ? friend.Mine : DoorWord.None;
        var parcel = new Parcel().Yes(tells).Byte((byte)word);
        if (tells) parcel.Raw(SelfFor(friend).Public).Raw(friend.Signed ??= SelfFor(friend).Sign(_own.Public, friend.Key)).Text(Called);
        if (word == DoorWord.In) parcel.Raw(!friend.Open && _guests.IsFriend(friend.Print) ? _guests.OwnCircle : new byte[FarGuests.CircleLength]); // so he finds me the next time without a code
        Tell(friend, way, Inside.Hello, parcel.Written);
    }

    private void HearHello(Friend friend, Unpacking letter, long now)
    {
        bool tells = letter.Yes();
        DoorWord word = letter.One<DoorWord>();
        if (tells)
        {
            ReadOnlySpan<byte> key = letter.Raw(FarLock.PublicLength), sign = letter.Raw(FarSelf.SignLength);
            string called = letter.Text(Post.MostName), print = FarSelf.PrintOf(key);
            if (!friend.Hailed)
            {
                // A proof costs a piece of a millisecond: whoever has a wrong one has no second try.
                if (!FarSelf.IsRight(key, friend.Key, _own.Public, sign) || friend.IsIn && friend.Print != "" && friend.Print != print) { Note($"{Short(friend.Id)} is not who he says"); Forget(friend); return; }
                (friend.Hailed, friend.Print, friend.Called, friend.HailedAt) = (true, print, called, now);
            }
            else if (print != friend.Print) return;                 // nobody becomes somebody else
        }
        if (Leads)
        {
            // Two halves of one match, each with a host. He is told of, and plays nothing here.
            if (friend.Leads) { if (friend is { Hailed: true, IsIn: false, Open: false } && MissesHost && (_settings.LetsAllIn || _atTable.Contains(friend.Print) || _guests.HasMet(friend.Print))) friend.IsIn = friend.OnlyHost = true; return; }
            if (friend.Hailed) Decide(friend);
            if (friend.Mine == DoorWord.No) { Refuse(friend, now); return; }
            if (now - friend.HelloAt >= HelloEvery / 2 || friend.Mine == DoorWord.In) SayHello(friend, now);
            return;
        }
        if (!friend.Hailed) return;
        if (friend.IsIn && !friend.Leads) { if (!friend.Open) _guests.Keep(friend.Print, friend.Called, false); if (now - friend.HelloAt > 1000) SayHello(friend, now); return; }
        // He has lost me and does not know me any more: then he hears once more who I am.
        if (friend is { IsIn: true, Leads: true } && word != DoorWord.In) { if (now - friend.HelloAt >= HelloEvery) SayHello(friend, now); return; }
        if (!friend.Leads || _chosen != friend.Id && !friend.IsIn) return;
        if (friend.Word != word && word is DoorWord.Waits or DoorWord.No) Note($"{Short(friend.Id)}, the host, {(word == DoorWord.No ? "says no" : "was asked")}");
        friend.Word = word;
        if (word == DoorWord.No) _refused = true;
        if (word != DoorWord.In) return;
        if (!friend.IsIn)
        {
            (friend.IsIn, _joined) = (true, true);
            _atTable.Add(friend.Print);
            if (!friend.Open) _guests.Keep(friend.Print, friend.Called, false); // at my own table he knocks once: perhaps it was somebody else with this code
        }
        if (letter.Raw(FarGuests.CircleLength) is var secret && !friend.Open && secret.ContainsAnyExcept((byte)0)) _guests.KeepCircle(friend.Print, secret);
        foreach (Way way in friend.Ways) way.Next = Math.Min(way.Next, now);
    }
}
