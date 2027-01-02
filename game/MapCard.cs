using Godot;

namespace TidebreakWars.Game;

/// <summary>The small picture of a map from above, with the sea at any height. For the choice of map.</summary>
public static class MapCard
{
    private static readonly Dictionary<string, (Image Colour, Image Height, Image Ice)> _loaded = [];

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
        (Image Colour, Image Height, Image Ice) card;
        bool known;
        lock (_loaded) known = _loaded.TryGetValue(id, out card);
        if (!known) { card = Read(id); if (!NewCoast.Coast.Knows(id)) lock (_loaded) _loaded[id] = card; }
        return Paint(card, level);
    }

    /// <summary>Its three pictures, for whoever shows the land in relief. What is read only for this is not kept.</summary>
    internal static (Image Colour, Image Height, Image Ice) Of(string id)
    {
        lock (_loaded) if (_loaded.TryGetValue(id, out var known)) return known;
        return Read(id);
    }

    private static (Image Colour, Image Height, Image Ice) Read(string id)
    {
        if (NewCoast.Coast.Knows(id)) return PrepareCoast(id);
        if (!Godot.FileAccess.FileExists($"res://maps/{id}.card")) return PlainLand.Card(id);
        byte[] file = Godot.FileAccess.GetFileAsBytes($"res://maps/{id}.card");
        using var both = new Image();
        both.LoadWebpFromBuffer(file);
        both.Convert(Image.Format.Rgb8);
        int high = both.GetHeight() / 3; // the land above, then its heights, then where the sea freezes
        return (both.GetRegion(new Rect2I(0, 0, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, high, both.GetWidth(), high)), both.GetRegion(new Rect2I(0, 2 * high, both.GetWidth(), high)));
    }

    // ---- Small ones, for a list of coasts and for whoever shows one in a corner ----

    private const int Most = 512, MostCoasts = 8; // points of its longer side; so many of the coasts that the game has drawn, of which there are more and more
    private static readonly Dictionary<string, Texture2D> _tiles = [];
    private static readonly Dictionary<string, Task<Image>> _making = [];

    /// <summary>The small picture of a map at half tide, or nothing as long as it is made beside the drawing. The same one for every page, so it is made once.</summary>
    /// <param name="id">Of a map that needs not be drawn first: see <see cref="CoastWork.IsReady"/>.</param>
    public static Texture2D? Tile(string id)
    {
        if (_tiles.TryGetValue(id, out Texture2D? known)) return known;
        if (Soft.AtOnce) return Keep(Small(id));
        if (!_making.TryGetValue(id, out Task<Image>? work)) { _making[id] = Beside.Run(() => Small(id)); return null; }
        if (!work.IsCompleted) return null;
        _making.Remove(id);
        return Keep(work.Result);

        Texture2D Keep(Image picture)
        {
            string[] coasts = [.. _tiles.Keys.Where(NewCoast.Coast.Knows)];
            if (coasts.Length >= MostCoasts && NewCoast.Coast.Knows(id)) _tiles.Remove(coasts[0]);
            return _tiles[id] = Handed.Texture(picture);
        }
    }

    private static Image Small(string id)
    {
        (Image Colour, Image Height, Image Ice) card;
        bool known;
        lock (_loaded) known = _loaded.TryGetValue(id, out card);
        Image picture = Paint(known ? card : Read(id), 1.2f); // what is read only for this is not kept
        float scale = Most / (float)Math.Max(picture.GetWidth(), picture.GetHeight());
        if (scale < 1) picture.Resize((int)(picture.GetWidth() * scale), (int)(picture.GetHeight() * scale), Image.Interpolation.Cubic);
        return picture;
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
