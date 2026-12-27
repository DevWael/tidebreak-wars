using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=ships: the ships of the big arsenal lie on the water once, and what they do shows, for the one who does it and for the one it happens to.
public partial class SelfTest
{
    private async Task CheckShips()
    {
        MatchChoice.SetMap("Storm Coast");
        await Press("Easy");
        await Press("START");
        await Until(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused), 900);
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        bool shown = OS.GetCmdlineUserArgs().Contains("--world"); // with --world the pictures are for people
        if (!shown) HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        Map map = world.Map;
        Snapshot now() => battle.Now;
        int enemy = Enumerable.Range(0, battle.Match.Players.Length).First(p => battle.Match.Setup.Players[p].Side != battle.Side);
        async Task<int> Put(string id, int player, int cell, Stance stance = Stance.HoldFire)
        {
            battle.Paused = true;
            await Frames(3);
            int unit = world.Add(world.Types.Find(id), (byte)player, cell);
            world.Stances[unit] = stance;
            battle.Paused = false;
            await Until(() => now().Count > unit && now().Alive[unit] && now().Id[unit] == world.IdOf(unit), 60);
            return unit;
        }
        async Task<bool> Goes(Func<bool> done, int seconds)
        {
            for (int n = 0; n < seconds * Tide.TicksPerSecond / 4 && !done(); n++) { battle.SkipTo(world.Tick + 4); await Frames(1); }
            return done();
        }
        void Look(int cell, float zoom) => battle.LookFrom(new Vector2(map.CentreX(cell) / 1000f, map.CentreY(cell) / 1000f), zoom, 0);
        void Go(int unit, OrderKind kind, int cell = -1, int target = -1) => battle.Match.Give(new Command(world.Player[unit], kind, cell, target < 0 ? -1 : world.IdOf(target), [world.IdOf(unit)]));

        // The widest open water near the harbour, out of the way of what lies there.
        int harbour = map.Harbour(0);
        bool Wet(int cell, int wide, int high)
        {
            for (int y = -high; y <= high; y += 3) for (int x = -wide; x <= wide; x += 3)
                if (cell + x + y * map.Width is var at && (!map.InGrid(at) || Math.Abs(at % map.Width - cell % map.Width - x) > 0 || !map.CanPark(Mover.Ship, at) || Enumerable.Range(0, 5).Any(n => map.IsClosed(Mover.Ship, at, n * 60 * Tide.TicksPerSecond)))) return false;
            return true;
        }
        int sea = Enumerable.Range(0, map.Cells).Where(c => c % 7 == 0).OrderBy(c => map.Between(c, harbour)).FirstOrDefault(c => Wet(c, 36, 12), -1);
        Check("there is room at sea for a fleet", sea >= 0);
        if (sea < 0) return;

        UnitType[] all = [.. world.Types.All.Where(t => t.Role == Role.Vessel)];
        var row = new List<int>();
        for (int n = 0; n < all.Length; n++) row.Add(await Put(all[n].Id, 0, sea + (n % 5 - 2) * 11 + (n / 5 * 9 - 4) * map.Width));
        Look(sea, 90);
        await Frames(20);
        Check("every ship lies on the water, with a model and a picture of its own", all.Length >= 5 && row.All(i => now().Alive[i]) && all.All(t => UnitModels.Has(t.Model) && ResourceLoader.Exists($"res://assets/portraits/{t.Model}.webp")), string.Join(' ', all.Where(t => !UnitModels.Has(t.Model)).Select(t => t.Id)));
        Check("a ship has the crew of a ship", all.All(t => Voices.CrewOf(t) == (t.Army == "soviet" ? "redboat" : "ship")));
        Shoot("ships");
        battle.Paused = true;
        await Frames(3);
        // They go to the other end of the map, where they disturb nobody.
        int away = map.Home(enemy, Mover.Ship);
        foreach (int i in row) (world.X[i], world.Y[i]) = (map.CentreX(away), map.CentreY(away));
        battle.Paused = false;
        await Frames(4);

        // The light over the shore: both sides see it.
        int gun = await Put("groundswell", enemy, sea), hall = await Put("drill-hall", 0, sea + 45);
        await Put("coxswain", enemy, sea + 38); // it tells the gun ship where the hall is
        await Frames(6);
        Look(sea + 40, 80);
        Go(gun, OrderKind.Ability);
        await Until(() => battle.Flares > 0, 300); // not with Goes: what happens in skipped ticks is not told
        bool burns = battle.Flares > 0;
        await Frames(50);
        Check("who stands under a star shell sees it", burns && battle.Flares > 0 && now().Alive[hall]);
        Shoot("star-shell");
        await Until(() => battle.Flares == 0, 1500);
        Check("the light goes out by itself", battle.Flares == 0);

        // The Splinter shoots, and the Bristler stops what flies at the ship beside it.
        int hunter = await Put("splinter", enemy, sea + 5 * map.Width, Stance.Aggressive), guard = await Put("bristler", 0, sea + 30);
        Look(sea + 22, 80);
        Go(hunter, OrderKind.Attack, -1, guard);
        Check("a Splinter fires its missiles", await Goes(() => now().Shots.Count > 0 || now().Health[guard] < 1, 20), $"{now().Order[hunter]}");
        await Frames(10);
        Shoot("ships-fight");
        MatchChoice.SetMap(Map.WaddenSea);
    }
}
