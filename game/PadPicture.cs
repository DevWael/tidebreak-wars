using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// A controller as people know it: the shape of its body, sticks and cross in their places, the touch field, and the signs in their
/// colours. All of it is drawn by ourselves, without the marks of a maker. What is meant lights up.
/// </summary>
public static class PadPicture
{
    // Everything is measured in a room of 440 x 300 with the body in its middle.
    private static readonly Vector2 Room = new(440, 310);
    private const float Apart = 28, High = 22; // how far the shoulders stand above it

    private sealed record Look_(Vector2[] Half, Color Top, Color Foot, Color Edge, Vector2 Cross, Vector2 Left, Vector2 Right, Vector2 Faces, Vector2 Back, Vector2 Start);

    /// <summary>Half of the outline, from the middle of the top to the middle of the foot. The other half is its mirror.</summary>
    private static readonly Dictionary<PadKind, Look_> _looks = new()
    {
        [PadKind.PlayStation] = new([new(220, 56), new(150, 54), new(112, 50), new(76, 56), new(50, 82), new(34, 126), new(20, 184), new(14, 236), new(24, 272), new(50, 284), new(76, 270), new(98, 240), new(120, 220), new(160, 216), new(220, 216)],
            new Color("f3f6f8"), new Color("b4c0c9"), new Color("8797a2"), new(98, 112), new(158, 174), new(282, 174), new(342, 112), new(139, 76), new(301, 76)),
        [PadKind.Xbox] = new([new(220, 50), new(176, 46), new(140, 43), new(98, 50), new(68, 70), new(48, 112), new(32, 164), new(22, 214), new(22, 256), new(38, 282), new(64, 280), new(90, 254), new(114, 228), new(144, 216), new(220, 214)],
            new Color("47525b"), new Color("1c242a"), new Color("7c8d98"), new(162, 170), new(104, 110), new(278, 170), new(336, 110), new(188, 112), new(252, 112)),
        [PadKind.Nintendo] = new([new(220, 52), new(168, 48), new(120, 46), new(82, 56), new(56, 84), new(40, 130), new(26, 188), new(22, 238), new(34, 270), new(60, 278), new(84, 260), new(108, 228), new(136, 212), new(176, 208), new(220, 208)],
            new Color("3b3f44"), new Color("23262a"), new Color("83898f"), new(158, 172), new(102, 112), new(282, 172), new(338, 112), new(176, 76), new(264, 76)),
    };

    private static readonly Color Hole = new("0c1318"), Rubber = new("20282e"), Rim = new("3d4a54");

    /// <summary>The colour in which people know the sign of a button. All others have that of the text.</summary>
    public static Color ColourOf(int button) => (Pad.Kind, (JoyButton)Pad.Meant(button)) switch
    {
        (PadKind.PlayStation, JoyButton.A) => new Color("8fb4ff"), (PadKind.PlayStation, JoyButton.B) => new Color("ff8078"), (PadKind.PlayStation, JoyButton.X) => new Color("f3a0d2"), (PadKind.PlayStation, JoyButton.Y) => new Color("5fe0b4"),
        (PadKind.Xbox, JoyButton.A) => new Color("8edb5a"), (PadKind.Xbox, JoyButton.B) => new Color("ff7a6b"), (PadKind.Xbox, JoyButton.X) => new Color("6cb8ff"), (PadKind.Xbox, JoyButton.Y) => new Color("ffd24a"),
        _ => Menu.Ink,
    };

    private static bool IsFace(int button) => button is >= (int)JoyButton.A and <= (int)JoyButton.Y;

