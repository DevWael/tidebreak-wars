using Godot;

namespace TidebreakWars.Game;

/// <summary>Everything a key can do. The order is the order in the settings.</summary>
public enum Act
{
    // Select
    Army, SameType, NextType, PreviousType,
    // Orders
    AttackMove, ReverseMove, ForceMove, Stop, Scatter, Ability, OwnAbility, Retreat, AwaitTide, Planning,
    // Stances
    Aggressive, Guard, HoldGround, HoldFire,
    // Match
    Freeze, Slower, Faster, TidePreview, HealthBars, HideScreen, Picture,
    // View
    ScrollLeft, ScrollRight, ScrollUp, ScrollDown, TurnLeft, TurnRight, ZoomIn, ZoomOut, ResetView, Base, LastEvent, View1, View2, View3, View4,
    // Base
    Structures, Support, Infantry, Vehicles, Aircraft, Ships, Sell, Repair, NextHauler, Power,
}

/// <summary>A key with the keys that are held with it. On a Mac, Command counts as Ctrl.</summary>
public readonly record struct Combo(Key Code, bool Ctrl = false, bool Alt = false, bool Shift = false)
{
    public static implicit operator Combo(Key code) => new(code);

    public static Combo Of(InputEventKey key) => new(key.PhysicalKeycode, key.CtrlPressed || key.MetaPressed, key.AltPressed, key.ShiftPressed);

    /// <summary>As it is written on the keyboard of the player.</summary>
    public override string ToString() => Code == Key.None ? "none" : (Ctrl ? "Ctrl + " : "") + (Alt ? OS.GetName() == "macOS" ? "Option + " : "Alt + " : "") + (Shift ? "Shift + " : "") + Name(Code);

    private static string Name(Key code)
    {
        // The same place on another keyboard can carry another letter.
        Key label = DisplayServer.GetName() == "headless" ? code : DisplayServer.KeyboardGetKeycodeFromPhysical(code);
        if (label is < Key.Space or > Key.Asciitilde) label = code; // only letters and signs move about
        return label switch
        {
            Key.Semicolon => ";", Key.Comma => ",", Key.Period => ".", Key.Bracketleft => "[", Key.Bracketright => "]", Key.Backslash => "\\", Key.Equal => "=", Key.Minus => "-", Key.Apostrophe => "'", Key.Slash => "/", Key.Quoteleft => "`",
            >= Key.Kp0 and <= Key.Kp9 => $"Keypad {label - Key.Kp0}", _ => OS.GetKeycodeString(label),
        };
    }

    public string Saved => (Ctrl ? "Ctrl+" : "") + (Alt ? "Alt+" : "") + (Shift ? "Shift+" : "") + Code;

    public static bool Read(string text, out Combo combo)
    {
        combo = default;
        string[] parts = text.Split('+');
        if (!Enum.TryParse(parts[^1], out Key code)) return false;
        combo = new Combo(code, parts.Contains("Ctrl"), parts.Contains("Alt"), parts.Contains("Shift"));
        return true;
    }
}

/// <summary>
/// Which key does what. The standard set is that of Red Alert 3, from its manual; what it leaves free is used for our own
/// actions. The player can change every key. Changes are kept in settings.cfg with the other settings.
/// </summary>
public static class Keys
{
    public sealed record Info(string Name, Combo First, Combo Second, string Note = "");

    public static readonly (string Name, Act First)[] Parts =
        [("Select", Act.Army), ("Orders", Act.AttackMove), ("Stances", Act.Aggressive), ("Match", Act.Freeze), ("View", Act.ScrollLeft), ("Base", Act.Structures)];

