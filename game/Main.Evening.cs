using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// An evening with friends: each match together goes into the score of tonight. docs/evening.md
public partial class Main
{
    /// <summary>The match is over for everybody.</summary>
    private void CountTonight(Battle battle)
    {
        if (battle.Together is not { Open: false } session) return; // strangers have no evening together
        if (session.FinishMatch(battle.Match, Evenings.Now)) Evenings.Keep(session.Evening!);
        // The greatest moment is known when the whole tape has been played, beside the table. Who played what stands at the table no more.
        if (_story is not { } story) return;
        DropPeak();
        FilmWork? work = _peakWork = _filmWork;
        Rules.MatchSetup setup = battle.Match.Setup;
        Person[] persons = [.. session.Persons.Where(p => p.Player >= 0 && p.Player < setup.Players.Length)];
        KnowPeak();

        void KnowPeak()
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || _peakWork != work) return;
            if (work is { Failed: false } && !work.Show.Timeline.Done) { GetTree().CreateTimer(0.5).Timeout += KnowPeak; return; }
            DropPeak();
            if (Evenings.PeakOf(story, side => persons.FirstOrDefault(p => setup.Players[p.Player].Side == side)?.Key ?? 0) is not { } peak) return;
            session.NotePeak(setup.Seed, peak);
            if (session.Evening is not { } evening) return;
            Evenings.Keep(evening);
            if (_screen is GoodbyeScreen page && page.IsBehind(evening)) ShowGoodbye(evening);
        }
    }

    private FilmWork? _peakWork;

    private void DropPeak()
    {
        if (_peakWork != _filmWork) _peakWork?.Dispose();
        _peakWork = null;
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
