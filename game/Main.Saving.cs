using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// When a match is saved and loaded, and what the player hears of it. How it is done stands in Battle.Saving.cs and Saves.cs.
public partial class Main
{
    /// <summary>How long closing the game waits for a save before it asks, in ms, and then again each time. A busy computer needed five seconds.</summary>
    internal static int AsksAfter { get; set; } = 20_000;
    /// <summary>For the self-test: stands for a disk that takes its time. A save is only done when this is.</summary>
    internal static Task SlowDisk { get; set; } = Task.CompletedTask;
    private static readonly string Broken = N("Saving failed. Your older saves are safe.");

    private readonly List<Task> _saving = [];
    private double _sinceSave;
    private bool _closing;
    /// <summary>For the self-test: what happens in place of closing the game.</summary>
    internal static Action? InsteadOfQuit { get; set; }
    /// <summary>How long the last save held up the main thread in all, in ms.</summary>
    public (double Work, double Took) SaveCost { get; private set; }

    /// <summary>Saves the running match while it goes on.</summary>
    /// <param name="spare">A file that may not make room for it.</param>
    /// <returns>A sentence about what went wrong, or null.</returns>
    private async Task<string?> SaveMatch(Battle battle, SaveKind kind, string name = "", string? spare = null)
    {
        if (!battle.CanSave) return T("This match cannot be saved.");
        var done = new TaskCompletionSource();
        _saving.Add(done.Task);
        try
        {
            Task<SavedMoment?> capture = battle.Capture();
            Task<byte[]> drawing = battle.TakePicture();
            if (await capture is not { } moment) return kind == SaveKind.Auto ? null : T("The match is over, so it was not saved.");
            byte[] picture = await drawing;
            WorkClock clock = WorkClock.Start();
            Task<string?> writing = Saves.Write(moment.Head with { Kind = kind, Name = name }, picture, moment.Match, moment.Screen, () => battle.IsOver, spare);
            SaveCost = (battle.SaveCost.Work + battle.PictureCost.Work + clock.Work, battle.SaveCost.Took + battle.PictureCost.Took + clock.Took);
            return await writing;
        }
        catch (Exception problem) { GD.PushError($"A save failed: {problem}"); return Broken; }
        finally { _saving.Remove(done.Task); done.SetResult(); }
    }

    /// <summary>Until every save that was asked for is on the disk.</summary>
    private async Task Saved()
    {
        while (_saving.Count > 0) await Task.WhenAll([.. _saving]);
        await Saves.Written;
        await Replays.Written;
        await SlowDisk;
    }

    private void CountToSave(double delta)
    {
        if (_battle is not { Paused: false, Frozen: false, CanSave: true } battle || _loading || !Settings.Has(Habit.AutoSave)) return;
        if ((_sinceSave += delta) < Saves.Every) return;
        _sinceSave = 0;
        SaveAndTell(battle, SaveKind.Auto, null);
    }

    private string? _wrong; // what the player has heard last about a save

    private async void SaveAndTell(Battle battle, SaveKind kind, string? well)
    {
        string? wrong = await SaveMatch(battle, kind);
        // A full disk stays full. Who did not ask for the save hears it once, and again only when it had worked in between.
        bool news = kind != SaveKind.Auto || wrong != _wrong;
        if (_battle != battle || !IsInstanceValid(battle)) return; // nobody would hear it: the next match says it again
        _wrong = wrong;
        if (news && (wrong ?? well) is { } text) battle.Tell(Shown(text), wrong != null);
    }

    /// <summary>A small file, like the settings or the missions he has won, could not be written. He hears it once.</summary>
    private void TellOfFiles()
    {
        if (_loading || Filming || !KeptFile.ToTell) return;
        string text = T("Saving failed. Settings and won missions may be lost.");
        if (_battle is { Paused: false } battle && _screen == null) battle.Tell(text, true); else Tell(text);
    }

