using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=warriors: the soldiers of the big arsenal: each stands on the field once, and what each of them does shows, for the one who does it and for the one it happens to.
public partial class SelfTest
{
    private async Task CheckWarriors()
    {
        CheckWhole();
        await Press("Easy");
        MatchChoice.SetCountry("germany");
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
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        int front = map.Front(0);
        int Type(string id) => world.Types.Find(id);
        async Task<int> Put(string id, int player, int cell, Stance stance = Stance.HoldFire)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(Type(id), (byte)player, cell);
            world.Stances[unit] = stance;
            battle.Paused = false;
            await Until(() => battle.Now.Count > unit && battle.Now.Alive[unit] && battle.Now.Id[unit] == world.IdOf(unit), 60);
            return unit;
        }
        // Each scene has a dry and even place of its own, so that nobody disturbs it.
        var used = new List<int>();
        int Field()
        {
            for (int cell = Map.Width * 12; cell < map.Cells - Map.Width * 12; cell += 3)
            {
                if (cell % Map.Width < 22 || cell % Map.Width > Map.Width - 45 || map.InBase(0, cell, 12) || map.InBase(1, cell, 12) || used.Any(u => map.Between(u, cell) < 95_000L * 95_000)) continue;
                bool open = true;
                for (int y = -6; y <= 6 && open; y += 2)
                    for (int x = -18; x <= 38 && open; x += 2)
                        open = cell + x + y * Map.Width is var at && map.CanPark(Mover.Foot, at) && map.CanPark(Mover.Land, at) && !map.IsClosed(Mover.Land, at, world.Tick + 60 * Tide.TicksPerSecond) && Math.Abs(map.Ground[at] - map.Ground[cell]) < 1500 && !map.Hides(at);
                if (!open) continue;
                used.Add(cell);
                return cell;
            }
            Check("there is a place for another scene", false, $"{used.Count}");
            return front;
        }
        void Choose(params int[] units) { battle.Selected.Clear(); battle.Selected.UnionWith(units); }
        void Go(int unit, int cell, OrderKind kind = OrderKind.Move, int target = -1) { battle.Rest().Wait(); battle.Match.Give(new Command(world.Player[unit], kind, cell, target < 0 ? -1 : world.IdOf(target), [world.IdOf(unit)])); } // never while the rules work
        async Task<bool> Goes(Func<bool> done, int seconds)
        {
            for (int n = 0; n < seconds * Tide.TicksPerSecond / 4 && !done(); n++) { battle.SkipTo(world.Tick + 4); await Frames(1); }
            return done();
        }
        void Look(int unit, float zoom, float yaw = 0) => battle.LookFrom(Flat(battle.PlaceOf(unit)), shown ? zoom * 0.7f : zoom, yaw);
        Snapshot now() => battle.Now;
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
        string[] all = [.. world.Types.All.Where(t => t.Role == Role.Warrior).Select(t => t.Id)];
        front = Field();
        var row = new List<int>();
        for (int n = 0; n < all.Length; n++) row.Add(await Put(all[n], 0, front + (n % 8 - 4) * 4 + (n / 8 * 5 - 2) * Map.Width));
        battle.LookFrom(new Vector2(map.CentreX(front) / 1000f, map.CentreY(front) / 1000f), 34, 0);
        await Frames(20);
        Check("all sixteen warriors stand on the field", all.Length == 16 && row.All(i => now().Alive[i] && UnitModels.Has(world.Types[now().Type[i]].Model)), string.Join(' ', row.Where(i => !UnitModels.Has(world.Types[world.Type[i]].Model)).Select(i => world.TypeOf(i).Id)));
        await Picture("warriors");

        // Taken over: both see who does it and what helps.
        front = Field();
        int tank = await Put("halberd", 0, front), mesmer = await Put("mesmer", 1, front + 24, Stance.Aggressive);
        Choose(tank);
        await Tap(Key.Key1, ctrl: true);
        Look(tank, 60);
        bool warned = await Goes(() => now().Charms.Any(c => c.Unit == tank && !c.Done && !c.Ours && c.By == mesmer), 6);
        await Frames(6);
        Check("who is about to be taken over is told what to do", warned && bars.SaidOfCharm.Contains("shoot him!"), bars.SaidOfCharm);
        await Picture("charming");
        bool taken = await Goes(() => now().Lent[tank], 8);
        await Frames(8);
        Check("a tank that was taken over says who has it, and is no longer chosen", taken && now().Alive[mesmer] && bars.SaidOfCharm.Contains("shoot him!") && !battle.Selected.Contains(tank), bars.SaidOfCharm);
        await Picture("charmed");
        for (int n = 0; n < 3; n++) await Put("riflemen", 0, front + 14 + n * 3 * Map.Width, Stance.Aggressive);
        bool free = await Goes(() => !now().Lent[tank] && now().Alive[tank] && now().Player[tank] == 0, 20);
        Check("it comes back to its player and to its group", free && battle.GroupMembers(1) is { Length: 1 } back && back[0] == tank);

