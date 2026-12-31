using Godot;

namespace TidebreakWars.Game;

/// <summary>A mouse and a trackpad, and what the player has chosen for them. On a Mac the trackpad comes first.</summary>
public static class MousePicture
{
    private static readonly Color Shell = new("dfe7ec"), Low = new("a9b7c1"), Line = new("7e8e99"), Dark = new("26323a");

    /// <param name="part">The line under the mouse: "orders", "scroll", "wheel", "way", "twice", "swipe", or nothing.</param>
    public static void Paint(CanvasItem on, Rect2 room, string part, double clock)
    {
        float half = room.Size.X / 2;
        Rect2 left = new(room.Position, new Vector2(half - 12, room.Size.Y)), right = new(room.Position + new Vector2(half + 12, 0), left.Size);
        Mouse(on, Keys.IsMac ? right : left, part, clock);
        Trackpad(on, Keys.IsMac ? left : right, part, clock);
        on.DrawRect(new Rect2(room.GetCenter() - new Vector2(1, room.Size.Y / 2), new Vector2(2, room.Size.Y)), new Color(Kit.Corner, 0.45f));
    }

    private static void Mouse(CanvasItem on, Rect2 room, string part, double clock)
    {
        float high = Math.Min(room.Size.Y * 0.94f, 260), wide = high * 0.60f;
        var body = new Rect2(room.GetCenter() - new Vector2(wide, high) / 2, new Vector2(wide, high));
        Shape(on, body, Shell, Low, wide * 0.48f);
        // The two buttons: what orders is gold.
        float seam = body.Position.Y + high * 0.42f, middle = body.GetCenter().X;
        bool leftGives = MouseWays.LeftOrders;
        Half(on, body, seam, false, part is "orders" or "twice", leftGives);
        Half(on, body, seam, true, part is "orders" or "scroll", !leftGives);
        on.DrawLine(new Vector2(middle, body.Position.Y + 2), new Vector2(middle, seam), Line, 2, true);
        on.DrawArc(new Vector2(middle, seam - wide * 0.9f), wide * 0.98f, Mathf.Pi * 0.33f, Mathf.Pi * 0.67f, 24, Line, 2, true);
        var wheel = new Rect2(middle - wide * 0.065f, body.Position.Y + high * 0.12f, wide * 0.13f, high * 0.19f);
        bool turns = part is "wheel" or "way";
        Plate(on, wheel, turns ? Kit.Chosen : Dark, turns ? Kit.Rest : Line, wheel.Size.X / 2, 2);
        float roll = Mathf.PosMod((float)clock * 9 * (MouseWays.WheelBack ? 1 : -1), 7);
        for (float y = wheel.Position.Y + 5 + roll; y < wheel.End.Y - 4; y += 7) on.DrawLine(new Vector2(wheel.Position.X + 3, y), new Vector2(wheel.End.X - 3, y), new Color(turns ? Kit.Ground : Low, 0.8f), 1.5f);

        // What each part does stands beside it.
        float outer = 26, line = Kit.Text + 5;
        string held = T("Hold", "a button");
        Side(body.Position.X - outer, seam - high * 0.22f, false, part is "orders" or "twice", leftGives ? T("Select, order", "mouse") : T("Select", "mouse"), MouseWays.Twice == TwiceUse.Nothing ? "" : $"{T("Twice")}: {T(MouseWays.Twices[(int)MouseWays.Twice].Name)}");
        Side(body.End.X + outer, seam - high * 0.22f, true, part is "orders" or "scroll", leftGives ? T("Let go", "mouse") : T("Order", "mouse"), MouseWays.RightScrolls ? T("Hold: scroll") : "");
        Side(body.End.X + outer, body.End.Y - high * 0.22f, true, turns, $"{T("Wheel")}: {T("Zoom")}", MouseWays.Wheel == WheelUse.Nothing ? "" : $"{held}: {T(MouseWays.Wheels[(int)MouseWays.Wheel].Name)}");

        void Side(float x, float y, bool right, bool hot, string name, string more)
        {
            float space = (right ? room.End.X - x : x - room.Position.X) - 4;
            string[] lines = [name, .. more == "" ? [] : Look.TwoLines(more, space, Kit.Small, Look.Letters)];
            for (int n = 0; n < lines.Length; n++)
            {
                int size = Menu.Letters(lines[n], n == 0 ? Kit.Text : Kit.Small, space, n == 0 ? Look.Strong : Look.Letters, true);
                Look.Plain(on, new Vector2(x, y + (n - (lines.Length - 1) / 2f) * line + 7), lines[n], size, hot ? Kit.Chosen : n == 0 ? Kit.Rest : Kit.Quiet, right ? HorizontalAlignment.Left : HorizontalAlignment.Right, n == 0 ? Look.Strong : Look.Letters);
            }
            on.DrawLine(new Vector2(right ? x - 6 : x + 6, y), new Vector2(right ? x - outer : x + outer, y), hot ? Kit.Chosen : Kit.Corner, 2, true);
        }
    }

