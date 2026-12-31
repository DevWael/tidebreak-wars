using Godot;

namespace TidebreakWars.Game;

/// <summary>A place on the controller for one action: a button by what it does (0 to 15, a <see cref="PadKey"/>), or one that only some controllers have (from 16), pressed or held.</summary>
public readonly record struct PadSpot(int Place, bool Held)
{
    /// <summary>The first of the buttons that only some controllers have.</summary>
    public const int Rare = 16;
    public static int Places => Rare + Pad.Buttons - Pad.Touch;
}

// What the player gives to the buttons beyond their usual use. Every action of a match can have one button, pressed or held, and
// most have a place on the wheel too, which never goes away. So a button can be given away and nothing is lost.
public static partial class Pad
{
    /// <summary>What stands on free places at first.</summary>
    private static readonly (PadSpot Spot, Act Act)[] _usual = [(new((int)PadKey.Ability, true), Act.InView), (new(PadSpot.Rare, false), Act.AllUnits)];
    private static readonly Dictionary<PadSpot, Act> _own = _usual.ToDictionary(u => u.Spot, u => u.Act);

    /// <summary>What works as long as its button is held, now. <see cref="Keys.Holds"/> asks it.</summary>
    internal static readonly HashSet<Act> Holding = [];

    /// <summary>What a button does by itself, as an action with a key.</summary>
    private static Act? Natural(PadSpot spot) => (spot.Place, spot.Held) switch
    {
        ((int)PadKey.Ability, false) => Act.Ability, ((int)PadKey.Orders, false) => Act.Army, ((int)PadKey.Pause, false) => Act.Freeze, ((int)PadKey.Pause, true) => Act.TidePreview,
        ((int)PadKey.Base, false) => Act.Base, ((int)PadKey.LastEvent, false) => Act.LastEvent, ((int)PadKey.Nearer, false) => Act.ZoomIn, ((int)PadKey.Farther, false) => Act.ZoomOut,
        ((int)PadKey.Order, true) => Act.AttackMove, _ => null,
    };

    /// <summary>What the player has put there in place of its usual use.</summary>
    public static Act? Given(PadSpot spot) => _own.TryGetValue(spot, out Act act) ? act : null;

    /// <summary>Whether an action can stand there. To choose, to order, to go back, the menu and the two wheels stay: without them nothing else could be reached.</summary>
    public static bool CanTake(PadSpot spot) => spot.Place >= PadSpot.Rare || ((PadKey)spot.Place, spot.Held) switch
    {
        (PadKey.Choose or PadKey.Build, _) or (PadKey.Order or PadKey.Back or PadKey.Menu, false) or (PadKey.Orders, true) => false,
        (PadKey.Nearer or PadKey.Farther, true) => false, // they go near and far as long as they are pulled
        (>= PadKey.Group1, true) => false, // held it makes the group, and nothing else does. The tab of the group takes it
        _ => true,
    };

    /// <summary>Where an action is, or nothing: then it is on a wheel.</summary>
    public static PadSpot? SpotOf(Act act)
    {
        foreach ((PadSpot spot, Act own) in _own) if (own == act && (spot.Place != PadSpot.Rare || Kind == PadKind.PlayStation)) return spot; // the others have no touch field
        for (int place = 0; place < PadSpot.Rare; place++)
            foreach (bool held in (ReadOnlySpan<bool>)[false, true])
                if (new PadSpot(place, held) is var spot && Natural(spot) == act && !_own.ContainsKey(spot)) return spot;
        return null;
    }

    /// <summary>One of twelve ways, as on a clock.</summary>
    private static string Hour(int way) => ((char)(Arrows + 0x10 + way)).ToString();

    /// <summary>The sign of the button of a place.</summary>
    public static string SignOf(PadSpot spot) => SignOf(ButtonOf(spot.Place));
    public static int ButtonOf(int place) => place < PadSpot.Rare ? Get((PadKey)place) : Touch + place - PadSpot.Rare;
    /// <summary>The place of a button, or -1.</summary>
    public static int PlaceOf(int button) => button >= Touch ? PadSpot.Rare + button - Touch : Find(button) is { } key ? (int)key : -1;

    /// <summary>Where an action is, in signs: its button, or the wheel with the page and the way.</summary>
    public static string PlaceOf(Act act)
    {
        if (SpotOf(act) is { } spot) return spot.Held ? T($"Hold {SignOf(spot)}") : SignOf(spot);
        if (PadWheel.IsBuild(act)) return Sign(PadKey.Build);
        if (PadWheel.WayOf(act) is >= 0 and var way) return Sign(PadKey.Orders) + Arrow(way);
        return PadWheel.IsOrder(act) || act == Act.Signs ? Sign(PadKey.Orders) : "";
    }

