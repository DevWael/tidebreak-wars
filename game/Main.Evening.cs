using TidebreakWars.Together;

namespace TidebreakWars.Game;

// An evening with friends: each match together goes into the score of tonight. docs/evening.md
public partial class Main
{
    /// <summary>The match is over for everybody.</summary>
    private void CountTonight(Battle battle)
    {
        if (battle.Together is not { } session) return;
        if (session.FinishMatch(battle.Match, Evenings.Now)) Evenings.Keep(session.Evening!);
        KnowPeak();

        // The greatest moment is known when the whole tape has been played, beside the table.
        void KnowPeak()
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || Friends != session || _story is not { } story) return;
            if (!StoryTold()) { GetTree().CreateTimer(0.5).Timeout += KnowPeak; return; }
            Rules.MatchSetup setup = battle.Match.Setup;
            if (Evenings.PeakOf(story, side => session.Persons.FirstOrDefault(p => setup.Players[p.Player].Side == side)?.Key ?? 0) is not { } peak) return;
            session.NotePeak(setup.Seed, peak);
            if (session.Evening != null) Evenings.Keep(session.Evening);
        }
    }
}
