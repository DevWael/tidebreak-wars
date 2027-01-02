using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// Missions: from the first screen to the page with the briefing, into the battle, and from its end to the next one.
public partial class Main
{
    /// <summary>Development only: --mission=nine1, with --level=Hard. It works with --skirmish, --views and --pictures.</summary>
    /// <param name="player">A computer in the place of the player.</param>
    internal static MatchSetup? WantedMission(BotLevel level, BotLevel? player = null)
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        if (arguments.FirstOrDefault(a => a.StartsWith("--mission="))?[10..] is not { } name) return null;
        if (arguments.FirstOrDefault(a => a.StartsWith("--level="))?[8..] is { } said && Enum.TryParse(said, true, out BotLevel wanted)) level = wanted;
        if (MissionPlan.Find(name) is { } plan) return plan.Setup(level, plan.Players[0].Base ? player : null);
        GD.PrintErr($"There is no mission '{name}'. There are: {string.Join(", ", MissionPlan.All.Select(m => m.Id))}");
        return null;
    }

    /// <param name="mission">The id of the one to show, or null for the next that is not won.</param>
    internal MissionScreen ShowMissions(string? mission = null)
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        var screen = new MissionScreen(mission);
        screen.Closed += ShowHome;
        screen.Start += (plan, level) => LoadMatch(plan.Setup(plan.IsSharp ? BotLevel.Medium : level));
        Show(screen, ShowHome);
        if (mission != MissionScreen.Orders) Ahead.Want(screen.Chosen.Map, screen.Chosen.Sea);
        FieldBook.Work();
        return screen;
    }

    /// <summary>
    /// The same sharp battle from its first second, without the loading screen: the ground, the models and the sounds are still there. The last
    /// picture stays until the new match can be drawn. Nothing is saved before, because who presses this wants to be rid of it.
    /// </summary>
    internal async void Retry()
    {
        if (_loading || _battle is not { CanRetry: true } old) return;
        _loading = true;
        LoadClock.Start();
        MatchSetup setup = old.Match.Setup;
        old.Paused = true;
        try
        {
            MatchState state = await Beside.Run(() => LoadClock.Of("the match", () => MatchState.Begin(new Match(setup)))); // no text
            if (!IsInstanceValid(this) || !IsInsideTree() || _battle != old) return;
            StopTelling();
            Saves.End(old.Id); // a try that was thrown away is nothing to go on with
            EndBattle(keeps: old.Now.Winner >= 0);
            LoadClock.Of("the battle", () => Begin(new Battle(state))); // no text
            LoadClock.Of("the world of the battle", Enter); // no text
            Battle battle = _battle!;
            battle.FollowSettings();
            battle.AwaitFirstOrder(true);
            battle.Paused = true;
            Close();
            for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            LoadClock.Of("what the last match left", TidyUp); // no text; else each new try would keep 130 MB more
            if (IsInstanceValid(this) && _battle == battle && _screen == null) battle.Paused = false; // somebody may have pressed Esc by now
        }
        finally { _loading = false; }
    }

    /// <summary>For --loads=bait: how long the first loading takes, or beginning anew, until the first picture. In ms.</summary>
    internal async Task<double> TimeRetry(string? first)
    {
        if (first != null) LoadMatch(MissionPlan.Find(first)!.Setup(BotLevel.Medium)); else Retry();
        do await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); while (_loading);
        return LoadClock.Now;
    }

    private void ShowMissionResult(Battle battle)
    {
        var result = new ResultScreen(battle, [], []) { Still = _still };
        if (_matchFilm != null) result.Film += () => FilmMatch(() => ShowMissionResult(battle));
        result.Again += () => { if (_battle == battle && battle.CanRetry) Retry(); else LoadMatch(battle.Match.Setup); }; // after the film the battle is gone
        result.Home += ShowHome;
        result.Missions += () => ShowMissions(battle.Mission!.Order != null ? MissionScreen.Orders : battle.Mission!.Of ?? battle.Mission.Id);
        result.Onward += () => { ShowMissions(battle.Mission!.Onward!.Of ?? battle.Mission.Onward.Id); };
        Show(result);
    }
}