    private static void Half(CanvasItem on, Rect2 body, float seam, bool right, bool hot, bool gives)
    {
        if (!hot && !gives) return;
        var box = new Rect2(right ? body.GetCenter().X + 1 : body.Position.X + 3, body.Position.Y + 3, body.Size.X / 2 - 4, seam - body.Position.Y - 3);
        _plate.BgColor = hot ? new Color(Kit.Chosen, 0.75f) : new Color(Kit.Changed, 0.72f);
        _plate.SetBorderWidthAll(0);
        _plate.SetCornerRadiusAll(3);
        int round = (int)(body.Size.X * 0.46f);
        (_plate.CornerRadiusTopLeft, _plate.CornerRadiusTopRight) = right ? (0, round) : (round, 0);
        on.DrawStyleBox(_plate, box);
    }

    private static void Trackpad(CanvasItem on, Rect2 room, string part, double clock)
    {
        // Three small pictures beside each other: two fingers move, two fingers apart, and a press with two.
        (string Name, string Use)[] says = [(T("Two fingers"), T(MouseWays.Swipes[(int)MouseWays.Swipe].Name)), (T("Pinch"), T("Zoom")), (T("Click with two"), MouseWays.LeftOrders ? T("Let go", "mouse") : T("Order", "mouse"))];
        float each = room.Size.X / 3, letters = 2 * Kit.Text + 16, high = Math.Min(room.Size.Y - letters - 8, (each - 24) * 0.72f), wide = high / 0.72f, top = room.GetCenter().Y - (high + letters) / 2, beat = Mathf.PosMod((float)clock * 0.55f, 1), way = Mathf.SmoothStep(0, 1, Math.Min(1, beat * 1.4f));
        int size = says.Min(s => Math.Min(Menu.Letters(s.Name, Kit.Text, each - 10, Look.Strong, true), Menu.Letters(s.Use, Kit.Text, each - 10, Look.Letters, true)));
        for (int n = 0; n < 3; n++)
        {
            bool hot = part == "swipe" && n == 0;
            var pad = new Rect2(room.Position.X + each * (n + 0.5f) - wide / 2, top, wide, high);
            Plate(on, pad, new Color("c3ced6"), hot ? Kit.Chosen : Line, 12, hot ? 3 : 2);
            Plate(on, pad.Grow(-5), new Color("d9e2e7"), new Color("d9e2e7"), 8, 1);
            Vector2 middle = pad.GetCenter();
            float step = high * 0.2f;
            Vector2[] tips = n switch
            {
                0 => [middle + new Vector2(-step * 0.6f, step * (0.9f - 1.8f * way)), middle + new Vector2(step * 0.6f, step * (0.7f - 1.8f * way))],
                1 => [middle + new Vector2(-1, 0.7f).Normalized() * step * (0.5f + 1.1f * way), middle + new Vector2(1, -0.7f).Normalized() * step * (0.5f + 1.1f * way)],
                _ => [middle + new Vector2(-step * 0.6f, step * 0.1f), middle + new Vector2(step * 0.6f, -step * 0.1f)],
            };
            foreach (Vector2 tip in tips)
            {
                if (n == 2 && beat < 0.6f) on.DrawArc(tip, high * (0.08f + beat * 0.16f), 0, Mathf.Tau, 32, new Color("1f7fb8") with { A = 1 - beat / 0.6f }, 2.5f, true);
                on.DrawCircle(tip, high * 0.075f, new Color("1f7fb8"), true, -1, true);
                on.DrawCircle(tip, high * 0.045f, new Color("8fdcf5"), true, -1, true);
            }
            Look.Plain(on, new Vector2(middle.X, pad.End.Y + Kit.Text + 6), says[n].Name, size, hot ? Kit.Chosen : Kit.Rest, HorizontalAlignment.Center, Look.Strong);
            Look.Plain(on, new Vector2(middle.X, pad.End.Y + 2 * Kit.Text + 11), says[n].Use, size, hot ? Kit.Chosen : Kit.Quiet, HorizontalAlignment.Center, Look.Letters);
        }
    }

    private static readonly StyleBoxFlat _plate = new() { AntiAliasing = true };

    private static void Shape(CanvasItem on, Rect2 body, Color colour, Color edge, float round)
    {
        Plate(on, new Rect2(body.Position + new Vector2(0, 5), body.Size), new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0), round, 0);
        Plate(on, body, colour, edge, round, 3);
    }

    private static void Plate(CanvasItem on, Rect2 box, Color colour, Color edge, float round, float line)
    {
        (_plate.BgColor, _plate.BorderColor) = (colour, edge);
        _plate.SetBorderWidthAll(Mathf.RoundToInt(line));
        _plate.SetCornerRadiusAll(Mathf.RoundToInt(round));
        on.DrawStyleBox(_plate, box);
    }
}
