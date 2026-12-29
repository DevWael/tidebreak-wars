using System.IO.Compression;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// Makes jumping in a replay quick. A second match runs ahead beside the drawing, as fast as it can, and leaves a state
/// behind every minute. A jump loads the last state before the wanted moment and plays on from there. The states are
/// only in memory, so the file stays small. On its way the second match compares the fingerprints of the tape.
/// </summary>
public sealed class Timeline : IDisposable
{
    private readonly Tape _tape;
    private readonly long _room;
    private readonly CancellationTokenSource _end = new();
    private readonly Lock _lock = new();
    private readonly List<(int Tick, int Length, byte[] Packed)> _states = [];
    private long _used;
    private int _every = Chronicle.Minute;
    private volatile int _reached = -1;
    private volatile bool _done;
    private Task<MatchState>? _spare;
    private readonly Action<Match>? _watch;
    private readonly byte[]? _from;

    /// <summary>The tick up to which every moment can be reached at once.</summary>
    public int Reached => _reached;
    /// <summary>The replay went another way than the match, or stopped with a fault, before this tick. Nothing after it can be shown. Otherwise the last tick of all.</summary>
    public int End { get; private set; }
    /// <summary>What went wrong, for builders, or null.</summary>
    public string? Wrong { get; private set; }
    /// <summary>The second match has come to its end, or stopped.</summary>
    public bool Done => _done;
    public int States { get { lock (_lock) return _states.Count; } }
    public long Memory { get { lock (_lock) return _used; } }

    /// <param name="room">For all states together, in bytes. When it is full every second state goes, and from then on they are twice as far apart.</param>
    /// <param name="watch">Looks at the second match after every tick, on its thread, with all events of that tick. It may only read.</param>
    /// <param name="from">A saved state of this match: the second match begins there, and nothing before it can be shown. For somebody who only wants the last seconds. When it does not fit, it begins at the start.</param>
    public Timeline(Tape tape, long room = 200L << 20, Action<Match>? watch = null, byte[]? from = null)
    {
        (_tape, _room, End, _watch, _from) = (tape, room, tape.Ticks, watch, from);
        if (from != null) _every = 10 * Tide.TicksPerSecond;
        Interlocked.Increment(ref _under);
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Replay" }.Start();
    }

    private static int _under;
    private static bool _stops;
    /// <summary>How many second matches are being played now, all replays together.</summary>
    public static int Busy => Volatile.Read(ref _under);
    /// <summary>For the other work of this kind: see <see cref="Comeback"/>.</summary>
    internal static void Enter() => Interlocked.Increment(ref _under);
    internal static void Leave() => Interlocked.Decrement(ref _under);
    internal static bool Stopping => Volatile.Read(ref _stops);
    /// <summary>The program is about to end: every second match stops after its tick.</summary>
    public static void StopAll() => Volatile.Write(ref _stops, true);

    /// <summary>Work beside the drawing that the end of the program waits for.</summary>
    private static Task<T> Counted<T>(Func<T> work)
    {
        Interlocked.Increment(ref _under);
        return Task.Run(() => { try { return work(); } finally { Interlocked.Decrement(ref _under); } });
    }

    private void Run()
    {
        int sound = 0; // the last tick that is known to be right
        try
        {
            (MatchState state, Projector projector) = Begin();
            Match match = state.Match;
            match.World.KeepEvents |= _watch != null;
            while (!_end.IsCancellationRequested && !Volatile.Read(ref _stops))
            {
                int tick = match.World.Tick, minute = tick / Chronicle.Minute;
                if (tick % Chronicle.Minute == 0 && minute < _tape.Chronicle.Prints.Count)
                {
                    if (match.Fingerprint() != _tape.Chronicle.Prints[minute]) { Stop($"The replay is another match at minute {minute}"); return; }
                    sound = tick;
                }
                if (tick % _every == 0 || _states.Count == 0) Keep(tick, state.Save(orders: false));
                _reached = tick;
                if (tick >= _tape.Ticks) { if (match.Fingerprint() != _tape.Last) Stop("The replay ends as another match"); return; }
                projector.Step(match);
                if (match.World.Tick == tick) { Stop($"The match is over at tick {tick} already"); return; }
                if (_watch == null) continue;
                _watch(match);
                match.World.Events.Clear();
            }
        }
        catch (Exception problem) { Stop($"{problem.GetType().Name}: {problem.Message}"); } // wild orders in a file, or a fault in the rules
        finally { _done = true; Interlocked.Decrement(ref _under); }

        void Stop(string why) => (End, Wrong) = (sound, why);
    }

