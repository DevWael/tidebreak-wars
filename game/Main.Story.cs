using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The page of the story of a match: from its table and from the page of replays. See docs/story.md.
public partial class Main
{
    private Comeback? _comeback; // whoever looks at the story may want to play on from a moment of it
    private StoryWork? _telling; // of the match whose film is worked out: see BeginFilm

    /// <summary>The story of the match on the screen as soon as all of it is known.</summary>
    internal Saga? SagaNow()
    {
        if (_telling is not { } telling || _filmWork is not { } work) return null;
        telling.Finish(work.Show.Timeline.Done);
        return telling.Saga;
    }

    /// <param name="back">Where one comes from.</param>
    /// <param name="from">Seconds of the story.</param>
    /// <param name="stands">It does not run on from there by itself.</param>
    private void ShowStory(Action back, double from = 0, bool stands = false)
    {
        if (SagaNow() is not { } saga || _telling is not { } telling) { back(); return; } // a film that failed takes the story with it
        KeepStill();
        var page = new StoryPage(telling, saga, IsInstanceValid(_battle) && _battle is { Ending: not null, Replay: null }) { From = from, Stands = stands, Still = _matchFilm != null ? _still : null };
        page.Closed += Leave;
        page.Film += () => { Rest(); if (_filmWork is { } work) ShowFilm(work.Show.Head, work.Show.Tape, work.Show.OnlyOwn, () => ShowStory(back, page.Seconds, true)); };
        page.Watch += (tick, place) => { Rest(); WatchFrom(tick, place, () => ShowStory(back, saga.Clock.SecondsAt(tick), true)); };
        // Only where one person played against computers, and nothing else hangs on how it ended. And not as long as friends sit with him who have watched: the new match would throw them out.
        MatchSetup setup = telling.Tape.Setup;
        if (Friends == null && !telling.OnlyOwn && setup.Mission == null && setup.War == 0 && setup.Players.Where(p => p.Computer == null).Count() == 1 && setup.Players[telling.Head.Me].Computer == null)
        {
            _comeback ??= new Comeback(telling.Tape, setup.Players[telling.Head.Me].Side, also: Newcomer.Visit);
            _comeback.Rests = false;
            page.Comeback = _comeback;
            page.PlayFrom += (tick, place) => PlayFrom(telling, tick, place);
        }
        Show(page, Leave);

        void Rest() { if (_comeback is { } work) work.Rests = true; }
        void Leave() { _comeback?.Dispose(); _comeback = null; back(); }
    }

    /// <summary>The match goes on from a moment of it, and this time the player may do better. It is another match from there on, and counts nowhere.</summary>
    private async void PlayFrom(StoryWork telling, int tick, Vector2 place)
    {
        if (_loading || _comeback is not { } comeback || tick > comeback.Proven) return;
        _loading = true;
        _comeback = null; // the last battle takes the rest of the film with it, and this is still needed
        Tape tape = telling.Tape;
        var chronicle = tape.Chronicle.Until(tick);
        // The ships that he had seen go down lie there again. The list goes with the last battle, so it is taken before.
        int side = tape.Setup.Players[telling.Head.Me].Side;
        Sunk[] sunken = [.. (_filmWork?.Show.Sunken.Until(tick) ?? []).Where(s => (s.Known >> side & 1) != 0)];
        try { await Build(tape.Setup, () => comeback.At(tick), chronicle: chronicle, whatIf: (telling.Head.Me, place, sunken)); }
        catch (Exception problem)
        {
            if (Beside.Ends) return;
            GD.PushWarning($"Nobody can play on from there: {problem.Message}");
            _loading = false;
            if (IsInstanceValid(this) && IsInsideTree()) ShowHome();
        }
        finally { comeback.Dispose(); }
    }

    /// <summary>The story of a file of the page of replays: its tape is played once behind a loading screen.</summary>
    private async void ShowStory(ReplayHead head, Tape tape, bool onlyOwn, Action back)
    {
        if (_loading) return;
        _loading = true;
        var screen = new LoadingScreen(tape.Setup);
        Show(screen);
        screen.Show(0.04f);
        DropFilm();
        byte player = Battle.Player;
        try { await Beside.Run(() => _ = Landscape.Of(tape.Setup.Map).Mini); }
        catch (Exception problem)
        {
            if (Beside.Ends) return;
            GD.PushWarning($"There is no story: {problem.Message}");
            (_loading, _telling) = (false, null);
            back();
            return;
        }
        if (!await Goes()) return;
        Battle.Player = (byte)head.Me;
        Paint.Choose(tape.Setup);
        var telling = new StoryWork(head, tape, onlyOwn);
        FilmWork work = _filmWork = new FilmWork(head, tape, onlyOwn, telling.Note);
        _telling = telling;
        while (SagaNow() == null)
        {
            if (work.Show.Timeline is { Done: true, Reached: <= 0 } || telling.Failed) break; // nothing of it can be played
            screen.Show(0.05f + 0.93f * Math.Max(0, work.Show.Timeline.Reached) / Math.Max(1, tape.Ticks));
            if (!await Goes()) return;
        }
        _loading = false;
        if (SagaNow() == null) Leave(); else ShowStory(Leave);

        void Leave() { DropFilm(); Battle.Player = player; back(); }

        async Task<bool> Goes()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return IsInstanceValid(this) && IsInsideTree();
        }
    }
}
