using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>A person of the test: the part of the game that plays a match together, without a window. A robot gives his orders, and they take the same way over the network as those of a person.</summary>
internal sealed class Participant : IDisposable
{
    [ThreadStatic] private static Participant? _thinks;
    static Participant() => Match.Diverted = (match, order) =>
    {
        if (_thinks is not { } one || match != one.Match) return false;
        if (order.Player == one.Session.Player && one.Session.PersonOf(order.Player)?.Presence != Presence.Led && !one.Silent) { one.Session.Give(order); one.Given++; }
        return true;
    };

    public readonly string Name;
    public readonly Session Session;
    public Match? Match;
    private MatchState? _state;
    private Dictionary<int, Robot> _robots = [];
    public readonly SortedDictionary<int, ulong> Prints = [];
    public Chronicle Chronicle = new();
    private readonly BotLevel _level;
    private double _since;
    private long _last = -1;
    private byte[]? _kept;
    private int _keptAt;
    /// <summary>For the host alone: as if this one had destroyed that.</summary>
    public void Blame(int unit, int by) => _blames.Add((unit, by));
    private readonly List<(int Unit, int By)> _blames = [];
    /// <summary>He only looks: no order comes from him.</summary>
    public bool Silent;
    /// <summary>Somebody with a changed program says this to all others.</summary>
    public void Shout(byte[] inside) => Session.Shout(inside);
    public int Loads, Repairs;
    public int Given, Heard;    // his orders, and those of them that came back in a turn
    public bool WasLed, FromState;
    public string? Differed;
    public long Stood;          // ms in which it wanted to go on and could not
    /// <summary>Does something wrong on purpose at this tick.</summary>
    public int CheatsAt = -1;
    /// <summary>A slow computer: so many ticks in a look at most.</summary>
    public int MostTicks = 400;
    /// <summary>Says only with the next turn that a tick is over, as the game once did.</summary>
    public bool TellsLate;
    private (int Tick, ulong Print)? _untold;
    /// <summary>Milliseconds that one tick costs it at least.</summary>
    public int TickTakes;
    private long _busyUntil;
    /// <summary>Nothing goes on here for so many milliseconds, but the program answers.</summary>
    public void Jam(int length) => _busyUntil = _last + length;
    /// <summary>Milliseconds that it needs to build its world.</summary>
    public int BuildsFor;
    private long _builtAt = -1;
    private Arrival? _builds;
    public bool Over => Match is { Winner: >= 0 };

    public Participant(string name, Session session, BotLevel level)
    {
        (Name, Session, _level) = (name, session, level);
        session.Lands = PrintOf;
    }

    public static ulong? PrintOf(string map) => NewCoast.Coast.NumberOf(map) is { } number ? NewCoast.Coast.Of(number).Print() : NewCoast.OwnCoast.Of(map) is { } drawing ? new NewCoast.Coast(drawing).Print() : null;

    public void Look(long now, int until) { Listen(now); Go(now, until); }

    /// <summary>He has the match already: he opens a saved one.</summary>
    public void Opens(Arrival saved) => Build(saved);

    public void Listen(long now)
    {
        Session.Look();
        Session.SitsDown();
        if (Session.TakeArrival() is { } arrival) (_builds, _builtAt) = (arrival, now + BuildsFor);
        if (_builds != null && now >= _builtAt) { Build(_builds); _builds = null; }
    }

    /// <summary>Whether <see cref="Go"/> has work to do. Those of several persons can run beside each other.</summary>
    public bool Works => Match != null && Session.Stage == Stage.Playing;

    public void Go(long now, int until)
    {
        double delta = _last < 0 ? 0 : now - _last;
        _last = now;
        if (Match == null || Session.Stage != Stage.Playing) return;
        _since = Math.Min(_since + delta * Session.Rate, 50 * MostTicks);
        for (int n = 0; n < MostTicks && _since >= 50 && !Over && Match.World.Tick < until; n++)
        {
            if (Session.TurnFor(Match.World.Tick) is not { } turn) { Stood += (long)(_since - 50); _since = 50; break; }
            if (now < _busyUntil) break;
            _busyUntil = now + TickTakes;
            _since -= 50;
            Play(turn);
        }
    }

    private void Build(Arrival arrival)
    {
        Loads++;
        if (arrival.State == null) _state = MatchState.Begin(new Match(arrival.Setup));
        else
        {
            _state = MatchState.Load(arrival.State);
            FromState = true;
            if (arrival.Repairs && _kept != null && _keptAt == arrival.Tick) { Repairs++; Differed = MatchState.Difference(MatchState.Load(_kept).Match, _state.Match); }
        }
        (Match, _since, Chronicle, Sunken) = (_state.Match, 0, arrival.Chronicle, new SunkList(arrival.Past.Sunken));
        // Everybody has the robots of all, so that whatever they measure is measured everywhere.
        _robots = Session.Persons.ToDictionary(p => p.Player, p => new Robot(Match, (byte)p.Player, _level));
        if (arrival.State == null) Chronicle.Print(Match);
        Session.Loaded();
    }

