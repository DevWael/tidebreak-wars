using System.Net;
using System.Security.Cryptography;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Together;

public enum Stage : byte { Knocking, Table, Loading, Playing, Refused, Ended }

/// <summary>A match in the making or under way that somebody can come back into.</summary>
/// <param name="State">The packed state, or null when the match begins at its start.</param>
/// <param name="Repairs">This computer did not agree with that of the host. The state is the right one.</param>
public sealed record Arrival(MatchSetup Setup, int Player, byte[]? State, int Tick, Chronicle Chronicle, bool Repairs) { public Past Past { get; init; } = Past.None; }

/// <summary>Something that a person should see, once.</summary>
public enum NewsKind : byte { ComputerPlays, Back, NewHost, Alone, HostLeft }
public readonly record struct News(NewsKind Kind, int Player);

/// <summary>
/// The part of one computer in a match together. The game asks it for each turn, gives it the orders of its person, and
/// shows what it says about the others. On the computer of the host the referee sits inside, and the host talks with him in
/// the same way as all others do. The game uses it from one thread and calls <see cref="Look"/> in every picture. See <see cref="Breathe"/> for the rest.
/// </summary>
public sealed partial class Session : IDisposable
{
    private readonly ICarrier _carrier;
    private readonly Lock _door = new();
    private Timer? _breath;
    private readonly Func<long> _clock;
    private readonly Passport _me;
    private readonly Settings _settings;
    private readonly Dictionary<ulong, Link> _links = [];           // by the number that their letters carry
    private readonly byte[] _letter = new byte[2048];
    private Referee? _referee;
    private Pipe? _up;                                              // to the referee
    private IPEndPoint? _hostAt;
    private ulong _knock;                                           // the number of my own knocking
    private long _knockedAt = -100_000, _knocksSince;
    private readonly List<Turn> _turns = [];                        // from _first on, also those that were played: another host may need them
    private int _first, _done;                                      // the first turn that is kept, and the next one to play
    private readonly Queue<Command> _mine = new();                  // orders of my own that have not come back in a turn yet
    private readonly Queue<(Command, long)> _asked = new();
    private Dictionary<int, IPEndPoint> _peers = [];
    private Dictionary<int, int> _rank = [];                        // in this order they go on when the host is gone
    private readonly Queue<News> _news = new();
    private Arrival? _arrival;
    private bool _wantsState;                                       // I have begun to come back, and the turns begin with the state
    private long _toldDid;
    private int _didTold = -1;
    private (string Map, long At) _toldLand = ("", 0);
    private readonly List<string> _log = [];
    private const int Remembers = 6000;

    public Stage Stage { get; private set; } = Stage.Knocking;
    public Refusal Refusal { get; private set; }
    /// <summary>The version of the game that the host has, when it is another one.</summary>
    public string OtherVersion { get; private set; } = "";
    public bool IsHost => _referee != null;
    public Table? Table { get; private set; }
    /// <summary>My chair at the table.</summary>
    public int Chair { get; private set; } = -1;
    /// <summary>My number in the match.</summary>
    public int Player { get; private set; } = -1;
    public MatchSetup? Setup { get; private set; }
    public IReadOnlyList<Person> Persons { get; private set; } = [];
    public Person? PersonOf(int player) => Persons.FirstOrDefault(p => p.Player == player);
    /// <summary>In percent of the usual speed.</summary>
    public int Percent { get; private set; } = 100;
    private int _real = 100;                                        // what the slowest computer allows of it
    /// <summary>Who has stopped the match, or -1.</summary>
    public int PausedBy { get; private set; } = -1;
    /// <summary>For whom everybody waits, or an empty list.</summary>
    public IEnumerable<Person> Awaited => Stage == Stage.Playing && HostIsSilent ? Persons.Where(p => p.Player == HostNumber) : Persons.Where(HoldsUp);
    /// <summary>Whether the match waits for this person. In a pause nobody waits for a slow computer: he who has paused is the one to look at.</summary>
    public bool HoldsUp(Person person) => person.Presence is Presence.Away or Presence.Loading || person.Presence == Presence.Slow && Waiting == 0 && PausedBy < 0 && !HostIsSilent;
    /// <summary>Nothing comes from the host, so it is he whom everybody waits for, and nobody else.</summary>
    private bool HostIsSilent => (_lost >= 0 || _referee == null && _up != null && _up.Silence(_clock()) > _settings.Hiccup) && HostNumber != Player;
    /// <summary>The number of the person at whose computer the referee sits.</summary>
    public int HostNumber { get; private set; } = -1;
    public int Port => _carrier.Port;
    /// <summary>Tells every build of the rules apart.</summary>
    public ulong Rules { get; init; } = Pack.Rules;
    public string Version { get; init; } = "";
    /// <summary>The print of a coast that the game draws, or nothing while it is not drawn yet. The game gives it, and it may not wait here. Without it nobody at the table can play on a coast.</summary>
    public Func<string, ulong?>? Lands { get; set; }
    /// <summary>What has happened, for a report.</summary>
    public IReadOnlyList<string> Log => _log;