    /// <summary>The box of a button by its place, as Godot counts them. Empty: this kind does not have it.</summary>
    private static Rect2 BoxOf(int button)
    {
        Look_ look = _looks[Pad.Kind];
        bool sony = Pad.Kind == PadKind.PlayStation;
        static Rect2 Round(Vector2 at, float r) => new(at - Vector2.One * r, Vector2.One * 2 * r);
        static Rect2 Wide(Vector2 at, float wide, float high) => new(at - new Vector2(wide, high) / 2, new Vector2(wide, high));
        Rect2 Other(Rect2 box) => new(new Vector2(Room.X - box.End.X, box.Position.Y), box.Size);
        return button switch
        {
            Pad.LeftTrigger => sony ? new(76, -14, 58, 42) : new(80, -16, 60, 42), Pad.RightTrigger => Other(BoxOf(Pad.LeftTrigger)),
            Pad.Touch => sony ? new(158, 50, 124, 68) : default,
            Pad.Small => sony ? Wide(new(220, 186), 24, 9) : Pad.Kind == PadKind.Xbox ? Wide(new(220, 128), 24, 12) : Wide(new(194, 106), 17, 17),
            >= Pad.Paddle => default,
            _ => (JoyButton)button switch
            {
                JoyButton.A => Round(look.Faces + new Vector2(0, Apart), 15), JoyButton.B => Round(look.Faces + new Vector2(Apart, 0), 15), JoyButton.X => Round(look.Faces - new Vector2(Apart, 0), 15), JoyButton.Y => Round(look.Faces - new Vector2(0, Apart), 15),
                JoyButton.Back => sony ? Wide(look.Back, 13, 25) : Round(look.Back, 11), JoyButton.Start => sony ? Wide(look.Start, 13, 25) : Round(look.Start, 11),
                JoyButton.LeftStick => Round(look.Left, 30), JoyButton.RightStick => Round(look.Right, 30),
                JoyButton.LeftShoulder => sony ? new(66, 22, 78, 36) : new(66, 20, 92, 38), JoyButton.RightShoulder => Other(BoxOf((int)JoyButton.LeftShoulder)),
                JoyButton.DpadUp => Wide(look.Cross - new Vector2(0, 21), 20, 26), JoyButton.DpadDown => Wide(look.Cross + new Vector2(0, 21), 20, 26),
                JoyButton.DpadLeft => Wide(look.Cross - new Vector2(21, 0), 26, 20), JoyButton.DpadRight => Wide(look.Cross + new Vector2(21, 0), 26, 20),
                _ => default,
            },
        };
    }

    private static (float Scale, Vector2 From) Fit(Rect2 room)
    {
        float scale = Math.Min(room.Size.X / (Room.X - 20), room.Size.Y / Room.Y);
        return (scale, room.GetCenter() - new Vector2(Room.X, Room.Y - 2 * High) / 2 * scale);
    }

    /// <summary>The button at a point of the same room, or -1.</summary>
    public static int At(Rect2 room, Vector2 point)
    {
        (float scale, Vector2 from) = Fit(room);
        Vector2 at = (point - from) / scale;
        for (int button = 0; button < Pad.Buttons; button++) if (Pad.PlaceOf(button) >= 0 && BoxOf(Seat(button)).Grow(3).HasPoint(at)) return button;
        return -1;
    }

    /// <summary>On a controller of Nintendo A and B have changed their places in the table, so they are drawn where they are.</summary>
    private static int Seat(int button) => button < Pad.LeftTrigger ? Pad.Meant(button) : button;

    private static Vector2[]? _edge;
    private static PadKind _edgeOf;

    /// <summary>The outline with soft corners. It is made once for a kind.</summary>
    private static Vector2[] Edge()
    {
        if (_edge != null && _edgeOf == Pad.Kind) return _edge;
        Vector2[] half = _looks[_edgeOf = Pad.Kind].Half, whole = [.. half, .. half.Reverse().Skip(1).SkipLast(1).Select(p => new Vector2(Room.X - p.X, p.Y))];
        return _edge = Soft(whole);
    }

    private static Vector2[] Soft(Vector2[] whole)
    {
        var curve = new Curve2D { BakeInterval = 3 };
        for (int n = 0; n <= whole.Length; n++)
        {
            // Each point pulls half way to its neighbours.
            Vector2 here = whole[n % whole.Length], before = whole[(n + whole.Length - 1) % whole.Length], after = whole[(n + 1) % whole.Length];
            float reach = Math.Min(here.DistanceTo(before), here.DistanceTo(after)) / 3;
            Vector2 way = (after - before).Normalized() * reach;
            curve.AddPoint(here, -way, way);
        }
        return curve.GetBakedPoints()[..^1];
    }

