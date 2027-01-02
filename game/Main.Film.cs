using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The film of a match: from the result and from the page of replays. See docs/film.md.
public partial class Main
{
    private FilmWork? _filmWork;
    private FilmShow? _film;
    internal bool Filming => _film != null;
    private (ReplayHead Head, Tape Tape)? _matchFilm; // the match whose result is on the screen

    /// <summary>The match is over: its film is worked out while the player reads the result.</summary>
    private void BeginFilm(Battle battle)
    {
        DropFilm();
        (_story, _still) = (null, null);
        _matchFilm = battle.FilmTape();
        if (_matchFilm is not { } film) return;
        var telling = new StoryWork(film.Head, film.Tape, false);
        _story = telling.Story;
        _filmWork = new FilmWork(film.Head, film.Tape, also: telling.Note);
        _telling = telling;
    }

    private void FilmMatch(Action back)
    {
        KeepStill();
        if (_matchFilm is { } film) ShowFilm(film.Head, film.Tape, false, back);
    }

    /// <summary>Shows the film of a tape, and then goes back to where it was asked for.</summary>
    private async void ShowFilm(ReplayHead head, Tape tape, bool onlyOwn, Action back)
    {
        if (_loading) return;
        _loading = true;
        var screen = new LoadingScreen(tape.Setup);
        Show(screen);
        screen.Show(0.04f);
        FilmWork? work = _filmWork;
        if (work?.Show.Tape != tape)
        {
            DropFilm();
            try { await Beside.Run(() => Landscape.Of(tape.Setup.Map)); }
            catch (Exception problem)
            {
                if (Beside.Ends) return;
                GD.PushWarning($"There is no film: {problem.Message}");
                _loading = false;
                back();
                return;
            }
            if (!await Goes()) return;
            Paint.Choose(tape.Setup);
            work = _filmWork = new FilmWork(head, tape, onlyOwn);
        }
        while (!work!.CanBegin && !work.Failed)
        {
            screen.Show(0.05f + 0.93f * work.Done);
            if (!await Goes()) { work.Dispose(); return; }
        }
        _loading = false;
        if (work.Failed)
        {
            GD.PushWarning($"There is no film: {work.Wrong}");
            DropFilm();
            back();
            return;
        }
        Begin(work, back);

        async Task<bool> Goes()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return IsInstanceValid(this) && IsInsideTree();
        }
    }

    private void Begin(FilmWork work, Action back)
    {
        _music.Set(Music.Mood.Silent);
        _film = new FilmShow(work) { Steps = FilmSteps };
        var (player, persons, kept) = (Battle.Player, Sides.Persons, Persons.Kept);
        _film.Staged += (state, projector) =>
        {
            _jumping = true; // the film stays when its battle goes
            try
            {
                if (_battle?.Replay is null || _battle.Replay == work.Show) _battle?.LeaveGround(work.Show); // also that of the match that is just over
                EndBattle();
                Battle.Player = (byte)work.Show.Head.Me;
                Persons.Take(work.Show.Head.Persons);
                Begin(new Battle(state, replay: work.Show, projector: projector));
                AddChild(_battle);
            }
            finally { _jumping = false; }
            Close();
            return _battle!;
        };
        _film.Over += () =>
        {
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Effects"), Mathf.LinearToDb(Math.Max(0.001f, Settings.Volume(2)))); // no text
            _staysTogether = Friends != null; // the others may still want one more match with him
            EndBattle();
            _staysTogether = false;
            (Battle.Player, Sides.Persons, Persons.Kept) = (player, persons, kept); // the result is shown again
            _film?.QueueFree();
            _film = null; // after the battle, so that the film can be seen once more without work
            _music.Set(Music.Mood.Menu);
            back();
        };
        AddChild(_film);
    }

    private void DropFilm()
    {
        if (_filmWork != _peakWork) _filmWork?.Dispose(); // or its tape still tells the greatest moment: Main.Evening.cs
        _comeback?.Dispose();
        _comeback = null;
        (_filmWork, _matchFilm, _telling) = (null, null, null);
    }

    internal FilmShow? Film => _film;

    /// <summary>The clock of the pictures instead of the music.</summary>
    internal bool FilmSteps { get; set; }

    /// <summary>For pictures and tests: the film of a file, with the clock of the pictures.</summary>
    internal void FilmForPictures(ReplayHead head, Tape tape, Action back) { FilmSteps = true; ShowFilm(head, tape, false, back); }
    internal FilmWork? FilmWork => _filmWork;
}
