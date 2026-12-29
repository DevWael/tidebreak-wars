using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// One disc for the colour and the start place, in the band of a player, in his panel and in a list.
public abstract partial class ChoiceScreen
{
    /// <summary>A disc as on the map: the colour, and in it the number of the place. A question mark is chance: in a colour for the place alone, in a pale ring for the colour too.</summary>
    /// <param name="chance">Places are chosen in this match, so one without a number is left to chance.</param>
    internal static void PaintDisc(CanvasItem on, Rect2 room, int? colour, int? start, bool mine = false, float most = 21, bool chance = false)
    {
        Vector2 middle = room.GetCenter();
        float reach = Math.Clamp(room.Size.Y * 0.40f, 14, most);
        Color shade = colour is { } c ? Sides.Shade(c) : Open, ink = shade.Luminance > 0.42f ? Menu.Dark : Colors.White;
        on.DrawCircle(middle, reach, mine ? Colors.White : Menu.Dark, true, -1, true);
        on.DrawCircle(middle, reach - 2.5f, shade, true, -1, true);
        if (colour == null) on.DrawCircle(middle, reach - 6, Kit.Steel, true, -1, true);
        int size = (int)(reach * 1.2f);
        if (colour == null) ink = Colors.White;
        string says = start is { } n ? $"{n + 1}" : chance || colour == null ? Game.Language.Rtl ? "؟" : "?" : ""; // no text
        if (says != "") Look.Plain(on, middle + new Vector2(0, size * 0.36f), says, size, ink, HorizontalAlignment.Center, Look.Strong);
    }
}
