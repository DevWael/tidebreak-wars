using Godot;

namespace TidebreakWars.Game;

/// <summary>The small picture of a map from above, with the sea at any height. For the choice of map.</summary>
public static class MapCard
{
    private static readonly Dictionary<string, (Image Colour, Image Height, Image Ice)> _loaded = [];

    /// <param name="id">Of the map: see MapFile.All.</param>
    /// <param name="level">Height of the sea in m: 0 at Ebb, 3 at Flood.</param>
    public static Image Paint(string id, float level)
    {
        if (!_loaded.TryGetValue(id, out var card) && !Godot.FileAccess.FileExists($"res://maps/{id}.card")) card = _loaded[id] = PlainLand.Card(id);
        if (card.Colour == null)
        {
            byte[] file = Godot.FileAccess.GetFileAsBytes($"res://maps/{id}.card");
            using var both = new Image();
            both.LoadWebpFromBuffer(file);
            both.Convert(Image.Format.Rgb8);
            int high = both.GetHeight() / 3; // the land above, then its heights, then where the sea freezes
            card = _loaded[id] = (both.GetRegion(new Rect2I(0, 0, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, high, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, 2 * high, both.GetWidth(), high)));
        }
        byte[] pixels = card.Colour.GetData(), heights = card.Height.GetData(), frost = card.Ice.GetData();
        Color foam = new("d5ebe6"), wade = new("6fb3ae"), sail = new("1f6f8a"), deep = new("0c2f4c");
        for (int at = 0; at < pixels.Length; at += 3)
        {
            float depth = level - (heights[at] / 16f - 8);
            if (depth <= 0) continue;
            if (level < 0.5f && frost[at] > 127) { (pixels[at], pixels[at + 1], pixels[at + 2]) = (188, 208, 219); continue; } // it breaks when the water has risen by half a metre
            var ground = new Color(pixels[at] / 255f, pixels[at + 1] / 255f, pixels[at + 2] / 255f);
            Color colour = depth < 0.1f ? foam.Lerp(ground, 0.5f) : depth < 1.2f ? wade.Lerp(ground, 0.35f) : sail.Lerp(deep, Mathf.Clamp((depth - 1.2f) / 4, 0, 1));
            (pixels[at], pixels[at + 1], pixels[at + 2]) = ((byte)colour.R8, (byte)colour.G8, (byte)colour.B8);
        }
        return Image.CreateFromData(card.Colour.GetWidth(), card.Colour.GetHeight(), false, Image.Format.Rgb8, pixels);
    }
}
