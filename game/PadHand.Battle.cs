using Godot;

namespace TidebreakWars.Game;

// The buttons in a match.
public sealed partial class PadHand
{
    // Longer than this is no tap any more.
    private const double ForCircle = 0.24, ForAttack = 0.35, ForWheel = 0.22, ForGroup = 0.5, ForTide = 0.3, Twice = 0.45;

    /// <summary>How soon a second tap has to follow. A slow computer draws few pictures, and then it waits a little longer.</summary>
    private double Soon => Math.Max(Twice, 7 * GetProcessDeltaTime());

    private double _choosing = -1, _ordering = -1, _pauseAt = -1, _viewAt = -1, _shoulderAt, _groupAt, _tapAt = -10, _groupTapAt = -10;
    private bool _later, _spent, _picked, _tide, _turned, _calm;
    private int _taps, _group = -1, _lastGroup = -1, _stuck = -1;
    private Vector2 _tapPlace;
    private PadKey? _shoulder;
    private readonly HashSet<int> _painted = [];

    private bool OnMap => Lead?.Hud?.MapBox.HasPoint(At) == true;

    private void Fight(int button, bool down)
    {
        if (Battle is not { } battle || Pad.PlaceOf(button) is not (>= 0 and var place)) return;
        if (Wheel != null && (place >= PadSpot.Rare || TurnWheel(button, (PadKey)place, down))) { if (!down) EndDeed(place); return; }
        if (Deed(battle, place, down)) return;
        Fight(battle, (PadKey)place, down);
    }

    /// <summary>What a button does by itself.</summary>
    private void Fight(Battle battle, PadKey key, bool down)
    {
        switch (key)
        {
            case PadKey.Choose when down:
                _later = Adds();
                if (battle.AwaitsClick || battle.PointerOnScreen) { Snap(battle, false); Push(MouseButton.Left, true, _later); }
                else if (battle.Replay == null) _choosing = _clock;
                break;
            case PadKey.Choose:
                if (_held.Contains(MouseButton.Left)) Push(MouseButton.Left, false, _later);
                else if (Circle != null) battle.SelectCircle(_painted, _later);
                else if (_choosing >= 0) Tap(battle);
                (_choosing, Circle) = (-1, null);
                break;
            case PadKey.Order when down:
                _later = Adds();
                if (battle.AwaitsClick && battle.Pending == null || battle.PointerOnScreen && !OnMap) Push(MouseButton.Right, true, _later); else _ordering = _clock;
                break;
            case PadKey.Order:
                if (_held.Contains(MouseButton.Right)) Push(MouseButton.Right, false, _later);
                else if (_ordering >= 0) { Snap(battle, true); Click(MouseButton.Right, _later); }
                _ordering = -1;
                break;
            case PadKey.Ability when down: battle.Do(Act.Ability, Adds()); break;
            case PadKey.Back when down: (_choosing, _ordering, Circle) = (-1, -1, null); battle.StepBack(); break;
            case PadKey.Menu when down: battle.EndModes(); Key(Godot.Key.Escape); break;
            case PadKey.Pause: Hold(ref _pauseAt, down, ForTide, () => Tapped(battle, key, Act.Freeze)); if (!down) _tide = false; break;
            case PadKey.Base when down: battle.Do(Act.Base); break;
            case PadKey.LastEvent: Hold(ref _viewAt, down, 0.5, () => { if (!_turned) Tapped(battle, key, Act.LastEvent); }); _turned = false; break;
            case PadKey.Orders or PadKey.Build: Shoulder(battle, key, down); break;
            case >= PadKey.Group1 when down: (_group, _groupAt, _later) = (key - PadKey.Group1 + 1, _clock, Adds()); break;
            case >= PadKey.Group1 when _group == key - PadKey.Group1 + 1:
                if (Pad.Given(new((int)key, false)) is { } own) Do(battle, own, _later);
                else battle.PressGroup(_group, _later, _lastGroup == _group && _clock - _groupTapAt < Soon);
                (_lastGroup, _groupTapAt, _group) = (_group, _clock, -1);
                break;
        }
    }

