using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Work beside the thread that draws. The game knows here what is still under way, because the program may not end in the middle of it: the engine and
/// .NET are taken down then while the work still goes on, and the computer tells the player that the program quit unexpectedly. So no Task.Run
/// anywhere else, and no GetTree().Quit() either. See docs/hunt.md.
/// </summary>
public static class Beside
{
    private const double LongestWait = 4; // s. Longer than any work needs that does not look at Ends
    private static readonly System.Threading.Lock _door = new();
    private static readonly HashSet<Task> _work = [];
    private static bool _ends;

    /// <summary>Whether the program is about to end. Work that takes long looks at it and stops.</summary>
    public static bool Ends => Volatile.Read(ref _ends);

    /// <summary>How much is under way.</summary>
    public static int Busy { get { lock (_door) return _work.Count + Timeline.Busy; } }

    public static Task Run(Action work) => Known(Task.Run(work));
    public static Task Run(Func<Task> work) => Known(Task.Run(work));
    public static Task<T> Run<T>(Func<T> work) => Known(Task.Run(work));
    public static Task<T> Run<T>(Func<Task<T>> work) => Known(Task.Run(work));

    /// <summary>For work that goes on for a long time: a thread of its own, behind everything else.</summary>
    public static void Slowly(string name, Action work)
    {
        var done = new TaskCompletionSource();
        Known(done.Task);
        new Thread(() => { try { work(); } finally { done.SetResult(); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = name }.Start();
    }

    private static T Known<T>(T task) where T : Task
    {
        lock (_door) _work.Add(task);
        task.ContinueWith(done => { lock (_door) _work.Remove(done); }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return task;
    }

    /// <summary>Ends the program as soon as nothing goes on beside it.</summary>
    public static async void Quit(SceneTree tree, int code = 0)
    {
        if (Ends) return;
        if (OS.GetCmdlineUserArgs().Contains("--hasty")) { tree.Quit(code); return; } // as it was before, for tools/goodbye.sh
        Volatile.Write(ref _ends, true);
        Timeline.StopAll();
        NewCoast.Coast.StopAll();
        tree.Paused = true; // no new tick of a match
        ulong last = Time.GetTicksMsec() + (ulong)(LongestWait * 1000);
        do await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); while (Busy > 0 && Time.GetTicksMsec() < last);
        if (Busy > 0) GD.PushWarning($"{Busy} pieces of work still went on at the end");
        TidyUp();
        tree.Quit(code);
    }

    /// <summary>
    /// What nobody uses any more goes back to the engine now, and the clean-up of C# rests from here on. It has a thread of its own and would
    /// otherwise give things back while the engine, on the main thread, is already being taken down.
    /// </summary>
    private static void TidyUp()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        try { GC.TryStartNoGCRegion(32 << 20); }
        catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentOutOfRangeException) { } // then it goes on as always
    }
}
