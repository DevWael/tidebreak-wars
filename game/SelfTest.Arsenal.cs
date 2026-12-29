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
    }
}
