using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Together;

/// <summary>
/// Runs on the computer of the host and decides what comes into which tick. He collects the orders of all, puts them into
/// turns and gives the same turns to everybody; he knows nothing of the match itself. He waits for who is slow or away,
/// calls a computer for who does not come back, and brings back who does. docs/together.md
/// </summary>
internal sealed partial class Referee
{
    internal const int TickLength = 1000 / Tide.TicksPerSecond;
    internal const int PrintEvery = 5 * Tide.TicksPerSecond;
    private const int Remembers = 6000;                     // turns
    private const int FirstTry = 2000;                      // milliseconds
    private const int MostAtOnce = 40;                      // turns in one look, when the clock has jumped

    /// <summary>One person, as the referee sees him.</summary>
    private sealed partial class Member
    {
        public string Name = "";
        public ulong Print;                                 // of his key
        public int Chair = -1, Player = -1;
        public Pipe? Pipe;
        public (Pipe? Pipe, string Title) Drawing;          // the last drawing of a coast that went to him, and the way that it took
        public IPEndPoint? At;                              // where he was heard last
        public Presence Presence = Presence.Here;
        public int StuckAt;                                 // the tick he had played then
        public long AwaySince, StuckSince = -1;            // StuckSince: his program answers, but his match does not go on
        public int Did { get; set; }                        // the last tick he has played
        public int Sent;                                    // the first turn that he has not got
        private int _told;                                  // what he says that he has played. With a new host he can be ahead of him for a moment, and he says it only once
        public void Begins(int tick) => Did = _told = tick;
        /// <summary>He says how far he is, or only the referee has gone on. More than there is counts when it is there.</summary>
        public void Says(int tick, int next) { _told = Math.Max(_told, tick); Did = Math.Max(Did, Math.Min(_told, next)); }
        public bool CatchesUp;                              // he plays the turns that he has missed
        public bool Loaded, NeedsState, Differs, Left, SaidBye;      // NeedsState: he waits for a state and gets no turns meanwhile
        public readonly Queue<(Command Order, int From)> Orders = new();   // From: not before this tick
        public double Pace = 1;                             // the part of the chosen speed that his computer can keep up with
        public bool Behind;                                 // he plays older turns than he should, so his computer does what it can
        public (long At, int Did) Now, Before;              // how far he was a second ago or less, and a second before that
        public long KeepsUpSince = -1;                      // -1: he is behind
        public double TriedFrom;                            // his pace before he was let go quickly, or 0
        public int Waits = FirstTry;                        // so long he has to keep up before that is tried. Each time in vain doubles it, so a slow computer does not swing
        public double Lag;                                  // ticks from what he sees when he gives an order to the tick in which it would be done
        public readonly Dictionary<int, ulong> Prints = [];
        public (string Map, ulong Print) Land = ("", 0);    // the last coast that his computer has drawn, and its print
    }

    private readonly List<(Pipe Pipe, long Since)> _strangers = [];
    private readonly List<Member> _members = [];
    private readonly Settings _settings;
    private readonly Action<string> _note;
    private readonly Random _dice = new();
    private readonly List<Turn> _turns = [];                // from _firstTurn on
    private readonly List<long> _issuedAt = [];             // when each of them was given out
    private long _now, _realAt;
    private int _realTold = 100;                            // the speed that the slowest computer allows, in percent: so the clocks of all run evenly
    private int _firstTurn, _next, _owed;                   // _owed: so many turns somebody has whom the old host had told more than me
    private readonly List<Change> _changes = [];
    private bool _keep;
    private int _keptAt = -1;
    private Task<byte[]>? _packing;
    private double _due;                                    // milliseconds of the match that are not issued yet
    private long _last = -1, _told = -1, _began = -1, _gathers = -1;
    private int _percent = 100, _paused = -1;
    /// <summary>The host sees the result. Before that nobody can end the match for the others.</summary>
    public bool Over { get; set; }
    private readonly HashSet<Member> _back = [];            // who wants to go to the table. The first one opens it, and the others come when they like
    private bool _paceChanged, _folkChanged = true, _peersChanged = true;

    public Table Table { get; private set; }
    public MatchSetup? Setup { get; private set; }
    public bool Playing { get; private set; }
    public bool Closed { get; set; }
    public int Next => _next;
    private readonly HashSet<ulong> _sentAway = [];

    public Referee(Table table, Settings settings, Action<string> note) { (Table, _settings, _note) = (table, settings, note); WarNow = table.War; }

    /// <summary>The host is gone, and this computer goes on in his place.</summary>
    public static Referee Heir(MatchSetup setup, Person[] persons, IReadOnlyList<Turn> turns, int first, int percent, int paused, IEnumerable<int> gone, Settings settings, Action<string> note, long now)
    {
        var referee = new Referee(new Table(setup with { Players = [] }, []), settings, note) { Setup = setup, _firstTurn = first, _next = first + turns.Count, _percent = percent, _realTold = percent, _gathers = now, _began = now, Playing = true };
        referee._turns.AddRange(turns);
        referee._issuedAt.AddRange(Enumerable.Repeat(now, turns.Count));
        foreach (Person p in persons) referee._members.Add(new Member { Name = p.Name, Print = p.Key, Player = p.Player, Loaded = true, Presence = p.Presence == Presence.Led ? Presence.Led : Presence.Away, AwaySince = now, Did = referee._next, Sent = referee._next });
        foreach (Member member in referee._members.Where(m => gone.Contains(m.Player))) member.Left = true;
        referee._paused = referee._members.Any(m => m.Player == paused && !m.Left) ? paused : -1;
        return referee;
    }

    /// <summary>A saved match that stands still: no computer touches the army of a friend before somebody lets it go on without him.</summary>
    public bool Rests { get; set; }

    /// <summary>Somebody knocks. Who he is he says himself.</summary>
    public void Knock(Pipe pipe, long now)
    {
        if (_strangers.Count >= 32) _strangers.RemoveAt(0); // whoever knocks and says nothing does not close the door for the others
        _strangers.Add((pipe, now));
    }

