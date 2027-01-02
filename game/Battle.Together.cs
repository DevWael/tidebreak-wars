using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A match with other persons over the network. The battle is the same as always, only two things differ: an order goes to
// the session and comes back in a turn, and a tick can only be played when its turn is there. docs/together.md
public partial class Battle
{
    /// <summary>The other computers of this match, or null when it is played on this one alone.</summary>
    public Session? Together { get; init; }
    /// <summary>He wishes to go back to his friends, who play on without him.</summary>
    public event Action? BackWanted;
    public void GoBack() => BackWanted?.Invoke();
    private Turn? _turn;                                            // what the rules are playing now
    private readonly Queue<(Command Order, Step? Step)> _sent = new(); // orders of mine that are on their way
    private ulong _print;
    private (int Tick, byte[] State, Chronicle Chronicle, Past Past)? _keptNow;
    private SunkList _wentDown = new();                              // with what every side knows of it: whoever comes later gets it from here
    /// <summary>The own state of the moment in which somebody did not agree, for the report.</summary>
    internal (int Tick, byte[] State)? Kept { get; private set; }
    private bool _led;
    private int _forgot;

    /// <summary>What the player has ordered and the match has not got yet. The screen shows it as if it were done, so that nobody waits for the network.</summary>
    private IEnumerable<Command> Unheard => _sent.Count == 0 ? _orders : _sent.Select(s => s.Order).Concat(_orders);

    /// <summary>A computer plays for the person at this screen: he was away and is not back yet.</summary>
    public bool IsLed => _led;

    /// <summary>In every picture: orders leave at once and do not wait for the next tick, and all have the same speed.</summary>
    private void FollowTogether()
    {
        if (Together == null) return;
        if (_step.IsFaulted && IsGuestOfAll) { Together.BreakOff(); return; } // the match of a stranger may be a broken one
        // A tick is told as soon as it is over. It must not wait for the turn behind it, for the referee may wait for this word.
        if (_turn != null && _step.IsCompleted) { CheckStep(); EndTurn(); }
        if (Now.GaveUp && !Watching && !Now.Out[Side] && Now.Winner < 0) LookOn(); // also when he has been away since then
        _led = Watching || Together.Watches || Together.PersonOf(Player)?.Presence == Presence.Led;
        if (_led)
        {
            foreach (Command order in _orders) if (_notes.Remove(order, out Step? line)) Book.Drop(line);
            _orders.Clear();
        }
        if (_led || _forgot != Together.Forgot)
        {
            // What was on its way counts no more, and the lines on the ground go too.
            foreach ((_, Step? line) in _sent) if (line != null) Book.Drop(line);
            _sent.Clear();
            _forgot = Together.Forgot;
        }
        if (_orders.Count > 0 && _step.IsCompleted && !_done) GiveOrders();
        Frozen = Together.PausedBy >= 0 && !_done;
        int step = Array.FindIndex(Speeds, s => (int)(s * 100) == Together.Percent);
        if (step >= 0 && step != SpeedStep) { SpeedStep = step; if (_started) Say(T($"Game speed ×{Speed:0.##}")); }
    }

    /// <summary>A menu over the battle does not stop the others. The clock of the battle only stands still when no turn comes.</summary>
    private double PlayedTogether(double delta) => _done || _step.IsCompleted && _sinceTick >= TickLength && !TurnIsThere() ? 0 : delta * Together!.Rate;

    private bool TurnIsThere() => Together == null || Match.Winner >= 0 || Together.TurnFor(Match.World.Tick) != null;

    private void SendOrder(Command order, Step? step)
    {
        _sent.Enqueue((order, step));
        Together!.Give(Now.WithIds(order));
    }

    /// <summary>An order that the game gives for the player.</summary>
    private void Tell(Command order)
    {
        if (Together == null) { Match.Give(order); return; }
        if (_led) return;
        _sent.Enqueue((order, null));
        Together.Give(order);
    }

    // Between two ticks: the turn that comes next. Its orders of mine are no longer on their way.
    private void BeginTurn()
    {
        if (Together == null) return;
        _turn = Together.TurnFor(Match.World.Tick)!;
        foreach (Command order in _turn.Orders) if (Together.IsMine(order, Match.World.Tick) && _sent.TryDequeue(out var mine)) mine.Step?.SentAt = Now.Tick;
        if (_turn.Keep) _keptNow = (Match.World.Tick, [], new Chronicle { Prints = [.. Chronicle.Prints], Highlights = [.. Chronicle.Highlights] }, PastUntil(Match.World.Tick));
    }

    // Beside the drawing.
    private void PlayTurn(Turn turn)
    {
        if (turn.Keep && _keptNow is { } kept) _keptNow = kept with { State = State.Save() };
        turn.Into(Match);
        Match.Step();
        _wentDown.Note(Match);
        Together?.Witness(Match);
        Chronicle.Print(Match);
        if (Session.WantsPrint(Match.World.Tick)) _print = Match.Fingerprint();
    }

    // The tick is over, and nobody works on the match.
    private void EndTurn()
    {
        if (Together == null || _turn == null) return;
        _turn = null;
        int tick = Match.World.Tick;
        Together.Took(tick - 1);
        Together.Did(tick, () => _print);
        if (_keptNow is not { } kept) return;
        Together.Offer(kept.Tick, kept.State, kept.Chronicle, kept.Past);
        (Kept, _keptNow) = ((kept.Tick, kept.State), null);
    }

    internal Past PastUntil(int tick) => Course.Until(tick) is var course ? new Past(_wentDown.Until(tick), course.Course, course.FellAt) { Burnt = Strikes.Marks.Kept } : Past.None;

    /// <summary>What was before this battle was built, in the same match: he has come late, was away, or looks through other eyes now. To be told before the first picture.</summary>
    internal void Know(Past past)
    {
        _wentDown = new SunkList(past.Sunken);
        _great.Burnt = past.Burnt;
        Course.Know(past.Course, past.FellAt);
        KnowSunken(past.Sunken.Where(s => (s.Known >> Side & 1) != 0 && (uint)s.Type < (uint)Match.World.Types.Count && Match.World.Types[s.Type].Mover == Mover.Ship).TakeLast(MostSunken));
    }

    /// <summary>The view of the battle before, which showed the same match through other eyes.</summary>
    internal void LookFromWhere(Battle old) => (_focus, _zoom, _wantedZoom, _yaw, _greeted, _started) = (old._focus, old._zoom, old._wantedZoom, old._yaw, true, true);
    /// <summary>Between two ticks, and nothing of the match is on its way.</summary>
    internal bool CanHandOn => _step.IsCompleted && _turn == null && Match.Winner < 0;

    /// <summary>The state of this battle is the right one, and the old one was not: the view and the groups stay.</summary>
    internal void LookAs(Battle old)
    {
        (_focus, _zoom, _wantedZoom, _yaw) = (old._focus, old._zoom, old._wantedZoom, old._yaw);
        old._bookmarks.CopyTo(_bookmarks, 0);
        for (int n = 0; n < _groups.Length; n++) _groups[n] = old._groups[n]?.Where(i => i < Now.Count && Now.Alive[i] && Now.Player[i] == Player).ToHashSet();
        _greeted = true;
    }

    /// <summary>A saved match together is played on alone: computers take the armies of the others.</summary>
    internal static void LeaveToComputers(Match match, int player)
    {
        for (int p = 0; p < match.Players.Length; p++) if (p != player) match.StandIn((byte)p, BotLevel.Hard);
        match.StandAside((byte)player); // he may have left while a computer played for him
    }
}