    private void SaveOrLoadQuickly(Act act)
    {
        if (_battle is not { } battle || _loading) return;
        if (act == Act.QuickLoad && (battle.Together ?? battle.Race) != null) battle.Tell(T("Not in a match together"), true);
        else if (act == Act.QuickLoad) LoadQuickly(battle);
        else if (battle.CanSave) SaveAndTell(battle, SaveKind.Quick, T("Saved"));
        else battle.Tell(T("This match cannot be saved"), true);
    }

    private async void LoadQuickly(Battle battle)
    {
        _loading = true;
        bool paused = battle.Paused;
        battle.Paused = true;
        await Saved(); // the quick save may be just on its way to the disk
        _loading = false;
        if (!IsInsideTree() || _battle != battle) return;
        battle.Paused = paused;
        if (Saves.Shelf.QuickSave() is { } entry) LoadSaved(entry.File, sentence => battle.Tell(Shown(sentence), true));
        else battle.Tell(T("No quick save yet"), true);
    }

    /// <summary>
    /// Loads a match. The one that runs waits meanwhile, and it only ends when the other is whole and it is saved itself.
    /// </summary>
    /// <param name="fail">Gets the sentence when it cannot be loaded. Then everything is as before.</param>
    /// <param name="friends">It goes on with those who were in it: Main.Together.Saved.cs.</param>
    private async void LoadSaved(string file, Action<string> fail, bool friends = false)
    {
        if (_loading) return;
        _loading = true;
        Battle? running = _battle;
        bool paused = running?.Paused ?? false;
        if (running != null) running.Paused = true;
        var wait = new WaitScreen(T("Opening the saved match"));
        _layer.AddChild(wait);
        string? wrong;
        MatchState? state = null;
        SavedBattle? saved = null;
        try
        {
            await Saved();
            SaveShelf shelf = Saves.Shelf;
            (string? id, int reached) = (running?.Id, running?.Now.Tick ?? 0);
            (wrong, state, saved) = await Beside.Run(() => Saves.Open(shelf, file, id, reached));
        }
        catch (Exception problem) { GD.PushError($"A save could not be loaded: {problem}"); wrong = Saves.Shelf.Say(SaveTrouble.Damaged); }
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        wait.QueueFree();
        bool stays = wrong != null || !await SaveBeforeTheEnd(file);
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (stays)
        {
            _loading = false;
            if (running != null && _battle == running) running.Paused = paused;
            if (wrong != null) fail(wrong);
            return;
        }
        if (friends) { await GoOnTogether(state!, saved!, sentence => { ShowHome(); ShowSaves().Refused(file, sentence); }); return; }
        try { await Build(state!.Match.Setup, () => state, saved); }
        catch (Exception problem)
        {
            // Without this the loading screen would stay for ever.
            GD.PushError($"A loaded match could not be shown: {problem}");
            _loading = false;
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            ShowHome();
            ShowSaves().Refused(file, Saves.Shelf.Say(SaveTrouble.Damaged));
        }
    }