    /// <summary>Whether somebody is still at the other end of this pipe.</summary>
    public bool Uses(Pipe pipe) => Everybody.Any(m => m.Pipe == pipe) || _strangers.Any(s => s.Pipe == pipe);

    /// <summary>Where each person of the match is, or was when he was heard last.</summary>
    public IEnumerable<(int Player, IPEndPoint At)> Places()
    {
        foreach (Member member in _members)
        {
            if (member.Pipe is Link link) member.At = link.There;
            if (member.At is { } at) yield return (member.Player, at);
        }
    }

    /// <summary>He has said that he goes.</summary>
    public bool HasLeft(int player) => _members.Any(m => m.Player == player && m.Left && m.SaidBye);

    // --- What the host may do at the table ---

    private Chair[]? _before; // what everybody had chosen before the mission: there each has the country of the story

    public void SetFrame(MatchSetup frame, WaveSide? waves = null, StorySide? story = null)
    {
        if (RaceRuns || story != null && _members.Count > 2) return; // nobody is sent away by it
        if (frame.AgainstOne) waves ??= Table.Waves ?? new WaveSide(); else waves = null;
        int room = RoomOf(frame), teams = MapFile.PlacesOf(frame.Map);
        Chair[] chairs = Table.Chairs;
        // The waves take the place of the computers on the other side: nobody meant to have his enemies as friends.
        if (waves != null && Table.Waves == null) for (int n = 0; n < chairs.Length; n++) if (chairs[n].Kind == ChairKind.Computer && chairs[n].Team != chairs[0].Team) chairs[n] = new Chair(ChairKind.Closed, 0);
        Member[] stay = [.. _members.Where(m => StaysReady(m.Chair))]; // before anybody moves
        if (chairs.Length > room)
        {
            // Persons move up before places are lost. Who finds none has to go.
            Chair[] ordered = [.. chairs.OrderBy(c => c.Kind == ChairKind.Person ? 0 : c.Kind == ChairKind.Computer ? 1 : 2)];
            foreach (Member member in _members) member.Chair = Array.IndexOf(ordered, chairs[member.Chair]);
            chairs = ordered[..room];
            _peersChanged = true;
            foreach (Member member in _members.Where(m => m.Chair >= room).ToArray()) SendAway(member, Refusal.Full);
        }
        else if (chairs.Length < room) chairs = [.. chairs, .. Enumerable.Range(chairs.Length, room - chairs.Length).Select(n => new Chair(ChairKind.Closed, n))];
        bool other = Table.Frame.Map != frame.Map, ends = Table.Story != null && story == null;
        if (story != null) _before ??= [.. chairs];
        for (int n = 0; n < chairs.Length; n++)
            if (story != null) chairs[n] = story.Dress(n, chairs[n]);
            else if (ends && n < 2) chairs[n] = chairs[n] with { Country = _before?[n].Country ?? Together.Table.Any, Colour = _before?[n].Colour ?? -1 };
        if (story == null) _before = null;
        // The host is always ready: else he could not start any more after a change.
        for (int n = 0; n < chairs.Length; n++)
            chairs[n] = chairs[n] with { Ready = chairs[n].Kind == ChairKind.Person && (n == 0 || stay.Any(m => m.Chair == n)), Team = waves != null || story != null ? 0 : Table.Waves != null || ends ? n % teams : chairs[n].Team < teams ? chairs[n].Team : teams == 2 ? 1 : n, Start = other ? -1 : chairs[n].Start };
        Table = new Table(frame with { Players = [], Shared = false }, chairs, waves, story);
        TellTable();
    }

    internal static int RoomOf(MatchSetup frame) => frame.Mission != null ? 2 : MapFile.PlacesOf(frame.Map) is var starts && frame.AgainstOne ? Math.Min(Together.Table.MostDefenders, Math.Max(2, starts - 1)) : starts == 2 ? 4 : starts;

    /// <summary>The host changes a place: his own, that of a computer, or an open one. A place with a person he can only close, and then the person has to go; he can also put him into a team.</summary>
    public void SetChair(int n, Chair chair)
    {
        if ((uint)n >= (uint)Table.Chairs.Length) return;
        if (Table.Story is { } story) { if (Table.Chairs[n].Kind != ChairKind.Person || chair.Kind == ChairKind.Person) return; chair = story.Dress(n, new Chair(ChairKind.Open, 0)); }
        Chair old = Table.Chairs[n];
        if (old.Kind == ChairKind.Person)
        {
            Member member = _members.First(m => m.Chair == n);
            if (chair.Kind != ChairKind.Person) { if (n == 0) return; _sentAway.Add(member.Print); SendAway(member, Refusal.SentAway); if (member.Pipe is Link link) Expels?.Invoke(link.There); Table.Chairs[n] = chair with { Name = "", Ready = false }; TellTable(); return; }
            chair = old with { Team = chair.Team, Extra = Math.Clamp(chair.Extra, 0, PlayerSetup.MostExtra), Ready = n == 0 || old.Ready }; // country, colour and place are his own wish: the page may still show those of a mission
        }
        else if (chair.Kind == ChairKind.Person) return;
        else chair = chair with { Name = "", Ready = false };
        Take(n, chair);
    }

    /// <summary>The team of a chair on this coast. A closed one can have a number that the coast does not have, and nobody could begin a match with it.</summary>
    private int TeamFor(int chair) => Table.Waves != null || Table.Story != null ? 0 : Table.Chairs[chair].Team is >= 0 and var team && team < MapFile.PlacesOf(Table.Frame.Map) ? team : chair % MapFile.PlacesOf(Table.Frame.Map);

