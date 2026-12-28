using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// With --only=rebuild: a side that cannot make units any more shows its last buildings, and the small map marks them once.
public partial class SelfTest
{
    private async Task CheckLastStand()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "china"));
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        int foe = Enumerable.Range(0, battle.Match.Setup.Players.Length).First(p => battle.Match.Setup.Players[p].Side != battle.Side), side = battle.Match.Setup.Players[foe].Side;
        int command = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == foe && world.TypeOf(i).Role == Role.Command);
        int home = world.CellOf(command), type = battle.Match.Own(foe, Role.Barracks), wide = world.Map.Width;
        int cell = Enumerable.Range(0, world.Map.Cells).Where(c => battle.Match.CheckPlace(foe, type, c, false) == Site.Fine).MinBy(c => Math.Abs(c % wide - home % wide) + Math.Abs(c / wide - home / wide));
        int barracks = world.Add(type, (byte)foe, cell);
        battle.SkipTo(battle.Now.Tick + 3 * Tide.TicksPerSecond);
        battle.Match.Give(new Command((byte)foe, OrderKind.Sell, -1, -1, [world.IdOf(barracks)]));
        battle.SkipTo(battle.Now.Tick + Match.ShowsLastAfter - 5 * Tide.TicksPerSecond);
        await Frames(3);
        bool hidden = !battle.Now.Alive[command] && battle.LastShown.Count == 0;
        int[] left = [];
        for (int n = 0; n < 400 && battle.LastShown.Count == 0; n++) await Frames(2);
        left = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == side && world.TypeOf(i).IsBuilding)];
        int marks = battle.LastShown.Count;
        await Frames(40);
        Shoot("laststand");
        Check("a side that cannot make units any more shows its last buildings, and the small map marks each", hidden && left.Length > 0 && marks == left.Length && left.All(i => battle.Now.Alive[i]), $"{hidden} {marks} of {left.Length}");
        await Until(() => battle.LastShown.Count == 0, 1200);
        await Frames(120);
        Check("the marks go away and do not come again, the buildings stay in sight", battle.LastShown.Count == 0 && left.Where(i => world.Alive[i]).All(i => battle.Now.Alive[i]), $"{battle.LastShown.Count}");
    }
}
