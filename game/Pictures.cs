using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: plays a match between two bots and saves a picture of each important moment, with panels.</summary>
public partial class Pictures(Main main, string folder) : Node
{
    private readonly (int Tick, string Name)[] _moments = [(500, "ebb"), (1100, "fight"), (1760, "warning"), (2300, "rising"), (3500, "flood"), (5200, "falling"), (6900, "ebb2")];
    private Battle _battle = null!;
    private int _next;
    private int _wait = 3;
    private bool _menu, _ended;

    public override void _Ready() => main.ShowStart();

    public override void _Process(double delta)
    {
        if (_wait-- > 0) return;
        _wait = 4; // each frame takes seconds without a graphics card
        if (!_menu)
        {
            _menu = true;
            Save("menu");
            _battle = main.StartMatch(BotLevel.Medium, demo: true, open: !OS.GetCmdlineUserArgs().Contains("--fog"));
            _battle.SkipTo(_moments[0].Tick);
        }
        else if (_next < _moments.Length)
        {
            string name = _moments[_next++].Name;
            Save(name);
            if (name == "ebb") _battle.SelectAll(null);
            if (name == "fight") { _battle.LookAt(new Vector2(_battle.Map.Wide, _battle.Map.High)); _battle.SelectAll(null); }
            if (name == "rising") _battle.Zoom(1.7f);
            _battle.SkipTo(_next < _moments.Length ? _moments[_next].Tick : int.MaxValue);
        }
        else if (!_ended) _ended = true;
        else { Save("result"); GetTree().Quit(); }
    }

    private void Save(string name) => GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
}
