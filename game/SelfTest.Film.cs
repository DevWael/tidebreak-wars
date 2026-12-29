using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=film: the film of a match that was just played, from the result and from the page of replays. Where its cameras stand, and that every key ends it.
public partial class SelfTest
{
    private async Task CheckFilm()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Hard).With("egypt", "germany") with { PointsToWin = 260 });
        await Frames(4);
        HideWorld(battle);
        await Tap(Key.Q);
        battle.LookAt(Flat(battle.VentPlace(0)));
        await Frames(6);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(0)), MouseButton.Right);
        for (int n = 0; n < 8; n++) await Tap(Key.Period);
        await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 20_000);
        Match played = battle.Match;
        ulong print = played.Fingerprint();
        await Replays.Written;
        int counted = Records.Book.Tally.All.Matches;
        await Done(() => main.SagaNow() != null);
        await Until(() => Find<Button>(main).Any(b => b.Name == "Story" && b.IsVisibleInTree()), 200);
        await Click(Find<Button>(main).Single(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        string[] keys = Keys();
        Check("the story has the film", Find<StoryPage>(main).Any() && FindButton(main, "Film") != null, string.Join(", ", keys));
        Shoot("story-with-film");
        main.FilmSteps = true;

        // ---- Every shot of it ----

        await Press("Film");
        FilmShow film = await Runs();
        FilmWork work = main.FilmWork!;
        // The film waits until all of its scenes are there. Else the opening plays on meanwhile, and no match runs back to the first look.
        film.SetProcess(false);
        work.Show.Pace = 0;
        await Until(() => work.Failed || work.Ready == work.Stages.Length, 20_000);
        film.SetProcess(true);
        Check("all of its scenes are worked out", !work.Failed && work.Script!.Scenes is [{ Kind: SceneKind.Opening }, .., { Kind: SceneKind.End }], work.Wrong ?? $"{work.Stages.Length} scenes");
        GD.Print($"      {work.Script!.Name}: {string.Join(", ", work.Stages.Select(s => $"{s.Scene.Kind} {string.Join("+", s.Shots.Select(shot => shot.Kind))}"))}, {work.Over:F0} s, ready after {work.Times[^1]:F1} s");
        Check("it is as long as it should be", work.Over is > 25 and < 115, $"{work.Over:F0} s");
        Landscape land = Landscape.Of(played.Setup.Map);
        int low = 0, blind = 0, off = 0, moved = 0, looks = 0;
        bool bare = true, still = true;
        foreach (FilmStage stage in work.Stages)
        {
            double begins = stage.Begins;
            foreach (FilmShot shot in stage.Shots)
            {
                double seconds = Math.Min(shot.Seconds, Math.Min(stage.Begins + stage.Lasts, work.Over - 1) - begins);
                foreach (double part in (double[])[0.15, 0.5, 0.9])
                {
                    film.SkipTo(begins + seconds * part);
                    await Frames(3);
                    if (Running() is not { } now || !film.Page.IsInsideTree()) { bare = false; continue; }
                    HideWorld(now);
                    looks++;
                    Vector3 eye = now.Camera.GlobalPosition;
                    float ground = Math.Max(land.HeightAt(eye.X, eye.Z), now.Match.World.Map.Clock.Level(now.Match.World.Tick) / 1000f);
                    if (eye.Y < ground + 0.3f) low++;
                    Eye wanted = shot.At(film.InShot);
                    if (film.Shot == shot && !wanted.Shows(shot.About(shot.TickAt(film.InShot)).Place, 1.05f)) blind++;
                    if (film.Shot == shot && Math.Abs(now.TickNow - Math.Min(shot.TickAt(film.InShot), work.Show.Ticks)) > 30) { off++; GD.Print($"      {stage.Scene.Kind} {shot.Kind} at {film.InShot:F1} s: tick {now.TickNow:F0} and not {shot.TickAt(film.InShot):F0}"); }
                    if (now.Camera.GlobalPosition.DistanceTo(wanted.Place) < 3) moved++;
                    bare &= now.Filmed && !main.HasScreen && !(main.Hud is { } hud && IsInstanceValid(hud) && hud.IsVisibleInTree());
                    still &= now.OrdersGiven == 0 && now.Selected.Count == 0;
                }
                if (stage == work.Stages[0]) Shoot("film-opening");
                begins += seconds;
            }
        }
        Check("the camera is never in the ground or under the sea", low == 0, $"{low} of {looks}");
        Check("what a shot is about is in its picture", blind <= looks / 20, $"{blind} of {looks}");
        Check("the match is where the shot wants it", off <= looks / 20, $"{off} of {looks}");
        Check("the camera stands where the director wants it", moved >= looks * 9 / 10, $"{moved} of {looks}");
        Check("nothing of the interface is in the film", bare);
        film.SkipTo(work.LastBlow + 4);
        await Frames(4);
        Shoot("film-end");
        await Until(() => main.Film == null, 3000);
        await Frames(3);
        Check("it ends by itself and the story is there again", main.HasScreen && Running() == null && Keys().SequenceEqual(keys), string.Join(", ", Keys()));
        Check("it gave no orders and changed nothing that is counted", still && played.Fingerprint() == print && Records.Book.Tally.All.Matches == counted && Replays.Shelf.List().Length == 1 && Saves.Shelf.List().Length == 0);

        // ---- Once more, and away with any key ----

        foreach (Key key in (Key[])[Key.Space, Key.Escape])
        {
            await Press("Film");
            film = await Runs();
            Check("the second time there is nothing to wait for", main.FilmWork == work);
            film.SkipTo(work.MusicAt + 1.5);
            await Frames(3);
            if (key == Key.Space) Shoot("film-title");
            await Tap(key);
            await Until(() => main.Film == null, 300);
            await Frames(3);
            Check($"{key} ends it", main.HasScreen && Keys().SequenceEqual(keys) && Input.MouseMode == Input.MouseModeEnum.Visible);
        }
        // A controller sees every press before the film does.
        PadButton(JoyButton.DpadDown, true);
        PadButton(JoyButton.DpadDown, false);
        await Frames(4);
        await Press("Film");
        film = await Runs();
        film.SkipTo(work.Stages[1].Begins + 1);
        await Frames(6);
        bool runs = main.Film != null;
        PadButton(JoyButton.B, true);
        PadButton(JoyButton.B, false);
        await Until(() => main.Film == null, 300);
        await Frames(4);
        Check("a button of the controller ends it, and only it", runs && main.HasScreen && Keys().SequenceEqual(keys), $"{runs}, {string.Join(", ", Keys())}");
        Check("the sounds are as loud as before", Math.Abs(Mathf.DbToLinear(AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex("Effects"))) - Settings.Volume(2)) < 0.01f);

        // ---- From the page, in Arabic, and away with a click ----

        await Press("Back");
        await Frames(3);
        await Press("Main menu");
        await Frames(3);
        Settings.SetLanguage(Language.Find("ar")!);
        main.ShowHome();
        await Frames(3);
        await Click(FindButton(main, Shown("REPLAYS"))!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        Button from = Find<Button>(main).Single(b => b.Name == "Film" && b.IsVisibleInTree());
        Shoot("replays-with-film-ar");
        await Click(from.GetGlobalRect().GetCenter(), MouseButton.Left);
        film = await Runs();
        work = main.FilmWork!;
        film.SkipTo(work.MusicAt + 1.5);
        await Frames(3);
        Shoot("film-title-ar");
        await Until(() => work.Failed || work.Ready == work.Stages.Length, 20_000);
        film.SkipTo(work.LastBlow + 4);
        await Until(() => film.Stage == work.Stages.Length - 1, 900);
        await Frames(3);
        Shoot("film-end-ar");
        await Click(new Vector2(500, 300), MouseButton.Left);
        await Until(() => main.Film == null, 300);
        await Frames(3);
        Check("from the page of replays it leads back to the page", Find<ReplaysScreen>(main).Any() && Running() == null && main.FilmWork == null);
        Settings.SetLanguage(Language.Find("en")!);
        main.FilmSteps = false;

        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        string[] Keys() => [.. Find<Button>(main).Where(b => b.IsVisibleInTree()).Select(b => b.Text != "" ? b.Text : string.Join(" ", Find<Label>(b).Select(l => l.Text)))];
        async Task<FilmShow> Runs()
        {
            // A slow computer may take its time, but not without any progress.
            var clock = System.Diagnostics.Stopwatch.StartNew();
            float done = -1;
            while (main.Film is not { Stage: >= 0 } && main.FilmWork is not { Failed: true } && clock.Elapsed.TotalSeconds < 60)
            {
                if (main.FilmWork is { } so && so.Done + so.Ready != done) { done = so.Done + so.Ready; clock.Restart(); }
                await Frames(1);
            }
            if (main.Film is not { Stage: >= 0 })
                throw new InvalidOperationException($"There is no film. Work: {(main.FilmWork is { } left ? $"{left.Ready} of {left.Stages.Length} scenes, {left.Wrong ?? "nothing wrong"}" : "none")}; loading: {Find<LoadingScreen>(main).Any()}; mouse at {GetViewport().GetMousePosition()} over {GetViewport().GuiGetHoveredControl()?.Name ?? "nothing"}; key at {Find<Button>(main).FirstOrDefault(b => b.Name == "Film" && b.IsVisibleInTree())?.GetGlobalRect()}; controller: {Pad.InUse}");
            if (Running() is { } first) HideWorld(first);
            await Frames(3);
            return main.Film;
        }
    }
}
