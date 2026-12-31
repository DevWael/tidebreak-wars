using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=powerbar: the upright bar of the power in all its states, its place in every size and language, and what it costs.
public partial class SelfTest
{
    private async Task CheckPowerBar()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("egypt", "russia") with { StartMoney = 6000 }); // nobody else gives orders
        HideWorld(battle);
        await Frames(6);
        Match match = battle.Match;
        World world = match.World;
        PowerBar bar = main.Hud!.Part<PowerBar>();
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        BaseView own = battle.Base!;
        int Type(string id) => world.Types.Find(id);
        int PowerOf(string id) => world.Types[Type(id)].Power;
        async Task Point(Vector2 at) { Input.WarpMouse(Window(at)); Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(at), GlobalPosition = Window(at) }); await Frames(4); }
        async Task<int> Put(string id)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int home = world.Map.Home(0, Mover.Land), unit = world.Add(Type(id), 0, Enumerable.Range(0, world.Map.Cells).Where(c => world.CanPlace(Type(id), c)).MinBy(c => world.Map.Between(c, home)));
            battle.Paused = false;
            await Until(() => world.Tick > world.Born[unit] + 3, 60);
            await Frames(3);
            return unit;
        }

        int plant = await Put("heat-plant");
        await Put("foundry");
        battle.OpenPage(Tab.Structures);
        await Point(new Vector2(400, 400));
        Check("at rest it shows what is made and used, and nothing that comes", bar.Shown == (own.PowerMade, own.PowerUsed, own.PowerMade, own.PowerUsed) && own.PowerMade > 0 && own.PowerUsed > 0 && !own.LowPower && bar.IsSeen, $"{bar.Shown}");
        await Point(menu.Pictures[Type("foundry")].GetCenter());
        Check("the mouse on a building shows what it would take", bar.Shown.UsedThen == own.PowerUsed - PowerOf("foundry") && bar.Shown.MadeThen == own.PowerMade, $"{bar.Shown}");
        await Point(menu.Pictures[Type("heat-plant")].GetCenter());
        Check("the mouse on a plant shows what it would give", bar.Shown.MadeThen == own.PowerMade + PowerOf("heat-plant") && bar.Shown.UsedThen == own.PowerUsed, $"{bar.Shown}");
        battle.Build(Type("heat-plant"));
        await Until(() => own.Jobs.Count == 1, 60);
        await Frames(3);
        Check("what is in work counts once, also under the mouse", bar.Shown.MadeThen == own.PowerMade + PowerOf("heat-plant"), $"{bar.Shown}");
        await Point(new Vector2(400, 400));
        Check("and stays when the mouse is gone", bar.Shown.MadeThen == own.PowerMade + PowerOf("heat-plant"), $"{bar.Shown}");
        Shoot("power-work");
        battle.CancelJob(Type("heat-plant"));
        await Until(() => own.Jobs.Count == 0, 60);

        // Its place: at the side of the small map where reading begins, as high as the map, in every size. No map gets smaller for it.
        Language.Tongue spoken = Language.Now;
        foreach (string tongue in (string[])["en", "ar"])
        {
            Language.Use(Language.Find(tongue)!);
            foreach (int size in (int[])[0, 2, 4])
            {
                Video.Set(Setting.InterfaceSize, size);
                await Frames(6);
                Rect2 box = bar.Box, cards = menu.Pictures.Values.Aggregate((a, b) => a.Merge(b)), screen = GetViewport().GetVisibleRect(), map = main.Hud!.MapRoom;
                bool beside = tongue == "ar" ? box.Position.X >= map.End.X && box.End.X <= screen.End.X : box.End.X <= map.Position.X;
                Check($"it stands at the side of the map where reading begins, {tongue}, size {size}", beside && main.Hud!.MapFrame.Encloses(box) && box.End.Y >= map.End.Y && box.Position.Y >= 4 && box.End.Y < menu.PageBox(Tab.Structures).Position.Y && cards.End.X <= screen.End.X, $"{box} {cards} {map} {screen}");
                Check($"the map is as large as without it, {tongue}, size {size}", main.Hud!.MapBox.Size.Y > map.Size.Y - 1.5f, $"{main.Hud!.MapBox} in {map}");
                Shoot($"power-{tongue}-{size}");
            }
        }
        Language.Use(spoken);
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(4);

        // Its card, and what it costs.
        await Point(bar.Box.GetCenter());
        Check("its card says made and used", main.Hud!.TipShown?.Tip.Text == T($"{own.PowerUsed} of {own.PowerMade} used."), main.Hud!.TipShown?.Tip.Text ?? "none");
        long before = Stopwatch.GetTimestamp();
        for (int n = 0; n < 2000; n++) bar.Move(0.016);
        double took = Stopwatch.GetElapsedTime(before).TotalMilliseconds / 2000;
        GD.Print($"the power bar takes {took:F4} ms"); // no text
        Check("a picture costs under 0.05 ms", took < 0.05, $"{took:F4} ms");

        // A spy: all is out, the bar knows it and says for how long.
        battle.Paused = true;
        await Frames(3);
        battle.Rest().Wait();
        match.Thefts.Add(new Theft(Loot.Power, 1, 0, world.IdOf(plant), world.Tick, world.Tick + Match.DarkTicks, 0));
        battle.Paused = false;
        await Until(() => own.PowerMade == 0, 60);
        await Point(bar.Box.GetCenter() + Vector2.Down * 5);
        await Frames(3);
        Check("robbed it is dark, and its card says when the power is back", own.DarkFor > 0 && own.PowerGone >= PowerOf("heat-plant") && own.LowPower && main.Hud!.TipShown?.Tip.Text.StartsWith("Back in 0:") == true, $"{own.DarkFor} {own.PowerGone} {main.Hud!.TipShown?.Tip.Text}");
        Shoot("power-dark");
        battle.SkipTo(world.Tick + Match.DarkTicks + 20);
        await Until(() => own.PowerMade > 0, 60);
        Check("then all is as before", own.DarkFor == 0 && own.PowerGone == 0 && !own.LowPower, $"{own.DarkFor} {own.PowerGone}");

        // Too little: the sign on the page of the defences and on what is made.
        await Put("sentinel-turret");
        while (!own.LowPower) await Put("tech-works");
        battle.OpenPage(Tab.Vehicles);
        battle.Build(Type("bulwark"));
        await Until(() => own.Jobs.Count > 0 && own.Jobs[0].State == JobState.Working, 60);
        await Point(new Vector2(400, 400));
        await Frames(4);
        Check("too little power: the defences and the work have its sign", own.DefenceOut && menu.Slowed == 2, $"{own.DefenceOut} {menu.Slowed}");
        Shoot("power-low");
        Check("and where the bar is nearly full the light ends with the glass", PowerBar.Least(1, 0.99f, 180) == 1 && PowerBar.Least(1, 0.5f, 280) is > 0.59f and < 0.61f && PowerBar.Least(0, 1, 180) == 0);
        battle.HideHud();
        await Frames(3);
        Check("it goes with the other panels", !bar.IsSeen);
    }
}
