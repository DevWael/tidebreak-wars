using Godot;
using TidebreakWars.Film;
using TidebreakWars.NewCoast;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=wrecks: sunken ships with everything that comes after them: two hundred of them, a save, a replay with jumps, own coasts. And the camera of the photo
// mode at the walking island, above and below the water. See docs/under-sea.md.
public partial class SelfTest
{
    private async Task CheckWrecks()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task<Battle> Begun(Battle? before = null)
        {
            await Done(() => Running() is { } b && b != before && !main.HasScreen);
            HideWorld(Running()!);
            return Running()!;
        }

        Video.Set(Setting.Effects, 2, save: false);
        string[] only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--what="))?[7..].Split(',') ?? ["sink", "floors", "jumps", "isle", "after"]; // while one works on them
        if (only.Contains("sink")) await SinkAtOnce();
        if (only.Contains("sink")) await SinkMany("Coral Isles", 200); // no text
        if (only.Contains("sink")) await SinkMany(Coast.TitleOf(4711), 12);
        if (only.Contains("sink")) await SinkMany(OwnCoast.TitleOf(OwnSample.Ten), 12);
        if (only.Contains("floors")) await FloorsOfOwnCoasts();
        if (only.Contains("jumps")) await JumpAmongWrecks();
        if (only.Contains("isle")) await PhotoOfIsle();
        if (only.Contains("after")) await AfterIsle();
        main.ShowHome();
        await Frames(5);