    private Session(ICarrier carrier, Passport me, Settings? settings, Func<long>? clock) => (_carrier, _me, _settings, _clock) = (carrier, me, settings ?? new Settings(), clock ?? (() => Environment.TickCount64));

    /// <summary>Opens a match. The first chair is that of the host.</summary>
    public static Session Host(ICarrier carrier, Passport me, Table table, Settings? settings = null, Func<long>? clock = null, string version = "", ulong? rules = null)
    {
        var session = new Session(carrier, me, settings, clock) { Version = version, Rules = rules ?? Pack.Rules };
        session._referee = new Referee(table, session._settings, session.Note);
        session.SitInside(-1);
        session.Look();
        return session;
    }

    /// <summary>Goes to a match that somebody else has opened.</summary>
    public static Session Join(ICarrier carrier, IPEndPoint host, Passport me, Settings? settings = null, Func<long>? clock = null, string version = "", ulong? rules = null)
    {
        var session = new Session(carrier, me, settings, clock) { Version = version, Rules = rules ?? Pack.Rules, _hostAt = UdpCarrier.Plain(host) };
        session._knocksSince = session._clock();
        session.Look();
        return session;
    }

    private void Note(string what) { if (_log.Count < 2000) _log.Add($"{_clock()} {what}"); }

    private void SitInside(int has)
    {
        (Pipe mine, Pipe his) = Pipe.Inside();
        _up = mine;
        _referee!.Knock(his, _clock());
        SayWho(has);
    }

    private void SayWho(int has) => _up!.Send(new Parcel(Word.Me).Text(_me.Name).Text(_me.Country).Long(_me.Key).Num(has).Yes(Stage == Stage.Loading));

    // --- What the person does ---

    /// <summary>For the chair of my own: country, colour, start place, team and ready.</summary>
    public void Wish(Chair wish)
    {
        lock (_door)
        {
            if (Stage != Stage.Table) return;
            (_wished, _wishedAt) = (wish, _clock());
            _up?.Send(new Parcel(Word.Wish).Put(wish with { Name = "" }));
        }
    }

    private const int WishLasts = 1500;
    private Chair? _wished;
    private long _wishedAt;

    /// <summary>The chair of my own as I want it: what I have just wished counts already. Every new wish begins with it, or whoever takes another side and says at once that he is ready would be sent back to the old one. When the host does not agree in a moment the table counts again.</summary>
    public Chair Mine
    {
        get
        {
            lock (_door)
            {
                Chair own = Table!.Chairs[Chair];
                return _wished is { } wish && _clock() - _wishedAt < WishLasts ? own with { Country = wish.Country, Colour = wish.Colour, Start = wish.Start, Team = wish.Team, Ready = wish.Ready } : own;
            }
        }
    }
    public void SetFrame(MatchSetup frame, WaveSide? waves = null) { lock (_door) if (Stage == Stage.Table) _referee?.SetFrame(frame, waves); }
    /// <summary>The host chooses a mission. Any frame ends it.</summary>
    public void SetStory(StorySide story) { lock (_door) if (Stage == Stage.Table) _referee?.SetFrame(story.Frame, null, story); }
    public void SetChair(int n, Chair chair) { lock (_door) if (Stage == Stage.Table) _referee?.SetChair(n, chair); }
    public bool Start(ulong seed) { lock (_door) return Stage == Stage.Table && _referee?.Start(seed, _clock()) == true; }

    /// <summary>An order of my person. It comes back in one of the next turns, and only then it is done.</summary>
    public void Give(Command order)
    {
        if (Stage != Stage.Playing || Watches || PersonOf(Player)?.Presence == Presence.Led) return;
        order = order with { Player = (byte)Player };
        lock (_door)
        {
            _mine.Enqueue(order);
            _asked.Enqueue((order, _clock()));
            if (!_holds) _up?.Send(new Parcel(Word.Order).Put(order).Num(_done));
        }
    }

    public void SetPace(int percent, bool paused) { lock (_door) if (!Watches) _up?.Send(new Parcel(Word.SetPace).Num(Math.Clamp(percent, 50, 1600)).Yes(paused)); }

