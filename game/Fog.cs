using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Paints what the player knows of the map, for the shaders (fog.gdshaderinc) and for the minimap. The rules say yes or
/// no for each cell of 4 m; here it fades: the clouds pull back in uneven spots, and sight opens quickly and
/// closes slowly.
/// <para>Only what changes costs work: a map of 2 km has 262,144 cells, and in most frames nearly all of them stay as they are.</para>
/// </summary>
public sealed partial class Fog : Node
{
    private const float Opens = 5, Closes = 1.6f, Draws = 1.25f; // steps a second, from 0 to 1
    private const string Picture = "res://assets/terrain/clouds.webp"; // made by tools/make_clouds.py
    private static readonly Color Shade = new("2b3b4c"), Lit = new("6d7f8e"), Dimmed = new(0.03f, 0.05f, 0.08f, 0.52f);

    private readonly Catalogue _types;
    private readonly int _wide, _high, _cells;  // of the map, in cells of 4 m
    private readonly int _words, _gridWords;    // a row as bits: here, and in the grid of the rules, which can be wider than the map
    private readonly Vector2 _size;             // of the map in m
    private readonly float[] _found, _sight, _pace;
    private readonly ulong[] _foundNow, _sightNow, _under;
    private readonly bool[] _busy;              // for each word: something in it still fades
    private readonly byte[] _pixels;
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private readonly FogSmooth _smooth;

    /// <summary>Lies over the minimap: clouds where nothing is known, and a shade where nobody looks now.</summary>
    public ImageTexture MapLayer { get; }

    public Fog(Map map, Catalogue types)
    {
        _types = types;
        (_wide, _high, _gridWords) = (map.Wide / 2, map.High / 2, (map.Width / 2 + 63) / 64);
        (_cells, _words, _size) = (_wide * _high, (_wide + 63) / 64, new Vector2(map.Wide, map.High) * 2);
        (_found, _sight, _pace, _rows, _around, _bare, _pixels) = (new float[_cells], new float[_cells], new float[_cells], new float[_cells], new float[_cells], new float[_cells], new byte[_cells * 2]);
        (_foundNow, _sightNow, _under, _busy) = (new ulong[_words * _high], new ulong[_words * _high], new ulong[_words * _high], new bool[_words * _high]);
        (_more, _wider, _painted, _stale, _taken) = (new bool[_words * _high], new bool[_words * _high], new bool[_words * _high], new bool[_high], new bool[_high]);
        _image = Image.CreateFromData(_wide, _high, false, Image.Format.Rg8, _pixels);
        _texture = Handed.Texture(_image);
        _smooth = new FogSmooth(_texture, _wide, _high);
        var random = new Random(1702);
        for (int cell = 0; cell < _cells; cell++) _pace[cell] = 0.65f + 0.8f * random.NextSingle();
        // One point for each cell of the rules, or fewer on a map that has more of them than the minimap can show.
        _step = (Math.Max(map.Wide, map.High) + MostPoints - 1) / MostPoints;
        (_mapWide, _mapHigh) = (map.Wide / _step, map.High / _step);
        (_mapPixels, _clouds) = (new byte[_mapWide * _mapHigh * 4], new byte[_mapWide * _mapHigh * 3]);
        PaintClouds();
        MapLayer = Handed.Texture(Image.CreateFromData(_mapWide, _mapHigh, false, Image.Format.Rgba8, _mapPixels));
        Array.Fill(_stale, true);
        PaintMap();
        while (_painting) PaintMore();
    }

    private static Fog? _shown; // a new match can start before the old one has left
    /// <summary>Whether the shaders hide anything now.</summary>
    public static bool IsOn { get; private set; }

