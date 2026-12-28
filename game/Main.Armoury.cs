using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

public partial class Main
{
    private ArmouryView? _armoury;
    /// <summary>The armoury, while somebody is in it. For the controller.</summary>
    internal ArmouryScreen? Armoury => _armoury != null ? _screen as ArmouryScreen : null;

    /// <summary>The armoury with its screen. Esc goes one step back, and at last to where it was opened.</summary>
    internal ArmouryScreen ShowArmoury(Action? back = null)
    {
        ArmouryView view = OpenArmoury();
        var screen = new ArmouryScreen(view);
        screen.Closed += () => { CloseArmoury(); (back ?? ShowHome)(); };
        Show(screen, screen.Back);
        return screen;
    }

    private void CloseArmoury()
    {
        _armoury = null;
        EndBattle(keeps: false);
        Standins.Close();
        Ahead.KeepOnly([]);
        TidyUp();
    }

    /// <summary>The armoury: everything there is, to look at and to try. docs/armoury.md</summary>
    internal ArmouryView OpenArmoury()
    {
        Close();
        EndBattle();
        LoadClock.Of("what the menu has begun", () => Ahead.Finish(MapFile.Armoury.Title, SeaSpeed.Normal));
        LoadClock.Of("stand-ins", Standins.Open);
        Battle.Player = 0;
        LoadClock.Of("the land", () => Landscape.Of(MapFile.Armoury.Title).Prepare());
        MatchState state = LoadClock.Of("the match", () => MatchState.Begin(Match.ForTrial(null, null)));
        Begin(LoadClock.Of("the battle", () => new Battle(state, open: true)));
        LoadClock.Of("the battle in the tree", () => AddChild(_battle));
        LoadClock.Of("the hall", () => _battle!.AddChild(_armoury = new ArmouryView(_battle)));
        return _armoury;
    }
}
