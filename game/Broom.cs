using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// C# cleans up its memory when 4 MB were asked for, wherever the game is just then, and everything stands still for it: 1 to 3 ms, and about once a
/// minute 8 to 10, when much of it has to be kept and moved together. In the middle of a picture that has enough to do already it comes too late.
/// So the game sweeps by itself: a little earlier, so that there is less, and only when a picture is done and the next one is not due for long enough.
/// Where no such gap comes, it happens as it always did. docs/steady.md
/// </summary>
public partial class Broom : Node
{
    private const long Soon = 2 << 20;          // bytes: from then on a gap is looked for. At 4 MB it happens by itself
    private const long Kept = 1 << 20;          // bytes that outlived one sweep: then the deeper one takes them along, before they are many
    private const double Room = 0.8;            // of the time of a picture that work and sweeping may take together
    private const double Usual = 2;             // ms
    private const double Spare = 1;             // ms for what takes longer than the last time

    /// <summary>For comparing: --no-broom.</summary>
    internal static bool Rests { get; set; } = OS.GetCmdlineUserArgs().Contains("--no-broom"); // no text
    /// <summary>How often it has swept, how long all of that took, and the longest, in ms.</summary>
    internal static (int Times, double Sum, double Most) Swept { get; private set; }

    private readonly bool _drawn = DisplayServer.GetName() != "headless"; // no text
    private readonly double[] _took = [2, 3];   // ms of the last sweeps of each depth, slowly forgotten
    private WorkClock _clock;
    private long _asked;
    private int _times;
    private double _picture = 1000 / 60.0;      // ms between two pictures
    private bool _began;
    private double _asks;
    private float _screen; // pictures a second, 0 without an answer

    public override void _EnterTree()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = int.MaxValue;
        GetTree().ProcessFrame += Begin;
        if (_drawn) RenderingServer.FramePostDraw += Look;
    }

    public override void _ExitTree()
    {
        GetTree().ProcessFrame -= Begin;
        if (_drawn) RenderingServer.FramePostDraw -= Look;
    }

    private void Begin() => (_clock, _began) = (WorkClock.Start(), true);

    public override void _Process(double delta)
    {
        // The screen sets the time, or the limit that the player chose. Without either there is no gap to find, and a picture is as long as it takes.
        // The system answers, and that takes a while: twice a second is enough.
        if ((_asks -= delta) < 0) (_asks, _screen) = (0.5, _drawn && DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled ? DisplayServer.ScreenGetRefreshRate() : 0);
        float screen = _screen;
        double rate = Math.Min(screen > 0 ? screen : 1000, Engine.MaxFps > 0 ? Engine.MaxFps : 1000);
        _picture = rate < 1000 ? 1000 / rate : delta * 1000;
        if (!_drawn) Callable.From(Look).CallDeferred(); // nobody says then that a picture is drawn
    }

    private void Look()
    {
        if (Rests || !_began || Beside.Ends) return;
        _began = false;
        int times = GC.CollectionCount(0);
        long asked = GC.GetTotalAllocatedBytes();
        if (times != _times) { (_times, _asked) = (times, asked); return; } // it has just happened by itself
        if (asked - _asked < Soon) return;
        int depth = GC.GetGCMemoryInfo(GCKind.Ephemeral) is { GenerationInfo.Length: > 1 } last && last.GenerationInfo[1].SizeAfterBytes > Kept ? 1 : 0;
        if (_clock.Work + _took[depth] + Spare > _picture * Room)
        {
            _took[depth] = Math.Max(Usual, _took[depth] * 0.98); // one that took long, in a moment when the computer was busy, must not be the last one
            return;
        }
        long from = Stopwatch.GetTimestamp();
        GC.Collect(depth, GCCollectionMode.Forced, blocking: true, compacting: false);
        double took = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        _took[depth] = Math.Max(Math.Min(took, _picture), _took[depth] * 0.9 + took * 0.1);
        Swept = (Swept.Times + 1, Swept.Sum + took, Math.Max(Swept.Most, took));
        (_times, _asked) = (GC.CollectionCount(0), GC.GetTotalAllocatedBytes());
    }
}
