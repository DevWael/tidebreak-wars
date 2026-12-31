using Godot;

namespace TidebreakWars.Game;

/// <summary>What a button of a controller can do in a match. The order is the order in the settings.</summary>
public enum PadKey { Choose, Order, Ability, Back, Orders, Build, Nearer, Farther, Pause, Menu, Base, LastEvent, Group1, Group2, Group3, Group4 }

/// <summary>Whose signs stand on the buttons.</summary>
public enum PadKind { Xbox, PlayStation, Nintendo }

public enum Shaking { Off, Light, Strong }

/// <summary>
/// The controller: which button does what, the signs of the buttons, and the choices of the player. Who moves the pointer with
/// it is <see cref="PadHand"/>. Every action has one button and every button one action, so a change is always a swap.
/// </summary>
public static partial class Pad
{
    /// <summary>The player has the controller in his hands now, and not the mouse. Everything that shows keys asks this.</summary>
    public static bool InUse { get; internal set; }
    /// <summary>Whose signs are shown: those that the player has chosen, or those of the controller that he took last.</summary>
    public static PadKind Kind { get => Wanted ?? _found; internal set => _found = value; }
    private static PadKind _found;
    /// <summary>The choice of the player. Nothing: the game finds it by itself.</summary>
    public static PadKind? Wanted { get; private set; } = Enum.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--pad="))?[6..], out PadKind asked) ? asked : null; // for pictures: --pad=PlayStation
    public static void Want(PadKind? kind) { Wanted = kind; Settings.Save(); Changed(); }
    public static readonly (string Name, PadKind? Kind)[] Layouts = [(N("Automatic"), null), ("PlayStation", PadKind.PlayStation), ("Xbox", PadKind.Xbox), ("Nintendo", PadKind.Nintendo)]; // no text. Names

    /// <summary>What the stick for the view does now, from -1 to 1 each way.</summary>
    public static Vector2 View { get; internal set; }
    /// <summary>The player pushes the pointer. Only then the edge of the screen moves the view.</summary>
    public static bool Pushes { get; internal set; }

    // ---- Buttons ----

    /// <summary>The triggers are no buttons for Godot. Here they are, behind the last one of the cross.</summary>
    public const int LeftTrigger = 15, RightTrigger = 16, Buttons = 23;
    /// <summary>What only some controllers have, in this order: the touch field, a small button in the middle, four paddles at the back.</summary>
    public const int Touch = 17, Small = 18, Paddle = 19;

    /// <summary>The number that Godot gives, in ours. -1: none that the game uses.</summary>
    internal static int Inner(JoyButton button) => button switch { JoyButton.Touchpad => Touch, JoyButton.Misc1 => Small, >= JoyButton.Paddle1 and <= JoyButton.Paddle4 => Paddle + (int)(button - JoyButton.Paddle1), >= 0 and < (JoyButton)LeftTrigger => (int)button, _ => -1 };

    private static readonly (PadKey Key, string Tap, string Held, string Both, int First)[] _info =
    [
        (PadKey.Choose, N("Select"), N("circle"), N("Select. Hold: a circle"), (int)JoyButton.A), (PadKey.Order, N("Move or attack"), N("attack-move"), N("Move or attack. Hold: attack-move"), (int)JoyButton.X),
        (PadKey.Ability, N("Use the ability"), "", "", (int)JoyButton.Y), (PadKey.Back, N("Back"), "", "", (int)JoyButton.B),
        (PadKey.Orders, N("The whole army"), N("orders"), N("The whole army. Hold: orders"), (int)JoyButton.LeftShoulder), (PadKey.Build, N("Place a building"), N("build"), N("Place a building. Hold: build"), (int)JoyButton.RightShoulder),
        (PadKey.Nearer, N("Zoom in"), "", "", RightTrigger), (PadKey.Farther, N("Zoom out"), "", "", LeftTrigger),
        (PadKey.Pause, N("Pause"), N("what floods next"), N("Pause. Hold: what floods next"), (int)JoyButton.Back), (PadKey.Menu, N("Menu"), "", "", (int)JoyButton.Start),
        (PadKey.Base, N("Go to the base"), "", "", (int)JoyButton.LeftStick), (PadKey.LastEvent, N("Last event"), N("turn the view"), N("Last event. Hold: turn the view"), (int)JoyButton.RightStick),
        (PadKey.Group1, "", "", "", (int)JoyButton.DpadUp), (PadKey.Group2, "", "", "", (int)JoyButton.DpadRight),
        (PadKey.Group3, "", "", "", (int)JoyButton.DpadDown), (PadKey.Group4, "", "", "", (int)JoyButton.DpadLeft),
    ];

    private static readonly int[] _set = [.. _info.Select(i => i.First)];

    private static string TapOf(PadKey key) => key >= PadKey.Group1 ? T($"Group {key - PadKey.Group1 + 1}") : T(_info[(int)key].Tap);
    private static string HeldOf(PadKey key) => _info[(int)key].Held is { Length: > 0 } held ? T(held) : "";

