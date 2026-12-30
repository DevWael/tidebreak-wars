using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=vehicles: the vehicles of the big arsenal: each stands on the field once, and whoever is pulled, fooled, aimed at or thrown back at sees at once what happened and what helps.
public partial class SelfTest
{
    private async Task CheckVehicles()
    {
        await Press("Medium"); // whoever has played his scene goes on to fight, and Easy has too little against so many
        MatchChoice.SetCountry("iran");
        MatchChoice.SetEnemy("russia");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        bool shown = OS.GetCmdlineUserArgs().Contains("--world"); // with --world the pictures are for people
        if (!shown) HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        Map map = world.Map;
        UnitBars bars = main.Hud!.Part<UnitBars>();
        int front = map.Front(0);
        async Task<int> Put(string id, int player, int cell, Stance stance = Stance.HoldFire, float facing = 0)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(world.Types.Find(id), (byte)player, cell);
            world.Stances[unit] = stance;
            (world.FaceX[unit], world.FaceY[unit]) = ((int)(1000 * Mathf.Cos(facing)), (int)(1000 * Mathf.Sin(facing)));
            battle.Paused = false;
            await Until(() => battle.Now.Count > unit && (battle.Now.Alive[unit] && battle.Now.Id[unit] == world.IdOf(unit) || player != 0), 60);
            return unit;
        }
        // Each scene has a dry and even place of its own, so that nobody disturbs it.
        var used = new List<int>();
        // Whoever has played his scene goes on to fight, so the bases are kept whole, or the match would end before the last scene.
        void Mend() { for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Kind[i] == Mover.Fixed) world.Health[i] = world.TypeOf(i).Health * 100; }
        int Field()
        {
            Mend();
            for (int cell = Map.Width * 12; cell < map.Cells - Map.Width * 12; cell += 3)
            {
                if (cell % Map.Width < 22 || cell % Map.Width > Map.Width - 45 || map.InBase(0, cell, 12) || map.InBase(1, cell, 12) || used.Any(u => map.Between(u, cell) < 95_000L * 95_000)) continue;
                bool open = true;
                for (int y = -6; y <= 6 && open; y += 2)
                    for (int x = -18; x <= 38 && open; x += 2)
                        open = cell + x + y * Map.Width is var at && map.CanPark(Mover.Foot, at) && map.CanPark(Mover.Land, at) && !map.IsClosed(Mover.Land, at, world.Tick + 60 * Tide.TicksPerSecond) && Math.Abs(map.Ground[at] - map.Ground[cell]) < 1500;
                if (!open) continue;
                used.Add(cell);
                return cell;
            }
            Check("there is a place for another scene", false, $"{used.Count}");
            return front;
        }
        void Choose(params int[] units) { battle.Selected.Clear(); battle.Selected.UnionWith(units); }
        void Go(int unit, int cell, OrderKind kind = OrderKind.Move, int target = -1) { battle.Rest().Wait(); battle.Match.Give(new Command(world.Player[unit], kind, cell, target < 0 ? -1 : world.IdOf(target), [world.IdOf(unit)])); } // never while the rules work
        async Task<bool> Goes(Func<bool> done, int seconds, int step = 4)
        {
            for (int n = 0; n < seconds * Tide.TicksPerSecond / step && !done(); n++) { battle.SkipTo(world.Tick + step); await Frames(1); }
            return done();
        }
        // What happens in a single tick is only told in a match that runs, not in one that is skipped.
        async Task<bool> Happens(Func<bool> done, int seconds)
        {
            await Until(done, seconds * 60);
            return done();
        }
        void Look(int unit, float zoom, float yaw = 0) => battle.LookFrom(new Vector2(world.X[unit] / 1000f, world.Y[unit] / 1000f), shown ? zoom * 0.7f : zoom, yaw);
        Snapshot now() => battle.Now;
        bool Said(string words) => battle.Floats.Any(f => f.Text.Contains(words));
        // Sharp pictures take long where there is no graphics card, so only those that are kept are drawn.
        if (shown) RenderingServer.RenderLoopEnabled = false;
        async Task Picture(string name)
        {
            RenderingServer.RenderLoopEnabled = true;
            if (shown) await Frames(6);
            Shoot(name);
            RenderingServer.RenderLoopEnabled = !shown;
        }

        // All sixteen beside each other.
        string[] all = [.. world.Types.All.Where(t => t.Role == Role.Vehicle).Select(t => t.Id)];
        front = Field();
        var row = new List<int>();
        for (int n = 0; n < all.Length; n++) row.Add(await Put(all[n], 0, front + (n % 6 * 5 - 11) + (n / 6 * 5 - 5) * Map.Width, facing: 1.2f));
        battle.LookFrom(new Vector2(map.CentreX(front + 8) / 1000f, map.CentreY(front) / 1000f), shown ? 62 : 90, 0);
        await Frames(20);
        Check("all sixteen vehicles stand on the field", all.Length == 16 && row.All(i => now().Alive[i] && UnitModels.Has(world.Types[now().Type[i]].Model)), string.Join(' ', all.Where(id => !UnitModels.Has(world.Types[world.Types.Find(id)].Model))));
        await Picture("vehicles");

        // A tank that looks like a tree. The one of the enemy is not in what the screen reads, only its tree is.
        front = Field();
        int own = await Put("chameleon", 0, front), watcher = await Put("halberd", 0, front + 4 * Map.Width), theirs = await Put("chameleon", 1, front + 13);
        bool hidden = await Goes(() => now().Lies[own] && now().Poses.Count == 1 && !now().Alive[theirs], 12);
        Choose(watcher);
        Look(watcher, 80);
        await Frames(10);
        Check("an enemy that stands still looks like a tree, a rock or a wreck", hidden, $"{now().Lies[own]} {now().Poses.Count} {now().Alive[theirs]}");
        await Picture("posing");
        world.Stances[theirs] = Stance.Aggressive;
        bool shot = await Happens(() => now().Alive[theirs] && Said("Ambush"), 12);
        Check("whoever is shot at from there learns by whom", shot, $"{string.Join(", ", battle.Floats.Select(f => f.Text))} aim {world.Aim[theirs]} seen {now().Alive[theirs]} lying {world.IsLying(theirs)} hurt {now().Health[own]} {now().Health[watcher]}");

        // Pulled by a magnet: it warns, it says what helps, and it lets go when the crane is gone.
        front = Field();
        int tank = await Put("halberd", 0, front), crane = await Put("magnet-crane", 1, front + 13, Stance.Aggressive);
        Choose(tank);
        battle.LookFrom(new Vector2(map.CentreX(front + 10) / 1000f, map.CentreY(front) / 1000f), shown ? 62 : 80, 0);
        bool warned = await Goes(() => now().Charges.Any(c => c.At == tank && !c.Ours && c.Pulls && c.Part > 0.4f), 8, 2);
        await Until(() => bars.SaidOfVehicle.Contains("drive away"), 6); // the warning lasts less than a second from here: on a busy computer that can be a few frames
        Check("who is about to be pulled is told what to do", warned && bars.SaidOfVehicle.Contains("drive away"), bars.SaidOfVehicle);
        await Picture("reaching");
        float far = now().Place[tank].DistanceTo(now().Place[crane]);
        bool held = await Goes(() => now().Holds.Any(h => h.Unit == tank && h.By == crane && !h.Ours) && now().Crosses[tank] == Crossing.None, 6);
        await Frames(8);
        Check("who is held is told how to get free", held && bars.SaidOfVehicle.Contains("destroy the crane"), bars.SaidOfVehicle);
        Check("it stands beside the crane now", now().Place[tank].DistanceTo(now().Place[crane]) < far * 0.6f, $"{far} {now().Place[tank].DistanceTo(now().Place[crane])}");
        await Picture("held");
        for (int n = 0; n < 4; n++) await Put("longhorn", 0, front - 5 + (n - 1) * 3 * Map.Width, Stance.Aggressive);
        bool free = await Goes(() => now().Holds.Count == 0 && now().Alive[tank], 15);
        Check("it is free when the crane is hit hard enough or lets go", free && !world.IsMoving(tank));

        // A line that shows where the shot will go.
        front = Field();
        // So far from each other that neither pushes the other off the line, however long it takes until the third is there.
        int aimed = await Put("bulwark", 1, front + 13), behind = await Put("bulwark", 1, front + 21), rail = await Put("longhorn", 0, front, Stance.Aggressive);
        Choose(rail);
        Look(rail, 100);
        bool charging = await Happens(() => now().Charges.Any(c => c.By == rail && c.Ours && c.Part > 0.7f), 14);
        await Frames(4);
        await Picture("charging");
        bool through = await Happens(() => now().Alive[aimed] && now().Alive[behind] && now().Health[aimed] < 0.99f && now().Health[behind] < 0.99f, 14);
        await Frames(1);
        Check("a rail gun charges in sight of all, and goes through two tanks", charging && through, $"{charging} {now().Health[aimed]} {now().Health[behind]}");
        await Picture("rail");
        int prey = await Put("halberd", 0, front - 4 * Map.Width), hunter = await Put("longhorn", 1, front + 15 - 5 * Map.Width, Stance.Aggressive);
        bool told = await Goes(() => now().Charges.Any(c => c.By == hunter && !c.Ours), 12, 2);
        await Frames(4);
        Check("whoever is aimed at is told to step aside", told && bars.SaidOfVehicle.Contains("move aside"), bars.SaidOfVehicle);

        // A mirror throws lightning back, and says what works.
        front = Field();
        int crawler = await Put("coil-crawler", 0, front, Stance.Aggressive), mirror = await Put("mirror-tank", 1, front + 9);
        Look(crawler, 80);
        bool back = await Happens(() => now().Health[crawler] < 0.99f && Said("Thrown back"), 14);
        Check("whoever shoots at a mirror sees his own lightning come back, and what helps", back, $"{now().Health[crawler]}");
        await Picture("mirror");
        world.Stances[crawler] = Stance.HoldFire;

        // Wagons in a ring, a workshop with its gun, and fire on all sides.
        front = Field();
        int[] ring = [await Put("wagon-fort", 0, front), await Put("wagon-fort", 0, front + 3), await Put("wagon-fort", 0, front + 3 * Map.Width)];
        int walker = await Put("workshop-walker", 0, front + 6 + 2 * Map.Width);
        world.Health[ring[1]] = world.Health[ring[1]] * 6 / 10;
        Choose(ring[0], walker);
        Go(walker, -1, OrderKind.Ability);
        bool joined = await Goes(() => ring.All(i => now().Joined[i] == 2), 6);
        Look(ring[1], 70);
        await Frames(12);
        Check("three wagons join their armour", joined, string.Join(' ', ring.Select(i => now().Joined[i])));
        Check("a workshop puts up a gun beside it", Enumerable.Range(0, now().Count).Any(i => now().Alive[i] && world.Types[now().Type[i]].Id == "field-turret"));
        await Picture("wagons");
        front = Field();
        int turtle = await Put("turtle", 0, front, Stance.Aggressive), chariot = await Put("sun-chariot", 0, front - 6 + 3 * Map.Width, Stance.Aggressive);
        for (int n = 0; n < 3; n++) await Put("bulwark", 1, front + (n == 1 ? 4 : 1) + (n - 1) * 4 * Map.Width);
        Choose(chariot);
        Look(turtle, 80);
        bool burns = await Goes(() => now().Fires.Count > 0 && now().Aim[turtle] >= 0, 8, 1);
        await Goes(() => false, 1, 1);
        Check("a beam of the sun leaves burning ground", burns, $"{now().Fires.Count} {now().Aim[turtle]}");
        await Picture("flames");

        // A road over the sea at Flood, and a tank on it. Beside it somebody on long legs.
        for (int end = world.Tick + map.Clock.TicksUntil(TidePhase.Flood, world.Tick) + 100; world.Tick < end; Mend()) battle.SkipTo(Math.Min(end, world.Tick + 40));
        await Frames(4);
        int sea = Enumerable.Range(0, map.Cells).Where(c => c % Map.Width > 12 && c % Map.Width < Map.Width - 30 && Enumerable.Range(0, 10).All(n => map.Has(c + n) && map.CanPave(c + n) && map.IsClosed(Mover.Land, c + n, world.Tick) && map.CanPark(Mover.Land, c + n))).DefaultIfEmpty(-1).MinBy(c => map.Between(Math.Max(0, c), map.Front(0)));
        Check("there is a flat that the sea covers", sea >= 0, $"{map.Clock.Phase(world.Tick)} {Enumerable.Range(0, map.Cells).Count(map.CanPave)} {Enumerable.Range(0, map.Cells).Count(c => map.CanPave(c) && map.IsClosed(Mover.Land, c, world.Tick))} winner {battle.Match.Winner} tick {world.Tick}");
        if (sea < 0) return;
        int breaker = await Put("icebreaker", 0, sea), strider = await Put("strider", 0, sea + 2 + 4 * Map.Width);
        await Goes(() => now().Roads.Count > 0, 3);
        Go(breaker, sea + 9);
        Go(strider, sea + 7 + 4 * Map.Width);
        bool road = await Goes(() => now().Roads.Count > 30 && now().Place[breaker].DistanceTo(now().Place[strider]) > 5 && world.CellOf(breaker) >= sea + 7, 12);
        int follower = await Put("halberd", 0, sea + 1);
        Choose(breaker, follower);
        Go(follower, sea + 3);
        await Goes(() => now().Moving[follower] && now().Place[follower].DistanceTo(now().Place[breaker]) < 26, 8);
        Look(breaker, 80);
        await Frames(10);
        Check("an icebreaker leaves a road at Flood, and a tank stands on it", road && now().Alive[follower] && now().Place[follower].Y > battle.WaterLevel, $"{now().Roads.Count} {now().Place[follower].Y} {battle.WaterLevel}");
        Check("long legs stand on the ground of the sea", now().Alive[strider] && now().Place[strider].Y < battle.WaterLevel - 0.3f, $"{now().Place[strider].Y} {battle.WaterLevel}");
        await Picture("road");
    }
}
