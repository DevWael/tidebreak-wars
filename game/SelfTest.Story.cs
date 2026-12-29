using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The story of a match beyond its first look (that is in SelfTest.Scenes.cs): playing on from a moment, the page of replays, a match that still goes on, hands and languages.
public sealed partial class SelfTest
{
    private async Task CheckStory()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        try
        {
            Battle battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Hard).With("egypt", "germany") with { PointsToWin = 260 });
            await Frames(4);
            HideWorld(battle);
            battle.SkipTo(int.MaxValue);
            await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 20_000);
            await Replays.Written;
            int counted = Records.Book.Tally.All.Matches;
            await Open();
            StoryPage page = Page();
            Check("in a match about vents the line shows the points", main.SagaNow()!.Strength[^1].Max() >= battle.Match.Points.Max() - 3 * Tide.TicksPerSecond && battle.Match.Points.Max() > 250 * Tide.TicksPerSecond && main.SagaNow()!.Places.Length > 0, $"{string.Join(", ", main.SagaNow()!.Strength[^1])}; {string.Join(", ", battle.Match.Points)}; {main.SagaNow()!.Places.Length} vents");

            // ---- To play on ----

            page.Hold(StoryClock.Lasts - 0.2);
            page.Toggle();
            await Until(() => !page.Runs, 400);
            Check("after its end it rests where the match turned", !page.Runs && Math.Abs(page.Seconds - page.Map.Turned) < 0.05 && page.Map.Turned > 0, $"{page.Seconds:F1} for {page.Map.Turned:F1}");
            page.Hold(12);
            await Done(() => page.PlayKey is { Disabled: false });
            Check("one can play on from there", page.PlayKey is { Disabled: false } && Fits() && Inside());
            Shoot("story-play");
            int wanted = (int)page.Map.Tick;
            // Three ships went down: one before that moment that he saw, one that only the enemy saw, and one afterwards.
            int hull = Enumerable.Range(0, battle.Match.World.Types.Count).First(t => battle.Match.World.Types[t] is { Mover: Mover.Ship, IsSnare: false });
            var down = (List<Sunk>)typeof(SunkList).GetField("_all", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(main.FilmWork!.Show.Sunken)!;
            lock (down) { down.Clear(); foreach ((int when, long known) in ((int, long)[])[(wanted - 50, 1), (wanted - 40, 2), (wanted + 400, 3)]) down.Add(new Sunk(hull, 1, 1, 800_000, 800_000, 0, 1000, 5, when, when, known)); }
            await Tap(Key.Enter); // the golden key
            await Done(() => Running() is { Replay: null } next && next != battle && !main.HasScreen);
            Battle again = Running()!;
            await Until(() => again.Frozen, 60);
            Check("it is the match of that moment, and it waits for the first order", again.WhatIf && Math.Abs(again.Match.World.Tick - wanted) <= 6 && again.Frozen && again.Match.Winner < 0 && again.Match.Log.Count > 0, $"tick {again.Match.World.Tick} for {wanted}, stands still: {again.Frozen}");
            Check("the ships that he had seen go down before it lie there again, and no others", again.SunkShips is [{ } lies] && lies.Tick == wanted - 50, $"{again.SunkShips.Count}");
            Shoot("story-played-on");
            HideWorld(again);
            int thought = again.Match.Log.Count(o => o.Command.Player == 1);
            await Tap(Key.P);
            await Until(() => again.Match.World.Tick > wanted + 200, 2000);
            Check("it goes on, and the computer thinks", again.Match.World.Tick > wanted + 200 && again.Match.Log.Count(o => o.Command.Player == 1) > thought, $"{again.Match.World.Tick}, {again.Match.Log.Count(o => o.Command.Player == 1)} orders after {thought}");
            Check("it cannot be saved", !again.CanSave && again.Unfilled().Length == 0, string.Join(", ", again.Unfilled()));
            again.SkipTo(int.MaxValue);
            await Until(() => again.Match.Winner >= 0 && main.HasScreen, 20_000);
            await Replays.Written;
            Check("it counts nowhere, and has a replay of its own", Records.Book.Tally.All.Matches == counted && Replays.Shelf.List().Length == 2, $"{Records.Book.Tally.All.Matches} for {counted}, {Replays.Shelf.List().Length} replays");
            await Open();
            page = Page();
            await Done(() => page.Comeback is { Done: true });
            Check("and a story of its own, from its first second on", page.Comeback is { Wrong: null } && page.Comeback.Proven >= main.SagaNow()!.Ticks, page.Comeback?.Wrong ?? "");

            // ---- With a controller ----

            page.Hold(5);
            PadButton(JoyButton.DpadDown, true);
            PadButton(JoyButton.DpadDown, false);
            await Frames(6);
            for (int n = 0; n < 8 && !page.Strip.GetGlobalRect().HasPoint(GetViewport().GetMousePosition()); n++) { PadButton(JoyButton.DpadDown, true); PadButton(JoyButton.DpadDown, false); await Frames(6); }
            double before = page.Map.Tick;
            PadButton(JoyButton.DpadRight, true);
            PadButton(JoyButton.DpadRight, false);
            await Frames(6);
            double moved = page.Map.Tick;
            Check("the cross of a controller pulls the line", page.Strip.GetGlobalRect().HasPoint(GetViewport().GetMousePosition()) && moved > before + 5, $"{before:F0} to {moved:F0}");
            PadButton(JoyButton.A, true);
            PadButton(JoyButton.A, false);
            await Frames(6);
            Check("and a press leaves it there", Math.Abs(page.Map.Tick - moved) < 2, $"{page.Map.Tick:F0}");
            PadButton(JoyButton.B, true);
            PadButton(JoyButton.B, false);
            await Until(() => Find<ResultScreen>(main).Any(), 60);
            Check("B leads back to the table", Find<ResultScreen>(main).Any());

            // ---- Friends who have watched still sit there ----

            Together.Table alone = TogetherScreen.FirstTable();
            Together.Session session = Together.Session.Host(new Together.UdpCarrier(onlyHere: true), Identity.Passport, alone with { Chairs = [.. alone.Chairs.Select((c, n) => new Together.Chair(n == 0 ? Together.ChairKind.Open : n == 1 ? Together.ChairKind.Computer : Together.ChairKind.Closed, n % 2))] }, version: Main.Version);
            await Done(() => session.Stage == Together.Stage.Table && session.Start(Seed));
            await Done(() => { session.Look(); return session.TakeArrival() != null; });
            session.Loaded();
            main.RunForPictures(session);
            await Open();
            Check("nobody plays on from a moment as long as friends sit with him: that would throw them out", Page().PlayKey == null && main.Friends == session && session.Stage == Together.Stage.Playing);
            await Tap(Key.Escape);
            await Until(() => Find<ResultScreen>(main).Any(), 60);

            // ---- From the page of replays, in Arabic and with the largest letters ----

            Input.ParseInputEvent(new InputEventMouseMotion { Position = new Vector2(300, 300), GlobalPosition = new Vector2(300, 300), Relative = new Vector2(40, 0) });
            await Frames(3);
            main.ShowHome();
            await Frames(3);
            await Press("REPLAYS");
            await Frames(3);
            foreach ((string tongue, int size) in ((string, int)[])[("ar", 2), ("de", 4), ("ar", 4), ("en", 2)])
            {
                Settings.SetLanguage(Language.Find(tongue)!);
                Video.Set(Setting.InterfaceSize, size);
                main.ShowHome();
                await Frames(3);
                await Press("REPLAYS");
                await Frames(4);
                await Open(page: true);
                page = Page();
                page.Hold(9);
                await Frames(4);
                Check($"the story of a replay fits in {tongue} at size {size}", Fits() && Inside() && page.Map.Sheet.Size.Y > 200, $"{page.Map.Sheet.Size}");
                Shoot($"story-{tongue}-{size}");
                double now = page.Map.Tick;
                await Tap(Key.Left);
                await Frames(2);
                Check("the left key goes left on the line", tongue == "ar" ? page.Map.Tick > now : page.Map.Tick < now);
                await Tap(Key.Escape);
                await Until(() => Find<ReplaysScreen>(main).Any(), 60);
            }
            Check("back there is the page of replays, and nothing is left of it", Find<ReplaysScreen>(main).Any() && main.FilmWork == null && main.SagaNow() == null);

            // ---- A match that can still go on ----

            battle = main.StartMatch(MatchSetup.Teams(Seed, "Wadden Sea", "1v1", BotLevel.Hard, person: true));
            await Frames(4);
            HideWorld(battle);
            battle.SkipTo(5 * Chronicle.Minute);
            await Frames(3);
            await Tap(Key.F5);
            await Done(() => Saves.Shelf.List().Any(s => s.Head?.Tick >= 5 * Chronicle.Minute));
            main.ShowHome();
            await Frames(3);
            await Replays.Written;
            await Press("REPLAYS");
            await Frames(3);
            await Open(page: true);
            page = Page();
            page.Hold(15);
            await Frames(3);
            var saga = main.SagaNow()!;
            Check("of a match that goes on only the own side is known, and nobody plays on from here", saga.Chart.Eyes == 0 && saga.Turned == null && saga.Signs.Length == 0 && page.PlayKey == null && saga.Chart.Money.All(m => m.Skip(1).All(v => v < 0)));
            Shoot("story-goes-on");
        }
        finally { Settings.SetLanguage(Language.Find("en")!); Video.Set(Setting.InterfaceSize, 2); }

        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        StoryPage Page() => Find<StoryPage>(main).Single(p => !p.IsQueuedForDeletion());

        async Task Open(bool page = false)
        {
            if (!page) await Done(() => main.SagaNow() != null);
            await Until(() => Find<Button>(main).Any(b => b.Name == "Story" && b.IsVisibleInTree()), 400);
            await Click(Find<Button>(main).First(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Done(() => Find<StoryPage>(main).Any(p => !p.IsQueuedForDeletion()));
            await Frames(3);
        }
    }
}
