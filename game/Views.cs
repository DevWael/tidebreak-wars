using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: saves chosen views of a match between two bots, without panels.
/// --views=FOLDER --at=TICK,X,Z,ZOOM,NAME[,TURN];... in order of time.
/// </summary>
public partial class Views(Main main, string folder, string wanted) : Node
{
    private readonly string[][] _views = [.. wanted.Split(';').Select(v => v.Split(','))];
    private readonly bool _showTimes = OS.GetCmdlineUserArgs().Contains("--times");
    private Battle _battle = null!;
    private int _next = -1, _wait;

    public override void _Process(double delta)
    {
        if (_showTimes) GD.Print($"{Time.GetTicksMsec()} ms, frame {Engine.GetProcessFrames()}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
        if (_wait-- > 0) return;
        if (_next < 0 && OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--quality=")) is { } level) Graphics.Set(Enum.Parse<Quality>(level[10..]));
        if (_next < 0 && OS.GetCmdlineUserArgs().Contains("--rough")) Graphics.Smooth = false;
        if (_next < 0) _battle = main.StartMatch(BotLevel.Medium, demo: true);
        else GetViewport().GetTexture().GetImage().SavePng($"{folder}/{_views[_next][4]}.png");
        if (++_next == _views.Length) { GetTree().Quit(); return; }
        string[] view = _views[_next];
        _battle.HideHud();
        _battle.SkipTo(int.Parse(view[0]));
        _battle.LookFrom(new Vector2(view[1].ToFloat(), view[2].ToFloat()), view[3].ToFloat(), view.Length > 5 ? view[5].ToFloat() : 0);
        _wait = 3;
    }
}
