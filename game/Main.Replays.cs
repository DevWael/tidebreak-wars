using Godot;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The page of replays, watching one, and jumping in it.
public partial class Main
{
    private bool _jumping; // the battle goes, but its replay stays
    private CancellationTokenSource? _jump;
    private string? _watched; // the file

    private ReplaysScreen ShowReplays(string? chosen = null)
    {
        var page = new ReplaysScreen(chosen);
        page.Closed += ShowHome;
        page.Page += ShowKept;
        page.Play += ShowStart;
        _kept = Kept.Replays;
        page.Watch += file => WatchReplay(page, file);
        page.Film += file => WatchReplay(page, file, true);
        page.Story += file => WatchReplay(page, file, story: true);
        Show(page, ShowHome);
        return page;
    }

    /// <summary>For development pictures.</summary>
    internal void WatchForPictures(string file) => WatchReplay(ShowReplays(file), file);

    private async void WatchReplay(ReplaysScreen page, string file, bool film = false, bool story = false, Peak? from = null)
    {
        if (_loading) return;
        _loading = true;
        ReplayShelf shelf = Replays.Shelf;
        SaveShelf saves = Saves.Shelf;
        (SaveTrouble trouble, ReplayHead? head, Tape? tape, bool goesOn) = await Beside.Run(() =>
        {
            (SaveTrouble wrong, ReplayHead? found, Tape? whole) = shelf.Open(file);
            return (wrong, found, whole, whole != null && found!.Result == ReplayResult.Left && saves.List().Any(s => s is { Trouble: SaveTrouble.None, Ended: false } && s.Head!.Match == found.Match));
        });
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (tape == null) { (_loading, _afterWatch) = (false, null); if (IsInstanceValid(page)) page.Refused(file, Replays.Say(trouble, head)); return; }
        if (story) { _loading = false; ShowStory(head!, tape, goesOn, () => { ShowHome(); ShowReplays(file); }); return; }
        if (film) { _loading = false; ShowFilm(head!, tape, goesOn, () => { ShowHome(); ShowReplays(file); }); return; }
        var show = new Showing(head!, tape, goesOn);
        show.Wanted += tick => JumpTo(show, tick);
        show.Closed += LeaveReplay;
        _watched = file;
        try
        {
            await Build(tape.Setup, () => show.Timeline.Reach(0).GetAwaiter().GetResult().State, replay: show);
            if (from != null && _battle?.Replay == show) { _battle.LookAt(new Vector2(from.X, from.Y) / 1000); JumpTo(show, Math.Max(0, from.Tick - 6 * Rules.Tide.TicksPerSecond)); }
        }
        catch (Exception problem)
        {
            GD.PushWarning($"A replay could not be shown: {problem.Message}");
            show.Dispose();
            (_loading, _afterWatch) = (false, null);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            ShowHome();
            ShowReplays(file).Refused(file, Replays.Say(SaveTrouble.Damaged));
        }
    }

    /// <summary>Shows another moment. The picture of now stays until the new one is there; a later wish takes the place of an earlier one.</summary>
    private async void JumpTo(Showing show, int tick)
    {
        if (_battle?.Replay != show) return;
        _jump?.Cancel();
        var jump = _jump = new CancellationTokenSource();
        show.Target = tick;
        try
        {
            (MatchState state, Projector projector) = await show.Timeline.Reach(tick, jump.Token);
            if (jump != _jump || !IsInstanceValid(this) || !IsInsideTree() || _battle is not { } old || old.Replay != show) return;
            _jumping = true;
            try
            {
                old.LeaveGround();
                EndBattle();
                Begin(new Battle(state, replay: show, projector: projector));
                Enter();
                _battle.GoOnAs(old); // after it has looked at its base
            }
            finally { _jumping = false; }
            show.Target = -1;
        }
        catch (OperationCanceledException) { }
        catch (BrokenSaveException problem) { GD.PushWarning($"A jump failed: {problem.Message}"); show.Target = -1; }
    }

    private void LeaveReplay()
    {
        _jump?.Cancel();
        if (_afterMoment is { } table) { LeaveMoment(table); return; }
        if (Interlocked.Exchange(ref _afterWatch, null) is { } back) { back(); return; }
        ShowHome();
        ShowReplays(_watched);
    }
}