    /// <param name="lit">The button that is meant, or -1.</param>
    /// <param name="fades">Which buttons cannot be taken now. They stand back.</param>
    public static void Paint(CanvasItem on, Rect2 room, int lit, Func<int, bool>? fades = null)
    {
        (float scale, Vector2 from) = Fit(room);
        Look_ look = _looks[Pad.Kind];
        bool sony = Pad.Kind == PadKind.PlayStation;
        Vector2 At(Vector2 place) => from + place * scale;
        Rect2 Box(Rect2 box) => new(At(box.Position), box.Size * scale);

        // The shoulders lie behind the body.
        foreach (int button in (ReadOnlySpan<int>)[Pad.LeftTrigger, Pad.RightTrigger, (int)JoyButton.LeftShoulder, (int)JoyButton.RightShoulder])
        {
            bool right = button is Pad.RightTrigger or (int)JoyButton.RightShoulder, trigger = button >= Pad.LeftTrigger;
            Rect2 box = Box(BoxOf(button));
            Slab(on, box, trigger ? new Color("2a343c") : new Color("38444d"), Rim, (trigger ? 14 : 9) * scale, right, scale);
            Name(on, button, new Vector2(box.GetCenter().X, box.Position.Y + (trigger ? 20 : 15) * scale), (trigger ? 18 : 16) * scale, lit, fades);
        }

        Vector2[] edge = [.. Edge().Select(At)];
        float top = At(new Vector2(0, 46)).Y, foot = At(new Vector2(0, 284)).Y;
        on.DrawColoredPolygon([.. edge.Select(p => p + new Vector2(0, 5 * scale))], new Color(0, 0, 0, 0.35f));
        on.DrawPolygon(edge, [.. edge.Select(p => look.Top.Lerp(look.Foot, Mathf.SmoothStep(0, 1, (p.Y - top) / (foot - top))))]);
        if (sony) Inlay(on, At, scale);
        on.DrawPolyline([.. edge, edge[0]], look.Edge, 2 * scale, true);
        if (sony)
        {
            // The touch field, with a line of light at each side.
            Rect2 field = Box(BoxOf(Pad.Touch));
            foreach (float x in (ReadOnlySpan<float>)[field.Position.X - 3.5f * scale, field.End.X + 3.5f * scale]) on.DrawLine(new Vector2(x, field.Position.Y + 8 * scale), new Vector2(x, field.End.Y - 8 * scale), new Color("4aa3ff"), 2.4f * scale, true);
            Plate(on, field, lit == Pad.Touch ? new Color("fff2cf") : new Color("e4eaee"), lit == Pad.Touch ? Menu.Gold : new Color("a3b0ba"), 9 * scale, (lit == Pad.Touch ? 2.4f : 1.2f) * scale);
        }
        else on.DrawArc(At(Pad.Kind == PadKind.Xbox ? new Vector2(220, 82) : new Vector2(246, 106)), (Pad.Kind == PadKind.Xbox ? 14 : 8) * scale, 0, Mathf.Tau, 40, new Color("aebbc4"), 2.4f * scale, true); // the button of the maker, without his mark

        // The cross: four keys, or one piece in a round dish.
        Vector2 cross = At(look.Cross);
        if (!sony)
        {
            on.DrawCircle(cross, 40 * scale, new Color(Hole, 0.55f), true, -1, true);
            Plate(on, new Rect2(cross - new Vector2(10, 34) * scale, new Vector2(20, 68) * scale), Rubber, Rim, 4 * scale, scale);
            Plate(on, new Rect2(cross - new Vector2(34, 10) * scale, new Vector2(68, 20) * scale), Rubber, Rim, 4 * scale, scale);
            on.DrawRect(new Rect2(cross - Vector2.One * 9.2f * scale, Vector2.One * 18.4f * scale), Rubber);
        }
        for (int button = (int)JoyButton.DpadUp; button <= (int)JoyButton.DpadRight; button++)
        {
            Rect2 box = Box(BoxOf(button));
            bool hot = button == lit;
            if (sony || hot) Plate(on, box, hot ? Menu.Gold.Darkened(0.35f) : Rubber, hot ? Menu.Gold : Rim, 5 * scale, (hot ? 2 : 1.2f) * scale);
            Vector2 way = (JoyButton)button switch { JoyButton.DpadUp => Vector2.Up, JoyButton.DpadDown => Vector2.Down, JoyButton.DpadLeft => Vector2.Left, _ => Vector2.Right }, tip = box.GetCenter() + way * 5 * scale, across = way.Orthogonal() * 4.4f * scale;
            on.DrawColoredPolygon([tip, tip - way * 7 * scale + across, tip - way * 7 * scale - across], Shade(hot ? Colors.White : new Color("b9c7d0"), button, fades));
        }

        // Sticks: a dark well, the ring and the hollow cap.
        foreach (JoyButton stick in (ReadOnlySpan<JoyButton>)[JoyButton.LeftStick, JoyButton.RightStick])
        {
            Vector2 at = Box(BoxOf((int)stick)).GetCenter();
            bool hot = (int)stick == lit;
            on.DrawCircle(at, 31 * scale, Hole, true, -1, true);
            on.DrawCircle(at - new Vector2(0, scale), 25 * scale, hot ? Menu.Gold.Darkened(0.3f) : new Color("39444d"), true, -1, true);
            on.DrawCircle(at - new Vector2(0, scale), 19 * scale, Rubber, true, -1, true);
            on.DrawArc(at - new Vector2(0, scale), 25 * scale, 0, Mathf.Tau, 48, hot ? Menu.Gold : new Color("6b7a85"), 1.6f * scale, true);
            Look.Plain(on, at + new Vector2(0, 5) * scale, Pad.Kind == PadKind.PlayStation ? stick == JoyButton.LeftStick ? "L3" : "R3" : stick == JoyButton.LeftStick ? "L" : "R", (int)(16 * scale), Shade(hot ? Colors.White : new Color("c9d5dc"), (int)stick, fades), HorizontalAlignment.Center, Look.Title); // no text
        }

        // The four buttons under the thumb.
        for (int button = 0; button <= (int)JoyButton.Y; button++)
        {
            Vector2 at = Box(BoxOf(Seat(button))).GetCenter();
            bool hot = button == lit;
            if (hot) on.DrawCircle(at, 20 * scale, new Color(Menu.Gold, 0.55f), true, -1, true);
            on.DrawCircle(at + new Vector2(0, 1.5f) * scale, 15.5f * scale, new Color(0, 0, 0, 0.4f), true, -1, true);
            on.DrawCircle(at, 14.5f * scale, new Color("161d22"), true, -1, true);
            on.DrawArc(at, 14.5f * scale, 0, Mathf.Tau, 40, hot ? Menu.Gold : new Color("55636e"), (hot ? 2 : 1.2f) * scale, true);
            Face(on, Seat(button), at, scale, Shade(ColourOf(button), button, fades));
        }

        // The small ones in the middle.
        foreach (int button in (ReadOnlySpan<int>)[(int)JoyButton.Back, (int)JoyButton.Start, Pad.Small])
        {
            Rect2 box = Box(BoxOf(button));
            bool hot = button == lit;
            float round = Math.Min(box.Size.X, box.Size.Y) / 2;
            Plate(on, box, hot ? Menu.Gold.Darkened(0.35f) : sony && button != Pad.Small ? new Color("7d8b95") : new Color("151b20"), hot ? Menu.Gold : sony ? new Color("98a6b0") : new Color("5b6973"), round, (hot ? 2 : 1.2f) * scale);
            Vector2 at = box.GetCenter();
            Color ink = Shade(hot ? Colors.White : new Color("dbe5ea"), button, fades);
            if (!sony) Mark(on, button, at, scale, ink);
        }
    }