        // Nobody is hurt: the key says "not now", and the ability is not used up.
        int crew = await Put("engineers", 0, front + 14 * Map.Width);
        world.Auto[crew] = false; // or they would be faster than the key
        await Goes(() => false, 1);
        Choose(crew);
        await Frames(12);
        await Tap(Key.F);
        await Goes(() => false, 1);
        Check("a repair for nobody only sounds the refusal, and stays ready", battle.Sounds.LastPlayed == "deny" && world.AbilityReady[crew] <= world.Tick, $"{battle.Sounds.LastPlayed} ready at {world.AbilityReady[crew]} of {world.Tick}");
        int hurt = await Put("halberd", 0, front + 4 + 14 * Map.Width);
        world.Health[hurt] = world.TypeOf(hurt).Health * 40;
        await Goes(() => false, 1);
        await Frames(12);
        await Tap(Key.F);
        bool mends = await Goes(() => world.AbilityReady[crew] > world.Tick, 2);
        Check("with somebody hurt beside it the same key repairs", mends && battle.Sounds.LastPlayed != "deny", $"{battle.Sounds.LastPlayed} ready at {world.AbilityReady[crew]} of {world.Tick}");

        // Copies: only their own player knows.
        front = Field();
        int artist = await Put("illusionist", 0, front), model = await Put("halberd", 0, front + 5 + 3 * Map.Width), other = await Put("illusionist", 1, front + 30);
        await Put("bulwark", 1, front + 34);
        int before = now().Army[0];
        Go(artist, -1, OrderKind.Ability);
        Go(other, -1, OrderKind.Ability);
        bool copied = await Goes(() => Enumerable.Range(0, now().Count).Count(i => now().Alive[i] && now().CopyLeft[i] > 0) == 3, 4);
        int copy = Enumerable.Range(0, now().Count).FirstOrDefault(i => now().Alive[i] && now().CopyLeft[i] > 0, -1);
        Check("nothing that the screen reads says which enemy is a copy", Enumerable.Range(0, now().Count).All(i => now().Team[i] == battle.Side || now().CopyLeft[i] == 0) && Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.IsCopy(i) && world.Team[i] != battle.Side));
        Look(model, 60);
        if (copy >= 0) Choose(copy);
        await Frames(12);
        await Picture("copies");
        Check("copies stand beside the tank, and the army is not counted higher", copied && now().Army[0] == before, $"{before} {now().Army[0]}");

        // The storm.
        front = Field();
        int conjurer = await Put("sand-conjurer", 0, front), hidden = await Put("halberd", 0, front + 5);
        Choose(conjurer);
        Look(conjurer, 80);
        Go(conjurer, -1, OrderKind.Ability);
        bool storm = await Goes(() => now().Storms.Count == 1, 4);
        await Frames(70);
        Check("a sandstorm stands on the field", storm && now().Storms[0].Ours && now().Alive[hidden]);
        await Picture("storm");

        // The drums and the shield.
        front = Field();
        int drummer = await Put("thunder-drummer", 0, front), tiger = await Put("halberd", 0, front + 6), bearer = await Put("shield-bearer", 0, front + 4 * Map.Width);
        Choose(drummer, bearer);
        Go(tiger, front + 12, OrderKind.Move);
        bool heard = await Goes(() => now().Suffers(tiger, ConditionLook.Drums), 3);
        Look(drummer, 60);
        await Frames(30);
        Check("who is near the drums hears them", heard);
        await Picture("drums");

        // A jump over a cliff, and a tunnel.
        (int from, int to) = Cliff();
        int trooper = await Put("sky-trooper", 0, from);
        Choose(trooper);
        Go(trooper, to);
        bool jumps = await Goes(() => now().Crosses[trooper] == Crossing.Leap && now().Crossed[trooper] > 0.4f, 12);
        float high = now().Place[trooper].Y - Snapshot.GroundAt(map, (int)(now().Place[trooper].X * 1000), (int)(now().Place[trooper].Z * 1000));
        Check("a trooper flies over the cliff", jumps && high > 2, $"{high}");
        Look(trooper, 60);
        await Frames(3);
        await Picture("jump");
        front = Field();
        int mole = await Put("mole", 0, front);
        Choose(mole);
        Go(mole, front + 34);
        bool dug = await Goes(() => now().Crosses[mole] == Crossing.Dig && now().DownIn[mole] < 50, 30);
        Look(mole, 60);
        await Frames(16);
        Check("a mole goes under the ground, and the earth shakes where he comes up", dug);
        await Picture("tunnel");

        // Marked, and walking on the sea.
        front = Field();
        int guard = await Put("summit-guard", 0, front, Stance.Aggressive), prey = await Put("bulwark", 1, front + 22);
        bool marked = await Goes(() => now().Alive[prey] && now().Suffers(prey, ConditionLook.Mark), 12);
        Look(prey, 60);
        await Frames(6);
        Check("a marked tank carries a sign", marked && now().Alive[guard]);
        await Picture("marked");
        battle.SkipTo(world.Tick + map.Clock.TicksUntil(TidePhase.Flood, world.Tick) + 100);
        await Frames(4);
        int sea = Enumerable.Range(0, map.Cells).Where(c => map.IsClosed(Mover.Land, c, world.Tick) && map.CanPark(Mover.Foot, c) && map.IsClosed(Mover.Land, c + 14, world.Tick) && map.CanPark(Mover.Foot, c + 14)).MinBy(c => map.Between(c, front));
        int walker = await Put("frost-walker", 0, sea);
        Choose(walker);
        Go(walker, sea + 14);
        bool walks = await Goes(() => now().OnIce[walker] && now().Moving[walker], 6);
        await Goes(() => !now().Moving[walker], 5);
        Look(walker, 50);
        await Frames(10);
        Check("a frost walker goes over the sea and does not swim", walks && !now().Swims[walker] && now().Place[walker].Y > battle.WaterLevel - 0.2f, $"{now().Place[walker].Y} {battle.WaterLevel}");
        await Picture("ice");

        // Two dry places with a cliff between them that is far to walk round.
        (int, int) Cliff()
        {
            for (int cell = Map.Width * 6; cell < map.Cells - Map.Width * 6; cell++)
            {
                if (!map.CanPark(Mover.Foot, cell) || map.IsClosed(Mover.Land, cell, world.Tick)) continue;
                foreach (int way in (int[])[12, 12 * Map.Width])
                {
                    int over = cell + way;
                    if (!map.Has(over) || !map.CanPark(Mover.Foot, over) || map.Region(Mover.Foot, over) != map.Region(Mover.Foot, cell) || map.IsClosed(Mover.Land, over, world.Tick)) continue;
                    if (Math.Abs(map.Ground[over] - map.Ground[cell]) < 3000 || map.Between(cell, over) > 30_000L * 30_000) continue;
                    if (map.Between(cell, front) < 200_000L * 200_000) return (cell, over);
                }
            }
            return (front, front + 12);
        }
    }

    /// <summary>From the usual height a soldier is coarser, but he has his head and his legs: for a long time nearly nobody had both.</summary>
    private void CheckWhole()
    {
        var bad = new List<string>();
        int most = 0;
        foreach (string file in UnitModels.Soldiers.Where(f => ResourceLoader.Exists(f)))
        {
            Mesh[] levels = UnitModels.LoadLevels(file);
            (float head, float legs, _) = Skin(levels[2]);
            (float hasHead, float hasLegs, int triangles) = Skin(levels[3]);
            most = Math.Max(most, triangles);
            if (hasHead < 0.35f * head || hasLegs < 0.35f * legs || triangles > 340) bad.Add($"{file.GetFile()}: head {hasHead / head:0.00}, legs {hasLegs / legs:0.00}, {triangles} triangles");
        }
        Check("every soldier has a head and legs from the usual height too", bad.Count == 0, bad.Count == 0 ? $"{UnitModels.Soldiers.Count} soldiers, at most {most} triangles" : string.Join("; ", bad));

        // How much of him there is in the upper fifth and in the lowest quarter of his height.
        static (float Head, float Legs, int Triangles) Skin(Mesh mesh)
        {
            Vector3[] at = mesh.GetFaces();
            Aabb box = mesh.GetAabb();
            float head = 0, legs = 0;
            for (int t = 0; t < at.Length; t += 3)
            {
                float high = ((at[t].Y + at[t + 1].Y + at[t + 2].Y) / 3 - box.Position.Y) / box.Size.Y, skin = (at[t + 1] - at[t]).Cross(at[t + 2] - at[t]).Length();
                if (high > 0.8f) head += skin;
                if (high < 0.25f) legs += skin;
            }
            return (head, legs, at.Length / 3);
        }
    }
}
