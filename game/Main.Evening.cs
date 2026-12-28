using TidebreakWars.Saves;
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

    /// <summary>Somebody goes home: who has won the evening, and its greatest moment.</summary>
    private async void ShowGoodbye(Evening evening)
    {
        Evenings.Keep(evening);
        EndBattle();
        _music.Set(Music.Mood.Menu);
        ReplayShelf shelf = Replays.Shelf;
        Played? great = evening.Greatest;
        // The replay of its match is the one of the same coast and the same length.
        ReplayEntry? tape = great == null ? null : await Beside.Run(() => shelf.List().FirstOrDefault(r => r is { Trouble: SaveTrouble.None, Head: { } head } && NewCoast.OwnCoast.Card(head.Map) == great.Map && head.Ticks / Rules.Tide.TicksPerSecond == great.Seconds));
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        var page = new GoodbyeScreen(evening, Identity.Passport.Print, tape != null);
        page.Closed += ShowHome;
        page.Watched += game => WatchAgain(evening, tape!.File, game.Peak!);
        Show(page, ShowHome);
    }

    /// <summary>The greatest moment, from its replay, a little before it. Back from there is the goodbye.</summary>
    private void WatchAgain(Evening evening, string file, Peak peak)
    {
        _afterWatch = () => ShowGoodbye(evening);
        WatchReplay(ShowReplays(file), file, from: peak);
    }

    private Action? _afterWatch;
}