    // --- What the game asks for ---

    /// <summary>The match to build: at its start, when somebody comes back, or when this computer was wrong. The caller builds it and then says <see cref="Loaded"/>.</summary>
    public Arrival? TakeArrival() => Interlocked.Exchange(ref _arrival, null);

    /// <summary>The world of the match stands.</summary>
    public void Loaded() { lock (_door) if (Stage == Stage.Loading) { Stage = Stage.Playing; _up?.Send(new Parcel(Word.Loaded)); } }

    public bool Has(int tick) => tick < _first + _turns.Count;
    /// <summary>How many turns wait to be played.</summary>
    public int Waiting => Math.Max(0, _first + _turns.Count - _done);

    /// <summary>The turn for this tick, or null when it has not come yet. The same one can be asked for again.</summary>
    public Turn? TurnFor(int tick) => tick >= _first && Has(tick) ? _turns[tick - _first] : null;

    /// <summary>The turn was brought into the match.</summary>
    public void Took(int tick)
    {
        (_done, _tookAt) = (tick + 1, _clock());
        foreach (Command order in _turns[tick - _first].Orders)
            if (IsMine(order, tick) && _mine.TryDequeue(out _) && _asked.TryDequeue(out var asked)) Delay = Delay == 0 ? _clock() - asked.Item2 : Delay * 0.9 + (_clock() - asked.Item2) * 0.1;
        if (_done - _first > Remembers + 500) { _turns.RemoveRange(0, 500); _first += 500; }
    }

    /// <summary>Whether this order in a turn is one that I have given here. In the turns from before I came back are those of my last program.</summary>
    public bool IsMine(Command order, int tick) => order.Player == Player && tick >= _ownFrom;
    private int _ownFrom;
    private long _tookAt;                                           // when the last turn was played

    /// <summary>Grows whenever a computer has taken over and my orders on their way count no more, even when I was back before anybody saw it.</summary>
    public int Forgot { get; private set; }

    /// <summary>Orders of my own that have not come back in a turn yet.</summary>
    internal int Links => _links.Count;
    internal int Unheard => _mine.Count;

    /// <summary>Milliseconds from an order to the tick in which it is done, on average.</summary>
    public double Delay { get; private set; }

    public static bool WantsPrint(int tick) => tick % Referee.PrintEvery == 0;

    /// <summary>A tick is over. Every few seconds the computers compare their fingerprints.</summary>
    public void Did(int tick, Func<ulong> print)
    {
        if (!WantsPrint(tick)) return;
        ulong mine = print();
        Keeps?.Add((tick, mine));
        lock (_door) _up?.Send(new Parcel(Word.Print).Num(tick).Long(mine));
    }

    /// <summary>For tools/breaker.py: every fingerprint that was told, when somebody wants to have them.</summary>
    public List<(int Tick, ulong Print)>? Keeps { get; set; }

    /// <summary>The state before a turn that says Keep. Only the one of the host is sent around.</summary>
    public void Offer(int tick, byte[] state, Chronicle chronicle, Past? past = null) { lock (_door) _referee?.Offer(tick, state, chronicle, past ?? Past.None); }

    public News? NextNews() { lock (_door) return _news.TryDequeue(out News next) ? next : null; }

    // --- How quickly the turns are played ---

    private double _target = 2, _least = double.MaxValue, _worst;
    private long _windowSince = -1;

    private void NoteArrival(int newest, long now)
    {
        // How late the turn is, compared with the one that was the quickest of the last seconds.
        double length = Referee.TickLength * 100.0 / _real, late = now - newest * length;
        if (_windowSince < 0 || now - _windowSince > 4000 || late < _least - 2000 || late > _least + 4000)
        {
            if (_windowSince >= 0 && now - _windowSince is > 1500 and < 8000) { double wish = Math.Clamp(1.2 + _worst / length, 1.5, 12); _target += Math.Clamp(wish - _target, -1, 4); }
            (_windowSince, _least, _worst) = (now, late, 0);
        }
        _least = Math.Min(_least, late);
        _worst = Math.Max(_worst, late - _least);
    }

    /// <summary>How quickly the clock of the match should go now, compared with that of the wall: a little faster when many turns wait, a little slower when few do. Nobody sees it.</summary>
    public double Rate
    {
        get
        {
            // In hand are never more turns than fill 600 milliseconds: in a slow match a few of them are a long time.
            double more = Waiting - Math.Min(_target, Math.Max(1.5, 600 * _real / 100.0 / Referee.TickLength));
            double correction = more > 40 ? 8 : more > 12 ? 2 + (more - 12) / 5 : more > 1 ? 1 + Math.Min(0.6, (more - 1) * 0.07) : more < -1 ? 0.93 : 1;
            // The slowed speed is for those who have to wait for turns. Whoever has some waiting plays them as quickly as he can, or he would stay behind for ever.
            // All wait for him then, so a turn that lies here for more than a second is played at once.
            double free = Waiting > 0 && _clock() - _tookAt > 1000 ? 1 : Math.Clamp((more - 1) / 3, 0, 1);
            return (_real + (Percent - _real) * free) / 100.0 * correction;
        }
    }

