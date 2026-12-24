using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The colours, letters and panels that all parts of the battle screen share.</summary>
public static class Look
{
    public static readonly Color Ink = new("eaf4f8"), Quiet = new("9fb6c2"), Back = new(0.024f, 0.055f, 0.078f, 0.86f), Line = new(0.55f, 0.75f, 0.84f, 0.30f);
    public static readonly Color Gold = new("f5b041"), Good = new("5cf07a"), Bad = new("ff7a66"), Danger = new("ff4538"), Sea = new("8fdcf5"), Dark = new("06121a");
    public static readonly Color[] TeamColour = [new("5aa9ee"), new("ef6b57")];

    /// <summary>Letters for reading, for numbers and names, and narrow ones for titles.</summary>
    public static readonly Font Letters = GD.Load<Font>("res://fonts/Barlow-Medium.ttf"), Strong = GD.Load<Font>("res://fonts/Barlow-SemiBold.ttf"), Title = GD.Load<Font>("res://fonts/BarlowCondensed-Bold.ttf");

    private static readonly StyleBoxFlat _part = Rounded(Colors.White, 3, Colors.White, 0);

    /// <summary>The colour of an order: green to go, orange to fight, blue to pull back.</summary>
    public static Color Of(OrderKind kind) => kind switch
    {
        OrderKind.AttackMove or OrderKind.Attack or OrderKind.ForceFire => new Color("ff9d3c"),
        OrderKind.Retreat or OrderKind.Reverse => new Color("7fc8ff"),
        OrderKind.AwaitTide => Sea,
        OrderKind.Ability => new Color("f5d76e"),
        _ => new Color("7df08f"),
    };

    public static Color OfHealth(float health) => health > 0.6f ? Good : health > 0.3f ? Gold : Bad;

    public static float Wide(string text, int size, Font? font = null) => (font ?? Letters).GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    /// <summary>Text with a dark edge, for use straight on the battlefield.</summary>
    public static void Text(CanvasItem on, Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left, Font? font = null)
    {
        font ??= Letters;
        place = Aligned(place, text, size, align, font);
        on.DrawStringOutline(font, place, text, HorizontalAlignment.Left, -1, size, 6, new Color(0, 0, 0, 0.75f * colour.A));
        on.DrawString(font, place, text, HorizontalAlignment.Left, -1, size, colour);
    }

    /// <summary>Text on a dark plate, for what must be read on sand and on water.</summary>
    public static void Plate(CanvasItem on, Vector2 place, string text, int size, Color colour)
    {
        Part(on, new Rect2(place.X - 7, place.Y - size, Wide(text, size, Strong) + 14, size + 7), new Color(Dark, 0.80f * colour.A));
        Plain(on, place, text, size, colour, font: Strong);
    }

    /// <summary>A key of the keyboard with its letters. Says how wide it is.</summary>
    public static float Cap(CanvasItem on, Vector2 place, string key, int size = 16)
    {
        var cap = new Rect2(place, Math.Max(size + 10, Wide(key, size, Strong) + 14), size + 9);
        Part(on, cap, new Color(Dark, 0.7f), new Color(Gold, 0.65f));
        on.DrawRect(new Rect2(cap.Position.X + 2, cap.End.Y - 3, cap.Size.X - 4, 2), new Color(Gold, 0.35f));
        Plain(on, new Vector2(cap.GetCenter().X, cap.Position.Y + size + 1), key, size, Gold, HorizontalAlignment.Center, Strong);
        return cap.Size.X;
    }

    /// <summary>The middle of a photo of a unit, cut to the shape of a box.</summary>
    public static void Photo(CanvasItem on, UnitType type, Rect2 box, Color tint, float from = 0.45f, float closer = 1)
    {
        on.DrawRect(box, new Color("123243"));
        if (Portrait(type) is not { } photo) { if (on is Control control) Icon(control, Icons.Of(type), box.GetCenter(), Math.Min(box.Size.X, box.Size.Y) * 0.6f, new Color(tint, 0.7f)); return; }
        Vector2 size = photo.GetSize();
        float wide = Math.Min(size.X, size.Y * box.Size.X / box.Size.Y) / closer, high = wide * box.Size.Y / box.Size.X;
        on.DrawTextureRectRegion(photo, box, new Rect2((size.X - wide) / 2, (size.Y - high) * from, wide, high), tint);
    }

    /// <summary>Text without an edge, for use on a panel.</summary>
    public static void Plain(CanvasItem on, Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left, Font? font = null)
    {
        font ??= Letters;
        on.DrawString(font, Aligned(place, text, size, align, font), text, HorizontalAlignment.Left, -1, size, colour);
    }

    private static Vector2 Aligned(Vector2 place, string text, int size, HorizontalAlignment align, Font font)
    {
        if (align != HorizontalAlignment.Left) place.X -= Wide(text, size, font) / (align == HorizontalAlignment.Center ? 2 : 1);
        return place;
    }

