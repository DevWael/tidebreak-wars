using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Screens
{
    /// <summary>Much is ordered and the money does not reach: one thing is made, and the others wait. See docs/arrive-together.md.</summary>
    private async Task ShortOfMoney()
    {
        if (!Wants("short")) return;
        Open(MatchSetup.Bases(5, null, BotLevel.Easy) with { MapKnown = true });
        RenderingServer.RenderLoopEnabled = false; // needs --fixed-fps: only the frames of the picture are drawn
        World world = _battle.Match.World;
        PlayerState player = _battle.Match.Players[Battle.Player];
        int home = world.Map.Home(0, Mover.Land);
        foreach (string id in (string[])["heat-plant", "heat-plant", "heat-plant", "drill-hall", "foundry", "foundry", "foundry", "oil", "oil"]) // no text
        {
            int type = id == "oil" ? _battle.Match.Own(0, Role.OilRefinery) : Type(id); // no text
            world.Add(type, 0, Enumerable.Range(0, Map.Cells).Where(c => world.CanPlace(type, c)).MinBy(c => world.Map.Between(c, home)));
        }
        _battle.LookFrom(Home + new Vector2(14, 6), 150, 0);
        await Pass(8);
        _battle.OpenPage(Tab.Vehicles);
        player.Money = 300;
        BaseView own = _battle.Base!;
        foreach (int type in own.Offers(Tab.Vehicles).Where(t => own.Lack[t] == Lack.None && world.Types[t].Upgrade == null).Take(3)) { _battle.Build(type); await Pass(1); }
        await Pass(40);
        await Mouse(960, 560);
        RenderingServer.RenderLoopEnabled = true;
        await Frames(6);
        await Save("short");
        GD.Print(string.Join("; ", _battle.Base!.Jobs));
    }
}
