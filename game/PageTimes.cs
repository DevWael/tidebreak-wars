using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// How long a page of the menu takes from the press to its first picture, and how long the longest picture of the second after it is. --pages opens all of them one after the other in one
/// program, each from the page on which a player finds it, and goes back to the first screen; then all once more. --pages=start,missions only these. --after=3: so many seconds on the first screen
/// before the first press. --shots=FOLDER: two pictures of each. --own: with the saves and matches of this computer instead of samples. Each line: what, how often, ms by the clock, ms of work, of it building the page, translating and
/// tidying up, pieces translated, MB asked for, shaders, files; then the longest picture after it. tools/pages.py starts a fresh program for each page and makes the table of docs/smooth.md.
/// </summary>
public sealed partial class PageTimes(Main main, string wanted) : Node
{
    /// <summary>One page: how a player calls it, the page before it, or nothing for the first screen, and what the press does.</summary>
    internal readonly record struct Page(string Name, string From, Action<Main> Press);

    internal static readonly Page[] All =
    [
        new("start", "", m => m.ShowStart(false)), new("survival", "", m => m.ShowStart(true)), new("missions", "", m => m.ShowMissions()), new("conquest", "", m => m.EnterCoast()), new("rivals", "", m => m.ShowRivals()),
        new("daily", "", m => m.ShowDays(Daily.Today)), new("together", "", m => m.ShowTogether()), new("armoury", "", m => m.EnterArmoury()),
        new("saves", "", m => m.ShowKept(Kept.Saves)), new("replays", "saves", m => m.ShowKept(Kept.Replays)), new("record", "saves", m => m.ShowKept(Kept.Record)), new("medals", "saves", m => m.ShowKept(Kept.Medals)),
        new("settings", "", m => m.ShowSettings(m.ShowHome)), .. Enum.GetValues<SettingsScreen.Tab>().Where(t => t != SettingsScreen.Tab.Graphics).Select(t => new Page($"settings-{t.ToString().ToLowerInvariant()}", "settings", m => Settings(m).Open(t))),
        new("orders", "settings-controls", m => Settings(m).OpenKeys(Act.Retreat)), new("match-keys", "settings-controls", m => Settings(m).OpenKeys(Act.QuickSave)), new("fixed", "settings-controls", m => Settings(m).OpenFixed()),
        new("pad", "settings-controls", m => Settings(m).OpenPad(0)), new("pad-buttons", "pad", m => Settings(m).OpenPad(1)), new("pad-actions", "pad", m => Settings(m).OpenPad(2)), new("mouse", "settings-controls", m => Settings(m).OpenMouse()),
        new("help", "", m => m.ShowHelp(false, m.ShowHome)), new("keys", "help", m => m.ShowHelp(true, m.ShowHome)), new("credits", "", m => m.ShowCredits()),
        new("name", "", m => Key(m, "OwnName")), new("language", "", m => Key(m, "LanguageKey")),
        new("rules", "start", m => ((SetupScreen)m.ScreenNow!).OpenRules()), new("coasts", "start", m => ((SetupScreen)m.ScreenNow!).OpenCoasts()), new("country", "start", m => Key(m, "OwnCountry")), new("opponent", "start", m => Key(m, "Country1")),
        new("own", "start", m => m.ShowOwn(null)), new("missions-other", "missions", m => m.ShowMissions("xi1")),
    ];

    private static SettingsScreen Settings(Main main) => (SettingsScreen)main.ScreenNow!;
    private static void Key(Main main, string name) => main.ScreenNow!.FindChildren(name, "Button", true, false).OfType<Button>().Last().EmitSignal(BaseButton.SignalName.Pressed); // no text

    /// <summary>What one picture took.</summary>
    internal readonly record struct Took(double Clock, double Work, double Built, double Translated, double Tidied, int Pieces, double Asked, ulong Shaders, int Files);

    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text

    public override async void _Ready()
    {
        ProcessPriority = int.MinValue; // the press is the first thing in its picture
        AudioServer.SetBusMute(0, true);
        Engine.MaxFps = 60;
        if (DisplayServer.GetName() == "headless") OS.LowProcessorUsageModeSleepUsec = 1; // no text
        Firsts.Pieces? pieces = OS.GetCmdlineUserArgs().Contains("--pieces") ? new() { When = () => $"{_what}" } : null; // no text. What had to be translated in the picture of a page: it was missing in the rehearsal
        pieces?.Begin();
        await Begin();
        try
        {
            for (long from = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(from).TotalSeconds < Option("after", "3").ToFloat();) await Picture(); // no text
            GD.Print($"PAGES READY {Ahead.Ready} REHEARSED {Rehearsal.Done.Methods}, {Ahead.Introduced} classes, pages {Rehearsal.PagesDone.Methods} in {Rehearsal.PagesDone.Seconds:F1} s, at {Time.GetTicksMsec() / 1000.0:F1} s, {Now()}"); // no text
            Page[] pages = wanted == "" ? All : [.. wanted.Split(',').Select(w => All.First(p => p.Name == w))];
            for (int turn = 1; turn <= 2; turn++)
                foreach (Page page in pages)
                {
                    Stack<Page> way = [];
                    for (Page step = page; step.From != ""; way.Push(step)) step = All.First(p => p.Name == step.From);
                    foreach (Page step in way) { step.Press(main); await Rest(1); }
                    if (page.From == "") { Rehearsal.First(page.Name switch { "survival" => "start", "saves" => "kept", _ => page.Name }); await Rest(Point); } // no text. Nobody presses without having pointed at it
                    await Measure(page.Name, turn, () => page.Press(main));
                    await Measure($"home after {page.Name}", turn, main.ShowHome); // no text
                }
            GD.Print($"PAGES DONE {Now()}"); // no text
        }
        catch (Exception problem) { GD.PrintErr(problem); }
        pieces?.Tell();
        Beside.Quit(GetTree());
    }

