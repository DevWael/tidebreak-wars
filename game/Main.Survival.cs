using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival has two ends: the victory after the last wave that counts, and the real one of who goes on.
public partial class Main
{
    /// <summary>The record gets the match when the goal is reached, and again at its end: the later one takes the place of the first.</summary>
    private static (Best[] News, Medal[] Medals) KeepRecord(Battle battle)
    {
        // Together with others it counts in no record, only as the best of all together.
        if (battle.Together != null) { SharedBest.Keep(battle.Match); return ([], []); }
        if (battle.Match.IsShared) return ([], []); // a save of such a match, played on alone
        (Best[] news, Medal[] medals) = Records.Save(battle);
        battle.Saved = (news.Length > 0 ? news : battle.Saved?.News ?? [], [.. (battle.Saved?.Medals ?? []).Union(medals)]);
        return battle.Saved.Value;
    }

    /// <summary>Who leaves after the goal has won, with all waves up to now. The battle stands still when this is called.</summary>
    private static void KeepWaves(Battle battle) { if (battle.Paused && battle.Match is { Winner: < 0, Survival.Won: true }) KeepRecord(battle); }

    /// <summary>The goal is reached. The player goes on, or takes the victory.</summary>
    private void ShowGoal()
    {
        Battle battle = _battle!;
        battle.Paused = true;
        var screen = new GoalScreen();
        screen.GoOn += () => { Resume(); battle.GoOnSurviving(); };
        screen.End += () => { Resume(); battle.EndSurvival(); };
        Show(screen, () => { Resume(); battle.GoOnSurviving(); });
    }
}
