using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures of the armoury. --armoury=FOLDER --at="STEP;STEP;...": see Run. For example --at="piece=bulwark;wait=3;shot=near;try;wait=4;shot=range"
/// </summary>
public partial class ArmouryLook(Main main, string folder) : Node
{
    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    private async Task Run()
    {
        ulong since = Time.GetTicksMsec();
        ArmouryScreen screen = main.ShowArmoury();
        ArmouryView view = screen.View;
        GD.Print($"open {Time.GetTicksMsec() - since} ms, {view.Plan.Pieces.Count} pieces, {string.Join(' ', view.Plan.Reach.Select(r => $"{r.Key} {r.Value.From:F0}-{r.Value.To:F0}"))}");
        // Each step is a word and what it needs; "shot=NAME" takes a picture.
        foreach (string step in (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--at="))?[5..] ?? "shot=hall").Split(';'))
        {
            string[] parts = step.Split('=', 2), one = parts.Length > 1 ? parts[1].Split(',') : [];
            float N(int n) => one[n].ToFloat();
            switch (parts[0])
            {
                case "look": (view.WantedAt, view.WantedFar, view.WantedYaw, view.WantedPitch) = (new Vector3(N(0), N(1), N(2)), N(3), Mathf.DegToRad(N(4)), -Mathf.DegToRad(N(5))); break;
                case "turn": (view.WantedYaw, view.WantedPitch) = (Mathf.DegToRad(N(0)), -Mathf.DegToRad(N(1))); if (one.Length > 2) view.WantedFar = N(2); break;
                case "hour": view.SetHour(N(0)); break;
                case "bay": view.GoTo(one[0]); break;
                case "kind": view.GoTo(Enum.Parse<ArmouryKind>(one[0], true)); break;
                case "piece": screen.Choose(view.Plan.Pieces.First(p => p.Type.Id == one[0])); break;
                case "coat": view.Chosen!.Coat = one[0]; break;
                case "shoot": view.Shoot(); break;
                case "hurt": view.Hurt(); break;
                case "try": screen.Try(one.Length == 0 ? null : view.FoesOf(view.Chosen!.Type, one[0] == "strong")[one.Length > 1 ? one[1].ToInt() : 0]); break;
                case "count": view.SetCount(one[0].ToInt()); screen.Build(); break;
                case "sea": view.SetSea(one[0] == "high"); screen.Build(); break;
                case "back": screen.Back(); break;
                case "again": // closed, and opened once more: how long it takes, and what is given back
                    for (int n = 0; n < N(0); n++)
                    {
                        while (main.Armoury is { } open) { open.Back(); await Frames(3); }
                        await Frames(40);
                        string closed = Memory();
                        ulong from = Time.GetTicksMsec();
                        LoadClock.Start();
                        screen = main.ShowArmoury();
                        view = screen.View;
                        ulong stood = Time.GetTicksMsec() - from;
                        await Frames(2);
                        GD.Print($"closed {closed}; open {stood} ms, first picture {Time.GetTicksMsec() - from} ms, {Memory()}: {string.Join(", ", LoadClock.Parts.Where(p => p.Took >= 15).Select(p => $"{p.Name} {p.Took:F0}"))}");
                    }
                    break;
                case "wait": await Wait(N(0)); break;
                case "shot":
                    view.Jump();
                    await Wait(0.2f);
                    RenderingServer.RenderLoopEnabled = false;
                    for (int n = 0; n < 900 && !view.IsReady; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    view.Jump();
                    RenderingServer.RenderLoopEnabled = true;
                    for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    GetViewport().GetTexture().GetImage().SavePng($"{folder}/{one[0]}.png");
                    GD.Print($"{one[0]} {Time.GetTicksMsec() - since} ms");
                    break;
            }
        }
    }

    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private static string Memory() => $"{System.Environment.WorkingSet / 1_000_000} MB, engine {OS.GetStaticMemoryUsage() / 1_000_000}, C# {GC.GetTotalMemory(false) / 1_000_000}, objects {Performance.GetMonitor(Performance.Monitor.ObjectCount)}, nodes {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)}, card {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1e6:F0} MB"; // no text

    /// <summary>So many seconds of the armoury go by without a picture. It needs --fixed-fps.</summary>
    private async Task Wait(float seconds)
    {
        ulong from = Time.GetTicksMsec();
        ulong frames = Engine.GetProcessFrames();
        RenderingServer.RenderLoopEnabled = false;
        for (double at = 0; at < seconds; at += GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        RenderingServer.RenderLoopEnabled = true;
        if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"{seconds} s: {Engine.GetProcessFrames() - frames} pictures in {Time.GetTicksMsec() - from} ms, of it the game {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:F1} ms a picture; {OS.GetStaticMemoryUsage() / 1_000_000} MB, card {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:F0} MB");
    }
}
