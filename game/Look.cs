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

    private static readonly StyleBoxFlat _panel = Rounded(Back, 5, Line, 1), _edge = Rounded(new Color(0, 0, 0, 0), 5, new Color(1, 1, 1, 0.07f), 1), _part = Rounded(Colors.White, 3, Colors.White, 0);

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

    /// <summary>A panel with a thin edge and a little light on it.</summary>
    public static void Box(CanvasItem on, Rect2 box)
    {
        on.DrawStyleBox(_panel, box);
        on.DrawStyleBox(_edge, box.Grow(-1));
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