    // --- All the time ---

    private long _lost = -1, _heirSince = -1;
    private readonly HashSet<int> _tried = [];
    /// <summary>Nothing is heard of the host, and a new one is looked for.</summary>
    public bool LooksForHost => _lost >= 0;

    /// <summary>
    /// From now on letters are answered and turns are given out beside the drawing too. Without it everybody would wait for a
    /// computer that needs two seconds for one picture, and take its person for gone while it builds the world.
    /// </summary>
    public void Breathe() => _breath ??= new Timer(_ =>
    {
        if (!_door.TryEnter()) return; // the game is at it itself
        try { if (Stage != Stage.Ended) { long now = Carry(); Flush(now); } }
        catch (Exception problem) { Note($"beside the drawing: {problem}"); } // else it would take the whole game with it
        finally { _door.Exit(); }
    }, null, 10, 10);

    public void Look()
    {
        lock (_door) LookInside();
    }

    private void Flush(long now) { foreach (Link link in _links.Values) link.Flush(now); }

    /// <summary>Takes in what has come, and tells when it is now.</summary>
    /// <remarks>
    /// The time is asked again for each letter. A computer can fall asleep between the look at the clock and the letters: with the old time everything that it
    /// then read was heard before the sleep, and in the next look its friends had been silent all night. So he played on alone, though they were there.
    /// </remarks>
    private long Carry()
    {
        for (int n = 0; n < 4000 && _carrier.Receive(_letter, out IPEndPoint from) is >= 0 and var length; n++)
            try { Hear(_letter.AsSpan(0, length), from, _clock()); }
            catch (BadParcelException problem) { Note($"a bad letter: {problem.Message}"); }
        long now = _clock();
        _referee?.Look(now);
        return now;
    }

    private void LookInside()
    {
        if (Stage == Stage.Ended) return;
        long now = Carry();
        for (int n = 0; n < 2000 && _up?.Read() is { } message; n++)
            try { Hear(message, now); }
            catch (BadParcelException problem) { Note($"the host says something wrong: {problem.Message}"); }
        if (Stage == Stage.Playing && _done != _didTold && now - _toldDid >= 100) { (_toldDid, _didTold) = (now, _done); _up?.Send(new Parcel(Word.Did).Num(_done)); }
        if (Stage == Stage.Table && Table is { } table && (uint)Chair < (uint)table.Chairs.Length && table.Chairs[Chair].Land == LandState.Waits) TellLand(table.Frame.Map, now);
        TendFar();
        // What he had said before gets a moment more to arrive.
        if (_farewell >= 0 && now - _farewell > 500 && _up is Link) HostLeaves(now);
        _referee?.Look(now);
        LookForHost(now);
        LookForLost(now);
        SendMark(now);
        Flush(now);
        if (_referee != null) Tidy(now);
    }

    // The host compares the land of all before anybody can start.
    private void TellLand(string map, long now)
    {
        if (_toldLand.Map == map && now - _toldLand.At < 3000 || Lands?.Invoke(map) is not { } print) return;
        _toldLand = (map, now);
        _up?.Send(new Parcel(Word.Land).Text(NewCoast.OwnCoast.Card(map)).Long(print));
    }

    // Links that nobody reads any more go, but only when a last word on them has had the time to arrive.
    private void Tidy(long now)
    {
        List<Link>? old = null;
        foreach (Link link in _links.Values)
            if (_referee!.Uses(link)) link.IdleSince = -1;
            else if (link.IdleSince < 0) link.IdleSince = now;
            else if (now - link.IdleSince > 6000) (old ??= []).Add(link);
        foreach (Link link in old ?? []) _links.Remove(link.Mine);
    }

