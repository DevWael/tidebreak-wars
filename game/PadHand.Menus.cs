using Godot;

namespace TidebreakWars.Game;

// The buttons in a menu: the cross goes from button to button, and the pointer goes along, so a menu notices no difference to a mouse.
public sealed partial class PadHand
{
    private bool _byCross = true;
    private int _look;            // so many pictures long a new screen may still be arranging itself
    private double _lookAt, _repeatAt;
    private float _wheel;
    private Control? _goal;       // where the cross went last, until a list has brought it into sight
    private List<PadMenus.Place> _places = [];
    private (string Screen, int Depth) _place;
    private Vector2 _pressed;     // where the last press was, to come back to it
    private bool _settles;        // a new screen, on which nobody has moved yet
    private Vector2? _old;        // the place to come back to, until the screen stands still
    private readonly Stack<((string, int) Place, Vector2 At)> _ways = [];

    private void Browse(int button, bool down)
    {
        // Whatever the buttons do in a match, in a menu A says yes and B goes back. Otherwise a change could lock somebody out.
        PadKey? key = button == (int)JoyButton.A ? PadKey.Choose : button == (int)JoyButton.B || button == (int)JoyButton.Start ? PadKey.Back : null;
        if (!down)
        {
            if (key == PadKey.Choose && _held.Contains(MouseButton.Left)) { Push(MouseButton.Left, false); _look = 4; }
            return;
        }
        _old = null;
        Renew();
        if (button is >= (int)JoyButton.DpadUp and <= (int)JoyButton.DpadRight) { _repeatAt = _clock + 0.4; Step(button); }
        else if (button is (int)JoyButton.LeftShoulder or (int)JoyButton.RightShoulder)
        {
            if (PadMenus.Page(_places, button == (int)JoyButton.LeftShoulder ? -1 : 1) is not { } page) return;
            Vector2 back = At;
            Move(page.GetGlobalRect().GetCenter());
            Click(MouseButton.Left);
            Move(_byCross ? page.GetGlobalRect().GetCenter() : back);
            _look = 4;
        }
        else if (key == PadKey.Back) { Key(Godot.Key.Escape); _look = 4; }
        else if (key == PadKey.Choose)
        {
            // Nothing is chosen yet, for example right after the controller was taken: then this shows where it begins.
            if (_byCross && PadMenus.Under(_places, At) == null) { Go(PadMenus.First(_places)); return; }
            _pressed = At;
            if (OnField) return;
            Push(MouseButton.Left, true);
        }
        else if (button == (int)JoyButton.X && !OnField) Click(MouseButton.Right); // what the texts say about the right button is true here too
    }

    /// <summary>On a field for a name. Nobody can type with a controller, and the right button would open a list there that catches the player.</summary>
    private bool OnField => GetViewport().GuiGetHoveredControl() is LineEdit;

    private void Step(int button)
    {
        Vector2I way = (JoyButton)button switch { JoyButton.DpadUp => Vector2I.Up, JoyButton.DpadDown => Vector2I.Down, JoyButton.DpadLeft => Vector2I.Left, _ => Vector2I.Right };
        bool was = _byCross;
        (_byCross, _settles) = (true, false);
        if (PadMenus.Under(_places, At) is not { } here) { Go(was || _place == default ? PadMenus.First(_places) : PadMenus.Near(_places, At)); return; }
        if (here.On is Slider slider && way.X != 0)
        {
            double step = Math.Max(slider.Step, (slider.MaxValue - slider.MinValue) / 20);
            slider.Value += step * way.X * (slider.IsLayoutRtl() ? -1 : 1);
            return;
        }
        Go(PadMenus.Next(_places, here.Box, here.On, way));
    }

    private void Go(PadMenus.Place? to)
    {
        if (to is not { } place) return;
        _goal = place.On;
        place.List?.EnsureControlVisible(place.On);
        _look = Math.Max(_look, 2);
        Move(place.On.GetGlobalRect().GetCenter().Clamp(Vector2.Zero, Edge));
    }

