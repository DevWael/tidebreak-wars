using System.IO.Compression;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// Makes it possible to play on from any moment of a match that is over. A replay has only the orders, and nobody thinks in it. So here the match
/// is played once more with computers that think, and only the persons give their orders from the tape. When it is the same match, its
/// fingerprint says so every minute, and only that far can one play on. It runs beside the drawing and leaves a state behind every minute.
/// </summary>
public sealed class Comeback : IDisposable
{
    private readonly Tape _tape;
    private readonly long _room;
    private readonly CancellationTokenSource _end = new();
    private readonly Lock _lock = new();
    private readonly List<(int Tick, int Length, byte[] Packed)> _states = [];
    private int _every = Chronicle.Minute;
    private long _used;
    private volatile int _proven = -1;
    private volatile bool _done;
    private readonly int _side;
    private readonly Func<Match, Command?>? _also;

    /// <summary>Up to this tick it is the same match, and one can play on from there. Before the first look -1.</summary>
    public int Proven => _proven;
    public bool Done => _done;
    /// <summary>Nobody looks at the page now: the work stands still, and what is proven stays.</summary>
    public bool Rests { get => _rests; set => _rests = value; }
    private volatile bool _rests;
    /// <summary>Why it did not get to the end, for builders, or null.</summary>
    public string? Wrong { get; private set; }
    public long Memory { get { lock (_lock) return _used; } }

    /// <param name="side">Of whoever wants to play on: once it is out there is nothing to play. </param>
    /// <param name="also">What the game itself orders before a step, which is no thought of a computer: the visit in a first match.</param>
    /// <param name="room">For all states together, in bytes. When it is full every second state goes.</param>
    public Comeback(Tape tape, int side, long room = 120L << 20, Func<Match, Command?>? also = null)
    {
        (_tape, _side, _room, _also) = (tape, side, room, also);
        Timeline.Enter();
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Comeback" }.Start();
    }

    /// <summary>The next order of a person in the tape from a number on. Those of the computers are thought out again.</summary>
    private int NextOf(int from)
    {
        while (from < _tape.Orders.Length && _tape.Setup.Players[_tape.Orders[from].Command.Player].Computer != null) from++;
        return from;
    }

    private int StepOn(Match match, int next)
    {
        for (; next < _tape.Orders.Length && _tape.Orders[next].Tick <= match.World.Tick; next = NextOf(next + 1)) match.Give(_tape.Orders[next].Command);
        if (_also?.Invoke(match) is { } more) match.Give(more);
        match.Step();
        return next;
    }

    private bool Stops => _end.IsCancellationRequested || Timeline.Stopping;

    private void Run()
    {
        try
        {
            MatchState state = MatchState.Begin(new Match(_tape.Setup));
            Match match = state.Match;
            int next = NextOf(0);
            while (!Stops)
            {
                if (_rests) { Thread.Sleep(20); continue; }
                int tick = match.World.Tick, minute = tick / Chronicle.Minute;
                if (tick % Chronicle.Minute == 0 && minute < _tape.Chronicle.Prints.Count)
                {
                    if (match.Fingerprint() != _tape.Chronicle.Prints[minute]) { Wrong = $"It is another match at minute {minute}"; return; }
                    if (tick % _every == 0) Keep(tick, state.Save());
                    _proven = tick;
                }
                if (tick > 0 && match.IsOut(_side)) return;
                if (tick >= _tape.Ticks) { if (match.Fingerprint() == _tape.Last) _proven = tick; else Wrong = "It ends as another match"; return; }
                next = StepOn(match, next);
                if (match.World.Tick == tick) { Wrong = $"It is over at tick {tick} already"; return; }
            }
        }
        catch (Exception problem) { Wrong = $"{problem.GetType().Name}: {problem.Message}"; }
        finally { _done = true; Timeline.Leave(); }
    }

    private void Keep(int tick, byte[] state)
    {
        using var small = new MemoryStream();
        using (var zip = new DeflateStream(small, CompressionLevel.Fastest, true)) zip.Write(state);
        byte[] packed = small.ToArray();
        lock (_lock)
        {
            _states.Add((tick, state.Length, packed));
            _used += packed.Length;
            while (_used > _room && _states.Count > 2)
            {
                _every *= 2;
                _used -= _states.Where(s => s.Tick % _every != 0).Sum(s => (long)s.Packed.Length);
                _states.RemoveAll(s => s.Tick % _every != 0);
            }
        }
    }

    /// <summary>The match as it was after a tick that is proven, with computers that go on thinking. Slow: beside the drawing.</summary>
    /// <exception cref="OperationCanceledException">It was closed.</exception>
    /// <exception cref="BrokenSaveException">That moment is not proven.</exception>
    public MatchState At(int tick)
    {
        if (tick > _proven || tick < 0) throw new BrokenSaveException("Nobody can play on from there");
        (int Tick, int Length, byte[] Packed) from;
        lock (_lock) from = _states.FindLast(s => s.Tick <= tick);
        var bytes = new byte[from.Length];
        using (var zip = new DeflateStream(new MemoryStream(from.Packed, false), CompressionMode.Decompress)) zip.ReadExactly(bytes);
        MatchState state = MatchState.Load(bytes);
        int next = NextOf(0);
        while (next < _tape.Orders.Length && _tape.Orders[next].Tick < from.Tick) next = NextOf(next + 1);
        while (state.Match.World.Tick < tick)
        {
            if (Stops) throw new OperationCanceledException();
            next = StepOn(state.Match, next);
        }
        return state;
    }

    public void Dispose() => _end.Cancel();
}
