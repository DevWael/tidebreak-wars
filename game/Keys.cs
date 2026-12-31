using Godot;

namespace TidebreakWars.Game;

/// <summary>Everything a key can do. The order is the order in the settings.</summary>
public enum Act
{
    // Select
    Army, InView, AllUnits, SameType, SameTypeAll, NextType, PreviousType,
    // Orders
    AttackMove, ReverseMove, ForceMove, ForceFire, Patrol, Escort, Stop, Scatter, Ability, OwnAbility, Retreat, AwaitTide, LayMines, AskAllies, Draw, Signs, Planning,
    // Stances
    Aggressive, Guard, HoldGround, HoldFire, GoHome,
    // Match
    Freeze, Slower, Faster, TidePreview, HealthBars, HideScreen, Picture, Photo, QuickSave, QuickLoad, NextWave,
    // View
    ScrollLeft, ScrollRight, ScrollUp, ScrollDown, TurnLeft, TurnRight, ZoomIn, ZoomOut, ResetView, Base, LastEvent, View1, View2, View3, View4,
    // Base
    Structures, Support, Infantry, Vehicles, Aircraft, Ships, Sell, Repair, Wall, NextHauler, Power, Powers,
}

/// <summary>A key with the keys that are held with it. On a Mac, Command counts as Ctrl.</summary>
public readonly record struct Combo(Key Code, bool Ctrl = false, bool Alt = false, bool Shift = false)
{
    public static implicit operator Combo(Key code) => new(code);

    public static Combo Of(InputEventKey key) => new(key.PhysicalKeycode, key.CtrlPressed || key.MetaPressed, key.AltPressed, key.ShiftPressed);

    /// <summary>As it is written on the keyboard of the player.</summary>
    public override string ToString() => Known(this, false, static combo => combo.InFull);
    private string InFull => Code == Key.None ? T("none") : AsIs((Ctrl ? Keys.CtrlName + " + " : "") + (Alt ? Keys.AltName + " + " : "") + (Shift ? "Shift + " : "") + Name(Code));

    /// <summary>The same in few letters, for a button or a strip with little room.</summary>
    public string Short => Known(this, true, static combo => combo.Shortened);

    // The panels ask for some forty keys in every picture, and the system needs a while for each. The keyboard changes rarely: two seconds later everything shows it.
    private static readonly Dictionary<(Combo, bool), string> _known = [];
    private static ulong _until;
    private static object? _language;

    /// <summary>The names are others now.</summary>
    internal static void Forget() => _known.Clear();

    private static string Known(Combo combo, bool isShort, Func<Combo, string> work)
    {
        if (Time.GetTicksMsec() > _until || !ReferenceEquals(_language, Language.Now)) { _known.Clear(); (_until, _language) = (Time.GetTicksMsec() + 2000, Language.Now); }
        return _known.TryGetValue((combo, isShort), out string? name) ? name : _known[(combo, isShort)] = work(combo);
    }

    private string Shortened => Code == Key.None ? T("none") : AsIs((Ctrl ? Keys.CtrlName[..2] + "+" : "") + (Alt ? Keys.IsMac ? "Opt+" : "Alt+" : "") + (Shift ? "Sh+" : "") + Code switch
    {
        Key.Pageup => "PgUp", Key.Pagedown => "PgDn", Key.Backspace => "Back", Key.Insert => "Ins", Key.Delete => Language.Rtl ? "Del" : T("Del"), _ => Name(Code).Replace("Keypad ", "Num "), // no text
    });

    /// <summary>Whether the layout that the computer has now writes Latin letters. With an Arabic one a few keys write signs that stand elsewhere on the keys themselves.</summary>
    private static bool IsLatin => DisplayServer.GetName() != "headless" && DisplayServer.KeyboardGetKeycodeFromPhysical(Key.F) is >= Key.A and <= Key.Z && DisplayServer.KeyboardGetKeycodeFromPhysical(Key.H) is >= Key.A and <= Key.Z;

    private static string Name(Key code)
    {
        // The same place on another keyboard can carry another letter.
        Key label = DisplayServer.GetName() == "headless" ? code : DisplayServer.KeyboardGetKeycodeFromPhysical(code);
        // Only letters and signs move about. A keyboard with letters of another writing has the Latin ones on it as well, in their usual places.
        if (label is < Key.Space or > Key.Asciitilde || !IsLatin) label = code;
        return label switch
        {
            Key.Semicolon => ";", Key.Comma => ",", Key.Period => ".", Key.Bracketleft => "[", Key.Bracketright => "]", Key.Backslash => "\\", Key.Equal => "=", Key.Minus => "-", Key.Apostrophe => "'", Key.Slash => "/", Key.Quoteleft => "`",
            >= Key.Kp0 and <= Key.Kp9 => $"Keypad {label - Key.Kp0}",
            Key.KpMultiply => "Keypad *", Key.KpDivide => "Keypad /", Key.KpAdd => "Keypad +", Key.KpSubtract => "Keypad -", Key.KpPeriod => "Keypad .", Key.KpEnter => "Keypad Enter", // no text
            Key.Left or Key.Right or Key.Up or Key.Down or Key.Space or Key.End or Key.Enter when !Language.Rtl => T(OS.GetKeycodeString(label)), _ => OS.GetKeycodeString(label), // no text
        };
    }

    public string Saved => (Ctrl ? "Ctrl+" : "") + (Alt ? "Alt+" : "") + (Shift ? "Shift+" : "") + Code;

    public static bool Read(string text, out Combo combo)
    {
        combo = default;
        string[] parts = text.Split('+');
        if (!Enum.TryParse(parts[^1], out Key code)) return false;
        combo = new Combo(code, parts.Contains("Ctrl"), parts.Contains("Alt"), parts.Contains("Shift")); // no text
        return true;
    }
}

