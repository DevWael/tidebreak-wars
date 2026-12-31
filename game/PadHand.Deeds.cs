namespace TidebreakWars.Game;

// What the player has given to the buttons himself: see Pad.Deeds.cs. A button with something of his own when it is held does its
// usual thing when it is let go, and not before: only then the game knows that it was no holding.
public sealed partial class PadHand
{
    private const double ForDeed = 0.35;
    private readonly double[] _deedAt = [.. Enumerable.Repeat(-1.0, PadSpot.Places)];
    private readonly Act?[] _runs = new Act?[PadSpot.Places]; // what works as long as this button is held
    private Act? _didAct;
    private double _didAt = -10;
    private bool _shows; // what the sea floods next, switched on with the wheel

    /// <summary>These work as long as something is held.</summary>
    internal static bool Lasts(Act act) => act is >= Act.ScrollLeft and <= Act.ZoomOut or Act.TidePreview or Act.Signs;

    /// <summary>Does what a key does. Twice soon after each other means the same as with the key.</summary>
    internal static void Do(Battle battle, Act act, bool later = false)
    {
        PadHand hand = Own;
        if (act == Act.TidePreview) { hand._shows = !hand._shows; return; }
        if (act is >= Act.ScrollLeft and <= Act.ScrollDown) { battle.StepView(act switch { Act.ScrollLeft => Godot.Vector2.Left, Act.ScrollRight => Godot.Vector2.Right, Act.ScrollUp => Godot.Vector2.Up, _ => Godot.Vector2.Down }); return; }
        bool again = hand._didAct == act && hand._clock - hand._didAt < (act is Act.InView or Act.SameType ? 1.2 : 0.5);
        (hand._didAct, hand._didAt) = (act, hand._clock);
        battle.Do(act, later, again);
    }

    /// <summary>One tap on a button that does something else when it is held.</summary>
    private void Tapped(Battle battle, PadKey key, Act usual) => Do(battle, Pad.Given(new((int)key, false)) ?? usual, Adds());

    /// <summary>Tells whether the press was for something that the player has put there.</summary>
    private bool Deed(Battle battle, int place, bool down)
    {
        Act? tap = Pad.Given(new(place, false)), held = Pad.Given(new(place, true));
        // These ask by themselves what a tap does, because holding them means something of their own.
        if (tap == null && held == null || held == null && place < PadSpot.Rare && ((PadKey)place is PadKey.Orders or PadKey.Pause or PadKey.LastEvent || place >= (int)PadKey.Group1 && !Lasts(tap!.Value))) return place >= PadSpot.Rare;
        if (down)
        {
            if (held != null) _deedAt[place] = _clock; else Begin(battle, place, tap!.Value);
            return true;
        }
        bool waited = _deedAt[place] >= 0;
        _deedAt[place] = -1;
        EndDeed(place);
        if (!waited) return true;
        if (tap is { } act) Do(battle, act, Adds());
        else if (place < PadSpot.Rare) { Fight(battle, (PadKey)place, true); Fight(battle, (PadKey)place, false); }
        return true;
    }

    private void Begin(Battle battle, int place, Act act)
    {
        if (!Lasts(act)) { Do(battle, act, Adds()); return; }
        _runs[place] = act;
        Pad.Holding.Add(act);
        if (act is not (Act.TidePreview or >= Act.ScrollLeft and <= Act.ScrollDown)) battle.Do(act);
    }

    private void EndDeed(int place)
    {
        _deedAt[place] = -1;
        if (_runs[place] is not { } act) return;
        _runs[place] = null;
        if (!_runs.Contains(act)) Pad.Holding.Remove(act);
    }

    private void LetGoOfDeeds()
    {
        Array.Fill(_deedAt, -1);
        Array.Clear(_runs);
        Pad.Holding.Clear();
        _shows = false;
    }

    /// <summary>Every picture: what has been held long enough begins.</summary>
    private void HoldDeeds(Battle battle)
    {
        for (int place = 0; place < _deedAt.Length; place++)
        {
            if (_deedAt[place] < 0 || _clock - _deedAt[place] < ForDeed) continue;
            _deedAt[place] = -1;
            if (Pad.Given(new(place, true)) is { } act) { Begin(battle, place, act); Shake(0.3f, 0, 0.06f); }
        }
    }
}