    private static string _what = "";

    private static string Now() => string.Create(CultureInfo.InvariantCulture, $"memory {System.Environment.WorkingSet >> 20} MB, C# {GC.GetTotalMemory(false) >> 20} MB, pictures {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20} MB"); // no text

    /// <summary>The samples of the pictures in docs/: a player who has been here for some time.</summary>
    internal static void Pretend(Main main)
    {
        SampleRecord.Use(SampleRecord.Varied(37));
        SampleSaves.Use(9);
        SampleReplays.Use(9);
        main.ShowHome();
    }

    private async Task Begin()
    {
        if (!OS.GetCmdlineUserArgs().Contains("--own")) Pretend(main); // no text
        await Picture();
    }

    private async Task Measure(string name, int turn, Action press)
    {
        _what = $"{name} {turn}"; // no text
        (Took first, Took most, double at) = await Open(press);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"PAGE|{name}|{turn}|{first.Clock:F1}|{first.Work:F1}|{first.Built:F1}|{first.Translated:F1}|{first.Tidied:F1}|{first.Pieces}|{first.Asked:F1}|{first.Shaders}|{first.Files}|{most.Clock:F1}|{most.Work:F1}|{most.Translated:F1}|{most.Shaders}|{at:F2}|{GC.GetTotalMemory(false) >> 20}|{System.Environment.WorkingSet >> 20}")); // no text
    }

    /// <summary>Presses, and looks at the first picture and at those of the second after it, or longer while something is still on its way.</summary>
    internal async Task<(Took First, Took Most, double At)> Open(Action press)
    {
        Took first = await Picture(press), most = default;
        Shoot("first"); // no text
        double at = 0;
        long from = Stopwatch.GetTimestamp();
        do
        {
            Took next = await Picture();
            if (next.Clock > most.Clock) (most, at) = (next, Stopwatch.GetElapsedTime(from).TotalSeconds);
        }
        while (Stopwatch.GetElapsedTime(from).TotalSeconds < 1 || main.Loads);
        Shoot("then"); // no text
        return (first, most, at);
    }

    /// <summary>--shots=FOLDER: the first picture of each page, and what it is a second later.</summary>
    private void Shoot(string when)
    {
        if (Option("shots", "") is not "" and var folder && _what != "") GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/{_what.Replace(' ', '-')}-{when}.jpg", 0.85f); // no text
    }

    private const double Point = 0.3; // s from the mouse on the word to the press
    private async Task Rest(double seconds) { for (long from = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(from).TotalSeconds < seconds;) await Picture(); }

    /// <summary>One picture from its beginning until it is drawn. What it rests after that does not count.</summary>
    internal async Task<Took> Picture(Action? press = null)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        long began = Stopwatch.GetTimestamp(), asked = GC.GetAllocatedBytesForCurrentThread();
        WorkClock clock = WorkClock.Start();
        (double translated, double tidied, int pieces, ulong shaders, int files) = (Translated(), GC.GetTotalPauseDuration().TotalMilliseconds, (int)JitInfo.GetCompiledMethodCount(true), Ahead.Shaders, Ahead.FromDisk);
        press?.Invoke();
        double built = clock.Took;
        // Without a renderer nobody says that a picture is drawn. Then it is over when the last one in the tree has worked and everything is painted.
        if (DisplayServer.GetName() != "headless") await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); // no text
        else
        {
            if (_last == null) { GetTree().Root.AddChild(_last = new Last { ProcessPriority = int.MaxValue, ProcessMode = ProcessModeEnum.Always }); }
            var over = new TaskCompletionSource();
            _last.Over = () => Callable.From(() => Callable.From(over.SetResult).CallDeferred()).CallDeferred();
            await over.Task;
        }
        return new(Stopwatch.GetElapsedTime(began).TotalMilliseconds, clock.Work, built, Translated() - translated, GC.GetTotalPauseDuration().TotalMilliseconds - tidied, (int)JitInfo.GetCompiledMethodCount(true) - pieces,
            (GC.GetAllocatedBytesForCurrentThread() - asked) / 1048576.0, Ahead.Shaders - shaders, Ahead.FromDisk - files);

        static double Translated() => JitInfo.GetCompilationTime(true).TotalMilliseconds;
    }
    private static Last? _last;

    private sealed partial class Last : Node
    {
        public Action? Over { get; set; }
        public override void _Process(double delta) { Action? over = Over; Over = null; over?.Invoke(); }
    }
}
