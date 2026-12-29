using System.Reflection;
using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=isle2: the walking island beside everything else: saved in the middle of a leg, while it kneels and while it falls, the menu and the photo mode while
// it falls, the last base and its heart in the same moment, and a whole match of it with friends as replay, film and story.
public partial class SelfTest
{
    private async Task CheckIsleSeams()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        MatchSetup With(BotLevel level, params BotLevel?[] who) => MatchSetup.AgainstIsle(Seed, NewCoast.SkerryBay.Title, level, who);
        async Task<Battle> Load()
        {
            Battle old = Running()!;
            await Tap(Key.F9);
            await Done(() => Running() is { } b && b != old && !main.HasScreen && !main.Loads);
            Battle next = Running()!;
            HideWorld(next);
            await Until(() => next.Now.Isle != null, 60);
            return next;
        }
        async Task<bool> Save()
        {
            SaveEntry? before = Saves.Shelf.QuickSave();
            await Tap(Key.F5);
            await Until(() => Saves.Shelf.QuickSave() is { } now && now.Head!.Tick != before?.Head?.Tick, 3000);
            return Saves.Shelf.QuickSave() is { } made && made.Head!.Tick != before?.Head?.Tick;
        }

        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;

        // ---- Saved in everything that it does ----

        Battle battle = main.StartMatch(With(BotLevel.Easy, null, BotLevel.Hard));
        await Frames(4);
        battle.FollowSettings();
        HideWorld(battle);
        foreach (IsleState wanted in (IsleState[])[IsleState.Rises, IsleState.Walks, IsleState.Kneels, IsleState.Sits, IsleState.Shakes])
        {
            Isle isle = battle.Match.Isle!;
            for (int n = 0; n < 900 && isle.State != wanted && battle.Match.Winner < 0; n++) { battle.SkipTo(battle.Match.World.Tick + 20); if (n % 40 == 0) await Frames(1); }
            battle.SkipTo(battle.Match.World.Tick + 45);
            await Frames(3);
            bool saved = await Save();
            IsleView was = battle.Now.Isle!;
            battle = await Load();
            await Frames(3);
            IsleView now = battle.Now.Isle!;
            Check($"saved while it {wanted}, it is the same afterwards", saved && was.State == wanted && now.State == was.State && now.Since == was.Since && now.Place.DistanceTo(was.Place) < 12 && now.Marks.Length <= was.Marks.Length + 6 && now.Lost.SequenceEqual(was.Lost), $"{saved} {was.State} {now.State} {was.Place} {now.Place}");
            Shoot($"isle2-{wanted.ToString().ToLower()}");
        }

        // ---- It falls, and the player does something else ----