    private static readonly Dictionary<Act, Info> _info = new()
    {
        [Act.Army] = new("The whole army", Key.Q, default),
        [Act.SameType] = new("Same type on screen, twice for all", Key.W, default),
        [Act.NextType] = new("Next unit type", Key.Tab, default),
        [Act.PreviousType] = new("Previous unit type", new(Key.Tab, Shift: true), default),
        [Act.AttackMove] = new("Attack-move", Key.A, default, "Then click a place"),
        [Act.ReverseMove] = new("Reverse", Key.D, default, "Then click a place. The front stays towards the enemy"),
        [Act.ForceMove] = new("Force move", Key.G, default, "Then click a place"),
        [Act.Stop] = new("Stop", Key.S, default),
        [Act.Scatter] = new("Scatter", Key.X, new(Key.X, Ctrl: true)),
        [Act.Ability] = new("Use the ability", Key.F, default, "While finding a place for a building: with or without sea legs"),
        [Act.OwnAbility] = new("Units use it by themselves, or not", new(Key.F, Ctrl: true), default, "For the selected units of one type"),
        [Act.Retreat] = new("Back to safe ground", Key.B, default, "Land units go where it stays dry, ships where it stays deep"),
        [Act.AwaitTide] = new("Wait for the sea", new(Key.V, Shift: true), default, "A step in the queue: tanks wait for the Ebb, ships for the Flood"),
        [Act.Planning] = new("Plan orders, then start them together", new(Key.Z, Ctrl: true), default),
        [Act.Aggressive] = new("Aggressive", new(Key.A, Alt: true), default, "Chase enemies on sight"),
        [Act.Guard] = new("Guard", new(Key.S, Alt: true), default, "Fight what comes near, then return"),
        [Act.HoldGround] = new("Hold ground", new(Key.D, Alt: true), default, "Never move, not even for the tide"),
        [Act.HoldFire] = new("Hold fire", new(Key.F, Alt: true), default, "Do not shoot"),
        [Act.Freeze] = new("Stand still and give orders", Key.P, Key.Pause),
        [Act.Slower] = new("Slower", Key.Comma, default),
        [Act.Faster] = new("Faster", Key.Period, default),
        [Act.TidePreview] = new("Show what floods and dries (hold)", Key.V, default),
        [Act.HealthBars] = new("Health bars on all units", new(Key.Space, Shift: true), default),
        [Act.HideScreen] = new("Hide the panels", Key.End, Key.Backspace),
        [Act.Picture] = new("Save a picture", Key.F12, default),
        [Act.ScrollLeft] = new("Scroll left", Key.Left, default),
        [Act.ScrollRight] = new("Scroll right", Key.Right, default),
        [Act.ScrollUp] = new("Scroll up", Key.Up, default),
        [Act.ScrollDown] = new("Scroll down", Key.Down, default),
        [Act.TurnLeft] = new("Turn left", Key.Kp4, Key.Bracketleft),
        [Act.TurnRight] = new("Turn right", Key.Kp6, Key.Bracketright),
        [Act.ZoomIn] = new("Zoom in", Key.Kp8, Key.Equal),
        [Act.ZoomOut] = new("Zoom out", Key.Kp2, Key.Minus),
        [Act.ResetView] = new("Normal view", Key.Kp5, Key.Backslash, "The distance and the rotation of Settings, Gameplay"),
        [Act.Base] = new("Go to the base", Key.H, default),
        [Act.LastEvent] = new("Last event, again for the one before", Key.Space, default),
        [Act.View1] = new("Saved view 1", Key.J, default, "With Ctrl it saves the view"),
        [Act.View2] = new("Saved view 2", Key.K, default, "With Ctrl it saves the view"),
        [Act.View3] = new("Saved view 3", Key.L, default, "With Ctrl it saves the view"),
        [Act.View4] = new("Saved view 4", Key.Semicolon, default, "With Ctrl it saves the view"),
        [Act.Structures] = new("Structures", Key.E, default),
        [Act.Support] = new("Defences", Key.R, default),
        [Act.Infantry] = new("Infantry", Key.T, default),
        [Act.Vehicles] = new("Vehicles", Key.Y, default),
        [Act.Aircraft] = new("Aircraft", Key.U, default),
        [Act.Ships] = new("Ships", Key.I, default),
        [Act.Sell] = new("Sell", Key.Z, default),
        [Act.Repair] = new("Repair", Key.C, default),
        [Act.NextHauler] = new("Next hauler", Key.N, default),
        [Act.Power] = new("Weapon of mass destruction", Key.O, default, "Aims it when it is ready"),
    };

    private static readonly Dictionary<Act, Combo[]> _set = _info.ToDictionary(i => i.Key, i => new[] { i.Value.First, i.Value.Second });

    public static Info Of(Act act) => _info[act];
    public static Combo Get(Act act, int which = 0) => _set[act][which];
    /// <summary>The first key that an action has, as a short text for the screen.</summary>
    public static string Name(Act act) => (_set[act][0].Code == Key.None ? _set[act][1] : _set[act][0]).ToString();
    public static bool AllStandard => _info.Keys.All(IsStandard);
    private static bool IsStandard(Act act) => _set[act][0] == _info[act].First && _set[act][1] == _info[act].Second;

    /// <summary>What a pressed key means. Shift means "later" for orders and changes nothing for the rest, unless the key has a use of its own with Shift.</summary>
    public static Act? Find(Combo pressed)
    {
        if (pressed.Code == Key.None) return null; // some keyboards have keys without a name
        foreach ((Act act, Combo[] keys) in _set) if (keys.Contains(pressed)) return act;
        if (!pressed.Shift) return null;
        // Shift with Stop opens the save menu in Red Alert 3, so it must not stop anybody.
        return Find(pressed with { Shift = false }) is { } plain && plain is not Act.Stop ? plain : null;
    }