    // ---- What each one does ----

    /// <summary>The same with the name of what each button does beside it, as long as there is room for words at both sides.</summary>
    public static void PaintNamed(CanvasItem on, Rect2 room, int lit)
    {
        (float scale, Vector2 from) = Fit(room);
        float free = from.X + 14 * scale - room.Position.X;
        Paint(on, room, lit);
        if (free < 190 || room.Size.Y / 8 < 27) return; // eight names stand below each other at the right
        Look_ look = _looks[Pad.Kind];
        bool crossHigh = look.Cross.Y < look.Left.Y;
        int cross = (int)JoyButton.DpadUp, stick = (int)JoyButton.LeftStick;
        Side(false, [Pad.LeftTrigger, (int)JoyButton.LeftShoulder, (int)JoyButton.Back, crossHigh ? cross : stick, crossHigh ? stick : cross]);
        Side(true, [Pad.RightTrigger, (int)JoyButton.RightShoulder, (int)JoyButton.Start, (int)JoyButton.Y, (int)JoyButton.B, (int)JoyButton.A, (int)JoyButton.X, (int)JoyButton.RightStick]);
        if (Pad.Kind == PadKind.PlayStation && Pad.UseOf(new(Pad.PlaceOf(Pad.Touch), false)) is { Length: > 0 } touch)
        {
            // Between the grips there is room for the touch field.
            Vector2 foot = At(new Vector2(220, 234));
            bool hot = lit == Pad.Touch;
            Thread(on, [At(new Vector2(220, 110)), foot], hot, scale);
            string[] lines = Look.TwoLines(touch, 150 * scale, Kit.Small, Look.Strong);
            for (int n = 0; n < lines.Length; n++) Look.Plain(on, foot + new Vector2(0, 22 + n * 22), lines[n], Menu.Letters(lines[n], Kit.Small, 150 * scale, Look.Strong), hot ? Menu.Gold : Menu.Ink, HorizontalAlignment.Center, Look.Strong);
        }

        Vector2 At(Vector2 place) => from + place * scale;

        void Side(bool right, int[] seats)
        {
            float step = room.Size.Y / seats.Length;
            for (int n = 0; n < seats.Length; n++)
            {
                int button = seats[n] < Pad.LeftTrigger ? Pad.Meant(seats[n]) : seats[n]; // the seat of A holds B on the one of Nintendo
                bool groups = seats[n] == cross, hot = groups ? lit is >= (int)JoyButton.DpadUp and <= (int)JoyButton.DpadRight : button == lit;
                string says = groups && Enumerable.Range(cross, 4).All(b => Pad.Find(b) >= PadKey.Group1 && Pad.Given(new((int)Pad.Find(b)!, false)) == null) ? T("Groups 1 to 4") : Pad.Find(groups && hot ? lit : button) is { } key ? Pad.NameOf(key) : "";
                Rect2 box = BoxOf(seats[n]);
                Vector2 middle = groups ? look.Cross : box.GetCenter();
                float y = room.Position.Y + step * (n + 0.5f), edge = right ? from.X + (Room.X - 8) * scale : from.X + 8 * scale;
                var way = new List<Vector2> { At(middle + new Vector2((right ? 1 : -1) * (groups ? 34 : Math.Min(box.Size.X / 2, 24)), 0)) };
                // The two small ones and the inner one of the four go round what lies in their way.
                if (seats[n] is (int)JoyButton.Back or (int)JoyButton.Start) way = [At(middle - new Vector2(0, box.Size.Y / 2)), At(new Vector2(right ? 300 : 140, 61)), At(new Vector2(right ? 352 : 88, 62)), At(new Vector2(right ? 388 : 52, 86))]; // above the cross, the stick and the four
                else if (seats[n] == (int)JoyButton.X) way = [At(middle + new Vector2(0, 15)), At(middle + new Vector2(8, 48))];
                else if (seats[n] == (int)JoyButton.A) way = [At(middle + new Vector2(14, 5))];
                way.Add(new Vector2(edge, y));
                way.Add(new Vector2(edge + (right ? 14 : -14), y));
                Thread(on, [.. way], hot, scale);
                float x = edge + (right ? 24 : -24), space = (right ? room.End.X - x : x - room.Position.X) - 4;
                string sign = groups ? Pad.Cross : Pad.SignOf(button);
                float wide = Look.Wide(sign, Kit.Title, Look.Strong) + 10;
                Look.Plain(on, new Vector2(right ? x : x - wide + 10, y + 10), sign, Kit.Title, hot ? Menu.Gold : ColourOf(button), font: Look.Strong);
                string[] lines = step < 42 ? [says] : Look.TwoLines(says, space - wide, Kit.Text, Look.Strong);
                for (int l = 0; l < lines.Length; l++)
                    Look.Plain(on, new Vector2(right ? x + wide : x - wide, y + 8 + (l - (lines.Length - 1) / 2f) * 23), lines[l], Menu.Letters(lines[l], lines.Length > 1 ? Kit.Small : Kit.Text, space - wide, Look.Strong), hot ? Menu.Gold : Menu.Ink, right ? HorizontalAlignment.Left : HorizontalAlignment.Right, Look.Strong);
            }
        }
    }