    /// <summary>What it does now, pressed and held.</summary>
    public static string NameOf(PadKey key)
    {
        if (_info[(int)key].Both is { Length: > 0 } both && Given(new((int)key, false)) == null && Given(new((int)key, true)) == null) return T(both);
        string tap = Given(new((int)key, false)) is { } own ? PadWheel.NameOf(own) : TapOf(key), held = Given(new((int)key, true)) is { } other ? PadWheel.NameOf(other) : HeldNow(key);
        return held == "" ? tap : T($"{tap}. Hold: {held}");
    }

    public static int Get(PadKey key) => _set[(int)key];
    public static PadKey? Find(int button) => button >= 0 && Array.IndexOf(_set, button) is >= 0 and var key ? (PadKey)key : null;
    public static bool AllStandard => _info.All(i => IsStandard(i.Key)) && DeedsStandard;
    public static bool ButtonsStandard => _info.All(i => IsStandard(i.Key));
    public static bool IsStandard(PadKey key) => _set[(int)key] == _info.First(i => i.Key == key).First;

    /// <summary>Gives an action another button. The action that had it takes the old one, so nothing is ever without a button.</summary>
    public static void Set(PadKey key, int button)
    {
        if (Find(button) is not { } other) return;
        (_set[(int)other], _set[(int)key]) = (_set[(int)key], button);
        Settings.Save();
    }

    /// <summary>On a controller of Nintendo the right one of the four buttons is A, and it says yes. So the two change places there.</summary>
    internal static int Meant(int button) => Kind != PadKind.Nintendo ? button : button switch { (int)JoyButton.A => (int)JoyButton.B, (int)JoyButton.B => (int)JoyButton.A, _ => button };

    // ---- Signs ----

    // The signs are letters of a small font of our own (tools/pad_signs.py), so they stand in any text, at any size.
    private const int Signs = 0xE900, PerKind = 0x40, Arrows = 0xE9C0;
    private const int FirstRare = 20;
    private static Font? _font;
    internal static Font Font => _font ??= GD.Load<Font>("res://fonts/PadSigns.ttf");

    public static string SignOf(int button) => Mark(button >= Touch ? FirstRare + button - Touch : Meant(button));
    public static string Sign(PadKey key) => SignOf(Get(key));
    private static string Mark(int index) => ((char)(Signs + (int)Kind * PerKind + index)).ToString();
    public static string LeftStick => Mark(17);
    public static string RightStick => Mark(18);
    public static string Cross => Mark(19);
    /// <summary>One of eight ways, clockwise from the top.</summary>
    public static string Arrow(int way) => ((char)(Arrows + way)).ToString();

    /// <summary>The sign of a button while the controller is in use, otherwise what the mouse or the keyboard does.</summary>
    public static string Or(PadKey key, string other) => InUse ? Sign(key) : other;
    private static readonly List<(Label Label, string Other)> _followers = [];

    /// <summary>A label in a menu that shows a key: its text changes at once when the player takes the controller or the mouse.</summary>
    /// <param name="other">The key that goes back. In menus it is always the same button.</param>
    public static void Follow(Label label, string other)
    {
        _followers.RemoveAll(f => !GodotObject.IsInstanceValid(f.Label));
        _followers.Add((label, other));
        label.Text = InUse ? Mark(Meant((int)JoyButton.B)) : other;
    }

    /// <summary>Somebody took the controller, or the mouse.</summary>
    internal static void Changed()
    {
        foreach ((Label label, string other) in _followers) if (GodotObject.IsInstanceValid(label)) label.Text = InUse ? Mark(Meant((int)JoyButton.B)) : other;
    }

    /// <summary>What the button for orders does with a picture of the build menu.</summary>
    public static string OrCancel(string other) => InUse ? $"{Sign(PadKey.Order)} {T("cancel")}" : other; // no text

    /// <summary>The button for what a key does, or null while the mouse is in use. Empty when it has none.</summary>
    public static string? SignOf(Act act) => !InUse ? null
        : act is >= Act.ScrollLeft and <= Act.ScrollDown && SpotOf(act) == null ? SwapSticks ? LeftStick : RightStick
        : act == Act.SameType && SpotOf(act) == null ? Sign(PadKey.Choose) + Sign(PadKey.Choose)
        : act is Act.TurnLeft or Act.TurnRight && SpotOf(act) == null && Given(new((int)PadKey.LastEvent, true)) == null ? Sign(PadKey.LastEvent)
        : SpotOf(act) is { Held: true } spot && act == Act.TidePreview ? SignOf(spot) // whoever names it says that it is held
        : SpotOf(act) is { Held: true } && PadWheel.WheelSign(act) is { Length: > 0 } wheel ? wheel // "Press ..." stands before many of them, and the wheel says it better than a button that has to be held
        : PlaceOf(act);