    public override void _EnterTree()
    {
        _shown = this;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_map"), _texture);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_size"), _size);
        LayGrain();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_map"), GD.Load<Texture2D>(Picture));
        Switch(true);
        _smooth.Renew();
    }

    /// <summary>It gives the paint of the countries its patches too, also where nothing is hidden.</summary>
    public static Texture2D Paper => Grain();
    public static void LayGrain() => RenderingServer.GlobalShaderParameterSet(Telling.Name("paper_map"), Grain());

    public override void _ExitTree() { _smooth.Leave(_shown == this); if (_shown == this) Switch(false); }

    private static void Switch(bool on)
    {
        IsOn = on;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_on"), on ? 1f : 0f);
    }

    /// <summary>Takes over what the player knows now.</summary>
    public void Read(Snapshot now)
    {
        LayUnder(now);
        for (int y = 0, at = 0; y < _high; y++)
            for (int word = 0; word < _words; word++, at++)
            {
                ulong found = now.Known[y * _gridWords + word] | _under[at], sight = now.InSight[y * _gridWords + word];
                if (found == _foundNow[at] && sight == _sightNow[at]) continue;
                (_foundNow[at], _sightNow[at], _busy[at]) = (found, sight, true);
            }
    }

    /// <summary>A building is seen as soon as somebody looks at its edge. The ground under it comes with it, or it would stand on top of the clouds.</summary>
    private void LayUnder(Snapshot now)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (now.Kind[i] != Mover.Fixed || !(now.Alive[i] || now.Remembered[i]) || _laid[i] == now.Id[i] + 1) continue;
            _laid[i] = now.Id[i] + 1;
            float half = Math.Max(_types[now.Type[i]].Wide, _types[now.Type[i]].Deep); // in m
            Vector3 place = now.Place[i];
            for (int y = Row(place.Z - half - Hem); y <= Row(place.Z + half + Hem); y++)
                for (int x = Column(place.X - half - Hem); x <= Column(place.X + half + Hem); x++)
                {
                    var beyond = new Vector2(Math.Max(0, Math.Abs(x * 4 + 2 - place.X) - half), Math.Max(0, Math.Abs(y * 4 + 2 - place.Z) - half));
                    float bare = Mathf.SmoothStep(Hem, 3, beyond.Length());
                    if (bare <= _bare[y * _wide + x]) continue;
                    _bare[y * _wide + x] = bare;
                    _under[y * _words + x / 64] |= 1ul << x % 64;
                    _laying = _painted[y * _words + x / 64] = _stale[y] = true;
                }
        }
    }
    private const float Hem = 14; // m: so far from its walls the clouds begin
    private readonly float[] _bare; // how much of a cell a building keeps free, however little is known around it
    private bool _laying;
    private readonly int[] _laid = new int[Snapshot.Capacity]; // the number of the building in this slot whose ground is there, and one more
    private int Row(float z) => Math.Clamp((int)(z / 4), 0, _high - 1);
    private int Column(float x) => Math.Clamp((int)(x / 4), 0, _wide - 1);

    /// <summary>Shows the end of all fading at once.</summary>
    public void Settle() => Fade(100);

    /// <summary>For a replay that shows the sight of another team now: nothing is known. Call <see cref="ShowNow"/> after it.</summary>
    public void Forget()
    {
        foreach (float[] all in (ReadOnlySpan<float[]>)[_found, _sight, _rows, _around, _bare]) Array.Clear(all);
        foreach (ulong[] all in (ReadOnlySpan<ulong[]>)[_foundNow, _sightNow, _under]) Array.Clear(all);
        Array.Clear(_laid);
        foreach (bool[] all in (ReadOnlySpan<bool[]>)[_busy, _more, _painted, _stale]) Array.Fill(all, true);
        Array.Clear(_pixels);
    }

    /// <summary>For a loaded match: what the player knows is there at once, on the minimap too.</summary>
    public void ShowNow(Snapshot now)
    {
        Read(now);
        Settle();
        while (_painting) PaintMore();
        PaintMap();
        while (_painting) PaintMore();
    }

    /// <summary>How well a place is known as it is drawn, 0 to 1. For what appears together with its ground.</summary>
    public float FoundAt(Vector3 place) => _found[Cell(place)];
    /// <summary>The clouds have left a place far enough for what stands there. Earlier it would stand or shine on top of them.</summary>
    public bool Bares(Vector3 place) => Clear(Cell(place)) > 0.85f;
    /// <summary>How much a place is in sight as it is drawn, 0 to 1.</summary>
    public float SightAt(Vector3 place) => _sight[Cell(place)];
    private int Cell(Vector3 place) => Row(place.Z) * _wide + Column(place.X);

    /// <summary>Call it every frame.</summary>
    public void Fade(float delta)
    {
        if (delta <= 0) return;
        bool any = _laying, more = false;
        for (int y = 0; y < _high; y++)
        {
            for (int word = 0; word < _words; word++)
            {
                int at = y * _words + word;
                if (!_busy[at]) continue;
                (bool known, bool changed) = Fade(y * _wide + word * 64, WideOf(word), _foundNow[at], _sightNow[at], delta);
                _busy[at] = changed;
                if (!changed) continue;
                any = _painted[at] = _stale[y] = true;
                if (known) more = _more[at] = true;
            }
        }
        if (!any) return;
        _laying = false;
        if (more) LookAround();
        for (int at = 0; at < _painted.Length; at++)
        {
            if (!_painted[at]) continue;
            _painted[at] = false;
            int cell = at / _words * _wide + at % _words * 64;
            for (int last = cell + WideOf(at % _words); cell < last; cell++) (_pixels[cell * 2], _pixels[cell * 2 + 1]) = ((byte)(Clear(cell) * 255), (byte)(_sight[cell] * 255));
        }
        _image.SetData(_wide, _high, false, Image.Format.Rg8, _pixels);
        _texture.Update(_image);
        _smooth.Renew();
    }

    /// <summary>The cells of a word: 64, and fewer at the end of a row.</summary>
    private int WideOf(int word) => Math.Min(64, _wide - word * 64);

    /// <summary>One step for some cells side by side. Tells whether more of them is known, and whether anything changed at all.</summary>
    private (bool Known, bool Changed) Fade(int first, int count, ulong foundNow, ulong sightNow, float delta)
    {
        bool known = false, changed = false;
        for (int n = 0, cell = first; n < count; n++, cell++, foundNow >>= 1, sightNow >>= 1)
        {
            float was = _found[cell], saw = _sight[cell];
            float found = (foundNow & 1) != 0 && was < 1 ? Math.Min(1, was + delta * Draws * _pace[cell]) : was;
            // New ground is not in sight before it is drawn, or it would shine through the clouds.
            float sight = (sightNow & 1) != 0 ? Math.Min(found, saw + delta * Opens) : Math.Max(0, saw - delta * Closes);
            if (found == was && sight == saw) continue;
            (_found[cell], _sight[cell], changed) = (found, sight, true);
            known |= found != was;
        }
        return (known, changed);
    }

    private const int Rim = 7; // cells
    private readonly float[] _rows, _around;
    // For each word: more is known there; the average of its row has changed; it has to be painted.
    private readonly bool[] _more, _wider, _painted;

    /// <summary>
    /// How much is known around each cell on average: first along the rows, then along the columns. A running sum makes a wide
    /// average as quick as a narrow one. Only near the words where more is known now.
    /// </summary>
    private void LookAround()
    {
        for (int y = 0, at = 0; y < _high; y++)
            for (int word = 0; word < _words; word++, at++)
            {
                if (!(_more[at] || word > 0 && _more[at - 1] || word < _words - 1 && _more[at + 1])) continue;
                _wider[at] = true;
                ReadOnlySpan<float> from = _found.AsSpan(y * _wide, _wide);
                int first = word * 64, last = first + WideOf(word);
                float sum = 0;
                for (int n = -Rim; n <= Rim; n++) sum += from[Math.Clamp(first + n, 0, _wide - 1)];
                for (int x = first; x < last; x++)
                {
                    _rows[y * _wide + x] = sum / (2 * Rim + 1);
                    sum += from[Math.Min(x + Rim + 1, _wide - 1)] - from[Math.Max(x - Rim, 0)];
                }
            }
        Array.Clear(_more);
        Span<float> columns = stackalloc float[64];
        for (int word = 0; word < _words; word++)
        {
            int wide = WideOf(word), done = int.MinValue, read = -1, near = int.MinValue; // the last row for which the columns are summed up, the last one looked at, and the last one that has changed
            Span<float> sum = columns[..wide];
            for (int y = 0; y < _high; y++)
            {
                while (read < Math.Min(y + Rim, _high - 1)) if (_wider[++read * _words + word]) near = read;
                if (near < y - Rim) continue;
                if (done != y - 1)
                {
                    sum.Clear();
                    for (int n = -Rim; n <= Rim; n++) Add(sum, Row(y + n));
                }
                else
                {
                    ReadOnlySpan<float> comes = Row(y + Rim), goes = Row(y - 1 - Rim);
                    for (int x = 0; x < sum.Length; x++) sum[x] += comes[x] - goes[x];
                }
                done = y;
                Span<float> to = _around.AsSpan(y * _wide + word * 64, wide);
                for (int x = 0; x < to.Length; x++) to[x] = sum[x] / (2 * Rim + 1);
                _painted[y * _words + word] = true;
            }

            ReadOnlySpan<float> Row(int y) => _rows.AsSpan(Math.Clamp(y, 0, _high - 1) * _wide + word * 64, wide);
        }
        Array.Clear(_wider);

        static void Add(Span<float> sum, ReadOnlySpan<float> row) { for (int x = 0; x < sum.Length; x++) sum[x] += row[x]; }
    }

    /// <summary>Wisps of cloud hang over the rim of the known ground: 0 where all around is unknown, 1 a few cells further in.</summary>
    private float Clear(int cell) => _found[cell] <= 0 ? 0 : _found[cell] >= 1 && _around[cell] >= 0.94f ? 1 : _found[cell] * Math.Max(_bare[cell], Mathf.SmoothStep(0.34f, 0.94f, _around[cell]));

    // ---- Minimap ----

    private const int MostPoints = 512;     // along a side of the layer
    private const int AtOnce = 48_000;      // points that one frame may paint: about a millisecond
    private readonly int _step, _mapWide, _mapHigh; // cells of the rules for a point; the size of the layer in points
    private readonly byte[] _mapPixels, _clouds;
    private readonly bool[] _stale, _taken; // rows of cells: the minimap shows an old state; it is about to paint them
    private int _nextRow;
    private bool _painting, _repainted;

    /// <summary>Begins to paint the layer for the minimap again, or goes on with it: with less than four frames a second nobody else would. Four times a second is enough.</summary>
    public void PaintMap()
    {
        if (_painting) { PaintMore(); return; }
        _painting = true;
        _stale.CopyTo(_taken, 0);
        Array.Clear(_stale);
        PaintMore();
    }

    /// <summary>Goes on with it. Call it every frame.</summary>
    public void PaintMore()
    {
        if (!_painting) return;
        for (int left = AtOnce; _nextRow < _mapHigh && left > 0; _nextRow++)
        {
            // In between the cells of 4 m, so that the border is smooth.
            float fy = Math.Clamp((_nextRow + 0.5f) * _step / 2 - 0.5f, 0, _high - 1.001f);
            int row = (int)fy;
            if (!_taken[row] && !_taken[row + 1]) continue;
            fy -= row;
            left -= _mapWide;
            _repainted = true;
            for (int x = 0, at = _nextRow * _mapWide; x < _mapWide; x++, at++)
            {
                float fx = Math.Clamp((x + 0.5f) * _step / 2 - 0.5f, 0, _wide - 1.001f);
                int cell = row * _wide + (int)fx;
                fx -= (int)fx;
                float cover = 1 - Mathf.SmoothStep(0.35f, 0.65f, Between(_found, cell, fx, fy)), shade = Dimmed.A * (1 - Between(_sight, cell, fx, fy));
                float alpha = cover + (1 - cover) * shade, over = 1 / Math.Max(alpha, 0.001f), dark = 255 * (1 - cover) * shade;
                _mapPixels[at * 4] = (byte)((_clouds[at * 3] * cover + Dimmed.R * dark) * over);
                _mapPixels[at * 4 + 1] = (byte)((_clouds[at * 3 + 1] * cover + Dimmed.G * dark) * over);
                _mapPixels[at * 4 + 2] = (byte)((_clouds[at * 3 + 2] * cover + Dimmed.B * dark) * over);
                _mapPixels[at * 4 + 3] = (byte)(alpha * 255);
            }
        }
        if (_nextRow < _mapHigh) return;
        (_nextRow, _painting) = (0, false);
        if (!_repainted) return;
        _repainted = false;
        using Image image = Image.CreateFromData(_mapWide, _mapHigh, false, Image.Format.Rgba8, _mapPixels);
        MapLayer.Update(image);
    }

    private float Between(float[] values, int cell, float x, float y) =>
        Mathf.Lerp(Mathf.Lerp(values[cell], values[cell + 1], x), Mathf.Lerp(values[cell + _wide], values[cell + _wide + 1], x), y);

    /// <summary>The same clouds as on the battlefield, small. They stand still here.</summary>
    private void PaintClouds()
    {
        using Image picture = GD.Load<Texture2D>(Picture).GetImage();
        if (picture.IsCompressed()) picture.Decompress();
        picture.Resize(256, 256, Image.Interpolation.Lanczos);
        for (int y = 0; y < _mapHigh; y++)
            for (int x = 0; x < _mapWide; x++)
            {
                // Two pieces of the picture, one over the other as on the battlefield, so that it does not repeat.
                Color low = picture.GetPixel((x * 4 / 5 + 40) & 255, (y * 4 / 5 + 90) & 255), high = picture.GetPixel((y * 6 / 5 + 120) & 255, (x * 6 / 5 + 10) & 255);
                float light = Mathf.Lerp(low.G * (0.55f + 0.45f * low.R), high.G, Mathf.SmoothStep(0.2f, 0.7f, high.R));
                Color colour = Shade.Lerp(Lit, light);
                (_clouds[(y * _mapWide + x) * 3], _clouds[(y * _mapWide + x) * 3 + 1], _clouds[(y * _mapWide + x) * 3 + 2]) = ((byte)colour.R8, (byte)colour.G8, (byte)colour.B8);
            }
    }

    private static ImageTexture? _grain;

    /// <summary>Large soft lumps in red, fine fibres in green.</summary>
    private static ImageTexture Grain() { lock (_grains) return _grain ??= MakeGrain(); }
    private static readonly System.Threading.Lock _grains = new(); // the menu makes it beside the drawing

    private static ImageTexture MakeGrain()
    {
        const int size = 256;
        using var soft = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.012f, FractalOctaves = 4, Seed = 11 };
        using var fine = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Value, Frequency = 0.22f, FractalOctaves = 2, Seed = 12 };
        byte[] lumps = soft.GetSeamlessImage(size, size).GetData(), fibres = fine.GetSeamlessImage(size, size).GetData();
        var both = new byte[size * size * 2];
        for (int at = 0; at < size * size; at++) (both[at * 2], both[at * 2 + 1]) = (lumps[at], fibres[at]);
        Image picture = Image.CreateFromData(size, size, false, Image.Format.Rg8, both);
        picture.GenerateMipmaps();
        return Handed.Texture(picture);
    }
}
