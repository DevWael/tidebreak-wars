using Godot;

namespace TidebreakWars.Game;

public sealed partial class LandPlan
{
    // What a field looks like from high above, as ground_fields.gdshaderinc paints it, for the renderer of old computers.
    private static readonly Color[] _seen = [default, new("6e5f4c"), new("a99a68"), new("a39576"), new("7f8c55"), new("778551"), new("73804f"), new("6a7a63"), new("7d9a4e"), new("a99c60"), new("b3ada2"), new("b6a94f"), new("75854f"), new("768450"), new("5f8641"), new("7b8a54")];

    /// <summary>
    /// The simple renderer has no pages (GroundPages.cs), and one more look into a picture for each point is too much for the computers that need it. So its
    /// fields are painted into the colours of the map itself, once.
    /// </summary>
    public void PaintInto(Image picture)
    {
        if (Fields.Count == 0 || picture.GetWidth() != _wide * 2 || picture.GetHeight() != _high * 2 || picture.GetFormat() is not (Image.Format.Rgb8 or Image.Format.Rgba8)) return;
        int each = picture.GetFormat() == Image.Format.Rgb8 ? 3 : 4, across = picture.GetWidth();
        byte[] all = picture.GetData();
        Parallel.For(0, picture.GetHeight(), z =>
        {
            for (int x = 0; x < across; x++)
            {
                int c = z / 2 * _wide + x / 2;
                if (_plot[c] == 0) continue;
                float much = Math.Clamp(EdgeAt(new Vector2(x + 0.5f, z + 0.5f) - Vector2.One * Landscape.Beyond, _plot[c]) + 0.4f, 0, 1) * 0.72f;
                if (much <= 0) continue;
                Field field = Fields[_plot[c] - 1];
                Color to = _seen[(int)field.Crop];
                float shade = 0.94f + 0.12f * field.Luck;
                int at = (z * across + x) * each;
                for (int n = 0; n < 3; n++) all[at + n] = (byte)Math.Clamp(Mathf.Lerp(all[at + n], to[n] * shade * 255, much), 0, 255);
            }
        });
        picture.SetData(across, picture.GetHeight(), false, picture.GetFormat(), all);
    }
}