/// <summary>
/// Which key does what. The standard set is that of Red Alert 3, from its manual; what it leaves free is used for our own
/// actions. The player can change every key. Changes are kept in settings.cfg with the other settings.
/// </summary>
public static partial class Keys
{
    /// <summary>Whether the keys have the names of a Mac. The self-test and --mac set it, so that they can be seen on every computer.</summary>
    public static bool IsMac { get; set { field = value; Combo.Forget(); } } = OS.GetName() == "macOS" || OS.GetCmdlineUserArgs().Contains("--mac");

    /// <summary>German keyboards have another name for it.</summary>
    public static string CtrlName => Language.Rtl ? "Ctrl" : T("Ctrl"); // no text

    public static string AltName => IsMac ? "Option" : "Alt"; // no text

    public sealed record Info(string Name, Combo First, Combo Second, string Note = "");

    public static readonly (string Name, Act First)[] Parts =
        [(N("Select"), Act.Army), (N("Orders"), Act.AttackMove), (N("Stances"), Act.Aggressive), (N("Match"), Act.Freeze), (N("View"), Act.ScrollLeft), (N("Base"), Act.Structures)];

    private static readonly Dictionary<Act, Info> _info = new()
    {
        [Act.Army] = new(N("The whole army"), Key.Q, default),
        [Act.InView] = new(N("All units on the screen, twice: all"), Key.O, default),
        [Act.AllUnits] = new(N("All units on the map"), default, default),
        [Act.SameType] = new(N("Same type on the screen, twice: all"), Key.T, default),
        [Act.SameTypeAll] = new(N("Same type on the map"), default, default),
        [Act.NextType] = new(N("Next unit type"), Key.Tab, default),
        [Act.PreviousType] = new(N("Previous unit type"), new(Key.Tab, Shift: true), default),
        [Act.AttackMove] = new(N("Attack-move"), Key.A, default, N("Click a place. They fight on the way")),
        [Act.ReverseMove] = new(N("Reverse"), Key.D, default, N("Click a place. They drive backwards")),
        [Act.ForceMove] = new(N("Move, never attack"), Key.G, default, N("Click a place. They do not attack")),
        [Act.ForceFire] = new(N("Fire at that place"), default, default, N("The same as Ctrl and a click")),
        [Act.Patrol] = new(N("Patrol"), Key.M, default, N("Click a place. Shift: more places")),
        [Act.Escort] = new(N("Escort"), Key.Slash, default, N("Click a friendly unit. They protect it")),
        [Act.Stop] = new(N("Stop"), Key.S, default),
        [Act.Scatter] = new(N("Scatter"), Key.X, new(Key.X, Ctrl: true), N("Everybody inside comes out")),
        [Act.Ability] = new(N("Use the ability"), Key.F, default, N("While you place a building: sea legs on or off")),
        [Act.OwnAbility] = new(N("Auto-use abilities, on or off"), new(Key.F, Ctrl: true), default, N("For the selected units of one type")),
        [Act.Retreat] = new(N("Retreat"), Key.B, default, N("They go home. Where the sea comes, to safety first")),
        [Act.AwaitTide] = new(N("Wait for the sea"), new(Key.V, Shift: true), default, N("Tanks wait for low water, ships for high water")),
        [Act.LayMines] = new(N("Lay mines"), new(Key.M, Alt: true), default, N("Drag a line, or click for a few")),
        [Act.AskAllies] = new(N("Ask allies for help"), Key.Apostrophe, default, N("Then click an enemy or a place. Again: take it back")),
        [Act.Draw] = new(N("Draw a plan (hold)"), Key.Quoteleft, default, N("Line: go. Ring: hold. Cross: not here")),
        [Act.Signs] = new(N("A sign for friends"), new(Key.Quoteleft, Shift: true), default, N("Hold the key: four signs")),
        [Act.Planning] = new(N("Plan orders, start them together"), new(Key.Z, Ctrl: true), default),
        [Act.Aggressive] = new(N("Aggressive"), new(Key.A, Alt: true), default, N("Chase enemies on sight")),
        [Act.Guard] = new(N("Guard"), new(Key.S, Alt: true), default, N("Fight what comes near, then return")),
        [Act.HoldGround] = new(N("Hold ground"), new(Key.D, Alt: true), default, N("Never move, not even for the tide")),
        [Act.HoldFire] = new(N("Hold fire"), new(Key.F, Alt: true), default, N("Do not shoot")),
        [Act.GoHome] = new(N("Automatic repairs, on or off"), new(Key.C, Ctrl: true), default, N("Badly hurt units drive home and come back")),
        [Act.Freeze] = new(N("Pause and give orders"), Key.P, Key.Pause),
        [Act.Slower] = new(N("Slower"), Key.Comma, default),
        [Act.Faster] = new(N("Faster"), Key.Period, default),
        [Act.TidePreview] = new(N("See what floods next (hold)"), Key.V, default),
        [Act.HealthBars] = new(N("Health bars on all units"), new(Key.Space, Shift: true), default),
        [Act.HideScreen] = new(N("Hide the panels"), Key.End, Key.Backspace),
        [Act.Picture] = new(N("Save a picture"), Key.F12, default),
        [Act.Photo] = new(N("Photo mode"), new(Key.P, Ctrl: true), Key.F10),
        [Act.QuickSave] = new(N("Quick save"), new(Key.S, Ctrl: true), Key.F5, N("Replaces the old quick save")),
        [Act.QuickLoad] = new(N("Quick load"), new(Key.O, Ctrl: true), Key.F9, N("Loads the quick save")),
        [Act.NextWave] = new(N("Call the next wave"), Key.Enter, Key.KpEnter, N("Survival only")),
        [Act.ScrollLeft] = new(N("Scroll left"), Key.Left, default),
        [Act.ScrollRight] = new(N("Scroll right"), Key.Right, default),
        [Act.ScrollUp] = new(N("Scroll up"), Key.Up, default),
        [Act.ScrollDown] = new(N("Scroll down"), Key.Down, default),
        [Act.TurnLeft] = new(N("Turn left"), Key.Kp4, Key.Bracketleft),
        [Act.TurnRight] = new(N("Turn right"), Key.Kp6, Key.Bracketright),
        [Act.ZoomIn] = new(N("Zoom in"), Key.Kp8, Key.Equal),
        [Act.ZoomOut] = new(N("Zoom out"), Key.Kp2, Key.Minus),
        [Act.ResetView] = new(N("Normal view"), Key.Kp5, Key.Backslash, N("The distance and the rotation of Settings, Gameplay")),
        [Act.Base] = new(N("Go to the base"), Key.H, Key.Home),
        [Act.LastEvent] = new(N("Last event, again: the one before"), Key.Space, default),
        [Act.View1] = new(N("Saved view 1"), Key.J, default, N("With Ctrl it saves the view")),
        [Act.View2] = new(N("Saved view 2"), Key.K, default, N("With Ctrl it saves the view")),
        [Act.View3] = new(N("Saved view 3"), Key.L, default, N("With Ctrl it saves the view")),
        [Act.View4] = new(N("Saved view 4"), Key.Semicolon, default, N("With Ctrl it saves the view")),
        [Act.Structures] = new(N("Base"), Key.E, default),
        [Act.Support] = new(N("Defences"), Key.R, default),
        [Act.Infantry] = new(N("Soldiers"), Key.W, default),
        [Act.Vehicles] = new(N("Vehicles"), Key.Y, default),
        [Act.Aircraft] = new(N("Aircraft"), Key.U, default),
        [Act.Ships] = new(N("Ships"), Key.I, default),
        [Act.Sell] = new(N("Sell"), Key.Z, default),
        [Act.Repair] = new(N("Repair"), Key.C, default),
        [Act.Wall] = new(N("Wall"), new(Key.W, Alt: true), default, N("Drag a line. Click a wall for a gate")),
        [Act.NextHauler] = new(N("Next gold truck"), Key.N, default),
        [Act.Power] = new(N("Big weapon"), new(Key.O, Shift: true), default, N("Aims it when it is ready")),
        [Act.Powers] = new(N("Powers"), new(Key.O, Alt: true), default),
    };