    // Nobody gets a place or a colour that a person has. A computer gives way.
    private void Take(int n, Chair chair)
    {
        Chair[] chairs = Table.Chairs;
        Chair old = chairs[n];
        int teams = MapFile.PlacesOf(Table.Frame.Map);
        if (Table.War is { } war) chair = Dress(war, chair, old);
        if (Table.Waves != null) chair = chair with { Team = 0 };
        if ((uint)chair.Team >= (uint)teams) chair = chair with { Team = TeamFor(n) };
        if (chair.Start >= teams || teams == 2) chair = chair with { Start = -1 };
        for (int other = 0; other < chairs.Length; other++)
        {
            if (other == n || !chairs[other].Plays) continue;
            bool person = chairs[other].Kind == ChairKind.Person;
            if (chair.Colour >= 0 && chairs[other].Colour == chair.Colour) { if (person) chair = chair with { Colour = old.Colour }; else chairs[other] = chairs[other] with { Colour = -1 }; }
            if (chair.Start >= 0 && chairs[other].Start == chair.Start) { if (person) chair = chair with { Start = old.Start }; else chairs[other] = chairs[other] with { Start = -1 }; }
        }
        chairs[n] = chair;
        TellTable();
    }

    private void SendAway(Member member, Refusal why)
    {
        member.Pipe?.Send(new Parcel(Word.No).Byte((byte)why));
        _members.Remove(member);
    }

    // Nobody fights himself: a computer that has the country of a person gives way, and chance finds another one for it.
    private void PartFromPersons()
    {
        if (Table.Story != null || Table.War != null) return;
        bool Taken(string country) => country != Together.Table.Any && Table.Chairs.Any(c => c.Kind == ChairKind.Person && c.Country == country);
        for (int n = 0; n < Table.Chairs.Length; n++) if (Table.Chairs[n] is { Kind: ChairKind.Computer } one && Taken(one.Country)) Table.Chairs[n] = one with { Country = Together.Table.Any };
        if (Table.Waves is { } waves && Taken(waves.Country)) Table = Table with { Waves = waves with { Country = Together.Table.Any } };
    }

    private void TellTable()
    {
        PartFromPersons();
        CompareLand();
        FollowTourney();
        foreach (Member member in _members) ShowTable(member);
    }

    private void ShowTable(Member member)
    {
        Draw(member, Table.Frame.Map);
        TellWar(member);
        TellEvening(member);
        if (Open) TellOpen(member);
        member.Pipe?.Send(new Parcel(Word.Table).Num(member.Chair).Put(Table));
    }

    // The table is told again with every click. A drawing of the host can be six thousand letters, so it goes once on every way.
    private static void Draw(Member member, string map)
    {
        if (member.Pipe == null || !NewCoast.OwnCoast.IsTitle(map) || member.Drawing == (member.Pipe, map)) return;
        member.Pipe.Send(Post.Drawing(map));
        member.Drawing = (member.Pipe, map);
    }

    /// <summary>On a coast that the game draws all must have drawn the same as the host.</summary>
    private void CompareLand()
    {
        string map = NewCoast.OwnCoast.Card(Table.Frame.Map);
        bool drawn = NewCoast.Coast.IsTitle(map) || NewCoast.OwnCoast.IsTitle(map);
        Member? host = _members.Find(m => m.Chair == 0);
        for (int n = 0; n < Table.Chairs.Length; n++)
        {
            LandState land = !drawn || _members.Find(m => m.Chair == n) is not { } member ? LandState.Same : member.Land.Map != map ? LandState.Waits
                : host == null || host.Land.Map != map || host.Land.Print == member.Land.Print ? LandState.Same : LandState.Other; // the host waits himself then
            if (Table.Chairs[n].Land != land) Table.Chairs[n] = Table.Chairs[n] with { Land = land };
        }
    }

    /// <summary>Everybody gets the set-up and builds the world of the match.</summary>
    public bool Start(ulong seed, long now)
    {
        if (Setup != null || Table.Missing != null || !HasBoth) return false;
        if (Table.Race != null) return StartRace(seed, now);
        Setup = Seated(Deal(seed, out int[] players)).ForFriends();
        _back.Clear();
        SeatWatchers(players);
        foreach (Member member in _members) (member.Player, member.Presence, member.AwaySince) = (players[member.Chair], Presence.Loading, now);
        foreach (Member member in _members) Begin(member, false);
        foreach (Member member in _watchers) BeginWatching(member, -1);
        (_began, _last) = (now, now);
        return true;
    }

    private void Begin(Member member, bool state)
    {
        Draw(member, Setup!.Map);
        TellWar(member);
        TellEvening(member); // whoever comes back with a new program may be the next host
        if (Open) TellOpen(member);
        member.Pipe?.Send(new Parcel(Word.Begin).Yes(state).Num(member.Player).Put(Setup!).Put(Persons()).Num(_percent).Num(_paused).Num(HostPlayer));
        _peersChanged = _folkChanged = true;
    }

    private Person[] Persons() => [.. _members.OrderBy(m => m.Player).Select(m => new Person(m.Player, m.Name, m.Print, m.Presence, Math.Min(m.Pipe?.Trip ?? 0, 100_000)))];

    // --- All the time ---

    public void Look(long now)
    {
        if (_last < 0) _last = now;
        _now = now;
        for (int n = _strangers.Count - 1; n >= 0; n--)
        {
            (Pipe pipe, long since) = _strangers[n];
            try { if (pipe.Read() is { } first) { _strangers.RemoveAt(n); Meet(pipe, first, now); } else if (now - since > 5000) _strangers.RemoveAt(n); }
            catch (BadParcelException problem) { _note($"a stranger: {problem.Message}"); _strangers.Remove((pipe, since)); }
        }
        TendOpen(now);
        foreach (Member member in _members.ToArray())
        {
            if (member.Pipe is Link { Broken: true }) { _note($"{member.Name} sends too much"); Lose(member, now); continue; }
            // No more than so many messages in one look: whoever floods us waits.
            for (int n = 0; n < 400 && member.Pipe?.Read() is { } message; n++)
                try { Hear(member, message, now); }
                catch (BadParcelException problem) { _note($"{member.Name}: {problem.Message}"); Lose(member, now); break; }
        }
        LookAtWatchers(now);
        TellMarks(now);
        if (Setup == null) { foreach (Member member in _members.Where(m => m.Pipe!.Silence(now) > _settings.Gone).ToArray()) Stand(member); TellTrips(now); LookRace(now); TellPeersAtTable(); }
        else if (!Playing) WaitForLoading(now);
        else Play(now);
        LookAtOrder(now);
        TellNews(now);
        if (_back.Count > 0 && Over) Again(); // as soon as nobody is in the middle of the list
        _last = now;
    }

