using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=houses: soldiers go into a house with one click, shoot from it, come out with one key; others storm it, burn it and shoot it down.
public partial class SelfTest
{
    private async Task CheckHouses()
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(Seed, "Storm Coast", "1v1", BotLevel.Easy, true) with { Landmarks = true });
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        Map map = world.Map;
        HouseLabels signs = main.Hud!.Part<HouseLabels>();
        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        House house = map.Houses.First(h => !h.IsWall && h.Room == 4 && h.Doors.All(d => map.NeverCloses(Mover.Land, d)) && Beside(h, 18) >= 0 && Beside(h, 34) >= 0
            && battle.Places.All(p => !p.IsFort || map.Between(p.Cell, map.CellAt(h.X, h.Y)) > 80_000L * 80_000)); // not in a fort: who takes that walks into the picture
        Vector2 Roof() => battle.Camera.UnprojectPosition(battle.RoofOf(house.Index) - Vector3.Up * 1.5f);
        int[] Put(string type, byte player, int count, int metres) => [.. Enumerable.Range(0, count).Select(n => world.Add(world.Types.Find(type), player, Beside(house, metres) + n % 3 * 2))];
        void Choose(int[] units) { battle.Selected.Clear(); battle.Selected.UnionWith(units); battle.Lead(world.Type[units[0]]); }
        int Inside(int side) => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.HouseOf(i) == house.Index && world.Team[i] == side);
        async Task Skip(double seconds) { battle.SkipTo(battle.Now.Tick + (int)(seconds * Tide.TicksPerSecond)); await Frames(4); }

        int[] men = Put("riflemen", Battle.Player, 3, 18);
        battle.LookFrom(new Vector2(house.X / 1000f, house.Y / 1000f), 105, 0);
        await Skip(0.3);
        Choose(men);
        await Over(Roof());
        Check("the mouse says at once that they can go in, and for how many there is room", advice.Said == "Go in: room for 4" && signs.Signs.ContainsKey(house.Index), $"'{advice.Said}' {signs.Signs.Count}");
        Shoot("houses-free");
        await Click(Roof(), MouseButton.Right);
        await Frames(3);
        Check("one right-click sends them in", men.All(i => world.GoesInto(i) == house.Index), string.Join(" ", men.Select(i => world.Order[i])));
        await Skip(14);
        Check("they are inside, and the number stands over the roof", Inside(0) == 3 && signs.Signs.TryGetValue(house.Index, out var sign) && sign.Text == "3", $"{Inside(0)} inside, signs {string.Join(" ", signs.Signs.Values)}");
        battle.Selected.Clear();
        await Click(Roof(), MouseButton.Left);
        await Frames(3);
        Check("a click on the house takes all who are in it", battle.Selected.SetEquals(men), string.Join(" ", battle.Selected));
        Shoot("houses-inside");

        int[] foes = Put("conscripts", 1, 2, 34);
        await Skip(3);
        Shoot("houses-fight");
        await Skip(20);
        Check("from the windows they beat two squads outside", foes.All(i => !world.Alive[i]) && Inside(0) == 3, $"{foes.Count(i => world.Alive[i])} left, {Inside(0)} inside");

        Choose(men);
        await Tap(Key.X);
        await Skip(9);
        await Frames(2);
        Check("one key lets all out", Inside(0) == 0 && men.All(i => world.Alive[i]), $"{Inside(0)} inside");

        // An enemy in the house. Soldiers storm it with the same click, and a tank beside them shoots.
        foreach (int i in men) Away(i);
        int[] holders = [world.Add(world.Types.Find("conscripts"), 1, house.Windows[1])]; // who stands on a roof goes in by himself
        await Skip(1);
        int[] storm = Put("riflemen", Battle.Player, 4, 18), tank = Put("halberd", Battle.Player, 1, 34);
        await Skip(0.5);
        Choose([.. storm, .. tank]);
        await Over(Roof());
        await Until(() => advice.Said.StartsWith("Storm"), 60);
        Check("the mouse says that they would storm it, and how many against how many", advice.Said == "Storm it: 4 against 1", $"'{advice.Said}' {Inside(1)} inside, {world.Alive[holders[0]]} {world.Order[holders[0]]} {world.HouseOf(holders[0])}/{house.Index} at {map.Between(world.CellOf(holders[0]), house.Cells[0]) / 1e6:F0} room {world.RoomFor(1, house.Index)}");
        Shoot("houses-storm");
        await Click(Roof(), MouseButton.Right);
        await Until(() => storm.All(i => world.GoesInto(i) == house.Index) && world.Order[tank[0]] == OrderKind.Attack, 30);
        Check("one click: soldiers go in and the tank shoots", storm.All(i => world.GoesInto(i) == house.Index) && world.Order[tank[0]] == OrderKind.Attack, $"{world.Order[storm[0]]} {world.Order[tank[0]]}");
        await Skip(16);
        Check("the house is theirs", Inside(1) == 0 && Inside(0) >= 2, $"{Inside(0)}:{Inside(1)}");

        // Fire drives them out.
        foreach (int i in tank) Away(i);
        int stoker = Put("stoker", 1, 1, 18)[0];
        world.Give(new Command(1, OrderKind.ForceFire, house.Windows[0], -1, [world.IdOf(stoker)]));
        for (int n = 0; n < 40 && !world.Burns(house.Index); n++) await Skip(0.25);
        await Skip(1.5);
        Shoot("houses-burns");
        Check("it burns, and nobody can go in", world.Burns(house.Index) && battle.Now.Houses[house.Index] is { Burns: true, Room: 0 });
        await Skip(6);
        Check("all are out", Inside(0) == 0, $"{Inside(0)}");
        Away(stoker);

        // Tanks shoot it down. Whoever was driven out would go in again when the fire is over, and his sign above the roof would take the click.
        foreach (int i in Enumerable.Range(0, world.Count)) if (world.Alive[i] && world.Kind[i] == Mover.Foot && world.Team[i] == 0) Away(i);
        int[] guns = Put("halberd", Battle.Player, 3, 34);
        await Skip(0.5);
        Choose(guns);
        Vector3 wall = new(house.X / 1000f, 0, house.Y / 1000f);
        float dark = battle.Ground.Around.SkyAt(wall);
        await Click(Roof(), MouseButton.Right, ctrl: true);
        for (int n = 0; n < 80 && !world.IsRuin(house.Index); n++) await Skip(0.5);
        await Frames(6);
        Check("Ctrl and a click: tanks bring it down", world.IsRuin(house.Index) && battle.Now.Houses[house.Index].Ruin, $"{world.Houses[house.Index]}");
        Shoot("houses-falls");
        await Skip(6);
        for (int n = 0; n < 200 && !battle.Ground.Around.Rests; n++) await Frames(1); // it is put together beside the drawing
        Check("where it stood the ground sees the sky again", dark < 0.8f && battle.Ground.Around.SkyAt(wall) > dark + 0.15f, $"{dark:F2}, then {battle.Ground.Around.SkyAt(wall):F2}");
        foreach (int i in Enumerable.Range(0, world.Count)) if (world.Alive[i] && world.Kind[i] == Mover.Foot && world.Team[i] == 0) Away(i);
        int[] late = Put("riflemen", Battle.Player, 1, 18);
        await Skip(0.3);
        Choose(late);
        await Over(Roof());
        Shoot("houses-ruin");
        Check("nobody can go into a ruin, and the mouse says so", advice.Said == "Destroyed", advice.Said);

        // Out of the way: the test cannot take units out of the match.
        void Away(int i)
        {
            int home = map.Home(world.StartOf(world.Player[i]), Mover.Land) + 20 + i % 8 * 2 + i / 8 % 8 * 2 * map.Width;
            world.Give(new Command(world.Player[i], OrderKind.None, -1, -1, [world.IdOf(i)]));
            (world.X[i], world.Y[i], world.Stances[i]) = (map.CentreX(home), map.CentreY(home), Stance.HoldFire);
        }

        async Task Over(Vector2 to)
        {
            Input.WarpMouse(Window(to));
            await Frames(1);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(to), GlobalPosition = Window(to) });
            await Frames(4);
        }

        int Beside(House h, int metres) => Enumerable.Range(0, 16).Select(n => map.CellAt(h.X + (int)(metres * 1000 * Math.Cos(n * Math.PI / 8)), h.Y + (int)(metres * 1000 * Math.Sin(n * Math.PI / 8))))
            .Where(c => Enumerable.Range(-1, 8).All(d => map.HouseAt(c + d) < 0 && map.CanPark(Mover.Land, c + d) && map.NeverCloses(Mover.Land, c + d))).DefaultIfEmpty(-1).First();
    }
}
