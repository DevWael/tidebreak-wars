using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Powers of a commander in the hands of the player: one click on a picture, one on the place. What they look like is in BoonView.cs.
public partial class Battle
{
    /// <summary>The power for which the player chooses a place now, or null.</summary>
    public BoonKind? BoonAim { get; private set; }
    private BoonView _boonView = null!;
    private Spot _boonSpot = null!, _boonBad = null!;
    private Vector3 _heldFrom;      // where the player looked when the sea was held: the light starts there
    private float _seaHeld;            // how much of it is seen, from 0 to 1

    private void SetUpBoons()
    {
        AddChild(_boonView = new BoonView(_terrain, _effects, _sounds));
        AddChild(_boonSpot = new Spot(_terrain, Spot.Kind.Target, Look.Gold));
        AddChild(_boonBad = new Spot(_terrain, Spot.Kind.Target, Look.Danger));
    }

    /// <summary>One click takes a power for the rest of the match.</summary>
    public void ChooseBoon(BoonKind kind)
    {
        if (Watching || Now.Boons?.Offers.Contains(kind) != true) return;
        _orders.Add(new Command(Player, OrderKind.ChooseBoon, -1, -1, [], Type: (int)kind));
        Count();
        _sounds.Play("taken");
    }

    /// <summary>A click on the picture of a power: now it wants a place. The one without a place works at once.</summary>
    public void TakeBoon(BoonKind kind)
    {
        if (Watching || Now.Boons is not { } own || Array.FindIndex(own.Own, o => o.Kind == kind) is not (>= 0 and var n)) return;
        if (BoonAim == kind) { DropBoon(); return; }
        if (own.Own[n].Lack is not BoonLack.None and var lack) { _sounds.Play("deny"); Say(WordsFor(lack)); return; }
        StopPlacing();
        StopAiming();
        DropLine();
        (Tool, Pending, BoonAim) = (Tool.None, null, null);
        _sounds.Play("select");
        if (Boon.Of(kind).Radius == 0) Send(kind, 0); else BoonAim = kind;
    }

    public void DropBoon() => BoonAim = null;

    /// <summary>The column with all powers is open. It stays as the player left it.</summary>
    public bool PowersOpen { get; private set; }

    public void OpenPowers()
    {
        if (Now.Boons == null) { _sounds.Play("deny"); return; }
        PowersOpen = !PowersOpen;
        _sounds.Play("click");
    }

    /// <summary>A number while the key of the powers is held: the pictures from the top.</summary>
    private void PickPower(BoonsView own, long place)
    {
        BoonKind[] all = own.InOrder;
        if (place >= all.Length) return;
        if (own.Offers.Contains(all[place])) ChooseBoon(all[place]); else TakeBoon(all[place]);
    }

    /// <summary>Why it does not work. In the words of a refused order.</summary>
    public static string WordsFor(BoonLack lack) => lack switch
    {
        BoonLack.Points => T("Not enough points"), BoonLack.Rests => T("Not ready yet"), BoonLack.SeaHeld => T("The sea was held a moment ago"), BoonLack.Unknown => T("Unknown ground"),
        BoonLack.Wet => T("They need dry, open ground"), BoonLack.OffMap => T("Outside the map"), BoonLack.Full => T("No room for more units"), _ => "",
    };

    private void Send(BoonKind kind, int cell)
    {
        _orders.Add(new Command(Player, OrderKind.UseBoon, cell, -1, [], Type: (int)kind));
        Count();
        _sounds.Play("order");
        BoonAim = null;
    }

    /// <summary>The left button uses the power, the right one puts it away.</summary>
    private bool ClickBoon(InputEventMouseButton button)
    {
        if (BoonAim is not { } kind) return false;
        if (!button.Pressed) { _swallow = false; return true; }
        _swallow = true; // letting go of the button is no click of its own
        if (button.ButtonIndex == MouseButton.Right) { DropBoon(); return true; }
        if (GroundUnder(button.Position) is { } place) UseBoon(kind, place);
        return true;
    }

    /// <summary>A press on the small map uses the power in the hand there, as one on the ground does. It only moved the view (docs/second-stranger.md).</summary>
    public bool UseBoonOnMap(Vector3 place)
    {
        if (BoonAim is not { } kind) return false;
        UseBoon(kind, place);
        return true;
    }

    private void UseBoon(BoonKind kind, Vector3 place)
    {
        _step.Wait(); // a tick of the rules takes a moment, and they must not change what is asked here
        // What the rules said in the last tick. They look again when the order comes.
        if (Match.WhyNotBoon(Player, kind, CellAt(place)) is not BoonLack.None and var lack) { _sounds.Play("deny"); Say(WordsFor(lack)); return; }
        Send(kind, CellAt(place));
    }

    /// <summary>The circle under the mouse. Whatever else the player takes into his hand puts the power away.</summary>
    private void FindBoon()
    {
        if (BoonAim != null && (Placing >= 0 || Tool != Tool.None || Aiming >= 0 || Pending != null || Asking != Nobody || Watching || Now.Boons?.Own.Any(o => o.Kind == BoonAim && o.Lack == BoonLack.None) != true)) BoonAim = null;
        BoonProblem = BoonLack.None;
        if (BoonAim is not { } kind || PointerOnScreen || Pointer is not { } place) { _boonSpot.Hide(); _boonBad.Hide(); return; }
        if (_step.IsCompleted) _boonLack = Match.WhyNotBoon(Player, kind, CellAt(place)); // never while the rules work
        BoonProblem = _boonLack;
        bool fine = BoonProblem == BoonLack.None;
        (fine ? _boonBad : _boonSpot).Hide();
        (fine ? _boonSpot : _boonBad).Show(place, 2, Boon.Of(kind).Radius / 1000f, WaterLevel, 0.9f, (float)_time * 0.5f);
    }

    /// <summary>Why it does not work at the mouse.</summary>
    public BoonLack BoonProblem { get; private set; }
    private BoonLack _boonLack;

    /// <summary>All powers at work, and the sea while somebody holds it.</summary>
    private void DrawBoons(float level, float delta)
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1) - 1;
        _boonView.Draw(Now, blend, level, Camera, delta);
        foreach (UsedBoonView used in _boonView.Fresh)
            if (used.Kind == BoonKind.Hold) { _heldFrom = _focus; _sounds.Play("freeze"); _sounds.Play("gates"); }
        int left = Tides.HoldLeft(Now.Tick);
        float age = left > 0 ? Boon.Of(BoonKind.Hold).Lasts - left + blend : 0;
        _seaHeld = Mathf.MoveToward(_seaHeld, left > 0 ? 1 : 0, delta / (left > 0 ? 0.6f : 1.4f));
        _terrain.Hold(_seaHeld, _heldFrom, left > 0 ? age / Tide.TicksPerSecond * 190 : 10_000);
    }
}