    private void Meet(Pipe pipe, byte[] first, long now)
    {
        var from = new Unpacking(first);
        if ((Word)from.Byte() != Word.Me) throw new BadParcelException("He does not say who he is");
        string name = from.Text(Post.MostName), country = from.Text(20);
        ulong print = Passport.PrintOf(from.Long());
        int has = from.Num(-1);
        bool builds = from.Yes();
        from.End();
        if (pipe is Link link) (link.MostMessage, link.MostUnread) = (1 << 16, 4000);
        if (Called.NameOf(name).Length == 0) name = Called.Of("?", Called.CrestOf(name));
        if (_sentAway.Contains(print)) { Refuse(Refusal.SentAway); return; }
        if (!MayTakePlace(pipe, print)) { Refuse(Refusal.Full); return; }
        Member? known = _members.Find(m => m.Print == print);
        if (known is { Pipe: Link old } && Misses != null && pipe is Link his && !old.There.Equals(his.There) && old.Silence(now) < 1000 && !known.Left) { _note($"{known.Name} is here already"); Refuse(Refusal.Running); return; } // nobody takes the chair of somebody who sits on it
        if (Setup != null)
        {
            // Only who was in the match from the start comes back into it.
            if (known == null) { LetWatch(pipe, name, country, print, has, now); return; }
            ComeBack(known, pipe, has, builds, now);
            return;
        }
        if (known != null) { if (known.Chair == 0) { Refuse(Refusal.Running); return; } (known.Pipe, _peersChanged) = (pipe, true); ShowTable(known); return; } // the others have to know where he is now
        int chair = Array.FindIndex(Table.Chairs, c => c.Kind == ChairKind.Open);
        if (_members.Count > 0 && chair < 0 || Closed) { Refuse(Refusal.Full); return; }
        chair = _members.Count == 0 ? 0 : FindPlace(print, chair);
        name = Apart(name);
        _members.Add(new Member { Name = name, Print = print, Pipe = pipe, Chair = chair });
        Table.Chairs[chair] = new Chair(ChairKind.Person, Table.Chairs[chair].Team, chair == 0 ? Table.Chairs[0].Country : Country.Find(country)?.Id ?? Together.Table.Any, chair == 0 ? Table.Chairs[0].Colour : -1, chair == 0 ? Table.Chairs[0].Start : -1, Name: name, Ready: chair == 0);
        if (_before != null && chair < _before.Length) _before[chair] = Table.Chairs[chair]; // his own country comes back when the host leaves the mission
        if (Table.Story is { } story) Table.Chairs[chair] = story.Dress(chair, Table.Chairs[chair]);
        if (Table.War is { } war)
        {
            if (war.WithoutThese([.. Table.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Country)]) is var other && other != war) Table = Table with { War = WarNow = war = other };
            Table.Chairs[chair] = Dress(war, Table.Chairs[chair], null, print);
        }
        TakePlace(_members[^1]);
        TellTable();

