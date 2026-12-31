using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Mouse and keys. The keys and clicks of Red Alert 3, from its manual. Extra keys are only added where a Mac has no keypad.
public partial class Battle
{
    /// <summary>Where the right button went down, while it scrolls the view.</summary>
    public Vector2? ScrollFrom => _dragging && !_bothDown ? _rightDown : null;
    public bool Turning => _turning;
    public Rect2? DragBox { get; private set; }
    public Vector3? Pointer { get; private set; }
    public int HoverUnit { get; private set; } = -1;
    /// <summary>The mouse is on a panel, not on the battlefield.</summary>
    public bool PointerOnScreen { get; set; }
    private Vector2? _leftDown, _rightDown;
    private Vector3? _formation, _formationEnd;
    private bool _dragging, _turning, _grabs, _bothDown, _swallow;
    private Key _lastKey;
    private double _lastKeyTime = -1;

    public override void _UnhandledInput(InputEvent input)
    {
        if (Match.Trial) return; // the armoury has hands of its own
        if (Paused || _done)
        {
            if (_done && input is InputEventKey { Pressed: true, Echo: false } last && IsRetry(last)) RetryWanted?.Invoke();
            return;
        }
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } button: Click(button); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } button:
                (_turning, _grabs) = (button.Pressed && MouseWays.Wheel == WheelUse.Turn, button.Pressed && MouseWays.Wheel == WheelUse.Move);
                if (button.Pressed && button.DoubleClick) ResetCamera();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheel: Zoom(MouseWays.WheelWay > 0 ? 0.89f : 1.12f, wheel.Position); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheel: Zoom(MouseWays.WheelWay > 0 ? 1.12f : 0.89f, wheel.Position); break;
            case InputEventMagnifyGesture pinch: Zoom(1 / pinch.Factor, pinch.Position); break;
            case InputEventPanGesture swipe: Swipe(swipe); break;
            case InputEventMouseMotion motion: Drag(motion); break;
            case InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }: if (EndMode()) GetViewport().SetInputAsHandled(); break;
            case InputEventKey { Pressed: true, Echo: false } key: Press(key); break;
            case InputEventKey { Pressed: false } when _pendingStays && !StaysPending(): (Pending, _pendingStays) = (null, false); break;
        }
    }

    /// <summary>One key begins a sharp battle anew. It is the one of the defences, which these battles do not have.</summary>
    public bool CanRetry => Mission?.IsSharp == true && Base == null && Replay == null;
    public event Action? RetryWanted;
    public bool IsRetry(InputEventKey key) => CanRetry && Keys.Find(Combo.Of(key)) == Act.Support;

    /// <summary>A button or key can be let go while a menu lies over the battle or another window is in front, and then nobody tells. So nothing is held after it.</summary>
    internal void LetGo()
    {
        _leftDown = _rightDown = null;
        _formation = _formationEnd = _mineFrom = null;
        _dragging = _turning = _grabs = _bothDown = _swallow = false;
        DragBox = null;
        DropLine();
        if (_pendingStays) (Pending, _pendingStays) = (null, false);
    }

    /// <summary>Ctrl, or Command on a Mac.</summary>
    public static bool HoldsCtrl(InputEventWithModifiers input) => input.CtrlPressed || input.MetaPressed;

    private void Click(InputEventMouseButton button)
    {
        if (ClickReplay(button) || ClickBoon(button) || ClickBase(button) || ClickMines(button) || ClickAsk(button)) return;
        bool left = button.ButtonIndex == MouseButton.Left;
        if (button.Pressed)
        {
            _dragging = false;
            // Both buttons together: draw a formation line.
            if (left ? _rightDown != null : _leftDown != null)
            {
                _formation = Selected.Count > 0 ? GroundUnder(button.Position) : null;
                _formationEnd = _formation;
                _bothDown = true;
                DragBox = null;
                return;
            }
            // Waiting for a place: A, D, G, Ctrl or Alt and then a click of either button.
            if (left && Selected.Count > 0 && (Pending != null || HoldsCtrl(button) || button.AltPressed)) { OrderTo(button.Position, HoldsCtrl(button), button.AltPressed || button.ShiftPressed); _swallow = true; return; }
            if (left) { _leftDown = button.Position; if (button.DoubleClick && MouseWays.Doubles is not TwiceUse.Nothing and var twice) _swallow = SelectKindAt(button.Position, twice == TwiceUse.OnMap); }
            else { _rightDown = button.Position; if (MouseWays.LeftGives && Pending != null && !HoldsCtrl(button)) { EndMode(); _swallow = true; } }
            return;
        }
        if (_bothDown)
        {
            if (_formation is { } start && _formationEnd is { } end) OrderFormation(start, end, button.ShiftPressed || button.AltPressed);
            _formation = _formationEnd = null;
            _leftDown = _rightDown = null;
            _bothDown = false;
            _swallow = true;
            return;
        }
        if (_swallow) { _swallow = false; _leftDown = _rightDown = null; DragBox = null; return; }
        if (left && _leftDown != null)
        {
            if (_dragging && DragBox is { } box) SelectBox(box, button.ShiftPressed); else if (!MouseWays.LeftGives || !LeftOrder(button)) SelectAt(button.Position, button.ShiftPressed);
            _leftDown = null;
            DragBox = null;
        }
        else if (!left && _rightDown != null)
        {
            _rightDown = null;
            if (_dragging) { }
            else if (MouseWays.LeftGives && !HoldsCtrl(button)) SelectOnly(_ => false); // on a Mac Ctrl and a click come as a right-click
            else OrderTo(button.Position, HoldsCtrl(button), button.AltPressed || button.ShiftPressed);
        }
        _dragging = false;
    }

    /// <summary>The left button gives the orders: whether this click was one. Own units are chosen with it, unless one can go in, repair it or fetch gold there.</summary>
    private bool LeftOrder(InputEventMouseButton button)
    {
        if (Selected.Count == 0) return false;
        int own = UnitAt(button.Position, team => team == Side);
        bool later = button.AltPressed || button.ShiftPressed;
        if (own >= 0 && Now.Player[own] == Player) return !button.ShiftPressed && (Now.Within[own] >= 0 && OrderAtHouse(button.Position, -1, later) || Serve(button.Position, later)); // into the house where others are already
        // A building that sends nobody anywhere has no use for a place on the ground.
        if (!HasMovers && !Selected.Any(i => Match.World.Types[Now.Type[i]].Makes.Any(t => !Match.World.Types[t].IsBuilding))) return false;
        OrderTo(button.Position, false, later);
        return true;
    }

    /// <summary>Two fingers on a trackpad.</summary>
    private void Swipe(InputEventPanGesture swipe)
    {
        Vector2 way = swipe.Delta * MouseWays.SwipePace * (MouseWays.SwipeBack ? -1 : 1);
        if (MouseWays.Swipe == SwipeUse.Zoom) Zoom(Mathf.Exp(way.Y * 0.06f), swipe.Position); else Pan(way * 9);
    }

    /// <summary>An order that waits for its place stays as long as its key is held, and as long as others can follow behind it.</summary>
    private bool StaysPending() => Input.IsKeyPressed(Key.Shift) || Input.IsKeyPressed(Key.Alt) || PendingKeyHeld;
    private bool PendingKeyHeld => Pending switch { OrderKind.AttackMove => Keys.Holds(Act.AttackMove), OrderKind.Reverse => Keys.Holds(Act.ReverseMove), OrderKind.Move => Keys.Holds(Act.ForceMove), OrderKind.Patrol => Keys.Holds(Act.Patrol), OrderKind.Escort => Keys.Holds(Act.Escort), OrderKind.ForceFire => Keys.Holds(Act.ForceFire), _ => false };

    private void Drag(InputEventMouseMotion motion)
    {
        if (_turning) { _yaw -= motion.Relative.X * 0.006f; return; }
        if (_grabs) { Pan(-motion.Relative); return; }
        if (_bothDown) { _formationEnd = GroundUnder(motion.Position) ?? _formationEnd; return; }
        if (_rightDown is { } right)
        {
            // Rapid scroll starts once the mouse has clearly moved; a plain right-click stays an order.
            if (MouseWays.RightScrolls && (motion.Position - right).Length() > 10) _dragging = true;
        }
        else if (_leftDown is { } start)
        {
            if ((motion.Position - start).Length() > 8) _dragging = true;
            if (_dragging) DragBox = new Rect2(start, motion.Position - start).Abs();
        }
    }

    private void Press(InputEventKey key)
    {
        bool ctrl = key.CtrlPressed || key.MetaPressed;
        Key code = key.PhysicalKeycode;
        // Same type and all in view have a little longer: the first press takes those on the screen, the second all on the map.
        bool again = code == _lastKey && _time - _lastKeyTime < (Keys.Find(Combo.Of(key)) is Act.SameType or Act.InView ? 1 : 0.4);
        _lastKey = code;
        _lastKeyTime = _time;
        // While the key of a page of the build menu is held, the numbers choose from it.
        if (!Watching && Base != null && code is >= Key.Key0 and <= Key.Key9 && !ctrl && BuildMenu.IsHeld(OpenTab)) { BuildNumber((int)(code - Key.Key0), key.ShiftPressed); return; }
        if (!Watching && code is >= Key.Key1 and <= Key.Key9 && !ctrl && Keys.Holds(Act.Powers) && Now.Boons is { } powers) { PickPower(powers, code - Key.Key1); return; }
        if (!Watching && code is >= Key.Key0 and <= Key.Key9) { Group((int)(code - Key.Key0), ctrl, key.ShiftPressed, again); return; }
        if (Keys.Find(Combo.Of(key)) is { } act) Do(act, key.ShiftPressed, again);
        else if (ctrl && Keys.Find(new Combo(code)) is >= Act.View1 and <= Act.View4 and var view) SaveView(view - Act.View1);
    }

    public void SaveView(int number) { _bookmarks[number] = _focus; Say(T("View saved")); }

    /// <summary>Does what a key does. The buttons on the screen use it too.</summary>
    public void Do(Act act, bool later = false, bool again = false)
    {
        if (Watching && !WorksForWatchers(act)) return;
        switch (act)
        {
            case Act.Army: Choose(IsOfTheArmy); break;
            case Act.InView: SelectInView(everywhere: again); break;
            case Act.AllUnits: SelectInView(everywhere: true); break;
            case Act.SameType: SelectKinds(everywhere: again); break;
            case Act.SameTypeAll: SelectKinds(everywhere: true); break;
            case Act.NextType: CycleSubgroup(1); break;
            case Act.PreviousType: CycleSubgroup(-1); break;
            case Act.AttackMove: Await(OrderKind.AttackMove); break;
            case Act.ReverseMove: Await(OrderKind.Reverse); break;
            case Act.ForceMove: Await(OrderKind.Move); break;
            case Act.ForceFire: Await(OrderKind.ForceFire); break;
            case Act.Patrol: Await(OrderKind.Patrol); break;
            case Act.Escort: Await(OrderKind.Escort); break;
            case Act.LayMines: StartMines(); break;
            case Act.Stop: Pending = null; Give(OrderKind.None, -1, -1); break;
            case Act.Retreat: Give(OrderKind.Retreat, CellAt(HomePlace), -1, later); break;
            case Act.Scatter: if (ComeOut(later)) break; Give(OrderKind.Scatter, -1, -1, later); break;
            case Act.OwnAbility: ToggleAuto(); break;
            case Act.Ability when Placing >= 0: ToggleLegs(); break;
            case Act.Ability: UseAbility(later); break;
            case Act.AwaitTide: AwaitTide(); break;
            case Act.Guard: SetStance(Stance.Guard); break;
            case Act.Aggressive: SetStance(Stance.Aggressive); break;
            case Act.HoldGround: SetStance(Stance.HoldGround); break;
            case Act.HoldFire: SetStance(Stance.HoldFire); break;
            case Act.GoHome: ToggleCare(); break;
            case Act.Planning: TogglePlanning(); break;
            case Act.Freeze: Freeze(); break;
            case Act.Slower: ChangeSpeed(-1); break;
            case Act.Faster: ChangeSpeed(1); break;
            case Act.Base: LookAt(new Vector2(HomePlace.X, HomePlace.Z)); break;
            case Act.LastEvent: if (Replay == null) LookBack(); else LookAtMoment(); break;
            case Act.NextHauler: NextTruck(); break;
            case Act.TurnLeft: _yaw -= 0.26f; break;
            case Act.TurnRight: _yaw += 0.26f; break;
            case Act.ZoomIn: Zoom(0.8f); break;
            case Act.ZoomOut: Zoom(1.25f); break;
            case Act.ResetView: ResetCamera(); break;
            case Act.HealthBars: Settings.Set(Habit.HealthBars, !Settings.Has(Habit.HealthBars)); break;
            case Act.HideScreen: HudHidden = !HudHidden; break;
            case Act.Picture: SavePicture(); break;
            case Act.Photo: WantPhoto(); break;
            case Act.NextWave: CallWave(); break;
            case Act.QuickSave or Act.QuickLoad: SaveWanted?.Invoke(act); break;
            case >= Act.View1 and <= Act.View4: if (_bookmarks[act - Act.View1] is { } saved) LookAt(new Vector2(saved.X, saved.Z)); break;
            case Act.Structures: OpenPage(Tab.Structures); break;
            case Act.Support when CanRetry: RetryWanted?.Invoke(); break;
            case Act.Support: OpenPage(Tab.Defences); break;
            case Act.Infantry: OpenPage(Tab.Infantry); break;
            case Act.Vehicles: OpenPage(Tab.Vehicles); break;
            case Act.Aircraft: OpenPage(Tab.Aircraft); break;
            case Act.Ships: OpenPage(Tab.Ships); break;
            case Act.Power: AimStrike(); break;
            case Act.Powers: OpenPowers(); break;
            case Act.Sell: TakeTool(Tool.Sell); break;
            case Act.Repair: TakeTool(Tool.Repair); break;
            case Act.AskAllies: AskAlly(Everybody); break;
            case Act.Signs: WantSigns(); break;
            case Act.Draw: if (Pad.InUse) TakeChalk(); break; // on the keyboard it is held: see PlanPen.cs
            case Act.Wall: TakeTool(Tool.Wall); break;
        }
    }

    private void SavePicture()
    {
        string file = $"user://picture-{Time.GetDatetimeStringFromSystem().Replace(':', '-')}.png";
        using (Image picture = Hdr.Plain(GetViewport().GetTexture().GetImage())) picture.SavePng(file);
        Say(T("Picture saved"));
    }

    private void ReadPointer()
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        Pointer = GroundUnder(mouse);
        HoverUnit = PointerOnScreen ? -1 : UnitAt(mouse, null);
        HoverWall = PointerOnScreen ? -1 : WallUnder(mouse);
    }
}