    private static void Thread(CanvasItem on, Vector2[] way, bool hot, float scale)
    {
        Color colour = hot ? Menu.Gold : new Color(Menu.Sea, 0.75f);
        on.DrawPolyline(way, new Color(0, 0, 0, 0.7f), 4, true);
        on.DrawPolyline(way, colour, hot ? 2.4f : 1.6f, true);
        on.DrawCircle(way[0], 3 * Math.Max(1, scale * 0.8f), colour, true, -1, true);
    }

    private static Color Shade(Color colour, int button, Func<int, bool>? fades) => fades?.Invoke(button) == true ? new Color(colour, 0.22f) : colour;

    private static void Name(CanvasItem on, int button, Vector2 at, float size, int lit, Func<int, bool>? fades)
    {
        bool right = button is Pad.RightTrigger or (int)JoyButton.RightShoulder, trigger = button >= Pad.LeftTrigger;
        string name = Pad.Kind switch { PadKind.PlayStation => (right ? "R" : "L") + (trigger ? "2" : "1"), PadKind.Xbox => (right ? "R" : "L") + (trigger ? "T" : "B"), _ => (trigger ? "Z" : "") + (right ? "R" : "L") }; // no text
        Look.Plain(on, at + new Vector2(0, size * 0.36f), name, (int)size, Shade(button == lit ? Menu.Gold : new Color("dbe5ea"), button, fades), HorizontalAlignment.Center, Look.Title);
    }

