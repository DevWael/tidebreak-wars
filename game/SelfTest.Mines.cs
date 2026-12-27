using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=mines: mines laid, seen, hit and cleared, played with mouse and keys.
public partial class SelfTest
{
    private async Task CheckMines()
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("france", "china"));
        await Until(() => !battle.Paused, 900);
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        BaseView own = battle.Base!;
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        UnitBars bars = main.Hud!.Part<UnitBars>();
        int home = map.Home(world.StartOf(0), Mover.Land);
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        // Even, dry ground beside the base with room for a field.
        bool Free(int cell) => Enumerable.Range(0, 99).All(n => cell + (n % 11 - 5) * 4 + (n / 11 - 4) * 4 * map.Width is var at && at >= 0 && at < map.Cells && map.Has(at) && map.CanPark(Mover.Land, at) && map.NeverCloses(Mover.Land, at) && !map.IsBlocked(at) && battle.Now.Knows(at));
        int field = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, home) is > 30_000L * 30_000 and < 160_000L * 160_000 && Free(c)).OrderBy(c => map.Between(c, home)).FirstOrDefault(-1);
        Check("there is ground for a field", field >= 0);
        if (field < 0) return;
        async Task Skip(int ticks) { for (int n = 0; n < ticks; n += 10) { battle.SkipTo(world.Tick + 10); await Frames(2); } }

        battle.Paused = true;
        await Frames(3);
        int crew = world.Add(match.Own(0, Role.Engineer), 0, field + 14 * map.Width), tank = world.Add(match.Own(0, Role.Tank), 0, field + 12 * map.Width + 10);
        battle.Paused = false;
        await Until(() => battle.Now.Count > tank && battle.Now.Alive[tank], 200);
        battle.LookFrom(Flat(battle.GroundOf(field)), 95, 0);
        battle.SelectOnly(tank);
        await Frames(4);
        Check("a tank has no button for mines", !panel.Buttons.ContainsKey(Act.LayMines) && !battle.CanLayMines);
        battle.SelectOnly(crew);
        await Frames(4);
        Check("engineers have one", panel.Buttons.ContainsKey(Act.LayMines));
        await Click(panel.Buttons[Act.LayMines].GetCenter(), MouseButton.Left);
        Check("a click on it asks for a place", battle.Pending == OrderKind.LayMines);
        await Click(At(field), MouseButton.Right);
        Check("a right-click ends that and orders nothing", battle.Pending == null && battle.Now.Order[crew] == OrderKind.None, $"{battle.Pending} {battle.Now.Order[crew]}");

        // A line, with the key and a drag.
        await Tap(Key.M, alt: true);
        Check("the key does the same", battle.Pending == OrderKind.LayMines);
        int from = field - 14, to = field + 14, money = own.Money;
        Vector2 a = Window(At(from)), b = Window(At(to));
        Input.WarpMouse(a);
        Button(a, MouseButton.Left, true);
        await Frames(2);
        Input.WarpMouse(b);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = b, GlobalPosition = b });
        await Frames(4);
        (int mines, int price) = battle.MineBill;
        Check("while dragging one sees where they will lie and what they cost", mines == 9 && price == 9 * MineField.LandPrice, $"{mines} {price}");
        Shoot("mines-drag");
        Button(b, MouseButton.Left, false);
        await Frames(6);
        Check("the crew sets off", battle.Pending == null && battle.Now.Order[crew] == OrderKind.LayMines, $"{battle.Now.Order[crew]}");
        await Skip(200);
        Check("what is still to come is shown", battle.Now.Plan[crew].Any(p => p.Kind == OrderKind.LayMines) && battle.Now.Mines.Count > 0, $"{battle.Now.Mines.Count}");
        for (int n = 0; n < 120 && battle.Now.Order[crew] != OrderKind.None; n++) await Skip(20);
        Check("the line lies there and is paid", battle.Now.OwnMines == 9 && battle.MinesShown == 9 && match.Players[0].Spent >= 9 * MineField.LandPrice, $"{battle.Now.OwnMines} {battle.MinesShown} {match.Players[0].Spent}");
        await Frames(10);
        Shoot("mines-own");

        // An area, with Ctrl.
        await Tap(Key.M, alt: true);
        Vector2 c = Window(At(field - 10 - 14 * map.Width)), d = Window(At(field + 10 - 6 * map.Width));
        Input.WarpMouse(c);
        Button(c, MouseButton.Left, true, ctrl: true);
        await Frames(2);
        Input.WarpMouse(d);
        await Frames(2);
        Button(d, MouseButton.Left, false, ctrl: true);
        await Frames(6);
        Check("Ctrl and a drag order an area", battle.LastOrder is { Kind: OrderKind.LayMines, Target: 1 });
        await Tap(Key.S);
        await Frames(6);
        Check("Stop ends it", battle.Now.Order[crew] == OrderKind.None && battle.Now.Plan[crew].Length == 0);

        // The own tank goes over the field and nothing happens to it.
        battle.SelectOnly(tank);
        await Click(At(field - 10 * map.Width), MouseButton.Right);
        await Skip(300);
        Check("own units set off none of them", battle.Now.OwnMines >= 9 && battle.Now.Health[tank] > 0.99f, $"{battle.Now.OwnMines} {battle.Now.Health[tank]}");

        // An enemy field: hidden, until somebody is hit.
        battle.Paused = true;
        await Frames(3);
        int foe = world.Add(match.Own(1, Role.Engineer), 1, map.Home(world.StartOf(1), Mover.Land));
        int[] hidden = [.. new[] { 0, 4, 8, -4, -8 }.Select(x => field - 4 * map.Width + x)];
        world.Mines.Clear();
        foreach (int cell in hidden) world.PutMine(foe, cell);
        // The crew is far away, or it would find them.
        int away = Enumerable.Range(0, map.Cells).Where(x => map.Has(x) && map.Between(x, field) > 90_000L * 90_000 && map.CanPark(Mover.Foot, x) && !map.IsBlocked(x) && map.NeverCloses(Mover.Land, x)).OrderBy(x => map.Between(x, field)).First();
        (world.X[crew], world.Y[crew]) = (map.CentreX(away), map.CentreY(away));
        battle.Paused = false;
        await Skip(80);
        Check("nobody tells the player of mines that he does not know", battle.Now.Mines.Count == 0 && battle.MinesShown == 0, $"{battle.Now.Mines.Count}");
        battle.SelectOnly(tank);
        await Click(At(field + 8 * map.Width), MouseButton.Right);
        // Skipping tells nobody what happens meanwhile, so the last metres are played as for a player.
        Vector2 middle = Flat(battle.GroundOf(field - 4 * map.Width));
        for (int n = 0; n < 60 && Flat(battle.PlaceOf(tank)).DistanceTo(middle) > 22 && world.MineHits[0] == 0; n++) await Skip(10);
        await Until(() => battle.MineBlasts.Count > 0, 900);
        await Frames(8);
        Check("a hit is told in words at the place", world.MineHits[0] > 0 && bars.SaidOfMine.StartsWith("Mine!"), $"{world.MineHits[0]} '{bars.SaidOfMine}'");
        Check("and the field around it is known from then on", battle.Now.Mines.Count(m => !m.Friend) >= 2, $"{battle.Now.Mines.Count}");
        Shoot("mines-hit");
        // Engineers clear it by themselves.
        battle.Paused = true;
        await Frames(3);
        int sweeper = world.Add(match.Own(0, Role.Engineer), 0, field + 6 * map.Width);
        battle.Paused = false;
        for (int n = 0; n < 60 && world.Mines.Count > 0; n++) await Skip(20);
        await Frames(3);
        Check("engineers clear it by themselves", world.Mines.Count == 0 && battle.Now.Alive[sweeper] && battle.Now.Mines.Count == 0, $"{world.Mines.Count}");
        Check("nothing of it is forgotten in a save", battle.Unfilled().Length == 0 && Battle.Forgotten().Length == 0, string.Join(", ", battle.Unfilled().Concat(Battle.Forgotten())));

        // At sea.
        battle.Paused = true;
        await Frames(3);
        int harbour = map.Harbour(world.StartOf(0)), ship = world.Add(match.Own(0, Role.Warship), 0, harbour);
        battle.Paused = false;
        await Until(() => battle.Now.Count > ship && battle.Now.Alive[ship], 200);
        int water = Enumerable.Range(0, map.Cells).Where(x => map.Has(x) && map.Between(x, harbour) is > 24_000L * 24_000 and < 90_000L * 90_000 && Enumerable.Range(-3, 7).All(k => x + k * 6 is var at && at >= 0 && at < map.Cells && map.Has(at) && map.NeverCloses(Mover.Ship, at) && map.CanPark(Mover.Ship, at))).OrderBy(x => map.Between(x, harbour)).FirstOrDefault(harbour);
        battle.LookFrom(Flat(battle.GroundOf(water)), 120, 0);
        battle.SelectOnly(ship);
        await Frames(4);
        Check("a warship has the button too", panel.Buttons.ContainsKey(Act.LayMines));
        await Tap(Key.M, alt: true);
        await Drag(At(water - 15), At(water + 15), MouseButton.Left);
        for (int n = 0; n < 90 && (battle.Now.Mines.Count(m => m.Sea) < 3); n++) await Skip(20);
        Check("it lays them in the water", battle.Now.Mines.Count(m => m.Sea) >= 3, $"{battle.Now.Mines.Count}");
        await Frames(8);
        Shoot("mines-sea");
    }
}
