using System.Reflection;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=missions: the page by mouse and keys, the first mission with its goals and words, saved and loaded in the middle, won, and the second one lost.
public partial class SelfTest
{
    private async Task CheckMissions()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Campaign.Pretend();
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task<Battle> Begun(Battle? before = null)
        {
            await Done(() => Running() is { } b && b != before && !main.HasScreen);
            Battle battle = Running()!;
            HideWorld(battle);
            return battle;
        }
        async Task Hit(string name)
        {
            await Click(Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(4);
        }
        Button Named(string name) => Find<Button>(main).Single(b => b.Name == name);
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        MissionScreen Page() => Find<MissionScreen>(main).Single();

        // ---- The page ----

        main.ShowHome();
        await Frames(4);
        Check("the first screen has the missions, and it fits", FindButton(main, "Missions") != null && Fits() && Inside());
        await Press("Missions");
        await Frames(4);
        Check("the first mission is chosen, the second one is shut", Page().Chosen.Number == 1 && !Named("Mission1").Disabled && Named("Mission2").Disabled);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowMissions();
            await Frames(5);
            Check($"the page fits, size {size}", Fits() && Inside());
            Shoot($"missions-page-{size}");
        }
        await Tap(Key.Escape);
        await Frames(4);
        Check("Escape goes back to the first screen", Find<HomeScreen>(main).Any());
        await Press("Missions");
        await Frames(4);
        await Hit("Level0");
        Check("the level is remembered", Campaign.Level == BotLevel.Easy);
        await Hit("Start");
        Shoot("missions-loading");
        Battle battle = await Begun();

        // ---- The first mission ----

        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        CommanderCard card = main.Hud.Part<CommanderCard>();
        await Until(() => goals.Panel != null, 60);
        Check("the goal stands at the upper left in a few words", goals.Said == "Take the Mount" && goals.Panel is { Position: { X: < 60, Y: < 60 } }, goals.Said);
        TideClock sea = main.Hud.Part<TideClock>(); // the mission begins in the middle of a tide
        Check("the marker of the sea stands in the phase that is written above it", battle.Tides.From > 0 && Tide.Phase((int)(sea.At * Tide.Cycle)) == battle.Tides.Phase(battle.Now.Tick) && Math.Abs(sea.At * Tide.Cycle - battle.Tides.At(battle.Now.Tick)) < 40, $"{sea.At * Tide.Cycle:F0} {battle.Tides.At(battle.Now.Tick)}");
        Check("without a base there is no build menu", battle.Baseless && battle.Base == null);
        Check("the news stand below the goal", main.Hud.LeftBottom >= goals.Bottom && goals.Bottom > 40);
        battle.SkipTo(6 * Tide.TicksPerSecond);
        await Until(() => battle.Spoken != null, 200);
        Check("the partner speaks", battle.Spoken is { Commander.Name: "Loretta Tarbrook" }, $"{battle.Spoken?.Commander.Name}");
        await Frames(4);
        Shoot("missions-start");
        // The place of the goal comes to lie where the box stands: then the box goes beside it.
        Vector3 goalAt = battle.Now.Duty!.Place!.Value;
        Rect2 corner = card.Box!.Value;
        for (int far = 40; far <= 200 && !(battle.SignAt(goalAt) is { } sign && corner.HasPoint(sign)); far += 10)
            for (int up = 20; up <= 140 && !(battle.SignAt(goalAt) is { } spot && corner.HasPoint(spot)); up += 10) { battle.LookAt(new Vector2(goalAt.X + far, goalAt.Z - up)); await Frames(2); }
        battle.DropSpeech();
        battle.SkipTo(20 * Tide.TicksPerSecond + 10); // the next one speaks
        await Until(() => card.Box != null, 200);
        await Frames(3);
        Shoot("missions-room");
        Check("the box of the speaker makes room for the goal", battle.SignAt(goalAt) is { } under && corner.HasPoint(under) && card.Box is { } moved && !moved.HasPoint(under), $"{battle.SignAt(goalAt)} {corner} {card.Box}");
        battle.LookAt(new Vector2(60, 380));
        await Frames(4);
        bool arrow = !goals.Marked && main.Hud!.Part<GoalMarks>().AtEdge != null;
        if (arrow) await Click(main.Hud!.Part<GoalMarks>().AtEdge!.Value.GetCenter(), MouseButton.Left);
        await Until(() => goals.Marked, 200);
        Check("a press on the arrow at the edge goes to the goal", arrow && goals.Marked);
        battle.LookAt(new Vector2(60, 380));
        await Frames(4);
        bool away = !goals.Marked;
        await Click(goals.Panel!.Value.GetCenter(), MouseButton.Left);
        await Until(() => goals.Marked, 200);
        Check("a click on the goal shows its mark", away && goals.Marked);

