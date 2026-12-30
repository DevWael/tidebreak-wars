using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=eleven: the page with three campaigns, and what only the third one shows: guns that the storm blinds, lamps, the light that goes out and the morning.
public partial class SelfTest
{
    private async Task CheckEleven()
    {
        Campaign.Pretend();
        // All campaigns are always there, in the same places, and one is pressed. The sharp battles stand before them.
        string Open() => string.Join(' ', Find<Button>(main).Where(b => b.Name.ToString().StartsWith("Campaign ") && b.IsVisibleInTree()).Select(b => b.ButtonPressed ? "open" : "shut"));
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowMissions();
            await Frames(5);
            Check($"one campaign is open and the others stand beside it, size {size}", Open() == "shut open shut shut shut" && Fits() && Inside());
            Shoot($"eleven-page-{size}");
            await Click(Find<Button>(main).First(b => b.Name == "Campaign xi").GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(4);
            Check($"a press opens the third one, size {size}", Find<MissionScreen>(main).Single().Chosen is { Id: "xi1" } && Open() == "shut shut shut open shut" && Find<Button>(main).Any(b => b.Name == "xi1") && !Find<Button>(main).Any(b => b.Name == "Mission1") && Fits() && Inside());
            Shoot($"eleven-open-{size}");
        }
        Video.Set(Setting.InterfaceSize, 2);

        async Task<Battle> Play(string id)
        {
            MissionPlan plan = MissionPlan.Find(id)!;
            Battle battle = main.StartMatch(plan.Setup(BotLevel.Easy, plan.Players[0].Base ? BotLevel.Easy : null));
            await Done(() => !battle.Paused);
            HideWorld(battle);
            battle.Pilot = new MissionPilot(battle.Match).Think;
            return battle;
        }
        // Plays on until an event of the mission has happened, or until the match is over.
        async Task<bool> Happens(Battle battle, string id)
        {
            int n = Array.FindIndex(battle.Match.MissionPlan!.Events, e => e.Id == id);
            while (battle.Match.Mission!.Happened[n] < 0 && battle.Match.Winner < 0) { battle.SkipTo(battle.Match.World.Tick + 40); await Frames(1); }
            await Frames(4);
            return battle.Match.Mission.Happened[n] >= 0;
        }

        // ---- The storm ----

        Battle battle = await Play("xi4");
        battle.SkipTo(4 * Tide.TicksPerSecond);
        await Frames(4);
        GunEdges edges = main.Hud!.Part<GunEdges>();
        Check("the ground of the guns has an edge, and they see", edges.Guns is { All: > 0 } seen && seen.See == seen.All, $"{edges.Guns}");
        while (battle.Match.World.Sky.At(battle.Match.World.Tick).Kind != WeatherKind.Sand && battle.Match.World.Tick < 3 * 1200) battle.SkipTo(battle.Match.World.Tick + 20);
        await Frames(4);
        Check("in the storm they see nothing", edges.Guns is { All: > 0, See: 0 }, $"{edges.Guns}");
        await Happens(battle, "hers");
        await Frames(4);
        Check("when they are ours they have no edge any more", edges.Guns.All == 0 && battle.Match.Winner < 0, $"{edges.Guns}");

        // ---- The lamps ----

        battle = await Play("xi3");
        await Happens(battle, "at-a");
        LampModel[] lamps = [.. Find<LampModel>(battle)];
        Check("six lamps stand there, and one of them burns", lamps.Length == 6 && Enumerable.Range(0, 6).Count(n => battle.Match.LampOf(n) == 1) == 1, $"{lamps.Length}");

        // ---- The last night ----

        battle = await Play("xi5");
        await Happens(battle, "sail");
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.Said.Contains("/ 8"), 60);
        Check("the goal counts the boats", goals.Said.Contains("/ 8"), goals.Said);
        Check("the light goes out", await Happens(battle, "out-goes") && battle.Now.IsDark);
        Check("the stove lights it again", await Happens(battle, "lit") && !battle.Now.IsDark);
        Check("the last boat comes home", await Happens(battle, "home-now"));
        await Happens(battle, "won");
        Check("and it is won", battle.Match.Winner == 0, $"{battle.Match.Winner}");
        await Until(() => Find<Button>(main).Any(b => b.Name == "Again" && b.IsVisibleInTree()) || FindButton(main, "Play again") != null, 900);
        await Frames(30);
        Shoot("eleven-won");
        Check("the result fits", Fits() && Inside());
        main.ShowHome();
        await Frames(4);
    }
}
