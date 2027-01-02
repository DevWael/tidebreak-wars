using System.Diagnostics;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=saves: quick save and quick load, saves with a name, saves by itself, broken ones, and going on from the first screen.
public partial class SelfTest
{
    /// <summary>The small files of the player are never half written, and one that cannot be read is not thrown away.</summary>
    private void CheckKeptFiles()
    {
        const string path = "user://kept-test.cfg";
        string whole = ProjectSettings.GlobalizePath(path);
        ConfigFile With(int number) { var file = new ConfigFile(); file.SetValue("one", "number", number); file.SetValue("one", "name", "جزيرة \"x\""); return file; }
        int Number() { var file = new ConfigFile(); return file.LoadWhole(path) && file.GetValue("one", "name", "").AsString() == "جزيرة \"x\"" ? file.GetValue("one", "number", 0).AsInt32() : -1; }
        bool written = With(7).SaveWhole(path) && Number() == 7 && With(8).SaveWhole(path) && Number() == 8;
        KeptFile.Fails = true;
        bool stays = !With(9).SaveWhole(path) && Number() == 8;
        KeptFile.Fails = false;
        stays &= Directory.GetFiles(Path.GetDirectoryName(whole)!, "kept-test.cfg*").All(name => name == whole); // ".*" would find the file itself too
        const string torn = "[one\nnumber=";
        File.WriteAllText(whole, torn);
        int errors = _errors.Seen.Length;
        bool aside = Number() == -1 && File.Exists(whole + ".old") && File.ReadAllText(whole + ".old") == torn;
        _errors.Forget(errors); // the engine complains about the torn file, and it should
        File.Delete(whole); File.Delete(whole + ".old");
        // What he has earned is kept twice. The disk changes a number, and a letter of the sum itself too.
        bool twice = With(4).SaveWhole(path, true) && Number() == 4;
        string earned = File.ReadAllText(whole);
        foreach (string damaged in new[] { earned.Replace("number=4", "number=1"), earned.Replace("number=4", "number=1").Replace("; sum", "; sxm"), earned.Replace("number=4", "number=1").Replace("; sum", ": sum") })
        {
            File.WriteAllText(whole, damaged);
            twice &= damaged != earned && Number() == 4;
        }
        foreach (string left in new[] { "", ".old", ".copy" }) File.Delete(whole + left);
        Check("what the player has earned comes from the second file when the first one was changed, its sum too", twice);
        Check("a small file is written whole or not at all, and one that cannot be read is kept", written && stays && aside, $"{written} {stays} {aside}");
    }

    private async Task CheckSaves()
    {
        CheckKeptFiles();
        string[] forgotten = Battle.Forgotten();
        Check("everything the battle screen remembers is saved, or Battle.NotKept says why not", forgotten.Length == 0, string.Join("\n     ", forgotten));
        Combo[] keys = [.. Enum.GetValues<Act>().SelectMany(a => new[] { Keys.Get(a), Keys.Get(a, 1) }).Where(k => k.Code != Key.None)];
        Check("no key does two things", keys.Distinct().Count() == keys.Length, string.Join(", ", keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key)));
        var file = new ConfigFile();
        file.SetValue("keys", "Stop", "S F5"); // from a version that knew no quick save
        Keys.Read(file);
        Check("a key that the player had given away before there were quick saves stays with its old use", Keys.Find(Key.F5) == Act.Stop && Keys.Get(Act.QuickSave, 1) == default && Keys.Find(new Combo(Key.S, Ctrl: true)) == Act.QuickSave);
        Keys.Reset();
        SampleRecord.Use();
        SampleSaves.Use(0);
        Battle.StillForTests = true; // to compare what was saved with what is loaded
        var said = new List<string>();
        await Press("Easy");
        await PressRule("Vents only");
        await Press("START");
        Battle battle = await Begun();
        battle.Announced += (text, _) => said.Add(text);

        // ---- Quick save and quick load ----

