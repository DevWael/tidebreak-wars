using Godot;

namespace TidebreakWars.Game;

// The controller in the armoury: the sticks walk and look, the cross goes over the keys as in every menu. Whichever was used last is meant by A.
public sealed partial class PadHand
{
    private bool _strolls, _free;

    private void Stroll(float delta)
    {
        ArmouryScreen? hall = PadMenus.Depth(GetViewport()) <= 1 ? Lead?.Armoury : null;
        if (hall != null && !_strolls) _free = false;
        _strolls = hall != null;
        if (hall == null) { _free = false; return; }
        if (Pointing != Vector2.Zero || Viewing != Vector2.Zero) (_free, _byCross, _goal) = (true, true, null);
        hall.Stick(Pointing, Viewing, Math.Clamp(_axis[5], 0, 1) - Math.Clamp(_axis[4], 0, 1), _free, delta);
    }

    /// <returns>Whether the button meant the hall and not the keys on the screen.</returns>
    private bool Stroll(int button, bool down)
    {
        if (!_strolls || Lead?.Armoury is not { } hall || !down) return false;
        switch ((JoyButton)button)
        {
            case JoyButton.LeftShoulder: hall.Turn(-1); return true;
            case JoyButton.RightShoulder: hall.Turn(1); return true;
            case JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight: _free = false; return false;
            default: return _free && hall.Push((JoyButton)button);
        }
    }
}
