using Godot;

namespace TidebreakWars.Game;

/// <summary>A controller as a plain drawing with the signs of the one that is in use. What is meant lights up.</summary>
public static class PadPicture
{
    // In a room of 440 x 300. The places of the buttons, by their numbers; PlayStation has both sticks below.
    private static Vector2 PlaceOf(int button) => (JoyButton)button switch
    {
        JoyButton.A => new(332, 142), JoyButton.B => new(364, 110), JoyButton.X => new(300, 110), JoyButton.Y => new(332, 78),
        JoyButton.Back => new(184, 100), JoyButton.Start => new(256, 100),
        JoyButton.LeftStick => Pad.Kind == PadKind.PlayStation ? new(164, 172) : new(108, 110), JoyButton.RightStick => new(276, 172),
        JoyButton.LeftShoulder => new(104, 40), JoyButton.RightShoulder => new(336, 40),
        _ => button == Pad.LeftTrigger ? new(104, 6) : button == Pad.RightTrigger ? new(336, 6) : Cross + (JoyButton)button switch { JoyButton.DpadUp => new(0, -25), JoyButton.DpadDown => new(0, 25), JoyButton.DpadLeft => new(-25, 0), _ => new Vector2(25, 0) },
    };

    private static Vector2 Cross => Pad.Kind == PadKind.PlayStation ? new(108, 110) : new(164, 172);

    /// <summary>The outline: a flat body with two grips, half of it, the other half is its mirror.</summary>
    private static readonly Vector2[] Half = [new(220, 52), new(150, 52), new(96, 56), new(62, 74), new(42, 112), new(26, 172), new(16, 232), new(24, 268), new(48, 282), new(74, 272), new(100, 238), new(126, 218), new(160, 214), new(220, 214)];

    /// <param name="lit">The button that is meant, or -1.</param>
    public static void Paint(CanvasItem on, Rect2 room, int lit)
    {
        float scale = Math.Min(room.Size.X / 440, room.Size.Y / 300);
        Vector2 from = room.GetCenter() - new Vector2(220, 146) * scale;
        Vector2 At(Vector2 place) => from + place * scale;
        var curve = new Curve2D();
        Vector2[] whole = [.. Half, .. Half.Reverse().Skip(1).SkipLast(1).Select(p => new Vector2(440 - p.X, p.Y))];
        // Smooth corners: each point pulls half way to its neighbours.
        for (int n = 0; n <= whole.Length; n++)
        {
            Vector2 here = whole[n % whole.Length], before = whole[(n + whole.Length - 1) % whole.Length], after = whole[(n + 1) % whole.Length], way = (after - before) / 6;
            curve.AddPoint(here, -way, way);
        }
        Vector2[] edge = [.. curve.GetBakedPoints().Select(At)];
        on.DrawColoredPolygon(edge[..^1], new Color("1b303c"));
        on.DrawPolyline(edge, new Color("587382"), 3, true);
        on.DrawCircle(At(Cross), 42 * scale, new Color("122530"), true, -1, true);
        for (int button = 0; button < Pad.Buttons; button++)
        {
            if (Pad.Find(button) == null) continue;
            int size = (int)((button is >= (int)JoyButton.DpadUp and <= (int)JoyButton.DpadRight ? 25 : button is (int)JoyButton.LeftStick or (int)JoyButton.RightStick ? 44 : button is (int)JoyButton.Back or (int)JoyButton.Start ? 27 : 35) * scale);
            // On a controller of Nintendo A and B have changed their places in the table, so they are drawn where they are.
            Vector2 at = At(PlaceOf(Pad.Meant(button)));
            if (button == lit) on.DrawCircle(at, size * 0.62f, new Color(Menu.Gold, 0.25f), true, -1, true);
            Look.Plain(on, at + new Vector2(0, size * 0.34f), Pad.SignOf(button), size, button == lit ? Menu.Gold : Menu.Ink, HorizontalAlignment.Center);
        }
    }
}