        await Tap(Key.O, ctrl: true);
        await Until(() => said.Count > 0, 60);
        Check("without a quick save the key says so, and the match goes on", said.Any(s => s.StartsWith("No quick save yet")) && !battle.Paused && Running() == battle, string.Join("; ", said));
        await Tap(Key.Q);
        await Tap(Key.Key1, ctrl: true);
        battle.SelectAll(Mover.Ship);
        await Tap(Key.Key0, ctrl: true);
        await Tap(Key.Key1);
        battle.LookAt(Flat(battle.VentPlace(1).Lerp(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)), 0.2f)));
        await Frames(8);
        Vector2 vent = battle.Camera.UnprojectPosition(battle.VentPlace(1));
        await Click(vent, MouseButton.Right);
        await Click(vent + new Vector2(80, 40), MouseButton.Right, shift: true);
        await Click(vent + new Vector2(-80, 60), MouseButton.Right, shift: true);
        await Tap(Key.Z, ctrl: true); // the last order waits in the plan
        await Click(vent + new Vector2(0, 90), MouseButton.Right);
        await Tap(Key.Kp6);
        await Tap(Key.Kp8);
        await Tap(Key.K, ctrl: true);
        await Tap(Key.Period);
        await Until(() => battle.Now.Tick > 60 && Math.Abs(battle.Camera.Position.DistanceTo(battle.Focus) - battle.WantedZoom * 1.232f) < 0.01f, 300);
        Check("each part of the memory is filled from the battle", battle.Unfilled() is { Length: 0 }, string.Join(", ", battle.Unfilled()));
        said.Clear();
        await Tap(Key.S, ctrl: true);
        await Done(() => said.Count > 0);
        Check("Ctrl and S save, and a message says so", said.Any(s => s == "Saved") && Saves.Shelf.QuickSave() is { Trouble: SaveTrouble.None }, string.Join("; ", said));
        await CheckCost("a save holds up the main thread for less than 50 ms", battle);
        SaveEntry quick = Saves.Shelf.QuickSave()!;
        bool drawn = SavePicture.Read(quick.Picture) is { } shot && shot.GetWidth() == SavePicture.Wide && quick.Picture.Length < 40_000;
        Check("it has a small picture", drawn, $"{quick.Picture.Length} bytes");
        int tick = quick.Head!.Tick, later = tick + 500;
        byte[] whole = File.ReadAllBytes(Path.Combine(SampleSaves.Folder, quick.File));
        BattleMemory before = Saves.Open(Saves.Shelf, quick.File, null, 0).Saved!.Memory;
        await Until(() => battle.Now.Tick > tick + 80, 600);
        battle.SkipTo(later);
        ulong print = battle.Match.Fingerprint();
        string id = battle.Id;
        await Frames(3);
        await Tap(Key.S, ctrl: true); // one that is still on its way when the other keys come
        await Tap(Key.F9);
        Battle old = battle;
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        Check("a quick load waits for a quick save that is still being written", battle.Now.Tick > later, $"{battle.Now.Tick}");
        // Back to the first one, through the page.
        File.WriteAllBytes(Path.Combine(SampleSaves.Folder, "match-first.tidesave"), whole);
        HideWorld(battle);
        await Frames(3);

        Check("the loaded match can be compared before it goes on", battle.Frozen && !battle.Paused);
        await Tap(Key.Escape);
        await Press("Load");
        Find<SavesScreen>(main).Single().Choose(Array.FindIndex(Saves.Shelf.List(), s => s.File == "match-first.tidesave"));
        await Frames(2);
        old = battle;
        await Press("Load");
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        said.Clear();
        battle.Announced += (text, _) => said.Add(text);
        BattleMemory after = battle.Remember();
        (after.Time, after.Zoom, after.Focus, after.LetGo) = (before.Time, Math.Abs(after.Zoom - before.Zoom) < 0.1f ? before.Zoom : after.Zoom, after.Focus.DistanceTo(before.Focus) < 0.1f ? before.Focus : after.Focus, before.LetGo);
        // The clock of the narrator is one of the player too: it goes on while the match stands still. What he has said stays the same.
        after.Narrator = Things.Read<TidebreakWars.Commanders.NarratorMemory>(Things.Write(after.Narrator));
        if (after.Narrator.Clock >= before.Narrator.Clock && after.Narrator.Clock < before.Narrator.Clock + 10) after.Narrator.Clock = before.Narrator.Clock;
        Check("camera, groups, selection, way points, plan, speed and news are back", Things.Difference(before, after) == null && battle.Now.Tick == tick, $"{Things.Difference(before, after)}, tick {battle.Now.Tick} and {tick}");
        Check("so they are on the screen", battle.GroupMembers(1)?.Length == 21 && battle.GroupMembers(0)?.Length > 0 && battle.Selected.Count == 21 && battle.Planning && battle.Book.Of(battle.Selected.First()).Count == 4 && battle.SpeedStep == 3, $"{battle.GroupMembers(1)?.Length} {battle.GroupMembers(0)?.Length} {battle.Selected.Count} {battle.Planning} {battle.Book.Of(battle.Selected.First()).Count} {battle.SpeedStep}");
        Vector3 home = battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)), there = battle.GroundOf(battle.Match.World.Map.Home(1, Mover.Land));
        Check("what the player knows of the map is there at once, and no more", battle.Fog!.FoundAt(home) == 1 && battle.Fog.FoundAt(there) == 0 && Enumerable.Range(0, battle.Now.Count).All(i => battle.Now.Team[i] == Battle.Player || !battle.Now.Alive[i] || battle.Fog.SightAt(battle.Now.Place[i]) > 0));
        Check("it is the same match, and the player went back", battle.Id == id && battle.WentBack is 1 or 2, $"{battle.WentBack}");
        Shoot("saves-loaded");
        int given = battle.OrdersGiven;
        await Tap(Key.P);
        Check("the key for the pause lets it go on", !battle.Frozen);
        await Until(() => battle.Now.Tick > tick + 60, 600);
        battle.SkipTo(later);
        Check($"at tick {later} the loaded match is the same as the one that went on", battle.Match.World.Tick == later && battle.Match.Fingerprint() == print && battle.OrdersGiven == given, $"{battle.Match.World.Tick} {battle.Match.Fingerprint():X16} {print:X16}");
        Check("nobody is welcomed twice", !battle.Sounds.Voices.Asked.Contains("welcome"), string.Join(" ", battle.Sounds.Voices.Asked));
        // The second time nothing had happened since the load, so there was nothing to lose.
        Check("the match that ran was saved by itself before the load", Autos() is [{ Head.Tick: var kept }] && kept >= later, $"{Autos().Length}");

        // ---- A save with a name ----

        await Tap(Key.Escape);
        await Frames(2);
        Shoot("saves-pause");
        Check("the pause screen has both", FindButton(main, "Save") != null && FindButton(main, "Load") != null && Fits() && Inside());
        await Press("Save");
        await Frames(3);
        await Type("Harbour");
        await Press("Save");
        await Done(() => Says("Saved as \"Harbour\"."));
        await Frames(2);
        Shoot("saves-named");
        Check("a match is saved with the name that is typed", Saves.Shelf.Named("harbour") is { Trouble: SaveTrouble.None } && Page().Chosen?.Head?.Name == "Harbour", $"{Page().Chosen?.Head?.Name}");
        DateTime first = Saves.Shelf.Named("Harbour")!.Head!.Saved;
        int count = Saves.Shelf.List().Length;
        await Click(Field().GetGlobalRect().GetCenter(), MouseButton.Left);
        await Type("Harbour");
        await Press("Save");
        await Frames(2);
        Shoot("saves-replace");
        bool asks = FindButton(main, "Replace") != null && Fits() && Inside();
        await Press("Keep it");
        await Frames(2);
        Check("the same name asks first, and Keep it changes nothing", asks && FindButton(main, "Replace") == null && Saves.Shelf.Named("Harbour")!.Head!.Saved == first);
        await Press("Save");
        await Press("Replace");
        await Done(() => Saves.Shelf.Named("Harbour")!.Head!.Saved != first);
        await Frames(4);
        Check("Replace puts the new one in the place of the old", Saves.Shelf.List().Length == count && Saves.Shelf.Named("Harbour")!.Head!.Saved > first);

        // ---- Broken ones ----

        string harbour = Saves.Shelf.Named("Harbour")!.File;
        SampleSaves.Damage(harbour, -100);
        old = battle;
        int stood = battle.Now.Tick;
        await Press("Load");
        await Done(() => Says("This save is damaged and cannot be loaded."));
        await Frames(3);
        Shoot("saves-damaged");
        Check("a damaged save is refused with a sentence, and the match behind it is as before", Says("This save is damaged and cannot be loaded.") && Running() == old && battle.Paused && battle.Now.Tick - stood <= 1 && FindButton(main, "Load") is { Disabled: true });
        new SaveShelf(SampleSaves.Folder, "0.14", "another").Save(quick.Head with { Kind = SaveKind.Named, Name = "Old days" }, quick.Picture, [], []);
        await Tap(Key.Escape);
        await Press("Load");
        await Frames(2);
        Page().Choose(Array.FindIndex(Saves.Shelf.List(), s => s.Head?.Name == "Old days"));
        await Frames(2);
        Shoot("saves-other");
        Check("one of another version is grey and says why", FindButton(main, "Load") is { Disabled: true } && Find<Label>(main).Any(l => l.Name == "Wrong" && Plain(l).StartsWith("This save is from version 0.14")) && Fits() && Inside());
        await Tap(Key.Delete);
        await Frames(2);
        Shoot("saves-delete");
        asks = FindButton(main, "Keep it") != null && Fits();
        await Tap(Key.Escape);
        await Frames(2);
        bool stays = Saves.Shelf.List().Any(s => s.Head?.Name == "Old days") && Find<SavesScreen>(main).Any();
        await Press("Delete");
        await Frames(2);
        await Click(Find<Button>(main).Last(b => b.Text == "DELETE").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("Delete asks first, Esc keeps the save, and then it is gone", asks && stays && !Saves.Shelf.List().Any(s => s.Head?.Name == "Old days"));
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Frames(4);
        Check("Esc leads back into the match", !main.HasScreen && !battle.Paused && Running() == old);

        // ---- By itself ----

        Check("a match is saved by itself every three minutes", Saves.UsualEvery == 180 && Saves.Every == Saves.UsualEvery && Settings.Has(Habit.AutoSave));
        Settings.Set(Habit.AutoSave, false);
        Saves.Every = 0.1;
        int autos = Autos().Length;
        await Frames(30);
        await Written();
        bool silent = Autos().Length == autos;
        Settings.Set(Habit.AutoSave, true);
        DateTime oldest = Autos()[^1].Head!.Saved;
        await Done(() => Autos().Length == SaveShelf.Autos && Autos()[^1].Head!.Saved > oldest);
        Check("switched off it stays silent, and switched on the five newest are kept", silent && Autos().Length == SaveShelf.Autos && Autos()[^1].Head!.Saved > oldest, $"{silent} {Autos().Length}");
        await Tap(Key.P);
        await Frames(4);
        await Written();
        DateTime newest = Autos()[0].Head!.Saved;
        await Frames(30);
        await Written();
        Check("not while the match stands still", battle.Frozen && Autos()[0].Head!.Saved == newest);
        Saves.Every = Saves.UsualEvery;
        await Tap(Key.P);

        // ---- When it cannot be written ----

        string folder = SampleSaves.Folder, aside = folder + ".aside";
        Directory.Move(folder, aside);
        File.WriteAllText(folder, "in the way");
        said.Clear();
        Saves.Every = 0.1;
        await Done(() => said.Count > 0);
        await Frames(60);
        await Written();
        Saves.Every = Saves.UsualEvery;
        Check("a match that cannot save itself says so once, not every time", said.Count == 1 && said[0].StartsWith("The match could not be saved"), string.Join("; ", said));
        said.Clear();
        await Tap(Key.F5);
        await Done(() => said.Count > 0);
        Check("a save that fails is told, and the match goes on", said.Any(s => s.StartsWith("The match could not be saved")) && !battle.Paused, string.Join("; ", said));
        await Tap(Key.Escape);
        await Press("Leave the match");
        await Done(() => FindButton(main, "Go on without it") != null);
        await Frames(2);
        Shoot("saves-unsaved");
        bool fits = Fits() && Inside();
        await Press("Back to the match");
        await Frames(3);
        Check("nobody leaves a match that could not be saved without a question", fits && Running() == battle && FindButton(main, "Resume") != null);
        bool gone = false;
        Main.InsteadOfQuit = () => gone = true;
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => FindButton(main, "Go on without it") != null);
        asks = !gone && FindButton(main, "Go on without it") != null;
        await Press("Back to the match");
        await Frames(3);
        bool stayed = !gone && Running() == battle && !Find<WaitScreen>(main).Any();
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => FindButton(main, "Go on without it") != null);
        await Press("Go on without it");
        await Done(() => gone);
        Main.InsteadOfQuit = null;
        Check("the window does not close over a match that could not be saved without a question either", asks && stayed && gone, $"{asks} {stayed} {gone}");
        File.Delete(folder);
        Directory.Move(aside, folder);

        // ---- When it takes too long ----

        gone = false;
        bool rests = battle.Paused;
        Main.InsteadOfQuit = () => gone = true;
        var disk = new TaskCompletionSource();
        (Main.SlowDisk, Main.AsksAfter) = (disk.Task, 300);
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => FindButton(main, "Wait") != null);
        await Frames(2);
        Shoot("saves-slow");
        bool asked = !gone && Fits() && Inside();
        Main.AsksAfter = 60_000;
        await Tap(Key.Enter); // whoever presses a key without looking waits
        await Frames(3);
        bool waits = !gone && FindButton(main, "Wait") == null && Find<WaitScreen>(main).Any();
        main.Notification((int)NotificationWMCloseRequest); // he wishes it again
        await Done(() => FindButton(main, "Wait") != null);
        waits &= !gone && FindButton(main, "Wait") != null;
        disk.SetResult(); // it is done while he reads
        await Done(() => gone);
        Check("a save that takes long is not given up without a question, and waiting is what happens by itself", asked && waits && gone, $"{asked} {waits} {gone}");
        await Frames(2);
        bool cleared = FindButton(main, "Wait") == null;
        foreach (WaitScreen wait in Find<WaitScreen>(main)) wait.QueueFree();
        gone = false;
        disk = new TaskCompletionSource();
        (Main.SlowDisk, Main.AsksAfter) = (disk.Task, 300);
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => FindButton(main, "Wait") != null);
        await Press("Close");
        await Done(() => gone);
        Check("who does not want to wait closes it", cleared && gone, $"{cleared} {gone}");
        disk.SetResult();
        (Main.SlowDisk, Main.AsksAfter, Main.InsteadOfQuit) = (Task.CompletedTask, 20_000, null);
        await Frames(2);
        foreach (WaitScreen wait in Find<WaitScreen>(main)) wait.QueueFree();
        battle.Paused = rests;

        // ---- A small file that cannot be written ----

        KeptFile.ForgetFailure();
        said.Clear();
        KeptFile.Fails = true;
        bool Lost() => !new ConfigFile().SaveWhole("user://kept-test.cfg");
        bool lost = Lost();
        await Frames(3);
        // Over the battle while it runs, over the menu otherwise.
        int lines = said.Count(s => s.StartsWith("Saving failed. Settings")) + Find<Label>(main).Count(l => l.IsVisibleInTree() && Plain(l).StartsWith("Saving failed. Settings"));
        Shoot("saves-file-lost");
        lost &= Lost() && Lost();
        bool again = KeptFile.ToTell;
        KeptFile.Fails = false;
        Check("a small file that cannot be written is told once, and not again and again", lost && lines == 1 && !again, $"{lost} {lines} {again}");

        // ---- Leaving, going on, closing the window ----

        int left = battle.Now.Tick;
        Check("the key to leave says before the press that the match is saved, and is not red", Find<PauseScreen>(main).Single().Ends == ("Saved by itself", false, false) && Fits() && Inside(), $"{Find<PauseScreen>(main).Single().Ends}");
        Shoot("saves-leave");
        await Press("Leave the match");
        await Done(() => Find<HomeScreen>(main).Any());
        await Frames(3);
        Shoot("saves-home");
        Check("a match that is left is saved, and the first screen offers to go on", FindButton(main, "CONTINUE") != null && Autos()[0].Head!.Tick - left is 0 or 1 && Fits() && Inside(), $"{Autos()[0].Head!.Tick} {left}");
        foreach (int size in (int[])[4, 0])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowHome();
            await Frames(4);
            Shoot($"saves-home-{size}");
            Check($"the first screen fits with it at size {size}", Fits() && Inside());
        }
        Video.Set(Setting.InterfaceSize, 2);
        main.ShowHome();
        await Frames(4);
        await Press("CONTINUE");
        await Done(() => Running() != null && !main.HasScreen);
        battle = Running()!;
        HideWorld(battle);
        await Frames(3);
        Check("Continue goes on where the match was left", battle.Id == id && battle.Now.Tick - left is 0 or 1 && battle.Frozen && !battle.WorthSaving, $"{battle.Now.Tick} {left}");

        // Units are on their way when the match is saved. Loaded again they drive on, without a key and without a new order.
        await Tap(Key.P);
        await Tap(Key.Q);
        battle.LookAt(Flat(battle.VentPlace(1).Lerp(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)), 0.2f)));
        await Frames(8);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(1)) + new Vector2(120, 60), MouseButton.Right);
        await Until(() => battle.Selected.Count(i => battle.Now.Moving[i]) > battle.Selected.Count / 2, 300);
        await Tap(Key.P); // saved in a pause it goes on as well
        await Tap(Key.S, ctrl: true);
        await Done(() => Saves.Shelf.QuickSave()?.Head?.Tick == battle.Match.World.Tick);
        int savedAt = battle.Match.World.Tick;
        int[] drive = [.. battle.Selected.Where(i => battle.Now.Moving[i])];
        (Vector3 Place, float Health)[] was = [.. drive.Select(i => (battle.Now.Place[i], battle.Now.Health[i]))];
        Battle driven = battle;
        // What the saved match itself does from here on.
        await Tap(Key.P);
        var course = new Dictionary<int, (Vector3 Place, float Health)[]>(); // of each tick that a picture showed
        await Until(() => { course[battle.Now.Tick] = [.. drive.Select(i => (battle.Now.Place[i], battle.Now.Health[i]))]; return battle.Now.Tick > savedAt + 60; }, 900);
        Vector3[] would = [.. drive.Select(i => battle.Now.Place[i])];
        Battle.StillForTests = false;
        await Tap(Key.O, ctrl: true);
        await Done(() => Running() is { } b && b != driven && !main.HasScreen);
        battle = Running()!;
        HideWorld(battle);
        // It goes on at once, and somebody may be shot at before the first look: so it is compared with the same tick of the saved match.
        await Until(() => course.ContainsKey(battle.Now.Tick), 300);
        int looked = battle.Now.Tick;
        bool same = looked < savedAt + 40 && course.TryGetValue(looked, out var then) && drive.Select((i, n) => battle.Now.Health[i] == then[n].Health && battle.Now.Place[i].DistanceTo(then[n].Place) < 2).All(s => s);
        await Until(() => battle.Now.Tick > savedAt + 60, 900);
        // One picture can show a tick more than the other, so a little may lie between them.
        int went = drive.Where((i, n) => battle.Now.Place[i].DistanceTo(was[n].Place) > 6).Count(), astray = drive.Where((i, n) => battle.Now.Place[i].DistanceTo(would[n]) > 2).Count();
        Check("units that were on their way drive on in the loaded match as in the saved one, and nobody has to press a key", went > 3 && same && astray == 0 && !battle.Frozen, $"{same} {looked - savedAt} ticks later, still {battle.Frozen}, {went} of {drive.Length} went on, {astray} elsewhere");
        int[] listen = [.. drive.Where(i => battle.Selected.Contains(i) && battle.Now.Moving[i])], ids = [.. listen.Select(i => battle.Now.Id[i])];
        int told = battle.Now.Tick;
        await Tap(Key.S); // they stop: a new order works too
        await Until(() => battle.Now.Tick > told + 25, 300);
        // They stand in a fight. Who falls in this second keeps in the snapshot what it was last told, so only those that live count.
        int[] live = [.. listen.Where((i, n) => battle.Now.Alive[i] && battle.Now.Id[i] == ids[n])], deaf = [.. live.Where(i => battle.Now.Told[i] != OrderKind.None)];
        Check("and they listen to a new order", listen.Length > 3 && live.Length > 0 && deaf.Length == 0, $"{deaf.Length} of {live.Length} go on{string.Join("", deaf.Select(i => $", {battle.Match.World.TypeOf(i).Id} {battle.Now.Told[i]}"))}");
        Battle.StillForTests = true;

        int files = Saves.Shelf.List().Length;
        newest = Autos()[0].Head!.Saved;
        await Done(() => battle.WorthSaving);
        bool closed = false;
        Main.InsteadOfQuit = () => closed = true;
        var watch = Stopwatch.StartNew();
        TimeSpan busy = System.Environment.CpuUsage.TotalTime;
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => closed);
        double worked = (System.Environment.CpuUsage.TotalTime - busy).TotalSeconds; // of all threads. By the clock a busy computer would fail
        Main.InsteadOfQuit = null;
        Check("closing the window saves the match first, once, and is less than 5 s of work", closed && worked < 5 && Autos()[0].Head!.Saved is var saved && saved > newest && Saves.Shelf.List().Length <= files + 1, $"{worked:F1} s of work, {watch.Elapsed.TotalSeconds:F1} s by the clock");
        foreach (WaitScreen wait in Find<WaitScreen>(main)) wait.QueueFree();
        battle.Paused = false;

        // ---- The same match won twice ----

        await Tap(Key.S, ctrl: true);
        await Frames(2);
        await Done(() => Saves.Shelf.QuickSave()?.Head?.Tick > left);
        Saves.Every = 0.01; // a save is always on its way now
        await Frames(6);
        await Win();
        await Written();
        Saves.Every = Saves.UsualEvery;
        PlayedMatch? won = Records.Book.Matches.SingleOrDefault();
        Check("a match that is won keeps its number in the record", won is { Won: true } && won.Id == id && won.WentBack == battle.WentBack, $"{Records.Book.Matches.Count}");
        Check("its saves by itself are gone, also one that was just being written, and those of the player stay", Autos().Length == 0 && Saves.Shelf.QuickSave() is { Ended: true } && Saves.Shelf.Newest() == null, $"{Autos().Length}");
        await Press("Main menu");
        await Frames(3);
        Check("nobody is asked to go on with it", FindButton(main, "CONTINUE") == null && FindButton(main, "PLAY") != null);
        await Press("SAVED MATCHES");
        await Frames(2);
        Page().Choose(Array.FindIndex(Saves.Shelf.List(), s => s.Head?.Kind == SaveKind.Quick));
        await Frames(2);
        Shoot("saves-ended");
        await Tap(Key.Enter);
        await Done(() => Running() != null && !main.HasScreen);
        battle = Running()!;
        HideWorld(battle);
        await Tap(Key.P);
        await Win();
        await Written();
        Check("won a second time it counts once", battle.Id == id && Records.Book.Matches.Count == 1 && FindButton(main, "Play again") != null, $"{Records.Book.Matches.Count}");
        await Press("Main menu");

        // ---- Many saves, at every size ----

        SampleSaves.Use(100, quick.Picture);
        main.ShowHome();
        await Frames(3);
        watch.Restart();
        await Press("SAVED MATCHES");
        GD.Print($"      the page with 100 saves is there after {watch.Elapsed.TotalMilliseconds:F0} ms, with the click");
        foreach ((int size, string name) in new[] { (4, "large"), (0, "small"), (2, "normal") })
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Shoot($"saves-many-{name}");
            Check($"100 saves with long names fit at the {name} size", Find<Button>(Find<ScrollContainer>(main).Single()).Count() == 100 && Listed() && Inside());
            for (int n = 0; n < 2; n++) await Tap(Key.Down);
            await Frames(2);
            Page().Choose(98);
            await Frames(3);
            Shoot($"saves-last-{name}");
            Check($"and so does the last of them at the {name} size", Find<Label>(main).Any(l => l.Name == "Wrong") && Listed() && Inside() && Find<ScrollContainer>(main).Single().ScrollVertical > 1000);
            Page().Choose(0);
        }
        SampleSaves.Use(0);
        Video.Set(Setting.InterfaceSize, 4);
        main.Preview("saves-empty");
        await Frames(4);
        Shoot("saves-empty-large");
        Check("the page without a save fits", Says("NOTHING SAVED YET") && Fits() && Inside());
        Video.Set(Setting.InterfaceSize, 2);
        await Press("Back");

        await CheckRemembered();
        await CheckWildSaves();

        // ---- The largest map ----

        battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = Map.PracticeEight });
        await Frames(6);
        HideWorld(battle);
        battle.SkipTo(1200);
        await CheckCost("on the largest map too it holds up the main thread for less than 50 ms", battle);
        old = battle;
        watch.Restart();
        busy = System.Environment.CpuUsage.TotalTime;
        (int lands, int grounds) = (Map.LandsMade, Landscape.Made);
        // The work of the loading is counted. Of the first pictures of the world only one in some is drawn here, by luck, and without a graphics card one can take seconds.
        GetViewport().Disable3D = true;
        await Tap(Key.F9);
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        worked = (System.Environment.CpuUsage.TotalTime - busy).TotalSeconds;
        GetViewport().Disable3D = false;
        GD.Print($"      loading it takes {watch.Elapsed.TotalSeconds:F1} s, the world included, and {worked:F1} s of work");
        Check("and it can be loaded with less than 8 s of work, and no land is worked out again", worked < 8 && Map.LandsMade == lands && Landscape.Made == grounds && Running() is { } large && large != old && large.Match.Setup.Map == Map.PracticeEight, $"{worked:F1} s of work, {Map.LandsMade - lands} and {Landscape.Made - grounds} made");
        await CheckRestart();
        main.ShowHome();
        await Frames(3);

        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        SavesScreen Page() => Find<SavesScreen>(main).Single();
        LineEdit Field() => Find<LineEdit>(main).Single();
        SaveEntry[] Autos() => [.. Saves.Shelf.List().Where(s => s.Head is { Kind: SaveKind.Auto })];
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text) == text);
        // Of a list that scrolls the buttons may lie below the edge, all others not.
        bool Listed() => Find<Button>(main).Where(b => b.IsVisibleInTree() && b.GetParent().GetParent() is not ScrollContainer).All(b => GetViewport().GetVisibleRect().Encloses(b.GetGlobalRect()));
        // ---- Once more from the beginning ----
        async Task CheckRestart()
        {
            battle = Running()!;
            await Restart();
            Check("a match of one minute begins anew at once", !Find<EndQuestion>(main).Any() && await Another(), $"{battle.Now.Tick}");
            battle.SkipTo(130 * Tide.TicksPerSecond);
            await Frames(3);
            await Restart();
            Shoot("saves-restart");
            Check("after two minutes it asks first, and says that the match is saved", Find<EndQuestion>(main).Any() && Says("Saved by itself") && Fits() && Inside() && Running() == battle);
            await Tap(Key.Escape);
            await Frames(3);
            Check("Esc closes only the question", !Find<EndQuestion>(main).Any() && Find<PauseScreen>(main).Any() && Running() == battle);
            await Press("Restart match");
            await Frames(3);
            await Click(Find<EndQuestion>(main).Single().FindChild("Yes", owned: false).GetNode<Button>(".").GetGlobalRect().GetCenter(), MouseButton.Left);
            int ended = battle.Now.Tick;
            Check("and with yes it begins anew, and the old one can be loaded", await Another() && battle.Now.Tick < 200 && Autos().Any(s => s.Head!.Tick - ended is 0 or 1), $"{battle.Now.Tick}, {string.Join(" ", Autos().Select(s => s.Head!.Tick))}, not {ended}");
        }

        async Task Restart()
        {
            await Tap(Key.Escape);
            await Frames(3);
            await Press("Restart match");
            await Frames(3);
        }

        async Task<bool> Another()
        {
            Battle before = battle;
            await Done(() => Running() is { } b && b != before && !main.HasScreen);
            if (Running() is not { } next || next == before) return false;
            HideWorld(battle = next);
            await Frames(3);
            return true;
        }

        async Task Written() { for (int n = 0; n < 3; n++) { await Frames(4); await Saves.Written; } }

        async Task Type(string text)
        {
            await Tap(Key.A, ctrl: true);
            foreach (char letter in text)
            {
                Input.ParseInputEvent(new InputEventKey { Unicode = letter, Keycode = (Key)char.ToUpper(letter), PhysicalKeycode = (Key)char.ToUpper(letter), Pressed = true });
                await Frames(1);
                Input.ParseInputEvent(new InputEventKey { Keycode = (Key)char.ToUpper(letter), PhysicalKeycode = (Key)char.ToUpper(letter), Pressed = false });
            }
            await Frames(2);
        }

        async Task Win()
        {
            battle.Match.Points[Battle.Player] = battle.Match.PointsToWin * Tide.TicksPerSecond;
            await Until(() => main.HasScreen, 300);
            await Frames(3);
        }

        async Task<Battle> Begun()
        {
            await Done(() => Running() is { Paused: false } && !main.HasScreen);
            Battle begun = Running()!;
            HideWorld(begun);
            await Frames(4);
            return begun;
        }
    }

    /// <summary>What nobody does on purpose: a save whose screen makes no sense, closing the game while a match is opened, and a fault in the rules.</summary>
    private async Task CheckWildSaves()
    {
        SampleSaves.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("egypt", "germany"));
        await Frames(6);
        HideWorld(battle);
        battle.SkipTo(300);
        await Tap(Key.F5);
        await Done(() => Saves.Shelf.QuickSave() != null);
        await Saves.Written;
        string quick = Saves.Shelf.QuickSave()!.File;
        (_, SaveHead head, byte[] match, byte[] screen) = Saves.Shelf.Open(quick);
        Command order = new(0, OrderKind.Move, 5, -1, [1]);
        (string Name, Action<BattleMemory> Change)[] wild =
        [
            ("a view of nowhere", m => m.Focus.X = float.NaN), ("no zoom", m => m.Zoom = 0), ("an endless zoom", m => m.WantedZoom = float.PositiveInfinity), ("a turned view of nowhere", m => m.Yaw = float.NaN), ("a zoom to nowhere", m => m.ZoomTo = new Vector3(0, float.NegativeInfinity, 0)),
            ("too many views", m => m.Bookmarks = new Vector3?[9]), ("no views", m => m.Bookmarks = null!), ("too many groups", m => m.Groups = new HashSet<int>?[11]), ("too few groups", m => m.Groups = []),
            ("a unit that cannot be", m => m.Selected.Add(1_000_000)), ("a unit before the first", m => m.Groups[3] = [-1]), ("no kind of unit", m => m.Subgroup = 5000), ("no page", m => m.OpenTab = (Tab)77), ("a card of nothing", m => m.Came.Add(5000)), ("no speed", m => m.SpeedStep = 8), ("no time", m => m.Clock = double.NaN),
            ("way points of nobody", m => m.Book = [(-5, [])]), ("a way point of nothing", m => m.Book = [(1, [null!])]), ("an order without units", m => m.Orders = [new(order with { Units = null! }, null)]), ("an order for a wrong unit", m => m.Planned = [new(order with { Units = [9999] }, null)]),
            ("an order off the map", m => m.Orders = [new(order with { Cell = int.MaxValue }, null)]), ("an order at a wrong target", m => m.Orders = [new(order with { Target = 4000 }, null)]), ("no order", m => m.Orders = [null!]),
            ("fields that are not there", m => m.FieldSeen = new float[99]), ("no news", m => m.Alerts = null!), ("news about nothing", m => m.Alerts.All.Add(new Alert(AlertKind.TideRisk, Vector3.Zero, 0))), ("news of a wrong vent", m => m.Alerts.All.Add(new Alert(AlertKind.VentLost, Vector3.Zero, 0) { Vent = 88 })), ("no course", m => m.Course = null!),
        ];
        BattleMemory Changed(Action<BattleMemory> change) { BattleMemory memory = Things.Read<BattleMemory>(screen); change(memory); return Things.Read<BattleMemory>(Things.Write(memory)); }
        string[] taken = [.. wild.Where(w => Changed(w.Change).Fits(battle.Match)).Select(w => w.Name)];
        Check("a screen that makes no sense is noticed, and a real one is not", taken.Length == 0 && Changed(_ => { }).Fits(battle.Match) && battle.Remember().Fits(battle.Match), string.Join(", ", taken));

        int upgrade = battle.Match.World.Types.Kinds.Count - 1;
        Check("a match in which an upgrade has come into the menu, or is ordered, can be loaded", upgrade >= battle.Match.World.Types.Count
            && Changed(m => { m.Came.Add(upgrade); m.Orders = [new(order with { Kind = OrderKind.Build, Type = upgrade }, null)]; }).Fits(battle.Match));

        string? Wrong(byte[] state, byte[] memory)
        {
            Saves.Shelf.Save(head with { Kind = SaveKind.Named, Name = "Wild" }, [], state, memory);
            (string? wrong, MatchState? opened, _) = Saves.Open(Saves.Shelf, Saves.Shelf.Named("Wild")!.File, null, 0);
            return opened == null ? wrong : null;
        }
        byte[] StateOf(params PlayerSetup[] players) => MatchState.Begin(new Match(MatchSetup.Bases(Seed) with { Players = players })).Save();
        Check("neither can it be loaded, nor a match without an enemy or without a person", Wrong(match, screen) == null && Wrong(match, Things.Write(Changed(wild[0].Change)))?.Equals(Saves.Fault) == true
            && Wrong(StateOf(new PlayerSetup(0)), screen)?.Equals(Saves.Fault) == true && Wrong(StateOf(new(0, BotLevel.Easy), new(1, BotLevel.Easy)), screen)?.Equals(Saves.Fault) == true);
        using (var large = Image.CreateEmpty(3000, 3000, false, Image.Format.Rgb8)) Check("a picture that would fill the memory is not opened", SavePicture.Read(large.SaveWebpToBuffer(true, 0.5f)) == null && SavePicture.Read([1, 2, 3]) == null);

        // Closed while another match is being opened: the one that runs would only be saved after that.
        battle.SkipTo(900);
        await Frames(2);
        int reached = battle.Now.Tick;
        await Tap(Key.F9);
        bool closed = false;
        Main.InsteadOfQuit = () => closed = true;
        main.Notification((int)NotificationWMCloseRequest);
        await Done(() => closed);
        Main.InsteadOfQuit = null;
        Check("the game is closed while it opens a match: the one that ran is saved all the same", closed && Saves.Shelf.List().Any(s => s.Head is { Kind: SaveKind.Auto } kept && kept.Tick >= reached), string.Join(", ", Saves.Shelf.List().Select(s => $"{s.Head?.Kind} {s.Head?.Tick}")) + $" of {reached}");
        Battle old = battle;
        await Done(() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion()) is { } b && b != old && !main.HasScreen);
        foreach (WaitScreen wait in Find<WaitScreen>(main)) wait.QueueFree();
        battle = main.GetChildren().OfType<Battle>().Last(b => !b.IsQueuedForDeletion());
        HideWorld(battle);

        // A fault in the rules stops the match. Nobody may have to wait for a save that never comes.
        await Tap(Key.P);
        await Done(() => battle.WorthSaving);
        await Tap(Key.Escape);
        await Frames(3);
        _errors.Meant = "a fault on purpose";
        typeof(Battle).GetField("_step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(battle, Task.FromException(new InvalidOperationException(_errors.Meant)));
        await Press("Leave the match");
        await Done(() => FindButton(main, "Go on without it") != null);
        bool asked = FindButton(main, "Go on without it") != null;
        if (asked) await Press("Go on without it");
        await Frames(4);
        Check("a match that stopped by a fault can be left", asked && Find<HomeScreen>(main).Any() && !Find<WaitScreen>(main).Any());
        _errors.Meant = null;
    }

    /// <summary>
    /// What a save costs the thread that draws. Its work counts, and what it waits for: a lock, the disk or the graphics card
    /// would hold up the picture as well. On a busy computer it also waits for a processor, but not in every one of ten saves.
    /// </summary>
    private async Task CheckCost(string what, Battle battle)
    {
        (double Work, double Wait) best = (double.MaxValue, double.MaxValue);
        double first = 0; // the work of the very first one: a cold one would make the picture stop once in each match
        for (int n = 0; n < 10 && (n < 3 || best.Work >= 50 || best.Wait >= 50); n++)
        {
            DateTime newest = Saves.Shelf.QuickSave()?.Head?.Saved ?? default;
            await Tap(Key.F5);
            await Done(() => Saves.Shelf.QuickSave()?.Head?.Saved > newest);
            for (int w = 0; w < 3; w++) { await Frames(4); await Saves.Written; }
            if (n == 0) first = main.SaveCost.Work;
            best = (Math.Min(best.Work, main.SaveCost.Work), Math.Min(best.Wait, main.SaveCost.Took - main.SaveCost.Work));
            GD.Print($"      a save held up the main thread for {main.SaveCost.Took:F1} ms, {main.SaveCost.Work:F1} ms of them work: {battle.SaveCost.Work:F1} ms for the screen, {battle.PictureCost.Work:F1} ms for the picture; {new FileInfo(Path.Combine(SampleSaves.Folder, "quick.tidesave")).Length / 1024:N0} KB");
        }
        Check(what, first < 50 && best.Work < 50 && best.Wait < 50, $"{first:F1} ms of work for the first save; the best: {best.Work:F1} ms of work, {best.Wait:F1} ms of waiting");
    }

    /// <summary>Enemy buildings that are out of sight look after loading as they did before: as the player saw them last, and not as they are now.</summary>
    private async Task CheckRemembered()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("egypt", "germany"));
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        Catalogue types = world.Types;
        int middle = (world.Map.High / 2 * Map.Width) + world.Map.Wide / 2, scout = world.Add(types.Find("halberd"), Battle.Player, middle);
        // One of each sort: on land, on sea legs, on the water, and one that turns its gun.
        var built = new List<int>();
        foreach ((int type, bool legs) in new[] { (types.Find("heat-plant"), false), (types.Find("heat-plant"), true), (types.All.First(t => t.IsBuilding && t.OnWater).Index, false), (types.All.First(t => t.IsBuilding && t.Damage > 0 && !t.OnWater).Index, false) })
        {
            // The nearest place to the middle where it can stand.
            int cell = Enumerable.Range(0, world.Map.Cells).Where(c => c % 3 == 0 && world.Map.Between(c, world.CellOf(scout)) > 9).OrderBy(c => world.Map.Between(c, world.CellOf(scout))).FirstOrDefault(c => world.CanPlace(type, c, legs), -1);
            if (cell >= 0) built.Add(world.Add(type, 1, cell, legs));
        }
        // Somebody flies over each of them, so that all are seen, and is gone again.
        int[] eyes = [.. built.Select(b => world.Add(types.All.First(t => t.Mover == Mover.Air && !t.Jet && t.MadeBy.Length > 0).Index, Battle.Player, world.CellOf(b)))];
        battle.SkipTo(battle.Now.Tick + 6);
        await Until(() => built.All(b => battle.Now.Alive[b]), 60);
        bool seen = built.Count == 4 && built.All(b => battle.Now.Alive[b]);
        System.Reflection.MethodInfo destroy = typeof(World).GetMethod("Destroy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        foreach (int own in eyes.Append(scout)) if (world.Alive[own]) destroy.Invoke(world, [own, EventKind.Destroyed, -1]);
        battle.SkipTo(battle.Now.Tick + 40);
        // What happens to them now nobody sees.
        world.Health[built[0]] /= 3;
        destroy.Invoke(world, [built[1], EventKind.Destroyed, -1]);
        battle.SkipTo(battle.Now.Tick + 40);
        await Frames(4);
        await Tap(Key.P);
        await Tap(Key.F5);
        await Done(() => Saves.Shelf.QuickSave()?.Head?.Tick == battle.Match.World.Tick);
        string[] before = [.. built.Select(Look)];
        bool hidden = built.All(b => battle.Now.Remembered[b]) && battle.Now.Health[built[0]] > 0.9f && !world.Alive[built[1]];
        Shoot("saves-remembered-before");
        Battle old = battle;
        await Tap(Key.F9);
        await Done(() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion()) is { } b && b != old && !main.HasScreen);
        battle = main.GetChildren().OfType<Battle>().Last();
        HideWorld(battle);
        await Frames(4);
        Shoot("saves-remembered-after");
        string[] after = [.. built.Select(Look)];
        Check("four enemy buildings were seen and are out of sight, one is damaged since and one is gone", seen && hidden, $"{seen} {string.Join(" ", built.Select(b => battle.Now.Remembered[b]))}");
        Check("what the player remembers of them is the same after loading", before.SequenceEqual(after), string.Join("\n     ", before.Zip(after).Where(p => p.First != p.Second)));
        Check("and so is all the rest that is remembered", Enumerable.Range(0, Snapshot.Capacity).Where(i => old.Now.Remembered[i] || battle.Now.Remembered[i]).All(i => battle.Now.Remembered[i] == old.Now.Remembered[i]));
        await Tap(Key.P);
        await Until(() => !battle.Frozen && battle.Now.Tick > old.Now.Tick + 3, 100);
        Check("also when the match goes on", built.All(b => battle.Now.Remembered[b]) && after.Select(Still).SequenceEqual(built.Select(Look).Select(Still)));
        // As if nobody had ever known anything of the land but these buildings.
        var little = new Snapshot(battle.Match);
        little.Read(battle.Match);
        Array.Clear(little.Known);
        Array.Clear(little.InSight);
        var clouds = new Fog(battle.Map, types);
        clouds.ShowNow(little);
        Check("a building that was seen brings the ground under it out of the clouds, and no more", built.All(b => little.Remembered[b] && clouds.Bares(little.Place[b]) && !clouds.Bares(little.Place[b] + Vector3.Right * 60 * (little.Place[b].X > battle.Map.Wide ? -1 : 1))), string.Join(" ", built.Select(b => $"{little.Remembered[b]} {clouds.Bares(little.Place[b])}")));
        clouds.Free();

        // Its place goes up and down with the sea when it floats, and that is no difference.
        string Look(int i) { Snapshot now = battle.Now; return $"{types[now.Type[i]].Id} {now.Player[i]} {now.Id[i]} x {now.Place[i].X} z {now.Place[i].Z} turned {now.Heading[i]} legs {now.Legs[i]} floats {now.Floats[i]} health {now.Health[i]} asleep {now.Asleep[i]} works {now.Works[i]} born {now.Born[i]} aims {now.Aim[i]} high {now.Place[i].Y}"; }
        static string Still(string look) => look[..look.IndexOf(" high ")];
    }
}
