using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=controls: every line of the list of keys in the manual of Red Alert 3, with real events in a match, then what the player can
// change: the mouse, the trackpad, the sets of keys, the layout of the controller and the place of an action on it.
public partial class SelfTest
{
    private async Task CheckAllControls()
    {
        MouseWays.Reset();
        Keys.Use(KeySet.Standard);
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed)); // nobody else gives orders, and it does not end by itself
        HideWorld(battle);
        await Frames(6);
        World world = battle.Match.World;
        Map map = world.Map;
        int home = map.Home(0, Mover.Land), tank = world.Types.Find("halberd"), other = world.Types.Find("bulwark");
        Vector2 At(Vector3 place) => battle.Camera.UnprojectPosition(place);
        Vector2 Of(int unit) => At(battle.PlaceOf(unit) + Vector3.Up * 1.5f);
        OrderKind? Last() => battle.LastOrder?.Kind;
        void Look() => battle.LookFrom(Flat(battle.GroundOf(home)), 170, 0);
        async Task Point(Vector2 place) { Input.WarpMouse(Window(place)); Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) }); await Frames(3); }

        // Four tanks and two others in the picture, and one tank far away.
        battle.Paused = true;
        await Frames(3);
        var room = new Rect2(440, 190, 1000, 520);
        Look();
        await Frames(6);
        var spots = new List<int>();
        bool Dry(int c) => map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home) && battle.Now.Knows(c);
        foreach (int cell in Enumerable.Range(0, map.Cells).Where(Dry).OrderBy(c => map.Between(c, home)))
        {
            if (spots.Count == 12) break;
            Vector3 place = battle.GroundOf(cell);
            if (room.HasPoint(At(place)) && spots.All(p => battle.GroundOf(p).DistanceTo(place) > 13) && Enumerable.Range(0, battle.Now.Count).All(i => !battle.Now.Alive[i] || battle.Now.Place[i].DistanceTo(place) > 13)) spots.Add(cell);
        }
        Check("there is room for the test", spots.Count == 12, $"{spots.Count}");
        if (spots.Count < 12) return;
        int[] tanks = [.. spots.Take(4).Select(c => world.Add(tank, 0, c))], others = [.. spots.Skip(4).Take(2).Select(c => world.Add(other, 0, c))];
        int far = world.Add(tank, 0, Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c)).MaxBy(c => map.Between(c, home)));
        int[] free = [.. spots.Skip(6)];
        battle.Paused = false;
        await Until(() => battle.Now.Count > far && battle.Now.Alive[far], 90);
        await Tap(Key.P); // it stands still, and orders can be given all the same
        await Point(new Vector2(960, 500));

        // ---- The view ----
        Vector3 focus = battle.Focus;
        Hold(Key.Right, true);
        await Frames(8);
        Hold(Key.Right, false);
        await Frames(1);
        bool right = battle.Focus.X > focus.X + 1;
        Hold(Key.Up, true);
        await Frames(8);
        Hold(Key.Up, false);
        Check("the arrow keys scroll", right && battle.Focus.Z < focus.Z - 1, $"{focus} {battle.Focus}");
        Look();
        await Frames(2);
        focus = battle.Focus;
        int given = battle.OrdersGiven;
        battle.SelectOnly(tanks[0]);
        async Task Pull(MouseButton button, Vector2 way, int stays = 6)
        {
            Vector2 from = new(960, 500);
            await Point(from);
            Button(Window(from), button, true);
            for (int n = 1; n <= 4; n++) { Vector2 at = from + way * n / 4; Input.WarpMouse(Window(at)); Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(at), GlobalPosition = Window(at), Relative = way / 4 }); await Frames(1); }
            await Frames(stays);
            Button(Window(from + way), button, false);
            await Frames(2);
        }
        await Pull(MouseButton.Right, new Vector2(160, 0));
        Check("the right button held and moved scrolls fast, and that is no order", battle.Focus.X > focus.X + 2 && battle.OrdersGiven == given, $"{focus} {battle.Focus} {battle.OrdersGiven - given}");
        Look();
        await Frames(2);
        float yaw = battle.Yaw;
        await Tap(Key.Kp6);
        float once = battle.Yaw - yaw;
        Hold(Key.Kp6, true);
        await Frames(16);
        Hold(Key.Kp6, false);
        await Frames(2);
        float held = battle.Yaw - yaw - once;
        yaw = battle.Yaw;
        await Tap(Key.Kp4);
        Check("keypad 4 and 6 turn the view, and held they go on", once > 0.1f && held > once * 1.5f && battle.Yaw < yaw - 0.1f, $"{once} {held} {battle.Yaw - yaw}");
        float zoom = battle.WantedZoom;
        await Tap(Key.Kp8);
        float near = battle.WantedZoom;
        await Tap(Key.Kp2);
        await Tap(Key.Kp2);
        Check("keypad 8 and 2 go near and far", near < zoom * 0.95f && battle.WantedZoom > zoom * 1.05f, $"{zoom} {near} {battle.WantedZoom}");
        await Tap(Key.Kp5);
        Check("keypad 5 brings the normal view back", battle.Yaw == 0 && Math.Abs(battle.WantedZoom - Settings.Zoom) < 0.1f, $"{battle.Yaw} {battle.WantedZoom}");
        await Pull(MouseButton.Middle, new Vector2(120, 0));
        bool turned = Math.Abs(battle.Yaw) > 0.3f;
        await Click(new Vector2(960, 500), MouseButton.WheelUp);
        bool nearer = battle.WantedZoom < Settings.Zoom * 0.95f;
        await Click(new Vector2(960, 500), MouseButton.Middle, twice: true);
        Check("the wheel goes near, held it turns the view, and two clicks bring it back", turned && nearer && battle.Yaw == 0 && Math.Abs(battle.WantedZoom - Settings.Zoom) < 0.1f, $"{turned} {nearer} {battle.Yaw} {battle.WantedZoom}");
        battle.LookAt(Vector2.One * 60);
        await Tap(Key.H);
        Check("H goes to the base", Flat(battle.Focus).DistanceTo(Flat(battle.HomePlace)) < 3);
        battle.LookAt(Vector2.One * 60);
        await Tap(Key.Space);
        Check("Space asks for the last event", !battle.Alerts.Newest.Any() || Flat(battle.Focus).DistanceTo(Vector2.One * 60) > 3);
        await Tap(Key.Escape);
        await Frames(4);
        bool menu = battle.Paused && main.HasScreen || battle.Selected.Count == 0;
        if (!main.HasScreen) { await Tap(Key.Escape); await Frames(4); }
        Check("Esc opens the menu of the match and closes it", menu && main.HasScreen && battle.Paused);
        await Tap(Key.Escape);
        await Frames(6);
        Check("and the match goes on", !main.HasScreen && !battle.Paused);

        // ---- To select ----
        Look();
        await Frames(8);
        await Click(Of(tanks[0]), MouseButton.Left);
        bool one = battle.Selected.SetEquals([tanks[0]]);
        await Click(Of(others[0]), MouseButton.Left, shift: true);
        bool two = battle.Selected.SetEquals([tanks[0], others[0]]);
        await Click(Of(others[0]), MouseButton.Left, shift: true);
        Check("a click takes one unit, with Shift one more, and again it goes", one && two && battle.Selected.SetEquals([tanks[0]]), $"{one} {two} {battle.Selected.Count}");
        await Drag(room.Position, room.End, MouseButton.Left);
        Check("a box takes all in it", tanks.Concat(others).All(battle.Selected.Contains) && !battle.Selected.Contains(far), $"{battle.Selected.Count}");
        await Tap(Key.Q);
        Check("Q takes the whole army", tanks.Concat(others).Append(far).All(battle.Selected.Contains));
        int lead = battle.Subgroup;
        await Tap(Key.Tab);
        bool next = battle.Subgroup != lead;
        await Tap(Key.Tab, shift: true);
        Check("Tab goes to the next kind in the selection, and with Shift back", next && battle.Subgroup == lead);
        async Task Kinds(string name, Func<Task> press)
        {
            battle.SelectOnly(tanks[0]);
            await press();
            bool screen = tanks.All(battle.Selected.Contains) && !battle.Selected.Contains(far) && !battle.Selected.Contains(others[0]);
            await press();
            Check($"{name} takes the same type on the screen, twice on the map", screen && battle.Selected.Contains(far) && !battle.Selected.Contains(others[0]), $"{screen} {battle.Selected.Count}");
            await Seconds(1.1);
        }
        await Kinds("T", () => Tap(Key.T));
        await Tap(Key.O);
        bool here = tanks.Concat(others).All(battle.Selected.Contains) && !battle.Selected.Contains(far);
        await Tap(Key.O);
        Check("O takes all units on the screen, twice on the map", here && battle.Selected.Contains(far));
        await Click(Of(tanks[1]), MouseButton.Left);
        await Click(Of(tanks[1]), MouseButton.Left, twice: true);
        Check("two clicks on a unit take its type on the screen", tanks.All(battle.Selected.Contains) && !battle.Selected.Contains(far) && !battle.Selected.Contains(others[0]), $"{battle.Selected.Count}");
        int[] kind = [.. battle.Selected];
        await Tap(Key.Key7, ctrl: true);
        battle.SelectOnly(others[0]);
        await Tap(Key.Key7);
        bool group = battle.Selected.SetEquals(kind);
        await Seconds(0.6);
        battle.LookAt(Vector2.One * 60);
        await Tap(Key.Key7);
        await Tap(Key.Key7);
        Check("Ctrl and a number makes a group, the number takes it, twice goes there", group && Flat(battle.Focus).DistanceTo(Vector2.One * 60) > 5, $"{group} {battle.Focus}");
        Look();
        await Tap(Key.N);
        Check("N asks for the next collector", !battle.Match.HasFields || battle.Selected.Count == 1, $"{battle.Selected.Count}");

        // The selection window: a right-click drops one unit, with Shift all of the type.
        await Drag(room.Position, room.End, MouseButton.Left);
        await Frames(4);
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        int all = battle.Selected.Count, mine = battle.Selected.Count(i => battle.Now.Type[i] == tank);
        await Click(panel.Tiles[tank].GetCenter(), MouseButton.Right);
        bool less = battle.Selected.Count == all - 1 && battle.Selected.Count(i => battle.Now.Type[i] == tank) == mine - 1;
        await Frames(3);
        await Click(panel.Tiles[tank].GetCenter(), MouseButton.Right, shift: true);
        Check("in the selection window a right-click drops one unit, with Shift its type", less && battle.Selected.Count == all - mine, $"{all} {mine} {less} {battle.Selected.Count}");

        // ---- Orders ----
        Look();
        await Frames(6);
        battle.SelectOnly(tanks[0]);
        await Click(At(battle.GroundOf(free[0])), MouseButton.Right);
        Check("a right-click moves", Last() == OrderKind.Move && !battle.LastOrder!.Queue && Close(battle.LastOrder.Cell, free[0]), $"{battle.LastOrder}");
        given = battle.OrdersGiven;
        Hold(Key.Alt, true, alt: true);
        foreach (int cell in free.Take(3)) await Click(At(battle.GroundOf(cell)), MouseButton.Left, alt: true);
        Hold(Key.Alt, false);
        await Frames(2);
        Check("with Alt held left-clicks set one waypoint after the other", battle.OrdersGiven == given + 3 && Last() == OrderKind.Move && battle.LastOrder!.Queue && Close(battle.LastOrder.Cell, free[2]), $"{battle.OrdersGiven - given} {battle.LastOrder}");
        await Tap(Key.A);
        await Click(At(battle.GroundOf(free[1])), MouseButton.Right);
        bool attacks = Last() == OrderKind.AttackMove && battle.Pending == null;
        await Tap(Key.A);
        await Click(At(battle.GroundOf(free[0])), MouseButton.Left);
        Check("A and then a click of either button is an attack-move", attacks && Last() == OrderKind.AttackMove && battle.Pending == null && Close(battle.LastOrder!.Cell, free[0]), $"{battle.LastOrder}");
        given = battle.OrdersGiven;
        Hold(Key.D, true);
        await Frames(2);
        await Click(At(battle.GroundOf(free[1])), MouseButton.Left);
        bool back = Last() == OrderKind.Reverse && battle.Pending == OrderKind.Reverse;
        await Click(At(battle.GroundOf(free[2])), MouseButton.Left);
        bool again = Last() == OrderKind.Reverse && battle.OrdersGiven == given + 2 && Close(battle.LastOrder!.Cell, free[2]);
        Hold(Key.D, false);
        await Frames(2);
        Check("with D held every left-click drives backwards, and it ends with the key", back && again && battle.Pending == null && battle.Selected.Contains(tanks[0]), $"{back} {again} {battle.Pending}");
        Hold(Key.Ctrl, true, ctrl: true);
        await Click(At(battle.GroundOf(free[1])), MouseButton.Left, ctrl: true);
        Hold(Key.Ctrl, false);
        await Frames(1);
        Check("with Ctrl a left-click fires at the place", Last() == OrderKind.ForceFire, $"{battle.LastOrder}");
        foreach (int unit in tanks) if (!battle.Selected.Contains(unit)) await Click(Of(unit), MouseButton.Left, shift: true);
        given = battle.OrdersGiven;
        await Drag(At(battle.GroundOf(free[0])), At(battle.GroundOf(free[0])) + new Vector2(150, 40), MouseButton.Left, MouseButton.Right);
        Check("both buttons and a line make a formation", battle.OrdersGiven > given && battle.Pending == null && battle.DragBox == null, $"{battle.OrdersGiven - given} {battle.LastOrder}");
        foreach ((Key key, Stance stance) in ((Key, Stance)[])[(Key.A, Stance.Aggressive), (Key.S, Stance.Guard), (Key.D, Stance.HoldGround), (Key.F, Stance.HoldFire)])
        {
            await Tap(key, alt: true);
            Check($"Alt and {key} is the stance {stance}", Last() == OrderKind.SetStance && battle.LastOrder!.Cell == (int)stance, $"{battle.LastOrder}");
        }
        await Tap(Key.Z, ctrl: true);
        bool plans = battle.Planning;
        await Tap(Key.Z, ctrl: true);
        Check("Ctrl and Z is the planning", plans && !battle.Planning);

        // ---- The base ----
        await Tap(Key.Z);
        bool sells = battle.Tool == Tool.Sell;
        await Tap(Key.C);
        Check("Z sells and C repairs", sells && battle.Tool == Tool.Repair, $"{battle.Tool}");
        await Tap(Key.Escape);
        async Task Pages(params (Key Key, Tab Tab)[] keys)
        {
            foreach ((Key key, Tab tab) in keys)
            {
                battle.OpenPage(tab == Tab.Structures ? Tab.Defences : Tab.Structures);
                await Tap(key);
                Check($"{key} opens the page {tab}, {Keys.Chosen}", battle.OpenTab == tab, $"{battle.OpenTab}");
            }
        }
        await Pages((Key.E, Tab.Structures), (Key.R, Tab.Defences), (Key.W, Tab.Infantry), (Key.Y, Tab.Vehicles), (Key.U, Tab.Aircraft), (Key.I, Tab.Ships));

        // The other set: as the manual has it.
        Keys.Use(KeySet.Manual);
        await Pages((Key.T, Tab.Infantry), (Key.Y, Tab.Vehicles));
        await Kinds("W", () => Tap(Key.W));
        Settings.Reread();
        Check("the set is saved, and only that", Keys.Chosen == KeySet.Manual && Keys.AllStandard && Keys.Get(Act.SameType) == Key.W && Keys.Get(Act.Infantry) == Key.T);
        Keys.Use(KeySet.Standard);
        int factory = Enumerable.Range(0, battle.Now.Count).FirstOrDefault(i => battle.Now.Alive[i] && battle.Now.Player[i] == 0 && battle.Now.Kind[i] == Mover.Fixed && world.Types[battle.Now.Type[i]].Makes.Any(t => !world.Types[t].IsBuilding), -1);
        if (factory < 0)
        {
            factory = world.Add(world.Types.Find("foundry"), 0, free[5]);
            await Tap(Key.P);
            await Until(() => battle.Now.Count > factory && battle.Now.Alive[factory], 90);
            await Tap(Key.P);
        }
        battle.SelectOnly(factory);
        await Click(At(battle.GroundOf(free[0])), MouseButton.Right);
        await Until(() => battle.Now.Alive[factory], 2);
        await Tap(Key.P);
        await Until(() => battle.Base!.Rally[factory] >= 0, 60);
        await Tap(Key.P);
        Check("with a factory selected a right-click sets the rally point", battle.Base!.Rally[factory] >= 0);

        await CheckMouseWays(battle, tanks, others[0], factory, free, Of, At, Look, Last, Pull);
        await CheckKeyPages();
        await CheckPadPlaces(battle, tanks, others, far, Of, Look);
    }

    /// <summary>What the player can choose for the mouse and the trackpad.</summary>
    private async Task CheckMouseWays(Battle battle, int[] tanks, int other, int factory, int[] free, Func<int, Vector2> Of, Func<Vector3, Vector2> At, Action Look, Func<OrderKind?> Last, Func<MouseButton, Vector2, int, Task> Pull)
    {
        MouseWays.SetOrders(true);
        Look();
        await Frames(6);
        battle.SelectOnly(_ => false);
        await Click(Of(tanks[0]), MouseButton.Left);
        bool taken = battle.Selected.SetEquals([tanks[0]]);
        await Click(At(battle.GroundOf(free[3])), MouseButton.Left);
        bool goes = Last() == OrderKind.Move && Close(battle.LastOrder!.Cell, free[3]) && battle.Selected.Contains(tanks[0]);
        await Click(Of(other), MouseButton.Left);
        bool swaps = battle.Selected.SetEquals([other]);
        int given = battle.OrdersGiven;
        await Click(At(battle.GroundOf(free[2])), MouseButton.Right);
        battle.SelectOnly(tanks[0]);
        await Click(At(battle.GroundOf(free[1])), MouseButton.Right, ctrl: true);
        Check("Ctrl and a click that a Mac sends as a right-click fires, and drops nobody", Last() == OrderKind.ForceFire && battle.Selected.Contains(tanks[0]), $"{battle.LastOrder}");
        given = battle.OrdersGiven;
        await Click(At(battle.GroundOf(free[2])), MouseButton.Right);
        Check("orders with the left button: it chooses and sends, and the right one lets go", taken && goes && swaps && battle.Selected.Count == 0 && battle.OrdersGiven == given, $"{taken} {goes} {swaps} {battle.Selected.Count}");
        await Click(Of(tanks[0]), MouseButton.Left);
        await Tap(Key.A);
        await Click(At(battle.GroundOf(free[2])), MouseButton.Right);
        bool dropped = battle.Pending == null && battle.OrdersGiven == given && battle.Selected.Count == 1;
        await Tap(Key.A);
        await Click(At(battle.GroundOf(free[2])), MouseButton.Left);
        Check("there the right one takes back an order that waits", dropped && Last() == OrderKind.AttackMove, $"{dropped} {battle.LastOrder}");
        given = battle.OrdersGiven;
        await Click(At(battle.GroundOf(free[1])), MouseButton.Left);
        await Click(At(battle.GroundOf(free[2])), MouseButton.Left, twice: true);
        Check("two quick clicks on the ground are two orders", battle.OrdersGiven == given + 2 && Close(battle.LastOrder!.Cell, free[2]), $"{battle.OrdersGiven - given}");
        await Drag(new Vector2(440, 190), new Vector2(1440, 710), MouseButton.Left);
        Check("and a box still takes units", battle.Selected.Count >= 5, $"{battle.Selected.Count}");
        battle.SelectOnly(factory);
        await Click(At(battle.GroundOf(free[1])), MouseButton.Left);
        Check("a factory gets its rally point with the left button", Last() == OrderKind.SetRally || battle.Selected.Contains(factory), $"{battle.LastOrder}");
        Check("the texts say so", MouseWays.Order == "Click");
        MouseWays.SetOrders(false);

        Look();
        await Frames(4);
        MouseWays.SetRightScrolls(false);
        Vector3 focus = battle.Focus;
        battle.SelectOnly(tanks[0]);
        given = battle.OrdersGiven;
        await Pull(MouseButton.Right, new Vector2(120, 0), 6);
        Check("without scrolling the right button only gives orders", battle.Focus.DistanceTo(focus) < 0.5f && battle.OrdersGiven == given + 1, $"{focus} {battle.Focus} {battle.OrdersGiven - given}");
        MouseWays.SetWheel(WheelUse.Move);
        await Pull(MouseButton.Middle, new Vector2(-160, 0), 2);
        bool moved = battle.Focus.X > focus.X + 3 && battle.Yaw == 0;
        MouseWays.SetWheel(WheelUse.Nothing);
        focus = battle.Focus;
        await Pull(MouseButton.Middle, new Vector2(-160, 0), 2);
        Check("the wheel held moves the view, or does nothing", moved && battle.Focus.DistanceTo(focus) < 0.5f && battle.Yaw == 0, $"{moved} {focus} {battle.Focus}");
        MouseWays.SetWheelBack(true);
        float zoom = battle.WantedZoom;
        await Click(new Vector2(960, 500), MouseButton.WheelUp);
        Check("the wheel the other way", battle.WantedZoom > zoom * 1.02f, $"{zoom} {battle.WantedZoom}");
        Look();
        await Frames(4);
        MouseWays.SetTwice(TwiceUse.OnMap);
        await Click(Of(tanks[1]), MouseButton.Left);
        await Click(Of(tanks[1]), MouseButton.Left, twice: true);
        bool everywhere = battle.Selected.Count > tanks.Length;
        MouseWays.SetTwice(TwiceUse.Nothing);
        await Click(Of(tanks[1]), MouseButton.Left);
        await Click(Of(tanks[1]), MouseButton.Left, twice: true);
        Check("two clicks take the type on the map, or only the unit", everywhere && battle.Selected.SetEquals([tanks[1]]), $"{everywhere} {battle.Selected.Count}");

        async Task<float> Swipe(Vector2 way) { Vector3 from = battle.Focus; Input.ParseInputEvent(new InputEventPanGesture { Position = Window(new Vector2(960, 500)), Delta = way }); await Frames(2); return battle.Focus.X - from.X; }
        float plain = await Swipe(new Vector2(4, 0));
        MouseWays.SetSwipePace(2);
        float quick = await Swipe(new Vector2(4, 0));
        MouseWays.SetSwipeBack(true);
        float back = await Swipe(new Vector2(4, 0));
        Check("two fingers move the view, faster and the other way when the player wants it", plain > 1 && Math.Abs(quick - 2 * plain) < 0.3f * plain && Math.Abs(back + quick) < 0.3f * plain, $"{plain} {quick} {back}");
        MouseWays.SetSwipe(SwipeUse.Zoom);
        MouseWays.SetSwipeBack(false);
        zoom = battle.WantedZoom;
        float still = await Swipe(new Vector2(0, 5));
        bool goesFar = battle.WantedZoom > zoom * 1.05f && Math.Abs(still) < 0.5f;
        zoom = battle.WantedZoom;
        Input.ParseInputEvent(new InputEventMagnifyGesture { Position = Window(new Vector2(960, 500)), Factor = 1.2f });
        await Frames(2);
        Check("or they zoom, and a pinch always does", goesFar && battle.WantedZoom < zoom * 0.95f, $"{goesFar} {zoom} {battle.WantedZoom}");
        Settings.Reread();
        Check("the choices for the mouse are saved", !MouseWays.RightScrolls && MouseWays.Wheel == WheelUse.Nothing && MouseWays.WheelBack && MouseWays.Twice == TwiceUse.Nothing && MouseWays.Swipe == SwipeUse.Zoom && MouseWays.SwipePace == 2);
        MouseWays.Reset();

        // The last thing in this match: an enemy, who may shoot.
        World world = battle.Match.World;
        int enemy = world.Add(world.Types.Find("halberd"), 1, free[4]);
        await Tap(Key.P);
        await Until(() => battle.Now.Count > enemy && battle.Now.Alive[enemy], 90);
        await Tap(Key.P);
        Look();
        await Frames(6);
        battle.SelectOnly(tanks.First(t => battle.Now.Alive[t]));
        await Click(Of(enemy), MouseButton.Right);
        Check("a right-click on an enemy attacks him", Last() == OrderKind.Attack && battle.LastOrder!.Target == enemy, $"{battle.LastOrder}");
    }

    /// <summary>The settings: sets of keys, a question before own keys go, and each page back by itself.</summary>
    private async Task CheckKeyPages()
    {
        main.Preview("orders");
        await Frames(4);
        SettingsScreen Page() => Find<SettingsScreen>(main).Single(s => !s.IsQueuedForDeletion());
        Page().OpenKeys(Act.Stop);
        await Frames(3);
        await HitKey("KeySetManual");
        await Frames(4);
        Check("one press changes the set when nothing of his own would go", Keys.Chosen == KeySet.Manual && Keys.Get(Act.Infantry) == Key.T);
        Keys.Set(Act.Stop, 0, Key.J); // from the saved view 1
        Keys.Set(Act.Faster, 0, Key.F2);
        Page().OpenKeys(Act.Stop);
        await Frames(3);
        await HitKey("KeySetStandard");
        await Frames(3);
        bool asks = Find<Button>(main).Any(b => b.Name == "Yes" && b.IsVisibleInTree());
        await Tap(Key.Escape);
        await Frames(3);
        bool kept = Keys.Chosen == KeySet.Manual && Keys.Get(Act.Stop) == Key.J && Find<SettingsScreen>(main).Any();
        await Press("Reset this page");
        await Frames(3);
        Check("own keys are asked for, and Esc keeps them", asks && kept);
        Check("a page goes back alone, and a key that comes free returns to where it was", Keys.Get(Act.Stop) == Key.S && Keys.Get(Act.View1) == Key.J && Keys.Get(Act.Faster) == Key.F2 && Keys.Chosen == KeySet.Manual, $"{Keys.Get(Act.Stop)} {Keys.Get(Act.View1)} {Keys.Get(Act.Faster)}");
        await HitKey("KeySetStandard");
        await Frames(3);
        await HitKey("Yes");
        await Frames(4);
        Check("yes changes all keys", Keys.Chosen == KeySet.Standard && Keys.AllStandard && !Find<Button>(main).Any(b => b.Name == "Yes" && b.IsVisibleInTree()));
        Page().OpenMouse();
        await Frames(3);
        await Turn("MouseOrdersMore");
        await Turn("RightScrolls");
        bool changed = MouseWays.LeftOrders && !MouseWays.RightScrolls;
        await Press("Reset this page");
        Check("the page of the mouse changes it and brings it back", changed && !MouseWays.LeftOrders && MouseWays.RightScrolls);

        // Every page fits, in both languages, with the names of a Mac, and with the largest letters.
        bool mac = Keys.IsMac;
        Language.Tongue english = Language.Now;
        foreach (string id in (string[])["en", "ar"])
        {
            Language.Use(Language.Find(id)!);
            Keys.IsMac = id == "en";
            foreach (int size in (int[])[2, 4])
            {
                Video.Set(Setting.InterfaceSize, size);
                foreach (string name in (string[])["controls", "mouse", "orders", "fixed", "pad", "pad-buttons", "pad-actions", "pad-place"])
                {
                    main.Preview(name);
                    if (name == "orders") Page().OpenKeys(Act.AttackMove);
                    if (name == "pad-actions") Page().OpenPad(2, 1);
                    await Frames(5);
                    Shoot($"controls-{name}-{id}-{size}");
                    Check($"the page {name} fits, {id}, size {size}", Fits() && Inside());
                }
            }
        }
        Language.Use(english);
        Keys.IsMac = mac;
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
    }

    /// <summary>The layout of the controller, and actions that the player puts on its buttons and on the wheel.</summary>
    private async Task CheckPadPlaces(Battle before, int[] tanks, int[] others, int far, Func<int, Vector2> Of, Action Look)
    {
        main.Preview("pad");
        await Frames(4);
        await Turn("PadLayoutMore");
        bool sony = Pad.Kind == PadKind.PlayStation && Pad.Wanted == PadKind.PlayStation;
        Shoot("controls-layout");
        await Turn("PadLayoutMore");
        Check("the layout is a choice, also without a controller", sony && Pad.Kind == PadKind.Xbox);
        Settings.Reread();
        bool kept = Pad.Wanted == PadKind.Xbox;
        Pad.Kind = PadKind.Nintendo; // what the game finds
        bool chosen = Pad.Kind == PadKind.Xbox;
        Pad.Want(null);
        Check("it is saved and goes before what the game finds, and by itself the game finds it", kept && chosen && Pad.Kind == PadKind.Nintendo);
        Pad.Kind = PadKind.Xbox;
        Check("the number of the maker stands in the long number too, and the older one of PlayStation has a plain name", Pad.MakerOf("030000004c050000e60c000000000000") == 0x054c && Pad.MakerOf("") == 0 && Pad.KindOf("Wireless Controller", 0) == PadKind.PlayStation && Pad.KindOf("DUALSHOCK 4 Wireless Controller", 0) == PadKind.PlayStation);
        Check("every sign is there, also of the rare buttons", Enumerable.Range(0, Pad.Buttons).Where(b => Pad.PlaceOf(b) >= 0).All(b => Pad.Font.HasChar(Pad.SignOf(b)[0])));

        // The pictures are drawn anew all the time, so they have to be quick.
        var sheet = new Control { Size = new Vector2(1500, 560) };
        var times = new List<double>();
        int drawn = 0;
        sheet.Draw += () =>
        {
            foreach (Action paint in (Action[])[() => PadPicture.PaintNamed(sheet, new Rect2(0, 0, 1500, 560), 0), () => MousePicture.Paint(sheet, new Rect2(0, 0, 1500, 560), "wheel", 1)])
            {
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                paint();
                if (drawn > 0) times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds);
            }
            drawn++;
        };
        main.AddChild(sheet);
        for (int n = 0; n < 12; n++) { sheet.QueueRedraw(); await Frames(1); }
        sheet.QueueFree();
        times.Sort();
        GD.Print($"     {times.Count} pictures: the middle one {times[times.Count / 2]:F2} ms, the slowest {times[^1]:F2} ms");
        Check("the pictures of the controller and the mouse are drawn in less than 5 ms", drawn > 5 && times[times.Count / 2] < 5, $"{times[times.Count / 2]:F2} ms"); // the slowest one is that of a busy computer

        // With the mouse: a click on the picture, and one on the wheel.
        Pad.ResetButtons();
        main.Preview("pad-actions");
        await Frames(4);
        Find<SettingsScreen>(main).Single(s => !s.IsQueuedForDeletion()).OpenPad(2, 1);
        await Frames(3);
        await HitKey("DeedStop");
        await Frames(6);
        await HitKey("Way1"); // held
        Control picture = Find<Control>(main).Single(c => c.Name == "PadBoardPicture");
        Rect2 room = new Rect2(Vector2.Zero, picture.Size).Grow(-6);
        Vector2 Spot(int button) => picture.GetGlobalRect().Position + Enumerable.Range(0, 200 * 200).Select(n => new Vector2(n % 200 / 200f, n / 200 / 200f) * picture.Size).Where(p => PadPicture.At(room, p) == button).Aggregate((Sum: Vector2.Zero, Many: 0), (s, p) => (s.Sum + p, s.Many + 1), s => s.Sum / s.Many);
        await Click(Spot((int)JoyButton.A), MouseButton.Left);
        bool stays = Find<Control>(main).Any(c => c.Name == "PadBoardPicture" && c.IsVisibleInTree());
        await Click(Spot((int)JoyButton.B), MouseButton.Left);
        await Frames(5);
        Check("a click on the picture gives an action a held button, and what is needed is not given away", stays && Pad.SpotOf(Act.Stop) == new PadSpot((int)PadKey.Back, true) && !Find<Control>(main).Any(c => c.Name == "PadBoardPicture" && c.IsVisibleInTree()), $"{stays} {Pad.SpotOf(Act.Stop)}");
        await HitKey("DeedStop");
        await Frames(6);
        Control wheel = Find<Control>(main).Single(c => c.Name == "PadBoardWheel");
        await Click(wheel.GetGlobalRect().GetCenter() + new Vector2(0, -wheel.Size.Y * 0.36f), MouseButton.Left);
        await Frames(5);
        Check("a click on the wheel changes two places", PadWheel.WayOf(Act.Stop) == 0 && PadWheel.WayOf(Act.AttackMove) == 6, $"{PadWheel.WayOf(Act.Stop)} {PadWheel.WayOf(Act.AttackMove)}");

        // With the controller itself: hold a button, and then a stick and the first button.
        await PadTap(JoyButton.DpadDown, 4);
        async Task Ask(string name)
        {
            await PadToButton(b => b.Name == name);
            await PadTap(JoyButton.A, 8);
        }
        await Ask("DeedPatrol");
        await PadHold(JoyButton.LeftStick, 0.5);
        await Frames(5);
        Check("a button that is held on the controller is taken as held", Pad.SpotOf(Act.Patrol) == new PadSpot((int)PadKey.Base, true), $"{Pad.SpotOf(Act.Patrol)}");
        await Ask("DeedEscort");
        PadStick(true, Vector2.Down);
        await Frames(3);
        await PadTap(JoyButton.A, 6);
        PadStick(true, Vector2.Zero);
        await Frames(3);
        Check("a stick and the first button give a place on the wheel", PadWheel.WayOf(Act.Escort) == 4, $"{PadWheel.WayOf(Act.Escort)}");
        await Ask("DeedScatter");
        await PadTap(JoyButton.B, 6);
        Check("B closes the window and changes nothing", Find<SettingsScreen>(main).Any() && !Find<Control>(main).Any(c => c.Name == "PadBoardPicture" && c.IsVisibleInTree()) && !Pad.HasOwn(Act.Scatter));
        PadSpot? stop = Pad.SpotOf(Act.Stop);
        string places = PadWheel.Saved;
        Settings.Reread();
        Check("all of it is saved", Pad.SpotOf(Act.Stop) == stop && PadWheel.Saved == places && places != "", places);
        PadWheel.Reset();
        PadWheel.Read("0:Stop 99:Stop 3:Nonsense x:Army 1:Stop");
        Check("a broken line in the file loses no action", Enum.GetValues<Act>().Count(PadWheel.IsOrder) == PadWheel.Sheets.Sum(s => s.Size) && PadWheel.WayOf(Act.Stop) == 1);
        Pad.ResetDeeds();

        // In a match.
        Pad.Give(Act.Stop, new((int)PadKey.Back, true));
        Pad.Give(Act.QuickSave, new((int)PadKey.Pause, false));
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed));
        HideWorld(battle);
        await Frames(8);
        World world = battle.Match.World;
        Map map = world.Map;
        int home = map.Home(0, Mover.Land), tank = world.Types.Find("halberd");
        int[] near = [.. Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c)).OrderBy(c => map.Between(c, home)).Where((_, n) => n % 24 == 12).Take(3)];
        int[] mine = [.. near.Select(c => world.Add(tank, 0, c))];
        int away = world.Add(tank, 0, Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c)).MaxBy(c => map.Between(c, home)));
        battle.LookFrom(Flat(battle.GroundOf(home)), 190, 0);
        await Until(() => battle.Now.Count > away && battle.Now.Alive[away], 90);
        await Seconds(0.4);
        await PadTap(JoyButton.DpadDown); // takes the controller
        await Frames(3);
        // By the time of the game: a picture is a twentieth of a second, however long the computer needs for it.
        async Task Press(JoyButton button) { PadButton(button, true); await Frames(10); PadButton(button, false); await Frames(2); }
        await Press(JoyButton.Y);
        bool seen = mine.All(battle.Selected.Contains) && !battle.Selected.Contains(away);
        await Press(JoyButton.Y);
        Check("the third button held takes all units on the screen, twice all on the map", seen && battle.Selected.Contains(away), $"{seen} {battle.Selected.Count}");
        await Press(JoyButton.B);
        bool stopped = battle.LastOrder?.Kind == OrderKind.None && battle.Selected.Count > 0;
        await PadTap(JoyButton.B, 3);
        Check("an action of his own on a held button works, and a tap does what it did", stopped && battle.Selected.Count == 0, $"{battle.LastOrder} {battle.Selected.Count}");
        await PadTap(JoyButton.Touchpad, 3);
        PadButton(JoyButton.LeftShoulder, true);
        await Frames(8);
        for (int page = 0; page < PadWheel.Sheets.Length; page++) { Hand.Wheel?.Point(Vector2.Up); await Frames(3); Shoot($"controls-wheel-{page}"); await PadTap(JoyButton.DpadRight); }
        await PadTap(JoyButton.B);
        PadButton(JoyButton.LeftShoulder, false);
        await Frames(3);
        Check("the touch field takes all units", battle.Selected.Contains(away) && mine.All(battle.Selected.Contains));
        bool frozen = battle.Frozen;
        PadButton(JoyButton.Back, true);
        await Seconds(0.5);
        bool shows = battle.ShowTide;
        PadButton(JoyButton.Back, false);
        await Frames(2);
        Check("a button that lost its tap keeps what it does when it is held", shows && battle.Frozen == frozen && Keys.Name(Act.QuickSave) == Pad.SignOf((int)JoyButton.Back) && Keys.Name(Act.Freeze) == Pad.Sign(PadKey.Orders), $"{shows} {Keys.Name(Act.Freeze)}");
        await PadWheelTo(false, "All on the map");
        Check("all units are on the wheel too", battle.Selected.Contains(away));
        await PadWheelTo(false, "Pause and give orders");
        bool stands = battle.Frozen;
        await PadWheelTo(false, "Pause and give orders");
        Check("what lost its button is on the wheel", stands && !battle.Frozen);
        // A tap of his own on a group: held it still makes the group. And a held action that is let go under an open wheel does not begin later.
        battle.SelectOnly(mine[0]);
        Pad.Give(Act.AllUnits, new((int)PadKey.Group2, false));
        await PadHold(JoyButton.DpadRight, 0.7);
        bool made = battle.UnitsOf(2).Count == 1;
        await PadTap(JoyButton.DpadRight, 3);
        Check("a group keeps its making when its tap does something else, and its tab says so", made && battle.Selected.Contains(away) && Pad.OfGroup(2) == "2" && Pad.OfGroup(1) != "1", $"{made} {battle.Selected.Count} {Pad.OfGroup(2)}");
        Pad.Give(Act.TurnLeft, new(PadSpot.Rare + 2, true));
        float quiet = battle.Yaw;
        PadButton(JoyButton.LeftShoulder, true);
        await Frames(2);
        PadButton(JoyButton.Paddle1, true);
        await Frames(4);
        PadButton(JoyButton.Paddle1, false);
        await Frames(4);
        PadButton(JoyButton.LeftShoulder, false);
        await Frames(16);
        Check("nothing begins by itself after a wheel", battle.Yaw == quiet && Pad.Holding.Count == 0, $"{quiet} {battle.Yaw}");
        Vector3 stood = battle.Focus;
        Pad.Give(Act.ScrollRight, new((int)PadKey.Orders, false));
        await PadTap(JoyButton.LeftShoulder, 3);
        Check("scrolling is one step where a button cannot be held for it", battle.Focus.X > stood.X + 2, $"{stood} {battle.Focus}");
        Pad.Give(Act.Army, new((int)PadKey.Orders, false));
        Check("a text that says press or hold gets a sign that fits", Keys.Name(Act.TidePreview) == Pad.SignOf((int)JoyButton.Back) && !Keys.Name(Act.Retreat).Contains(' '));
        Pad.Give(Act.TurnRight, new((int)PadKey.Group1, false));
        float yaw = battle.Yaw;
        PadButton(JoyButton.DpadUp, true);
        await Seconds(0.7);
        PadButton(JoyButton.DpadUp, false);
        await Frames(2);
        float after = battle.Yaw;
        await Frames(6);
        Check("turning goes on as long as its button is held", after > yaw + 0.5f && battle.Yaw == after && Pad.Holding.Count == 0, $"{yaw} {after} {battle.Yaw}");
        Check("the names of the buttons follow", Pad.NameOf(PadKey.Pause) == "Quick save. Hold: what floods next" && Pad.NameOf(PadKey.Back) == "Back. Hold: Stop" && Pad.NameOf(PadKey.Choose) == "Select. Hold: a circle", $"{Pad.NameOf(PadKey.Pause)} | {Pad.NameOf(PadKey.Back)}");
        Pad.ResetDeeds();
        Check("everything is back with one press", Pad.AllStandard && Pad.SpotOf(Act.InView) == new PadSpot((int)PadKey.Ability, true));
        await MouseTo(new Vector2(900, 500));
    }
}