    // The frame of a panel: dark glass in a steel edge with cut corners and a bolt in each. It is drawn once, large, and then put
    // together from nine pieces, so that the corners keep their shape at every size of the panel and of the screen.
    public const int FrameSide = 72, Corner = 22;
    private const int Finer = 4;
    private static ImageTexture? _frame;
    private const string FrameShape =
        "<defs><linearGradient id='g' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#1a303d'/><stop offset='.35' stop-color='#0b1a23'/><stop offset='1' stop-color='#050d13'/></linearGradient>" +
        "<linearGradient id='s' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#9db4c1'/><stop offset='.4' stop-color='#4d6472'/><stop offset='1' stop-color='#1f2f39'/></linearGradient></defs>" +
        "<path d='M9 1.5H63L70.5 9V63L63 70.5H9L1.5 63V9z' fill='url(#g)' fill-opacity='.97' stroke='#03080b' stroke-width='3'/>" +
        "<path d='M9.5 2.5H62.5L69.5 9.5V62.5L62.5 69.5H9.5L2.5 62.5V9.5z' fill='none' stroke='url(#s)' stroke-width='1.6'/>" +
        "<path d='M10.5 5.2H61.5L66.8 10.5V61.5L61.5 66.8H10.5L5.2 61.5V10.5z' fill='none' stroke='#bfe0f0' stroke-opacity='.13' stroke-width='1'/>" +
        "<g fill='#8ba3b1' stroke='#03080b' stroke-width='.7'><circle cx='9.5' cy='9.5' r='1.7'/><circle cx='62.5' cy='9.5' r='1.7'/><circle cx='9.5' cy='62.5' r='1.7'/><circle cx='62.5' cy='62.5' r='1.7'/></g>";

    public static ImageTexture Frame => _frame ??= Drawn(FrameSide, FrameShape);

    /// <summary>Turns the inside of a square SVG picture into a texture, much finer than it will be shown.</summary>
    public static ImageTexture Drawn(int side, string shapes)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{side}' height='{side}' viewBox='0 0 {side} {side}'>{shapes}</svg>", Finer);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>A panel in a steel frame.</summary>
    public static void Box(CanvasItem on, Rect2 box, float strength = 1) => Pieces(box, FrameSide, Corner, Finer, (place, from) => on.DrawTextureRectRegion(Frame, place, from, new Color(1, 1, 1, strength)));

    /// <summary>Cuts a picture into nine pieces and says where each one goes, so that the corners keep their shape at every size.</summary>
    /// <param name="side">How wide the picture is, in units of the screen.</param>
    /// <param name="finer">How many points of the picture there are for each of them.</param>
    public static void Pieces(Rect2 box, float side, float corner, float finer, Action<Rect2, Rect2> put)
    {
        float cut = corner;
        corner = Math.Min(corner, Math.Min(box.Size.X, box.Size.Y) / 2);
        ReadOnlySpan<float> x = [box.Position.X, box.Position.X + corner, box.End.X - corner, box.End.X], y = [box.Position.Y, box.Position.Y + corner, box.End.Y - corner, box.End.Y], from = [0, cut, side - cut, side];
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
                put(new Rect2(x[column], y[row], x[column + 1] - x[column], y[row + 1] - y[row]), new Rect2(from[column] * finer, from[row] * finer, (from[column + 1] - from[column]) * finer, (from[row + 1] - from[row]) * finer));
    }

    /// <summary>A small button in the colours of the panels.</summary>
    public static void KeyBox(CanvasItem on, Rect2 box, bool hot, bool lit = false, bool works = true)
    {
        Part(on, box, lit ? Gold : new Color(0.62f, 0.80f, 0.90f, !works ? 0.03f : hot ? 0.20f : 0.09f), lit ? new Color("ffd98a") : new Color(0.55f, 0.75f, 0.84f, works ? hot ? 0.75f : 0.38f : 0.15f));
        on.DrawRect(new Rect2(box.Position + new Vector2(2, 1), box.Size.X - 4, 1), new Color(1, 1, 1, lit ? 0.5f : 0.12f));
    }

    private static readonly Dictionary<string, Texture2D?> _portraits = [];

    /// <summary>The picture of a type of unit, or nothing when there is none yet.</summary>
    public static Texture2D? Portrait(UnitType type)
    {
        if (_portraits.TryGetValue(type.Model, out Texture2D? ready)) return ready;
        string file = $"res://assets/portraits/{type.Model}.webp";
        return _portraits[type.Model] = ResourceLoader.Exists(file) ? GD.Load<Texture2D>(file) : null;
    }

    /// <summary>A small filled part with round corners.</summary>
    public static void Part(CanvasItem on, Rect2 box, Color colour, Color? edge = null, float width = 1)
    {
        _part.BgColor = colour;
        _part.BorderColor = edge ?? colour;
        _part.SetBorderWidthAll(edge == null ? 0 : Mathf.CeilToInt(width));
        on.DrawStyleBox(_part, box);
    }

    public static void Bar(CanvasItem on, Rect2 box, float share, Color colour)
    {
        on.DrawRect(box, new Color(1, 1, 1, 0.13f));
        on.DrawRect(box with { Size = new Vector2(box.Size.X * Mathf.Clamp(share, 0, 1), box.Size.Y) }, colour);
    }

    /// <param name="size">In units of the screen, of which there are 1080 from top to bottom.</param>
    public static void Icon(Control on, string name, Vector2 middle, float size, Color colour)
    {
        float scale = on.GetViewportTransform().Scale.X;
        on.DrawTextureRect(Icons.Get(name, (int)(size * scale)), new Rect2(middle - Vector2.One * size / 2, Vector2.One * size), false, colour);
    }

    private static StyleBoxFlat Rounded(Color fill, int corner, Color edge, int width)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = edge, AntiAliasingSize = 0.6f };
        style.SetCornerRadiusAll(corner);
        style.SetBorderWidthAll(width);
        return style;
    }

    /// <summary>Ticks as minutes and seconds.</summary>
    public static string Minutes(int ticks) => $"{ticks / Tide.TicksPerSecond / 60}:{ticks / Tide.TicksPerSecond % 60:00}";
}