    /// <summary>With the button of the orders held, a press adds: a unit to the others, an order behind the others.</summary>
    private bool Adds()
    {
        if (_shoulder != PadKey.Orders) return false;
        (_spent, Wheel) = (true, null);
        return true;
    }

    private void Hold(ref double since, bool down, double most, Action tap)
    {
        if (down) { since = _clock; return; }
        if (since >= 0 && _clock - since < most) tap();
        since = -1;
    }

    /// <summary>One tap takes a unit, two all of its kind on the screen, three all on the map.</summary>
    private void Tap(Battle battle)
    {
        Snap(battle, false);
        _taps = _clock - _tapAt < Soon && _tapPlace.DistanceTo(At) < 40 ? _taps + 1 : 1;
        (_tapAt, _tapPlace) = (_clock, At);
        if (_taps < 3 || _later) Click(MouseButton.Left, _later, _taps == 2 && !_later);
        else { battle.SelectKindEverywhere(); _taps = 0; }
    }

    /// <summary>A press close beside a unit means the unit: an enemy for an order, an own one to choose.</summary>
    private void Snap(Battle battle, bool enemy)
    {
        if (battle.PointerOnScreen || battle.AwaitsClick || battle.HoverUnit >= 0 || battle.Nearest(At, 34) is not { Unit: >= 0 and var unit, Place: var place } || battle.IsEnemy(unit) != enemy) return;
        Move(place.Clamp(Vector2.Zero, Edge));
    }

    private void Shoulder(Battle battle, PadKey key, bool down)
    {
        if (down) { if (_shoulder == null) (_shoulder, _shoulderAt, _spent, _picked) = (key, _clock, false, false); return; }
        if (_shoulder != key) return;
        _shoulder = null;
        if (_spent) { if (battle.Pending != null && _picked == false) battle.EndModes(); return; }
        if (_clock - _shoulderAt > ForWheel + 0.25) return; // held to add something, and then not used
        if (key == PadKey.Orders) Tapped(battle, key, Act.Army); else battle.PlaceReady();
    }

    /// <summary>The buttons while a wheel is open. Tells whether the press was for the wheel.</summary>
    private bool TurnWheel(int button, PadKey key, bool down)
    {
        PadWheel wheel = Wheel!;
        if (!down)
        {
            if (key != _shoulder) return key >= PadKey.Group1;
            if (!_picked) wheel.Choose();
            (Wheel, _shoulder) = (null, null);
            return true;
        }
        if (button is (int)JoyButton.DpadLeft or (int)JoyButton.DpadRight) { wheel.Turn(button == (int)JoyButton.DpadLeft ? -1 : 1); return true; }
        if (key is PadKey.Back or PadKey.Menu) { (Wheel, _spent, _picked) = (null, true, true); return true; }
        if (key == PadKey.Choose && wheel.At >= 0) { _picked = true; if (!wheel.Choose()) (Wheel, _spent) = (null, true); return true; }
        if (key == PadKey.Order && wheel.TakesBack) { if (wheel.At >= 0) { wheel.Cancel(); _picked = true; } return true; }
        return key is not (PadKey.Choose or PadKey.Order) || wheel.Builds;
    }

    private void Fight(float delta)
    {
        if (Battle is not { } battle) return;
        if (_shoulder is { } shoulder && Wheel == null && !_spent && _clock - _shoulderAt > ForWheel && (shoulder == PadKey.Build || Pointing == Vector2.Zero))
        {
            _calm = false;
            Wheel = new PadWheel(battle, shoulder == PadKey.Build);
            Wheel.Open();
            if (Wheel.Pages == 0) { (Wheel, _spent) = (null, true); battle.Do(Act.Structures); } // it says why there is nothing
        }
        if (Wheel is { } wheel)
        {
            Vector2 left = new(_axis[0], _axis[1]), right = new(_axis[2], _axis[3]);
            wheel.Fill();
            // A stick that was pushed already was meant for the pointer or the view, until it has been in its middle.
            _calm |= left.Length() < 0.35f && right.Length() < 0.35f;
            if (_calm) wheel.Point(left.Length() > right.Length() ? left : right);
            (Pad.View, Pad.Pushes) = (Vector2.Zero, false);
            return;
        }
        HoldDeeds(battle);
        if (_pauseAt >= 0 && _clock - _pauseAt > ForTide) _tide = true;
        if (_group >= 0 && _clock - _groupAt > ForGroup) { battle.MakeGroup(_group, _later); _group = -1; Shake(0.3f, 0, 0.06f); }
        if (_ordering >= 0 && _clock - _ordering > ForAttack && battle.HasMovers)
        {
            _ordering = -1;
            if (battle.Pending == null) battle.Do(Act.AttackMove);
            Click(MouseButton.Right, _later);
            Shake(0.3f, 0, 0.06f);
        }
        Look(battle, delta);
        Vector2 stick = Pointing;
        Steer(stick, delta, Slow(battle, stick));
        Follow(battle, stick);
        if (_choosing >= 0 && _clock - _choosing > ForCircle)
        {
            if (Circle == null) _painted.Clear();
            Circle = (At, Math.Min(420, 50 + (float)(_clock - _choosing - ForCircle) * 420));
            battle.AddWithin(_painted, At, Circle.Value.Radius);
        }
    }

