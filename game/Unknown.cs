using Godot;

namespace TidebreakWars.Game;

/// <summary>Somebody who is left to chance: the dark outline of a commander with a question mark on it. Everybody who is not known yet has another one. tools/faces/unknown.py</summary>
public static class Unknown
{
    private const int Count = 7;
    private static Texture2D? _all;
    private static readonly FaceSpots _spots = new(new Vector2(0.5f, 0.33f), 0.25f, 0.53f, []);
    private static float Ratio => _all!.GetWidth() / (float)Count / _all.GetHeight();

    /// <summary>Fills a box with him.</summary>
    /// <param name="which">Another number is another outline.</param>
    /// <param name="above">How high the room above the words is, in a large box with words at its foot.</param>
    /// <returns>How wide the picture is: less than its box when that is flat.</returns>
    public static float Draw(CanvasItem on, Rect2 box, int which, float? above = null, bool foes = false, bool lit = false)
    {
        _all ??= GD.Load<Texture2D>("res://assets/menu/unknown.webp");
        (float wide, Rect2 view) = above is { } room ? FaceArt.Over(_spots, Ratio, box.Size, room) : (box.Size.X, FaceArt.Near(_spots, Ratio, box.Size));
        if (foes) box.Position += new Vector2(box.Size.X - wide, 0);
        box.Size = new Vector2(wide, box.Size.Y);
        Color high = new(lit ? "46697b" : "35525f"), low = new(lit ? "1d3442" : "162935");
        on.DrawPolygon([box.Position, new(box.End.X, box.Position.Y), box.End, new(box.Position.X, box.End.Y)], [high, high, low, low]);
        Vector2 one = new(_all.GetWidth() / (float)Count, _all.GetHeight());
        on.DrawTextureRectRegion(_all, box, new Rect2(new Vector2(which % Count * one.X, 0) + view.Position * one, view.Size * one), new Color("081219"));
        float scale = box.Size.Y / view.Size.Y;
        int size = Math.Max(14, (int)(scale * 0.26f));
        Look.Plain(on, box.Position + (_spots.Eyes - view.Position) / view.Size * box.Size + new Vector2(0, size * 0.36f), Language.Rtl ? "؟" : "?", size, lit ? Colors.White : new Color(Kit.Quiet, 0.85f), HorizontalAlignment.Center, Look.Title); // no text
        return wide;
    }
}
