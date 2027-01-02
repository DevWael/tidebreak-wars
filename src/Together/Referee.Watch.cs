using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// Who comes late, or has no place in this match, watches it. He gets the same turns as all others, nobody ever waits for him, and he may
// ask for the army of a computer: then everybody has to say yes. docs/evening.md
internal sealed partial class Referee
{
    private sealed partial class Member
    {
        public string Country = Together.Table.Any;         // what he had wished when he came in the middle of a match
    }

    private readonly List<Member> _watchers = [];
    private IEnumerable<Member> Everybody => _watchers.Count == 0 ? _members : _members.Concat(_watchers);
    private const int AskLasts = 30_000, AskRests = 60_000;
    /// <summary>Somebody asks for an army: who, which, and who has said yes.</summary>
    private (Member Who, int Player, long Since, HashSet<int> Yes)? _asks;
    private long _askedAt = -1_000_000;                     // nobody is asked twice in a minute, whoever asks
    private int[] _dealt = [];                              // the number in the match of each chair

    private readonly Dictionary<ulong, int> _sideOf = [];   // on which side somebody has played in this match: he has seen what it sees

    /// <summary>A friend can still come into the match that runs: there is an army that a computer leads.</summary>
    public bool MayComeLate => Playing && Setup!.War == 0 && !Over && !Closed && _members.Count(m => !m.Left) + _watchers.Count < World.MostPlayers && Enumerable.Range(0, Setup.Players.Length).Any(IsFree);

    /// <summary>A stranger knocks while a match runs.</summary>
    private void LetWatch(Pipe pipe, string name, string country, ulong print, int has, long now)
    {
        // A round of the war is no place for guests: docs/war-together.md. And more than eight do not find a chair afterwards.
        if (Setup!.War != 0 || Over || Closed || _members.Count(m => !m.Left) + _watchers.Count >= World.MostPlayers) { pipe.Send(new Parcel(Word.No).Byte((byte)Refusal.Running)); return; }
        Member? known = _watchers.Find(w => w.Print == print);
        if (known == null) _watchers.Add(known = new Member { Name = Apart(name), Print = print, Country = Country_(country) });
        known.Pipe = pipe;
        _note($"{known.Name} watches");
        BeginWatching(known, has);
        if (pipe is Link link) link.MostMessage = 4096;
    }

    private static string Country_(string id) => Rules.Country.Find(id)?.Id ?? Together.Table.Any;

    private void BeginWatching(Member member, int has)
    {
        // Whoever has the match goes on with it, and at its beginning he plays all turns from the first one on.
        bool goesOn = has >= Math.Max(0, _firstTurn - 1) && has < _next, whole = !Playing || _firstTurn == 0 && _next < 10 * Tide.TicksPerSecond;
        (member.Player, member.Loaded, member.NeedsState, member.Sent) = (-1, false, !goesOn && !whole, goesOn ? has + 1 : 0);
        member.Begins(0);
        if (member.NeedsState) _keep = true;
        Draw(member, Setup!.Map);
        TellEvening(member);
        if (Open) TellOpen(member);
        member.Pipe?.Send(new Parcel(Word.Watch).Yes(member.NeedsState).Yes(goesOn).Num(HostPlayer).Put(Setup!).Put(Persons()).Num(_percent).Num(_paused));
        if (goesOn && _gathers < 0) member.Pipe?.Send(new Parcel(Word.Resume).Num(_next));
        _peersChanged = _folkChanged = true;
    }

    private int HostPlayer => _members.Find(m => m.Pipe is not (null or Link))?.Player ?? -1;

    /// <summary>Those at the table who have no place in the match that begins.</summary>
    private void SeatWatchers(int[] players)
    {
        _dealt = players;
        foreach (Member member in _members.Where(m => players[m.Chair] < 0).ToArray())
        {
            _members.Remove(member);
            _watchers.Add(member);
        }
    }

    private void LookAtWatchers(long now)
    {
        foreach (Member member in _watchers.ToArray())
        {
            // He holds nobody up. Whoever is silent for long, or takes too little in, can come again.
            if (member.Pipe == null || member.Pipe is Link { Broken: true } || Setup != null && member.Pipe.Silence(now) > (member.Loaded ? _settings.HostGone : _settings.Loading)) { if (member.Pipe is null or Link) { Leave(member); continue; } }
            for (int n = 0; n < 200 && member.Pipe?.Read() is { } message; n++)
                try { if (!HearWatcher(member, message, now)) { Leave(member); break; } }
                catch (BadParcelException problem) { _note($"{member.Name}: {problem.Message}"); Leave(member); break; }
        }
        if (_asks is not { } asks) return;
        int[] voters = [.. _members.Where(m => m.Presence != Presence.Led).Select(m => m.Player)];
        if (!Playing || !_watchers.Contains(asks.Who) || !IsFree(asks.Player) || now - asks.Since > AskLasts) { EndAsking(); return; }
        if (!voters.All(asks.Yes.Contains) || _gathers >= 0) return;
        EndAsking();
        Hand(asks.Who, asks.Player, now);

        void Leave(Member member) { _watchers.Remove(member); if (_asks?.Who == member) EndAsking(); }
    }