    private static ulong Draw() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));

    private void Hear(ReadOnlySpan<byte> bytes, IPEndPoint from, long now)
    {
        var letter = new Unpacking(bytes);
        if (!letter.Raw(4).SequenceEqual(Link.Mark)) return;
        switch (letter.One<Letter>())
        {
            case Letter.Data:
                if (_links.TryGetValue(letter.Long(), out Link? link)) link.Hear(letter, bytes.Length, from, now);
                break;
            case Letter.Farewell:
                if (_up is Link host && letter.Long() == host.Mine && _farewell < 0) _farewell = now;
                break;
            case Letter.Where: HearWhere(ref letter, from); break;
            case Letter.Here: HearHere(ref letter, from, now); break;
            case Letter.Hello:
                ulong theirs = letter.Long(), rules = letter.Long();
                // The same question twice gets the same answer.
                Link? known = _links.Values.FirstOrDefault(l => l.Theirs == theirs);
                Refusal no = _referee == null ? Refusal.NotTheHost : rules != Rules ? Refusal.OtherVersion : Refusal.None;
                if (no != Refusal.None) { _carrier.Send(from, new Parcel().Raw(Link.Mark).Byte((byte)Letter.No).Long(theirs).Byte((byte)no).Text(Version).Written); break; }
                if (known == null)
                {
                    if (_links.Count >= 64) { Tidy(now); if (_links.Values.Where(l => l.IdleSince >= 0).MinBy(l => l.IdleSince) is { } idle) _links.Remove(idle.Mine); }
                    known = new Link(_carrier, from, Draw(), theirs) { MostMessage = 4096, MostUnread = 64 };
                    known.Met(now);
                    _links.Add(known.Mine, known);
                    _referee!.Knock(known, now);
                }
                _carrier.Send(from, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Welcome).Long(theirs).Long(known.Mine).Written);
                break;
            case Letter.Welcome when _up == null && _knock != 0 && letter.Long() == _knock:
                var up = new Link(_carrier, from, _knock, letter.Long()) { MostMessage = Post.MostState };
                _links.Clear();
                _links.Add(up.Mine, up);
                (_up, _knock) = (up, 0);
                up.Met(now);
                SayWho(Setup != null && CanGoOn ? _first + _turns.Count - 1 : -1);
                _heirSince = _heirSince >= 0 ? now : -1;
                break;
            case Letter.No when _up == null && _knock != 0 && letter.Long() == _knock:
                Refusal why = letter.One<Refusal>();
                if (_tableHeir >= 0) break; // he has not noticed yet that he is the host
                if (_lost >= 0) { if (why == Refusal.NotTheHost) break; NextHeir(now); break; }
                if (why == Refusal.NotTheHost && Far != null && _hostAt == null) break; // another one leads since just now
                if (why == Refusal.NotTheHost) why = Refusal.NoAnswer;
                (Stage, Refusal, OtherVersion) = (Stage.Refused, why, letter.Text(40));
                break;
        }
    }

    private void Knock(IPEndPoint at, long now)
    {
        if (now - _knockedAt < 300) return;
        _knockedAt = now;
        if (_knock == 0) _knock = Draw();
        _carrier.Send(at, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Hello).Long(_knock).Long(Rules).Written);
    }

    private void Hear(byte[] message, long now)
    {
        var from = new Unpacking(message);
        switch ((Word)from.Byte())
        {
            case Word.War: HearWar(ref from); break;
            case Word.Evening: HearEvening(ref from); break;
            case Word.Watch: HearWatch(ref from); break;
            case Word.Ask: HearAsking(ref from); break;
            case Word.Mark: HearMarks(ref from); break;
            case Word.Race: HearRace(ref from); break;
            case Word.Sign: HearSign(ref from); break;
            case Word.Hand: HearHand(ref from); break;
            case Word.Drawing: _drawing = Post.ReadDrawing(ref from); break;
            case Word.Table:
                if (Setup != null) ForgetMatch(); // the host wants one more
                int chair = from.Num(0, World.MostPlayers - 1);
                Table table = Post.ReadTable(ref from, _drawing, War);
                (Table, Chair, Stage) = (table, chair < table.Chairs.Length ? chair : throw new BadParcelException("My chair is missing"), Stage.Table);
                (_tableHeir, _tourney) = (-1, null);
                if (_wished is { } wished && table.Chairs[Chair] is var own && (own.Country, own.Colour, own.Start, own.Team, own.Ready) == (wished.Country, wished.Colour, wished.Start, wished.Team, wished.Ready)) _wished = null; // it is so
                break;
            case Word.No:
                Refusal why = from.One<Refusal>();
                Note($"refused: {why}");
                if (_lost >= 0) { _up = null; NextHeir(now); break; }
                (Stage, Refusal) = (Stage.Refused, why);
                break;
            case Word.Begin: Begin(ref from, now); break;
            case Word.State when _wantsState:
                int tick = from.Num(0);
                (Chronicle chronicle, Past past) = ReadRest(from.Bytes(1 << 24));
                byte[] state = Pack.Large(from.Bytes(Post.MostState));
                _turns.Clear();
                (_first, _done, _wantsState) = (tick, tick, false);
                _arrival = new Arrival(Setup!, Player, state, tick, chronicle, _repairs) { Past = past };
                (_repairs, Stage) = (false, Stage.Loading);
                break;
            case Word.Turns when Setup != null:
                int first = from.Num(0);
                int count = from.Num(0, Post.MostTurns);
                for (int n = 0; n < count; n++)
                {
                    Turn turn = Post.ReadTurn(ref from);
                    if (turn.Orders.Any(o => o.Player >= Setup.Players.Length)) throw new BadParcelException("Nobody has this number");
                    if (!_wantsState && first + n == _first + _turns.Count) _turns.Add(turn);
                }
                if (!_wantsState && Stage == Stage.Playing) NoteArrival(first + count - 1, now);
                SayAgain();
                break;
            case Word.Differs when Setup != null:
                // The turns that came before this word are still played, up to the one where both keep their state.
                Note($"this computer did not agree at tick {from.Num(0)}");
                (_wantsState, _repairs) = (true, true);
                break;
            case Word.Resume: _resume = from.Num(0); if (!_holds) _ownFrom = _resume; SayAgain(); break;
            case Word.Pace: (Percent, PausedBy, int before, _real) = (from.Num(50, 1600), from.Num(-1, World.MostPlayers - 1), _real, from.Num(1, 1600)); if (before != _real) _windowSince = -1; break;
            case Word.Folk: Meet(Post.ReadPersons(ref from)); LookForArmy(); break;
            case Word.Peers:
                Dictionary<int, IPEndPoint> peers = [];
                Dictionary<int, int> rank = [];
                for (int n = from.Num(0, World.MostPlayers); n > 0; n--)
                {
                    byte who = from.Byte();
                    IPEndPoint at = Post.ReadPoint(ref from);
                    // Somebody on the computer of the host himself: from here he is where the host is.
                    if (IPAddress.IsLoopback(at.Address) && _up is Link up) at = new IPEndPoint(up.There.Address, at.Port);
                    (peers[who], rank[who]) = (at, rank.Count);
                    NoteWhere(who, at);
                }
                (_peers, _rank) = (peers, rank);
                break;
            case Word.Give:
                int since = from.Num(0);
                if (since < _first || since > _first + _turns.Count) break;
                Turn[] more = [.. _turns.Skip(since - _first).Take(500)];
                var parcel = new Parcel(Word.Turns).Num(since).Num(more.Length);
                foreach (Turn turn in more) parcel.Put(turn);
                _up!.Send(parcel);
                break;
            case Word.Bye:
                HostLeaves(now);
                return;
            case Word.State: return; // a little too late
            default: throw new BadParcelException("That is not for the host to say");
        }
        from.End();

        static (Chronicle, Past) ReadRest(ReadOnlySpan<byte> bytes) { var rest = new Unpacking(bytes); Chronicle all = Post.ReadChronicle(ref rest); Past past = Post.ReadPast(ref rest); rest.End(); return (all, past); }
    }

    private string? _drawing;                                       // the title of the last coast that a host has drawn himself
    private bool _repairs;
    private bool _holds;                                            // the host is gone: my orders wait until the new one has all turns of the old one
    private int _resume = -1;                                       // from this turn on the new one gives them out

    /// <summary>This computer has the match, or builds it, and misses only turns.</summary>
    private bool CanGoOn => Stage is Stage.Playing or Stage.Loading && (!_wantsState || _repairs);

    // What I had ordered and nobody has heard is said again. The first of them may be in turns that I have not played yet.
    private void SayAgain()
    {
        if (_resume < 0 || !Has(_resume - 1)) return;
        int heard = 0;
        for (int tick = Math.Max(_done, _first); tick < _resume; tick++) heard += _turns[tick - _first].Orders.Count(o => IsMine(o, tick));
        foreach (Command order in _mine.Skip(heard)) _up?.Send(new Parcel(Word.Order).Put(order).Num(_done));
        (_holds, _resume) = (false, -1);
    }

    private readonly HashSet<int> _gone = [];

    private void Begin(ref Unpacking from, long now)
    {
        bool state = from.Yes();
        int player = from.Num(0, World.MostPlayers - 1);
        MatchSetup setup = Post.Setup(ref from, true, _drawing);
        Person[] persons = Post.ReadPersons(ref from);
        (int percent, int paused) = (from.Num(50, 1600), from.Num(-1, World.MostPlayers - 1));
        int host = from.Num(-1, World.MostPlayers - 1);
        if (player >= setup.Players.Length || persons.All(p => p.Player != player) || persons.Any(p => p.Player >= setup.Players.Length)) throw new BadParcelException("My number is missing");
        bool goesOn = Setup != null && CanGoOn && _lost >= 0 && !state;
        (Setup, Player, Percent, _real, PausedBy, _windowSince) = (setup, player, percent, percent, paused, -1);
        Persons = persons;
        (HostNumber, Watches, Asking) = (host, false, null);
        if (goesOn)
        {
            // I am with the new host and have all that was, or still build the world.
            _wantsState = _repairs = false;
            if (Stage == Stage.Playing)
            {
                _up!.Send(new Parcel(Word.Did).Num(_done));
                _up.Send(new Parcel(Word.Loaded));
            }
            if (!_saved) _news.Enqueue(new News(NewsKind.NewHost, host));
            _saved = false;
        }
        else
        {
            _turns.Clear();
            _mine.Clear();
            _asked.Clear();
            _ownFrom = 0;
            (_first, _done, _wantsState, _repairs, _holds, _resume, Stage) = (0, 0, state, false, false, -1, Stage.Loading);
            if (!state) _arrival = new Arrival(setup, player, null, 0, new Chronicle(), false);
        }
        (_lost, _heirSince, _heir) = (-1, -1, -1);
        _tried.Clear();
        Note($"the match begins, {(goesOn ? "with a new host" : state ? "with a state" : "from its start")}, I am {player}");
    }

    private void Meet(Person[] persons)
    {
        foreach (Person person in persons) if (_names.Count < 200) _names[person.Key] = person.Name;
        if (Setup == null) { Persons = persons; return; }
        foreach (Person person in persons)
        {
            if (person.Player >= Setup.Players.Length) throw new BadParcelException("Nobody has this number");
            Presence before = PersonOf(person.Player)?.Presence ?? person.Presence;
            if (before != Presence.Led && person.Presence == Presence.Led) _news.Enqueue(new News(NewsKind.ComputerPlays, person.Player));
            if (before == Presence.Led && person.Presence == Presence.Here) _news.Enqueue(new News(NewsKind.Back, person.Player));
        }
        Persons = persons;
        if (PersonOf(Player)?.Presence == Presence.Led) { _mine.Clear(); _asked.Clear(); Forgot++; }
    }

    // --- When the host is gone ---

    private int _heir = -1;
    private long _farewell = -1;                                    // when the host has said that he goes

    private void HostLeaves(long now)
    {
        _farewell = -1;
        if (LeavesTable(now)) return;
        if (Stage is not (Stage.Playing or Stage.Loading)) { if (Stage != Stage.Ended) (Stage, Refusal) = (Stage.Refused, Refusal.NoAnswer); return; }
        Note("the host has left");
        if (HostNumber >= 0) _news.Enqueue(new News(NewsKind.HostLeft, HostNumber)); // else he has only watched
        _gone.Add(HostNumber);
        _saidBye.Add(HostNumber);
        LoseHost(now);
    }

    private void LoseHost(long now)
    {
        if (_lost >= 0) return;
        if (_up is Link host) NoteWhere(HostNumber, host.There);
        (_lost, _up, _knock, _holds, _resume) = (now, null, 0, true, -1);
        _links.Clear();
        _tried.Clear();
        _tried.Add(HostNumber);
        NextHeir(now);
    }

    // All of them have the same list, so all of them go to the same one.
    private void NextHeir(long now)
    {
        if (_heir >= 0) _tried.Add(_heir);
        (_up, _knock, _heirSince, _farewell) = (null, 0, now, -1);
        _links.Clear();
        // Who is just coming back has no match to go on with, and all others know that too. Who builds his world is the last choice.
        Person? next = Persons.OrderBy(p => p.Presence == Presence.Loading).ThenBy(p => _rank.GetValueOrDefault(p.Player, 99)).ThenBy(p => p.Player).FirstOrDefault(p => !_tried.Contains(p.Player) && p.Presence != Presence.Led && (p.Player == Player || _peers.ContainsKey(p.Player)));
        if ((next == null || next.Player == Player) && (!CanGoOn || Watches)) { (Stage, Refusal) = (Stage.Refused, Refusal.NoAnswer); return; } // nothing is there to go on with
        if (next == null || next.Player == Player) { BecomeHost(now, next == null || Persons.All(p => p.Player == Player || _tried.Contains(p.Player) || !_peers.ContainsKey(p.Player))); return; }
        _heir = next.Player;
        Note($"looks for {next.Name} as the new host");
    }

    private void BecomeHost(long now, bool alone)
    {
        Note("I am the host now");
        // Nobody is left who could find me, so nobody is waited for: he has waited long enough for the old host.
        if (alone) foreach (Person other in Persons.Where(p => p.Player != Player)) _gone.Add(other.Player);
        _referee = Referee.Heir(Setup!, [.. Persons], _turns, _first, Percent, PausedBy, _gone, _settings, Note, now);
        _referee.Over = _over;
        _referee.WarNow = War;
        if (Evening != null) _referee.Count(Evening, null);
        _referee.SetTourney(_tourney ?? _runs ?? Table?.Tourney);
        if (alone) _news.Enqueue(new News(NewsKind.Alone, Player));
        (_lost, _heir) = (now, Player);
        HostNumber = Player;
        _wantsState = _repairs = false;
        SitInside(_first + _turns.Count - 1);
    }

    private void LookForHost(long now)
    {
        if (_referee != null || Stage is Stage.Refused or Stage.Ended || LookAtTable(now)) return;
        if (Setup == null || Stage == Stage.Loading && _arrival == null && _lost < 0 && Persons.Count == 0)
        {
            if (_up == null)
            {
                if (HostAt is { } at) Knock(at, now);
                if (FarGivesUp(now)) (Stage, Refusal) = (Stage.Refused, Refusal == Refusal.None ? Refusal.NoAnswer : Refusal);
            }
            else if (_up.Silence(now) > _settings.Gone) (Stage, Refusal) = (Stage.Refused, Refusal.NoAnswer);
            return;
        }
        // While the world is built the rules hold up everything here too, so the host is given more time.
        if (_lost < 0) { if (_up == null || _up.Silence(now) > (Stage == Stage.Loading ? 2 : 1) * _settings.HostGone) { Note("the host is silent"); LoseHost(now); } return; }
        if (_heir < 0) return;
        if (_up == null) Knock(_peers[_heir], now);
        if (now - _heirSince > _settings.Gather || now - _lost > _settings.Alone) NextHeir(now);
    }

    private void ForgetMatch()
    {
        _turns.Clear();
        _mine.Clear();
        _asked.Clear();
        _news.Clear();
        (Setup, Player, Persons, _first, _done, _didTold, _wantsState, _repairs, _arrival, HostNumber, _lost, _heir, Percent, PausedBy, Delay, _over, _holds, _resume) = (null, -1, [], 0, 0, -1, false, false, null, -1, -1, -1, 100, -1, 0, false, false, -1);
        _gone.Clear();
        _saidBye.Clear();
        _lastAt.Clear();
        _reunion = null;
        (_counted, Watches, Asking, _army, _tourney, _runs) = (false, false, null, -1, null, null);
    }

    /// <summary>I go to the table for one more match, as soon as the match is over for the host. Everybody else comes when he likes: until then his chair is <see cref="Chair.Away"/>.</summary>
    public void Again() { lock (_door) if (Stage is Stage.Playing or Stage.Table) _up?.Send(new Parcel(Word.Again)); }

    /// <summary>The table stands, and I am still at the result.</summary>
    public bool IsAway { get { lock (_door) return Stage == Stage.Table && Table is { } table && Chair >= 0 && Chair < table.Chairs.Length && table.Chairs[Chair].Away; } }

    /// <summary>The host has answered, and the match itself is not here yet: he still builds it from his save, or packs it.</summary>
    public bool AwaitsHost { get { lock (_door) return _referee == null && _up != null && _lost < 0 && (Stage == Stage.Knocking || Stage == Stage.Loading && _wantsState); } }

    /// <summary>This computer shows the table. In every picture.</summary>
    public void SitsDown() { if (IsAway && _clock() - _satAt > 500) { _satAt = _clock(); Again(); } }
    private long _satAt = -1000;

    /// <summary>This computer shows the result.</summary>
    public void IsOver() { lock (_door) { _over = true; _referee?.Over = true; } }
    private bool _over;

    /// <summary>Leaves the match or the table. The others know it at once.</summary>
    public void Dispose()
    {
        lock (_door) SayBye();
        _breath?.Dispose();
    }

    private void SayBye()
    {
        if (Stage == Stage.Ended) return;
        long now = _clock();
        if (_referee != null) _referee.SayBye(); else _up?.Send(new Parcel(Word.Bye));
        // Said three times, for nobody stays to hear whether it has come.
        foreach (Link link in _links.Values) for (int n = 0; n < 3; n++) link.Flush(now + n * 3000);
        foreach (Link link in _links.Values) link.Farewell();
        Stage = Stage.Ended;
        _carrier.Dispose();
    }
}
