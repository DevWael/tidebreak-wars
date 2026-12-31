using Godot;

namespace TidebreakWars.Game;

/// <summary>What the wheel does when it is held and the mouse moves.</summary>
public enum WheelUse { Turn, Move, Nothing }

/// <summary>What two clicks on an own unit take.</summary>
public enum TwiceUse { OnScreen, OnMap, Nothing }

/// <summary>What two fingers do on a trackpad.</summary>
public enum SwipeUse { Move, Zoom }

/// <summary>
/// What the player has chosen for the mouse and the trackpad. The controller sends the same events as a mouse, and none of these
/// choices is meant for it: so everything that the battle asks here is as usual while the controller is in use.
/// </summary>
public static class MouseWays
{
    public static readonly (string Name, WheelUse Use)[] Wheels = [(N("Turn the view"), WheelUse.Turn), (N("Move the view"), WheelUse.Move), (N("Nothing"), WheelUse.Nothing)];
    public static readonly (string Name, TwiceUse Use)[] Twices = [(N("Same type on the screen"), TwiceUse.OnScreen), (N("Same type on the map"), TwiceUse.OnMap), (N("Nothing"), TwiceUse.Nothing)];
    public static readonly (string Name, SwipeUse Use)[] Swipes = [(N("Move the view"), SwipeUse.Move), (N("Zoom"), SwipeUse.Zoom)];
    public static readonly string[] Orders = [N("Right button"), N("Left button")];

    /// <summary>The choice itself, for the settings. The battle asks <see cref="LeftGives"/>.</summary>
    public static bool LeftOrders { get; private set; }
    public static bool RightScrolls { get; private set; } = true;
    public static WheelUse Wheel { get; private set; }
    public static bool WheelBack { get; private set; }
    public static TwiceUse Twice { get; private set; }
    public static SwipeUse Swipe { get; private set; }
    public static bool SwipeBack { get; private set; }
    public static float SwipePace { get; private set; } = 1;

    public static void SetOrders(bool left) { LeftOrders = left; Settings.Save(); }
    public static void SetRightScrolls(bool on) { RightScrolls = on; Settings.Save(); }
    public static void SetWheel(WheelUse use) { Wheel = use; Settings.Save(); }
    public static void SetWheelBack(bool back) { WheelBack = back; Settings.Save(); }
    public static void SetTwice(TwiceUse use) { Twice = use; Settings.Save(); }
    public static void SetSwipe(SwipeUse use) { Swipe = use; Settings.Save(); }
    public static void SetSwipeBack(bool back) { SwipeBack = back; Settings.Save(); }
    public static void SetSwipePace(float pace) { SwipePace = Math.Clamp(pace, 0.5f, 2); Settings.Save(); }

    /// <summary>The left button gives the orders, and the right one lets go of the units, as in the older games.</summary>
    public static bool LeftGives => LeftOrders && !Pad.InUse;
    /// <summary>What two clicks do in the battle. With the controller always the same: it is two taps there.</summary>
    public static TwiceUse Doubles => Pad.InUse ? TwiceUse.OnScreen : Twice;
    /// <summary>1, or -1 when the player wants the wheel the other way round. The controller scrolls lists with a wheel of its own.</summary>
    public static int WheelWay => WheelBack && !Pad.InUse ? -1 : 1;

    /// <summary>The click that sends units, for texts that begin with it.</summary>
    public static string Order => LeftGives ? T("Click") : T("Right-click");

    public static void Reset()
    {
        (LeftOrders, RightScrolls, Wheel, WheelBack, Twice) = (false, true, WheelUse.Turn, false, TwiceUse.OnScreen);
        (Swipe, SwipeBack, SwipePace) = (SwipeUse.Move, false, 1);
        Settings.Save();
    }

    private const string Part = "mouse"; // no text

    public static void Write(ConfigFile file)
    {
        file.SetValue(Part, "left_orders", LeftOrders);
        file.SetValue(Part, "right_scrolls", RightScrolls);
        file.SetValue(Part, "wheel", Wheel.ToString());
        file.SetValue(Part, "wheel_back", WheelBack);
        file.SetValue(Part, "twice", Twice.ToString());
        file.SetValue(Part, "swipe", Swipe.ToString());
        file.SetValue(Part, "swipe_back", SwipeBack);
        file.SetValue(Part, "swipe_pace", SwipePace);
    }

    public static void Read(ConfigFile file)
    {
        LeftOrders = file.GetValue(Part, "left_orders", false).AsBool();
        RightScrolls = file.GetValue(Part, "right_scrolls", true).AsBool();
        Wheel = Named<WheelUse>("wheel"); // no text
        WheelBack = file.GetValue(Part, "wheel_back", false).AsBool();
        Twice = Named<TwiceUse>("twice"); // no text
        Swipe = Named<SwipeUse>("swipe"); // no text
        SwipeBack = file.GetValue(Part, "swipe_back", false).AsBool();
        SwipePace = file.GetValue(Part, "swipe_pace", 1f).AsSingle() is var pace && float.IsFinite(pace) ? Math.Clamp(pace, 0.5f, 2) : 1;

        T Named<T>(string key) where T : struct, Enum => Enum.TryParse(file.GetValue(Part, key, "").AsString(), out T use) && Enum.IsDefined(use) ? use : default;
    }
}
