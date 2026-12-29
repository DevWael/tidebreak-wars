using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=twelve: what only the fourth campaign shows: chairs, windows that wake up, a tray under which nobody shoots, the door, the glasses and the way down at the end.
public partial class SelfTest
{
    private async Task CheckTwelve()
    {
        Campaign.Pretend([.. MissionPlan.All.Where(m => m.Campaign == "xii").Select(m => (m.Id, BotLevel.Easy, 800))]);
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowMissions("xii2");
            await Frames(5);
            Check($"the page of the fourth campaign fits, size {size}", Find<MissionScreen>(main).Single().Chosen.Id == "xii2" && Fits() && Inside());
            Shoot($"twelve-page-{size}");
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
        async Task<bool> Happens(Battle battle, string id)
        {
            int n = Array.FindIndex(battle.Match.MissionPlan!.Events, e => e.Id == id);
            while (battle.Match.Mission!.Happened[n] < 0 && battle.Match.Winner < 0) { battle.SkipTo(battle.Match.World.Tick + 40); await Frames(1); }
            await Frames(4);
            return battle.Match.Mission.Happened[n] >= 0;
        }

        // ---- Chairs ----

        Battle battle = await Play("xii1");
        Check("three chairs are put up", await Happens(battle, "three") && Find<ChairModel>(battle).Count() == 5 && Find<ChairModel>(battle).Count(c => c.Visible) >= 3, $"{Find<ChairModel>(battle).Count(c => c.Visible)}");
        Check("Grandma comes in her own cart", await Happens(battle, "shove") && battle.Now.Village is { Clothes: [{ Model: "granny-cart" }, ..] });
        Check("who speaks has a face and a name", battle.Spoken is { } said && Machines.IsPerson(said.Commander.Country) && FaceArt.Of(said.Commander.Country) != null, battle.Spoken?.Commander.Name ?? "nobody");

        // ---- The village ----

        battle = await Play("xii2");
        await Happens(battle, "out");
        Check("at first every window is dark", battle.Now.Village is { All: 5, Windows: 0 });

        // ---- Tea ----

        battle = await Play("xii3");
        Check("the tray goes around with its ring", await Happens(battle, "comes") && battle.Now.Village is { Host: >= 0, Reach: > 40 });

        // ---- The door ----

        battle = await Play("xii5");
        await Happens(battle, "opens");
        battle.SkipTo(battle.Match.World.Tick + 40);
        await Frames(4);
        Check("the door opens", battle.Match.IsOpenNow(battle.Mission!.Things![0]) && Find<DoorModel>(battle).Count() == 1);
        await Happens(battle, "said");
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.Said.Contains("/ 12"), 60);
        Check("the goal counts the glasses", goals.Said.Contains("/ 12"), goals.Said);
        await Happens(battle, "won");
        Check("and it is won", battle.Match.Winner == 0, $"{battle.Match.Winner}");
        await Until(() => Find<Button>(main).Any(b => b.Name == "Again" && b.IsVisibleInTree()) || FindButton(main, "Play again") != null, 900);
        await Frames(30);
        Shoot("twelve-won");
        Check("the result fits", Fits() && Inside());
        main.ShowHome();
        await Frames(4);
    }
}
