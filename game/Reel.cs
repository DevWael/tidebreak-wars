using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the computer plays both sides while the view follows the fighting and crews get clicks and orders, so
/// the whole sound mix can be recorded with Godot's --write-movie and measured.
/// </summary>
public partial class Reel(Main main, float seconds) : Node
{
    private Battle _battle = null!;
    private double _clock, _nextLook, _nextWord;
    private int _word;
    private static readonly string[] _crews = ["halberd", "skiff-lancer", "lamplighter", "riflemen", "engineers"];

    public override void _Ready() => _battle = main.StartMatch(BotLevel.Medium, demo: true, open: true);

    public override void _Process(double delta)
    {
        _clock += delta;
        if (_clock > seconds) { Beside.Quit(GetTree()); return; }
        if (_clock > _nextLook)
        {
            _nextLook = _clock + 8;
            Vector3 place = _battle.LastAlert;
            _battle.LookAt(new Vector2(place.X, place.Z));
        }
        if (_clock < _nextWord) return;
        _nextWord = _clock + 7;
        string[] actions = ["select", "move", "attack", "ability", "retreat"];
        _battle.Sounds.Voices.Answer(Catalogue.Standard[Catalogue.Standard.Find(_crews[_word % _crews.Length])], actions[_word / _crews.Length % actions.Length]);
        _battle.Sounds.Play(_word % 2 == 0 ? "select" : "order");
        _word++;
    }
}