        // The first ship of its kind that anybody sees goes down in the same moment: its model is not cut into pieces yet.
        async Task SinkAtOnce()
        {
            Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = "Coral Isles", Sea = SeaSpeed.HighWater }); // no text
            await Frames(8);
            HideWorld(battle);
            World world = battle.Match.World;
            battle.Paused = true;
            await battle.Rest();
            int ship = world.Add(world.Types.Find("groundswell"), 0, world.Map.CellAt(1_150_000, 684_000), quietly: true); // no text
            battle.ReadForShow();
            bool cut = battle.ReadyToBreak(world.TypeOf(ship));
            battle.Wreck(ship);
            battle.Paused = false;
            await Until(() => battle.Breaking.Staying == 1, 400);
            Check("a ship whose model is not cut yet leaves a wreck too", !cut && battle.SunkShips.Count == 1 && battle.Breaking.Staying == 1, $"{cut} {battle.SunkShips.Count} {battle.Breaking.Staying}");
        }

        // So many ships go down, the match is saved and loaded, and the setting for effects changes in between.
        async Task SinkMany(string map, int many)
        {
            string name = many > 100 ? map : MapName.OfCoast(map) is { } own ? own : "an own coast"; // no text
            Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = map, Sea = SeaSpeed.HighWater });
            await Frames(8);
            HideWorld(battle);
            World world = battle.Match.World;
            int[] kinds = [.. world.Types.All.Where(t => t is { Mover: Mover.Ship, IsSnare: false, Cost: > 0 } && Battle.Breaks(t)).Select(t => t.Index)];
            int[] deep = [.. Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.NeverCloses(Mover.Ship, c) && c % 7 == 0)];
            var dice = new Random(many);
            int sunk = 0, last = -1;
            double worst = 0;
            for (int round = 0; sunk < many; round++)
            {
                battle.Paused = true;
                await battle.Rest();
                var ships = new List<int>();
                for (int n = 0; n < 20 && sunk + ships.Count < many; n++)
                    if (world.Add(kinds[dice.Next(kinds.Length)], 0, deep[dice.Next(deep.Length)], quietly: true) is >= 0 and var ship) ships.Add(ship);
                battle.ReadForShow();
                battle.Paused = false;
                await Until(() => ships.All(s => battle.ReadyToBreak(world.TypeOf(s))), 2000);
                battle.Paused = true;
                await battle.Rest();
                foreach (int ship in ships) { last = ship; battle.Wreck(ship); }
                sunk += ships.Count;
                battle.Paused = false;
                int tick = battle.Now.Tick;
                await Until(() => battle.Now.Tick > tick + 4, 200);
                worst = Math.Max(worst, battle.BreakingCost);
            }
            await Until(() => battle.Breaking.All.All(b => b.Way != null), 1000);
            int most = Math.Min(many, Breakage.Kept), lie = Math.Min(many, Breakage.MostStaying);
            Check($"{name}: {many} ships sink, and the last {most} lie there", battle.SunkShips.Count == most && battle.Breaking.Staying == lie && battle.SunkShips[^1].Unit == last, $"{battle.SunkShips.Count} known, {battle.Breaking.Staying} lie there, dearest picture {worst:F1} ms");
            GD.Print($"     dearest picture for all that breaks: {worst:F1} ms");
            Check($"{name}: each lies in the sea, and none twice", battle.SunkShips.DistinctBy(s => (s.Unit, s.Tick)).Count() == most && battle.Breaking.All.Where(b => b.Keeps).All(b => b.Where.Origin.IsFinite()));

            battle.Paused = true;
            await battle.Rest();
            Sunk[] before = [.. battle.SunkShips];
            battle.Paused = false;
            await Tap(Key.S, ctrl: true);
            await Until(() => Saves.Shelf.QuickSave() != null, 600);
            await Tap(Key.O, ctrl: true);
            await Done(() => Running() is { } b && b != battle && !main.HasScreen);
            Check($"{name}: it can be saved and loaded", Running() != battle && !main.HasScreen);
            battle = Running()!;
            HideWorld(battle);
            await Until(() => battle.Breaking.Staying == lie, 1000);
            await Frames(60);
            GD.Print($"     {battle.Breaking.All.Count} things, {battle.Breaking.All.Count(b => b.Way == null)} wait");
            Check($"{name}: a loaded match has the same wrecks", battle.SunkShips.SequenceEqual(before) && battle.Breaking.Staying == lie, $"{battle.SunkShips.Count} known, {battle.Breaking.Staying} lie there of {before.Length}");
            foreach (SaveEntry one in Saves.Shelf.List()) Saves.Shelf.Delete(one.File);
        }

        async Task FloorsOfOwnCoasts()
        {
            var wrong = new List<string>();
            foreach (string map in (string[])[Coast.TitleOf(1), Coast.TitleOf(77), Coast.TitleOf(4711), Coast.TitleOf(99_999), OwnCoast.TitleOf(OwnSample.Ten), SkerryBay.Title])
            {
                Landscape land = Landscape.Of(map);
                SeaFloor floor = await land.Floor.Value!;
                int bad = floor.All.Count(one => one.Size * SeaShapes.HeightOf(one.Kind) is var stands && (!float.IsFinite(stands) || one.Place.X < 0 || one.Place.Z < 0 || one.Place.X > land.MapWide || one.Place.Z > land.MapHigh
                    || one.Place.Y > -1.3f && !SeaShapes.Bends(one.Kind) && stands > 0.56f || one.Place.Y <= -1.4f && !SeaShapes.Bends(one.Kind) && one.Place.Y + stands > -0.3f));
                GD.Print($"     {(map.Length > 40 ? map[..40] : map)}: {floor.Climate}, {floor.Count} things, {floor.Homes.Count} shoals"); // no text
                if (bad > 0 || floor.Count is < 300 or > 90_000) wrong.Add($"{map}: {floor.Count} things, {bad} bad");
            }
            Check("own coasts have a floor of the sea that is in nobody's way", wrong.Count == 0, string.Join("; ", wrong));
        }

        // Computers play a match in which ships go down. Then somebody jumps in it to and fro.
        async Task JumpAmongWrecks()
        {
            MatchSetup setup = MatchSetup.Bases(Seed, BotLevel.Hard, BotLevel.Hard) with { Map = "Great Delta", StartMoney = 20_000 }; // no text
            (ReplayHead head, Tape tape) = await Task.Run(() =>
            {
                var match = new Match(setup);
                var chronicle = new Chronicle();
                chronicle.Note(match);
                int down = 0;
                for (; match.World.Tick < 30 * 60 * Tide.TicksPerSecond && match.Winner < 0 && (down < 25 || match.World.Tick < 6000);)
                {
                    match.World.Events.Clear();
                    match.World.KeepEvents = true;
                    match.Step();
                    chronicle.Note(match);
                    down += match.World.Events.Count(e => e.Kind == EventKind.Destroyed && match.World.Kind[e.Unit] == Mover.Ship && !match.World.TypeOf(e.Unit).IsSnare);
                }
                GD.Print($"     {match.World.Tick} ticks, {down} ships, winner {match.Winner}");
                return (ReplayHead.Of(match, 0, ReplayResult.Left) with { Match = "wrecks" }, Tape.Of(match, chronicle));
            });
            if (Replays.Shelf.Keep(head, tape) is { } trouble) GD.PrintErr(trouble);
            main.WatchForPictures(Replays.Shelf.List()[0].File);
            Battle battle = await Begun(Running());
            Showing show = battle.Replay!;
            await Done(() => show.Timeline.Reached >= show.Ticks);
            Sunk[] all = show.Sunken.Until(int.MaxValue);
            GD.Print($"     {show.Ticks / 1200.0:F1} minutes, {all.Length} ships sank {show.Timeline.Wrong}");
            Check("ships go down in the match of the replay", all.Length > 5, $"{all.Length}");
            var wrong = new List<string>();
            int[] at = [.. all.Select(s => s.Tick).Distinct()];
            int[] wanted = [at[^1], at[^1] - 1, at[at.Length / 2], at[at.Length / 2] - 1, 50, at[^1] + 40, at[0], at[0] - 1, show.Ticks - 30];
            foreach (int tick in wanted)
            {
                battle = await Jump(battle, tick);
                await Compare($"after a jump to {tick}");
            }
            // Where great blows burnt the ground: one early and one late, on the highest dry places near the middle.
            Rules.Map map = battle.Match.World.Map;
            int[] high = [.. Enumerable.Range(0, map.Cells).Where(c => battle.GroundOf(c).Y > 4)], dry = [high[0], high[^1]];
            foreach ((int cell, int tick) in new[] { (dry[0], 400), (dry[1], show.Ticks - 400) }) typeof(BurntList).GetMethod("Add", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(show.Burnt, [new BurntList.Place(tick, map.CentreX(cell), map.CentreY(cell), 30, 1)]);
            var stars = new List<int>();
            foreach (int tick in (int[])[200, show.Ticks / 2, show.Ticks - 100, show.Ticks / 2])
            {
                battle = await Jump(battle, tick);
                stars.Add(battle.Strikes.Marks.Kept.Count(b => dry.Any(c => map.CentreX(c) == b[0] && map.CentreY(c) == b[1])));
            }
            Check("after a jump the ground is burnt where a great blow fell before, and not where one falls later", stars is [0, 1, 2, 1], string.Join(' ', stars));
            // Back to before the first, and then quickly over all of them.
            battle = await Jump(battle, Math.Max(0, at[0] - 100));
            while (battle.Speed < 16) await Tap(Key.Period);
            await Until(() => battle.Now.Tick > at[0] + 200, 3000);
            await Compare("after it has played on");
            // What one side saw, in the picture in which a ship goes down.
            battle = await Jump(battle, at[at.Length / 2] - 1);
            foreach (int side in (int[])[0, 1, -1])
            {
                battle.SeeAs(side);
                await Compare($"as side {side}", side);
            }
            // Somebody changes sides in every picture around the moments in which ships go down.
            foreach (int tick in at.TakeLast(6))
            {
                battle = await Jump(battle, tick - 3);
                for (int n = 0; battle.Now.Tick < Math.Min(tick + 3, show.Ticks) && n < 200; n++) { battle.SeeAs(n % 2 == 0 ? -1 : 0); await Frames(1); }
                battle.SeeAs(-1);
                battle.SeeAs(show.Sunken.Until(tick).Length % 2 - 1);
                await Compare($"changing sides around {tick}", show.Eyes);
            }
            Check("after every jump the wrecks of that moment lie there, each once", wrong.Count == 0, "\n     " + string.Join("\n     ", wrong));

            async Task<Battle> Jump(Battle from, int tick)
            {
                show.JumpTo(tick);
                await Done(() => Running() is { } b && b != from && show.Target < 0);
                Battle next = Running()!;
                HideWorld(next);
                await Frames(4);
                await Until(() => next.Breaking.All.All(b => b.Way != null), 1000);
                return next;
            }

            async Task Compare(string when, int side = -1)
            {
                battle.Paused = false;
                await Until(() => battle.Breaking.Staying >= Math.Min(show.Sunken.Until(battle.Now.Tick).Count(s => side < 0 || (s.Known >> side & 1) != 0), Breakage.MostStaying), 300); // one wreck in each picture
                await Frames(3);
                int now = battle.Now.Tick;
                Sunk[] should = [.. show.Sunken.Until(now).Where(s => side < 0 || (s.Known >> side & 1) != 0).TakeLast(Breakage.Kept)], has = [.. battle.SunkShips];
                string Names(IEnumerable<Sunk> ships) => string.Join(" ", ships.Select(s => $"{s.Unit}@{s.Tick}"));
                bool same = should.Length == has.Length && should.All(s => has.Count(h => h.Unit == s.Unit && Math.Abs(h.Tick - s.Tick) <= 2) == 1);
                if (!same || battle.Breaking.Staying != Math.Min(should.Length, Breakage.MostStaying)) wrong.Add($"{when}, tick {now}: {battle.Breaking.Staying} lie there; known [{Names(has)}] and not [{Names(should)}]");
            }
        }

        async Task PhotoOfIsle()
        {
            Battle battle = main.StartMatch(MatchSetup.AgainstIsle(5, SkerryBay.Title, BotLevel.Easy, [null]), open: true);
            await Frames(8);
            if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots="))) HideWorld(battle);
            foreach ((string what, Func<bool> ready) in ((string, Func<bool>)[])[
                ("sleeps", () => battle.Match.Isle!.State == IsleState.Sleeps), ("walks", () => battle.Match.Isle!.State == IsleState.Walks && battle.Match.World.Tick - battle.Match.Isle.Since > 200),
                ("kneels", () => battle.Match.Isle!.State == IsleState.Sits)])
            {
                battle.Paused = true;
                for (int n = 0; n < 900 && !ready(); n++) battle.SkipTo(battle.Match.World.Tick + 20);
                battle.Paused = false;
                await Frames(4);
                await Until(() => battle.Now.Isle != null, 60);
                main.BeginPhoto();
                PhotoMode photo = main.Photo!;
                await Frames(3);
                IsleView isle = battle.Now.Isle!;
                Vector3 middle = new(isle.Place.X, 0, isle.Place.Y), side = new(isle.Face.Y, 0, -isle.Face.X);
                float belly = IsleView.FloorAt(Landscape.Of(battle.Map), middle.X, middle.Z) + IslePlan.Stands / 1000f * isle.LiftAt(battle.Now.Tick);
                Vector3 from = middle + side * 190 + Vector3.Up * (belly + 9), at = battle.PhotoStep(from, from);
                for (int n = 0; n < 60; n++) at = battle.PhotoStep(at, at - side * 4);
                float left = (at - middle).Dot(side), ahead = (at - middle).Dot(new Vector3(isle.Face.X, 0, isle.Face.Y));
                Check($"the camera of a photo does not fly into the island while it {what}", left > 20 && !IsleView.IsRock(left, at.Y - belly, ahead, 1) || at.Y < belly - 1, $"{left:F0} m from its middle, {at.Y - belly:F0} m over its belly");
                // From above onto its deck, and never through it.
                Vector3 deck = middle + side * 40 + new Vector3(isle.Face.X, 0, isle.Face.Y) * 18;
                at = battle.PhotoStep(deck + Vector3.Up * (belly + 90), deck + Vector3.Up * (belly + 90));
                for (int n = 0; n < 60; n++) at = battle.PhotoStep(at, at + Vector3.Down * 3);
                Check($"and it ends on its deck while it {what}", at.Y > belly + 16, $"{at.Y - belly:F0} m over its belly");
                battle.Camera.GlobalTransform = new Transform3D(Basis.LookingAt(-side), middle + side * 170 + Vector3.Up * (belly + 9));
                Check($"a click on its rock finds the rock while it {what}", battle.PhotoHit(GetViewport().GetVisibleRect().Size / 2) is { } hit && (hit.Place - middle).Dot(side) > 60, $"{(battle.PhotoHit(GetViewport().GetVisibleRect().Size / 2)?.Place - middle)?.Dot(side)}");
                if (what == "walks")
                {
                    Vector3 foot = isle.Feet[2].To;
                    photo.Pose((foot + side * 22) with { Y = battle.WaterLevel - 2.5f }, Mathf.Atan2(side.X, side.Z), 0.12f, 70);
                    await Frames(4);
                    Check("the camera goes under the water beside its leg", battle.Diving is { Under: true } && photo.Eye.Place.Y < battle.WaterLevel - 1, $"{photo.Eye.Place} {battle.WaterLevel:F1}");
                    Shoot("wrecks-isle-below");
                }
                main.EndPhoto();
                await Frames(3);
                Check($"nothing of the photo is left while it {what}", battle.SeaShown && battle.Diving is not { Near: true } && !battle.Paused);
            }
        }

        // The match against the island is over: its story, playing on from a moment of it, and its replay, each with a photo below the water.
        async Task AfterIsle()
        {
            SampleReplays.Use(0);
            Battle battle = main.StartMatch(MatchSetup.AgainstIsle(5, SkerryBay.Title, BotLevel.Easy, [null]));
            await Frames(8);
            HideWorld(battle);
            battle.SkipTo(int.MaxValue);
            await Until(() => battle.Match.Winner >= 0 && main.HasScreen, 20_000);
            await Replays.Written;
            int walked = battle.Match.Isle!.WalkedAt;
            await Done(() => main.SagaNow() != null);
            await Until(() => Find<Button>(main).Any(b => b.Name == "Story" && b.IsVisibleInTree()), 400); // no text
            await Click(Find<Button>(main).First(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left); // no text
            await Done(() => Find<StoryPage>(main).Any(p => !p.IsQueuedForDeletion()));
            await Frames(3);
            StoryPage page = Find<StoryPage>(main).Last(p => !p.IsQueuedForDeletion());
            page.Hold(0);
            await Done(() => page.PlayKey is { Disabled: false }); // the first second is proven at once
            page.Hold(StoryClock.Lasts * 0.5);
            await Frames(2); // the key belongs to the first second until the next picture
            bool waits = page.PlayKey is { Disabled: true } || page.Comeback!.Proven >= (int)page.Map.Tick;
            await Done(() => page.PlayKey is { Disabled: false });
            Check("the match against the island has a story, and one can play on from it as soon as that moment is worked out", waits && page.PlayKey is { Disabled: false } && Fits() && Inside());
            Shoot("wrecks-story");
            int wanted = (int)page.Map.Tick;
            await Tap(Key.Enter);
            await Done(() => Running() is { Replay: null } next && next != battle && !main.HasScreen);
            battle = Running()!;
            HideWorld(battle);
            await Until(() => battle.Now.Isle != null, 60);
            Check("the island is where it was in that moment", battle.WhatIf && Math.Abs(battle.Match.World.Tick - wanted) <= 6 && battle.Now.Isle is { } isle && (isle.State != IsleState.Sleeps || wanted < walked), $"{battle.Now.Isle?.State}, wanted {wanted}, is {battle.Match.World.Tick}, walked {walked}, its own match {battle.WhatIf}, a page over it {main.HasScreen}");
            await Below("while he plays on");

            main.ShowHome();
            await Frames(4);
            await Replays.Written;
            main.WatchForPictures(Replays.Shelf.List()[^1].File);
            battle = await Begun(battle);
            Showing show = battle.Replay!;
            await Done(() => show.Timeline.Done);
            foreach (int tick in (int[])[walked + 300, show.Ticks - 400, walked - 2000])
            {
                Battle before = battle;
                show.JumpTo(tick);
                await Done(() => Running() is { } b && b != before && show.Target < 0);
                battle = Running()!;
                HideWorld(battle);
                await Frames(4);
                Check($"the island of the replay is right after a jump to {tick}", battle.Now.Isle is { } then && (then.State == IsleState.Sleeps) == (tick < walked - IslePlan.RisesFor), $"{battle.Now.Isle?.State}");
                await Below($"in its replay at {tick}");
            }

            // Down beside it, a moment back there, and up again.
            async Task Below(string when)
            {
                double moment = battle.TickNow;
                main.BeginPhoto();
                PhotoMode photo = main.Photo!;
                await Frames(3);
                IsleView isle = photo.Battle.Now.Isle!;
                Vector3 middle = new(isle.Place.X, 0, isle.Place.Y);
                var rim = Enumerable.Range(0, 64).Select(n => middle + new Vector3(Mathf.Sin(n * 0.4f), 0, Mathf.Cos(n * 0.4f)) * (140 + n)).Where(p => battle.WaterLevel - Landscape.Of(battle.Map).HeightAt(p.X, p.Z) > 3).ToArray();
                if (rim.Length > 0)
                {
                    Vector3 place = rim[0] with { Y = battle.WaterLevel - 1.6f };
                    photo.Pose(place, Mathf.Atan2(place.X - middle.X, place.Z - middle.Z), 0, 60);
                    await Frames(4);
                    Check($"a photo below the water beside the island {when}", photo.Battle.Diving is { Under: true } && photo.Eye.Place.DistanceTo(place) < 12, $"{photo.Eye.Place} {place}");
                    await Done(() => photo.Moments.Reached >= Math.Min(moment, photo.Moments.Last) - 1);
                    await Tap(Key.Comma);
                    await Done(() => !photo.Busy);
                    HideWorld(photo.Battle);
                    await Frames(3);
                    Check($"and a second before it {when}", photo.Battle != battle && photo.Battle.Diving is { Under: true } && photo.Battle.Now.Isle != null && photo.Battle.TickNow < moment - 10, $"{photo.Battle.TickNow:F0} {moment:F0}");
                }
                else GD.Print($"     no deep water beside it {when}"); // no text
                await Tap(Key.Escape);
                await Frames(4);
                Check($"nothing of it is left {when}", main.Photo == null && battle.IsInsideTree() && battle.SeaShown && battle.Diving is not { Near: true });
            }
        }
    }
}
