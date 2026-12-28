using Godot;

namespace TidebreakWars.Game;

/// <summary>The face of Station Eleven: its lamp at night, as it stands in the game. While it speaks it blinks. The pictures: tools/menu_art.sh, part eleven.</summary>
public static class LightFace
{
    private static readonly Lazy<Texture2D> Lit = new(() => GD.Load<Texture2D>("res://assets/menu/light-on.webp")), Out = new(() => GD.Load<Texture2D>("res://assets/menu/light-off.webp"));
    private static readonly Vector2 Lens = new(0.415f, 0.37f); // its middle, as a part of the picture
    private static double _since = -100, _seen = -100;
    private static float _bright;

    public static void Draw(CanvasItem on, Rect2 box, float strength)
    {
        double clock = Time.GetTicksMsec() / 1000.0;
        // It begins to blink when it comes into the picture.
        if (clock - _seen > 0.5) (_since, _bright) = (clock, 0);
        // A lamp glows on for a moment. The result can draw several faces in one picture, so the time counts and not the calls.
        _bright = Mathf.MoveToward(_bright, Machines.Blinks(clock - _since) ? 1 : 0, (float)Math.Min(clock - _seen, 0.1) * 14);
        _seen = clock;
        // The largest part of the picture with the form of the box, with the lens in it.
        Vector2 all = Lit.Value.GetSize(), part = box.Size * Math.Min(all.X / box.Size.X, all.Y / box.Size.Y);
        var cut = new Rect2(((all - part) * Lens).Max(Vector2.Zero), part);
        on.DrawTextureRectRegion(Out.Value, box, cut, new Color(1, 1, 1, strength));
        if (_bright > 0) on.DrawTextureRectRegion(Lit.Value, box, cut, new Color(1, 1, 1, strength * _bright));
        on.DrawRect(box.Grow(-0.75f), new Color("8c7440") with { A = strength }, false, 1.5f);
    }
}
