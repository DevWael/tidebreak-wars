using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: where the time goes from START to the first picture. --loads="Salt Coast;Great Delta;Great Delta" starts
/// one match after the other from the first screen, as a player does, and prints what each part of the loading took. With
/// --wait=SECONDS the map is chosen so long before; else he chooses and starts at the same moment. --scenes is with the way in. See docs/quick.md.
/// </summary>
public static class LoadClock
{
    /// <summary>One part of the work: how long it took, and at which moment after START it was done.</summary>
    public readonly record struct Part(string Name, double Took, double Done, bool Beside);

    private static readonly List<Part> _parts = [];
    private static readonly System.Threading.Lock _door = new();
    private static long _start = Stopwatch.GetTimestamp();
    private static readonly int _drawing = System.Environment.CurrentManagedThreadId;
    public static readonly bool On = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--loads="));

    public static void Start() { lock (_door) { _start = Stopwatch.GetTimestamp(); _parts.Clear(); } }

    /// <summary>Does the work, and notes how long it took.</summary>
    public static T Of<T>(string name, Func<T> work)
    {
        if (!On) return work();
        long from = Stopwatch.GetTimestamp();
        T done = work();
        Note(name, from);
        return done;
    }

    public static void Of(string name, Action work) => Of(name, () => { work(); return 0; });

    /// <summary>For work that is waited for: from here on.</summary>
    public static long Mark => Stopwatch.GetTimestamp();
    public static void Since(string name, long mark) { if (On) Note(name, mark); }

    private static void Note(string name, long from)
    {
        lock (_door) _parts.Add(new Part(name, Stopwatch.GetElapsedTime(from).TotalMilliseconds, Stopwatch.GetElapsedTime(_start).TotalMilliseconds, System.Environment.CurrentManagedThreadId != _drawing));
    }

    public static Part[] Parts { get { lock (_door) return [.. _parts]; } }
    public static double Now => Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
}

/// <summary>Starts the matches of --loads and goes back to the first screen after each.</summary>
public partial class LoadTest(Main main, string[] maps) : Node
{
    public override void _Ready() => Run();

    private async void Run()
    {
        try
        {
            string[] arguments = OS.GetCmdlineUserArgs();
            if (arguments.Contains("--scenes")) Main.Curtains = true; // with the way in
            double wait = arguments.FirstOrDefault(a => a.StartsWith("--wait="))?[7..].ToFloat() ?? 0;
            GD.Print($"LOAD program to its first screen: {Time.GetTicksMsec()} ms");
            for (int n = 0; n < maps.Length; n++)
            {
                await Frames(3);
                if (wait > 0) main.ChooseForTest(maps[n]);
                if (wait > 0) await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
                if (MissionPlan.Find(maps[n]) is { IsSharp: true })
                {
                    for (int time = 0; time < 7; time++)
                    {
                        double took = await main.TimeRetry(time == 0 ? maps[n] : null);
                        GD.Print($"LOAD {maps[n]} {(time == 0 ? "first" : "again")}: {took:F0} ms, memory {Memory()} MB: {string.Join(", ", LoadClock.Parts.Where(p => p.Took >= 20).Select(p => $"{p.Name} {p.Took:F0}"))}");
                        await Frames(60);
                    }
                    continue;
                }
                (double all, double longest) = await main.TimeLoading(maps[n]);
                GD.Print($"LOAD {n + 1} {maps[n]}: {all:F0} ms, longest time without a picture {longest:F0} ms, memory {Memory()} MB: C# {GC.GetTotalMemory(false) >> 20} used of {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, engine {OS.GetStaticMemoryUsage() >> 20}");
                foreach (LoadClock.Part part in LoadClock.Parts) GD.Print($"     {(part.Beside ? "beside " : "drawing")} {part.Took,7:F0} ms, done at {part.Done,6:F0}: {part.Name}");
                await Frames(5);
                long from = Stopwatch.GetTimestamp();
                main.ShowHome();
                await Frames(2);
                GD.Print($"     back to the first screen: {Stopwatch.GetElapsedTime(from).TotalMilliseconds:F0} ms");
            }
        }
        catch (Exception problem) { GD.PushError($"{problem}"); }
        Beside.Quit(GetTree());
    }

    private async Task Frames(int count) { while (count-- > 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    /// <summary>What the program holds of the memory of the computer, and the most it ever held, in MB.</summary>
    private static string Memory()
    {
        if (!System.IO.File.Exists("/proc/self/status")) return $"{Process.GetCurrentProcess().WorkingSet64 >> 20}";
        string[] lines = System.IO.File.ReadAllLines("/proc/self/status");
        int Of(string name) => int.Parse(lines.First(l => l.StartsWith(name)).Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)[1]) / 1024;
        return $"{Of("VmRSS:")}, most {Of("VmHWM:")}";
    }
}
