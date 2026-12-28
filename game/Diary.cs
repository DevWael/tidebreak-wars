using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: a whole match as the player sees it, a picture for each half minute with all panels, for eyes that look for
/// what is ugly, confusing or not logical. A computer plays in the place of the player. See docs/hunt.md.
///   --diary=FOLDER [--every=30] [--minutes=40] [--teams=1v3] and the options of tools/look.sh: --map=NAME, --bases, --survival
/// </summary>
public partial class Diary(Main main, string folder) : Node
{
    private static string? Said(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private readonly int _every = int.Parse(Said("every") ?? "30"), _most = int.Parse(Said("minutes") ?? "40") * 60;
    private Battle _battle = null!;
    private int _shown, _wait = 3;
    private bool _looks;

    public override void _Ready() => _battle = main.StartMatch(BotLevel.Hard, demo: true, bases: true);

    public override void _Process(double delta)
    {
        if (_wait-- > 0) return;
        _wait = 3;
        World world = _battle.Match.World;
        int second = world.Tick / Tide.TicksPerSecond;
        if (_looks)
        {
            GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/{second / 60:00}-{second % 60:00}{(_battle.Match.Winner >= 0 ? "-end" : "")}.jpg", 0.85f);
            _looks = false;
            _shown++;
            if (_battle.Match.Winner >= 0 || second >= _most) { Beside.Quit(GetTree()); return; }
        }
        _battle.SkipTo((second / _every + 1) * _every * Tide.TicksPerSecond);
        // In turn: the last alert, the own fighters, and home.
        int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player)];
        int[] fights = [.. own.Where(i => world.Aim[i] >= 0 && world.Kind[i] != Mover.Fixed)];
        int[] home = [.. own.Where(i => world.TypeOf(i).IsBuilding)];
        int at = _shown % 3 != 2 && fights.Length > 0 ? fights[_shown % fights.Length] : home.Length > 0 ? home[_shown * 7 % home.Length] : own.Length > 0 ? own[0] : -1;
        if (at >= 0) _battle.LookAt(new Vector2(world.X[at], world.Y[at]) / 1000);
        if (_shown % 4 == 1) _battle.SelectAll(null);
        _looks = true;
    }
}
