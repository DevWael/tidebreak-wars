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
            _battle.SkipTo(_battle.Match.Survival == null ? _moments[0].Tick : 100);
        }
        else if (_battle.Match.Survival is { } waves) ShowWaves(waves);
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
        else { Save("result"); Beside.Quit(GetTree()); }
    }

    // With --survival, and --wave=9 for another one: the break before a wave, and three moments of its fight for the base.
    private readonly int _wave = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--wave=")) is { } wave ? wave[7..].ToInt() : 7;
    private int _seen;
    private bool _looks;

    private void ShowWaves(Survival waves)
    {
        World world = _battle.Match.World;
        if (_battle.Now.Winner >= 0 || _seen > 3) { Save("end"); Beside.Quit(GetTree()); return; }
        if (_looks) { Save(_seen == 0 ? "break" : $"wave-{_seen}"); _seen++; _looks = false; _battle.SkipTo(world.Tick + 240); return; }
        bool Ready() => waves.Wave >= _wave && (_seen == 0 ? !waves.Fights && waves.Groups.Count > 0 : waves.Fights && Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && _battle.Match.IsRaider(world.Player[i]) && world.Aim[i] >= 0) >= 8);
        while (!Ready() && _battle.Match.Winner < 0) _battle.SkipTo(world.Tick + 100); // a frame takes seconds here, so none is drawn on the way
        if (_battle.Match.Winner >= 0) return;
        // Where they shoot at the base, or at home.
        int home = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsCore);
        int first = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && _battle.Match.IsRaider(world.Player[i]) && world.Aim[i] >= 0 && world.TypeOf(i).Mover != Mover.Air).OrderBy(i => world.DistanceBetween(i, home)).DefaultIfEmpty(home).First();
        if (_seen == 0) first = home;
        _battle.LookAt(new Vector2(world.X[first], world.Y[first]) / 1000);
        _looks = true;
    }

    private void Save(string name) => GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
}
