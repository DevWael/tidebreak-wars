using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Paints what the player knows of the map, for the shaders (fog.gdshaderinc) and for the minimap. The rules say yes or
/// no for each cell of 4 m; here it fades: the clouds pull back in uneven spots, and sight opens quickly and
/// closes slowly.
/// </summary>
public sealed partial class Fog : Node
{
    private const int Wide = Sightlines.Wide, High = Sightlines.High, Cells = Sightlines.Cells;
    private const float Opens = 5, Closes = 1.6f, Draws = 1.25f; // steps a second, from 0 to 1
    private const string Picture = "res://assets/terrain/clouds.webp"; // made by tools/make_clouds.py
    private static readonly Color Shade = new("2b3b4c"), Lit = new("6d7f8e"), Dimmed = new(0.03f, 0.05f, 0.08f, 0.52f);

    private readonly float[] _found = new float[Cells], _sight = new float[Cells], _pace = new float[Cells];
    private readonly bool[] _foundNow = new bool[Cells], _sightNow = new bool[Cells];
    private readonly byte[] _pixels = new byte[Cells * 2], _mapPixels = new byte[Map.Cells * 4], _clouds = new byte[Map.Cells * 3];
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private bool _moving = true;

    /// <summary>Lies over the minimap: clouds where nothing is known, and a shade where nobody looks now.</summary>
    public ImageTexture MapLayer { get; }

    public Fog()
    {
        _image = Image.CreateFromData(Wide, High, false, Image.Format.Rg8, _pixels);
        _texture = ImageTexture.CreateFromImage(_image);
        var random = new Random(1702);
        for (int cell = 0; cell < Cells; cell++) _pace[cell] = 0.65f + 0.8f * random.NextSingle();
        PaintClouds();
        MapLayer = ImageTexture.CreateFromImage(Image.CreateFromData(Map.Width, Map.Height, false, Image.Format.Rgba8, _mapPixels));
        PaintMap();
    }

    private static Fog? _shown; // a new match can start before the old one has left
    /// <summary>Whether the shaders hide anything now.</summary>
    public static bool IsOn { get; private set; }

    public override void _EnterTree()
    {
        _shown = this;
        RenderingServer.GlobalShaderParameterSet("fog_map", _texture);
        LayGrain();
        RenderingServer.GlobalShaderParameterSet("cloud_map", GD.Load<Texture2D>(Picture));
        Switch(true);
    }

    /// <summary>It gives the paint of the countries its patches too, also where nothing is hidden.</summary>
    public static void LayGrain() => RenderingServer.GlobalShaderParameterSet("paper_map", Grain());

    public override void _ExitTree() { if (_shown == this) Switch(false); }

    private static void Switch(bool on)
    {
        IsOn = on;
        RenderingServer.GlobalShaderParameterSet("fog_on", on ? 1f : 0f);
    }

    /// <summary>Takes over what the player knows now.</summary>
    public void Read(Snapshot now)
    {
        for (int cell = 0; cell < Cells; cell++)
        {
            int word = cell / Wide * Sightlines.Words + cell % Wide / 64, bit = cell % Wide % 64;
            (_foundNow[cell], _sightNow[cell]) = ((now.Known[word] >> bit & 1) != 0, (now.InSight[word] >> bit & 1) != 0);
        }
        _moving = true;
    }

    /// <summary>Shows the end of all fading at once.</summary>
    public void Settle() => Fade(100);