    /// <summary>The view: the other stick moves it, with the stick pressed it turns, and the triggers go near and far.</summary>
    private void Look(Battle battle, float delta)
    {
        Vector2 stick = Viewing;
        float near = Force(PadKey.Nearer) - Force(PadKey.Farther);
        if (_viewAt >= 0)
        {
            Pad.View = Vector2.Zero;
            if (stick == Vector2.Zero) return;
            _turned = true;
            battle.TurnView(stick.X * 2 * Pad.Pace(1) * delta);
            near -= stick.Y;
        }
        else Pad.View = stick * 1.2f * Pad.Pace(1) / Settings.ScrollSpeed;
        if (near != 0) battle.Zoom(Mathf.Exp(-near * 1.5f * Pad.Pace(1) * delta / Settings.ZoomSpeed), At);
    }

    /// <summary>How far a trigger is pulled. Another button is pulled or not.</summary>
    private float Force(PadKey key) => Pad.Given(new((int)key, false)) != null ? 0 : Pad.Get(key) is var button && button >= Pad.LeftTrigger ? _axis[4 + button - Pad.LeftTrigger] is var pull && pull > 0.12f ? pull : 0 : _down[button] ? 1 : 0;

    private float Slow(Battle battle, Vector2 stick)
    {
        if (stick == Vector2.Zero) return 1;
        if (battle.PointerOnScreen) return OnMap ? 0.55f : Lead!.Hud!.TipShown != null ? 0.6f : 0.85f;
        const float reach = 75;
        if (battle.Nearest(At, reach) is { Unit: >= 0 and var unit, Distance: var far })
        {
            // Own units matter less while others wait for an order.
            float least = battle.IsEnemy(unit) || battle.Selected.Count == 0 ? 0.36f : 0.7f;
            return Mathf.Lerp(least, 1, Mathf.SmoothStep(reach * 0.3f, reach, far));
        }
        return battle.HoverUnit >= 0 ? 0.75f : 1;
    }

    /// <summary>With the stick at rest the pointer stays on the unit it stands on, also when that drives away.</summary>
    private void Follow(Battle battle, Vector2 stick)
    {
        if (stick != Vector2.Zero || Pad.View != Vector2.Zero || _turned || battle.PointerOnScreen || battle.AwaitsClick || Circle != null) { _stuck = -1; return; }
        if (_stuck < 0)
        {
            if (battle.HoverUnit is >= 0 and var unit && battle.Now.Kind[unit] != Rules.Mover.Fixed && (battle.IsEnemy(unit) || battle.Selected.Count == 0)) _stuck = unit; else return;
        }
        if (!battle.Now.Alive[_stuck] || battle.PlaceOf(_stuck) + Vector3.Up * 1.5f is var place && battle.Camera.IsPositionBehind(place)) { _stuck = -1; return; }
        Vector2 to = battle.Camera.UnprojectPosition(place);
        if (to.DistanceTo(At) > 90 || !new Rect2(20, 20, Edge - new Vector2(40, 40)).HasPoint(to)) { _stuck = -1; return; }
        if (to.DistanceTo(At) > 0.5f) Move(At.Lerp(to, 0.35f));
    }
}
