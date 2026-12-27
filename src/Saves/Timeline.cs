using System.IO.Compression;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// Makes jumping in a replay quick. A second match runs ahead beside the drawing, as fast as it can, and leaves a state
/// behind every minute. A jump loads the last state before the wanted moment and plays on from there. The states are
/// only in memory, so the file stays small. On its way the second match compares the fingerprints of the recording.
/// </summary>
public sealed class Timeline : IDisposable
{
    private readonly Recording _recording;
    private readonly long _room;
    private readonly CancellationTokenSource _end = new();
    private readonly Lock _lock = new();
    private readonly List<(int Tick, int Length, byte[] Packed)> _states = [];
    private long _used;
    private int _every = Chronicle.Minute;
    private volatile int _reached = -1;
    private volatile bool _done;
    private Task<MatchState>? _spare;

    /// <summary>The tick up to which every moment can be reached at once.</summary>
    public int Reached => _reached;
    /// <summary>The replay went another way than the match, or stopped with a fault, before this tick. Nothing after it can be shown. Otherwise the last tick of all.</summary>
    public int End { get; private set; }
    /// <summary>What went wrong, for builders, or null.</summary>
    public string? Wrong { get; private set; }
    public int States { get { lock (_lock) return _states.Count; } }
    public long Memory { get { lock (_lock) return _used; } }

    /// <param name="room">For all states together, in bytes. When it is full every second state goes, and from then on they are twice as far apart.</param>
    public Timeline(Recording recording, long room = 200L << 20)
    {
        (_recording, _room, End) = (recording, room, recording.Ticks);
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Replay" }.Start();
    }

    private void Run()
    {
        int sound = 0; // the last tick that is known to be right
        try
        {
            (MatchState state, Projector projector) = Projector.Begin(_recording);
            Match match = state.Match;
            while (!_end.IsCancellationRequested)
            {
                int tick = match.World.Tick, minute = tick / Chronicle.Minute;
                if (tick % Chronicle.Minute == 0 && minute < _recording.Chronicle.Prints.Count)
                {
                    if (match.Fingerprint() != _recording.Chronicle.Prints[minute]) { Stop($"The replay is another match at minute {minute}"); return; }
                    sound = tick;
                }
                if (tick % _every == 0) Keep(tick, state.Save(orders: false));
                _reached = tick;
                if (tick >= _recording.Ticks) { if (match.Fingerprint() != _recording.Last) Stop("The replay ends as another match"); return; }
                projector.Step(match);
                if (match.World.Tick == tick) { Stop($"The match is over at tick {tick} already"); return; }
            }
        }
        catch (Exception problem) { Stop($"{problem.GetType().Name}: {problem.Message}"); } // wild orders in a file, or a fault in the rules
        finally { _done = true; }

        void Stop(string why) => (End, Wrong) = (sound, why);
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
                foreach (var one in _states) if (one.Tick % _every != 0) _used -= one.Packed.Length;
                _states.RemoveAll(s => s.Tick % _every != 0);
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
        return await Task.Run(() =>
        {
            (int Tick, int Length, byte[] Packed) from;
            lock (_lock)
            {
                if (_states.Count == 0) throw new BrokenSaveException(Wrong ?? "The replay has no beginning");
                tick = Math.Clamp(tick, 0, End);
                from = _states.Last(s => s.Tick <= tick);
            }
            var bytes = new byte[from.Length];
            using (var zip = new DeflateStream(new MemoryStream(from.Packed, false), CompressionMode.Decompress)) zip.ReadExactly(bytes);
            MatchState fresh = Spare().GetAwaiter().GetResult();
            either.Token.ThrowIfCancellationRequested();
            lock (_lock) _spare = null; // it is used up
            MatchState state = MatchState.Load(bytes, fresh: fresh);
            var projector = new Projector(_recording, state.OrdersBefore);
            while (state.Match.World.Tick < tick)
            {
                if (state.Match.World.Tick % 64 == 0 && either.IsCancellationRequested) break;
                projector.Step(state.Match);
            }
            _ = Spare(); // for the next jump
            either.Token.ThrowIfCancellationRequested();
            return (state, projector);
        }, either.Token).ConfigureAwait(false);
    }

    private Task<MatchState> Spare()
    {
        lock (_lock) return _spare ??= Task.Run(() => MatchState.Begin(new Match(_recording.Setup, replay: true), replay: true));
    }

    public void Dispose() => _end.Cancel();
}
