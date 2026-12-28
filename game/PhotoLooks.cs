using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Light and colour in six looks. Each is a cube of colours: for every colour of the finished picture it says which one stands there instead.
/// The graphics card looks into it once for each point, and the small pictures on the screen are made with the same numbers.
/// </summary>
public static class PhotoLooks
{
    public static readonly string[] Names = [N("Natural"), N("Warm"), N("Cool"), N("Cinema"), N("Faded"), N("Black and white")];
    private const int Side = 24;
    private static readonly ImageTexture3D?[] _cubes = new ImageTexture3D?[Names.Length];

    /// <summary>Null for the first: the picture stays as it is.</summary>
    public static ImageTexture3D? Cube(int look)
    {
        if (look <= 0) return null;
        if (_cubes[look] is { } ready) return ready;
        var layers = new Godot.Collections.Array<Image>();
        for (int b = 0; b < Side; b++)
        {
            var points = new byte[Side * Side * 3];
            for (int g = 0, at = 0; g < Side; g++)
                for (int r = 0; r < Side; r++, at += 3)
                {
                    Vector3 colour = Of(look, new Vector3(r, g, b) / (Side - 1f));
                    for (int n = 0; n < 3; n++) points[at + n] = (byte)Math.Round(255 * Math.Clamp(colour[n], 0, 1));
                }
            layers.Add(Image.CreateFromData(Side, Side, false, Image.Format.Rgb8, points));
        }
        var cube = new ImageTexture3D();
        cube.Create(Image.Format.Rgb8, Side, Side, Side, false, layers);
        return _cubes[look] = cube;
    }

    private static float Bright(Vector3 c) => c.X * 0.30f + c.Y * 0.59f + c.Z * 0.11f;
    private static Vector3 Mix(Vector3 a, Vector3 b, float part) => a.Lerp(b, part);
    /// <summary>Dark becomes darker and bright brighter, without losing either end.</summary>
    private static Vector3 Harder(Vector3 c, float by) => new(Bend(c.X, by), Bend(c.Y, by), Bend(c.Z, by));
    private static float Bend(float x, float by) => Mathf.Lerp(x, x * x * (3 - 2 * x), by);

    /// <summary>What a colour becomes. All numbers as a screen counts them, 0 to 1.</summary>
    public static Vector3 Of(int look, Vector3 c)
    {
        float light = Bright(c);
        switch (look)
        {
            case 1: // late sun: gold in the light, a breath of red in the shade
                c = Mix(c, Vector3.One * light, -0.10f);
                return Harder(c * new Vector3(1.08f, 1.0f, 0.84f) + new Vector3(0.025f, 0.008f, 0), 0.22f);
            case 2: // a clear winter morning
                c = Mix(c, Vector3.One * light, 0.28f);
                return Harder(c * new Vector3(0.90f, 1.0f, 1.10f) + new Vector3(0, 0.008f, 0.03f), 0.30f);
            case 3: // shade in blue-green, light in orange, as in most films
                Vector3 shade = new(-0.045f, 0.012f, 0.055f), glow = new(0.075f, 0.018f, -0.075f);
                c = Harder(c, 0.45f) + Mix(shade, glow, Mathf.SmoothStep(0.15f, 0.75f, light)) * (1 - 0.5f * Math.Abs(2 * light - 1));
                return Mix(Vector3.One * Bright(c), c, 1.06f);
            case 4: // a print that has lain in the sun: no true black, soft colours
                c = Mix(c, Vector3.One * light, 0.42f);
                return new Vector3(0.105f, 0.082f, 0.075f) + c * new Vector3(0.87f, 0.83f, 0.74f);
            case 5: // red counts more, so that skies are dark and sand is bright
                float grey = Mathf.Clamp(c.X * 0.46f + c.Y * 0.44f + c.Z * 0.10f, 0, 1);
                grey = Bend(grey, 0.62f);
                return new Vector3(grey * 1.01f, grey, grey * 0.985f);
            default: return c;
        }
    }

    /// <summary>A small picture as it would be in this look.</summary>
    public static ImageTexture Small(byte[] rgb, int wide, int high, int look)
    {
        var to = new byte[rgb.Length];
        for (int n = 0; n < rgb.Length; n += 3)
        {
            Vector3 c = Of(look, new Vector3(rgb[n], rgb[n + 1], rgb[n + 2]) / 255);
            for (int k = 0; k < 3; k++) to[n + k] = (byte)Math.Round(255 * Math.Clamp(c[k], 0, 1));
        }
        return Handed.Texture(Image.CreateFromData(wide, high, false, Image.Format.Rgb8, to));
    }
}