    /// <summary>The dark middle between the grips of the one from PlayStation.</summary>
    private static void Inlay(CanvasItem on, Func<Vector2, Vector2> at, float scale)
    {
        Vector2[] half = [new(220, 118), new(168, 118), new(146, 132), new(124, 154), new(118, 184), new(128, 206), new(150, 214.5f), new(220, 214.5f)];
        Vector2[] whole = [.. half, .. half.Reverse().Skip(1).SkipLast(1).Select(p => new Vector2(Room.X - p.X, p.Y))];
        on.DrawColoredPolygon([.. whole.Select(at)], new Color("181f25"));
        on.DrawPolyline([.. whole.Select(at), at(whole[0])], new Color("0e1419"), 1.5f * scale, true);
    }

    /// <summary>The sign of one of the four buttons, by its place.</summary>
    private static void Face(CanvasItem on, int seat, Vector2 at, float scale, Color ink)
    {
        float r = 7.4f * scale, line = 2.1f * scale;
        if (Pad.Kind != PadKind.PlayStation)
        {
            string letter = Pad.Kind == PadKind.Xbox ? "ABXY"[seat].ToString() : "BAYX"[seat].ToString(); // no text
            Look.Plain(on, at + new Vector2(0, 6.6f * scale), letter, (int)(19 * scale), ink, HorizontalAlignment.Center, Look.Title);
            return;
        }
        switch ((JoyButton)seat)
        {
            case JoyButton.A: on.DrawLine(at - Vector2.One * r * 0.82f, at + Vector2.One * r * 0.82f, ink, line, true); on.DrawLine(at + new Vector2(-r, r) * 0.82f, at + new Vector2(r, -r) * 0.82f, ink, line, true); break;
            case JoyButton.B: on.DrawArc(at, r, 0, Mathf.Tau, 40, ink, line, true); break;
            case JoyButton.X: Ring([new(-0.82f, -0.82f), new(0.82f, -0.82f), new(0.82f, 0.82f), new(-0.82f, 0.82f)]); break;
            default: Ring([new(0, -1.05f), new(0.96f, 0.62f), new(-0.96f, 0.62f)]); break;
        }

        void Ring(Vector2[] corners) => on.DrawPolyline([(corners[0] + corners[1]) / 2 * r + at, .. corners.Skip(1).Select(c => at + c * r), at + corners[0] * r, (corners[0] + corners[1]) / 2 * r + at], ink, line, true);
    }

