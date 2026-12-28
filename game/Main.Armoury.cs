using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

public partial class Main
{
    private ArmouryView? _armoury;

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
        Standins.Open();
        Battle.Player = 0;
        Match match = Match.ForTrial(null, null);
        Begin(new Battle(MatchState.Begin(match), open: true));
        AddChild(_battle);
        _battle!.AddChild(_armoury = new ArmouryView(_battle));
        return _armoury;
    }
}
