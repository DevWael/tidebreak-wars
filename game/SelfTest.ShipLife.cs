using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A part of --only=ships: what ships do while they wait, how they start, and what one sees of submarines. docs/ships.md
public partial class SelfTest
{
    private async Task CheckShipLife(Battle battle, int sea, int enemy, Func<string, int, int, Stance, Task<int>> put, Func<Func<bool>, int, Task<bool>> goes, Action<int, float> look, Action<int, OrderKind, int, int> go)
    {
        World world = battle.Match.World;
        Map map = world.Map;
        Sailing sailing = battle.Sailing;
        void Leave(int i) => (world.X[i], world.Y[i]) = (map.CentreX(map.Home(enemy, Mover.Ship)), map.CentreY(map.Home(enemy, Mover.Ship)));
        Check("each ship has something to do while it waits", world.Types.All.Where(t => t.Mover == Mover.Ship && t.Role is Role.Vessel or Role.Warship or Role.Submarine).All(t => ShipLife.Ways.ContainsKey(t.Model)), string.Join(' ', world.Types.All.Where(t => t.Mover == Mover.Ship && !ShipLife.Ways.ContainsKey(t.Model)).Select(t => t.Id)));

        look(sea, 70);
        int ship = await put("lenj", 0, sea, Stance.HoldFire);
        (int streams, int birds) = (0, 0);
        await Until(() => { (streams, birds) = (Math.Max(streams, sailing.Life.Streams), Math.Max(birds, sailing.Life.Birds)); return streams > 0 && birds > 0; }, 500);
        Check("water runs out of its side, and birds circle over it", streams > 0 && birds > 0, $"{streams} {birds}");
        Check("its side is wet, and not its deck", sailing.WetUpTo(ship) is > 1.2f and < 2.8f, $"{sailing.WetUpTo(ship)}");
        float bow = 0, dips = 0;
        go(ship, OrderKind.Move, sea + 34, -1);
        await Until(() => { bow = Math.Max(bow, sailing.BowOf(ship)); return bow > 0.012f; }, 200);
        int dry = 0; // pictures without a bow wave while it is under way
        await Until(() => { if (sailing.PaceOf(ship) > 0.3f && sailing.Waves == 0) dry++; return sailing.PaceOf(ship) > 0.8f; }, 400);
        bool quick = sailing.PaceOf(ship) > 0.8f;
        await Until(() => { if (sailing.Waves == 0) dry++; return !battle.Now.Moving[ship]; }, 60);
        Check("it never loses its bow wave under way", quick && dry == 0, $"{quick} {dry}");
        go(ship, OrderKind.None, -1, -1);
        await Until(() => { dips = Math.Min(dips, sailing.BowOf(ship)); return dips < -0.008f; }, 300);
        Check("its bow comes up when it starts and goes down when it stops", bow > 0.012f && dips < -0.008f, $"{bow} {dips}");
        Leave(ship);
        await Frames(4);

        // Submarines: one's own is seen with its whole body, and nobody stands on it. Of a hidden one nothing at all is drawn.
        int own = await put("moray", 0, sea, Stance.HoldFire);
        bool under = await goes(() => battle.Now.Depths[own] == Depth.Under, 8);
        await Frames(50);
        Check("one's own submarine shows its body under the water", under && sailing.Bodies == 1, $"{under} {sailing.Bodies}");
        Shoot("ship-below");
        Leave(own);
        await Frames(4);
        int bodies = sailing.Bodies;
        int hidden = world.Add(world.Types.Find("pike"), (byte)enemy, sea); // not with put: the player never gets to see it
        world.Stances[hidden] = Stance.HoldFire;
        bool gone = await goes(() => world.IsUnder(hidden) && !(battle.Now.Count > hidden && battle.Now.Alive[hidden]), 12);
        await Frames(10);
        int known = Enumerable.Range(0, battle.Now.Count).Count(i => battle.Now.Alive[i] && battle.Now.Kind[i] is Mover.Ship or Mover.Hover); // a line for each that the player knows, and none more
        Check("nothing shows where a hidden submarine lies", gone && sailing.Bodies == bodies && sailing.Lines <= known, $"{gone} {sailing.Bodies} of {bodies} {sailing.Lines} of {known}");
        Leave(hidden);
    }
}
