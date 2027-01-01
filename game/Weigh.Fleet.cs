using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Weigh
{
    /// <summary>All twenty ships in view, half of them under way and half at anchor, and two hovercraft of each kind: --weigh=fleet, docs/ships.md.</summary>
    private Vector2 Fleet()
    {
        World world = _battle.Match.World;
        Map map = world.Map;
        Vector2 sea = Range.Place(map, true, 130, 90);
        string[] all = [.. world.Types.All.Where(t => t.Mover == Mover.Ship && t.Role is Role.Vessel or Role.Warship or Role.Submarine or Role.Transport).Select(t => t.Id), "sea-tigers", "skiff-lancer", "sea-tigers", "skiff-lancer"]; // no text
        for (int n = 0; n < all.Length; n++)
        {
            Vector2 at = sea + new Vector2(n % 6 * 24 - 60, n / 6 * 22 - 33);
            int Cell(Vector2 place) => map.CellAt((int)(place.X * 1000), (int)(place.Y * 1000));
            int unit = world.Add(world.Types.Find(all[n]), 0, Cell(at), quietly: true);
            if (unit < 0) { GD.Print($"no room for {all[n]}"); continue; }
            world.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(unit)]));
            if (n % 2 == 0) world.Give(new Command(0, OrderKind.Move, Cell(at + new Vector2(0, n / 6 < 2 ? 40 : -40)), -1, [world.IdOf(unit)]));
        }
        _battle.SkipTo(world.Tick + 4);
        return sea;
    }
}
