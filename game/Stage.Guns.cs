using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --strip=gun --who=TYPE,TYPE plays what a gun of a base does, from near and from the height of play (--far=205): it rests, somebody comes who is too far away,
// then he is near enough, it fires, it is hit until it is nearly gone, and it falls. --strip=wall does the same with a wall with corner and gate. tools/guns.py makes the sheets. docs/strongholds.md
public partial class Stage
{
    private async Task Guns(Battle battle, string[] who, int field, float far, float turn, float steep)
    {
        battle.Camera.Fov = Option("fov", "40").ToFloat(); // 11.6 with a picture of 400 lines shows from 205 m what a player has on a screen of 1440
        World world = battle.Match.World;
        Map map = world.Map;
        async Task Frames(int n) { for (; n > 0; n--) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        foreach (string type in who)
        {
            UnitType kind = world.Types.All[world.Types.Find(type)];
            bool soviet = kind.Army is "soviet" or "russia" or "china" or "egypt" or "north-korea" or "iran"; // no text
            byte own = (byte)(soviet ? 1 : 0), other = (byte)(1 - own);
            int at = field + 4, gun = world.Add(kind.Index, own, at);
            foreach (string plant in (string[])["fusion-plant", "heat-plant"]) for (int n = 0; n < 2; n++) world.Add(world.Types.Find(plant), (byte)(plant == "heat-plant" ? 1 : 0), map.CellAt(60_000 + 24_000 * n, 320_000 + (plant == "heat-plant" ? 30_000 : 0))); // no text
            Vector3 middle = battle.GroundOf(at);
            float tall = type switch { "lens-tower" => 12, "pharos" => 19, "winter-tower" => 11.5f, "flak-tower" => 10, "storm-coil" => 12.5f, "windmill-coil" => 14, "falcon-loft" => 12.5f, "crystal-spire" => 9.5f, "pulse-array" or "iron-watch" or "shield-dome" => 8, _ => 5.5f }; // no text
            bool flak = kind.Guns.Length > 0 && kind.Guns[0].Prefers[(int)Armour.Heavy] == 0;
            int reach = kind.Guns.Length > 0 ? kind.Guns[0].Range / 2000 : 20; // in cells
            async Task Shot(string name, bool first = false)
            {
                _follow = (battle, () => middle + Vector3.Up * (far > 60 ? 0 : tall * 0.42f - 1), far > 60 ? far : Math.Max(far, tall * 1.9f + 6), turn, steep);
                battle.LookFrom(new Vector2(middle.X, middle.Z), 40, 0);
                GetViewport().Disable3D = false;
                await Frames(first ? 3 : 2);
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{type}-{name}.png");
                GetViewport().Disable3D = true;
            }
            GetViewport().Disable3D = true;
            _follow = (battle, () => middle, far, turn, steep);
            battle.LookFrom(new Vector2(middle.X, middle.Z), 40, 0);
            await Frames(15 * 6);
            await Shot("00", true);
            // Somebody comes, but he is still too far away.
            int enemy = world.Add(world.Types.Find(flak ? soviet ? "wren" : "boar" : soviet ? "halberd" : "bulwark"), other, map.CellAt(map.CentreX(at) + reach * 2450, map.CentreY(at) + reach * 900)); // no text
            world.Give(new Command(other, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(enemy)]));
            world.Health[enemy] = world.TypeOf(enemy).Health * 100;
            await Frames(15 * 2);
            await Shot("01");
            world.Health[enemy] = 0; // and now another one, near enough
            int near = world.Add(world.Type[enemy], other, map.CellAt(map.CentreX(at) + reach * 1150, map.CentreY(at) + reach * 480));
            battle.Wreck(enemy);
            world.Give(new Command(other, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(near)]));
            bool Fired() => battle.Now.Events.Any(e => e.Kind is EventKind.Shot or EventKind.Miss && e.Unit == gun);
            await Frames(6);
            await Shot("02");
            for (int n = 0; n < 15 * 14 && !Fired(); n++) await Frames(1);
            await Shot("03");
            await Frames(3);
            await Shot("04");
            for (int n = 0; n < 15 * 8; n++) { world.Health[near] = world.TypeOf(near).Health * 100; await Frames(1); }
            await Shot("05");
            battle.Wreck(near);
            await Frames(15 * 4);
            foreach ((int percent, string name) in new[] { (40, "06"), (18, "07") })
            {
                world.Health[gun] = world.TypeOf(gun).Health * percent;
                await Frames(15 * 3);
                await Shot(name);
            }
            battle.Wreck(gun);
            await Frames(8);
            await Shot("08");
            await Frames(15 * 5);
            await Shot("09");
            for (int n = 0; n < 15 * 3; n++) await Frames(1);
        }
    }

    /// <summary>--who=wall0 or wall1: an L of wall with a gate near the base of that player.</summary>
    private async Task Walls(Battle battle, byte own, float far, float turn, float steep)
    {
        battle.Camera.Fov = Option("fov", "40").ToFloat(); // 11.6 with a picture of 400 lines shows from 205 m what a player has on a screen of 1440
        World world = battle.Match.World;
        Map map = world.Map;
        async Task Frames(int n) { for (; n > 0; n--) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        int wide = map.Width, home = map.Home(own, Mover.Land), Long = 2 * Option("long", "10").ToInt(), down = 10;
        battle.Match.Players[own].Money = 50_000;
        int from = Enumerable.Range(0, map.Cells).Where(c => c % wide % 2 == 0 && c / wide % 2 == 0 && map.Between(c, home) is > 24_000L * 24_000 and < 60_000L * 60_000 && c % wide + Long < wide && c + (down + 8) * wide < map.Cells).OrderBy(c => map.Between(c, home))
            .First(c => battle.Match.PlanWall(own, c, c + Long) is { Problem: Site.Fine } a && a.Pieces.All(p => p.Site == Site.Fine) && battle.Match.PlanWall(own, c + Long, c + Long + down * wide) is { Problem: Site.Fine } b && b.Pieces.All(p => p.Site == Site.Fine));
        battle.Match.Give(new Command(own, OrderKind.Wall, from, -1, [], CellEnd: from + Long));
        await Frames(4);
        battle.Match.Give(new Command(own, OrderKind.Wall, from + Long, -1, [], CellEnd: from + Long + down * wide));
        await Frames(4);
        battle.Match.Give(new Command(own, OrderKind.Gate, from + Long / 2, -1, []));
        Vector3 middle = battle.GroundOf(from + Long / 2) + new Vector3(3, 0, 4);
        int count = 0;
        async Task Shot()
        {
            _follow = (battle, () => middle, far, turn, steep);
            GetViewport().Disable3D = false;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/wall{own}-{count++:00}.png");
            GetViewport().Disable3D = true;
        }
        _follow = (battle, () => middle, far, turn, steep);
        battle.LookFrom(new Vector2(middle.X, middle.Z), 40, 0);
        GetViewport().Disable3D = true;
        await Frames(15 * 12);
        await Shot();
        int tank = world.Add(battle.Match.Own(own, Role.Tank), own, from + Long / 2 + 9 * wide);
        world.Give(new Command(own, OrderKind.Move, from + Long / 2 - 9 * wide, -1, [world.IdOf(tank)]));
        int gate = from + Long / 2;
        for (int n = 0; n < 15 * 10 && battle.Walls.OpenAt(gate) < 0.45f; n++) await Frames(1);
        await Shot();
        for (int n = 0; n < 15 * 10 && world.CellOf(tank) / wide > from / wide + 1; n++) await Frames(1);
        await Shot();
        // Shells from the front, one piece after another.
        void Hurt(int cell, int percent) => typeof(World).GetMethod("HurtWall", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(world, [map.WallAt(cell), (long)Wall.Full * percent]); // no text
        int[] hit = [from + 2, from + 4, from + Long - 2, from + Long + 4 * wide, from + Long + 6 * wide];
        foreach (int percent in new[] { 35, 25, 20 })
        {
            foreach (int cell in hit) { battle.Smoke.Explode(battle.GroundOf(cell) + new Vector3(1.5f, 2.2f, 1.5f), 0.7f); Hurt(cell, percent); }
            await Frames(15 * 3);
            await Shot();
        }
        Hurt(hit[1], 100); Hurt(hit[3], 100);
        await Frames(15 * 5);
        await Shot();
        await Frames(60);
    }
}
