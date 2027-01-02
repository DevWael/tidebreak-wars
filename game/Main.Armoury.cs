using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

public partial class Main
{
    private ArmouryView? _armoury;
    /// <summary>The armoury, while somebody is in it. For the controller.</summary>
    internal ArmouryScreen? Armoury => _armoury != null ? _screen as ArmouryScreen : null;

    /// <summary>From the first screen: what needs no graphics card is done beside the menu, which stays there and moves. Mostly that takes less than a second.</summary>
    internal async void EnterArmoury()
    {
        if (_loading) return;
        _loading = true;
        bool left = false;
        WaitScreen wait = null!;
        // Whoever does not want to wait goes back at once. What was begun is finished beside the menu, and is there the next time.
        wait = new WaitScreen(T("Armoury"), () => { (left, _loading) = (true, false); wait.QueueFree(); Standins.Close(); });
        _layer.AddChild(wait);
        Standins.Ask();
        try
        {
            await Beside.Run(() =>
            {
                Ahead.Finish(MapFile.Armoury.Title, SeaSpeed.Normal);
                if (!left) Parallel.Invoke(() => Landscape.Of(MapFile.Armoury.Title).Prepare(), () => Map.GetReady(MapFile.Armoury.Title, SeaSpeed.Normal));
            });
        }
        catch (Exception problem) { GD.PushWarning($"The armoury could not be prepared: {problem.Message}"); } // then it is done below
        if (left) return;
        _loading = false;
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        wait.QueueFree();
        ShowArmoury();
    }

    /// <summary>The armoury with its screen. Esc goes one step back, and at last to where it was opened.</summary>
    internal ArmouryScreen ShowArmoury(Action? back = null)
    {
        ArmouryView view = OpenArmoury();
        var screen = new ArmouryScreen(view);
        screen.Closed += () => { CloseArmoury(); (back ?? ShowHome)(); };
        Show(screen, screen.Back);
        return screen;
    }

    private async void CloseArmoury()
    {
        _armoury = null;
        _battle?.EndPhoto(); // the hour of the hall is not that of the next match
        EndBattle(keeps: false);
        Standins.Close();
        Ahead.KeepOnly([]);
        // The hall itself goes with the end of the picture. Then nothing of it is needed any more.
        for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_battle == null && !_loading) TidyUp();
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