    private (MatchState, Projector) Begin()
    {
        if (_from == null || Loaded(_tape, _from) is not { } state) return Projector.Begin(_tape);
        _ownKind = true;
        return (state, new Projector(_tape, state.OrdersBefore));
    }

    /// <summary>Whether a saved state lies on the way of this match. Whoever went back to an older save has another match since then.</summary>
    public static bool Fits(Tape tape, byte[] saved) => Loaded(tape, saved) != null;

    private static MatchState? Loaded(Tape tape, byte[] saved)
    {
        try
        {
            MatchState state = MatchState.Load(saved, watch: true);
            int orders = state.OrdersBefore;
            return state.Match.World.Tick <= tape.Ticks && orders <= tape.Orders.Length && Things.Difference(state.Match.Setup, tape.Setup) == null
                && Things.Difference([.. state.Match.Log], tape.Orders[..orders]) == null ? state : null;
        }
        catch (BrokenSaveException) { return null; }
    }

    private volatile bool _ownKind; // the states come from a match that had computers, and only such a one can take them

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
                foreach (var one in _states) if (one.Tick % _every != 0 && one != _states[0]) _used -= one.Packed.Length;
                _states.RemoveAll(s => s.Tick % _every != 0 && s != _states[0]);
            }
        }
    }

    /// <summary>The match as it was after a tick, and who plays it on. It waits until the second match has been there.</summary>
    /// <exception cref="OperationCanceledException">Somebody wants to go elsewhere by now, or the replay was closed.</exception>
    /// <exception cref="BrokenSaveException">The replay cannot be played.</exception>
    public async Task<(MatchState State, Projector Projector)> Reach(int tick, CancellationToken stop = default)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, _end.Token);
        while (!_done && _reached < tick) await Task.Delay(10, either.Token).ConfigureAwait(false);
        return await Counted(() =>
        {
            (int Tick, int Length, byte[] Packed) from;
            lock (_lock)
            {
                if (_states.Count == 0) throw new BrokenSaveException(Wrong ?? "The replay has no beginning");
                tick = Math.Clamp(tick, 0, End);
                from = _states.FindLast(s => s.Tick <= tick);
                if (from.Packed == null) from = _states[0]; // before the first one there is nothing
            }
            var bytes = new byte[from.Length];
            using (var zip = new DeflateStream(new MemoryStream(from.Packed, false), CompressionMode.Decompress)) zip.ReadExactly(bytes);
            either.Token.ThrowIfCancellationRequested();
            Task<MatchState> spare;
            lock (_lock) (spare, _spare) = (Spare(), null); // nobody else may have the same one
            MatchState fresh = spare.GetAwaiter().GetResult();
            MatchState state = MatchState.Load(bytes, watch: _ownKind, fresh: fresh);
            var projector = new Projector(_tape, state.OrdersBefore);
            while (state.Match.World.Tick < tick)
            {
                if (state.Match.World.Tick % 64 == 0 && (either.IsCancellationRequested || Volatile.Read(ref _stops))) break;
                projector.Step(state.Match);
            }
            if (Volatile.Read(ref _stops)) throw new OperationCanceledException();
            _ = Spare(); // for the next jump
            either.Token.ThrowIfCancellationRequested();
            return (state, projector);
        }).ConfigureAwait(false);
    }

    private Task<MatchState> Spare()
    {
        lock (_lock) return _spare ??= Counted(() => MatchState.Begin(new Match(_tape.Setup, replay: !_ownKind), replay: !_ownKind));
    }

    public void Dispose() => _end.Cancel();
}