    /// <summary>The same on a small button. Where ten of them stand beside each other, ten times the same sign would say nothing.</summary>
    public static string? ShortOf(Act act) => !InUse ? null : SpotOf(act) is { Held: false } spot ? SignOf(spot) : PadWheel.WayOf(act) < 0 && (PadWheel.IsStance(act) || PadWheel.IsBuild(act)) ? "" : SignOf(act);

    /// <summary>What stands on the tab of a group.</summary>
    public static string OfGroup(int number) => InUse && number is >= 1 and <= 4 && Given(new((int)PadKey.Group1 + number - 1, false)) == null ? Sign(PadKey.Group1 + number - 1) : $"{number}";

    /// <summary>The kind by the name and the number of its maker that the computer gives.</summary>
    internal static PadKind KindOf(string name, int maker)
    {
        bool Has(params ReadOnlySpan<string> words) { foreach (string word in words) if (name.Contains(word, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        // The older one of PlayStation has no name of its own on some computers.
        return maker == 0x054c || name.Trim() == "Wireless Controller" || Has("PlayStation", "DualSense", "DualShock", "PS3", "PS4", "PS5", "Sony") ? PadKind.PlayStation : maker == 0x057e || Has("Nintendo", "Switch", "Joy-Con", "JoyCon") ? PadKind.Nintendo : PadKind.Xbox; // no text
    }

    /// <summary>The number of the maker in the long number of a controller, for computers that do not tell it by itself: the third group of four signs, its halves turned round. 0: not there.</summary>
    internal static int MakerOf(string guid) => guid.Length == 32 && int.TryParse(guid.AsSpan(8, 4), System.Globalization.NumberStyles.HexNumber, null, out int turned) ? turned >> 8 | (turned & 0xff) << 8 : 0;

    // ---- Choices of the player ----

    /// <summary>How fast the pointer and the view go, from half to double.</summary>
    public static readonly (string Name, string Key)[] Paces = [(N("Pointer speed"), "pointer"), (N("Camera speed"), "view")];
    private static readonly float[] _pace = [1, 1];
    public static float Pace(int which) => _pace[which];
    public static void SetPace(int which, float pace) { _pace[which] = Math.Clamp(pace, 0.5f, 2); Settings.Save(); }
    public static bool SwapSticks { get; private set; }
    public static void SetSwapSticks(bool on) { SwapSticks = on; Settings.Save(); }
    public static readonly (string Name, Shaking Shaking)[] Shakings = [(N("Off"), Shaking.Off), (N("Weak"), Shaking.Light), (N("Strong"), Shaking.Strong)];
    public static Shaking Shaking { get; private set; } = Shaking.Light;
    public static void SetShaking(Shaking shaking) { Shaking = shaking; Settings.Save(); }

    /// <summary>The page General.</summary>
    public static void ResetFeel()
    {
        Array.Fill(_pace, 1);
        (SwapSticks, Shaking, Wanted) = (false, Shaking.Light, null);
        Changed();
        Settings.Save();
    }

    /// <summary>The page Buttons: which button is which.</summary>
    public static void ResetButtons()
    {
        foreach ((PadKey key, _, _, _, int first) in _info) _set[(int)key] = first;
        Settings.Save();
    }

    private const string Part = "controller"; // no text

    public static void Write(ConfigFile file)
    {
        for (int i = 0; i < _pace.Length; i++) file.SetValue(Part, Paces[i].Key, _pace[i]);
        file.SetValue(Part, "swap_sticks", SwapSticks);
        file.SetValue(Part, "vibration", Shaking.ToString());
        if (Wanted is { } kind) file.SetValue(Part, "signs", kind.ToString());
        if (!ButtonsStandard) file.SetValue(Part, "buttons", string.Join(' ', _set));
        WriteDeeds(file);
    }

    public static void Read(ConfigFile file)
    {
        for (int i = 0; i < _pace.Length; i++) if (file.GetValue(Part, Paces[i].Key, 1f).AsSingle() is var pace && float.IsFinite(pace)) _pace[i] = Math.Clamp(pace, 0.5f, 2);
        SwapSticks = file.GetValue(Part, "swap_sticks", false).AsBool();
        if (Enum.TryParse(file.GetValue(Part, "vibration", "").AsString(), out Shaking shaking) && Enum.IsDefined(shaking)) Shaking = shaking;
        Wanted = Enum.TryParse(file.GetValue(Part, "signs", "").AsString(), out PadKind kind) && Enum.IsDefined(kind) ? kind : null;
        // Only when each button is there once. Otherwise something could not be reached any more.
        int[] saved = [.. file.GetValue(Part, "buttons", "").AsString().Split(' ').Select(b => int.TryParse(b, out int button) ? button : -1)];
        if (saved.Order().SequenceEqual(_info.Select(i => i.First).Order())) saved.CopyTo(_set, 0);
        ReadDeeds(file);
    }
}
