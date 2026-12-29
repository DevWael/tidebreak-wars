using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=patrol: patrol and escort, given with mouse and keys, and what the screen shows of them.
public partial class SelfTest
{
    private async Task CheckPatrol()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed)); // nobody else gives orders, and it does not end by itself
        HideWorld(battle);
        await Frames(6);
        World world = battle.Match.World;
        Map map = world.Map;
        OrderLines lines = main.Hud!.Part<OrderLines>();
        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        Vector2 At(Vector3 place) => battle.Camera.UnprojectPosition(place);
        Vector2 Of(int unit) => At(battle.PlaceOf(unit) + Vector3.Up * 1.5f);
        Vector3 Ground(int cell) => battle.GroundOf(cell);
        int home = map.Home(0, Mover.Land);
        battle.LookFrom(Flat(Ground(home)), 150, 0);
        await Frames(8);

        // Two tanks in the middle of the picture, and dry places around them where nobody stands. The rules run beside the drawing, so what is put on the map waits until they stand still.
        battle.Paused = true;
        await Frames(3);
        int tank = world.Types.Find("halberd"), unit = world.Add(tank, 0, home + 8 * Map.Width), friend = world.Add(tank, 0, home + 10 * Map.Width + 8), house = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == Battle.Player && world.TypeOf(i).IsBuilding);
        battle.Paused = false;
        await Until(() => battle.Now.Count > friend && battle.Now.Alive[friend], 60);
        IReadOnlyList<Step> steps = battle.Book.Of(unit);
        var places = new List<int>();
        var room = new Rect2(440, 190, 1000, 560);
        foreach (int cell in Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && battle.Now.Knows(c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home)).OrderBy(c => map.Between(c, home)))
        {
            if (places.Count == 4) break;
            Vector3 place = Ground(cell);
            if (room.HasPoint(At(place)) && places.All(p => Ground(p).DistanceTo(place) > 28) && Enumerable.Range(0, battle.Now.Count).All(i => !battle.Now.Alive[i] || battle.Now.Place[i].DistanceTo(place) > 14)) places.Add(cell);
        }
        Check("there is dry ground for a patrol", places.Count == 4, $"{places.Count}");
        if (places.Count < 4) return;
        (int a, int b, int c, int d) = (places[0], places[1], places[2], places[3]);

        async Task Point(Vector2 place)
        {
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(3);
        }
        async Task Points(params int[] cells)
        {
            Hold(Key.Shift, true);
            await Tap(Key.M, shift: true);
            foreach (int cell in cells) await Click(At(Ground(cell)), MouseButton.Left, shift: true);
            Hold(Key.Shift, false);
            await Frames(2);
        }
        // Plays ahead in small steps, so that the list of orders is followed on the way.
        async Task Play(Func<bool> done, int most) { for (int n = 0; n < most / 20 && !done(); n++) { battle.SkipTo(battle.Now.Tick + 18); await Until(() => false, 3); } }
        async Task StopAll() { await Tap(Key.S); await Until(() => steps.Count == 0 && battle.Now.Told[unit] == OrderKind.None, 60); }
        PatrolView Patrol() => battle.Now.Patrols[unit];

        // By key, with two points: three with the start.
        battle.SelectOnly(unit);
        Hold(Key.Shift, true);
        await Tap(Key.M, shift: true);
        bool waits = battle.Pending == OrderKind.Patrol;
        await Point(At(Ground(a)));
        await Until(() => advice.Said.Contains("there and back, there in"), 60);
        Check("the pointer has the shape of a patrol and says what it does", advice.Said.Contains("patrol there and back") && Cursors.Now == Cursors.Shape.Patrol, $"{advice.Said} {Cursors.Now}");
        await Click(At(Ground(a)), MouseButton.Left, shift: true);
        await Click(At(Ground(b)), MouseButton.Left, shift: true);
        Hold(Key.Shift, false);
        await Until(() => Patrol().Count == 3 && battle.Pending == null, 60);
        Check("M and two clicks with Shift make a patrol of three points", waits && Patrol() is { Count: 3, Circle: false } && steps.Count == 2 && battle.Pending == null, $"{waits} {Patrol()} {steps.Count}");
        int answers = battle.Routes.Answers;
        await Until(() => battle.Routes.Answers > answers + 1, 120);
        await Frames(2);
        Check("all its points have signs, and nothing is red", lines.StandingShown is { Points: 3, Circle: false, LeftOut: 0 } && !lines.RedShown, $"{lines.StandingShown} {lines.RedShown}");
        Shoot("patrol-there-and-back");
        var seen = new List<int>();
        await Play(() => { if (seen.Count == 0 || seen[^1] != Patrol().Next) seen.Add(Patrol().Next); return seen.Count > 4; }, 4000);
        Check("it goes there and back, and its signs stay", string.Join("", seen).StartsWith("12101") && steps.Count == 2, $"{string.Join(" ", seen)}, {steps.Count} steps");
        await StopAll();
        Check("Stop ends it, and the signs go", steps.Count == 0 && Patrol().Count == 0 && lines.StandingShown.Points == 0, $"{steps.Count} {Patrol()} {lines.StandingShown}");

        // With the button on the card.
        SelectionPanel card = main.Hud!.Part<SelectionPanel>();
        Settings.SetAllOrders(true);
        await Frames(4);
        await Click(card.Buttons[Act.Patrol].GetCenter(), MouseButton.Left);
        waits = battle.Pending == OrderKind.Patrol;
        await Click(At(Ground(c)), MouseButton.Left);
        await Until(() => Patrol().Count == 2, 60);
        Check("the button on the card and a click make a patrol of two points", waits && Patrol() is { Count: 2, Circle: false } && battle.Pending == null && steps.Count == 1, $"{waits} {Patrol()}");
        await StopAll();

        // Three points and a click on the first one: a circle.
        await Points(a, b);
        await Until(() => Patrol().Count == 3, 60);
        Hold(Key.Shift, true);
        await Tap(Key.M, shift: true);
        Vector2 start = battle.SignAt(Ground(Patrol().Start))!.Value;
        await Point(start + new Vector2(9, 6));
        await Frames(3);
        Check("over the first point the pointer says that it closes the circle", battle.ClosesHere && advice.Said == "closes the circle" && Cursors.Now == Cursors.Shape.Circle, $"{advice.Said} {Cursors.Now}");
        Shoot("patrol-closes");
        await Click(start + new Vector2(9, 6), MouseButton.Left, shift: true);
        Hold(Key.Shift, false);
        await Until(() => Patrol().Circle, 60);
        answers = battle.Routes.Answers;
        await Until(() => battle.Routes.Answers > answers + 1, 120);
        await Frames(2);
        Check("a click on the first point makes a circle", Patrol() is { Count: 3, Circle: true } && steps.Count == 3 && lines.StandingShown is { Points: 3, Circle: true }, $"{Patrol()} {steps.Count} {lines.StandingShown}");
        Shoot("patrol-circle");
        seen.Clear();
        await Play(() => { if (seen.Count == 0 || seen[^1] != Patrol().Next) seen.Add(Patrol().Next); return seen.Count > 4; }, 4000);
        Check("it goes round and round, and its signs stay", string.Join("", seen).StartsWith("12012") && steps.Count == 3, $"{string.Join(" ", seen)}, {steps.Count} steps");
        await StopAll();

        // A right-click on a friend.
        await Point(Of(friend));
        await Frames(3);
        string said = advice.Said;
        await Click(Of(friend), MouseButton.Right);
        await Until(() => battle.Now.Told[unit] == OrderKind.Escort, 60);
        await Frames(3);
        Check("a right-click on a friend is Escort", battle.Now.Ward[unit] == friend && steps.Count == 1 && lines.StandingShown.Friends == 1 && said.StartsWith("stays with"), $"{battle.Now.Told[unit]} {battle.Now.Ward[unit]} {friend} {lines.StandingShown} {said}");
        battle.SelectOnly(friend);
        await Click(At(Ground(d)), MouseButton.Right);
        await Until(() => battle.Now.Order[friend] == OrderKind.Move, 60);
        await Play(() => battle.Now.Order[friend] == OrderKind.None && battle.Now.Place[friend].DistanceTo(Ground(d)) < 12, 3000);
        await Play(() => false, 200);
        battle.SelectOnly(unit);
        await Frames(3);
        Check("he drives off, and the escort comes along and stays an escort", battle.Now.Place[unit].DistanceTo(battle.Now.Place[friend]) < 40 && steps.Count == 1 && battle.Now.Told[unit] == OrderKind.Escort, $"{battle.Now.Place[unit].DistanceTo(battle.Now.Place[friend]):F0} m, {steps.Count} steps");
        Shoot("escort");
        await StopAll();
        Check("Stop ends the escort", battle.Now.Ward[unit] < 0 && lines.StandingShown.Friends == 0);

        // By key, on a building. A click on the ground is refused.
        await Tap(Key.Slash);
        waits = battle.Pending == OrderKind.Escort;
        int given = battle.OrdersGiven;
        int empty = places.First(p => Enumerable.Range(0, battle.Now.Count).All(i => !battle.Now.Alive[i] || battle.Now.Place[i].DistanceTo(Ground(p)) > 14));
        await Click(At(Ground(empty)), MouseButton.Left);
        Check("Escort on empty ground is refused, and still waits for a friend", waits && battle.OrdersGiven == given && battle.Pending == OrderKind.Escort && Cursors.Now == Cursors.Shape.Blocked, $"{waits} {battle.OrdersGiven - given} {battle.Pending} {Cursors.Now}");
        await Click(At(battle.Now.Place[house] + Vector3.Up), MouseButton.Left);
        await Until(() => battle.Now.Told[unit] == OrderKind.Escort, 60);
        Check("the Escort key works on a building", battle.Now.Ward[unit] == house && battle.Pending == null, $"{battle.Now.Told[unit]} {battle.Now.Ward[unit]} {house}");
        await StopAll();

        // Planning: a move, a patrol behind it, and an escort behind that. It goes round once, then to the friend.
        await Tap(Key.Z, ctrl: true);
        await Click(At(Ground(c)), MouseButton.Right);
        await Points(a, b);
        await Tap(Key.Slash);
        await Click(Of(friend), MouseButton.Left);
        await Frames(10);
        bool still = battle.Planning && battle.Now.Told[unit] == OrderKind.None && steps.Count == 4;
        answers = battle.Routes.Answers;
        await Until(() => battle.Routes.Answers > answers + 1, 120);
        await Frames(2);
        Check("in planning mode both wait, with all their signs", still && lines.StandingShown is { Points: 3, Friends: 1 } && !lines.RedShown, $"{still} {steps.Count} {lines.StandingShown}");
        Shoot("patrol-planned");
        await Tap(Key.Z, ctrl: true);
        await Until(() => battle.Now.Told[unit] == OrderKind.Move, 60);
        await Play(() => battle.Now.Told[unit] == OrderKind.Patrol, 3000);
        Check("the patrol begins where the move ends", Patrol().Count == 3 && Ground(Patrol().Start).DistanceTo(Ground(c)) < 12 && steps.Count == 3, $"{Patrol()} {steps.Count}");
        await Play(() => battle.Now.Told[unit] == OrderKind.Escort, 6000);
        await Frames(3);
        Check("it goes round once, then it goes with the friend, and only his sign is left", battle.Now.Ward[unit] == friend && steps.Count == 1 && lines.StandingShown is { Points: 0, Friends: 1 }, $"{battle.Now.Told[unit]} {steps.Count} {lines.StandingShown}");

        // Behind a move, with Shift and without planning.
        await Click(At(Ground(a)), MouseButton.Right);
        await Points(b);
        await Play(() => battle.Now.Told[unit] == OrderKind.Patrol, 4000);
        Check("Shift puts a patrol behind a move", Patrol().Count == 2 && Ground(Patrol().Start).DistanceTo(Ground(a)) < 12 && steps.Count == 1, $"{Patrol()} {steps.Count}");
        await StopAll();
        await Click(At(Ground(c)), MouseButton.Right);
        await Click(Of(friend), MouseButton.Right, shift: true);
        bool behind = steps.Count == 2;
        await Play(() => battle.Now.Told[unit] == OrderKind.Escort, 4000);
        Check("and an escort", behind && battle.Now.Ward[unit] == friend && steps.Count == 1, $"{behind} {battle.Now.Told[unit]} {steps.Count}");
        await StopAll();

        // Another key.
        await Tap(Key.Escape);
        await Click(FindButton(main, "Settings")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Controls")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Find<SettingsScreen>(main).Single().OpenKeys(Act.Patrol);
        await Frames(4);
        await Click(Find<Button>(main).Single(k => k.Name == "Patrol0").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Tap(Key.F6);
        Shoot("patrol-settings");
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Tap(Key.M);
        bool old = battle.Pending == null;
        await Tap(Key.F6);
        Check("a changed key works, and the old one does not", Keys.Get(Act.Patrol) == Key.F6 && old && battle.Pending == OrderKind.Patrol, $"{Keys.Get(Act.Patrol)} {old} {battle.Pending}");
        await Tap(Key.Escape);
        Keys.Reset();

        // A point on the flats: at Flood it is left out, and nothing says that anybody drowns.
        int flat = Flats(battle);
        battle.LookFrom(Flat(Ground(home).Lerp(Ground(flat), 0.5f)), 200, 0);
        battle.SelectOnly(unit);
        battle.SkipTo(Tide.FloodAt + 200);
        await Frames(6);
        await Points(places.Where(p => room.HasPoint(At(Ground(p)))).MaxBy(p => Ground(p).DistanceTo(battle.Now.Place[unit])), flat);
        await Until(() => lines.StandingShown.LeftOut == 1, 200);
        Check("a point under water is left out, and there is no false alarm", lines.StandingShown is { Points: 3, LeftOut: 1 } && !lines.RedShown, $"{lines.StandingShown} {lines.RedShown}");
        Shoot("patrol-left-out");
        await Play(() => false, 900);
        Check("nobody drowns, and the signs stay", battle.Now.Alive[unit] && !battle.Now.Caught[unit] && steps.Count == 2 && Patrol().Count == 3, $"{battle.Now.Alive[unit]} {steps.Count} {Patrol()}");
        await StopAll();
    }
}