    /// <summary>How well a place is known as it is drawn, 0 to 1. For what appears together with its ground.</summary>
    public float FoundAt(Vector3 place) => _found[Cell(place)];
    /// <summary>How much a place is in sight as it is drawn, 0 to 1.</summary>
    public float SightAt(Vector3 place) => _sight[Cell(place)];
    private static int Cell(Vector3 place) => Sightlines.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));

    /// <summary>Call it every frame.</summary>
    public void Fade(float delta)
    {
        if (!_moving) return;
        _moving = false;
        for (int cell = 0; cell < Cells; cell++)
        {
            float found = _foundNow[cell] ? Math.Min(1, _found[cell] + delta * Draws * _pace[cell]) : _found[cell];
            // New ground is not in sight before it is drawn, or it would shine through the clouds.
            float sight = _sightNow[cell] ? Math.Min(found, _sight[cell] + delta * Opens) : Math.Max(0, _sight[cell] - delta * Closes);
            if (found == _found[cell] && sight == _sight[cell]) continue;
            (_found[cell], _sight[cell], _moving) = (found, sight, true);
        }
        if (!_moving) return;
        LookAround();
        for (int cell = 0; cell < Cells; cell++) (_pixels[cell * 2], _pixels[cell * 2 + 1]) = ((byte)(Clear(cell) * 255), (byte)(_sight[cell] * 255));
        _image.SetData(Wide, High, false, Image.Format.Rg8, _pixels);
        _texture.Update(_image);
    }

    private const int Rim = 7; // cells
    private readonly float[] _rows = new float[Cells], _around = new float[Cells];

    /// <summary>How much is known around each cell on average: first along the rows, then along the columns.</summary>
    private void LookAround()
    {
        for (int y = 0; y < High; y++) Average(_found, _rows, y * Wide, 1, Wide);
        for (int x = 0; x < Wide; x++) Average(_rows, _around, x, Wide, High);

        static void Average(float[] from, float[] to, int first, int step, int count)
        {
            float sum = 0;
            for (int n = -Rim; n <= Rim; n++) sum += from[first + Math.Clamp(n, 0, count - 1) * step];
            for (int n = 0; n < count; n++)
            {
                to[first + n * step] = sum / (2 * Rim + 1);
                sum += from[first + Math.Min(n + Rim + 1, count - 1) * step] - from[first + Math.Max(n - Rim, 0) * step];
            }
        }
    }

    /// <summary>Wisps of cloud hang over the rim of the known ground: 0 where all around is unknown, 1 a few cells further in.</summary>
    private float Clear(int cell) => _found[cell] <= 0 ? 0 : _found[cell] * Mathf.SmoothStep(0.34f, 0.94f, _around[cell]);

    // ---- Minimap ----

    /// <summary>Paints the layer for the minimap again. Four times a second is enough.</summary>
    public void PaintMap()
    {
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++)
            {
                // In between the cells of 4 m, so that the border is smooth.
                float fx = Math.Clamp(x / 2f - 0.25f, 0, Wide - 1.001f), fy = Math.Clamp(y / 2f - 0.25f, 0, High - 1.001f);
                int cell = (int)fy * Wide + (int)fx, at = y * Map.Width + x;
                (fx, fy) = (fx - (int)fx, fy - (int)fy);
                float cover = 1 - Mathf.SmoothStep(0.35f, 0.65f, Between(_found, cell, fx, fy)), shade = Dimmed.A * (1 - Between(_sight, cell, fx, fy));
                float alpha = cover + (1 - cover) * shade;
                for (int c = 0; c < 3; c++) _mapPixels[at * 4 + c] = (byte)((_clouds[at * 3 + c] * cover + Dimmed[c] * 255 * (1 - cover) * shade) / Math.Max(alpha, 0.001f));
                _mapPixels[at * 4 + 3] = (byte)(alpha * 255);
            }
        MapLayer.Update(Image.CreateFromData(Map.Width, Map.Height, false, Image.Format.Rgba8, _mapPixels));
    }

    private static float Between(float[] values, int cell, float x, float y) =>
        Mathf.Lerp(Mathf.Lerp(values[cell], values[cell + 1], x), Mathf.Lerp(values[cell + Wide], values[cell + Wide + 1], x), y);

    /// <summary>The same clouds as on the battlefield, small. They stand still here.</summary>
    private void PaintClouds()
    {
        using Image picture = GD.Load<Texture2D>(Picture).GetImage();
        if (picture.IsCompressed()) picture.Decompress();
        picture.Resize(256, 256, Image.Interpolation.Lanczos);
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++)
            {
                // Two pieces of the picture, one over the other as on the battlefield, so that it does not repeat.
                Color low = picture.GetPixel((x * 4 / 5 + 40) & 255, (y * 4 / 5 + 90) & 255), high = picture.GetPixel((y * 6 / 5 + 120) & 255, (x * 6 / 5 + 10) & 255);
                float light = Mathf.Lerp(low.G * (0.55f + 0.45f * low.R), high.G, Mathf.SmoothStep(0.2f, 0.7f, high.R));
                Color colour = Shade.Lerp(Lit, light);
                (_clouds[(y * Map.Width + x) * 3], _clouds[(y * Map.Width + x) * 3 + 1], _clouds[(y * Map.Width + x) * 3 + 2]) = ((byte)colour.R8, (byte)colour.G8, (byte)colour.B8);
            }
    }

    private static ImageTexture? _grain;

    /// <summary>Large soft lumps in red, fine fibres in green.</summary>
    private static ImageTexture Grain()
    {
        if (_grain != null) return _grain;
        const int size = 256;
        using var soft = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.012f, FractalOctaves = 4, Seed = 11 };
        using var fine = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Value, Frequency = 0.22f, FractalOctaves = 2, Seed = 12 };
        byte[] lumps = soft.GetSeamlessImage(size, size).GetData(), fibres = fine.GetSeamlessImage(size, size).GetData();
        var both = new byte[size * size * 2];
        for (int at = 0; at < size * size; at++) (both[at * 2], both[at * 2 + 1]) = (lumps[at], fibres[at]);
        Image picture = Image.CreateFromData(size, size, false, Image.Format.Rg8, both);
        picture.GenerateMipmaps();
        return _grain = ImageTexture.CreateFromImage(picture);
    }
}
