using Godot;

namespace TidebreakWars.Game;

/// <summary>The face of Station Eleven: the lens of a lighthouse at night. It has no eyes and no mouth. While it speaks it blinks, and everybody can see that it is friendly.</summary>
public static class LightFace
{
    private static double _since = -100, _seen = -100;

    public static void Draw(CanvasItem on, Rect2 box, float strength, FaceLook look)
    {
        double clock = Time.GetTicksMsec() / 1000.0;
        // It begins to blink when it comes into the picture.
        if (clock - _seen > 0.5) _since = clock;
        _seen = clock;
        float bright = Machines.Blinks(clock - _since) ? 1 : 0.16f;
        Color See(Color colour, float much = 1) => colour with { A = colour.A * strength * much };
        Color above = See(new Color("0a1730")), below = See(new Color("1d3a5c")), glow = new("ffe9b0"), iron = See(new Color("10161d")), white = See(new Color("d9dde0"));
        on.DrawPolygon([box.Position, new Vector2(box.End.X, box.Position.Y), box.End, new Vector2(box.Position.X, box.End.Y)], [above, above, below, below]);
        for (int n = 0; n < 7; n++) on.DrawCircle(box.Position + box.Size * new Vector2((n * 0.37f + 0.09f) % 1, (n * 0.23f + 0.05f) % 0.4f), 1, See(Colors.White, 0.35f));
        float wide = box.Size.X, reach = Math.Min(wide * 0.24f, box.Size.Y * 0.17f);
        Vector2 heart = box.Position + new Vector2(wide / 2, box.Size.Y * 0.42f);
        // Two beams, cut at the edge of the picture.
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            float edge = heart.X + side * wide / 2;
            on.DrawPolygon([heart + new Vector2(0, -reach * 0.5f), new Vector2(edge, heart.Y - reach * 1.5f), new Vector2(edge, heart.Y + reach * 0.9f), heart + new Vector2(0, reach * 0.5f)], [See(glow, 0.75f * bright), See(glow, 0.10f * bright), See(glow, 0.10f * bright), See(glow, 0.75f * bright)]);
        }
        // The tower, the gallery, the lantern and its roof.
        float foot = box.End.Y;
        on.DrawColoredPolygon([heart + new Vector2(-reach * 0.95f, reach * 1.5f), heart + new Vector2(reach * 0.95f, reach * 1.5f), new Vector2(heart.X + reach * 1.35f, foot), new Vector2(heart.X - reach * 1.35f, foot)], white);
        on.DrawColoredPolygon([heart + new Vector2(reach * 0.25f, reach * 1.5f), heart + new Vector2(reach * 0.95f, reach * 1.5f), new Vector2(heart.X + reach * 1.35f, foot), new Vector2(heart.X + reach * 0.4f, foot)], See(new Color("8f9aa5")));
        on.DrawRect(new Rect2(heart.X - reach * 1.45f, heart.Y + reach * 1.2f, reach * 2.9f, reach * 0.34f), iron);
        on.DrawRect(new Rect2(heart.X - reach, heart.Y - reach, reach * 2, reach * 2.2f), See(new Color("223244")));
        for (int ring = 3; ring > 0; ring--) on.DrawCircle(heart, reach * 0.30f * ring, See(glow, (0.22f + 0.26f * (3 - ring)) * (0.35f + 0.65f * bright)), true, -1, true);
        on.DrawCircle(heart, reach * 0.24f, See(Colors.White, 0.3f + 0.7f * bright), true, -1, true);
        for (int bar = -1; bar <= 1; bar++) on.DrawLine(heart + new Vector2(bar * reach * 0.98f, -reach), heart + new Vector2(bar * reach * 0.98f, reach * 1.2f), iron, bar == 0 ? 1.2f : 3, true);
        on.DrawColoredPolygon([heart + new Vector2(-reach * 1.25f, -reach), heart + new Vector2(0, -reach * 2), heart + new Vector2(reach * 1.25f, -reach)], iron);
        on.DrawCircle(heart + new Vector2(0, -reach * 2.05f), reach * 0.16f, iron, true, -1, true);
        on.DrawRect(box.Grow(-0.75f), See(new Color("8c7440")), false, 1.5f);
    }
}
