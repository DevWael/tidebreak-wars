using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Missions: from the first screen to the page with the briefing, into the battle, and from its end to the next one.
public partial class Main
{
    /// <summary>Development only: --mission=nine1, with --level=Hard. It works with --skirmish, --views and --pictures.</summary>
    /// <param name="player">A computer in the place of the player.</param>
    internal static MatchSetup? WantedMission(BotLevel level, BotLevel? player = null)
    {
        string[] arguments = Godot.OS.GetCmdlineUserArgs();
        if (arguments.FirstOrDefault(a => a.StartsWith("--mission="))?[10..] is not { } name) return null;
        if (arguments.FirstOrDefault(a => a.StartsWith("--level="))?[8..] is { } said && Enum.TryParse(said, true, out BotLevel wanted)) level = wanted;
        if (MissionPlan.Find(name) is { } plan) return plan.Setup(level, plan.Players[0].Base ? player : null);
        Godot.GD.PrintErr($"There is no mission '{name}'. There are: {string.Join(", ", MissionPlan.All.Select(m => m.Id))}");
        return null;
    }

    /// <param name="mission">The id of the one to show, or null for the next that is not won.</param>
    internal MissionScreen ShowMissions(string? mission = null)
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        var screen = new MissionScreen(mission);
        screen.Closed += ShowHome;
        screen.Start += (plan, level) => LoadMatch(plan.Setup(level));
        Show(screen, ShowHome);
        Task.Run(() => Landscape.Of(screen.Chosen.Map)); // so that it starts sooner
        return screen;
    }

    private void ShowMissionResult(Battle battle)
    {
        Campaign.Keep(battle);
        var result = new ResultScreen(battle, [], []);
        if (_matchFilm != null) result.Film += () => FilmMatch(() => ShowMissionResult(battle));
        result.Again += () => LoadMatch(battle.Match.Setup);
        result.Home += ShowHome;
        result.Missions += () => ShowMissions(battle.Mission!.Id);
        result.Onward += () => ShowMissions(battle.Mission!.Next!.Id);
        Show(result);
    }
}
