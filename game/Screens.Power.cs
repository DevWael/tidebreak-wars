using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The bar of the power in all its states, by day and at night. --only=power or power-night; --set=InterfaceSize:4 for the largest text.</summary>
public partial class Screens
{
    private async Task PowerStates()
    {
        foreach (DayChoice day in (DayChoice[])[DayChoice.Day, DayChoice.Night])
        {
            string end = day == DayChoice.Night ? "-night" : "";
            if (!Wants("power" + end)) continue;
            string? states = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--states="))?[9..]; // --states=25: only the second and the fifth
            Open(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy) with { Hour = day });
            Settings.Set(Habit.Hints, false);
            _battle.SkipTo(600);
            _battle.LookFrom(Home + new Vector2(14, 6), 150, 0);
            await Pass(1);
            Match match = _battle.Match;
            World world = match.World;
            PlayerState player = match.Players[Battle.Player];
            BuildMenu menu = main.Hud!.Part<BuildMenu>();
            int home = world.Map.Home(0, Mover.Land);
            player.Queue.Clear();
            player.Money = 9000;
            _battle.OpenPage(Tab.Structures);
            void Add(string id) => world.Add(Type(id), 0, Enumerable.Range(0, Map.Cells).Where(c => world.CanPlace(Type(id), c)).MinBy(c => world.Map.Between(c, home)));
            async Task Point(string? id) { Vector2 at = id != null && menu.Pictures.TryGetValue(Type(id), out Rect2 box) ? box.GetCenter() : new Vector2(960, 470); await Mouse(at.X, at.Y); await Pass(1); }

            foreach (string id in (string[])["heat-plant", "heat-plant", "heat-plant", "drill-hall", "foundry", "tech-works", "airfield", "sentinel-turret", "sentinel-turret"]) Add(id);
            await Pass(1);
            GD.PrintErr($"power {player.PowerMade} {player.PowerUsed}");
            async Task Save(string name) { if (states == null || states.Contains(name[6])) await this.Save(name); }
            await Point(null);
            await Save("power-1-enough" + end);
            await Point("foundry"); // what it would take
            await Save("power-2-takes" + end);
            await Point("heat-plant"); // what it would give
            await Save("power-3-gives" + end);
            await Point(null);
            for (int n = 0; n < 40 && player.PowerMade - player.PowerUsed > 12; n++) { Add("tech-works"); await Frames(6); if (player.PowerMade - player.PowerUsed < 30) break; }
            for (int n = 0; n < 20 && (player.PowerMade - player.PowerUsed) * 8 >= player.PowerMade; n++) { Add("sentinel-turret"); await Frames(6); }
            await Pass(1);
            await Save("power-4-near" + end);
            Add("foundry"); Add("tech-works");
            _battle.OpenPage(Tab.Vehicles);
            _battle.Build(Type("bulwark"));
            await Pass(2);
            await Save("power-5-low" + end);
            match.Thefts.Add(new Theft(Loot.Power, 1, 0, 0, world.Tick, world.Tick + Match.DarkTicks, 0));
            await Pass(2);
            await Save("power-6-dark" + end);
        }
    }
}
