using Godot;

namespace TidebreakWars.Game;

// Some of what the menu makes ahead cannot be divided: a large shader, or a question to the graphics card. It takes longer than a picture, and who moves the mouse
// over a button just then feels it. Such work waits until the player has done nothing for a moment. Small work goes on, a few ms with each picture.
public static partial class Ahead
{
    private const double RestsAfter = 1; // s
    private static (Vector2 Mouse, ulong Focus) _hand;
    private static long _moved = System.Diagnostics.Stopwatch.GetTimestamp();

    /// <summary>Whether nobody has moved the mouse, gone to another button or pressed anything for a second. Asked with each picture of the menu.</summary>
    private static bool HandRests(Viewport view)
    {
        (Vector2, ulong) now = (view.GetMousePosition(), view.GuiGetFocusOwner()?.GetInstanceId() ?? 0);
        if (now != _hand || Input.IsAnythingPressed()) (_hand, _moved) = (now, System.Diagnostics.Stopwatch.GetTimestamp());
        return System.Diagnostics.Stopwatch.GetElapsedTime(_moved).TotalSeconds >= RestsAfter;
    }

    /// <summary>One picture of the menu: a little more of what a match will need.</summary>
    public static void Go(Node main)
    {
        PagesMore();
        bool rests = HandRests(main.GetViewport());
        Ready = !LoadMore(2) && !MakeMore(rests) && !WarmMore(main, rests);
    }
}
