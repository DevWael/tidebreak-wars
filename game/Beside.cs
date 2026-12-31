using System.Runtime.CompilerServices;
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
    private const double LongestWait = 15; // s. The largest work that cannot stop in the middle, a map of 2 km, needs that long on a very busy computer
    private static readonly System.Threading.Lock _door = new();
    private static readonly Dictionary<Task, string> _work = []; // and who began it
    private static bool _ends;

    /// <summary>Whether the program is about to end. Work that takes long looks at it and stops.</summary>
    public static bool Ends => Volatile.Read(ref _ends);

    /// <summary>How much is under way.</summary>
    public static int Busy { get { lock (_door) return _work.Count + Timeline.Busy; } }

    /// <summary>What is under way, for the warning at the end: file and method that began it.</summary>
    public static string Names { get { lock (_door) return string.Join(", ", _work.Values.Append(Timeline.Busy > 0 ? "a second match of a replay" : "").Where(n => n != "")); } } // no text

    public static Task Run(Action work, [CallerFilePath] string file = "", [CallerMemberName] string member = "") => Known(Task.Run(work), file, member);
    public static Task Run(Func<Task> work, [CallerFilePath] string file = "", [CallerMemberName] string member = "") => Known(Task.Run(work), file, member);
    public static Task<T> Run<T>(Func<T> work, [CallerFilePath] string file = "", [CallerMemberName] string member = "") => Known(Task.Run(work), file, member);
    public static Task<T> Run<T>(Func<Task<T>> work, [CallerFilePath] string file = "", [CallerMemberName] string member = "") => Known(Task.Run(work), file, member);

    /// <summary>For work that somebody else has begun, such as a queue of files to write.</summary>
    public static T Knows<T>(T work, [CallerFilePath] string file = "", [CallerMemberName] string member = "") where T : Task => Known(work, file, member);

    /// <summary>For work that goes on for a long time: a thread of its own, behind everything else.</summary>
    public static void Slowly(string name, Action work)
    {
        var done = new TaskCompletionSource();
        Known(done.Task, name, nameof(Slowly));
        new Thread(() => { try { work(); } finally { done.SetResult(); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = name }.Start();
    }

    private static T Known<T>(T task, string file, string member) where T : Task
    {
        lock (_door) _work[task] = $"{Path.GetFileNameWithoutExtension(file)}.{member}"; // no text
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
        ulong began = Time.GetTicksMsec();
        long last = AwaitEngine();
        bool gone = SelfTest.Started;
        do
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (gone || Time.GetTicksMsec() - began < 300) continue;
            gone = true;
            Vanish(tree);
        }
        while (Busy > 0 && Time.GetTicksMsec() - began < LongestWait * 1000);
        // The pictures drawn meanwhile may have asked for more shaders, behind the place that was taken. So once more, without a picture.
        // When all is drawn in one round a battle that is taken down asks for some too, and at the very end nobody makes them any more: the program never ended. So it goes first.
        RenderingServer.RenderLoopEnabled = false;
        if (Graphics.InOneRound) tree.CurrentScene?.QueueFree();
        if (WorkerThreadPool.IsTaskCompleted(last)) WorkerThreadPool.WaitForTaskCompletion(last);
        last = AwaitEngine();
        while (Busy > 0 && Time.GetTicksMsec() - began < LongestWait * 1000) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        GD.Print($"closed after {Time.GetTicksMsec() - began} ms"); // no text
        if (Busy > 0) GD.PushWarning($"{Busy} pieces of work still went on at the end: {Names}");
        if (WorkerThreadPool.IsTaskCompleted(last)) WorkerThreadPool.WaitForTaskCompletion(last);
        TidyUp();
        tree.Quit(code);
    }

    /// <summary>
    /// For some seconds after a match has begun the engine makes faster shaders for what is there already. When it is taken down while some of them still wait
    /// for their turn, it waits for ever (Godot 4.8). This takes its place behind the last of them.
    /// </summary>
    private static long AwaitEngine()
    {
        var turn = new TaskCompletionSource();
        Known(turn.Task, "Godot", "shaders"); // no text
        return WorkerThreadPool.AddTask(Callable.From(turn.SetResult), highPriority: false);
    }

    /// <summary>Who has pressed Quit sees and hears nothing more of the game, however long the rest takes: no sound, a black picture, and the window goes down. The main window cannot be hidden.</summary>
    private static void Vanish(SceneTree tree)
    {
        AudioServer.SetBusMute(0, true);
        var above = new CanvasLayer { Layer = 128, ProcessMode = Node.ProcessModeEnum.Always };
        var black = new ColorRect { Color = Colors.Black };
        black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        above.AddChild(black);
        tree.Root.AddChild(above);
        if (DisplayServer.GetName() != "headless") DisplayServer.WindowSetMode(DisplayServer.WindowMode.Minimized); // no text
    }

    /// <summary>
    /// What nobody uses any more goes back to the engine now, and the clean-up of C# rests from here on. It has a thread of its own and would
    /// otherwise give things back while the engine, on the main thread, is already being taken down.
    /// </summary>
    private static void TidyUp()
    {
        GroundPages.Leave();
        FogSmooth.LeaveCard();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        try { GC.TryStartNoGCRegion(32 << 20); }
        catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentOutOfRangeException) { } // then it goes on as always
    }
}
