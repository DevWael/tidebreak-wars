using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=arsenal: the defences of the big arsenal: the page they stand on, and what each of them does on the screen.
public partial class SelfTest
{
    private async Task CheckArsenal()
    {
        await Press("Easy");
        MatchChoice.SetCountry("pakistan");
        MatchChoice.SetEnemy("russia");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        BaseView own = battle.Base!;
        int home = world.Map.Home(0, Mover.Land);
        int Type(string id) => world.Types.Find(id);
        async Task<int> Put(string id, int player, int cell)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(Type(id), (byte)player, cell);
            world.Charge(unit);
            for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
            battle.Paused = false;
            await Until(() => battle.Now.Count > unit && battle.Now.Alive[unit], 60);
            return unit;
        }
        void Run(int seconds) => battle.SkipTo(world.Tick + seconds * Tide.TicksPerSecond);

        // The page: what the union has, and one thing that only this country has.
        await Tap(Key.R);
        await Frames(3);
        int[] offers = own.Offers(Tab.Defences);
        Check("the page for defences has those of the union and one of the country",
            battle.OpenTab == Tab.Defences && new[] { "lens-tower", "shield-dome", "harpoon-pier", "crystal-spire" }.All(id => offers.Contains(Type(id)) && menu.Pictures.ContainsKey(Type(id))) && !offers.Contains(Type("storm-coil")) && !offers.Contains(Type("vanishing-gun")));
        Rect2 screen = GetViewport().GetVisibleRect();
        foreach (int count in (int[])[6, 8, 9, 10, 12, 13, 16, 17, 25])
        {
            menu.Stuffed = [.. world.Types.All.Where(t => t.MadeBy.Length > 0).Take(count).Select(t => t.Index)];
            await Frames(3);
            var seen = new HashSet<int>(menu.Pictures.Keys);
            Rect2[] boxes = [.. menu.Pictures.Values];
            bool fits = boxes.All(b => screen.Encloses(b.Grow(8))) && boxes.All(a => boxes.Count(b => a.Grow(-1).Intersects(b)) == 1);
            if (count is 12 or 16 or 17) Shoot($"page-{count}");
            for (int leaf = BuildMenu.Most; leaf < count; leaf += BuildMenu.Most)
            {
                menu.NextLeaf();
                await Frames(3);
                seen.UnionWith(menu.Pictures.Keys);
            }
            Check($"a page with {count} pictures shows all of them, none on top of another", fits && seen.Count == count, $"{seen.Count} {boxes.LastOrDefault()} {screen}");
        }
        menu.Stuffed = null;
        await Frames(3);

        // The key of the page held down, and a number.
        int[] group = [.. battle.Selected];
        await Put("fusion-plant", 0, home + 24 * Map.Width);
        await Put("radar-uplink", 0, home + 24 * Map.Width + 14);
        await Put("barracks", 0, home + 24 * Map.Width - 14);
        Run(2);
        await Frames(4);
        int spire = Array.IndexOf(offers, Type("crystal-spire")), jobs = own.Jobs.Count(j => j.Type == Type("crystal-spire"));
        Hold(Key.R, true);
        await Frames(3);
        Shoot("page-numbers");
        await Tap(Key.Key1 + spire);
        Hold(Key.R, false);
        await Until(() => own.Jobs.Any(j => j.Type == Type("crystal-spire")), 90);
        Check("the key of the page and a number order the building", spire is >= 0 and < 9 && own.Jobs.Count(j => j.Type == Type("crystal-spire")) == jobs + 1, $"number {spire + 1}: {own.Why(Type("crystal-spire"))}");
        Check("the number chooses no group meanwhile", battle.Selected.SetEquals(group));

