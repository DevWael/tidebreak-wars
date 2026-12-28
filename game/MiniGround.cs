using Godot;

namespace TidebreakWars.Game;

/// <summary>The ground of a map as the minimap paints it. It is the same for every match on the map, so it is made once: see Landscape.Mini.</summary>
public sealed class MiniGround
{
    private const int MostPoints = 800; // along a side of the picture

    /// <summary>The size of the picture in points: one for each m, as fine as the landscape that is drawn, or fewer on a large map.</summary>
    public readonly int Wide, High;
    /// <summary>The colour of dry ground, and of ground under shallow water.</summary>
    public readonly byte[] Ground, Wade;
    /// <summary>The heights of all points, the lowest first, and which points they are.</summary>
    public readonly float[] Height;
    public readonly int[] Order;

    public MiniGround(Landscape land, Image picture)
    {
        int step = (Math.Max(land.MapWide, land.MapHigh) + MostPoints - 1) / MostPoints;
        (Wide, High) = (land.MapWide / step, land.MapHigh / step);
        (Ground, Wade, Height, Order) = (new byte[Wide * High * 3], new byte[Wide * High * 3], new float[Wide * High], new int[Wide * High]);
        byte[] colours = Colours(picture);
        var wade = new Color("6d8f90");
        Parallel.For(0, High, y =>
        {
            for (int x = 0; x < Wide; x++)
            {
                float atX = (x + 0.5f) * step, atY = (y + 0.5f) * step;
                Height[y * Wide + x] = land.HeightAt(atX, atY);
                Order[y * Wide + x] = y * Wide + x;
                // Light from the upper left makes hills and cliffs stand out.
                Vector3 up = land.NormalAt(atX, atY, 1.5f * step);
                float light = Mathf.Clamp(0.55f + 0.75f * up.Dot(new Vector3(-0.45f, 0.75f, -0.48f)), 0.45f, 1.25f);
                var colour = new Color(0, 0, 0);
                for (int n = 0; n < step * step; n++)
                {
                    int at = ((y * step + n / step + Landscape.Beyond) * land.Wide + x * step + n % step + Landscape.Beyond) * 3;
                    colour += new Color(colours[at] / 255f, colours[at + 1] / 255f, colours[at + 2] / 255f);
                }
                colour = (colour / (step * step)).Lightened(0.12f);
                colour = new Color(colour.R * light, colour.G * light, colour.B * light).Clamp();
                Write(Ground, (y * Wide + x) * 3, colour);
                Write(Wade, (y * Wide + x) * 3, wade.Lerp(colour, 0.25f));
            }
        });
        Array.Sort(Height, Order);
    }

    private static byte[] Colours(Image picture)
    {
        if (picture.GetFormat() == Image.Format.Rgb8) return picture.GetData();
        using var other = (Image)picture.Duplicate();
        other.Convert(Image.Format.Rgb8);
        return other.GetData();
    }

    private static void Write(byte[] into, int at, Color colour) => (into[at], into[at + 1], into[at + 2]) = ((byte)(colour.R * 255), (byte)(colour.G * 255), (byte)(colour.B * 255));
}
