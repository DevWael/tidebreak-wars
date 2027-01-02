using Godot;

namespace TidebreakWars.Game;

/// <summary>The small picture of a map from above, with the sea at any height. For the choice of map.</summary>
public static class MapCard
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Image Colour, Image Height, Image Ice)> _loaded = [];

    /// <summary>The same three pictures of a coast that the game has drawn itself, a point for each cell of 2 m.</summary>
    internal static (Image Colour, Image Height, Image Ice) OfCoast(NewCoast.Coast coast)
    {
        NewCoast.View view = coast.View;
        const int edge = Landscape.Beyond;
        int wide = coast.Wide, high = coast.High;
        byte[] colour = new byte[wide * high * 3], height = new byte[colour.Length], ice = new byte[colour.Length];
        Parallel.For(0, high, row =>
        {
            for (int column = 0; column < wide; column++)
            {
                int to = (row * wide + column) * 3, from = (row * 2 + edge) * view.Wide + column * 2 + edge;
                // The sun stands in the north-west, as on the other cards.
                float light = Math.Clamp(1.12f + 0.16f * (view.Height[from + view.Wide + 1] - view.Height[from - view.Wide - 1]), 0.62f, 1.45f);
                for (int k = 0; k < 3; k++) colour[to + k] = (byte)Math.Clamp((view.Colour[from * 3 + k] + view.Colour[from * 3 + 3 + k] + view.Colour[(from + view.Wide) * 3 + k] + view.Colour[(from + view.Wide) * 3 + 3 + k]) / 4f * light, 0, 255);
                height[to] = height[to + 1] = height[to + 2] = (byte)Math.Clamp((view.Height[from] + 8) * 16, 0, 255);
                if (view.Ice is { } frost) ice[to] = ice[to + 1] = ice[to + 2] = frost[from];
            }
        });
        Image Of(byte[] points) => Image.CreateFromData(wide, high, false, Image.Format.Rgb8, points);
        return (Of(colour), Of(height), Of(ice));
    }

    // The last three, like the coasts themselves. The menu asks for one from the drawing, and CoastWork makes them beside it.
    private static readonly System.Threading.Lock _door = new();
    private static readonly List<(string Id, (Image Colour, Image Height, Image Ice) Card)> _coasts = [];

    public static bool HasCoast(string id) { lock (_door) return _coasts.Any(c => c.Id == id); }

    /// <summary>Makes the pictures of a coast ready to be painted. It takes some seconds the first time, so call it beside the drawing.</summary>
    public static (Image Colour, Image Height, Image Ice) PrepareCoast(string id)
    {
        lock (_door)
            if (_coasts.FindIndex(c => c.Id == id) is >= 0 and var at)
            {
                var known = _coasts[at];
                _coasts.RemoveAt(at);
                _coasts.Add(known);
                return known.Card;
            }
        var card = OfCoast(NewCoast.Coast.Of(id));
        lock (_door)
        {
            _coasts.Add((id, card));
            if (_coasts.Count > 3) _coasts.RemoveAt(0);
        }
        return card;
    }

    /// <param name="id">Of the map: see MapFile.All.</param>
    /// <param name="level">Height of the sea in m: 0 at Ebb, 3 at Flood.</param>
    public static Image Paint(string id, float level)
    {
        if (!_loaded.TryGetValue(id, out var card) && NewCoast.Coast.Knows(id)) card = PrepareCoast(id);
        else if (card.Colour == null && !Godot.FileAccess.FileExists($"res://maps/{id}.card")) card = _loaded[id] = PlainLand.Card(id);
        if (card.Colour == null)
        {
            byte[] file = Godot.FileAccess.GetFileAsBytes($"res://maps/{id}.card");
            using var both = new Image();
            both.LoadWebpFromBuffer(file);
            both.Convert(Image.Format.Rgb8);
            int high = both.GetHeight() / 3; // the land above, then its heights, then where the sea freezes
            card = _loaded[id] = (both.GetRegion(new Rect2I(0, 0, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, high, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, 2 * high, both.GetWidth(), high)));
        }
        return Paint(card, level);
    }

    internal static Image Paint((Image Colour, Image Height, Image Ice) card, float level)
    {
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