        void Refuse(Refusal why) => pipe.Send(new Parcel(Word.No).Byte((byte)why));
    }

    // Two of the same name could not be told apart, and nobody who has not chosen one yet has another. The second gets a number.
    private string Apart(string name) => Apart(name, [.. Everybody.Select(m => m.Name)]);

    internal static string Apart(string name, string[] taken) => Called.Apart(name, taken);

    private void Stand(Member member)
    {
        _members.Remove(member);
        _peersChanged = true;
        Table.Chairs[member.Chair] = Table.Story is { } story ? story.Dress(member.Chair, new Chair(ChairKind.Open, 0)) : new Chair(ChairKind.Open, Table.Chairs[member.Chair].Team);
        TellTable();
    }

    private void Hear(Member member, byte[] message, long now)
    {
        var from = new Unpacking(message);
        if (message.Length > 0 && !MaySay(member, (Word)message[0], now)) return;
        switch ((Word)from.Byte())
        {
            case Word.Here: HearIsHere(member, now); break;
            case Word.Wish when Setup == null:
                Chair wish = Post.ReadChair(ref from), own = Table.Chairs[member.Chair];
                if (Table.Story != null) { Take(member.Chair, own with { Ready = member.Chair == 0 || wish.Ready }); break; }
                Take(member.Chair, own with { Country = wish.Country, Colour = wish.Colour, Start = wish.Start, Team = wish.Team, Ready = member.Chair == 0 || wish.Ready });
                break;
            case Word.Land when Setup == null:
                member.Land = (from.Text(60), from.Long());
                if (member.Land.Map == NewCoast.OwnCoast.Card(Table.Frame.Map)) TellTable();
                break;
            case Word.Mark when Setup == null: TakeMark(member, ref from); break;
            case Word.War when Setup == null: TakeNewer(member, ref from); break;
            case Word.Try when Setup == null: TakeTry(member, ref from); break;
            case Word.Sign when Setup != null: TakeSign(member, ref from, now); break;
            case Word.Hand: TakeHand(member, ref from, now); break;
            case Word.Loaded when Setup != null: member.Loaded = true; break;
            case Word.Order when Setup != null:
                Command order = Tamed(member, Post.Order(ref from), now);
                int seen = Math.Clamp(from.Num(0), 0, _next);
                // Whatever he writes there: he can only give orders of his own. A computer that plays for him has the word until he is back.
                if (member.Orders.Count >= 2000 || member.Presence == Presence.Led) break;
                member.Lag += (Math.Min(_next - seen, MostLag) - member.Lag) * 0.2;
                // Nobody has quicker hands because the referee sits with him: all wait as long as the one with the longest way.
                member.Orders.Enqueue((order with { Player = (byte)member.Player }, Math.Min(_next, seen) + (int)Math.Round(_members.Where(m => m.Presence == Presence.Here).Select(m => m.Stranger ? Math.Min(m.Lag, MostLag / 2) : m.Lag).DefaultIfEmpty().Max())));
                break;
            case Word.Did when Playing: member.Says(from.Num(0), _next); break;
            case Word.Print when Playing:
                (int when, ulong print) = (from.Num(0), from.Long());
                if (member.Differs && !member.Loaded) break; // it is from the world that he had before he got the right one
                member.Prints[when] = print;
                if (member.Prints.Count > 60) member.Prints.Remove(member.Prints.Keys.Min());
                break;
            case Word.SetPace when Setup != null:
                int percent = from.Num(50, 1600);
                bool pause = from.Yes();
                if (percent != _percent) _realTold = percent;
                (_percent, _paused, _paceChanged) = (percent, pause ? _paused >= 0 ? _paused : member.Player : -1, true);
                break;
            case Word.Turns when _gathers >= 0:
                // Another one had heard more of the old host than I.
                int first = from.Num(0);
                for (int count = from.Num(0, Post.MostTurns), n = 0; n < count; n++) { Turn turn = Post.ReadTurn(ref from); if (first + n == _next) Issue(turn with { Keep = false }); }
                break;
            case Word.Answer when Playing: HearAnswer(member, from.Num(0, World.MostPlayers - 1), from.Yes()); break;
            case Word.Again when Playing || Setup is { War: not 0 }: _back.Add(member); break;
            case Word.Again when Setup == null:
                if (Table.Chairs[member.Chair] is { Away: true } chair) { Table.Chairs[member.Chair] = chair with { Away = false }; TellTable(); }
                break;
            case Word.Bye:
                if (Setup == null) Stand(member);
                else { member.Left = member.SaidBye = true; Lose(member, now); }
                return;
            case Word.Me or Word.Wish or Word.Land or Word.Loaded or Word.Order or Word.Did or Word.Print or Word.SetPace or Word.Turns or Word.Again or Word.Mark or Word.War or Word.Answer or Word.Ask or Word.Try or Word.Sign: return; // a little too late
            default: throw new BadParcelException("That is for the referee to say");
        }
        from.End();
    }

    private void Lose(Member member, long now)
    {
        member.Pipe = null;
        if (Setup == null) { Stand(member); return; }
        if (member.Presence is Presence.Here or Presence.Slow or Presence.Loading) (member.Presence, member.AwaySince, _folkChanged) = (Presence.Away, now, true);
    }

    private void WaitForLoading(long now)
    {
        // A slow computer may take its time, but somebody who is not heard any more does not hold up the others.
        foreach (Member member in _members) if (!member.Loaded && (member.Pipe == null || member.Pipe.Silence(now) > _settings.LoadingSilent || now - _began > _settings.Loading || LoadsTooLong(member, now))) { if (member.Presence != Presence.Led) CallComputer(member); }
        if (_members.Any(m => !m.Loaded && m.Presence != Presence.Led)) return;
        foreach (Member member in _members)
            if (!member.Loaded) member.NeedsState = false;
            else { member.Presence = Presence.Here; _changes.RemoveAll(c => c.Player == member.Player); } // it was close, but he is there
        (Playing, _folkChanged, _due) = (true, true, 0);
    }

    private void CallComputer(Member member)
    {
        _note($"a computer plays for {member.Name}");
        _changes.Add(new Change(ChangeKind.ComputerTakes, (byte)member.Player, _settings.StandIn));
        (member.Presence, _folkChanged) = (Presence.Led, true);
        member.Orders.Clear();
        if (_paused == member.Player) (_paused, _paceChanged) = (-1, true);
    }

    private void ComeBack(Member member, Pipe pipe, int has, bool builds, long now)
    {
        bool goesOn = !(Open && has >= _next) && has >= _firstTurn - 1 && (has >= 0 || _next < 10 * Tide.TicksPerSecond) && (has < _next || _gathers >= 0);
        if (Playing && !goesOn && Over) { pipe.Send(new Parcel(Word.No).Byte((byte)Refusal.Running)); return; } // nobody plays any more
        _note($"{member.Name} knocks and has {has} of {_next}");
        bool led = member.Presence == Presence.Led;
        (member.Pipe, member.CatchesUp) = (pipe, true);
        member.Left = member.SaidBye = member.Differs = false;
        member.Prints.Clear();
        member.Orders.Clear();
        if (!Playing)
        {
            (member.NeedsState, member.Loaded, _folkChanged) = (false, false, true);
            if (member.Presence != Presence.Led) member.Presence = Presence.Loading;
            Begin(member, false);
        }
        else if (goesOn)
        {
            // He has the match and only misses some turns. After the host was lost he may even have more than I.
            Begin(member, false);
            (member.Sent, member.NeedsState, member.Loaded) = (Math.Min(has + 1, _next), false, !builds);
            member.Begins(0);
            member.Says(has + 1, _next);
            if (!led) (member.Presence, member.AwaySince, _folkChanged) = (builds ? Presence.Loading : Presence.Here, now, true);
            // Nothing may be given out before I have what he has: else one tick would have two turns.
            if (has >= _next) { _owed = Math.Max(_owed, has + 1); pipe.Send(new Parcel(Word.Give).Num(_next)); }
            if (_gathers < 0) pipe.Send(new Parcel(Word.Resume).Num(_next));
        }
        else
        {
            if (!MayHaveState(member, now)) return;
            (member.NeedsState, member.Loaded, _keep, _folkChanged) = (true, false, true, true);
            if (!led) CallComputer(member); // building the world takes him a while, and nobody waits for it
            Begin(member, true);
        }
        if (pipe is Link link) link.MostMessage = 1 << 20; // the turns that the old host gave out
    }

    private void Play(long now)
    {
        if (_gathers >= 0)
        {
            // Everybody who was there finds the new host, or his time is up.
            bool all = _members.All(m => m.Left || m.Presence is Presence.Led or Presence.Here or Presence.Loading);
            if (now - _gathers < 700 || (!all || _next < _owed) && now - _gathers < _settings.Gather) return;
            (_gathers, _owed) = (-1, 0);
            // What the old host had said last of a computer that takes over or leaves has perhaps reached nobody. So it is said again for all.
            foreach (Member member in _members)
            {
                if (member.Presence != Presence.Led && (member.Left || member.Presence == Presence.Away)) CallComputer(member);
                else if (!Rests || member.Presence != Presence.Led) _changes.Add(member.Presence == Presence.Led ? new Change(ChangeKind.ComputerTakes, (byte)member.Player, _settings.StandIn) : new Change(ChangeKind.PersonIsBack, (byte)member.Player));
                if (!member.NeedsState) member.Pipe?.Send(new Parcel(Word.Resume).Num(_next));
            }
            _note("the match goes on with a new host");
            _last = now;
        }
        if (Rests && _paused < 0)
        {
            Rests = false;
            foreach (Member member in _members) if (member.Presence == Presence.Led) _changes.Add(new Change(ChangeKind.ComputerTakes, (byte)member.Player, _settings.StandIn));
        }
        bool waits = false;
        double pace = _percent / 100.0;
        foreach (Member member in _members)
        {
            long silent = member.Pipe?.Silence(now) ?? long.MaxValue;
            member.Says(0, _next);
            TendArmy(member, silent, now);
            switch (member.Presence)
            {
                case Presence.Here or Presence.Slow:
                    if (silent > _settings.Hiccup) { (member.Presence, member.AwaySince, _folkChanged) = (Presence.Away, now, true); goto case Presence.Away; }
                    // How long ago the turn was given out that he plays now, in milliseconds. A little of it is only the way.
                    // When the match is over nobody plays turns any more, and nobody is stuck: who sits at the result still can be the next host.
                    double behind = Over || member.Did >= _next - 1 ? 0 : // the last one alone holds nobody up, else each would wait for the other
                        now - _issuedAt[Math.Max(0, member.Did - _firstTurn)] - member.Pipe!.Trip - 500;
                    // So the speed is found that his computer can do, and he sees the match as it is and not as it was long ago.
                    double passed = Math.Min(now - _last, 500) / 1000.0;
                    if (now - member.Now.At >= 1000) (member.Before, member.Now) = (member.Now, (now, member.Did));
                    // His picture hung for a moment, and now he has played all that he missed: that is how quick his computer is.
                    if (member.Behind && behind <= 0 && member.Before.At > 0) member.Pace = Math.Clamp((member.Did - member.Before.Did) * (double)TickLength / (now - member.Before.At) / (_percent / 100.0), member.Pace, 1);
                    member.Behind = behind > 0;
                    // Who was away, or stands still, is not slow.
                    if (behind <= 0)
                    {
                        if (member.KeepsUpSince < 0) member.KeepsUpSince = now;
                        long keepsUp = now - member.KeepsUpSince;
                        bool quickly = member.Pace < 1 && keepsUp >= member.Waits;
                        if (quickly && member.TriedFrom == 0) member.TriedFrom = member.Pace;
                        if (member.Pace >= 1 && keepsUp >= member.Waits + 10_000) (member.Waits, member.TriedFrom) = (FirstTry, 0);
                        (member.CatchesUp, member.Pace) = (false, Math.Min(1, member.Pace + (quickly ? 0.35 : 0.05) * passed));
                    }
                    else if (behind < 3000 && !member.CatchesUp) member.Pace = Math.Max(0.1, member.Pace * (1 - 0.5 * passed * Math.Min(1, behind / 500)));
                    if (behind > 0)
                    {
                        if (member.TriedFrom > 0) (member.Pace, member.Waits, member.TriedFrom) = (Math.Min(member.Pace, member.TriedFrom), Math.Min(2 * member.Waits, 64_000), 0);
                        member.KeepsUpSince = -1;
                    }
                    bool slow = member.Pace < (member.Presence == Presence.Slow ? 0.95 : 0.8);
                    if (slow != (member.Presence == Presence.Slow)) (member.Presence, _folkChanged) = (slow ? Presence.Slow : Presence.Here, true);
                    if (behind < 2800) member.StuckSince = -1;
                    else if (member.StuckSince < 0) (member.StuckSince, member.StuckAt) = (now, member.Did);
                    else if (now - member.StuckSince > 2 * _settings.Patience) // twice, for he answers: perhaps he only draws his first picture
                    {
                        // Slow is not gone: whoever does a tick in a second keeps his army, and the others go with him.
                        bool stands = (member.Did - member.StuckAt) * 20L * TickLength < now - member.StuckSince;
                        member.StuckSince = -1;
                        _note($"{member.Name} is {behind:F0} ms behind for long: {member.Did} of {_next}, {member.StuckAt} before, pace {member.Pace:F2}");
                        if (stands) { CallComputer(member); break; }
                    }
                    if (!member.Stranger) pace = Math.Min(pace, _percent / 100.0 * member.Pace * Math.Clamp(1 - behind / 3000, 0, 1));
                    break;
                case Presence.Away:
                    if (silent < _settings.Hiccup && !member.NeedsState) { (member.Presence, member.CatchesUp, _folkChanged) = (Presence.Here, true, true); break; }
                    if (member.Left || now - member.AwaySince > _settings.Patience) { CallComputer(member); break; }
                    waits |= !member.Stranger;
                    break;
                case Presence.Loading:
                    // His world is built anew because it did not agree. The others wait, for it is no fault of his.
                    if (member.Pipe == null || silent > _settings.LoadingSilent || now - member.AwaySince > _settings.Loading) { CallComputer(member); break; }
                    if (!member.Loaded || member.Did < _next - 10) { waits = true; break; }
                    _changes.Add(new Change(ChangeKind.PersonIsBack, (byte)member.Player)); // perhaps a computer had taken over just before
                    (member.Presence, _folkChanged) = (Presence.Here, true);
                    break;
                case Presence.Led:
                    if (member.Pipe is Link { Waiting: > 20_000 }) member.Pipe = null; // he does not listen any more, and nothing is kept for him
                    if (member.Held != OpenNews.None || member.Left || !member.Loaded || member.NeedsState || silent > _settings.Hiccup || member.Did < _next - Math.Max(20, _percent * 20 / 100)) break;
                    if (_changes.Any(c => c.Player == member.Player)) break;
                    _changes.Add(new Change(ChangeKind.PersonIsBack, (byte)member.Player));
                    (member.Presence, _folkChanged) = (Presence.Here, true);
                    _note($"{member.Name} is back");
                    break;
            }
        }
        // A state is made between two turns. Without a new one it would never come.
        if (_keep && _keptAt < 0 && _packing == null) { _keptAt = _next; _keep = false; Issue(Gather() with { Keep = true }); }
        Compare(now);
        int real = (int)Math.Round(_percent * (_members.Where(m => m.Presence is Presence.Here or Presence.Slow && !m.Stranger).Select(m => m.Pace).DefaultIfEmpty(1).Min()));
        if (!waits && _paused < 0 && (Math.Abs(real - _realTold) * 100 > 4 * _realTold || real == _percent && _realTold != real) && now - _realAt > 300) (_realTold, _realAt, _paceChanged) = (real, now, true);
        if (waits || _paused >= 0) _due = 0;
        else _due = Math.Min(_due + (now - _last) * pace, MostAtOnce * TickLength);
        while (_due >= TickLength) { _due -= TickLength; Issue(Gather()); }
        Deliver();
    }

    // The longest way that all others wait for too: 300 milliseconds. Whoever is farther away has to live with it.
    private double MostLag => Math.Max(2, 300.0 / TickLength * _percent / 100);

    private Turn Gather()
    {
        List<Command>? orders = null;
        foreach (Member member in _members) for (int n = 0; n < Post.MostOrders && member.Orders.TryPeek(out var next) && next.From <= _next && MayOrder(member, next.Order); n++) (orders ??= []).Add(member.Orders.Dequeue().Order);
        if (orders == null && _changes.Count == 0) return Turn.Empty;
        Change[] changes = [.. _changes];
        _changes.Clear();
        return new Turn(orders == null ? [] : [.. orders], changes);
    }

    private void Issue(Turn turn)
    {
        _turns.Add(turn);
        _issuedAt.Add(_now);
        _next++;
        if (_turns.Count <= Remembers + 500) return;
        // Somebody who still needs an old one is given up: he gets a state when he comes back.
        _turns.RemoveRange(0, 500);
        _issuedAt.RemoveRange(0, 500);
        _firstTurn += 500;
        foreach (Member member in _members) if (member.Sent < _firstTurn && !member.NeedsState) member.Pipe = null;
        foreach (Member member in _watchers) if (member.Sent < _firstTurn && !member.NeedsState) member.Pipe = null;
    }

    private void Deliver()
    {
        foreach (Member member in Everybody)
            while (member is { Pipe: not null, NeedsState: false } && member.Sent < _next)
            {
                int count = Math.Min(_next - member.Sent, 200);
                Parcel parcel = new Parcel(Word.Turns).Num(member.Sent).Num(count);
                for (int n = 0; n < count; n++) parcel.Put(_turns[member.Sent + n - _firstTurn]);
                member.Pipe.Send(parcel);
                member.Sent += count;
            }
    }

    /// <summary>The state of the match before the turn with this number, from the computer of the host.</summary>
    public void Offer(int tick, byte[] state, Chronicle chronicle, Past past)
    {
        if (tick != _keptAt || _packing != null) return;
        byte[] rest = new Parcel().Put(chronicle).Put(past).ToArray();
        _packing = Task.Run(() => { var parcel = new Parcel(Word.State); return parcel.Num(tick).Bytes(rest).Bytes(Pack.Small(state)).ToArray(); });
        if (_settings.AtOnce) _packing.Wait();
    }

    private void Compare(long now)
    {
        if (_packing is { IsCompleted: true } && _keptAt < _firstTurn)
        {
            // It took so long that the turns behind it are gone. Another one is made.
            _note("a state was too old");
            (_packing, _keptAt, _keep) = (null, -1, Everybody.Any(m => m.NeedsState));
        }
        else if (_packing is { IsCompleted: true })
        {
            byte[] state = _packing.Result;
            foreach (Member member in Everybody)
                if (member.NeedsState && member.Pipe != null)
                {
                    member.Pipe.Send(state);
                    (member.NeedsState, member.Sent) = (false, _keptAt);
                    member.Begins(_keptAt);
                }
            _note($"a state of {state.Length / 1024} KB is on its way");
            (_packing, _keptAt) = (null, -1);
        }
        if (Everybody.FirstOrDefault(m => m.Pipe is not (null or Link)) is not { } host) return;
        foreach (Member member in _members.ToArray())
        {
            if (member == host || member.Differs || member.Presence is Presence.Away or Presence.Loading || member.Prints.Count == 0) continue;
            foreach ((int tick, ulong print) in member.Prints.ToArray())
            {
                if (!host.Prints.TryGetValue(tick, out ulong own)) { if (host.Prints.Count > 0 && host.Prints.Keys.Min() > tick) member.Prints.Remove(tick); continue; }
                if (own != print && (_keptAt >= 0 || _packing != null)) break; // one state after the other
                member.Prints.Remove(tick);
                if (own == print) continue;
                // He keeps his own state of the same moment and says later in what the two differ.
                _note($"{member.Name} does not agree at tick {tick}");
                (member.Differs, member.Loaded, _folkChanged) = (true, false, true);
                if (Disagrees(member, now)) break;
                Turn next = Gather();
                _keptAt = _next;
                // The last turn that he gets on his own way is the one with the mark.
                Issue(next with { Keep = true });
                Deliver();
                member.NeedsState = true;
                member.Pipe?.Send(new Parcel(Word.Differs).Num(tick));
                member.Prints.Clear();
                break;
            }
        }
        foreach (Member member in _members) if (member.Differs && member.Presence is Presence.Here or Presence.Slow) member.Differs = false;
    }

    // --- News for all ---

    private void TellTrips(long now)
    {
        if (now - _told < 1000) return;
        _told = now;
        ToAll(new Parcel(Word.Folk).Put(PersonsAtTable()));
    }

    private void TellNews(long now)
    {
        if (Setup == null || _members.Count == 0) return;
        if (_folkChanged || now - _told > 1000) { ToAll(new Parcel(Word.Folk).Put(Persons())); (_told, _folkChanged) = (now, false); }
        if (_paceChanged) { ToAll(new Parcel(Word.Pace).Num(_percent).Num(_paused).Num(Math.Clamp(_realTold, 1, _percent))); _paceChanged = false; }
        if (!_peersChanged) return;
        TellPeers(m => m.Player);
    }

    // Where the others are, for the day when the host is gone.
    private void TellPeers(Func<Member, int> number)
    {
        _peersChanged = false;
        Member[] at = InOrder(number); // the first one goes on when the host is gone
        var parcel = new Parcel(Word.Peers).Num(at.Length);
        foreach (Member member in at) parcel.Byte((byte)number(member)).Put(((Link)member.Pipe!).There);
        if (Open) foreach (Member member in _members) member.Pipe?.Send(parcel); else ToAll(parcel); // who only looks on does not need to know where the others are
    }

    private void ToAll(Parcel parcel) { foreach (Member member in Everybody) member.Pipe?.Send(parcel); }

    /// <summary>One more match: everybody who is still there sits at the table again, with what he had chosen.</summary>
    private void Again()
    {
        if (Setup == null) return;
        StandUp();
        Member[] here = [.. _members.Where(m => m.Pipe != null && !m.Left).OrderBy(m => m.Pipe is not Link ? 0 : 1).ThenBy(m => m.Player)];
        if (Setup.War != 0 && WarNow != null) { SitDownAtWar(here); return; }
        Chair[] chairs = Table.Chairs;
        if (chairs.Length == 0)
        {
            // I became the host in the middle of the match and have never seen the table.
            // The waves of survival are the last player and have no chair.
            chairs = [.. (Setup.AgainstOne ? Setup.Players.SkipLast(1) : Setup.Players).Select(p => new Chair(p.Computer is null ? ChairKind.Open : ChairKind.Computer, p.Side, p.Country ?? Together.Table.Any, p.Colour ?? -1, p.Start ?? -1, p.Computer ?? BotLevel.Medium, Extra: p.Extra))];
            foreach (Member member in _members) member.Chair = member.Player;
            if (Setup.Mission is { } played) // only the two persons have a chair
            {
                int friend = MissionPlan.Find(played)!.Friend;
                chairs = [chairs[0], chairs[friend]];
                foreach (Member member in _members) member.Chair = member.Player == 0 ? 0 : 1;
            }
            chairs = [.. chairs, .. Enumerable.Range(chairs.Length, RoomOf(Setup) - chairs.Length).Select(n => new Chair(ChairKind.Closed, n))];
        }
        // The first chair is that of the host.
        if (here[0].Chair is > 0 and var at) { (chairs[0], chairs[at]) = (chairs[at], chairs[0]); foreach (Member other in _members) if (other.Chair == 0) other.Chair = at; here[0].Chair = 0; }
        for (int n = 0; n < chairs.Length; n++)
            if (here.FirstOrDefault(m => m.Chair == n) is { } member) chairs[n] = chairs[n] with { Kind = ChairKind.Person, Name = member.Name, Ready = n == 0 };
            else if (chairs[n].Kind == ChairKind.Person) chairs[n] = new Chair(ChairKind.Open, chairs[n].Team);
        StorySide? story = Setup.Mission is not { } mission ? null : new StorySide(mission, Setup.Players.First(p => p.Side != 0).Computer ?? BotLevel.Medium, here[0].Player != 0);
        if (story != null) for (int n = 0; n < chairs.Length; n++) chairs[n] = story.Dress(n, chairs[n]);
        WaveSide? waves = !Setup.AgainstOne ? null : Table.Waves ?? new WaveSide(Setup.Players[^1].Computer ?? BotLevel.Medium, Setup.Players[^1].Country ?? Together.Table.Any);
        Table = new Table(Setup with { Players = [], Shared = false }, chairs, waves, story);
        ForgetMatch(here);
        SeatThoseWhoWatched();
        Rest();
        LetThemLook();
        TellTable();
    }

    private void ForgetMatch(Member[] here)
    {
        _members.RemoveAll(m => !here.Contains(m));
        foreach (Member member in _members)
        {
            (member.Player, member.Sent, member.Loaded, member.NeedsState, member.Differs, member.Presence) = (-1, 0, false, false, false, Presence.Here);
            member.Begins(0);
            member.Orders.Clear();
            member.Prints.Clear();
            (member.Pace, member.Lag, member.Behind, member.Now, member.Before, member.KeepsUpSince, member.TriedFrom, member.Waits) = (1, 0, false, default, default, -1, 0, FirstTry);
        }
        _turns.Clear();
        _issuedAt.Clear();
        _changes.Clear();
        (_realTold, _peersChanged) = (100, true);
        (Over, Setup, Playing, _firstTurn, _next, _keep, _keptAt, _packing, _percent, _paused, _gathers, _due) = (false, null, false, 0, 0, false, -1, null, 100, -1, -1, 0);
    }

    public void SayBye() => ToAll(new Parcel(Word.Bye));
}

