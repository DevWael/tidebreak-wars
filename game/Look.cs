using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The colours and letters that all parts of the battle screen share.</summary>
public static class Look
{
    public static readonly Color Ink = new("eaf4f8"), Quiet = new("a9bfca"), Back = new(0.03f, 0.07f, 0.10f, 0.84f), Line = new(0.55f, 0.75f, 0.85f, 0.3f);
    public static readonly Color Gold = new("f5b041"), Good = new("8ff0a8"), Bad = new("ff7a66");
    public static readonly Color[] TeamColour = [new("5aa9ee"), new("ef6b57")];
    public static Font Letters => ThemeDB.FallbackFont;

    public static void Text(CanvasItem on, Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        float width = Letters.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        if (align == HorizontalAlignment.Center) place.X -= width / 2;
        if (align == HorizontalAlignment.Right) place.X -= width;
        on.DrawStringOutline(Letters, place, text, HorizontalAlignment.Left, -1, size, 6, new Color(0, 0, 0, 0.75f));
        on.DrawString(Letters, place, text, HorizontalAlignment.Left, -1, size, colour);
    }

    public static void Box(CanvasItem on, Rect2 box) { on.DrawRect(box, Back); on.DrawRect(box, Line, false, 1.5f); }

    /// <summary>Ticks as minutes and seconds.</summary>
    public static string Minutes(int ticks) => $"{ticks / Tide.TicksPerSecond / 60}:{ticks / Tide.TicksPerSecond % 60:00}";
}