    /// <summary>For keys that work as long as they are held.</summary>
    public static bool Holds(Act act)
    {
        foreach (Combo keys in _set[act])
        {
            if (keys.Code == Key.None || !Input.IsPhysicalKeyPressed(keys.Code)) continue;
            // With Alt or Ctrl the same key can mean something else.
            var held = new Combo(keys.Code, Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Meta), Input.IsKeyPressed(Key.Alt), Input.IsKeyPressed(Key.Shift));
            if (Find(held) == act) return true;
        }
        return false;
    }

    /// <summary>Numbers are for groups, Esc is for the menu, and keys that are held with others cannot stand alone.</summary>
    public static bool CanUse(Key code) => code is not (Key.None or Key.Escape or Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock or >= Key.Key0 and <= Key.Key9);

    /// <summary>Gives an action a new key. Returns the action that had it before, which loses it.</summary>
    public static Act? Set(Act act, int which, Combo combo)
    {
        Act? robbed = null;
        if (combo.Code != Key.None)
            foreach ((Act other, Combo[] keys) in _set)
                for (int n = 0; n < 2; n++)
                    if (keys[n] == combo && (other != act || n != which)) { keys[n] = default; if (other != act) robbed = other; }
        _set[act][which] = combo;
        Settings.Save();
        return robbed;
    }

    public static void Reset()
    {
        foreach ((Act act, Info info) in _info) (_set[act][0], _set[act][1]) = (info.First, info.Second);
        Settings.Save();
    }

    // Only changes are written, so a later version can still improve what the player left alone.
    public static void Write(ConfigFile file)
    {
        foreach (Act act in _info.Keys.Where(a => !IsStandard(a))) file.SetValue("keys", act.ToString(), $"{_set[act][0].Saved} {_set[act][1].Saved}");
    }

    public static void Read(ConfigFile file)
    {
        if (!file.HasSection("keys")) return;
        foreach (Act act in _info.Keys)
        {
            string[] saved = file.GetValue("keys", act.ToString(), "").AsString().Split(' ');
            if (saved.Length == 2 && Combo.Read(saved[0], out Combo first) && Combo.Read(saved[1], out Combo second)) (_set[act][0], _set[act][1]) = (first, second);
        }
    }

    /// <summary>All keys in a few lines, for the start and the pause screen. It says what the keys do now, not what they once did.</summary>
    public static string Overview()
    {
        string N(Act act) => Name(act);
        return (AllStandard ? "The keys of Red Alert 3, and a few of our own. Change them in Settings, Controls.\n" : "Your own keys. Change them in Settings, Controls.\n") +
            $"Select: click or drag a box. Shift-click adds or drops a unit. Double-click or {N(Act.SameType)}: that type on screen, twice {N(Act.SameType)} for all. {N(Act.Army)}: the army. {N(Act.NextType)}: next unit type.\n" +
            $"Orders: right-click to move or attack. {N(Act.AttackMove)} and a click: attack-move. {N(Act.ReverseMove)}: reverse. {N(Act.ForceMove)}: force move. Ctrl-click: force attack. Both buttons and drag: formation.\n" +
            $"Shift with any order: it waits behind the others, and the way is drawn. {N(Act.AwaitTide)}: wait for the sea. {N(Act.Planning)}: plan orders, then start them together. {N(Act.Freeze)}: the match stands still.\n" +
            $"{N(Act.Stop)}: stop. {N(Act.Scatter)}: scatter. {N(Act.Ability)}: ability. {N(Act.OwnAbility)}: units use it by themselves. {N(Act.Retreat)}: back to safe ground. Hold {N(Act.TidePreview)}: what floods and dries.\n" +
            $"Stances: {N(Act.Aggressive)} aggressive, {N(Act.Guard)} guard, {N(Act.HoldGround)} hold ground, {N(Act.HoldFire)} hold fire. {N(Act.Slower)} and {N(Act.Faster)}: slower and faster.\n" +
            (MatchChoice.Bases ? $"Base: {N(Act.Structures)} structures, {N(Act.Support)} defences, {N(Act.Vehicles)} vehicles, {N(Act.Ships)} ships. {N(Act.Repair)}: repair. {N(Act.Sell)}: sell. {N(Act.Ability)} while finding a place: sea legs. A right-click cancels.\n" : "") +
            $"Groups: Ctrl + number makes one, the number selects it, twice goes there. Shift + number adds it to the selection, Ctrl + Shift + number adds units to it.\n" +
            $"View: arrows, screen edge, or hold the right button and pull. Wheel: zoom. Hold the wheel to turn. {N(Act.ResetView)}: normal view. {N(Act.Base)}: base. {N(Act.LastEvent)}: last event, again for older ones.\n" +
            $"Ctrl + {N(Act.View1)}, {N(Act.View2)}, {N(Act.View3)} or {N(Act.View4)} saves a view, the key alone returns to it. {N(Act.HealthBars)}: all health bars. {N(Act.HideScreen)}: hide the panels. {N(Act.Picture)}: save a picture.";
    }
}