/// <summary>How patient a match is, in milliseconds. The tests are in a hurry.</summary>
/// <param name="Hiccup">So long nobody notices that somebody is silent.</param>
/// <param name="Patience">So long the match waits for him then.</param>
/// <param name="Gone">Who is silent for so long at the table has left it.</param>
/// <param name="Loading">So long somebody may build his world.</param>
/// <param name="LoadingSilent">So long he may be silent meanwhile. His letters are answered beside that work, so whoever is silent for this long is gone.</param>
/// <param name="HostGone">After so long without a word of the host the others look for a new one. Longer than the host waits for them: else a short break of the network would make two matches out of one. A host who leaves says so, and nobody waits.</param>
/// <param name="Gather">So long a new host waits for the others.</param>
/// <param name="Alone">So long somebody looks for the others before he goes on alone.</param>
/// <param name="AtOnce">A state is packed at once and not beside the match. For tests with a clock of their own, which would run away from it.</param>
/// <param name="StandIn">How well the computer plays that takes over an army.</param>
public sealed record Settings(int Hiccup = 1500, int Patience = 10_000, int Gone = 10_000, int Loading = 180_000, int LoadingSilent = 20_000, int HostGone = 13_000, int Gather = 8000, int Alone = 20_000, BotLevel StandIn = BotLevel.Hard, bool AtOnce = false);
