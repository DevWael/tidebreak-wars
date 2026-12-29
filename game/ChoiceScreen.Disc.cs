using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// One disc for the colour and the start place, in the band of a player, in his panel and in a list.
public abstract partial class ChoiceScreen
{
    /// <summary>A disc as on the map: the colour, and in it the number of the place. Without a number the place is left to chance, and a pale ring without a colour both.</summary>
    internal static void PaintDisc(CanvasItem on, Rect2 room, int? colour, int? start, bool mine = false, float most = 21)
    {
        Vector2 middle = room.GetCenter();
        float reach = Math.Clamp(room.Size.Y * 0.40f, 14, most);
        Color shade = colour is { } c ? Sides.Shade(c) : Open, ink = shade.Luminance > 0.42f ? Menu.Dark : Colors.White;
        on.DrawCircle(middle, reach, mine ? Colors.White : Menu.Dark, true, -1, true);
        on.DrawCircle(middle, reach - 2.5f, shade, true, -1, true);
        if (colour == null) on.DrawCircle(middle, reach - 6, Kit.Steel, true, -1, true);
        int size = (int)(reach * 1.2f);
        if (colour == null) ink = Colors.White;
        if (start is { } n) Look.Plain(on, middle + new Vector2(0, size * 0.36f), $"{n + 1}", size, ink, HorizontalAlignment.Center, Look.Strong);
    }
}
