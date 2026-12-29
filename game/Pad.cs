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
    public static PadKind Kind { get; internal set; }

    /// <summary>What the stick for the view does now, from -1 to 1 each way.</summary>
    public static Vector2 View { get; internal set; }
    /// <summary>The player pushes the pointer. Only then the edge of the screen moves the view.</summary>
    public static bool Pushes { get; internal set; }

    // ---- Buttons ----

    /// <summary>The triggers are no buttons for Godot. Here they are, behind the last one of the cross.</summary>
    public const int LeftTrigger = 15, RightTrigger = 16, Buttons = 17;

    private static readonly (PadKey Key, string Name, int First)[] _info =
    [
        (PadKey.Choose, N("Select. Hold: a circle"), (int)JoyButton.A), (PadKey.Order, N("Move or attack. Hold: attack-move"), (int)JoyButton.X),
        (PadKey.Ability, N("Use the ability"), (int)JoyButton.Y), (PadKey.Back, N("Back"), (int)JoyButton.B),
        (PadKey.Orders, N("The whole army. Hold: orders"), (int)JoyButton.LeftShoulder), (PadKey.Build, N("Place a building. Hold: build"), (int)JoyButton.RightShoulder),
        (PadKey.Nearer, N("Zoom in"), RightTrigger), (PadKey.Farther, N("Zoom out"), LeftTrigger),
        (PadKey.Pause, N("Pause. Hold: what floods next"), (int)JoyButton.Back), (PadKey.Menu, N("Menu"), (int)JoyButton.Start),
        (PadKey.Base, N("Go to the base"), (int)JoyButton.LeftStick), (PadKey.LastEvent, N("Last event. Hold: turn the view"), (int)JoyButton.RightStick),
        (PadKey.Group1, "", (int)JoyButton.DpadUp), (PadKey.Group2, "", (int)JoyButton.DpadRight),
        (PadKey.Group3, "", (int)JoyButton.DpadDown), (PadKey.Group4, "", (int)JoyButton.DpadLeft),
    ];

    private static readonly int[] _set = [.. _info.Select(i => i.First)];

    public static string NameOf(PadKey key) => key >= PadKey.Group1 ? T($"Group {key - PadKey.Group1 + 1}") : T(_info[(int)key].Name);
    public static int Get(PadKey key) => _set[(int)key];
    public static PadKey? Find(int button) => Array.IndexOf(_set, button) is >= 0 and var key ? (PadKey)key : null;
    public static bool AllStandard => _info.All(i => IsStandard(i.Key));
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
    private static Font? _font;
    internal static Font Font => _font ??= GD.Load<Font>("res://fonts/PadSigns.ttf");

    public static string SignOf(int button) => Mark(Meant(button));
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
    public static string? SignOf(Act act) => !InUse ? null : act switch
    {
        Act.Army => Sign(PadKey.Orders), Act.SameType => Sign(PadKey.Choose) + Sign(PadKey.Choose), Act.Ability => Sign(PadKey.Ability),
        Act.Freeze or Act.TidePreview => Sign(PadKey.Pause), Act.Base => Sign(PadKey.Base), Act.LastEvent => Sign(PadKey.LastEvent),
        Act.ZoomIn => Sign(PadKey.Nearer), Act.ZoomOut => Sign(PadKey.Farther), Act.TurnLeft or Act.TurnRight => Sign(PadKey.LastEvent),
        Act.ScrollLeft or Act.ScrollRight or Act.ScrollUp or Act.ScrollDown => SwapSticks ? LeftStick : RightStick,
        _ when PadWheel.WayOf(act) is >= 0 and var way => Sign(PadKey.Orders) + Arrow(way),
        _ when PadWheel.IsOrder(act) => Sign(PadKey.Orders), _ when PadWheel.IsBuild(act) => Sign(PadKey.Build), _ => "",
    };

    /// <summary>The same on a small button. Where ten of them stand beside each other, ten times the same sign would say nothing.</summary>
    public static string? ShortOf(Act act) => InUse && PadWheel.WayOf(act) < 0 && (PadWheel.IsStance(act) || PadWheel.IsBuild(act)) ? "" : SignOf(act);

    /// <summary>What stands on the tab of a group.</summary>
    public static string OfGroup(int number) => InUse && number is >= 1 and <= 4 ? Sign(PadKey.Group1 + number - 1) : $"{number}";

    /// <summary>The kind by the name and the number of its maker that the computer gives.</summary>
    internal static PadKind KindOf(string name, int maker)
    {
        bool Has(params ReadOnlySpan<string> words) { foreach (string word in words) if (name.Contains(word, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        return maker == 0x054c || Has("PlayStation", "DualSense", "DualShock", "PS3", "PS4", "PS5", "Sony") ? PadKind.PlayStation : maker == 0x057e || Has("Nintendo", "Switch", "Joy-Con", "JoyCon") ? PadKind.Nintendo : PadKind.Xbox; // no text
    }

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

    public static void Reset()
    {
        foreach ((PadKey key, _, int first) in _info) _set[(int)key] = first;
        Array.Fill(_pace, 1);
        (SwapSticks, Shaking) = (false, Shaking.Light);
    }

    private const string Part = "controller"; // no text

    public static void Write(ConfigFile file)
    {
        for (int i = 0; i < _pace.Length; i++) file.SetValue(Part, Paces[i].Key, _pace[i]);
        file.SetValue(Part, "swap_sticks", SwapSticks);
        file.SetValue(Part, "vibration", Shaking.ToString());
        if (!AllStandard) file.SetValue(Part, "buttons", string.Join(' ', _set));
    }

    public static void Read(ConfigFile file)
    {
        for (int i = 0; i < _pace.Length; i++) if (file.GetValue(Part, Paces[i].Key, 1f).AsSingle() is var pace && float.IsFinite(pace)) _pace[i] = Math.Clamp(pace, 0.5f, 2);
        SwapSticks = file.GetValue(Part, "swap_sticks", false).AsBool();
        if (Enum.TryParse(file.GetValue(Part, "vibration", "").AsString(), out Shaking shaking) && Enum.IsDefined(shaking)) Shaking = shaking;
        // Only when each button is there once. Otherwise something could not be reached any more.
        int[] saved = [.. file.GetValue(Part, "buttons", "").AsString().Split(' ').Select(b => int.TryParse(b, out int button) ? button : -1)];
        if (saved.Order().SequenceEqual(_info.Select(i => i.First).Order())) saved.CopyTo(_set, 0);
    }
}
