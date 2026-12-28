using System.Reflection;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=scenes: the first and the last minute of a match. That they take nothing from it, that every key ends them, and that the table leads to its moments and back.
public partial class SelfTest
{
    private async Task CheckScenes()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        Main.Curtains = true;
        try
        {
            MatchSetup setup = MatchSetup.Bases(Seed, null, BotLevel.Easy).With("france", "russia");

            // ---- The start ----

            Battle battle = main.StartMatch(setup);
            Check("there is a way in over the coast", battle.PrepareOverture(false), battle.Match.Setup.Map);
            main.OpenStart(battle);
            HideWorld(battle);
            await Frames(8);
            Eye[] way = [.. Enumerable.Range(0, 48).Select(n => battle.Flown!.At(battle.Flown.Lasts * n / 47))];
            Check("the camera never flies into anything", way.All(e => e.Place.Y > Landscape.Of(setup.Map).HeightAt(e.Place.X, e.Place.Z) + 1.5f && e.Place.Y > 1), $"{way.Min(e => e.Place.Y - Landscape.Of(setup.Map).HeightAt(e.Place.X, e.Place.Z)):F1} m at the lowest");
            Check("the match waits for it, and nothing else is on the screen", battle.Opening && battle.Match.World.Tick == 0 && !HudSeen(), $"tick {battle.Match.World.Tick}");
            Shoot("scenes-start");
            await Tap(Key.Space);
            Check("any key ends it at once", !battle.Opening && HudSeen());
            Vector3 place = battle.Camera.GlobalPosition;
            await Until(() => battle.Now.Tick > 20, 120);
            Check("the match runs from its first tick, and the key did nothing else", battle.Now.Tick > 20 && !battle.Paused && !battle.Frozen && battle.Selected.Count == 0);
            Check("the view is where it always is, and does not jump", battle.Camera.GlobalPosition.DistanceTo(place) < 3, $"{battle.Camera.GlobalPosition.DistanceTo(place):F1} m");
            Check("nothing of it is in the match", await SameAsWithout(battle, setup));

            battle = main.StartMatch(setup);
            battle.PrepareOverture(true);
            main.OpenStart(battle);
            HideWorld(battle);
            double lasts = battle.Flown!.Lasts;
            await Until(() => !battle.Opening, 400);
            Check("the second time it is shorter, and ends by itself", !battle.Opening && lasts < 6, $"{lasts:F1} s");
            await Frames(12);
            Check("the panels are back", HudSeen());

            // As a player does it: the button of the menu, and the loading screen.
            main.ShowHome();
            await Frames(3);
            _ = main.TimeLoading("Storm Coast");
            await Done(() => !main.HasScreen && Running() is { Opening: true, Paused: false } || Running() is { Paused: false, Now.Tick: > 0 });
            Check("a match from the menu begins with it too", Running() is { Opening: true, Match.World.Tick: 0 } && !main.HasScreen);
            await Tap(Key.Space);
            battle = main.StartMatch(setup);
            HideWorld(battle);

            // ---- The end ----

            await Until(() => battle.Now.Tick > 60, 200);
            await Raze(battle, 1);
            await Until(() => battle.Ending != null, 120);
            Check("the last blow is seen first, without the table", battle.Ending == Battle.LastPart.Blow && !main.HasScreen && !HudSeen(), battle.Finality);
            ulong print = battle.Match.Fingerprint();
            await Until(() => battle.GloryFor > 2, 500);
            Check("then the flag goes up", battle.Ending == Battle.LastPart.Glory && !main.HasScreen, battle.Finality);
            Shoot("scenes-glory");
            await Until(() => main.HasScreen, 600);
            Check("the table comes by itself, and the field stays behind it", battle.Ending == Battle.LastPart.Field && Find<ResultScreen>(main).Any() && IsInstanceValid(battle) && battle.Camera.Current);
            await Done(() => main.KnowsStory);
            await Frames(50);
            Check("the table fits", Fits() && Inside());
            Check("the scene has changed nothing in the match", battle.Match.Fingerprint() == print);
            Shoot("scenes-table");

            // ---- A moment again, and back ----

            // This one is played to its end, so there is a tape of it.
            battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Hard).With("egypt", "germany") with { PointsToWin = 260 });
            HideWorld(battle);
            await Frames(4);
            battle.Paused = true;
            await Frames(4);
            battle.SkipTo(int.MaxValue);
            battle.Paused = false;
            await Until(() => battle.Ending != null, 120);
            Check("without a base that falls the flag comes soon", battle.Ending != null && battle.Match.Winner == 1, battle.Finality);
            await Until(() => main.HasScreen, 900);
            await Done(() => main.KnowsStory);
            StoryLine line = Find<StoryLine>(main).Single();
            await Until(() => line.Signs.Count > 0, 200);
            await Frames(50);
            Check("the line has its signs, and the table fits", Fits() && Inside() && line.Signs.Count > 0, $"{line.Signs.Count} signs");
            Shoot("scenes-moments");
            (Vector2 at, TidebreakWars.Film.Turn turn) = line.Signs[^1];
            await Click(at, MouseButton.Left);
            await Done(() => !main.HasScreen && Running() is { Replay: not null });
            Battle again = Running()!;
            Check("a click on a sign shows that moment as a replay", again.Replay != null && Math.Abs(again.Now.Tick - turn.Tick) <= 6 * Tide.TicksPerSecond, $"tick {again.Now.Tick} for {turn.Tick}");
            await Frames(6);
            await Tap(Key.Escape);
            await Until(() => Find<ResultScreen>(main).Any(), 120);
            Check("and back there is the table", Find<ResultScreen>(main).Any() && FindButton(main, "Play again") != null && Fits());

            // ---- The living map, its page, and a moment out of it ----

            await Until(() => Find<Button>(main).Any(b => b.Name == "Story" && b.IsVisibleInTree()), 200);
            await Click(Find<Button>(main).Single(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
            StoryPage page = Find<StoryPage>(main).Single();
            Check("a press on the small map opens the story, and it runs", page.Runs && Fits() && Inside() && FindButton(main, "Film") != null);
            await Frames(20);
            double ran = page.Seconds;
            Check("the match runs by", ran > 0.5);
            Rect2 strip = page.Strip.GetGlobalRect();
            await Click(new Vector2(Mathf.Lerp(strip.Position.X, strip.End.X, 0.6f), strip.GetCenter().Y + 20), MouseButton.Left);
            await Frames(3);
            Check("a click on the line holds the moment", !page.Runs && Math.Abs(page.Map.Tick / main.SagaNow()!.Ticks - 0.6) < 0.02, $"{page.Map.Tick:F0} of {main.SagaNow()!.Ticks}");
            await Tap(Key.Right);
            await Frames(2);
            Shoot("story-page");
            double held = page.Map.Tick;
            await Tap(Key.Enter);
            await Done(() => !main.HasScreen && Running() is { Replay: not null });
            Check("one press is that moment as a replay", Math.Abs(Running()!.Now.Tick - held) <= 2 * Tide.TicksPerSecond, $"tick {Running()!.Now.Tick} for {held:F0}");
            await Frames(6);
            await Tap(Key.Escape);
            await Until(() => Find<StoryPage>(main).Any(), 120);
            page = Find<StoryPage>(main).Single();
            Check("back there is the same moment of the story", !page.Runs && Math.Abs(page.Map.Tick - held) < Tide.TicksPerSecond, $"{page.Map.Tick:F0} for {held:F0}");
            await Tap(Key.Escape);
            await Frames(3);
            Check("and then the table", Find<ResultScreen>(main).Any());

            // ---- Ends of their own ----

            foreach (bool sea in (bool[])[true, false])
            {
                battle = main.StartMatch(MatchSetup.Teams(Seed, "Storm Coast", "1v1", BotLevel.Easy).With("france", "russia") with { Harbour = true, Sea = sea ? SeaSpeed.HighWater : SeaSpeed.LowWater });
                HideWorld(battle);
                await Until(() => battle.Now.Tick > 20, 200);
                World world = battle.Match.World;
                Harbour harbour = battle.Match.Harbour!;
                battle.Paused = true;
                await Frames(4);
                int[] near = [.. Enumerable.Range(0, battle.Map.Cells).Where(c => Stands(battle, sea ? Mover.Ship : Mover.Land, c)).OrderBy(c => Math.Pow(c % battle.Map.Width - harbour.Cell % battle.Map.Width, 2) + Math.Pow(c / battle.Map.Width - harbour.Cell / battle.Map.Width, 2)).Where((_, n) => n % 60 == 59).Take(3)];
                foreach (int cell in near) world.Add(world.Types.Find(sea ? "pike" : "bulwark"), 0, cell);
                typeof(Harbour).GetProperty("Holder")!.SetValue(harbour, 0);
                harbour.Held[0] = Harbour.Goal - 1;
                battle.Paused = false;
                await Until(() => battle.GloryFor > 1, 300);
                Vector3[] first = [.. Hulls()];
                await Until(() => battle.GloryFor > 4, 300);
                Vector3[] then = [.. Hulls()];
                // Not all three find room on this piece of water: who does not stays where he was.
                (Vector3 From, Vector3 To)[] sailed = [.. first.Zip(then).Where(p => p.First.DistanceTo(p.Second) > 6)];
                if (sea) Check("the ships sail in a ring around the harbour, and all of them have water under them", sailed.Length >= 2 && battle.Finality.Contains($"{sailed.Length} in a ring") && sailed.All(p => Landscape.Of("Storm Coast").HeightAt(p.To.X, p.To.Z) < battle.WaterLevel - 1.4f), $"{battle.Finality}; {string.Join(", ", sailed)}");
                else Check("where the sea is out the vehicles at the quay sound", battle.Finality.Contains("trucks") && !battle.Finality.Contains(" 0 trucks") && !battle.Finality.Contains("ring"), battle.Finality);
                Shoot($"scenes-harbour-{(sea ? "high" : "low")}");

                IEnumerable<Vector3> Hulls() => Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Kind[i] == Mover.Ship && battle.Now.Team[i] == 0).Select(i => battle.Now.Place[i]);
            }
            battle = main.StartMatch(MatchSetup.Survive(Seed, "Storm Coast", BotLevel.Easy).With("france", "russia"));
            HideWorld(battle);
            await Until(() => battle.Now.Tick > 20, 200);
            battle.Paused = true;
            await Frames(4);
            int home = Enumerable.Range(0, battle.Match.World.Count).First(i => battle.Match.World.Alive[i] && battle.Match.World.TypeOf(i).Role == Role.Command), left = battle.Match.World.Add(battle.Match.World.Types.Find("bulwark"), 1, Enumerable.Range(0, battle.Map.Cells).Where(c => Stands(battle, Mover.Land, c)).MinBy(c => Math.Abs(battle.GroundOf(c).DistanceTo(battle.GroundOf(battle.Match.World.CellOf(home))) - 70)));
            typeof(Survival).GetProperty("Survived")!.SetValue(battle.Match.Survival, Survival.Goal);
            battle.Paused = false;
            await Until(() => main.HasScreen, 100); // he is asked whether he goes on
            await Press("Stop here");
            await Until(() => battle.GloryFor > 0.5, 300);
            float dark = battle.Night?.Dark ?? 0, far = battle.Now.Place[left].DistanceTo(battle.Now.Place[home]);
            await Until(() => battle.GloryFor > 6, 300);
            Check("who held out sees the night go", dark > 0.8f && battle.Night!.Dark < 0.5f, $"{dark:F2} and then {battle.Night?.Dark:F2}");
            Check("and what is left of the last wave leaves", battle.Now.Place[left].DistanceTo(battle.Now.Place[home]) > far + 6, $"{far:F0} m and then {battle.Now.Place[left].DistanceTo(battle.Now.Place[home]):F0} m, {battle.Finality}");
            Shoot("scenes-dawn");

            // ---- In a hurry ----

            battle = main.StartMatch(setup with { Seed = Seed + 1 });
            HideWorld(battle);
            await Until(() => battle.Now.Tick > 40, 200);
            await Raze(battle, 0);
            await Until(() => battle.Ending != null, 120);
            await Tap(Key.Space);
            Check("a key that was meant for the battle does not end the scene", !main.HasScreen);
            await Until(() => battle.EndedFor > 1.4, 120);
            await Tap(Key.Space);
            await Until(() => main.HasScreen, 10);
            Check("the next one brings the table at once", Find<ResultScreen>(main).Any() && !battle.HasWon);
            await Frames(80);
            Shoot("scenes-defeat");
            Main.Curtains = false;
            await Press("Play again");
            await Done(() => Running() is { Paused: false } next && next != battle && !main.HasScreen);
            battle = Running()!;
            Check("the light and the weather are those of the next match", WeatherView.Forced == null && !battle.Opening);
            await Until(() => battle.Now.Tick > 40, 200);
            await Raze(battle, 1);
            await Until(() => main.HasScreen, 60);
            Check("without the scenes the table comes at once, as before", battle.Ending == null && Find<ResultScreen>(main).Any());
        }
        finally { Main.Curtains = null; }

        static bool Stands(Battle battle, Mover mover, int cell) => battle.Map.Has(cell) && !battle.Map.IsBlocked(cell) && !battle.Map.IsBarred(mover, cell) && !battle.Map.IsClosed(mover, cell, battle.Match.World.Tick);
        Battle? Running() => main.GetChildren().OfType<Battle>().FirstOrDefault(b => !b.IsQueuedForDeletion());
        bool HudSeen() => Running() is { HudHidden: false } && main.Hud is { } hud && IsInstanceValid(hud) && hud.IsVisibleInTree() && hud.Modulate.A > 0;

        async Task<bool> SameAsWithout(Battle battle, MatchSetup setup)
        {
            battle.Paused = true;
            await Frames(4);
            var other = new Match(setup);
            foreach ((int tick, Command order) in battle.Match.Log.Where(l => l.Command.Player == Battle.Player).ToArray()) { while (other.World.Tick < tick) other.Step(); other.Give(order); }
            while (other.World.Tick < battle.Match.World.Tick) other.Step();
            return other.Fingerprint() == battle.Match.Fingerprint();
        }

        async Task Raze(Battle battle, int side)
        {
            World world = battle.Match.World;
            MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
            battle.Paused = true;
            await Frames(4);
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == side) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
            battle.Paused = false;
        }
    }
}