        battle.Pilot = new MissionPilot(battle.Match).Think;
        battle.SkipTo(2400);
        await Until(() => goals.Said.StartsWith("Hold"), 60);
        Check("the next goal says how long", goals.Said.StartsWith("Hold the Mount until high water: 1:2") || goals.Said.StartsWith("Hold the Mount until high water: 1:1"), goals.Said);

        // ---- Saved and loaded ----

        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() != null, 300);
        int kept = Saves.Shelf.QuickSave()!.Head!.Tick, later = kept + 900;
        await Frames(20);
        battle.Pilot = null;
        battle.SkipTo(later);
        ulong print = battle.Match.Fingerprint();
        await Tap(Key.F9);
        battle = await Begun(battle);
        if (battle.Frozen) await Tap(Key.P);
        battle.SkipTo(later);
        Check("a loaded mission goes on in the same way", battle.Match.Fingerprint() == print, $"{battle.Match.Fingerprint():X16} {print:X16}");
        goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.Said.StartsWith("Hold"), 60);
        Check("its goal is still on the screen", goals.Said.StartsWith("Hold the Mount until high water"), goals.Said);
        await Tap(Key.Escape);
        await Frames(3);
        Check("a mission is saved when it is left, and none of its keys is red", Find<PauseScreen>(main).Single().Ends == ("Saved by itself", false, false), $"{Find<PauseScreen>(main).Single().Ends}");
        await Press("Load");
        await Frames(3);
        Shoot("missions-saves");
        Check("the saved matches call it by its name", Fits() && Inside() && Saves.Shelf.List().All(s => s.Head?.Mission == "The Mount"), string.Join(", ", Saves.Shelf.List().Select(s => s.Head?.Mission)));
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Until(() => !main.HasScreen, 60);

        // ---- Won ----

        battle.Pilot = new MissionPilot(battle.Match).Think;
        battle.SkipTo(5000);
        await Until(() => goals.Said.StartsWith("Destroy"), 60);
        await Frames(6);
        Shoot("missions-nine");
        Check("then the surprise: the Mount wakes, and the rival is your partner", goals.Said.StartsWith("Destroy the mast") && battle.Match.Mission!.Done[1], goals.Said);
        for (int minute = 5; minute < 45 && battle.Match.Winner < 0; minute++) { battle.SkipTo(minute * 1200); await Frames(1); }
        await Until(() => Has("Onward"), 900);
        await Frames(60);
        Shoot("missions-won");
        Check("it is won, and the next mission is one press away", battle.Match.Winner == 0 && Has("Onward") && Fits() && Inside());
        Check("it is written down with its level", Campaign.Won(MissionPlan.Find("nine1")!) is { Level: BotLevel.Easy, Seconds: > 270 }, $"{Campaign.Won(MissionPlan.Find("nine1")!)}");
        await Until(() => Replays.Shelf.List().Length > 0, 300);
        Check("the replay has the name of the mission", Replays.Shelf.List()[0].Head?.Mission == "The Mount", $"{Replays.Shelf.List().FirstOrDefault()?.Head?.Mission}");
        await Hit("Onward");
        Check("that leads to the briefing of the second one, which is open now", Page().Chosen.Number == 2 && !Named("Mission2").Disabled && Fits() && Inside());
        Shoot("missions-second");
        Campaign.Level = BotLevel.Hard;
        Campaign.Pretend(("nine1", BotLevel.Hard, 900), ("nine1", BotLevel.Easy, 100), ("nine1", BotLevel.Hard, 950));
        Check("a win on a lower level or a slower one changes nothing", Campaign.Won(MissionPlan.Find("nine1")!) == (BotLevel.Hard, 900));

        // ---- The second one, lost ----

        await Hit("Start");
        battle = await Begun(battle);
        goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.Said != "", 60);
        Check("the toll is a goal with a sum, and there is a base", !battle.Baseless && battle.Base != null && goals.Said.StartsWith("Save money for the toll ") && goals.Said.EndsWith("/ 10,000"), goals.Said);
        battle.SkipTo(8 * Tide.TicksPerSecond);
        await Until(() => battle.Spoken != null, 200);
        await Frames(12);
        Check("the machine speaks", battle.Spoken is { Commander.Name: "Station Nine", Nation: null }, $"{battle.Spoken?.Commander.Name}");
        Shoot("missions-toll");
        battle.Paused = true;
        await Frames(3);
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        World world = battle.Match.World;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == Battle.Player) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
        battle.Paused = false;
        await Until(() => Has("Again"), 900);
        await Frames(60);
        Shoot("missions-lost");
        Check("without a base it is lost, says why, and can be tried again", battle.Match.Winner == 1 && battle.WhyLost == "Your base is lost." && !Has("Onward") && FindButton(main, "Play again") != null && Fits() && Inside());
        await Hit("Again");
        Battle again = await Begun(battle);
        Check("it begins from the start", again.Now.Tick < 200 && again.Mission?.Id == "nine2");
        await Tap(Key.Escape);
        await Frames(3);
        Shoot("missions-pause");
        Check("the pause screen fits", Fits() && Inside());
        await Leave();
    }
}
