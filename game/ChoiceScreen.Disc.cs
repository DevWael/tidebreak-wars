using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// One disc for the colour and the start place, in the band of a player, in his panel and in a list.
public abstract partial class ChoiceScreen
{
    /// <summary>A disc as on the map: the colour, and in it the number of the place. What is left to chance is always the same sign: a question mark in a ring, which has the colour if that one is known.</summary>
    /// <param name="dealt">What chance has given him for the next match: its number stands in the ring.</param>
    /// <param name="chance">Places are chosen in this match, so one without a number is left to chance.</param>
    internal static void PaintDisc(CanvasItem on, Rect2 room, int? colour, int? start, bool mine = false, float most = 21, bool chance = false, int? dealt = null)
    {
        Vector2 middle = room.GetCenter();
        float reach = Math.Clamp(room.Size.Y * 0.40f, 14, most);
        bool open = start == null && (chance || colour == null);
        Color shade = colour is { } c ? Sides.Shade(c) : Open, ink = open || shade.Luminance <= 0.42f ? Colors.White : Menu.Dark;
        on.DrawCircle(middle, reach, mine && !open ? Colors.White : Menu.Dark, true, -1, true);
        on.DrawCircle(middle, reach - 2.5f, shade, true, -1, true);
        if (open) on.DrawCircle(middle, reach - 5.5f, Kit.Steel, true, -1, true);
        int size = (int)(reach * 1.2f);
        string says = (start ?? dealt) is { } n ? $"{n + 1}" : open ? Game.Language.Rtl ? "؟" : "?" : ""; // no text
        if (says != "") Look.Plain(on, middle + new Vector2(0, size * 0.36f), says, size, ink, HorizontalAlignment.Center, Look.Strong);
    }
}
