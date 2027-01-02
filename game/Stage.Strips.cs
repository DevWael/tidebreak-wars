using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --strip=SCENE plays what soldiers do in a real match and follows them from near, one picture after another:
// leap, transport, ship, house, walk, aim, work, shots, rest (nobody tells them anything), knock (something bursts beside them), wade, fight (two squads). --who=TYPE,TYPE says which soldiers. tools/strips.sh puts the pictures side by side.
public partial class Stage
{
    private (Battle Battle, Func<Vector3> At, float Far, float Yaw, float Steep)? _follow;

    private async Task Strip(Battle battle, string scene)
    {
        World world = battle.Match.World;
        Map map = world.Map;
        battle.HideHud();
        UnitModels.Close = true; // as the photo mode has it
        string[] who = Option("who", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        float turn = Mathf.DegToRad(Option("turn", "0").ToFloat()), far = Option("far", "15").ToFloat();
        int every = Option("every", "3").ToInt(), count = Option("count", "10").ToInt();
        int Put(string type, int player, int cell) => world.Add(world.Types.Find(type), (byte)player, cell);
        void Give(int unit, OrderKind kind, int cell = -1, int target = -1) => world.Give(new Command(world.Player[unit], kind, cell, target, [world.IdOf(unit)]));
        void Calm(int unit) => Give(unit, OrderKind.SetStance, (int)Stance.HoldFire);
        async Task Frames(int n) { for (; n > 0; n--) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async Task Until(Func<bool> done, double seconds)
        {
            GetViewport().Disable3D = true;
            for (int end = world.Tick + (int)(seconds * Tide.TicksPerSecond); !done() && world.Tick < end;) await Frames(1);
            GetViewport().Disable3D = false;
            GD.Print($"{scene}: {(done() ? "it begins" : "IT NEVER BEGAN")} at {world.Tick}");
        }
        void Look(Func<Vector3> at)
        {
            _follow = (battle, at, far, turn, Mathf.DegToRad(Option("steep", "20").ToFloat()));
            battle.LookFrom(new Vector2(at().X, at().Z), 40, 0);
        }
        async Task Film(Func<Vector3> at, string name)
        {
            for (int n = 0; n < count; n++)
            {
                Look(at);
                for (int f = 0; f < every; f++) { await Frames(1); if (OS.GetCmdlineUserArgs().Contains("--tell")) { GD.Print($"{name} {n}: tick {world.Tick} at {at()} {string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Kind[i] == Mover.Foot).Select(i => $"{i}:{world.HouseOf(i)}/{world.Order[i]}"))}"); foreach (Event e in battle.Now.Events) GD.Print($"{name} {n}: {e}"); } }
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}-{n:00}.png");
            }
        }
        // Flat dry ground with room, not in a base.
        int Field()
        {
            string on = Option("on", ""); // the ground he has to stand on, with less room then: --on=snow, --on=sand
            if (on != "") return Enumerable.Range(map.Width * 14, map.Cells - map.Width * 28).First(c => c % map.Width > 24 && c % map.Width < map.Wide - 45 && !map.InBase(0, c, 12) && Enumerable.Range(-2, 24).All(n => GroundKind.All[map.Kind[c + n]].Id == on && map.CanPark(Mover.Foot, c + n) && map.Ground[c + n] > 2000 && !map.Hides(c + n)));
            for (int cell = map.Width * 14; cell < map.Cells - map.Width * 14; cell += 3)
            {
                if (cell % map.Width < 24 || cell % map.Width > map.Wide - 45 || map.InBase(0, cell, 12) || map.InBase(1, cell, 12)) continue;
                bool open = true;
                for (int y = -6; y <= 6 && open; y += 2)
                    for (int x = -10; x <= 34 && open; x += 2)
                        open = cell + x + y * map.Width is var at && map.CanPark(Mover.Land, at) && !map.IsClosed(Mover.Land, at, world.Tick + 60 * Tide.TicksPerSecond) && Math.Abs(map.Ground[at] - map.Ground[cell]) < 1500 && !map.Hides(at);
                if (open) return cell;
            }
            throw new InvalidOperationException("no field");
        }

        if (scene == "leap")
        {
            (int from, int to) = Cliff(map, world.Tick);
            int trooper = Put(who.FirstOrDefault("sky-trooper"), 0, from);
            await Frames(3);
            Give(trooper, OrderKind.Move, to);
            await Until(() => battle.Now.Crosses[trooper] == Crossing.Leap, 12);
            await Film(() => battle.PlaceOf(trooper), scene);
            return;
        }
        if (scene == "house")
        {
            House house = map.Houses.First(h => !h.IsWall && h.Room == 4 && h.Doors.All(d => map.NeverCloses(Mover.Land, d)));
            int[] men = [.. (who.Length > 0 ? who : ["riflemen", "missile-team"]).Select(w => Put(w, 0, house.Doors[0]))];
            foreach (int i in men) { Calm(i); Give(i, OrderKind.Enter, house.Cells[0]); }
            await Until(() => men.All(i => world.HouseOf(i) >= 0 && world.Order[i] == OrderKind.None), 25);
            await Frames(20);
            foreach (int i in men) Give(i, OrderKind.Leave);
            await Until(() => world.HouseOf(men[0]) < 0, 15);
            // From where nothing stands before them.
            turn = Enumerable.Range(0, 16).Select(n => n * Mathf.Tau / 16).MinBy(t => Enumerable.Range(1, (int)(far / 2)).Count(n => map.HouseAt(map.CellAt(world.X[men[0]] + (int)(2000 * n * Mathf.Sin(t)), world.Y[men[0]] + (int)(2000 * n * Mathf.Cos(t)))) >= 0));
            await Film(() => battle.PlaceOf(men[0]), scene);
            return;
        }
        // With --hill it is the longest way up that soldiers can go.
        int Hill() => Enumerable.Range(map.Width * 14, map.Cells - map.Width * 28).Where(c => c % map.Width is var x && x > 24 && x < map.Wide - 45 && Enumerable.Range(0, 16).All(n => map.CanPark(Mover.Foot, c + n * 2) && !map.Hides(c + n * 2)))
            .MaxBy(c => Enumerable.Range(0, 15).Min(n => map.Ground[c + n * 2 + 2] - map.Ground[c + n * 2]) + (map.Ground[c + 30] - map.Ground[c]) / 15);
        int field = OS.GetCmdlineUserArgs().Contains("--hill") ? Hill() : Field();
        if (OS.GetCmdlineUserArgs().Contains("--hill")) GD.Print($"{scene}: up {map.Ground[field + 30] - map.Ground[field]} mm over 30 cells");
        UnitModels.AlwaysFalls = true;
        if (scene == "wall") { foreach (string wall in who) await Walls(battle, (byte)(wall[^1] - '0'), far, turn, Mathf.DegToRad(Option("steep", "32").ToFloat())); return; }
        if (scene == "gun") { await Guns(battle, who, field, far, turn, Mathf.DegToRad(Option("steep", "24").ToFloat())); return; } // Stage.Guns.cs
        if (scene == "lineup") { await Lineup(battle, field, who, Frames); return; } // Stage.Lineup.cs
        if (scene is "rest" or "knock" or "wade" or "fight" or "home") // home: a tank of their own comes by
        {
            string[] kinds = who.Length > 0 ? who : ["riflemen"];
            int start = scene != "wade" ? field : Enumerable.Range(0, map.Cells - 24).Where(c => map.Has(c) && !map.InBase(0, c, 12)).MinBy(c => Enumerable.Range(0, 12).Sum(n => Math.Abs(battle.WaterLevel * 1000 - map.Ground[c + n * 2] - 550) + (map.CanPark(Mover.Foot, c + n * 2) ? 0 : 5000)));
            int one = Put(kinds[0], 0, start), two = scene == "fight" ? Put(kinds.ElementAtOrDefault(1) ?? "conscripts", 1, start + 9) : scene == "home" ? Put("halberd", 0, start + 26) : -1;
            Calm(one);
            await Frames(3);
            Look(() => battle.PlaceOf(one)); // men whom nobody sees do nothing
            GetViewport().Disable3D = true;
            if (scene == "rest") await Frames(Option("after", "20").ToInt() * 15);
            if (scene is "wade") { Give(one, OrderKind.Move, start + 22); await Frames(30); }
            if (scene is "home") { Give(two, OrderKind.Move, start - 20 - 5 * map.Width); for (int n = 0; n < 150 && !Enumerable.Range(0, battle.Now.Figures[one]).Any(m => battle.DoesNow(one, m) == "wave"); n++) await Frames(1); }
            if (scene is "fight")
            {
                Calm(two);
                (world.Health[one], world.Health[two]) = (world.TypeOf(one).Health * 100, world.TypeOf(two).Health * 100);
                Give(one, OrderKind.Attack, -1, world.IdOf(two)); Give(two, OrderKind.Attack, -1, world.IdOf(one));
                await Frames(Option("after", "2").ToInt() * 15);
            }
            GetViewport().Disable3D = false;
            if (scene == "knock") { Look(() => battle.PlaceOf(one)); await Frames(2); }
            if (scene == "knock") battle.Smoke.Explode(battle.PlaceOf(one) + new Vector3(3.5f, 0.3f, 1), 1.2f);
            for (int n = 0; n < count; n++)
            {
                Vector3 middle = two >= 0 && scene == "fight" ? (battle.PlaceOf(one) + battle.PlaceOf(two)) / 2 : battle.PlaceOf(one);
                Look(() => middle);
                GetViewport().Disable3D = true;
                await Frames(Math.Max(0, every - 2));
                GetViewport().Disable3D = false;
                await Frames(Math.Min(2, every));
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{scene}-{kinds[0]}-{n:00}.png");
                if (OS.GetCmdlineUserArgs().Contains("--tell")) GD.Print($"{scene}: {n} {string.Join(" ", Enumerable.Range(0, battle.Now.Figures[one]).Select(m => battle.DoesNow(one, m)))}");
            }
            return;
        }
        if (scene == "weight") { foreach (string type in who.Length > 0 ? who : ["halberd"]) await Weigh_(battle, type, field, far, turn, Mathf.DegToRad(Option("steep", "20").ToFloat())); return; } // Stage.Weight.cs
        if (scene is "transport" or "ship")
        {
            int home = scene == "ship" ? Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Home(0, Mover.Land))).MinBy(c => map.Between(c, map.Harbour(0))) : field;
            int ferry = Put(scene == "ship" ? "drawbridge" : "haversack", 0, scene == "ship" ? map.Harbour(0) : field + 6);
            int[] men = [.. (who.Length > 0 ? who : ["riflemen", "missile-team", "conscripts"]).Select((w, n) => Put(w, 0, home + n * 3))];
            foreach (int i in men) { Calm(i); Give(i, OrderKind.Enter, target: world.IdOf(ferry)); }
            await Until(() => men.All(world.IsAboard), 60);
            await Frames(20);
            Give(ferry, OrderKind.Leave);
            await Until(() => men.Any(i => !world.IsAboard(i)), 30);
            int first = men.FirstOrDefault(i => !world.IsAboard(i), men[0]);
            await Film(() => battle.PlaceOf(first), scene);
            return;
        }
        foreach (string type in who.Length > 0 ? who : scene == "work" ? ["engineers", "sappers"] : ["riflemen"])
        {
            int man = Put(type, 0, field), other = -1;
            await Frames(3);
            if (scene == "walk") { Calm(man); if (Option("after", "20").ToInt() < 1) await Frames(60); Give(man, OrderKind.Move, field + Option("way", "30").ToInt()); await Frames(Option("after", "20").ToInt()); }
            else if (scene == "work")
            {
                other = Put("halberd", 0, field + 4);
                world.Health[other] = world.TypeOf(other).Health * 20;
                await Until(() => world.HandsOn(man) >= 0, 15);
                await Frames(20);
            }
            else // aim, shots
            {
                other = Put("bulwark", 1, field + (scene == "aim" ? 34 : 12));
                Calm(other);
                await Frames(2);
                Give(man, OrderKind.Attack, -1, world.IdOf(other));
                int tick = world.Tick;
                if (scene == "shots") { await Until(() => world.Tick > tick + 40 && battle.Now.Events.Any(e => e.Kind is EventKind.Shot or EventKind.Miss && e.Unit == man), 12); }
                else await Until(() => map.Between(world.CellOf(man), world.CellOf(other)) < 49_000L * 49_000, 15); // he sees it, goes on, stops and shoots
            }
            await Film(() => battle.PlaceOf(man), $"{scene}-{type}");
            foreach (int gone in new[] { man, other }) if (gone >= 0 && world.Alive[gone]) battle.Wreck(gone);
            await Frames(30);
        }
    }

    /// <summary>A place at a cliff that only a jump goes over, and the place behind it.</summary>
    private static (int, int) Cliff(Map map, int tick)
    {
        for (int cell = map.Width * 6; cell < map.Cells - map.Width * 6; cell++)
            if (map.CanPark(Mover.Foot, cell) && !map.IsClosed(Mover.Land, cell, tick))
                foreach (int over in (int[])[cell + 12, cell + 12 * map.Width])
                    if (map.Has(over) && map.CanPark(Mover.Foot, over) && map.Region(Mover.Foot, over) == map.Region(Mover.Foot, cell) && !map.IsClosed(Mover.Land, over, tick)
                        && Math.Abs(map.Ground[over] - map.Ground[cell]) >= 3000 && map.Between(cell, over) <= 30_000L * 30_000) return (cell, over);
        throw new InvalidOperationException("no cliff");
    }

    private void Follow()
    {
        if (_follow is not { } eye) return;
        Vector3 at = eye.At() + Vector3.Up * 1.8f;
        eye.Battle.Camera.Fov = Option("fov", "45").ToFloat();
        eye.Battle.Camera.LookAtFromPosition(at + new Vector3(0, eye.Far * Mathf.Sin(eye.Steep), eye.Far * Mathf.Cos(eye.Steep)).Rotated(Vector3.Up, eye.Yaw), at);
    }
}
