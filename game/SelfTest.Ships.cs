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
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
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
            battle.Rest().Wait(); // the last tick may still be on its way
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
        void Go(int unit, OrderKind kind, int cell = -1, int target = -1) { battle.Rest().Wait(); battle.Match.Give(new Command(world.Player[unit], kind, cell, target < 0 ? -1 : world.IdOf(target), [world.IdOf(unit)])); } // never while the rules work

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
        for (int n = 0; n < all.Length; n++) row.Add(await Put(all[n].Id, 0, sea + (n % 5 - 2) * 17 + (n / 5 * 10 - 10) * map.Width));
        Look(sea, 120);
        await Frames(20);
        Check("every ship lies on the water, with a model and a picture of its own", all.Length >= 5 && row.All(i => now().Alive[i]) && all.All(t => UnitModels.Has(t.Model) && ResourceLoader.Exists($"res://assets/portraits/{t.Model}.webp")), string.Join(' ', all.Where(t => !UnitModels.Has(t.Model)).Select(t => t.Id)));
        Check("a ship has the crew of a ship", all.All(t => Voices.CrewOf(t) == (t.Army == "soviet" ? "redboat" : "ship") && Voices.SpeakerOf(t, "select") != ""));
        Sailing.Hull[] hulls = [.. world.Types.All.Where(t => t.Mover == Mover.Ship).Select(battle.Sailing.HullOf)];
        Check("the wave of each ship fits its hull", hulls.All(h => h.Wide > 0.5f && h.Stem - h.Stern > h.Wide * 1.9f && h.Stem - h.Stern < h.Long * 1.15f && h.Stem - h.Stern > h.Long * 0.6f), string.Join("; ", hulls.Select(h => $"{h.Wide:F1} {h.Stem:F1} {h.Stern:F1} {h.Long:F1}")));
        string dips = string.Join(", ", world.Types.All.Where(t => t.Mover == Mover.Ship && battle.Sailing.HullOf(t).Dips < 0.19f).Select(t => $"{t.Id} {battle.Sailing.HullOf(t).Dips:F2}"));
        GD.Print($"sterns that may not go down as far as others, in radians: {dips}");
        Check("ships with a low stern keep its deck over the water", dips != "", dips);
        await Until(() => battle.Sailing.Waves == 0, 200); // they give each other room first
        Check("ships at rest draw no bow wave", battle.Sailing.Waves == 0, $"{battle.Sailing.Waves}");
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
        battle.Paused = true;
        await Frames(3);
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Kind[i] == Mover.Ship) (world.X[i], world.Y[i]) = (map.CentreX(away), map.CentreY(away));
        battle.Paused = false;
        await Frames(4);
        await CheckShipsOfCountries(battle, sea, enemy, Put, Goes, Look, Go);
        await CheckShipLife(battle, sea, enemy, Put, Goes, Look, Go);
        MatchChoice.SetMap(Map.WaddenSea);
    }

    /// <summary>What the ships of the countries alone can do, and what those see to whom it happens.</summary>
    private async Task CheckShipsOfCountries(Battle battle, int sea, int enemy, Func<string, int, int, Stance, Task<int>> put, Func<Func<bool>, int, Task<bool>> goes, Action<int, float> look, Action<int, OrderKind, int, int> go)
    {
        World world = battle.Match.World;
        Map map = world.Map;
        Snapshot now() => battle.Now;
        IEnumerable<int> All(string id) => Enumerable.Range(0, now().Count).Where(i => now().Alive[i] && world.Types[now().Type[i]].Id == id);

        // To the other end of the map, where they disturb nobody.
        void Leave(int i) => (world.X[i], world.Y[i]) = (map.CentreX(map.Home(enemy, Mover.Ship)), map.CentreY(map.Home(enemy, Mover.Ship)));

        // Ice around a hull, and a snare that holds another one.
        look(sea, 80);
        int ice = await put("black-ice", enemy, sea - 7, Stance.HoldFire), prey = await put("lamplighter", 0, sea + 5, Stance.HoldFire);
        (world.X[prey], world.Y[prey]) = (world.X[ice] + 26_000, world.Y[ice]);
        Check("ice grows on a ship until it stands fast", await goes(() => now().Suffers(prey, ConditionLook.Ice), 25), $"{world.Alive[ice]} {world.Alive[prey]} {(new Vector2(world.X[ice], world.Y[ice]) - new Vector2(world.X[prey], world.Y[prey])).Length() / 1000:0} m, drag {world.DragOf(prey)}, {world.Order[ice]}");
        await Frames(6);
        Shoot("ship-ice");
        Leave(ice);
        int net = await put("night-net", enemy, sea + 6 * map.Width + 20, Stance.HoldFire);
        go(net, OrderKind.Ability, -1, -1);
        Check("a net ship lays a snare", await goes(() => world.Count > 0 && Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.Player[i] == enemy && world.TypeOf(i).IsSnare), 4));
        int snare = Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Player[i] == enemy && world.TypeOf(i).IsSnare, -1);
        if (snare >= 0)
        {
            int caught = await put("coxswain", 0, world.CellOf(snare) + 2, Stance.HoldFire);
            (world.X[caught], world.Y[caught]) = (world.X[snare] + 6000, world.Y[snare]); // it sails over it
            Check("the snare holds a ship, and its player sees what holds it", await goes(() => now().Suffers(caught, ConditionLook.Cable) && now().Drag[caught] >= 1 && now().Alive[snare], 5), $"{world.Alive[caught]} {world.Alive[snare]} {now().Alive[snare]} {(new Vector2(world.X[snare], world.Y[snare]) - new Vector2(world.X[caught], world.Y[caught])).Length() / 1000:0} m, drag {world.DragOf(caught)}, aim {world.Aim[snare]}");
            await Frames(6);
            Shoot("ship-snare");
            Leave(caught);
        }
        Leave(net);
        Leave(prey);

        // One that rises on its wings, one under its dome, one that has broken, and one with her boats.
        int fast = await put("ricochet", 0, sea - 30, Stance.HoldFire);
        go(fast, OrderKind.Move, sea + 30, -1);
        // On a busy computer it gathers speed over more pictures, or is there already after a few: so what counts is the most that was seen.
        (float wings, float pace, int waves) = (0, 0, 0);
        await Until(() =>
        {
            (wings, pace, waves) = (Math.Max(wings, battle.WingsOf(fast)), Math.Max(pace, battle.Sailing.PaceOf(fast)), Math.Max(waves, battle.Sailing.Waves));
            return wings > 1 && pace > 0.3f && waves > 0;
        }, 200);
        Check("a ship on wings comes out of the water", wings > 1, $"{wings}");
        Check("a ship at speed draws a bow wave", waves > 0 && pace > 0.3f, $"{waves} {pace}");
        look(battle.Match.World.CellOf(fast), 60);
        Shoot("ship-wings");
        Leave(fast);
        int wall = await put("seawall", 0, sea, Stance.HoldFire);
        world.Charge(wall);
        await Frames(8);
        look(sea, 80);
        Check("a dome stands over its ship", now().Dome[wall] && now().Store[wall] > 0.9f, $"{now().Store[wall]}");
        int mother = await put("lenj", 0, sea + 6 * map.Width, Stance.HoldFire);
        Check("a mother ship makes a boat", await goes(() => All("lenj-boat").Any(), 12));
        int chain = await put("ninelink", 0, sea - 7 * map.Width, Stance.HoldFire);
        await Frames(4);
        world.Health[chain] = 1;
        // Beside the place that it really got: a ship this long does not fit everywhere, and near the dome the hunter would shoot at that first.
        int hunter = await put("coxswain", enemy, world.CellOf(chain) + 16, Stance.HoldGround);
        await Until(() => All("ninelink-part").Count() == 3, 900);
        Check("a long ship breaks into three that sail on", All("ninelink-part").Count() == 3, $"{All("ninelink-part").Count()}");
        await Frames(10);
        Shoot("ships-countries");
        foreach (int i in All("ninelink-part").Concat(All("lenj-boat")).Append(wall).Append(mother).Append(hunter).ToArray()) Leave(i);
    }
}
