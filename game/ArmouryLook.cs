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
                case "count": view.SetCount(one[0].ToInt()); break;
                case "sea": view.SetSea(one[0] == "high"); break;
                case "back": screen.Back(); break;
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

    /// <summary>So many seconds of the armoury go by without a picture. It needs --fixed-fps.</summary>
    private async Task Wait(float seconds)
    {
        RenderingServer.RenderLoopEnabled = false;
        for (double at = 0; at < seconds; at += GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        RenderingServer.RenderLoopEnabled = true;
    }
}
