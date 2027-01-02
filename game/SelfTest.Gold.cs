using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=gold: gold fields, trucks and oil refineries, played with mouse and keys.
public partial class SelfTest
{
    private async Task CheckGold()
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1v1", BotLevel.Easy, person: true).With("france", "china", "russia"));
        await Done(() => !battle.Paused);
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        World world = match.World;
        BaseView own = battle.Base!;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        PlacementView view = main.Hud!.Part<PlacementView>();
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        int home = world.Map.Home(world.StartOf(0), Mover.Land), refinery = world.Types.Find("gold-refinery"), runner = world.Types.Find("gold-runner"), oil = world.Types.Find("oil-refinery");
        int field = Enumerable.Range(0, match.Gold.Length).OrderBy(f => world.Map.Between(match.Gold[f].Cell, home)).First();
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        int Near(int type, int around, long from) => Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.Has(c) && world.Map.Between(c, around) is var far && far < 130_000L * 130_000 && far >= from * from).OrderBy(c => world.Map.Between(c, around)).ThenBy(c => c).First(c => match.CheckPlace(0, type, c, false) == Site.Fine);
        async Task Point(Vector2 place)
        {
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(4);
        }

        Check("the page for buildings has both refineries", own.Offers(Tab.Structures).Contains(refinery) && own.Offers(Tab.Structures).Contains(oil) && menu.Pictures.ContainsKey(refinery), own.Why(refinery));
        Check("gold lies in the match, and a whole field is whole", match.Gold.Length > 0 && battle.Now.Gold.Length == match.Gold.Length && battle.Now.Gold[field] == 1);

        await Until(() => battle.ShowsGold(field), 200); // the clouds leave it first
        Check("it is drawn where the player has been and the clouds have left, and nowhere else", battle.ShowsGold(field) && Enumerable.Range(0, match.Gold.Length).Any(f => !battle.ShowsGold(f)) && Enumerable.Range(0, match.Gold.Length).All(f => battle.ShowsGold(f) || battle.Fog?.Bares(battle.GroundOf(match.Gold[f].Cell)) != true));

        // A refinery stands, and its truck works.
        battle.Paused = true;
        await Frames(3);
        world.Add(world.Types.Find("fusion-plant"), 0, Near(world.Types.Find("fusion-plant"), home, 30_000));
        int house = world.Add(refinery, 0, Near(refinery, match.Gold[field].Cell, 0)), slot = world.Add(runner, 0, world.CellOf(house) + 14 * world.Map.Width);
        battle.Paused = false;
        await Until(() => battle.Now.Count > slot && battle.Now.Alive[slot] && battle.Now.Hauls[slot] == TruckJob.ToGold, 200);
        battle.LookFrom(Flat(battle.PlaceOf(slot)), 170, 0);
        await Tap(Key.Q);
        Check("the whole army leaves the truck at its work", battle.Selected.Count > 0 && !battle.Selected.Contains(slot), $"{battle.Selected.Count}");
        battle.SelectOnly(slot);
        await Frames(6);
        for (int n = 0; n < 60 && battle.Now.Hauls[slot] != TruckJob.Digging; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        for (int n = 0; n < 10 && battle.Now.Load[slot] < 0.4f; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        Check("it drives to the gold by itself and loads", battle.Now.Hauls[slot] == TruckJob.Digging && battle.Now.Load[slot] > 0.2f, $"{battle.Now.Hauls[slot]} {battle.Now.Load[slot]:F2}");
        Shoot("gold-truck");

        // Under fire it drives into the refinery, and the gate shuts.
        battle.Paused = true;
        await Frames(3);
        int robber = world.Add(world.Types.Find("bulwark"), 1, world.CellOf(slot) + 24 * world.Map.Width);
        world.Give(new Command(1, OrderKind.Attack, world.CellOf(slot), world.IdOf(slot), [world.IdOf(robber)]));
        battle.Paused = false;
        await Until(() => battle.Now.IsInside(slot), 400);
        if (battle.Now.Housed[slot] >= 0) battle.LookFrom(Flat(battle.PlaceOf(battle.Now.Housed[slot])), 110, 0);
        await Frames(6);
        UnitBars gates = main.Hud!.Part<UnitBars>();
        Check("under fire the truck drives into the refinery, and a sign says that it waits there", battle.Now.IsInside(slot) && gates.Shut.Count == 1 && gates.Shut[0].Refinery == battle.Now.Housed[slot] && world.Alive[slot], $"{battle.Now.Housed[slot]} {gates.Shut.Count} {match.TruckOf(slot)}");
        Shoot("gold-gate");
        battle.Paused = true;
        await Frames(3);
        world.Stances[robber] = Stance.HoldFire;
        world.Give(new Command(1, OrderKind.Move, world.Map.Home(world.StartOf(1), Mover.Land), -1, [world.IdOf(robber)]));
        battle.Paused = false;
        await Until(() => battle.Now.Housed[slot] < 0, 900);
        await Frames(3);
        Check("when nobody is there any more it comes out", battle.Now.Housed[slot] < 0 && gates.Shut.Count == 0);
        await Until(() => match.TruckOf(slot)?.Job == TruckJob.Digging, 900);
        battle.LookFrom(Flat(battle.PlaceOf(slot)), 170, 0);
        await Frames(4);

        int before = own.Money;
        await Until(() => match.TruckOf(slot) is { Job: TruckJob.Unloading }, 1500);
        await Until(() => match.Players[0].EarnedFrom(Source.Gold) > 0, 600);
        Check("it brings its load home, and that is money", match.Players[0].EarnedFrom(Source.Gold) > 0 && battle.Now.Gold[field] < 1, $"{match.Players[0].EarnedFrom(Source.Gold)}");

        // The player says where.
        int second = Enumerable.Range(0, match.Gold.Length).Where(f => f != field && match.Gold[f].Size == GoldSize.Small).OrderBy(f => world.Map.Between(match.Gold[f].Cell, home)).First();
        battle.LookFrom(new Vector2(match.Gold[second].X, match.Gold[second].Y) / 1000, 170, 0);
        battle.SelectOnly(slot);
        await Frames(4);
        if (battle.Now.Knows(match.Gold[second].Cell))
        {
            await Point(At(match.Gold[second].Cell));
            await Frames(4);
            Check("the mouse says how much lies there", advice.Said.StartsWith("get gold here"), advice.Said);
            await Click(At(match.Gold[second].Cell), MouseButton.Right);
            await Until(() => match.TruckOf(slot) is { } t && t.Field == second, 200);
            Check("a right-click sends the truck there", match.TruckOf(slot)?.Field == second, $"{match.TruckOf(slot)}");
        }
        await Tap(Key.S);
        await Until(() => match.TruckOf(slot) is { Job: TruckJob.Rests }, 100);
        Check("Stop lets it wait", match.TruckOf(slot)?.Job == TruckJob.Rests);
        battle.Do(Act.NextHauler);
        await Frames(4);
        Check("the key for trucks finds it", battle.Selected.SetEquals([slot]));

        // Without its truck a refinery earns nothing. A sign says so, and a press on it is enough.
        UnitBars bars = main.Hud!.Part<UnitBars>();
        Check("a refinery with its truck has no sign", bars.Idle.Count == 0);
        battle.Paused = true;
        await Frames(3);
        world.Add(world.Types.Find("war-hangar"), 0, Near(world.Types.Find("war-hangar"), home, 30_000));
        world.Health[slot] = 1;
        int raider = world.Add(world.Types.Find("mule"), 1, world.CellOf(slot) + 20);
        battle.Paused = false;
        battle.LookFrom(Flat(battle.PlaceOf(house)), 170, 0);
        await Until(() => bars.Idle.Count > 0 && own.Lack[runner] == Lack.None, 200);
        world.Stances[raider] = Stance.HoldFire;
        Check("when it is lost the truck stands over the refinery as a sign", bars.Idle.Count == 1 && bars.Idle[0].Refinery == house, $"{bars.Idle.Count}");
        // An upgrade in the queue is a type behind all units: once the sign did not know it, and nothing was painted over the battle until the upgrade was ready.
        battle.Paused = true;
        await Frames(3);
        match.Players[Battle.Player].Queue.Add(new Job(world.Types.Upgrades.First().Type.Index, world.IdOf(house)));
        own.Read();
        await Frames(3);
        Check("the sign is there while an upgrade is made too", bars.Idle.Count == 1 && own.Jobs.Any(j => world.Types[j.Type].Upgrade != null), $"{bars.Idle.Count}");
        match.Players[Battle.Player].Queue.RemoveAll(j => world.Types[j.Type].Upgrade != null);
        own.Read();
        battle.Paused = false;
        await Frames(3);
        Shoot("gold-no-truck");
        if (bars.Idle.Count > 0) await Click(bars.Idle[0].Box.GetCenter(), MouseButton.Left);
        await Until(() => own.Jobs.Any(j => j.Type == runner), 200);
        await Frames(3);
        Check("a press on it orders another one, and the sign goes", own.Jobs.Count(j => j.Type == runner) == 1 && bars.Idle.Count == 0, $"{own.Jobs.Count} {bars.Idle.Count}");

        // Oil: less for the second one, and a fire when it falls.
        battle.Paused = true;
        await Frames(3);
        int first = world.Add(oil, 0, Near(oil, home, 45_000)), other = world.Add(oil, 0, Near(oil, world.CellOf(first), 0));
        battle.Paused = false;
        await Until(() => battle.Now.Count > other && battle.Now.Alive[other] && battle.Now.OilShare[other] < 100, 100);
        battle.LookFrom(Flat(battle.PlaceOf(other)), 170, 0);
        battle.SelectOnly(other);
        await Frames(6);
        Check("the second one of a base earns less", battle.Now.OilShare[other] == 75 && battle.Now.OilShare[first] == 100, $"{battle.Now.OilShare[first]} {battle.Now.OilShare[other]}");
        Shoot("gold-oil");
        battle.Paused = true;
        await Frames(3);
        world.Health[first] = 100;
        world.Add(world.Types.Find("bulwark"), 1, world.CellOf(first) + 24 * world.Map.Width);
        battle.Paused = false;
        await Until(() => match.Blazes.Count > 0, 600);
        await Frames(20);
        Shoot("gold-fire");
        Check("when one falls it burns", match.Blazes.Count > 0);
    }
}