    private bool HearWatcher(Member member, byte[] message, long now)
    {
        var from = new Unpacking(message);
        switch ((Word)from.Byte())
        {
            case Word.Loaded: member.Loaded = true; break;
            case Word.Print: member.Prints[from.Num(0)] = from.Long(); if (member.Prints.Count > 60) member.Prints.Remove(member.Prints.Keys.Min()); break; // when it is the host who watches
            case Word.Did: member.Says(from.Num(0), _next); break;
            case Word.Ask:
                int player = from.Num(0, World.MostPlayers - 1);
                if (Open && player < Setup!.Players.Length && (!_sideOf.TryGetValue(member.Print, out int mine) || mine == Setup.Players[player].Side)) { TakeArmy(member, player, now); break; }
                // Whoever has given an army back gets one of the same side only.
                if (_sideOf.TryGetValue(member.Print, out int side) && player < Setup!.Players.Length && Setup.Players[player].Side != side) break;
                // Whom the host has let in at the door chooses, and nobody is asked once more.
                if (Playing && _gathers < 0 && _asks?.Player != player && member.Loaded && IsFree(player) && member.Pipe is Link link && IsFriend?.Invoke(link.There) == true) { Hand(member, player, now); break; }
                if (_asks == null && Playing && now - _askedAt > AskRests && member.Loaded && IsFree(player))
                {
                    (_asks, _askedAt) = ((member, player, now, []), now);
                    TellAsking();
                }
                break;
            case Word.Again: _back.Add(member); break;
            case Word.Bye: return false;
            default: return true; // he has nothing else to say, and a word of before may still be on its way
        }
        from.End();
        return true;
    }

    /// <summary>The army is led by a computer, and nobody will come back for it.</summary>
    private bool IsFree(int player) => Setup is { Mission: null } setup && Table.Running == null && player < setup.Players.Length && !(setup.AgainstOne && player == setup.Players.Length - 1)
        && (_members.Find(m => m.Player == player) is { } member ? member.Presence == Presence.Led && (member.Left || member.Pipe == null || IsHeld(member)) : setup.Players[player].Computer != null);

    private void HearAnswer(Member member, int player, bool yes)
    {
        if (_asks is not { } asks || asks.Player != player) return; // that was another question
        if (!yes) { EndAsking(); return; }
        if (asks.Yes.Add(member.Player)) TellAsking();
    }

    private void TellAsking()
    {
        if (_asks is not { } asks) return;
        var parcel = new Parcel(Word.Ask).Num(asks.Player).Text(asks.Who.Name).Num(asks.Yes.Count);
        foreach (int one in asks.Yes) parcel.Byte((byte)one);
        ToAll(parcel);
    }

    private void EndAsking() { _asks = null; ToAll(new Parcel(Word.Ask).Num(-1)); }

    private void Hand(Member member, int player, long now)
    {
        foreach (Member before in _members.Where(m => m.Player == player)) _sideOf[before.Print] = Setup!.Players[player].Side;
        _sideOf[member.Print] = Setup!.Players[player].Side;
        _members.RemoveAll(m => m.Player == player); // he has left, and may come back as somebody who watches
        _watchers.Remove(member);
        (member.Player, member.Chair, member.Presence, member.CatchesUp, member.AwaySince, member.StuckSince) = (player, Array.IndexOf(_dealt, player), Presence.Here, true, now, -1);
        member.Orders.Clear();
        member.Prints.Clear();
        if (member.Pipe is Link link) link.MostMessage = 1 << 20;
        _members.Add(member);
        _changes.Add(new Change(ChangeKind.PersonTakes, (byte)player));
        _peersChanged = _folkChanged = true;
        _note($"{member.Name} leads the army of player {player}");
    }

    /// <summary>One more match. Those who had their place at the table all the time take it again.</summary>
    private void StandUp()
    {
        foreach (Member member in _watchers.Where(w => w.Chair >= 0).ToArray()) { _watchers.Remove(member); _members.Add(member); }
        _asks = null;
        _sideOf.Clear();
        _sideOfHouse.Clear();
        _hostLoadedAt = -1;
    }

    /// <summary>And those who came in the middle find a chair.</summary>
    private void SeatThoseWhoWatched()
    {
        foreach (Member member in _watchers.Where(w => w.Pipe != null))
        {
            Chair[] chairs = Table.Chairs;
            int chair = new[] { ChairKind.Open, ChairKind.Closed, ChairKind.Computer }.Select(kind => Array.FindIndex(chairs, c => c.Kind == kind)).FirstOrDefault(n => n >= 0, -1);
            if (chair < 0) { member.Pipe!.Send(new Parcel(Word.No).Byte((byte)Refusal.Full)); continue; }
            chairs[chair] = new Chair(ChairKind.Person, TeamFor(chair), member.Country, Name: member.Name);
            if (Table.Story is { } story) chairs[chair] = story.Dress(chair, chairs[chair]);
            (member.Chair, member.Sent, member.Loaded, member.NeedsState) = (chair, 0, false, false);
            member.Begins(0);
            member.Prints.Clear(); // those of the match that he has watched: the next one would seem to be another one on his computer
            _members.Add(member);
        }
        _watchers.Clear();
    }
}
