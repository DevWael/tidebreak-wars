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
    private bool _dragging, _turning, _bothDown, _swallow;
    private Key _lastKey;
    private double _lastKeyTime = -1;

    public override void _UnhandledInput(InputEvent input)
    {
        if (Paused || _done) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } button: Click(button); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } button:
                _turning = button.Pressed;
                if (button.Pressed && button.DoubleClick) ResetCamera();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }: Zoom(0.89f); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }: Zoom(1.12f); break;
            case InputEventMagnifyGesture pinch: Zoom(1 / pinch.Factor); break;
            case InputEventPanGesture swipe: Pan(swipe.Delta * 9); break;
            case InputEventMouseMotion motion: Drag(motion); break;
            case InputEventKey { Pressed: true, Echo: false } key: Press(key); break;
            case InputEventKey { Pressed: false, PhysicalKeycode: Key.Shift } when _pendingStays: Pending = null; _pendingStays = false; break;
        }
    }

    private void Click(InputEventMouseButton button)
    {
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
            if (left && Selected.Count > 0 && (Pending != null || button.CtrlPressed || button.AltPressed)) { OrderTo(button.Position, button.CtrlPressed, button.AltPressed || button.ShiftPressed); _swallow = true; return; }
            if (left) { _leftDown = button.Position; if (button.DoubleClick) { SelectKindAt(button.Position); _swallow = true; } }
            else _rightDown = button.Position;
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
            if (_dragging && DragBox is { } box) SelectBox(box, button.ShiftPressed); else SelectAt(button.Position, button.ShiftPressed);
            _leftDown = null;
            DragBox = null;
        }
        else if (!left && _rightDown != null)
        {
            _rightDown = null;
            if (!_dragging) OrderTo(button.Position, button.CtrlPressed, button.AltPressed || button.ShiftPressed);
        }
        _dragging = false;
    }

    private void Drag(InputEventMouseMotion motion)
    {
        if (_turning) { _yaw -= motion.Relative.X * 0.006f; return; }
        if (_bothDown) { _formationEnd = GroundUnder(motion.Position) ?? _formationEnd; return; }
        if (_rightDown is { } right)
        {
            // Rapid scroll starts once the mouse has clearly moved; a plain right-click stays an order.
            if ((motion.Position - right).Length() > 10) _dragging = true;
        }
        else if (_leftDown is { } start)
        {
            if ((motion.Position - start).Length() > 8) _dragging = true;
            if (_dragging) DragBox = new Rect2(start, motion.Position - start).Abs();
        }
    }

    private void Press(InputEventKey key)
    {
        bool ctrl = key.CtrlPressed || key.MetaPressed, alt = key.AltPressed;
        Key code = key.PhysicalKeycode;
        bool again = code == _lastKey && _time - _lastKeyTime < 0.4;
        _lastKey = code;
        _lastKeyTime = _time;
        if (code is >= Key.Key0 and <= Key.Key9) { Group((int)(code - Key.Key0), ctrl, key.ShiftPressed, again); return; }
        int bookmark = Array.IndexOf([Key.J, Key.K, Key.L, Key.Semicolon], code);
        if (bookmark >= 0 && !key.ShiftPressed)
        {
            if (ctrl) { _bookmarks[bookmark] = _focus; Say("Camera place saved"); } else if (_bookmarks[bookmark] is { } saved) _focus = saved;
            return;
        }
        if (alt && Array.IndexOf([Key.S, Key.A, Key.D, Key.F], code) is >= 0 and var stance)
        {
            Give(OrderKind.SetStance, stance, -1);
            if (Selected.Count > 0) Say(StanceText[stance]);
            return;
        }
        switch (code)
        {
            case Key.Q: Choose(i => true); break;
            case Key.W: SelectKinds(everywhere: again); break;
            case Key.Tab: CycleSubgroup(key.ShiftPressed ? -1 : 1); break;
            case Key.A: Await(OrderKind.AttackMove); break;
            case Key.D: Await(OrderKind.Reverse); break;
            case Key.G: Await(OrderKind.Move); break;
            case Key.S when !key.ShiftPressed: Give(OrderKind.None, -1, -1); break;
            case Key.B: Give(OrderKind.Retreat, -1, -1, key.ShiftPressed); break; // ours: back to safe ground
            case Key.X: Give(OrderKind.Scatter, -1, -1, key.ShiftPressed); break;
            case Key.F when ctrl: ToggleAuto(); break; // ours
            case Key.F: UseAbility(key.ShiftPressed); break;
            case Key.V when key.ShiftPressed: AwaitTide(); break; // ours
            case Key.P or Key.Pause: Freeze(); break;
            case Key.Comma: ChangeSpeed(-1); break;
            case Key.Period: ChangeSpeed(1); break;
            case Key.Z when ctrl: TogglePlanning(); break;
            case Key.H: LookAt(new Vector2(150, 135)); break;
            case Key.Space: LookBack(); break;
            case Key.Kp4 or Key.Bracketleft: _yaw -= 0.26f; break;
            case Key.Kp6 or Key.Bracketright: _yaw += 0.26f; break;
            case Key.Kp8 or Key.Equal: Zoom(0.8f); break;
            case Key.Kp2 or Key.Minus: Zoom(1.25f); break;
            case Key.Kp5 or Key.Backslash: ResetCamera(); break;
            case Key.End or Key.Backspace: HudHidden = !HudHidden; break;
            case Key.F12: SavePicture(); break;
            case Key.Z or Key.C or Key.E or Key.R or Key.T or Key.Y or Key.U or Key.I or Key.N: Say("That key is for base building, which comes in the next stage"); break;
        }
    }

    private void SavePicture()
    {
        string file = $"user://picture-{Time.GetDatetimeStringFromSystem().Replace(':', '-')}.png";
        GetViewport().GetTexture().GetImage().SavePng(file);
        Say("Picture saved to " + ProjectSettings.GlobalizePath(file));
    }

    private void ReadPointer()
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        Pointer = GroundUnder(mouse);
        HoverUnit = PointerOnScreen ? -1 : UnitAt(mouse, null);
    }
}