        async Task Fell(bool bases)
        {
            battle.Paused = true;
            await Frames(3);
            if (bases) for (int i = 0; i < battle.Match.World.Count; i++) if (battle.Match.World.Alive[i] && battle.Match.World.Player[i] < 2 && battle.Match.World.TypeOf(i).KeepsAlive) remove.Invoke(battle.Match.World, [i, EventKind.Destroyed, -1]);
            battle.Match.LosePart(IslePlan.Heart);
            battle.Paused = false;
            await Until(() => battle.Now.Isle!.FellAt > 0, 60);
        }
        for (int n = 0; n < 400 && battle.Match.Isle!.State != IsleState.Walks; n++) battle.SkipTo(battle.Match.World.Tick + 20);
        await Fell(bases: false);
        await Until(() => battle.HudHidden, 60);
        await Frames(40);
        Transform3D far = battle.Camera.GlobalTransform;
        Check("the view goes to where one sees it fall", battle.HudHidden && battle.Now.Winner < 0);
        bool kept = await Save();
        await Tap(Key.Escape);
        await Frames(4);
        Check("the menu opens meanwhile", main.HasScreen && Fits());
        await Tap(Key.Escape);
        await Frames(4);
        await Tap(Key.P, ctrl: true);
        await Frames(6);
        bool photo = main.Photo != null;
        await Tap(Key.Escape);
        await Frames(6);
        Check("and so does the photo mode, and it closes again", photo && main.Photo == null && !main.HasScreen, $"{photo} {main.Photo} {main.HasScreen}");
        Hold(Key.Right, true);
        await Frames(4);
        Hold(Key.Right, false);
        await Frames(4);
        Check("whoever moves the view has his panels again", !battle.HudHidden && battle.Camera.GlobalPosition.DistanceTo(far.Origin) > 5);
        battle = await Load();
        await Frames(10);
        Check("saved while it falls, it still falls", kept && battle.Now.Isle!.FellAt > 0 && battle.Now.Winner < 0);
        battle.SkipTo(int.MaxValue);
        await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 2000);
        Check("and then it is won", battle.Match.Winner == 0 && Records.Book.Matches.SingleOrDefault() is { Won: true });
        await Replays.Written;

        // ---- The last base and the heart ----

        main.ShowHome();
        await Frames(4);
        battle = main.StartMatch(With(BotLevel.Easy, null, BotLevel.Hard));
        await Frames(4);
        HideWorld(battle);
        for (int n = 0; n < 900 && battle.Match.Isle!.State != IsleState.Walks; n++) { battle.SkipTo(battle.Match.World.Tick + 20); if (n % 40 == 0) await Frames(1); }
        await Fell(bases: true);
        await Frames(30);
        string why = "";
        battle.SkipTo(battle.Now.Isle!.FellAt + IslePlan.FallsFor - 10);
        await Until(() => { if (why == "" && battle.Now.Winner >= 0) why = ResultScreen.Reason(battle); return main.HasScreen; }, 1500);
        await Frames(6);
        Check("the last base and the heart in the same moment: it is won, with a result that says so", battle.Match.Winner == 0 && why == "The island lies in the sea" && Fits() && Inside(), $"{battle.Match.Winner} {why}");
        Shoot("isle2-both");
        await Replays.Written;

        // ---- A whole match, and what one can see of it afterwards ----

        main.ShowHome();
        await Frames(4);
        battle = main.StartMatch(With(BotLevel.Easy, null, BotLevel.Hard, BotLevel.Hard));
        await Frames(4);
        HideWorld(battle);
        // The person draws on: an arrow at the island itself, a ring at home, a cross where it is.
        string Lines() => string.Join(" ", battle.Match.Plans.Select(p => p.Number).Order());
        string Shown() => string.Join(" ", battle.Sketches.Where(s => s.Gone == null).Select(s => s.Number).Order());
        void DrawOn(int n)
        {
            Vector2 at = battle.Now.Isle!.Place, home = battle.GroundOf(battle.Map.Front(battle.Match.World.StartOf(0))) is var g ? new Vector2(g.X, g.Z) : default;
            int[] Cells(params Vector2[] points) => [.. points.Select(battle.CellUnder)];
            if (n % 3 == 0) battle.LayPlan(PlanKind.Go, Cells(home, home.Lerp(at, 0.5f), at));
            else if (n % 3 == 1) battle.LayPlan(PlanKind.Hold, Cells([.. Circle(home, 70)]));
            else battle.LayPlan(PlanKind.Avoid, Cells(at + new Vector2(-50, -50), at + new Vector2(50, 50), at + new Vector2(50, -50), at + new Vector2(-50, 50)));
        }
        bool reloaded = false;
        for (int n = 0, drawn = 0; n < 3000 && battle.Match.Winner < 0; n++)
        {
            if (battle.Match.World.Tick / 1500 >= drawn) { DrawOn(drawn++); await Frames(4); }
            if (!reloaded && battle.Match.World.Tick > 9000 && battle.Match.Plans.Count > 2)
            {
                reloaded = true;
                await Frames(3);
                string before = Lines(), shown = Shown();
                bool wrote = await Save();
                battle = await Load();
                HideWorld(battle);
                await Frames(6);
                Check("after a save and a load the same lines lie there", wrote && before == shown && Lines() == before && Shown() == before, $"{before}; {shown}; {Lines()}; {Shown()}");
            }
            battle.SkipTo(battle.Match.World.Tick + 100);
            await Frames(1);
        }
        await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 3000);
        Match played = battle.Match;
        await Replays.Written;
        Check("a whole match with two computers was played", played.Winner >= 0, $"{played.Winner} after {played.World.Tick / 1200} minutes");
        GD.Print($"      {played.World.Tick / 1200.0:F1} minutes, winner {played.Winner}, act {played.Isle!.Act}, {played.Isle.Gone} parts");
        await Done(() => main.SagaNow() != null);
        await Until(() => Find<Button>(main).Any(b => b.Name == "Story" && b.IsVisibleInTree()), 400);
        await Click(Find<Button>(main).First(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
        await Done(() => Find<StoryPage>(main).Any(p => !p.IsQueuedForDeletion()));
        await Frames(5);
        StoryPage page = Find<StoryPage>(main).Single(p => !p.IsQueuedForDeletion());
        page.Hold(0);
        await Frames(2);
        Vector2? began = page.Map.IslePlace;
        page.Hold(StoryClock.Lasts - 0.2);
        await Frames(2);
        Check("the island goes its way on the map of the story", began is { } first && page.Map.IslePlace is { } last && first.DistanceTo(last) > 100 && last.DistanceTo(new Vector2(played.Isle.X, played.Isle.Y) / 1000) < 2, $"{began} {page.Map.IslePlace}");
        foreach (double at in (double[])[0, 12, StoryClock.Lasts - 0.2]) { page.Hold(at); await Frames(4); Shoot($"isle2-story-{at:F0}"); }
        Check("its story can be told, and nobody can play on from there", Fits() && Inside() && page.PlayKey is null or { Visible: false } or { Disabled: true });
        await Tap(Key.Escape);
        await Frames(4);

        main.ShowHome();
        await Frames(4);
        await Press("REPLAYS");
        await Frames(4);
        await Press("Watch");
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        battle = Running()!;
        HideWorld(battle);
        await Frames(4);
        Showing show = battle.Replay!;
        Check("the newest replay is that match", show.Ticks == played.World.Tick, $"{show.Ticks} {played.World.Tick}");
        var truth = new Dictionary<int, (ulong Print, IsleState State, int X, int Gone, string Lines)>();
        (MatchState again, Projector projector) = Projector.Begin(show.Tape);
        while (again.Match.World.Tick < show.Ticks) { again.Match.World.Events.Clear(); projector.Step(again.Match); truth[again.Match.World.Tick] = (again.Match.Fingerprint(), again.Match.Isle!.State, again.Match.Isle.X, again.Match.Isle.Gone, string.Join(" ", again.Match.Plans.Select(p => p.Number).Order())); }
        Check("played again it ends the same", again.Match.Fingerprint() == played.Fingerprint());
        int wrong = 0;
        foreach (float part in (float[])[0.99f, 0.3f, 0.7f, 0.12f, 0.97f, 0.5f, 0.985f, 0.02f])
        {
            Battle old = battle;
            Rect2 line = main.Hud!.Part<ReplayBar>().Line;
            await Click(new Vector2(line.Position.X + line.Size.X * part, line.GetCenter().Y), MouseButton.Left);
            await Done(() => Running() != old && show.Target < 0);
            battle = Running()!;
            if (!battle.Frozen) battle.Freeze();
            HideWorld(battle);
            await Frames(5);
            var there = truth.GetValueOrDefault(battle.Match.World.Tick);
            if (battle.Match.World.Tick > 0 && there.Print != battle.Match.Fingerprint() || battle.Now.Isle is not { } seen || seen.Gone != (battle.Match.World.Tick == 0 ? 0 : there.Gone) || battle.HudHidden || battle.Match.World.Tick > 0 && (there.Lines != Lines() || Shown() != Lines())) { wrong++; GD.Print($"      {part}: tick {battle.Match.World.Tick}, {battle.Now.Isle?.State} for {there.State}, hidden {battle.HudHidden}, lines {there.Lines}: {Lines()}: {Shown()}"); }
            Shoot($"isle2-replay-{part * 1000:F0}");
        }
        Check("each jump leads to that moment, and its island is as it was", wrong == 0, $"{wrong} are wrong");
        await Tap(Key.P, ctrl: true);
        await Frames(6);
        Check("the photo mode opens in the replay", main.Photo != null);
        await Tap(Key.Escape);
        await Frames(4);
        await Tap(Key.Escape);
        await Until(() => main.HasScreen, 300);
        main.ShowHome();
        await Frames(4);
    }
}