    /// <summary>The same for the settings, where the page of the wheel is told too.</summary>
    public static string PlaceIn(Act act)
    {
        if (SpotOf(act) != null || !PadWheel.IsOrder(act)) return act is >= Act.ScrollLeft and <= Act.ScrollDown && SpotOf(act) == null ? SwapSticks ? LeftStick : RightStick : PlaceOf(act);
        (int page, int slot) = PadWheel.Find(PadWheel.IndexOf(act));
        return $"{Sign(PadKey.Orders)} {page + 1} {(PadWheel.Sheets[page].Size > 8 ? Hour(slot) : Arrow(slot))}";
    }

    /// <summary>What a button does held when the player has put nothing there. One of the groups makes its group, also when a tap on it does something else.</summary>
    private static string HeldNow(PadKey key) => key >= PadKey.Group1 ? Given(new((int)key, false)) is { } tap && !PadHand.Lasts(tap) ? TapOf(key) : "" : HeldOf(key);

    /// <summary>What a place does now, in words. Empty: nothing.</summary>
    public static string UseOf(PadSpot spot) => !spot.Held || Given(spot) != null ? UsedAs(spot) : spot.Place >= PadSpot.Rare ? "" : HeldNow((PadKey)spot.Place);
    private static string UsedAs(PadSpot spot) => (Given(spot) ?? Natural(spot)) is { } act ? PadWheel.NameOf(act) : spot.Place >= PadSpot.Rare ? "" : spot.Held ? HeldOf((PadKey)spot.Place) : TapOf((PadKey)spot.Place);

    /// <summary>Gives an action this button. It leaves the one that it had. Returns the action that stood there and has to go, if there was one.</summary>
    public static Act? Give(Act act, PadSpot spot)
    {
        if (!CanTake(spot)) return null;
        Act? before = Given(spot) ?? Natural(spot);
        foreach (PadSpot old in _own.Where(o => o.Value == act).Select(o => o.Key).ToArray()) _own.Remove(old);
        _own.Remove(spot);
        if (Natural(spot) != act) _own[spot] = act;
        Tidy();
        Settings.Save();
        return before == act ? null : before;
    }

    /// <summary>Takes away the button that the player has given to an action.</summary>
    public static void Take(Act act)
    {
        foreach (PadSpot old in _own.Where(o => o.Value == act).Select(o => o.Key).ToArray()) _own.Remove(old);
        Tidy();
        Settings.Save();
    }

    /// <summary>Whether the player has given it a button, so that it can be taken away.</summary>
    public static bool HasOwn(Act act) => _own.ContainsValue(act);

    private static void Tidy() { foreach (PadSpot spot in _own.Keys.Where(s => !CanTake(s)).ToArray()) _own.Remove(spot); }

    private static bool OwnStandard => _own.Count == _usual.Length && _usual.All(u => Given(u.Spot) == u.Act);
    public static bool DeedsStandard => OwnStandard && PadWheel.AllStandard;
    /// <summary>Whether an action is where it was at first.</summary>
    public static bool IsStandard(Act act) => PadWheel.IsStandard(act) && _own.Where(o => o.Value == act).Select(o => o.Key).SequenceEqual(_usual.Where(u => u.Act == act).Select(u => u.Spot));

    /// <summary>The page All actions.</summary>
    public static void ResetDeeds()
    {
        _own.Clear();
        foreach ((PadSpot spot, Act act) in _usual) _own[spot] = act;
        PadWheel.Reset();
        Settings.Save();
    }

    private static void WriteDeeds(ConfigFile file)
    {
        // By name, so that a later version with more actions still understands it.
        if (!OwnStandard) file.SetValue(Part, "actions", string.Join(' ', _own.Select(o => $"{o.Value}:{o.Key.Place}{(o.Key.Held ? "h" : "")}")));
        if (!PadWheel.AllStandard) file.SetValue(Part, "wheel", PadWheel.Saved);
    }

    private static void ReadDeeds(ConfigFile file)
    {
        _own.Clear();
        PadWheel.Reset();
        PadWheel.Read(file.GetValue(Part, "wheel", "").AsString());
        if (!file.HasSectionKey(Part, "actions")) { foreach ((PadSpot spot, Act act) in _usual) _own[spot] = act; return; }
        foreach (string line in file.GetValue(Part, "actions", "").AsString().Split(' '))
            if (line.Split(':') is [var name, var where] && Enum.TryParse(name, out Act act) && Enum.IsDefined(act) && int.TryParse(where.TrimEnd('h'), out int place) && place >= 0 && place < PadSpot.Places && !_own.ContainsValue(act)) _own[new(place, where.EndsWith('h'))] = act;
        Tidy();
    }
}