        // What they do. The enemy stands in front of them.
        int front = world.Map.Front(0), dome = await Put("shield-dome", 0, front);
        Run(1);
        await Frames(4);
        battle.LookFrom(Flat(battle.PlaceOf(dome)), 90, 0);
        battle.Selected.Clear();
        battle.Selected.Add(dome);
        // Its picture in the menu, with the card that says what it is for.
        Vector2 at = Window(menu.Pictures[Type("crystal-spire")].GetCenter());
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Frames(40);
        Check("a dome stands over its building", battle.Now.Dome[dome] && battle.Now.Store[dome] > 0.9f, $"{battle.Now.Dome[dome]} {battle.Now.Store[dome]}");
        Shoot("dome");
        int tower = await Put("winter-tower", 1, front + 40), tank = await Put("halberd", 0, front + 30);
        await Put("heat-plant", 1, front + 40 + 12 * Map.Width);
        battle.Paused = true;
        await Frames(3);
        world.Stances[tower] = Stance.Aggressive;
        battle.Paused = false;
        bool cold = false, ice = false;
        for (int n = 0; n < 60 && !ice && battle.Now.Alive[tank]; n++)
        {
            battle.SkipTo(world.Tick + 4);
            await Frames(1);
            cold |= battle.Now.Suffers(tank, ConditionLook.Frost) && battle.Now.Drag[tank] > 0;
            ice |= battle.Now.Suffers(tank, ConditionLook.Ice);
        }
        await Frames(2);
        Shoot("frozen");
        Check("a tank in the cold gets slower and then stands in ice", cold && ice, $"cold {cold}, ice {ice}, alive {battle.Now.Alive[tank]}");
        await Frames(10); // drawing all of it raises no error: CheckErrors
        await CheckNoPower(battle, front - 40, Put);
    }

    /// <summary>A defence without power is dark, its gun hangs, and the sign of power stands over it, from near and from far: docs/arsenal.md.</summary>
    private async Task CheckNoPower(Battle battle, int near, Func<string, int, int, Task<int>> put)
    {
        World world = battle.Match.World;
        BaseView own = battle.Base!;
        int Type(string id) => world.Types.Find(id);
        IReadOnlyList<Vector2> signs = main.Hud!.Part<UnitBars>().Off;
        async Task Settle() { await Frames(3); battle.SkipTo(world.Tick + 2); await Frames(50); }
        async Task Add(string id, int player, int count, int cell)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait();
            for (int n = 0; n < count; n++) world.Stances[world.Add(Type(id), (byte)player, cell + n * 8)] = Stance.HoldFire;
            battle.Paused = false;
        }
        float Tip(int slot) => BuildingModels.Moved(world.TypeOf(slot), battle.Buildings.LastOf(slot).Moves, 2, new Vector3(0.5f, 3.4f, 5.1f)).Y;
        int Light(int slot) => (int)battle.Buildings.LastOf(slot).Moves.A;
        battle.Selected.Clear();
        await Add("fusion-plant", 0, 4, near + 40 * Map.Width);
        int gun = await put("sentinel-turret", 0, near), bunker = await put("pillbox", 0, near + 9), foe = await put("sentinel-turret", 1, near + 18);
        await Add("heat-plant", 1, 3, world.Map.Home(1, Mover.Land));
        battle.LookFrom(Flat(battle.PlaceOf(bunker)), 70, 0);
        await Settle();
        float up = Tip(gun);
        Check("with power no sign stands over the defences", !own.LowPower && signs.Count == 0 && Light(gun) != 6 && !battle.Now.Unpowered[gun] && !battle.Now.Unpowered[foe], $"{own.PowerMade - own.PowerUsed}, {signs.Count} signs");
        Shoot("power-on");
        await Add("pulse-array", 0, 16, near + 60 * Map.Width);
        await Add("pulse-array", 1, 16, world.Map.Home(1, Mover.Land) + (world.IsTurned(foe) ? -40 : 40) * Map.Width);
        await Settle();
        Check("without power the gun hangs, its light is out and the sign stands over it, but not over a bunker that needs none", own.LowPower && battle.Now.Unpowered[gun] && Light(gun) == 6 && Tip(gun) < up - 1 && !battle.Now.Unpowered[bunker] && Light(bunker) != 6, $"{own.PowerMade - own.PowerUsed}, light {Light(gun)}, tip {up:F1} and {Tip(gun):F1}");
        Check("so it does over an enemy's in sight, and nobody learns it of one in the fog", battle.Now.Unpowered[foe] && Light(foe) == 6 && signs.Count == 2 && Enumerable.Range(0, battle.Now.Count).Any(i => world.Alive[i] && world.Player[i] == 1 && world.NoPower[i] && !battle.Now.Alive[i])
            && Enumerable.Range(0, battle.Now.Count).All(i => battle.Now.Alive[i] || !battle.Now.Remembered[i] || !battle.Now.Unpowered[i]), $"{battle.Now.Unpowered[foe]} {signs.Count} signs");
        Shoot("power-off");
        battle.LookFrom(Flat(battle.PlaceOf(bunker)), 330, 0);
        await Frames(4);
        Check("the signs are there from far away too", signs.Count >= 2, $"{signs.Count}");
        Shoot("power-off-far");
        await Add("halberd", 0, 1, near + 12 * Map.Width);
        await Settle();
        int tank = Enumerable.Range(0, world.Count).Last(i => world.Alive[i] && world.Type[i] == Type("halberd") && world.Player[i] == 0);
        battle.Paused = true;
        await Frames(3);
        battle.Rest().Wait();
        var again = new Snapshot(battle.Match);
        (again.Unpowered[tank], again.Asleep[tank], again.Works[tank], again.Legs[tank]) = (true, true, true, true);
        again.Read(battle.Match);
        battle.Paused = false;
        Check("a tank that gets the number of a lost gun has nothing of it: no sign of power flickers over it", again.Alive[tank] && !again.Unpowered[tank] && !again.Asleep[tank] && !again.Works[tank] && !again.Legs[tank] && again.Unpowered[gun]);
        // A plant that is ordered now goes before what was ordered earlier, and the menu shows it.
        battle.CancelJob(Type("crystal-spire"));
        battle.Build(Type("war-hangar"));
        await Until(() => own.Jobs.Any(j => j.Type == Type("war-hangar")), 90);
        battle.SkipTo(world.Tick + 20);
        battle.Build(Type("fusion-plant"));
        await Until(() => own.Jobs.Any(j => j.Type == Type("fusion-plant") && j.State == JobState.Working), 90);
        if (battle.OpenTab != Tab.Structures) battle.OpenPage(Tab.Structures);
        await Frames(5);
        JobView[] line = [.. own.Jobs.Where(j => world.Types[j.Type].Tab == Tab.Structures)];
        Check("a power plant that is ordered now is made first, and what was begun waits", line is [{ State: JobState.Working }, { State: JobState.Waiting, Share: > 0 }] && line[0].Type == Type("fusion-plant") && line[1].TicksLeft > line[0].TicksLeft, string.Join(" ", line.Select(j => $"{world.Types[j.Type].Id}:{j.State}:{j.Share:F2}:{j.TicksLeft}")));
        Shoot("power-queue");
        await Add("fusion-plant", 0, 8, near + 80 * Map.Width);
        battle.LookFrom(Flat(battle.PlaceOf(bunker)), 70, 0);
        await Settle();
        Check("with power again it rises and the sign goes", !own.LowPower && Light(gun) != 6 && Math.Abs(Tip(gun) - up) < 0.05f && signs.Count == 1, $"{own.PowerMade - own.PowerUsed}, tip {Tip(gun):F1}, {signs.Count} signs");
    }
}
