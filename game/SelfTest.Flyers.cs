using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=flyers: the aircraft of the big arsenal: each flies once, and what each of them does shows, for the one who does it and for the one it happens to.
public partial class SelfTest
{
    private async Task CheckFlyers()
    {
        await Press("Easy");
        MatchChoice.SetCountry("pakistan");
        MatchChoice.SetEnemy("iran");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        bool shown = OS.GetCmdlineUserArgs().Contains("--world"); // with --world the pictures are for people
        if (!shown) HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        Map map = world.Map;
        UnitBars bars = main.Hud!.Part<UnitBars>();
        int Type(string id) => world.Types.Find(id);
        Snapshot now() => battle.Now;
        async Task<int> Put(string id, int player, int cell, Stance stance = Stance.HoldFire)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(Type(id), (byte)player, cell);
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
        void Fell(int unit) => typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(world, [unit, EventKind.Destroyed, -1]);
        void Choose(params int[] units) { battle.Selected.Clear(); battle.Selected.UnionWith(units); }
        void Go(int unit, int cell, OrderKind kind = OrderKind.Move, int target = -1) { battle.Rest().Wait(); battle.Match.Give(new Command(world.Player[unit], kind, cell, target < 0 ? -1 : world.IdOf(target), [world.IdOf(unit)])); } // never while the rules work
        void Look(int unit, float zoom, float yaw = 0) => battle.LookFrom(Flat(battle.PlaceOf(unit)), shown ? zoom * 0.7f : zoom, yaw);
        async Task Picture(string name)
        {
            RenderingServer.RenderLoopEnabled = true;
            if (shown) await Frames(6);
            Shoot(name);
            RenderingServer.RenderLoopEnabled = !shown;
        }
        if (shown) RenderingServer.RenderLoopEnabled = false;
        // A dry and even place far from both bases, another one for each scene.
        var used = new List<int>();
        int Field()
        {
            for (int cell = Map.Width * 14; cell < map.Cells - Map.Width * 14; cell += 3)
            {
                if (cell % Map.Width < 24 || cell % Map.Width > map.Wide - 45 || map.InBase(0, cell, 12) || map.InBase(1, cell, 12) || used.Any(u => map.Between(u, cell) < 110_000L * 110_000)) continue;
                bool open = true;
                for (int y = -6; y <= 6 && open; y += 2)
                    for (int x = -18; x <= 38 && open; x += 2)
                        open = cell + x + y * Map.Width is var at && map.CanPark(Mover.Land, at) && !map.IsClosed(Mover.Land, at, world.Tick + 60 * Tide.TicksPerSecond) && Math.Abs(map.Ground[at] - map.Ground[cell]) < 1500 && !map.Hides(at);
                if (!open) continue;
                used.Add(cell);
                return cell;
            }
            Check("there is a place for another scene", false, $"{used.Count}");
            return map.Front(0);
        }
        float Over(int unit) => now().Place[unit].Y - Math.Max(battle.WaterLevel, Snapshot.GroundAt(map, world.X[unit], world.Y[unit]));

        // All fifteen beside each other.
        string[] all = [.. world.Types.All.Where(t => t.Role == Role.Flyer).Select(t => t.Id)];
        int front = Field();
        var row = new List<int>();
        for (int n = 0; n < all.Length; n++) row.Add(await Put(all[n], 0, front + (n % 5 * 13 - 26) + (n / 5 * 12 - 12) * Map.Width));
        battle.LookFrom(new Vector2(map.CentreX(front) / 1000f, map.CentreY(front) / 1000f), 110, 0);
        await Frames(10);
        Check("all fifteen aircraft fly", all.Length == 15 && row.All(i => now().Alive[i] && UnitModels.Has(world.Types[now().Type[i]].Model)), string.Join(' ', row.Where(i => !UnitModels.Has(world.TypeOf(i).Model)).Select(i => world.TypeOf(i).Id)));
        await Picture("flyers");
        foreach (int i in row) Fell(i);

        // Small ones stand on the deck of a large one; they cannot be chosen and do not count.
        front = Field();
        await Goes(() => row.All(i => !now().Alive[i]), 2);
        int before = now().Army[0], ship = await Put("simurgh", 0, front, Stance.Guard);
        bool brood = await Goes(() => now().Brood[ship] == world.TypeOf(ship).BroodSize && Enumerable.Range(0, now().Count).Count(i => now().Alive[i] && now().CarriedBy[i] == ship) == world.TypeOf(ship).BroodSize, 4);
        int young = Enumerable.Range(0, now().Count).FirstOrDefault(i => now().Alive[i] && now().CarriedBy[i] == ship, ship);
        battle.SelectAll(Mover.Air);
        Check("a large one carries its small ones on its back, and only the large one is chosen and counted", brood && !battle.Selected.Contains(young) && battle.Selected.Contains(ship) && now().Army[0] == before + 1 && now().Place[young].Y > now().Place[ship].Y, $"{now().Brood[ship]} {now().Army[0] - before}");
        int prey = await Put("bulwark", 1, front + 24);
        bool rise = await Goes(() => now().Alive[young] && now().CarriedBy[young] < 0, 10);
        Look(ship, 80);
        await Frames(10);
        Check("they rise when an enemy comes near", rise && now().Alive[prey]);
        await Picture("brood");

        // On the hook: both see who does it and what helps.
        front = Field();
        int mule = await Put("mule", 0, front), vulture = await Put("lammergeier", 1, front + 16, Stance.Aggressive);
        Choose(mule);
        Look(mule, 105);
        bool warned = await Goes(() => now().Slung[vulture] == mule && now().Hook[vulture] is > 0.2f and < 1, 12);
        await Frames(6);
        Check("who is about to be carried off is told what to do", warned && bars.SaidOfLift.Contains("drive away"), bars.SaidOfLift);
        await Picture("hook");
        bool held = await Goes(() => now().CarriedBy[mule] == vulture && Over(mule) > 3, 5);
        Look(mule, 105);
        await Frames(6);
        Check("a vehicle that hangs on a hook is in the air and says who has it", held && now().Alive[mule] && bars.SaidOfLift.Contains("Shoot down"), $"{Over(mule)} {bars.SaidOfLift}");
        await Picture("lifted");
        Fell(vulture);
        bool free = await Goes(() => now().Alive[mule] && now().CarriedBy[mule] < 0 && Over(mule) < 1, 5);
        Check("it comes down again when the aircraft is shot", free);

        // Behind the cliff, on the ground, ice, a crate.
        front = Field();
        int hammer = await Put("hammerhead", 0, front), target = await Put("bulwark", 1, front + 28);
        bool low = await Goes(() => Over(hammer) < 5, 4);
        Go(hammer, -1, OrderKind.Attack, target);
        bool up = await Goes(() => now().Risen[hammer] && Over(hammer) > 6, 20);
        Check("one that hides flies low, and comes up to shoot", low && up, $"{Over(hammer)}");
        front = Field();
        int boar = await Put("boar", 0, front);
        Choose(boar);
        Go(boar, -1, OrderKind.Ability);
        bool sits = await Goes(() => now().Sits[boar] >= 1 && Over(boar) < 2.5f, 5);
        Look(boar, 50);
        await Frames(6);
        Check("one that lands stands on the ground", sits, $"{now().Sits[boar]} {Over(boar)}");
        await Picture("landed");
        front = Field();
        int stork = await Put("stork", 0, front), bomber = await Put("blizzard", 1, front - 20, Stance.Aggressive), victim = await Put("halberd", 0, front + 12);
        Go(stork, -1, OrderKind.Ability);
        Go(bomber, -1, OrderKind.Attack, victim);
        bool crate = await Goes(() => now().Grounds.Any(g => g.Helps && g.Ours), 4), ice = await Goes(() => now().Grounds.Any(g => !g.Helps && !g.Ours), 15);
        Look(victim, 80);
        await Frames(10);
        Check("a crate helps, and a cold bomb leaves ice", crate && ice);
        await Picture("ground");

        // Many in one, and light from above.
        front = Field();
        int kite = await Put("dragon-kite", 0, front - 10), ibis = await Put("solar-ibis", 0, front, Stance.Guard), lit = await Put("bulwark", 1, front + 8);
        Go(kite, front + 34);
        bool light = await Goes(() => now().Suffers(lit, ConditionLook.Light), 6);
        Look(kite, 90);
        await Frames(10);
        Check("who stands in the light of the mirror glows", light && now().Alive[ibis]);
        await Picture("dragon");
    }
}
