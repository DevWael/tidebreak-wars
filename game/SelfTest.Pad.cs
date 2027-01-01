using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=pad and --only=padmenus: a match and every menu with a controller. The events are made up; no real controller is there.
public partial class SelfTest
{
    private static PadHand Hand => PadHand.Own;

    private static void PadButton(JoyButton button, bool down) => Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = down, Pressure = down ? 1 : 0 });
    private static void PadAxis(JoyAxis axis, float value) => Input.ParseInputEvent(new InputEventJoypadMotion { Axis = axis, AxisValue = value });
    private static void PadStick(bool right, Vector2 to) { PadAxis(right ? JoyAxis.RightX : JoyAxis.LeftX, to.X); PadAxis(right ? JoyAxis.RightY : JoyAxis.LeftY, to.Y); }

    private async Task PadTap(JoyButton button, int after = 2)
    {
        PadButton(button, true);
        await Frames(1);
        PadButton(button, false);
        await Frames(after);
    }

    /// <summary>These two parts are about buttons. Nothing is drawn except for the pictures that are kept, and that makes them short.</summary>
    private static void PadQuick() => (RenderingServer.RenderLoopEnabled, Engine.MaxFps) = (false, 60);

    private async Task PadShoot(string name)
    {
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots="))) return;
        RenderingServer.RenderLoopEnabled = true;
        await Frames(3);
        Shoot(name);
        RenderingServer.RenderLoopEnabled = false;
    }

    private async Task MouseTo(Vector2 place)
    {
        place = Window(place);
        Input.WarpMouse(place);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place, Relative = Vector2.One * 40 });
        await Frames(3);
    }

    private async Task Seconds(double seconds)
    {
        // By the clock on the wall and by the time of the game: on a busy computer few pictures come in half a second, and a button is held by the time of the game.
        ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        for (double played = 0; Time.GetTicksMsec() < until || played < seconds; played += GetProcessDeltaTime()) await Frames(1);
    }

    private async Task PadHold(JoyButton button, double seconds)
    {
        PadButton(button, true);
        await Seconds(seconds);
        PadButton(button, false);
        await Frames(2);
    }

    /// <summary>Pushes the stick until the pointer is there, as a person does: far away hard, close by gently.</summary>
    private async Task PadTo(Vector2 place, float near = 7)
    {
        for (int n = 0; n < 400 && Hand.At.DistanceTo(place) > near; n++)
        {
            Vector2 way = place - Hand.At;
            PadStick(false, way.Normalized() * Mathf.Clamp(way.Length() / 260, 0.36f, 1));
            await Frames(1);
        }
        PadStick(false, Vector2.Zero);
        await Frames(2);
    }

    /// <summary>Opens a wheel, turns to the page that has it, points at it and lets go.</summary>
    /// <param name="times">So often the first button is pressed on it. 0: letting go does it.</param>
    private async Task<bool> PadWheelTo(bool builds, string name, int times = 0, Func<Task>? before = null)
    {
        JoyButton shoulder = builds ? JoyButton.RightShoulder : JoyButton.LeftShoulder;
        PadButton(shoulder, true);
        for (int n = 0; n < 200 && Hand.Wheel == null; n++) await Frames(1);
        for (int page = 0; page < 9 && Hand.Wheel is { } turning && !turning.Names.Contains(name); page++) await PadTap(JoyButton.DpadRight);
        if (Hand.Wheel is not { } wheel || wheel.Names.ToList().IndexOf(name) is not (>= 0 and var at)) { PadButton(JoyButton.B, true); PadButton(JoyButton.B, false); PadButton(shoulder, false); await Frames(2); return false; }
        PadStick(true, wheel.WayTo(at));
        await Frames(2);
        PadStick(true, Vector2.Zero);
        await Frames(2);
        bool right = wheel.At == at;
        if (before != null) await before();
        for (int n = 0; n < times; n++) await PadTap(JoyButton.A);
        PadButton(shoulder, false);
        await Frames(3);
        return right;
    }

    // ---- A match ----

    private async Task CheckPad()
    {
        PadQuick();
        Check("with the mouse everything shows keys", !Pad.InUse && Keys.Name(Act.Army) == "Q");
        MatchChoice.SetCountry("france");
        MatchChoice.SetEnemy("germany");
        MatchChoice.SetBases(true);
        main.ShowHome();
        await Frames(4);
        // From the first screen into the match with the first button alone.
        await PadTap(JoyButton.A, 4);
        Check("the first press takes the controller and shows where one is, and does nothing else yet", Pad.InUse && Hand.Ring != null && Find<HomeScreen>(main).Any() && Keys.Name(Act.Army) == Pad.Sign(PadKey.Orders) && Input.MouseMode == Input.MouseModeEnum.Hidden);
        await PadShoot("pad-home");
        await PadTap(JoyButton.A, 8);
        Check("one press opens the set-up, and the ring stands on START", Find<SetupScreen>(main).Any() && PadPlace() is Button { Text: "START" }, $"{(PadPlace() as Button)?.Text}");
        await PadShoot("pad-setup");
        await PadTap(JoyButton.A);
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(6);
        Check("three presses lead into a match", !main.HasScreen && battle.Base != null);

        World world = battle.Match.World;
        Map map = world.Map;
        BaseView own = battle.Base!;
        int Type(string id) => world.Types.Find(id);
        string Name(string id) => world.Types[Type(id)].Name;
        int[] Mine(int type) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type)];
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        int home = map.Home(0, Mover.Land), plant = Type("fusion-plant"), hangar = Type("war-hangar"), tank = battle.Match.Own(Battle.Player, Role.Tank);
        battle.Match.Players[Battle.Player].Money = 30_000;
        await Seconds(0.3);

        // The view and the pointer.
        Vector3 focus = battle.Focus;
        PadStick(true, new Vector2(1, 0));
        await Seconds(0.3);
        PadStick(true, Vector2.Zero);
        await Frames(2);
        Check("the right stick moves the view", battle.Focus.X > focus.X + 3, $"{focus} {battle.Focus}");
        float zoom = battle.WantedZoom, yaw = battle.Yaw;
        PadAxis(JoyAxis.TriggerRight, 1);
        await Seconds(0.3);
        PadAxis(JoyAxis.TriggerRight, 0);
        await Frames(2);
        float near = battle.WantedZoom;
        PadAxis(JoyAxis.TriggerLeft, 1);
        await Seconds(0.5);
        PadAxis(JoyAxis.TriggerLeft, 0);
        await Frames(2);
        Check("the triggers go near and far", near < zoom * 0.9f && battle.WantedZoom > near * 1.1f, $"{zoom} {near} {battle.WantedZoom}");
        PadButton(JoyButton.RightStick, true);
        PadStick(true, new Vector2(1, 0));
        await Seconds(0.3);
        PadStick(true, Vector2.Zero);
        PadButton(JoyButton.RightStick, false);
        await Frames(2);
        Check("with the stick pressed it turns the view, and that is no jump to the last event", battle.Yaw > yaw + 0.1f && !battle.Selected.Any());
        battle.LookFrom(Flat(battle.GroundOf(home)) + new Vector2(9, 14), 190, 0);
        await PadTo(new Vector2(700, 420));
        Check("the left stick moves the pointer, and the game sees it", Hand.At.DistanceTo(new Vector2(700, 420)) < 12 && GetViewport().GetMousePosition().DistanceTo(Hand.At) < 2, $"{Hand.At} {GetViewport().GetMousePosition()}");

        // A worn stick never stands quite still in its middle.
        Vector2 still = Hand.At;
        focus = battle.Focus;
        PadStick(false, new Vector2(0.12f, -0.14f));
        PadStick(true, new Vector2(-0.13f, 0.12f));
        await Seconds(0.4);
        Check("a stick that drifts a little moves nothing", Hand.At == still && Pad.View == Vector2.Zero && !Pad.Pushes && battle.Focus.DistanceTo(focus) < 0.1f, $"{still} {Hand.At} {focus} {battle.Focus}");
        PadStick(true, Vector2.Zero);
        await MouseTo(new Vector2(1000, 600));
        bool given = !Pad.InUse;
        for (int n = 0; n < 6; n++) { PadStick(false, new Vector2(n % 2 * 0.04f + 0.3f, -0.2f)); await Frames(2); }
        Check("and it does not take the hand from the mouse", given && !Pad.InUse, $"{given}");
        PadStick(false, Vector2.Zero);
        await PadTap(JoyButton.B);
        Check("a button does", Pad.InUse);

        // The battery is empty while a building waits for its place: the match stands still, whatever was going on.
        battle.TakeTool(Tool.Sell);
        await Frames(2);
        Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, 0, false);
        await Frames(6);
        int stood = world.Tick;
        await Seconds(0.3);
        Check("a controller that goes away in a match pauses it", battle.Paused && main.HasScreen && world.Tick == stood && !Pad.InUse && battle.Tool == Tool.None, $"{battle.Paused} {main.HasScreen} {stood} {world.Tick} {Pad.InUse} {battle.Tool}");
        await PadTap(JoyButton.DpadDown, 4);
        await PadTap(JoyButton.B, 8);
        Check("back again, one press goes on", !battle.Paused && !main.HasScreen && Pad.InUse);
        await PadTo(new Vector2(700, 420));

        // A building: hold, point, let go; a tap takes it up; one press puts it down.
        bool pointed = await PadWheelTo(true, Name("fusion-plant"), before: async () => { await Frames(2); await PadShoot("pad-build"); });
        await Until(() => own.Jobs.Count == 1, 60);
        Check("the wheel builds: hold, point, let go", pointed && own.Jobs.Count == 1 && own.Jobs[0].Type == plant && Hand.Wheel == null, $"{pointed} {own.Jobs.Count}");
        await Ready(plant);
        await PadTap(JoyButton.RightShoulder);
        Check("a tap takes up the building that is ready", battle.Placing == plant);
        await PadTap(JoyButton.B);
        bool put = battle.Placing < 0 && !main.HasScreen;
        await PadTap(JoyButton.RightShoulder);
        await PadTo(At(FreeSpot(plant)));
        await Until(() => battle.PlaceState == Site.Fine, 60);
        await PadShoot("pad-place");
        await PadTap(JoyButton.A);
        await Until(() => Mine(plant).Length == 1, 90);
        Check("B puts it away, and A puts it down", put && Mine(plant).Length == 1 && battle.Placing < 0, $"{put} {battle.PlaceState} {Mine(plant).Length}");
        await PadWheelTo(true, Name("war-hangar"));
        await Ready(hangar);
        await PadTap(JoyButton.RightShoulder);
        await PadTo(At(FreeSpot(hangar)));
        await Until(() => battle.PlaceState == Site.Fine, 60);
        await PadTap(JoyButton.A);
        await Until(() => Mine(hangar).Length == 1, 90);
        Check("the factory stands", Mine(hangar).Length == 1, $"{battle.PlaceState}");
        await PadWheelTo(true, Name("skiff-lancer"), 3);
        await Until(() => own.Jobs.Count == 3, 90);
        int three = own.Jobs.Count;
        await PadWheelTo(true, Name("skiff-lancer"), before: async () => await PadTap(JoyButton.X));
        await Until(() => own.Jobs.Count == 2, 90);
        Check("with the wheel open A orders more and X takes one back, and letting go adds nothing", three == 3 && own.Jobs.Count == 2 && battle.OpenTab == Tab.Vehicles, $"{three} {own.Jobs.Count}");
        int jobs = own.Jobs.Count;
        await PadWheelTo(true, Name("skiff-lancer"), before: async () => await PadTap(JoyButton.B));
        await Seconds(0.2);
        Check("B closes the wheel and nothing is ordered", own.Jobs.Count == jobs && Hand.Wheel == null);

        // Units. The test puts them there, the controller leads them.
        int dry = Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home)).OrderBy(c => Math.Abs(Flat(battle.GroundOf(c)).DistanceTo(Flat(battle.GroundOf(home))) - 45)).First();
        int[] cells = [.. Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c)).OrderBy(c => Flat(battle.GroundOf(c)).DistanceSquaredTo(Flat(battle.GroundOf(dry))))];
        var units = new List<int>();
        foreach (int cell in cells)
        {
            if (units.Count == 6) break;
            if (units.All(u => Flat(battle.GroundOf(cell)).DistanceTo(new Vector2(world.X[u], world.Y[u]) / 1000) > 11)) units.Add(world.Add(tank, Battle.Player, cell));
        }
        battle.LookFrom(Flat(battle.GroundOf(dry)), 150, 0);
        await Until(() => battle.Now.Alive[units[^1]], 60);
        await Seconds(0.4);
        await PadTo(battle.Camera.UnprojectPosition(battle.PlaceOf(units[0]) + Vector3.Up * 1.5f), 24);
        await PadTap(JoyButton.A);
        Check("a tap close to a unit takes it", battle.Selected.SetEquals([units[0]]), $"{battle.Selected.Count}");
        await PadTap(JoyButton.B);
        Check("B lets go of it, and opens no menu", battle.Selected.Count == 0 && !main.HasScreen);
        await Seconds(0.5);
        await PadTap(JoyButton.A, 1);
        await PadTap(JoyButton.A, 3);
        int seen = battle.Selected.Count;
        Check("two taps take all of its kind on the screen", seen >= 6 && battle.Selected.All(i => battle.Now.Type[i] == tank), $"{seen}");
        int far = world.Add(tank, Battle.Player, Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c)).MaxBy(c => Flat(battle.GroundOf(c)).DistanceTo(Flat(battle.GroundOf(dry))))); // out of sight
        await Until(() => battle.Now.Alive[far], 60);
        await Seconds(0.5);
        for (int n = 0; n < 3; n++) await PadTap(JoyButton.A, n == 2 ? 3 : 1);
        Check("three taps take them on the whole map", battle.Selected.Contains(far), $"{battle.Selected.Count}");
        await PadTap(JoyButton.B);
        Vector2 middle = units.Aggregate(Vector2.Zero, (sum, u) => sum + battle.Camera.UnprojectPosition(battle.PlaceOf(u))) / units.Count;
        await PadTo(middle);
        PadButton(JoyButton.A, true);
        await Until(() => Hand.Circle is { Radius: > 330 }, 200);
        await PadShoot("pad-circle");
        PadButton(JoyButton.A, false);
        await Frames(2);
        Check("held, a circle grows and takes all in it", units.Count(battle.Selected.Contains) >= 5 && !battle.Selected.Contains(far) && Hand.Circle == null, $"{units.Count(battle.Selected.Contains)}");

        // Groups.
        await PadHold(JoyButton.DpadUp, 0.7);
        int grouped = battle.Selected.Count;
        Check("the cross held makes a group, with its sign on the tab", battle.UnitsOf(1).Count == grouped && Pad.OfGroup(1) != "1");
        await PadTap(JoyButton.B);
        await PadTap(JoyButton.DpadUp);
        bool group = battle.Selected.Count == grouped;
        battle.LookAt(Vector2.One * 60);
        await Seconds(0.6);
        await PadTap(JoyButton.DpadUp, 1);
        await PadTap(JoyButton.DpadUp, 3);
        Check("pressed it takes the group, pressed twice it goes there", group && Flat(battle.Focus).DistanceTo(Flat(battle.PlaceOf(units[0]))) < 60, $"{group} {battle.Focus}");

        battle.LookFrom(Flat(battle.GroundOf(dry)), 150, 0);
        await Frames(4);
        await PadTap(JoyButton.B);
        await PadTap(JoyButton.B);
        await Seconds(0.5);
        await PadTo(battle.Camera.UnprojectPosition(battle.PlaceOf(units[1]) + Vector3.Up * 1.5f), 20);
        await PadTap(JoyButton.A, 3);
        PadButton(JoyButton.LeftShoulder, true);
        await PadTo(battle.Camera.UnprojectPosition(battle.PlaceOf(units[2]) + Vector3.Up * 1.5f), 20);
        PadButton(JoyButton.A, true);
        await Frames(1);
        PadButton(JoyButton.A, false);
        await Frames(2);
        PadButton(JoyButton.LeftShoulder, false);
        await Frames(2);
        Check("held while the pointer moves it opens no wheel, and a press adds a unit", battle.Selected.Count == 2 && Hand.Wheel == null, $"{battle.Selected.Count}");
        await PadTap(JoyButton.DpadUp);

        // Orders.
        OrderKind? Last() => battle.LastOrder?.Kind;
        battle.LookFrom(Flat(battle.GroundOf(dry)), 150, 0);
        await Frames(4);
        Vector2 ground = new[] { new Vector2(420, 330), new Vector2(1200, 330), new Vector2(420, 650), new Vector2(1100, 700), new Vector2(800, 300) }.First(p => battle.GroundUnder(p) is { } g && battle.Nearest(p, 90).Unit < 0 && map.CanPark(Mover.Land, battle.CellOf(g)));
        await PadTo(ground);
        await PadTap(JoyButton.X);
        Check("X gives the order of a right-click", Last() == OrderKind.Move && !battle.LastOrder!.Queue && Close(battle.LastOrder!.Cell, battle.CellOf(battle.GroundUnder(Hand.At)!.Value)), $"{battle.LastOrder}");
        PadButton(JoyButton.LeftShoulder, true);
        await PadTap(JoyButton.X);
        PadButton(JoyButton.LeftShoulder, false);
        await Frames(2);
        Check("with the button of the orders held it waits behind the others", Last() == OrderKind.Move && battle.LastOrder!.Queue && Hand.Wheel == null && battle.Selected.Count == grouped);
        await PadHold(JoyButton.X, 0.6);
        Check("X held is an attack-move", Last() == OrderKind.AttackMove && battle.Pending == null, $"{Last()}");
        await PadWheelTo(false, "Stop", before: async () => { await Frames(2); await PadShoot("pad-orders"); });
        Check("the wheel of the orders stops them", Last() == OrderKind.None);
        await PadWheelTo(false, "Retreat");
        Check("and calls them back", Last() == OrderKind.Retreat);
        await PadWheelTo(false, "Hold ground");
        Check("a second page has the stances", Last() == OrderKind.SetStance && battle.LastOrder!.Cell == (int)Stance.HoldGround, $"{Last()}");
        await PadWheelTo(false, "Attack-move");
        bool waits = battle.Pending == OrderKind.AttackMove;
        await PadTap(JoyButton.B);
        Check("an order that waits for a place is put away with B", waits && battle.Pending == null && battle.Selected.Count > 0);
        await PadTap(JoyButton.Y);
        Check("Y uses the ability", Last() == OrderKind.Ability, $"{Last()}");
        await PadTap(JoyButton.LeftShoulder);
        Check("a tap takes the whole army", battle.Selected.Contains(far) && battle.Selected.Count > grouped, $"{battle.Selected.Count}");

        // Pause, speed, jumps.
        await PadTap(JoyButton.Back);
        bool stands = battle.Frozen;
        await PadTap(JoyButton.Back);
        PadButton(JoyButton.Back, true);
        await Seconds(0.5);
        bool shows = battle.ShowTide;
        PadButton(JoyButton.Back, false);
        await Frames(3);
        Check("one button stops the match and lets it go on, and held it shows what floods next", stands && !battle.Frozen && shows && !battle.ShowTide);
        double speed = battle.Speed;
        await PadWheelTo(false, "Faster", 2);
        Check("the speed is on the wheel", battle.Speed > speed * 1.4, $"{battle.Speed}");
        while (battle.Speed > 1) battle.ChangeSpeed(-1);
        battle.LookAt(Vector2.One * 60);
        await PadTap(JoyButton.LeftStick);
        Check("the left stick pressed goes to the base", Flat(battle.Focus).DistanceTo(Flat(battle.HomePlace)) < 3);
        battle.LookAt(Vector2.One * 60);
        await PadTap(JoyButton.RightStick);
        Check("the right one goes to the last event", Flat(battle.Focus).DistanceTo(Vector2.One * 60) > 3);

        // Who takes the mouse has the mouse, at once, and back.
        await MouseTo(new Vector2(500, 500));
        bool mouse = !Pad.InUse && Keys.Name(Act.Retreat) == "B" && Input.MouseMode == Input.MouseModeEnum.Visible;
        await Tap(Key.Q);
        bool keys = battle.Selected.Contains(far);
        PadStick(true, new Vector2(0.9f, 0));
        await Frames(3);
        PadStick(true, Vector2.Zero);
        Check("the mouse takes over at any moment, and the controller too", mouse && keys && Pad.InUse && Hand.At.DistanceTo(new Vector2(500, 500)) < 3, $"{mouse} {keys} {Hand.At}");

        // The menu of the match and back.
        await PadTap(JoyButton.Start, 6);
        bool paused = battle.Paused && Find<PauseScreen>(main).Any() && Hand.Ring != null;
        await PadShoot("pad-pause");
        await PadTap(JoyButton.B, 6);
        Check("the menu button opens the menu, and B goes back into the match", paused && !battle.Paused && !main.HasScreen);
        PadButton(JoyButton.LeftShoulder, true);
        await Seconds(0.4);
        PadButton(JoyButton.Start, true);
        PadButton(JoyButton.Start, false);
        PadButton(JoyButton.LeftShoulder, false);
        await Frames(4);
        Check("no wheel is left open", Hand.Wheel == null && Pad.View == Vector2.Zero);

        // A big weapon and the powers of the commander, on the last page of the wheel.
        await CheckPadPowers();

        await CheckPadPlan();

        // And the end: an attack on the small map wins the match.
        battle = main.StartMatch(MatchSetup.Bases(Seed, null, BotLevel.Easy).With("france", "germany"), open: true);
        HideWorld(battle);
        await Frames(6);
        world = battle.Match.World;
        map = world.Map;
        int there = map.Home(1, Mover.Land);
        tank = battle.Match.Own(Battle.Player, Role.Tank);
        int[] ring = [.. Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, there) && Flat(battle.GroundOf(c)).DistanceTo(Flat(battle.GroundOf(there))) is > 45 and < 110)];
        for (int n = 0; n < 45; n++) world.Add(tank, Battle.Player, ring[n * ring.Length / 45]);
        await Frames(6);
        await PadTap(JoyButton.LeftShoulder);
        int army = battle.Selected.Count;
        Rect2 room = main.Hud!.MapBox;
        await PadTo(room.Position + Flat(battle.GroundOf(there)) / (map.Wide * 2) * room.Size.X, 4);
        await PadHold(JoyButton.X, 0.6);
        bool sent = battle.LastOrder is { Kind: OrderKind.AttackMove } order && Close(order.Cell, there);
        Check("the whole army attacks at a place of the small map", army >= 45 && sent, $"{army} {battle.LastOrder}");
        for (int n = 0; n < 60 && !main.HasScreen; n++)
        {
            battle.SkipTo(world.Tick + 200);
            await Frames(2);
            // What is left of the base is chosen by the one who plays, not by the army: again to whatever still stands.
            if (n % 6 != 5 || Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Player[i] == 1 && world.Kind[i] == Mover.Fixed, -1) is not (>= 0 and var last)) continue;
            await PadTap(JoyButton.LeftShoulder);
            await PadTo(room.Position + new Vector2(world.X[last], world.Y[last]) / 1000 / (map.Wide * 2) * room.Size.X, 4);
            await PadHold(JoyButton.X, 0.6);
        }
        await Until(() => main.HasScreen, 200);
        await Frames(12);
        Check("the match is won, and the ring stands on a button of the result", battle.Now.Winner == Battle.Player && Find<ResultScreen>(main).Any() && Hand.Ring != null, $"{battle.Now.Winner}");
        await PadShoot("pad-result");
        await PadToButton(b => b.Text.Contains("MENU"));
        await PadTap(JoyButton.A, 10);
        Check("and from there it goes to the first screen", Find<HomeScreen>(main).Any() && Hand.Ring != null, main.ScreenName);
        await CheckPadReplay();

        async Task Ready(int type)
        {
            for (int n = 0; n < 200 && !own.Jobs.Any(j => j.Type == type && j.State == JobState.Ready); n++) { battle.SkipTo(world.Tick + 20); await Frames(1); }
        }

        int FreeSpot(int type)
        {
            Rect2 screen = new(260, 200, 1000, 500);
            return Enumerable.Range(0, map.Cells).Where(c => battle.Now.Knows(c) && screen.HasPoint(At(c)) && battle.Match.CheckPlace(Battle.Player, type, c, false) == Site.Fine).MinBy(c => At(c).DistanceTo(screen.GetCenter()));
        }
    }

    private async Task CheckPadReplay()
    {
        SampleReplays.Empty();
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed, null, BotLevel.Easy).With("france", "germany"), open: true);
        HideWorld(battle);
        await Frames(4);
        battle.SkipTo(3000);
        await Frames(3);
        main.ShowHome();
        await Frames(6);
        await Replays.Written;
        bool found = await PadToButton(b => b.Text == "YOUR MATCHES");
        await PadTap(JoyButton.A, 10);
        found &= await PadToButton(b => b.Text == "Replays");
        await PadTap(JoyButton.A, 10);
        found &= await PadToButton(b => b.Text.Equals("Watch", StringComparison.OrdinalIgnoreCase));
        await PadTap(JoyButton.A, 4);
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.IsQueuedForDeletion() && b.Replay != null && !b.Paused) && !main.HasScreen);
        battle = main.GetChildren().OfType<Battle>().Last(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(6);
        Check("a replay is chosen and begins", found && battle.Replay != null && Pad.InUse, $"{found} {main.ScreenName}");
        if (battle.Replay is not { } show) return;
        await PadTap(JoyButton.Back, 4);
        bool stands = battle.Frozen;
        await PadTap(JoyButton.Back, 4);
        Check("its pause is on the same button", stands && !battle.Frozen);
        ReplayBar bar = main.Hud!.Part<ReplayBar>();
        await PadTo(bar.PauseBox.GetCenter());
        await PadTap(JoyButton.A, 4);
        stands = battle.Frozen;
        await PadTap(JoyButton.A, 4);
        Check("and the bar below can be pressed", stands && !battle.Frozen);
        Vector3 focus = battle.Focus;
        PadStick(true, new Vector2(-1, 0));
        await Seconds(0.3);
        PadStick(true, Vector2.Zero);
        await PadTo(bar.Line.Position + bar.Line.Size * new Vector2(0.7f, 0.5f), 4);
        Battle old = battle;
        float moved = battle.Focus.DistanceTo(focus);
        await PadTap(JoyButton.A, 4);
        // A jump makes the battle anew.
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => b != old && !b.IsQueuedForDeletion()) && show.Target < 0);
        battle = main.GetChildren().OfType<Battle>().Last(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(4);
        Check("the view moves, and a press on the line goes there", moved > 3 && battle.Now.Tick >= show.Ticks * 0.65, $"{moved} {battle.Now.Tick} of {show.Ticks}");
        await PadTo(new Vector2(700, 400));
        await PadTap(JoyButton.A);
        await PadTap(JoyButton.X);
        await PadTap(JoyButton.LeftShoulder);
        await PadHold(JoyButton.A, 0.5);
        await PadHold(JoyButton.LeftShoulder, 0.5);
        await PadHold(JoyButton.RightShoulder, 0.5);
        Check("nothing there gives an order", battle.OrdersGiven == 0 && battle.Selected.Count == 0 && Hand.Wheel == null && Hand.Circle == null, $"{battle.OrdersGiven} {battle.Selected.Count} {Hand.Wheel} {Hand.Circle}");
        await PadShoot("pad-replay");
        await PadTap(JoyButton.Start, 4);
        await Until(() => Find<ReplaysScreen>(main).Any(), 300);
        await Frames(8);
        Check("and it ends on the page it came from", Find<ReplaysScreen>(main).Any() && Hand.Ring != null, main.ScreenName);
        SampleReplays.Empty();
        main.ShowHome();
        await Frames(4);
    }

    private async Task CheckPadPowers()
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("france", "china") with { Boons = true });
        await Done(() => !battle.Paused);
        HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        match.GiveBoons(0, Boon.Opens[0] + 500);
        battle.SkipTo(match.World.Tick + 10);
        await Frames(4);
        await PadWheelTo(true, "Smoke", before: async () => { await Frames(2); await PadShoot("pad-powers"); });
        await Until(() => match.BoonsOf(0)!.Chosen.Count == 1 && battle.Now.Boons!.Own.Length == 1, 120);
        bool chosen = match.BoonsOf(0)!.Chosen is [BoonKind.Smoke];
        await PadTo(new Vector2(700, 420));
        await PadWheelTo(true, "Smoke");
        bool aims = battle.BoonAim == BoonKind.Smoke;
        await PadTap(JoyButton.A);
        await Until(() => battle.Now.UsedBoons.Count == 1, 120);
        Check("a power is chosen and used from the wheel", chosen && aims && battle.BoonAim == null && battle.Now.UsedBoons.Count == 1, $"{chosen} {aims} {battle.Now.UsedBoons.Count}");
        await PadWheelTo(true, "Sell");
        bool sells = battle.Tool == Tool.Sell;
        await PadTap(JoyButton.B);
        Check("the tools are there too", sells && battle.Tool == Tool.None);

        World world = match.World;
        int silo = world.Types.Find("missile-silo"), home = world.Map.Home(world.StartOf(0), Mover.Land);
        foreach (int kind in (int[])[world.Types.Find("fusion-plant"), world.Types.Find("fusion-plant"), world.Types.Find("fusion-plant"), silo])
            world.Add(kind, 0, Enumerable.Range(0, world.Map.Cells).Where(c => world.CanPlace(kind, c)).MinBy(c => world.Map.Between(c, home)));
        for (int n = 0; n < 60 && battle.PowerOf(0) is not { Left: <= 0, Held: false }; n++) { battle.SkipTo(world.Tick + 200); await Frames(1); }
        await PadWheelTo(true, world.Types[silo].Name);
        bool aimed = battle.Aiming == silo;
        Vector2 where = new(600, 400);
        await PadTo(where);
        await PadTap(JoyButton.A);
        await Until(() => battle.Now.Strikes.Count == 1, 120);
        Check("a big weapon is aimed and fired", aimed && battle.Aiming < 0 && battle.Now.Strikes.Count == 1, $"{aimed} {battle.PowerOf(0)} {battle.Now.Strikes.Count} {Enumerable.Range(0, battle.Now.Count).Count(i => battle.Now.Alive[i] && battle.Now.Type[i] == silo)} {string.Join(",", battle.Now.Powers)}");
    }

    // ---- The menus ----

    private Control? PadPlace() => PadMenus.Under(PadMenus.Find(GetViewport()), Hand.At)?.On;

    /// <summary>Walks with the cross, one press after the other, to a button.</summary>
    private async Task<bool> PadToButton(Func<Button, bool> wanted)
    {
        List<PadMenus.Place> places = PadMenus.Find(GetViewport());
        if (PadMenus.Under(places, Hand.At) is not { } from) { await PadTap(JoyButton.DpadDown, 4); if (PadMenus.Under(places, Hand.At) is not { } now) return false; from = now; }
        var ways = new Dictionary<Control, (Control From, JoyButton Way)>();
        var open = new Queue<PadMenus.Place>([from]);
        while (open.TryDequeue(out PadMenus.Place at))
        {
            if (at.On is Button button && wanted(button))
            {
                var steps = new Stack<JoyButton>();
                for (Control on = at.On; on != from.On; on = ways[on].From) steps.Push(ways[on].Way);
                foreach (JoyButton step in steps) await PadTap(step, 3);
                return PadPlace() == at.On;
            }
            foreach ((JoyButton key, Vector2I way) in Ways)
                if (!(at.On is Slider && way.X != 0) && PadMenus.Next(places, at.Box, at.On, way) is { } next && next.On != from.On && ways.TryAdd(next.On, (at.On, key))) open.Enqueue(next);
        }
        return false;
    }

    private static readonly (JoyButton, Vector2I)[] Ways = [(JoyButton.DpadUp, Vector2I.Up), (JoyButton.DpadDown, Vector2I.Down), (JoyButton.DpadLeft, Vector2I.Left), (JoyButton.DpadRight, Vector2I.Right)];

    /// <summary>What the cross cannot reach from where it begins.</summary>
    private string[] PadMisses()
    {
        List<PadMenus.Place> places = PadMenus.Find(GetViewport());
        if (PadMenus.First(places) is not { } first) return ["nothing at all"];
        var seen = new HashSet<Control> { first.On };
        var open = new Queue<PadMenus.Place>([first]);
        while (open.TryDequeue(out PadMenus.Place at))
            foreach ((_, Vector2I way) in Ways)
                if (!(at.On is Slider && way.X != 0) && PadMenus.Next(places, at.Box, at.On, way) is { } next && seen.Add(next.On)) open.Enqueue(next);
        // And every button that can be seen and pressed has to be a place.
        Rect2 screen = GetViewport().GetVisibleRect();
        int depth = PadMenus.Depth(GetViewport());
        IEnumerable<Control> hidden = depth > 1 ? [] : Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.Disabled && screen.Encloses(b.GetGlobalRect()) && places.All(p => p.On != b)).Where(b => b.GetParent() is not ScrollContainer);
        return [.. places.Where(p => !seen.Contains(p.On)).Select(p => p.On).Concat(hidden).Select(c => $"{c.Name} '{(c as Button)?.Text}' {c.GetGlobalRect()}")];
    }

    private async Task CheckPadMission()
    {
        // The hour of the day, in the rules.
        MatchChoice.SetDay(DayChoice.Day);
        main.Preview("rules");
        await Seconds(0.6);
        bool row = await PadToButton(b => b.Name == "RuleDayField");
        await PadTap(JoyButton.A, 10);
        string at = $"{row} {PadPlace()?.Name}";
        row &= PadPlace()?.Name == $"RuleDayField{(int)DayChoice.Day}"; // the list begins at what is chosen
        for (int n = 0; n < Math.Abs(DayChoice.Night - DayChoice.Day); n++) await PadTap(DayChoice.Night > DayChoice.Day ? JoyButton.DpadDown : JoyButton.DpadUp, 6);
        await PadTap(JoyButton.A, 10);
        Check("the hour of the day is chosen with the cross", row && MatchChoice.Day == DayChoice.Night && Hand.Ring != null, $"{at}, {row} {MatchChoice.Day}");
        MatchChoice.SetDay(DayChoice.Day);

        // From the first screen into the first mission. No other one is open yet.
        Campaign.Pretend();
        main.ShowHome();
        await Seconds(0.2);
        bool found = await PadToButton(b => b.Text == "MISSIONS");
        await PadTap(JoyButton.A, 10);
        Check("the page of the missions begins on its main button", found && Find<MissionScreen>(main).Any() && PadPlace() is { } main1 && main1.Name == "Start", $"{found} {PadPlace()?.Name}");
        bool level = await PadToButton(b => b.Name == "Level0");
        await PadTap(JoyButton.A, 6);
        bool easy = Campaign.Level == BotLevel.Easy, back = await PadToButton(b => b.Name == "Start");
        await PadShoot("pad-missions");
        await PadTap(JoyButton.A, 4);
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.IsQueuedForDeletion() && b.Mission != null && !b.Paused) && !main.HasScreen);
        if (main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion()) is not { } battle) { Check("the mission begins", false, $"{level} {easy} {back} {main.ScreenName} {PadPlace()?.Name}"); return; }
        HideWorld(battle);
        await Frames(4);
        Check("the level is chosen and the mission begins", level && easy && back && battle.Mission is { Number: 1 }, $"{level} {easy} {back}");
        if (battle.Mission == null) return;

        // The goal is a place to press, and the build button has nothing to build here.
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Until(() => goals.Panel != null, 200);
        battle.LookAt(new Vector2(60, 380));
        await Frames(4);
        bool away = !goals.Marked;
        await PadTo(goals.Panel!.Value.GetCenter());
        await PadShoot("pad-goal");
        await PadTap(JoyButton.A, 4);
        await Until(() => goals.Marked, 200);
        Check("a press on the goal shows its place", away && goals.Marked && battle.Selected.Count == 0, $"{away} {goals.Marked}");
        await PadTo(new Vector2(700, 460));
        await PadHold(JoyButton.RightShoulder, 0.5);
        await PadTap(JoyButton.RightShoulder);
        bool none = Hand.Wheel == null && battle.Placing < 0;
        await PadTap(JoyButton.LeftShoulder);
        Check("without a base there is no wheel for building, and the army still comes", none && battle.Selected.Count > 0, $"{none} {battle.Selected.Count}");
        await PadTap(JoyButton.X);
        await Until(() => battle.LastOrder is { Kind: OrderKind.Move or OrderKind.Attack or OrderKind.AttackMove }, 60);
        Check("and it takes an order", battle.LastOrder != null, $"{battle.LastOrder}");
        main.ShowHome();
        await Frames(4);
        Campaign.Pretend();
    }

    private async Task CheckPadSave()
    {
        SampleSaves.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed, null, BotLevel.Easy).With("france", "germany"));
        HideWorld(battle);
        await Frames(6);
        await PadTap(JoyButton.Start, 8);
        await PadToButton(b => b.Text.Contains("SAVE"));
        await PadTap(JoyButton.A, 10);
        LineEdit? field = Find<LineEdit>(main).SingleOrDefault();
        if (field == null) { Check("the page for saving opens from the menu", false, main.ScreenName); return; }
        string name = field.Text;
        await PadTo(field.GetGlobalRect().GetCenter());
        await PadTap(JoyButton.A, 4);
        await PadTap(JoyButton.X, 4);
        await PadTap(JoyButton.DpadDown, 4);
        bool goes = Hand.Ring != null && PadPlace() is Button;
        bool saves = await PadToButton(b => b.Text == "SAVE");
        await PadShoot("pad-save");
        RenderingServer.RenderLoopEnabled = true; // a save has a picture
        await PadTap(JoyButton.A, 6);
        await Until(() => Saves.Shelf.List().Length == 1, 300);
        RenderingServer.RenderLoopEnabled = false;
        Check("a press on the name catches nobody, and the match is saved with it", name != "" && goes && saves && Saves.Shelf.List() is [{ Head.Name: var kept }] && kept == name, $"'{name}' {goes} {saves} {string.Join(", ", Saves.Shelf.List().Select(e => e.Head?.Name))}");
        await PadTap(JoyButton.B, 8);
        await PadTap(JoyButton.B, 8);
        Check("and B leads back into the match", !battle.Paused && !main.HasScreen, main.ScreenName);
        SampleSaves.Use(0);
        main.ShowHome();
        await Frames(4);
    }

    private async Task CheckPadMenus()
    {
        PadQuick();
        Language.Tongue english = Language.Now;
        string[] screens = ["home-continue", "rivals", "missions", "missions-won", "start", "opponent", "start-eight", "players-list", "rules", "orders", "fixed", "pad", "pad-buttons", "help", "keys", "credits", "record", "record-delete", "medals", "daily", "saves", "saves-other", "saves-delete", "saves-name", "replays", "replays-delete", "graphics", "video", "sound", "gameplay", "view", "language"];
        await PadTap(JoyButton.DpadDown);
        foreach (Language.Tongue tongue in (Language.Tongue[])[english, Language.Find("ar")!])
        {
            Language.Use(tongue);
            foreach (string name in screens)
            {
                if (name is "graphics" or "video" or "sound" or "gameplay" or "view" or "language")
                {
                    main.Preview("pad");
                    await Frames(2);
                    Find<SettingsScreen>(main).Single().Open(Enum.Parse<SettingsScreen.Tab>(name, true));
                }
                else main.Preview(name);
                await Seconds(0.12);
                await Frames(5);
                string[] missing = PadMisses();
                bool ring = Hand.Ring is { } on && GetViewport().GetVisibleRect().Grow(1).Encloses(on);
                Check($"the cross reaches everything of {name}, {tongue.English}", missing.Length == 0 && ring, $"{ring} {string.Join("; ", missing.Take(6))}");
                if (tongue.Id == "ar" || name.StartsWith("pad") || name is "keys" or "players-list" or "daily") await PadShoot($"pad-menu-{name}-{tongue.Id}");
            }
        }

        // No text says what the mouse does while the controller is in use, in no language, and nothing else changes.
        (string Id, string Words)[] clicks =
        [
            ("en", "click|mouse"), ("ar", "نقر(?!ا)|الفأرة|الزر الأ"), ("es", @"\bclic|mouse"), ("pt", @"\bcli[qc]|mouse|botão direito"), ("tr", @"\btık|\bfare"), ("zh", "点击|单击|右键|双击|鼠标"), ("de", @"klick|\bmaus\b"), // no text
            ("fr", @"\bclic|clique|souris"), ("ru", @"клик|\bмыш"), ("uk", "клік|клац|миш"), ("ja", "クリック|マウス"), ("ko", "클릭|마우스"), ("fa", "کلیک|ماوس"), // no text
        ];
        Language.Use(Language.Find("ar")!);
        string[] texts = [.. Language.Table.Keys];
        foreach ((string id, string words) in clicks)
        {
            Language.Use(Language.Find(id)!);
            var stays = new System.Text.RegularExpressions.Regex(words, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var wrong = new List<string>();
            foreach (string key in texts)
            {
                if (key is "Both buttons" or "Right button" or "Left button" or "Scroll: hold the right button") continue; // only on the pages about the mouse
                IEnumerable<string> all = id == "en" ? [key] : !Language.Table.TryGetValue(key, out Language.Entry? entry) ? [] : entry.Text != null ? [entry.Text] : entry.Forms!.Values;
                bool about = System.Text.RegularExpressions.Regex.IsMatch(key, @"click|\bmouse|Shift|\bwheel\b|edge of the screen|On a friendly unit", System.Text.RegularExpressions.RegexOptions.IgnoreCase); // no text
                foreach (string text in all) if (Pad.Words(text) is var shown && (stays.IsMatch(shown) || !about && shown != text)) wrong.Add($"{text} = {shown}");
            }
            Check($"every click has the sign of its button, {Language.Now.English}", wrong.Count == 0 && Pad.InUse, $"{wrong.Count}: {string.Join(" | ", wrong.Take(12))}");
        }
        Language.Use(english);
        main.Preview("fixed");
        await Seconds(0.2);
        Check("only the page about the mouse keeps its words", Find<Label>(main).Any(l => Plain(l) == "Ctrl + click"));

        // In Arabic right is still what stands at the right.
        main.Preview("rules");
        await Seconds(0.2);
        List<PadMenus.Place> places = PadMenus.Find(GetViewport());
        PadMenus.Place left = places.MinBy(p => p.Box.Position.X);
        await PadTo(left.Box.GetCenter());
        float before = Hand.At.X;
        await PadTap(JoyButton.DpadRight, 4);
        Check("right goes to the right in Arabic too", Hand.At.X > before + 10, $"{before} {Hand.At.X}");
        Language.Use(english);

        // Pages with the shoulders, a slider, a switch, and back to where one was.
        main.ShowHome();
        await Seconds(0.2);
        await PadToButton(b => b.Text == "SETTINGS");
        Vector2 settings = Hand.At;
        await PadTap(JoyButton.A, 8);
        Find<SettingsScreen>(main).Single().Open(SettingsScreen.Tab.Graphics);
        await Frames(4);
        await PadTap(JoyButton.RightShoulder, 6);
        await PadTap(JoyButton.RightShoulder, 6);
        Check("the shoulder buttons turn the pages", SettingsScreen.Current == SettingsScreen.Tab.Sound, $"{SettingsScreen.Current}");
        HSlider slider = Find<HSlider>(main).ElementAt(1);
        for (int n = 0; n < 12 && PadPlace() != slider; n++) await PadTap(JoyButton.DpadDown, 3);
        float music = Settings.Volume(1);
        await PadTap(JoyButton.DpadLeft);
        await PadTap(JoyButton.DpadLeft);
        Check("left and right move a slider", PadPlace() == slider && Math.Abs(Settings.Volume(1) - music + 0.1f) < 0.02f, $"{music} {Settings.Volume(1)}");
        Settings.SetVolume(1, music);
        await PadShoot("pad-slider");
        await PadTap(JoyButton.B, 10);
        Check("B goes back, and the ring stands where it was", Find<HomeScreen>(main).Any() && Hand.At.DistanceTo(settings) < 4, $"{Hand.At} {settings}");

        // A country in the list of the players, and the way back out of the windows one by one.
        main.Preview("players-list");
        await Seconds(0.3);
        int depth = PadMenus.Depth(GetViewport());
        await PadShoot("pad-list");
        await PadTap(JoyButton.B, 6);
        int less = PadMenus.Depth(GetViewport());
        Check("B closes the panel and not the screen", less == depth - 1 && Find<SetupScreen>(main).Any(), $"{depth} {less}");
        bool band = await PadToButton(b => b.Name == "Country2");
        await PadTap(JoyButton.A, 6);
        Check("A on a player opens his panel", band && PadMenus.Depth(GetViewport()) == depth && Find<SidesScreen.Band>(main).Any(b => b.Open && b.Name == "Country2"));
        main.Preview("opponent");
        await Seconds(0.6);
        Button china = Find<SetupScreen>(main).Single().KeyOf("china");
        bool there = await PadToButton(b => b == china);
        await PadTap(JoyButton.A, 6);
        Check("a country is chosen with the cross", there && MatchChoice.Enemy == "china", $"{there} {MatchChoice.Enemy}");

        // Buttons can be changed, and the signs follow.
        main.Preview("pad-buttons");
        await Seconds(0.2);
        await PadToButton(b => b.Name == "PadOrder");
        await PadTap(JoyButton.A, 4);
        await PadTap(JoyButton.Y, 4);
        Check("a button changes its place with another", Pad.Get(PadKey.Order) == (int)JoyButton.Y && Pad.Get(PadKey.Ability) == (int)JoyButton.X && !Pad.AllStandard, $"{Pad.Get(PadKey.Order)}");
        await PadShoot("pad-changed");
        Settings.Reread();
        Check("the change is saved", Pad.Get(PadKey.Order) == (int)JoyButton.Y);
        // Whatever is changed, the menus can still be used.
        Pad.Set(PadKey.Choose, (int)JoyButton.DpadUp);
        Pad.Set(PadKey.Back, (int)JoyButton.LeftShoulder);
        await PadToButton(b => b.Text == "RESET THIS PAGE");
        await PadTap(JoyButton.A, 4);
        Check("reset brings the buttons back", Pad.AllStandard);

        // Three kinds of signs, and on that of Nintendo the right button says yes.
        Check("the name of a controller says its kind", Pad.KindOf("DualSense Wireless Controller", 0) == PadKind.PlayStation && Pad.KindOf("Nintendo Switch Pro Controller", 0) == PadKind.Nintendo && Pad.KindOf("Xbox Series X Controller", 0) == PadKind.Xbox && Pad.KindOf("Wireless Controller", 0x054c) == PadKind.PlayStation && Pad.KindOf("", 0) == PadKind.Xbox);
        foreach (PadKind kind in Enum.GetValues<PadKind>())
        {
            Pad.Kind = kind;
            Check($"every button of {kind} has a sign", Enumerable.Range(0, Pad.Buttons).Where(b => Pad.Find(b) != null).All(b => Pad.Font.HasChar(Pad.SignOf(b)[0])) && Enumerable.Range(0, 8).All(w => Pad.Font.HasChar(Pad.Arrow(w)[0])) && Pad.Font.HasChar(Pad.Cross[0]) && Pad.Font.HasChar(Pad.LeftStick[0]));
            main.Preview("keys");
            await Seconds(0.2);
            Check($"How to play shows it, {kind}", Find<HelpScreen>(main).Any() && Inside() && Fits());
            await PadShoot($"pad-help-{kind}");
        }
        Pad.Kind = PadKind.Nintendo;
        await PadTap(JoyButton.A, 6);
        bool back = Find<HomeScreen>(main).Any();
        Pad.Kind = PadKind.Xbox;
        Check("on a controller of Nintendo the lower button goes back", back);
        Video.Set(Setting.InterfaceSize, 4);
        foreach (string name in (string[])["keys", "pad", "pad-buttons"])
        {
            main.Preview(name);
            await Seconds(0.2);
            Check($"the largest text fits {name}", Fits() && Inside(), string.Join("; ", Find<Button>(main).Where(b => b.IsVisibleInTree() && !GetViewport().GetVisibleRect().Encloses(b.GetGlobalRect())).Select(b => $"{b.Name} {b.GetGlobalRect()}")));
            await PadShoot($"pad-{name}-large");
        }
        Video.Set(Setting.InterfaceSize, 2);
        PadQuick(); // the settings of the screen took the limit of the pictures away

        await CheckPadMission();

        // The name of a save: the good one that stands there is taken, and the field catches nobody.
        await CheckPadSave();

        // Without vibration nothing shakes.
        int shaken = Hand.Shaken;
        Pad.SetShaking(Shaking.Off);
        PadHand.Feel();
        bool still = Hand.Shaken == shaken;
        Pad.SetShaking(Shaking.Strong);
        PadHand.Feel();
        Check("vibration can be switched off", still && Hand.Shaken == shaken + 1);
        Pad.SetShaking(Shaking.Light);

        // The mouse takes over here too.
        await MouseTo(new Vector2(900, 500));
        Check("the ring goes when the mouse moves", !Pad.InUse && Hand.Ring == null, $"{Pad.InUse} {Hand.Ring} {GetViewport().GetMousePosition()}");
        await PadTap(JoyButton.DpadDown, 4);
        Check("and comes back with the cross", Pad.InUse && Hand.Ring != null);
    }
}
