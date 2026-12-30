using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=sharp: the sharp battles by mouse and keys: the page, a battle that waits for the first order, its stars, the key that begins it anew, lost, won and kept.
public partial class SelfTest
{
    private async Task CheckSharp()
    {
        Campaign.PretendStars();
        Battle? Now() => main.GetChildren().OfType<Battle>().FirstOrDefault(b => !b.IsQueuedForDeletion());
        MissionScreen Page() => Find<MissionScreen>(main).Single();
        Button Named(string name) => Find<Button>(main).First(b => b.Name == name && b.IsVisibleInTree());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        async Task Hit(string name) { await Click(Named(name).GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }

        // ---- The page ----

        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowMissions();
            await Frames(5);
            await Hit("Campaign sharp");
            Check($"the sharp battles stand beside the campaigns, none is locked, size {size}", Page().Chosen == MissionPlan.Sharp[0] && MissionPlan.Sharp.All(b => Has($"Sharp{b.Number}") && !Named($"Sharp{b.Number}").Disabled));
            Check($"the page fits, size {size}", Fits() && Inside());
            Shoot($"sharp-page-{size}");
            await Hit($"Sharp{MissionPlan.Sharp.Length}");
            Check($"the last one can be chosen at once, size {size}", Page().Chosen == MissionPlan.Sharp[^1] && Fits() && Inside());
        }
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
        foreach (MissionPlan each in MissionPlan.Sharp)
        {
            await Hit($"Sharp{each.Number}");
            if (!Fits() || !Inside() || ((string[])["", "-won"]).Any(end => !ResourceLoader.Exists($"res://assets/menu/mission-{each.Id}{end}.webp"))) Check($"{each.Id} fits and has its own two pictures", false);
        }

        // ---- It waits for the first order ----

        await Hit("Sharp1");
        await Hit("Start");
        await Until(() => Now() is { Paused: false } && !main.HasScreen, 1500);
        Battle battle = Now()!;
        HideWorld(battle);
        await Frames(30);
        Check("it stands still until the first order", battle.Frozen && battle.Now.Tick < 12, $"{battle.Now.Tick}");
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.StarsSaid.Length == 2, 100);
        Check("the stars stand below the goal, with what they count", goals.StarsSaid.SequenceEqual(["0 / 2", "0 / 6"]), string.Join(", ", goals.StarsSaid));
        Shoot("sharp-begin");
        await Tap(Key.Q);
        await Tap(Key.S);
        await Until(() => battle.Now.Tick > 10, 100);
        Check("with it the time begins", !battle.Frozen && battle.Now.Tick > 10);

        // ---- One key begins it anew ----

        battle.SkipTo(30 * Tide.TicksPerSecond);
        await Frames(3);
        ulong from = Time.GetTicksMsec();
        await Tap(Key.R);
        await Until(() => Now() is { } next && next != battle && !next.Paused, 600);
        ulong took = Time.GetTicksMsec() - from;
        Battle again = Now()!;
        Check("one key begins it anew, without the loading screen", again != battle && again.Now.Tick < 12 && again.Mission?.Id == battle.Mission!.Id && !main.HasScreen, $"{took} ms");
        GD.Print($"     begun anew after {took} ms");

        // ---- Lost, and once more ----

        HideWorld(again);
        if (again.Frozen) again.Freeze();
        again.SkipTo(int.MaxValue);
        await Until(() => Has("Again"), 900);
        await Frames(6);
        Check("who does nothing loses, wins no star, and is told why", again.Match.Winner == 1 && Campaign.Stars == 0 && again.WhyLost != "" && !Has("Onward") && Fits() && Inside());
        Shoot("sharp-lost");
        await Tap(Key.R);
        await Until(() => Now() is { } next && next != again && !next.Paused, 600);
        Check("the same key works there", Now() is { Now.Tick: < 12 } && !main.HasScreen);

        // The photo mode in the middle of a battle has the keys for itself, and after it everything is as before.
        again = Now()!;
        HideWorld(again);
        if (again.Frozen) again.Freeze();
        again.SkipTo(20 * Tide.TicksPerSecond);
        await Tap(Key.P, ctrl: true);
        await Until(() => main.Photo != null, 200);
        bool photo = main.Photo != null;
        await Tap(Key.R);
        await Frames(20);
        Check("in the photo mode the key does nothing", photo && main.Photo != null && Now() == again);
        await Tap(Key.Escape);
        await Until(() => main.Photo == null && !again.Paused, 200);
        await Tap(Key.R);
        await Until(() => Now() is { } next && next != again && !next.Paused, 600);
        Check("after the photo mode it begins anew", main.Photo == null && Now() is { Now.Tick: < 12 } && Now() != again && !main.HasScreen);
        if (Now()!.Frozen) Now()!.Freeze();
        Now()!.SkipTo(11 * Tide.TicksPerSecond);
        await Until(() => Now()!.WorthSaving, 200);
        await Tap(Key.Escape);
        await Frames(4);
        Check("a sharp battle that is left is saved, but one that begins anew is not", Find<PauseScreen>(main).Single().Ends == ("Saved by itself", false, true), $"{Find<PauseScreen>(main).Single().Ends}");
        Shoot("sharp-pause");
        await Tap(Key.Escape);
        await Frames(3);
        await Tap(Key.R);
        await Frames(3);
        await Until(() => Now() is { Paused: false, Now.Tick: < 12 }, 600);

        // Also while the end is still played.
        again = Now()!;
        HideWorld(again);
        Main.Curtains = true;
        if (again.Frozen) again.Freeze();
        again.SkipTo(int.MaxValue);
        await Until(() => again.Ending != null, 300);
        bool played = again.Ending != null;
        await Tap(Key.R);
        await Until(() => Now() is { } next && next != again && !next.Paused, 600);
        Main.Curtains = false;
        Check("and while the end is played", played && Now() is { Now.Tick: < 12 } && !main.HasScreen);

        // ---- Won with the obvious, then with the trick ----

        foreach ((SharpWay way, int stars) in ((SharpWay, int)[])[(SharpWay.Plain, 1), (SharpWay.Trick, 7)])
        {
            battle = Now()!;
            HideWorld(battle);
            battle.Pilot = new SharpPilot(battle.Match, way).Think;
            if (battle.Frozen) battle.Freeze();
            battle.SkipTo(int.MaxValue);
            await Until(() => Has("Onward"), 900);
            await Frames(50);
            Check($"{way}: the stars are won and written down", battle.Match.Winner == 0 && Campaign.StarsOf(battle.Mission!) == stars && Campaign.NewStars == (stars == 7 ? 6 : 1), $"{Campaign.StarsOf(battle.Mission!)} {Campaign.NewStars}");
            Check($"{way}: the result fits", Fits() && Inside());
            Shoot($"sharp-{way}");
            if (stars == 7) break;
            await Hit("Again");
            await Until(() => Now() is { } next && next != battle && !next.Paused, 600);
        }
        await Until(() => Replays.Shelf.List().Length > 0, 300);
        Check("the replay has the name of the battle", Replays.Shelf.List().FirstOrDefault()?.Head?.Mission == battle.Mission!.Title, $"{Replays.Shelf.List().FirstOrDefault()?.Head?.Mission}");
        await Hit("Missions");
        Check("on the page it has its three stars", Page().Chosen == battle.Mission && Campaign.Stars == 3 && Fits());
        Shoot("sharp-kept");
        main.ShowHome();
        await Frames(4);
    }
}