    /// <summary>The ring goes to a button because the player has opened or closed something that lies beside what he pressed.</summary>
    public static void Show(Control? on)
    {
        if (_one is not { _byCross: true } hand || !IsInstanceValid(hand) || on == null || !Pad.InUse || !on.IsVisibleInTree()) return;
        hand._goal = on;
        hand._look = 6;
    }

    /// <summary>Where the ring is on its way to.</summary>
    public static Control? Goal => _one is { } hand && IsInstanceValid(hand) ? hand._goal : null;

    private void Renew() { _places = PadMenus.Find(GetViewport()); _lookAt = _clock + 0.12; }

    private void Browse(float delta)
    {
        Pad.View = Vector2.Zero;
        for (int button = (int)JoyButton.DpadUp; button <= (int)JoyButton.DpadRight; button++)
            if (_down[button] && _clock > _repeatAt) { _repeatAt = _clock + 0.09; Renew(); Step(button); }
        Vector2 stick = _strolls ? Vector2.Zero : Pointing;
        if (stick != Vector2.Zero) { (_byCross, _goal) = (false, null); Steer(stick, delta, Ring != null ? 0.5f : 1); } else Steer(stick, delta, 1);
        if (!_strolls) Scroll(delta);
        if (_look > 0 || _clock > _lookAt || stick != Vector2.Zero) { Renew(); Arrive(); if (_look > 0) _look--; }
        if (_goal != null && (!IsInstanceValid(_goal) || !_goal.IsVisibleInTree() || _look == 0)) _goal = null;
        if (_goal != null && _goal.GetGlobalRect().GetCenter() is var middle && middle.DistanceTo(At) > 1) Move(middle.Clamp(Vector2.Zero, Edge));
        PadMenus.Place? under = PadMenus.Under(_places, At);
        Ring = !_free && under is { } place && IsInstanceValid(place.On) ? place.On.GetGlobalRect() : null;
    }

    /// <summary>A new screen: the ring stands where a person looks first. Back on the old one it stands where it was.</summary>
    private void Arrive()
    {
        (string, int) now = (Lead?.ScreenName ?? "", PadMenus.Depth(GetViewport()));
        if (now != _place)
        {
            bool back = _ways.Any(w => w.Place == now);
            while (back && _ways.Peek().Place != now) _ways.Pop();
            _old = back ? _ways.Pop().At : null;
            if (!back) _ways.Push((_place, _pressed));
            _place = now;
            _look = 5;
            _goal = null;
            _settles = true;
            if (_byCross) Go(PadMenus.First(_places));
        }
        // The lines of a list get their places one picture after it. Then the ring goes to the chosen one, unless the player was quicker.
        else if (_settles && _look > 0) { if (_byCross && _places.FirstOrDefault(p => p.On.HasMeta(PadMenus.Now)) is { On: not null } chosen && chosen.On != _goal) { _settles = false; Go(chosen); } }
        else if (_old is { } before)
        {
            // Only when everything on the old screen stands in its place again.
            if (_look > 1) return;
            _old = null;
            if (_byCross) Go(PadMenus.Under(_places, before) ?? PadMenus.Near(_places, before));
        }
        else if (_byCross && _goal == null && PadMenus.Under(_places, At) == null) Go(PadMenus.Near(_places, At)); // the page was made anew
    }

    /// <summary>The other stick turns the wheel of the mouse, for lists.</summary>
    private void Scroll(float delta)
    {
        float stick = Viewing.Y;
        _wheel = stick == 0 ? 0 : _wheel + stick * delta * 14;
        for (; Math.Abs(_wheel) >= 1; _wheel -= Math.Sign(_wheel))
        {
            MouseButton turn = _wheel > 0 ? MouseButton.WheelDown : MouseButton.WheelUp;
            Click(turn);
            _look = Math.Max(_look, 2);
        }
    }
}
