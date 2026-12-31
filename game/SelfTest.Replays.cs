using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=replays: a match is played and watched to its end, and every minute is compared. Then jumps, the sight of others, and the page.
public partial class SelfTest
{
    private async Task CheckReplays()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        await Press("Back");
        await Press("REPLAYS");
        Check("without a match the page is empty", Says("No matches yet") && FindButton(main, "Watch") == null);
        Shoot("replays-empty");
        await Press("Back");

        // ---- A match, played for real and to its end ----

        MatchSetup vents = MatchSetup.Duel(Seed, null, BotLevel.Hard).With("egypt", "germany") with { PointsToWin = 260 };
        Battle battle = main.StartMatch(vents);
        await Frames(4);
        HideWorld(battle);
        await Tap(Key.Q);
        battle.LookAt(Flat(battle.VentPlace(0)));
        await Frames(6);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(0)), MouseButton.Right);
        for (int n = 0; n < 8; n++) await Tap(Key.Period); // as quick as it goes
        await Until(() => battle.Now.Tick > 900, 2000);
        await Tap(Key.Q);
        await Tap(Key.X);
        await Until(() => battle.Match.Log.Any(o => o.Command.Player == Battle.Player && o.Command.Kind == OrderKind.Scatter), 200);
        await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 20_000);
        Match played = battle.Match;
        Check("a match was played to its end", played.Winner >= 0 && played.World.Tick > 2 * Chronicle.Minute && played.Log.Any(o => o.Command.Player == Battle.Player), $"{played.World.Tick} ticks, {played.Log.Count} orders");
        await Replays.Written;
        ReplayEntry[] list = Replays.Shelf.List();
        Check("it is kept by itself", list is [{ Trouble: SaveTrouble.None, Locked: false, Head: { } head }] && head.Ticks == played.World.Tick && head.Result == (played.Winner == 0 ? ReplayResult.Won : ReplayResult.Lost), $"{list.Length}");
        int counted = Records.Book.Tally.All.Matches;
        GD.Print($"      {played.World.Tick / 1200.0:F1} minutes, {played.Log.Count} orders, {new FileInfo(Path.Combine(SampleReplays.Folder, list[0].File)).Length} bytes");
        main.ShowHome();
        await Frames(3);
        await Replays.Written;
        Check("leaving the result does not keep it a second time", Replays.Shelf.List().Length == 1);

        // --more=100: only in and out again, so many times. Together with --sweep.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--more=")) is { } often)
        {
            await Press("REPLAYS");
            for (int n = 1; n <= int.Parse(often[7..]); n++)
            {
                await Press("Watch");
                await Begun();
                await Tap(Key.Escape);
                await Until(() => Running() == null, 300);
                if (n % 10 == 0) GD.Print($"     {n} times in and out");
            }
            return;
        }

        // ---- Watching it to the end at 16x ----

        await Press("REPLAYS");
        await Frames(3);
        Check("the page tells the map, the countries, the result, the length and the date", Says(played.Setup.Map) && Flags().SequenceEqual(["egypt", "germany"]) && Says(played.Winner == 0 ? "Won" : "Lost") && Says(Replays.TimeOf(played.World.Tick)) && Says(Records.Moment(list[0].Head!.Played)));
        Shoot("replays");
        await Press("Watch");
        battle = await Begun();
        Showing show = battle.Replay!;
        Hud hud = main.Hud!;
        Check("it is a replay, and all is seen", show != null && battle.Now.Open && battle.Now.InSight.All(row => row == ulong.MaxValue) && battle.Match.Bots.Count == 0);
        HudPart[] seen = [.. Find<HudPart>(hud).Where(p => p.Visible)];
        Check("nothing that gives orders is on the screen", !seen.Any(p => p is SelectionPanel or BuildMenu or GroupBar or AllyPanel or MatchControls or PointerAdvice or OrderLines or Guide or ResourcePanel or NationPanel) && seen.OfType<ReplayBar>().Any(), string.Join(", ", seen.Select(p => p.GetType().Name)));
        Shoot("replay-start");
        while (battle.Speed < 16) await Tap(Key.Period);
        Check("up to 16 times as fast", battle.Speed == 16);
        await Until(() => battle.Now.Tick > 300, 2000);
        int given = battle.Match.Log.Count;
        await Tap(Key.Q);
        await Tap(Key.X);
        await Click(new Vector2(500, 400), MouseButton.Left);
        await Click(new Vector2(700, 420), MouseButton.Right);
        await Frames(4);
        battle.SkipTo(battle.Now.Tick); // no tick is on its way while the orders are read
        Check("keys and clicks give no orders", battle.Selected.Count == 0 && battle.OrdersGiven == 0 && battle.Match.Log.Count >= given && battle.Match.Log.SequenceEqual(show!.Tape.Orders[..battle.Match.Log.Count]));
        await Until(() => battle.AtEnd, 20_000);
        await Frames(10);
        Check("it runs to the last moment and stands still there", battle.AtEnd && battle.Frozen && !main.HasScreen && Running() == battle && battle.Now.Tick == played.World.Tick);
        Check("every minute was the same as in the match", show!.Right.Count == played.World.Tick / Chronicle.Minute + 1 && show.Timeline.Wrong == null, $"{string.Join(",", show.Right)} {show.Timeline.Wrong}");
        Check("and so is the end", battle.Match.Fingerprint() == played.Fingerprint());
        Check("nothing of it counts", Records.Book.Tally.All.Matches == counted && Saves.Shelf.List().Length == 0 && Replays.Shelf.List().Length == 1);

        Records.Save(battle);
        Check("not even when the window is closed now", Records.Book.Tally.All.Matches == counted);

        // ---- From the start again ----

        Battle ended = battle;
        await Click(hud.Part<ReplayBar>().PauseBox.GetCenter(), MouseButton.Left);
        await Done(() => Running() != ended && show.Target < 0);
        (battle, hud) = (Running()!, main.Hud!);
        HideWorld(battle);
        bool plays = !battle.Frozen;
        await Until(() => battle.Now.Tick > 100, 1000);
        Check("one click at the end plays it from the start", plays && battle.Now.Tick is > 100 and < 2000, $"{battle.Now.Tick}");
        battle.SkipTo(show.Ticks);
        await Until(() => battle.AtEnd && battle.Frozen, 300);

        // ---- To and fro ----

        var truth = new Dictionary<int, ulong>();
        (MatchState again, Projector projector) = Projector.Begin(show.Tape);
        truth[0] = again.Match.Fingerprint();
        again.Match.World.KeepEvents = true;
        while (again.Match.World.Tick < show.Ticks) { again.Match.World.Events.Clear(); projector.Step(again.Match); truth[again.Match.World.Tick] = again.Match.Fingerprint(); }
        again.Match.World.Events.Clear();
        battle.Match.World.Events.Clear();
        Check("and not only the fingerprint: every field is the same as in a match that was never drawn", MatchState.Difference(battle.Match, again.Match) == null, MatchState.Difference(battle.Match, again.Match) ?? "");
        battle.LookAt(new Vector2(200, 300));
        (float zoom, Vector3 focus) = (battle.WantedZoom, battle.Focus);
        int wrong = 0;
        var clock = new Stopwatch();
        double longest = 0;
        bool goesOn = true;
        Battle atEnd = battle;
        foreach (float part in (float[])[0.5f, 0.9f, 0.1f, 0.62f, 0.6f, 0.99f, 0.02f])
        {
            Battle old = battle;
            Rect2 line = hud.Part<ReplayBar>().Line;
            clock.Restart();
            await Click(new Vector2(line.Position.X + line.Size.X * part, line.GetCenter().Y), MouseButton.Left);
            await Done(() => Running() != old && show.Target < 0);
            (battle, hud) = (Running()!, main.Hud!);
            longest = Math.Max(longest, clock.Elapsed.TotalMilliseconds);
            goesOn &= battle.Frozen == (old != atEnd); // only the end had stopped it
            if (!battle.Frozen) battle.Freeze();
            HideWorld(battle);
            await Frames(3);
            int tick = battle.Now.Tick;
            if (Math.Abs(tick - part * show.Ticks) > show.Ticks * 0.005 + 25 || battle.Match.Fingerprint() != truth[battle.Match.World.Tick]) { wrong++; GD.Print($"      {part}: tick {tick}, {battle.Match.Fingerprint() == truth[battle.Match.World.Tick]}"); }
        }
        GD.Print($"      the slowest of 7 jumps took {longest:F0} ms, {show.Timeline.States} states with {show.Timeline.Memory / 1e6:F1} MB");
        Check("each jump leads to that moment of the match", wrong == 0, $"{wrong} are wrong");
        Check("a jump back from the end plays on, and one in a pause stands still", goesOn);
        Check("the view and the speed stay as they were", battle.WantedZoom == zoom && battle.Focus == focus && battle.Speed == 16 && battle.Frozen);
        await Click(hud.Part<ReplayBar>().PauseBox.GetCenter(), MouseButton.Left);
        await Until(() => battle.Now.Tick > show.Ticks / 4, 3000);
        Check("after a jump it plays on the same way", !battle.Frozen && Settled() == truth[battle.Match.World.Tick]);
        if (!battle.Frozen) battle.Freeze();

        // ---- The sight of one team ----

        bool more = true;
        foreach (int side in (int[])[0, 1])
        {
            await Click(hud.Part<ReplayBar>().EyeBoxes[side].GetCenter(), MouseButton.Left);
            await Frames(3);
            World world = battle.Match.World;
            int[] own = [.. Enumerable.Range(0, battle.Now.Count).Where(i => world.Alive[i] && world.Team[i] == side)], others = [.. Enumerable.Range(0, battle.Now.Count).Where(i => world.Alive[i] && world.Team[i] != side)];
            more &= !battle.Now.Open && own.All(i => battle.Now.Alive[i]) && others.All(i => battle.Now.Alive[i] == world.Views[side].CanSee(i)) && battle.Now.InSight.Contains(0ul);
            Vector3 home = battle.GroundOf(battle.Map.Home(world.StartOf(1 - side), Mover.Land));
            more &= battle.Fog!.FoundAt(home) < 1 == !battle.Now.Knows(home);
            Shoot($"replay-side-{side}");
        }
        Check("each team can be looked through, with its fog", more);
        await Click(hud.Part<ReplayBar>().EyeBoxes[-1].GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("and all of them again, without what somebody only remembers", battle.Now.Open && !battle.Now.Remembered.AsSpan(0, battle.Now.Count).Contains(true) && battle.Now.InSight.All(row => row == ulong.MaxValue));

        // ---- From right to left ----

        Settings.SetLanguage(Language.Find("ar")!);
        await Frames(4);
        ReplayBar turned = hud.Part<ReplayBar>();
        Shoot("replay-ar");
        bool mirrored = turned.PauseBox.Position.X > turned.EyeBoxes[-1].Position.X;
        Battle straight = battle;
        await Click(new Vector2(turned.Line.Position.X + turned.Line.Size.X * 0.7f, turned.Line.GetCenter().Y), MouseButton.Left);
        await Done(() => Running() != straight && show.Target < 0);
        (battle, hud) = (Running()!, main.Hud!);
        HideWorld(battle);
        Check("in Arabic the match begins at the right end of the line", mirrored && Math.Abs(battle.Now.Tick - 0.3f * show.Ticks) < show.Ticks * 0.005 + 25, $"{mirrored} {battle.Now.Tick} of {show.Ticks}");
        Settings.SetLanguage(Language.Find("en")!);
        await Frames(4);

        // ---- The marks ----

        ReplayBar bar = hud.Part<ReplayBar>();
        Check("the first fight is on the line", bar.Shown.Any(m => m.Text.Contains("First fight")), string.Join("; ", bar.Shown.Select(m => m.Text)));
        Highlight fight = show.Tape.Chronicle.Highlights.First(h => h.Kind == HighlightKind.FirstFight);
        Battle before = battle;
        await Click(bar.Shown[0].Box.GetCenter(), MouseButton.Left);
        await Done(() => Running() != before && show.Target < 0);
        battle = Running()!;
        HideWorld(battle);
        Check("a click on it shows that moment and its place", battle.Now.Tick <= fight.Tick && battle.Now.Tick > fight.Tick - 200 && battle.Focus.DistanceTo(new Vector3(fight.X / 1000f, 0, fight.Y / 1000f)) < 5, $"{battle.Now.Tick} for {fight.Tick}, {battle.Focus} for {fight.X / 1000}, {fight.Y / 1000}");
        await Tap(Key.Escape);
        await Until(() => Running() == null && main.HasScreen, 300);
        Check("Esc leads back to the page", Find<ReplaysScreen>(main).Any() && Running() == null && Saves.Shelf.List().Length == 0);

        // ---- A match that is saved, left, loaded and played on ----

        MatchSetup bases = MatchSetup.Bases(Seed + 1, null, BotLevel.Medium).With("france", "russia");
        battle = main.StartMatch(bases);
        await Frames(4);
        HideWorld(battle);
        battle.SkipTo(900);
        main.ShowHome();
        await Frames(3);
        await Replays.Written;
        Check("a match that was left in its first minute is not kept", Replays.Shelf.List().Length == 1);
        battle = main.StartMatch(bases);
        await Frames(4);
        HideWorld(battle);
        battle.SkipTo(1500);
        string id = battle.Id;
        await Tap(Key.F5);
        await Until(() => Saves.Shelf.QuickSave() != null, 600);
        await Saves.Written;
        battle.SkipTo(1700);
        await Tap(Key.Escape);
        await Frames(3);
        await Press("Leave the match");
        await Until(() => Running() == null, 900);
        await Replays.Written;
        Check("a match that was left later is kept as not finished", Replays.Shelf.List() is [{ Head: { Result: ReplayResult.Left, Ticks: >= 1700 } first }, _] && first.Match == id);
        await Press("CONTINUE");
        battle = await Begun();
        // The base folds up and drives off. An order to a vehicle that is on its way to unfold changes the match at once, and here it comes on a full minute.
        Match open = battle.Match;
        World ground = open.World;
        int centre = Mine(Role.Command), yard = centre < 0 ? 0 : ground.CellOf(centre);
        if (centre >= 0) open.Give(new Command(Battle.Player, OrderKind.FoldUp, 1, -1, [ground.IdOf(centre)]));
        battle.SkipTo(2 * Chronicle.Minute - 2);
        int vehicle = Mine(Role.BaseVehicle);
        int place = vehicle < 0 ? -1 : Enumerable.Range(0, ground.Map.Width * ground.Map.Height).Where(c => open.CheckUnfold(Battle.Player, vehicle, c, false) == Site.Fine).DefaultIfEmpty(-1).MaxBy(c => c < 0 ? 0 : Math.Abs(c % ground.Map.Width - yard % ground.Map.Width) + Math.Abs(c / ground.Map.Width - yard / ground.Map.Width));
        if (place >= 0) open.Give(new Command(Battle.Player, OrderKind.Unfold, place, -1, [ground.IdOf(vehicle)]));
        battle.SkipTo(2 * Chronicle.Minute);
        ulong print = open.Fingerprint();
        if (vehicle >= 0) open.Give(new Command(Battle.Player, OrderKind.Move, yard, -1, [ground.IdOf(vehicle)]));
        Check("an order on a full minute can change the match at once", open.Fingerprint() != print && ground.Tick == 2 * Chronicle.Minute, $"{centre} {vehicle} {place}");
        battle.SkipTo(4000);
        await Frames(3);
        main.ShowHome();
        await Frames(3);
        await Replays.Written;
        list = Replays.Shelf.List();
        Check("going on with it makes the same replay longer", list.Length == 2 && list[0].Head is { Ticks: >= 4000 } longer && longer.Match == id, string.Join(", ", list.Select(e => e.Head?.Ticks)));
        await Press("REPLAYS");
        await Press("Watch");
        battle = await Begun();
        show = battle.Replay!;
        battle.SkipTo(show.Ticks);
        await Until(() => show.Timeline.Reached >= show.Ticks, 3000);
        Check("a match that was loaded in between is one match in its replay", battle.Match.World.Tick == show.Ticks && battle.Match.Fingerprint() == show.Tape.Last && show.Right.Count == show.Ticks / Chronicle.Minute + 1 && show.Timeline.Wrong == null, $"{show.Right.Count} {show.Timeline.Wrong}");
        Check("while it can still be played on, only the own team can be looked through", show.OnlyOwn && !battle.Now.Open && main.Hud!.Part<ReplayBar>().EyeBoxes.Keys.SequenceEqual([0]));
        await Tap(Key.Escape);
        await Until(() => Running() == null, 300);
        // ---- The page ----

        await Press("Lock");
        await Frames(3);
        Check("a replay can be locked", Replays.Shelf.List()[0].Locked && FindButton(main, "Unlock") != null);
        await Press("Delete");
        await Frames(2);
        await Press("Keep it");
        Check("nothing is deleted without a question", Replays.Shelf.List().Length == 2);
        await Press("Delete");
        await Frames(2);
        await Click(Find<Button>(main).Last(b => b.IsVisibleInTree() && b.Text.Equals("Delete", StringComparison.OrdinalIgnoreCase)).GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("and with it, it is", Replays.Shelf.List().Length == 1);
        main.Preview("replays-other");
        await Frames(4);
        Check("one from another version says so, and cannot be watched", Says("This replay is from version 0.14. It does not work in version " + Main.Version + ".") && FindButton(main, "Watch") is { Disabled: true });
        Shoot("replays-other");
        Find<ReplaysScreen>(main).Single().Choose(8);
        await Frames(4);
        Check("so does a damaged one", Says("This replay is damaged.") && FindButton(main, "Watch") is { Disabled: true });
        SampleReplays.Use(0);
        Replays.Shelf.Keep(new ReplayHead { Match = "wild", Map = Map.WaddenSea, Mode = "Bases", Ticks = 5000, Players = [new(0, "egypt"), new(1, "usa", "Easy")] }, new Tape { Setup = MatchSetup.Bases(1, null, BotLevel.Easy).With("egypt", "usa"), Ticks = 5000, Chronicle = new Chronicle { Prints = [1, 2] } });
        main.ShowHome();
        await Frames(4);
        await Press("REPLAYS");
        await Frames(4);
        await Press("Watch");
        await Until(() => Says("This replay is damaged."), 1500);
        Check("one that is whole and shows another match ends on the page, with a sentence", Find<ReplaysScreen>(main).Any() && Running() == null);
        main.ShowHome();
        SampleReplays.Use(0);

        int Mine(Role role) => Enumerable.Range(0, battle.Match.World.Count).FirstOrDefault(i => battle.Match.World.Alive[i] && battle.Match.World.Player[i] == Battle.Player && battle.Match.World.TypeOf(i).Role == role, -1);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        IEnumerable<string> Flags() => Find<PauseScreen.FlagFrame>(main).Where(f => f.IsVisibleInTree()).Select(f => f.Nation.Id);
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && string.Equals(Read(l.Text), text, StringComparison.OrdinalIgnoreCase));
        ulong Settled() { battle.SkipTo(0); return battle.Match.Fingerprint(); }

        async Task<Battle> Begun()
        {
            await Done(() => Running() is { Paused: false } && !main.HasScreen);
            Battle begun = Running()!;
            HideWorld(begun);
            await Frames(4);
            return begun;
        }
    }
}
