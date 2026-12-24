using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: saves chosen views of a match between two bots, without panels.
/// --views=FOLDER --at=TICK,X,Z,ZOOM,NAME[,TURN];... in order of time. --times prints how long each
/// frame took and how much was drawn. --bases plays a match with bases, --map="White Sea" on another map, --countries=ID,ID between two countries. --warm=N first plays N frames of each view without the 3D picture, so that
/// wakes, smoke and fights are there to see. Graphics.ReadOptions has more options.
/// </summary>
public partial class Views(Main main, string folder, string wanted) : Node
{
    private readonly string[][] _views = [.. wanted.Split(';').Select(v => v.Split(','))];
    private readonly bool _showTimes = OS.GetCmdlineUserArgs().Contains("--times");
    private Battle _battle = null!;
    private int _next = -1, _wait, _warm;

    private static MatchSetup Setup()
    {
        string[]? countries = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--countries="))?[12..].Split(',');
        MatchSetup match = OS.GetCmdlineUserArgs().Contains("--bases") ? MatchSetup.Bases(3, BotLevel.Medium, BotLevel.Medium) : MatchSetup.Duel(3, BotLevel.Medium, BotLevel.Medium);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map=")) is { } map) match = match with { Map = map[6..] };
        return countries == null ? match : match.With(countries);
    }

    public override void _Process(double delta)
    {
        if (_showTimes) GD.Print($"{Time.GetTicksMsec()} ms, frame {Engine.GetProcessFrames()}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
        if (_warm > 0 && --_warm == 0) GetViewport().Disable3D = false;
        if (_wait-- > 0) return;
        if (_next < 0) _battle = main.StartMatch(Setup(), open: !OS.GetCmdlineUserArgs().Contains("--fog"));
        else GetViewport().GetTexture().GetImage().SavePng($"{folder}/{_views[_next][4]}.png");
        if (++_next == _views.Length) { GetTree().Quit(); return; }
        string[] view = _views[_next];
        _battle.HideHud();
        _battle.SkipTo(int.Parse(view[0]));
        _battle.LookFrom(new Vector2(view[1].ToFloat(), view[2].ToFloat()), view[3].ToFloat(), view.Length > 5 ? view[5].ToFloat() : 0);
        _warm = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--warm=")) is { } frames ? int.Parse(frames[7..]) : 0;
        if (_warm > 0) GetViewport().Disable3D = true;
        _wait = 3 + _warm;
    }
}
