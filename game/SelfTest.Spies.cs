using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=spies: a spy robs a base, and one comes into the own.
public partial class SelfTest
{
    private async Task CheckSpies()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { StartMoney = 6000, MapKnown = true }); // nobody else gives orders
        if (!OS.GetCmdlineUserArgs().Contains("--world")) HideWorld(battle);
        await Frames(6);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        int home = map.Home(0, Mover.Land), wide = map.Width;
        int Type(string id) => world.Types.Find(id);
        async Task<int> Put(string id, byte player, int cell)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(Type(id), player, cell);
            for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
            battle.Paused = false;
            await Until(() => world.Tick > world.Born[unit] + 3, 60);
            return unit;
        }
        async Task Point(Vector2 at) { Input.WarpMouse(Window(at)); Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(at), GlobalPosition = Window(at) }); await Frames(4); }
        int Place(string id)
        {
            for (int ring = 20; ring < 60; ring += 2)
                for (int n = 0; n < 16; n++)
                {
                    int cell = home + (int)(ring * Math.Cos(n * Math.PI / 8)) + (int)(ring * Math.Sin(n * Math.PI / 8)) * wide;
                    if (world.Map.Has(cell) && world.CanPlace(Type(id), cell)) return cell;
                }
            return home + 16;
        }

        // ---- The thief: what the pointer promises, the door, and what comes of it ----

        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        int plant = await Put("heat-plant", 1, Place("heat-plant")), spy = await Put("understudy", 0, world.CellOf(plant) + 12 * wide);
        battle.LookFrom(Flat(battle.Now.Place[plant]), 60, 0);
        await Frames(6);
        await Until(() => battle.Now.Alive[plant], 60);
        battle.SelectOnly(spy);
        await Point(battle.Camera.UnprojectPosition(battle.Now.Place[plant] + Vector3.Up * 2));
        await Frames(4);
        Check("the pointer says what the building gives", advice.Said.Contains("rob it"), advice.Said);
        Check("his own side sees who he is, and that he is masked", battle.Now.Spies[spy] == SpyLook.Masked && battle.Now.Type[spy] == Type("understudy"), $"{battle.Now.Spies[spy]}");
        Shoot("spies-own");
        SelectionPanel card = main.Hud!.Part<SelectionPanel>();
        Check("who cannot fight is not offered it", !card.Buttons.ContainsKey(Act.AttackMove) && card.Buttons.ContainsKey(Act.Retreat));
        // A click on the mask over him, well above his head, takes him and nobody else. Of two who stand close together one mask is painted higher.
        int second = await Put("understudy", 0, world.CellOf(spy) + 1);
        await Frames(4);
        battle.SelectOnly(_ => false);
        await Click(battle.SpySigns[spy], MouseButton.Left);
        bool first = battle.Selected.SetEquals([spy]);
        await Click(battle.SpySigns[second], MouseButton.Left);
        Check("a click on the mask takes the spy, also of two who stand close together", first && battle.Selected.SetEquals([second]), string.Join(" ", battle.Selected));
        world.Give(new Command(0, OrderKind.Move, home, -1, [world.IdOf(second)]));
        await Frames(6);
        await Tap(Key.Q);
        Check("the whole army goes without him", battle.Selected.Count > 0 && !battle.Selected.Contains(spy), string.Join(" ", battle.Selected));
        battle.SelectOnly(spy);
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[plant] + Vector3.Up * 2), MouseButton.Right);
        await Until(() => battle.Now.Robbery[spy] > 0.4f, 400);
        Check("a bar over him says how far he is", battle.Now.Robbery[spy] > 0.4f, $"{battle.Now.Robbery[spy]} {battle.Now.Order[spy]}");
        Shoot("spies-door");
        await Until(() => battle.Now.Thefts.Count > 0, 200);
        Check("a click robs the building, and a sign stands over it", battle.Now.Thefts is [{ What: Loot.Power, Ours: true } theft] && theft.Building == plant, $"{battle.Now.Thefts.Count}");
        await Frames(6);
        Shoot("spies-power");
        int hall = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).Role == Role.Command);
        match.Give(new Command(1, OrderKind.Build, -1, -1, [world.IdOf(hall)], Type: Type("drill-hall")));
        world.Give(new Command(0, OrderKind.Move, home, -1, [world.IdOf(spy)]));
        spy = await Put("understudy", 0, world.CellOf(hall) + 16 * wide);
        await Until(() => battle.Now.Alive[hall], 60);
        world.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(hall), [world.IdOf(spy)]));
        await Until(() => battle.Now.Secrets.Count > 0, 500);
        battle.LookFrom(Flat(battle.Now.Place[hall]) + new Vector2(0, 8), 80, 0);
        await Frames(6);
        Check("the main building shows what they build", battle.Now.Secrets is [{ } secret] && secret.Maker == hall && secret.Type == Type("drill-hall"), $"{battle.Now.Secrets.Count}");
        Shoot("spies-eyes");

        // ---- The robbed: an own soldier who is none ----

        int uplink = await Put("radar-uplink", 0, Place("radar-uplink")), squad = await Put("riflemen", 0, world.CellOf(uplink) + 11 * wide - 6), thief = await Put("rusalka", 1, world.CellOf(uplink) + 11 * wide + 5);
        battle.LookFrom(Flat(battle.Now.Place[uplink]) + new Vector2(0, 10), 45, 0);
        await Frames(6);
        await Until(() => battle.Now.Spies[thief] == SpyLook.Guise && !battle.Now.Slips[thief], 100);
        Check("an enemy spy looks like one man of the own riflemen", battle.Now is { } now && now.Spies[thief] == SpyLook.Guise && now.Type[thief] == Type("riflemen") && now.Team[thief] == battle.Side && now.Figures[thief] == 1, $"{battle.Now.Spies[thief]} {battle.Now.Type[thief]}");
        Shoot("spies-guise");
        await Until(() => battle.Now.Slips[thief], 200);
        await Frames(1);
        Check("his mask slips", battle.Now.Type[thief] == Type("rusalka") && battle.Now.Spies[thief] == SpyLook.Guise, $"{battle.Now.Type[thief]}");
        Shoot("spies-slip");
        battle.SelectOnly(squad);
        await Click(battle.Camera.UnprojectPosition(battle.PlaceOf(thief) + Vector3.Up), MouseButton.Left);
        await Frames(2);
        Check("he does not obey", !battle.Selected.Contains(thief));
        world.Give(new Command(1, OrderKind.Attack, -1, world.IdOf(uplink), [world.IdOf(thief)]));
        await Until(() => battle.Now.Robbery[thief] > 0.2f, 400);
        Check("at the door everybody sees who it is", battle.Now.Spies[thief] == SpyLook.Bare && battle.Now.Team[thief] != battle.Side, $"{battle.Now.Spies[thief]}");
        Shoot("spies-caught");
        await Until(() => match.Thefts.Any(t => t.What == Loot.Map), 200);
        await Frames(3);
        Shoot("spies-splash");
        Check("the robbed one is told a little later", !battle.Now.MapFrozen && battle.Now.Thefts.All(t => t.Ours));
        await Until(() => battle.Now.MapFrozen, 200);
        Check("then the small map stands still", battle.Now.MapFrozen && battle.Now.Thefts.Any(t => t.What == Loot.Map && !t.Ours));
        await Frames(4);
        Shoot("spies-frozen");

        // ---- The best joke: the next one from the barracks drives away ----

        int barracks = await Put("drill-hall", 1, Place("drill-hall"));
        spy = await Put("understudy", 0, world.CellOf(barracks) + 12 * wide);
        await Until(() => battle.Now.Alive[barracks], 60);
        battle.LookFrom(Flat(battle.Now.Place[barracks]) + new Vector2(0, 8), 60, 0);
        world.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(barracks), [world.IdOf(spy)]));
        await Until(() => battle.Now.Thefts.Any(t => t.What == Loot.Unit), 500);
        await Frames(5);
        Shoot("spies-bow");
        match.Give(new Command(1, OrderKind.Build, -1, -1, [world.IdOf(barracks)], Type: Type("conscripts")));
        await Until(() => battle.JustStolen.Any(), 900);
        await Frames(12);
        Check("the next unit goes to the thief, with a sign over it", battle.JustStolen.ToArray() is [{ Ours: true } gone] && battle.Now.Player[gone.Unit] == 0);
        Shoot("spies-unit");

        // ---- Whoever would find him: a ring, a warning, and time to turn round ----

        int turret = await Put("pillbox", 1, Place("pillbox"));
        spy = await Put("understudy", 0, world.CellOf(turret) + 13 * wide);
        await Until(() => battle.Now.Alive[turret], 60);
        battle.LookFrom(Flat(battle.Now.Place[turret]) + new Vector2(0, 8), 55, 0);
        battle.SelectOnly(spy);
        world.Give(new Command(0, OrderKind.Move, world.CellOf(turret) + 4 * wide, -1, [world.IdOf(spy)]));
        await Until(() => battle.Now.LookedAt[spy] > 0.3f, 300);
        Check("he is warned before he is found", battle.Now.LookedAt[spy] > 0.3f && battle.Now.Spies[spy] == SpyLook.Masked, $"{battle.Now.LookedAt[spy]} {battle.Now.Spies[spy]}");
        Shoot("spies-watched");
        await Until(() => battle.Now.Spies[spy] == SpyLook.Bare, 100);
        await Frames(3);
        Check("and then he is found", battle.Now.Spies[spy] == SpyLook.Bare);
        Shoot("spies-found");
        // Everybody shoots now, and he runs at once: long enough to see what found him and to give one order.
        world.Give(new Command(1, OrderKind.SetStance, (int)Stance.Aggressive, -1, [world.IdOf(turret)]));
        int since = world.Tick, he = world.IdOf(spy);
        await Until(() => world.SlotOf(he) < 0 || !world.Alive[spy] || world.Tick - since > 200, 600);
        Check("who is found lives long enough for an order", world.Tick - since > 60, $"{(world.Tick - since) / 20f} s");
    }
}