    /// <summary>For --loads: plays the running match to this tick, saves it, goes to the first screen and loads it. With -1 it only loads the newest save. Also tells how long the file took.</summary>
    internal async Task<(double All, double Longest, double File)> TimeLoadingSave(int tick)
    {
        if (tick >= 0)
        {
            _battle!.SkipTo(tick);
            for (int n = 0; n < 5; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (await SaveMatch(_battle, SaveKind.Quick) is { } wrong) GD.PrintErr(wrong);
            await Saved();
            ShowHome();
            for (int n = 0; n < 30; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        string file = Saves.Shelf.Newest()!.File;
        long from = System.Diagnostics.Stopwatch.GetTimestamp();
        LoadClock.Start();
        LoadSaved(file, sentence => GD.PrintErr(sentence));
        (double world, double longest) = await UntilLoaded();
        double all = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        return (all, longest, all - world);
    }

    /// <summary>Saves the running match, because it is about to end. When that fails the player is asked. Tells whether to go on.</summary>
    /// <param name="next">The file that is loaded then. It stays: who leaves the loaded match at once has lost nothing.</param>
    private async Task<bool> SaveBeforeTheEnd(string? next = null)
    {
        if (_battle is not { } battle) return true;
        battle.Paused = true;
        string? wrong = null;
        if (battle.WorthSaving || _saving.Count > 0)
        {
            var wait = new WaitScreen(T("Saving the match"));
            _layer.AddChild(wait);
            if (battle.WorthSaving) wrong = await SaveMatch(battle, SaveKind.Auto, spare: next);
            await Saved();
            if (!IsInstanceValid(this) || !IsInsideTree()) return false;
            wait.QueueFree();
            if (_battle == battle) KeepWaves(battle);
        }
        return wrong == null || await AskToLose(wrong);
    }

    private async Task<bool> AskToLose(string wrong)
    {
        var question = new UnsavedQuestion(wrong);
        _layer.AddChild(question);
        bool goesOn = await question.Answer;
        if (IsInstanceValid(question)) question.QueueFree();
        return goesOn;
    }

    private async void LeaveMatch()
    {
        if (_loading || Monkey.Stays) return;
        _loading = true;
        bool goes = await SaveBeforeTheEnd();
        _loading = false;
        if (goes && IsInstanceValid(this) && IsInsideTree()) ShowHome();
    }

    private TaskCompletionSource? _hurry; // while closing waits for a save: he has wished again to close
    private StillSaving? _asks;

    /// <summary>Waits until everything is on the disk. When that takes long, or he wishes again to close, it asks. False: he would rather lose it.</summary>
    private async Task<bool> IsKept(Task all)
    {
        while (!all.IsCompleted)
        {
            _hurry = new TaskCompletionSource();
            await Task.WhenAny(all, _hurry.Task, Task.Delay(AsksAfter));
            if (all.IsCompleted || !IsInstanceValid(this) || !IsInsideTree()) break;
            _layer.AddChild(_asks = new StillSaving());
            // It may be done while he still reads.
            bool closes = await Task.WhenAny(all, _asks.Closes) != all && _asks.Closes.Result;
            if (IsInstanceValid(_asks)) _asks.QueueFree();
            _asks = null;
            if (closes) return false;
        }
        _hurry = null;
        await all; // so that a fault is told
        return true;
    }

    /// <summary>Saves what runs and closes the game. When he wishes it again while it waits, it asks, and the third time it closes at once: the older saves are whole.</summary>
    private async void CloseGame()
    {
        if (_closing && _asks == null && _hurry is { } hurry) { hurry.TrySetResult(); return; }
        Action? menu = _afterPhoto; // from which the photo mode was opened
        EndPhoto(false); // the match has to be there to be saved
        DoTheRest();
        bool again = _closing, stays = false;
        _closing = true;
        WaitScreen? wait = null;
        try
        {
            if (again) return;
            // Also while another match is being opened: this one is only saved when that is whole. A save that is on its way is enough.
            Battle? before = _battle;
            bool paused = before?.Paused ?? false;
            Replays.Keep(before);
            Task<string?> save = _battle is { WorthSaving: true } battle && (!_loading || _saving.Count == 0) ? SaveMatch(battle, SaveKind.Auto) : Task.FromResult<string?>(null);
            if (_battle is { } running) running.Paused = true;
            if (!save.IsCompleted || _saving.Count > 0 || !PhotoFilm.Kept.IsCompleted) _layer.AddChild(wait = new WaitScreen(T("Saving the match")));
            if (!await IsKept(Both())) return; // he does not want to wait

            // When it cannot be saved the player decides, as in all other places. A second wish to close does not ask.
            if (save.IsCompletedSuccessfully && save.Result is { } wrong && IsInstanceValid(this) && IsInsideTree())
            {
                wait?.QueueFree();
                stays = !await AskToLose(wrong) && IsInstanceValid(this) && IsInsideTree();
                if (stays && before != null && _battle == before) { before.Paused = paused; menu?.Invoke(); }
            }

            async Task Both() { await save; await Saved(); await PhotoFilm.Kept; if (before != null && _battle == before) KeepWaves(before); }
        }
        catch (Exception problem) { GD.PushError($"{problem}"); }
        finally
        {
            if (stays) _closing = false;
            else if (InsteadOfQuit is { } instead) { _closing = false; instead(); }
            else if (IsInstanceValid(this) && IsInsideTree()) Beside.Quit(GetTree());
        }
    }

    /// <summary>All saved matches. In a match it is also the place to save it with a name.</summary>
    /// <param name="naming">The player wants to save, so he can write the name at once.</param>
    private SavesScreen ShowSaves(bool naming = false)
    {
        Battle? battle = _battle;
        Action back = battle != null ? ShowPause : ShowHome;
        var saves = new SavesScreen(battle, naming);
        saves.Closed += back;
        saves.Page += ShowKept;
        saves.Play += ShowStart;
        if (battle == null) _kept = Kept.Saves;
        saves.Load += file => LoadSaved(file, sentence => { if (IsInstanceValid(saves)) saves.Refused(file, sentence); });
        saves.Together += file => LoadSaved(file, sentence => { if (IsInstanceValid(saves)) saves.Refused(file, sentence); }, true);
        saves.Save += name => SaveNamed(saves, battle!, name);
        Show(saves, back);
        return saves;
    }

    private async void SaveNamed(SavesScreen page, Battle battle, string name)
    {
        if (_loading) return;
        _loading = true;
        var wait = new WaitScreen(T("Saving the match"));
        _layer.AddChild(wait);
        string? wrong = await SaveMatch(battle, SaveKind.Named, name);
        _loading = false;
        if (IsInstanceValid(wait)) wait.QueueFree();
        if (IsInstanceValid(page) && page.IsInsideTree()) page.WasSaved(name, wrong);
    }

    /// <summary>The first screen: goes on with the newest match. When that cannot be loaded the list shows why, and the others.</summary>
    private void Continue(string file) => LoadSaved(file, sentence => ShowSaves().Refused(file, sentence));
}

/// <summary>Lies over everything for the moment that a save takes, so that nobody clicks into it. Its words only come when it takes longer than a blink.</summary>
public sealed partial class WaitScreen(string text, Action? back = null) : Control
{
    private double _clock;
    private Control _box = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_box = centre);
        HBoxContainer row = Menu.Row(Menu.Panel(centre, sides: 34, above: 24), 18);
        row.AddChild(new Spinner { CustomMinimumSize = new Vector2(44, 44) });
        Menu.Heading(row, text, 28);
        if (back != null) Menu.Key(row, T("Back"), back, 170, 50, size: 22, icon: "back");
        _box.Visible = false;
    }

    public override void _Process(double delta) => _box.Visible = (_clock += delta) > 0.15;

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey) GetViewport().SetInputAsHandled();
        if (input.IsActionPressed("ui_cancel")) { GetViewport().SetInputAsHandled(); back?.Invoke(); }
    }
}

/// <summary>The running match could not be saved, and it is about to end.</summary>
public sealed partial class UnsavedQuestion(string wrong) : Control
{
    private readonly TaskCompletionSource<bool> _answer = new();
    /// <summary>Whether to go on without a save.</summary>
    public Task<bool> Answer => _answer.Task;

    public override void _Ready()
    {
        (Theme, MouseFilter) = (Menu.Theme, MouseFilterEnum.Stop);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_, VBoxContainer body) = Menu.Question(this, T("This match is not saved"), 820, () => Say(false));
        Menu.Words(body, Shown(wrong) + "\n" + T("If you go on, this match is lost."), 21, wrap: 740);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Go on without it"), () => Say(true), 330, 58, Menu.Kind.Danger, 24).Name = "Unsaved"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Back to the match"), () => Say(false), 330, 58, Menu.Kind.Main, 24, "back");
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey) return;
        GetViewport().SetInputAsHandled();
        if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) Say(false);
    }

    public override void _ExitTree() => Say(false);
    private void Say(bool goesOn) => _answer.TrySetResult(goesOn);
}