    /// <summary>What stands on the small buttons.</summary>
    private static void Mark(CanvasItem on, int button, Vector2 at, float scale, Color ink)
    {
        float line = 1.4f * scale;
        if (button == Pad.Small)
        {
            if (Pad.Kind == PadKind.Nintendo) on.DrawArc(at, 4 * scale, 0, Mathf.Tau, 24, ink, line, true);
            else if (Pad.Kind == PadKind.Xbox) { on.DrawLine(at + new Vector2(0, 2) * scale, at - new Vector2(0, 3.4f) * scale, ink, line, true); on.DrawPolyline([at + new Vector2(-4, 0) * scale, at + new Vector2(-4, 3.4f) * scale, at + new Vector2(4, 3.4f) * scale, at + new Vector2(4, 0) * scale], ink, line, true); }
            return;
        }
        if (Pad.Kind == PadKind.Nintendo)
        {
            on.DrawLine(at - new Vector2(5, 0) * scale, at + new Vector2(5, 0) * scale, ink, 2 * scale, true);
            if (button == (int)JoyButton.Start) on.DrawLine(at - new Vector2(0, 5) * scale, at + new Vector2(0, 5) * scale, ink, 2 * scale, true);
        }
        else if (button == (int)JoyButton.Start) for (int n = -1; n < 2; n++) on.DrawLine(at + new Vector2(-4.4f, n * 3.2f) * scale, at + new Vector2(4.4f, n * 3.2f) * scale, ink, line, true);
        else foreach (Vector2 corner in (ReadOnlySpan<Vector2>)[new(-4.6f, -4), new(-1.4f, -1.4f)]) on.DrawRect(new Rect2(at + corner * scale, new Vector2(6, 5) * scale), ink, false, line);
    }

    private static readonly StyleBoxFlat _plate = new() { AntiAliasing = true };

    private static void Plate(CanvasItem on, Rect2 box, Color colour, Color edge, float round, float line)
    {
        (_plate.BgColor, _plate.BorderColor) = (colour, edge);
        _plate.SetBorderWidthAll(Math.Max(1, Mathf.RoundToInt(line)));
        _plate.SetCornerRadiusAll(Mathf.RoundToInt(round));
        on.DrawStyleBox(_plate, box);
    }

    /// <summary>A shoulder: round at the upper outer corner, and straight where it goes into the body.</summary>
    private static void Slab(CanvasItem on, Rect2 box, Color colour, Color edge, float round, bool right, float scale)
    {
        (_plate.BgColor, _plate.BorderColor) = (colour, edge);
        _plate.SetBorderWidthAll(Math.Max(1, Mathf.RoundToInt(1.4f * scale)));
        _plate.SetCornerRadiusAll(Mathf.RoundToInt(3 * scale));
        (_plate.CornerRadiusTopLeft, _plate.CornerRadiusTopRight) = right ? ((int)(round / 2), (int)(round * 1.4f)) : ((int)(round * 1.4f), (int)(round / 2));
        on.DrawStyleBox(_plate, box);
    }
}