    private void Play(Turn turn)
    {
        Match match = Match!;
        int tick = match.World.Tick;
        if (_untold is { } last) { Session.Took(last.Tick); Session.Did(last.Tick + 1, () => last.Print); _untold = null; }
        if (turn.Keep) { (_kept, _keptAt) = (_state!.Save(), tick); Session.Offer(tick, _kept, Chronicle, new Past(Sunken.Until(tick), [], [])); }
        turn.Into(match);
        foreach (Change change in turn.Changes) if (change.Kind == ChangeKind.PersonTakes) _robots[change.Player] = new Robot(match, change.Player, _level); // on every machine in the same tick
        Heard += turn.Orders.Count(o => Session.IsMine(o, tick));
        WasLed |= Session.PersonOf(Session.Player)?.Presence == Presence.Led;
        _thinks = this;
        foreach (Robot robot in _robots.Values) robot.Think();
        foreach (int p in _robots.Keys) Sketch(match, (byte)p);
        if (Villages.Hurry) foreach (int p in _robots.Keys) Plan(match, (byte)p);
        _thinks = null;
        if (tick == CheatsAt) match.Players[^1].Money += 7;
        match.World.KeepEvents = true;
        match.Step();
        Sunken.Note(match);
        foreach ((int unit, int by) in _blames) match.World.Events.Add(new Event(EventKind.Destroyed, unit, by, 0, 0));
        _blames.Clear();
        Session.Witness(match);
        match.World.Events.Clear();
        Chronicle.Print(match);
        if (TellsLate) _untold = (tick, Session.WantsPrint(tick + 1) ? match.Fingerprint() : 0);
        else { Session.Took(tick); Session.Did(match.World.Tick, match.Fingerprint); }
        if (match.World.Tick % 100 == 0 || Over) Prints[match.World.Tick] = match.Fingerprint();
    }

    // Persons draw plans for their friends: an arrow to a vent, a ring at home, a cross, and now and then they take one back. docs/war-plan.md
    private void Sketch(Match match, byte me)
    {
        Map map = match.World.Map;
        if (!match.CanPlan(me) || (match.World.Tick + me * 90) % 700 != 0) return;
        int turn = (match.World.Tick / 700 + me) % 4, home = map.Home(match.World.StartOf(me), Mover.Land), vent = map.Vents[(match.World.Tick / 700 + me) % map.Vents.Length].Cell;
        int At(int cell, int right, int down) => Math.Clamp(cell % map.Width + right, 0, map.Width - 1) + Math.Clamp(cell / map.Width + down, 0, map.Height - 1) * map.Width;
        if (me == Session.Player) Session.ShowHand(HandAct.Begin, PlanKind.Go, [(1000, 1000), (1200, 1100)]);
        if (turn == 0) match.Give(Match.Draw(me, PlanKind.Go, [home, vent]));
        if (turn == 1) match.Give(Match.Draw(me, PlanKind.Hold, [At(home, 30, 0), At(home, 0, 30), At(home, -30, 0), At(home, 0, -30)]));
        if (turn == 2) match.Give(Match.Draw(me, PlanKind.Avoid, [At(vent, -12, -12), At(vent, 12, 12), At(vent, 12, -12), At(vent, -12, 12)]));
        if (turn == 3 && match.Plans.FirstOrDefault(p => p.Player == me) is { } own) match.Give(Match.Wipe(me, own.Number));
        while (Session.NextHand() != null) Hands++;
    }
    public int Hands;           // pieces of lines that friends have shown

    // What persons do in a break: one takes a side, another gives it back, they send each other money and say that they are ready.
    private static void Plan(Match match, byte me)
    {
        if (!match.IsShared || match.Survival is not { Fights: false } waves || (match.World.Tick + me * 7) % 100 != 0) return;
        int turn = (match.World.Tick / 100 + me) % 5;
        if (turn == 0 && waves.Groups.Count > 0) match.Give(new Command(me, OrderKind.TakeSide, waves.Groups.Count - 1, -1, [], CellEnd: waves.Taken[waves.Groups.Count - 1] >> me & 1 ^ 1, Type: waves.Wave));
        if (turn == 1 && match.Players[me].Money > 3000) match.Give(new Command(me, OrderKind.GiveMoney, 500, -1, [], Type: (me + 1) % (match.Players.Length - 1)));
        if (turn == 2 && waves.Until - match.World.Tick < 600) match.Give(new Command(me, OrderKind.CallWave, 1, -1, []));
        if (turn == 3 && match.World.Tick % 3000 < 500 && Enumerable.Range(0, match.World.Count).FirstOrDefault(i => match.World.Player[i] == me && match.CanBeGiven(i), -1) is >= 0 and var gift) match.Give(new Command(me, OrderKind.GiveUnits, -1, -1, [match.World.IdOf(gift)], Type: (me + 1) % (match.Players.Length - 1)));
    }

    /// <summary>The match is over and all sit at the table again.</summary>
    public void Forget() { (Match, _state, _untold, _kept, _busyUntil) = (null, null, null, null, 0); _robots.Clear(); }

    /// <summary>The ships that went down, also before he came: every screen shows the same ones.</summary>
    public SunkList Sunken { get; private set; } = new();

    public void Dispose() => Session.Dispose();
}