    private static readonly Dictionary<Act, Combo[]> _set = _info.ToDictionary(i => i.Key, i => new[] { i.Value.First, i.Value.Second });

    public static Info Of(Act act) => _info[act];
    public static Combo Get(Act act, int which = 0) => _set[act][which];
    /// <summary>The first key that an action has, in full: for sentences, tooltips and menus. While a controller is in use, the sign of its button.</summary>
    public static string Name(Act act) => Pad.SignOf(act) ?? Typed(act);
    /// <summary>The key itself, whatever the player has in his hands.</summary>
    public static string Typed(Act act) => Main(act).ToString();
    /// <summary>The first key that an action has, in few letters: for buttons and strips. <see cref="Look.Fit"/> makes it as small as its place.</summary>
    public static string Short(Act act) => Pad.ShortOf(act) ?? TypedShort(act);
    /// <summary>Whether its first key is one of the four arrows, whatever they are called.</summary>
    public static bool IsArrow(Act act) => Main(act) is { Code: Key.Left or Key.Right or Key.Up or Key.Down, Ctrl: false, Alt: false, Shift: false };
    public static string TypedShort(Act act) => Main(act).Short;
    private static Combo Main(Act act) => _set[act][0].Code == Key.None ? _set[act][1] : _set[act][0];
    public static bool AllStandard => _info.Keys.All(IsStandard);
    public static bool IsStandard(Act act) => _set[act][0] == Usual(act, 0) && _set[act][1] == Usual(act, 1);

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
        if (Pad.Holding.Contains(act)) return true;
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
        foreach (Act act in _info.Keys) (_set[act][0], _set[act][1]) = (Usual(act, 0), Usual(act, 1));
        Settings.Save();
    }

    // Only changes are written, so a later version can still improve what the player left alone.
    public static void Write(ConfigFile file)
    {
        if (Chosen != KeySet.Standard) file.SetValue("keys", SetName, Chosen.ToString());
        foreach (Act act in _info.Keys.Where(a => !IsStandard(a))) file.SetValue("keys", act.ToString(), $"{_set[act][0].Saved} {_set[act][1].Saved}");
    }

    public static void Read(ConfigFile file)
    {
        if (!file.HasSection("keys")) return;
        if (Enum.TryParse(file.GetValue("keys", SetName, "").AsString(), out KeySet set) && Enum.IsDefined(set)) Chosen = set;
        foreach (Act act in _info.Keys) (_set[act][0], _set[act][1]) = (Usual(act, 0), Usual(act, 1));
        foreach (Act act in _info.Keys)
        {
            string[] saved = file.GetValue("keys", act.ToString(), "").AsString().Split(' ');
            if (saved.Length == 2 && Combo.Read(saved[0], out Combo first) && Combo.Read(saved[1], out Combo second)) (_set[act][0], _set[act][1]) = (first, second);
        }
        // A later version can bring a new action whose first key the player has given to something else. His choice counts.
        Combo[] own = [.. _info.Keys.Where(a => !IsStandard(a)).SelectMany(a => _set[a]).Where(c => c.Code != Key.None)];
        foreach (Act act in _info.Keys.Where(IsStandard).ToArray())
            for (int n = 0; n < 2; n++) if (own.Contains(_set[act][n])) _set[act][n] = default;
    }
}
