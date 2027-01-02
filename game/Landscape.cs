using System.Numerics;
using Godot;
using TidebreakWars.Rules;
using Vector2 = Godot.Vector2;
using Vector3 = Godot.Vector3;

namespace TidebreakWars.Game;

/// <summary>Light and air of a map. Colours are web codes.</summary>
/// <param name="Sun">How the sun stands: down and around, in degrees.</param>
/// <param name="Snow">How thick snow lies on trees and rocks, 0 to 1.</param>
/// <param name="Water">The colour of the sea is multiplied by this.</param>
public sealed record Air(float[]? Sun = null, string SunColour = "ffe9c8", float SunEnergy = 2, string SkyTop = "4f7396", string SkyHorizon = "c4d2d6", float Exposure = 0.95f, float Saturation = 1, float Snow = 0, float[]? Water = null)
{
    internal static readonly System.Text.Json.JsonSerializerOptions Names = new() { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower };
}

/// <summary>
/// The ground as the player sees it, one point for each metre, over the map and the land and sea around it. It comes from
/// maps/NAME.view, which tools/maps draws together with the ground of the rules; Check proves that both say the same. A map
/// without such a file, for tests, gets a plain one made out of the ground of the rules: see PlainLand.
/// </summary>
public sealed partial class Landscape
{
    /// <summary>How far the world goes on outside the map, in m.</summary>
    public const int Beyond = 320;
    /// <summary>The size of the map in m.</summary>
    public readonly int MapWide, MapHigh;
    /// <summary>The size of the whole painted world: one point for each m, in the middle of its square.</summary>
    public readonly int Wide, High;
    public const int Materials = 8;
    /// <summary>Above the highest water. The grass of dry ground only grows here, so its green means "never floods".</summary>
    public const float FloodLine = Tide.FloodLevel / 1000f;

    /// <summary>Something that stands on the ground.</summary>
    /// <param name="Name">A model of assets/scenery, "stone", or a plant that Flora knows.</param>
    /// <param name="Sink">How deep it stands in the ground, in m.</param>
    public readonly record struct Thing(string Name, float X, float Z, float Size, float Turn, float Sink);

    /// <summary>Where something that is drawn as one thing can be, all over the map: the numbers for a map of 640 x 576 m, and more on a larger one.</summary>
    /// <param name="land">Nothing where there is no map, in the pictures of units.</param>
    public static Aabb Field(Landscape? land, Vector3 from, Vector3 size) => new(from, land == null ? size : new Vector3(
        Math.Max(size.X + Math.Max(0, land.MapWide - 640), land.MapWide + 50 - from.X), size.Y,
        Math.Max(size.Z + Math.Max(0, land.MapHigh - 576), land.MapHigh + 50 - from.Z))); // it has to reach over the last shore, or what stands there is gone when one looks along the ground

    private static readonly object _door = new();
    private static readonly Dictionary<string, Landscape> _made = [];
    /// <summary>Every match on a map uses the same ground, so one landscape for each map is enough. Only the last one is kept.</summary>
    public static Landscape Of(Map map) => _latest is { } one && ReferenceEquals(one.Title, map.Title) ? one.Land : Of(map.Title);
    // Whoever draws a unit asks some twenty times for each picture, so the last answer lies ready without a lock.
    private sealed record Latest(string Title, Landscape Land);
    private static volatile Latest? _latest;

    /// <summary>How many were made since the program began: see SelfTest.Loading.cs.</summary>
    public static int Made { get; private set; }

    /// <summary>The same without the map of the rules, which takes a while to work out. For getting ready early.</summary>
    /// <param name="title">See MapFile.All.</param>
    public static Landscape Of(string title)
    {
        lock (_door)
        {
            if (_made.TryGetValue(title, out Landscape? land)) { _latest = new Latest(title, land); return land; }
            _made.Clear();
            _latest = null;
            Made++;
            return _made[title] = new Landscape(MapFile.Plan(title).Id, title);
        }
    }

    private readonly float[] _height;
    private readonly byte[] _colour; // a WebP picture, or three bytes for each point
    private readonly bool _packed;
    /// <summary>How much of each of the eight materials of this map lies at each point: two pictures with four of them each.</summary>
    private byte[][]? _share;
    /// <summary>Which of the sixteen materials of assets/terrain they are. 255: none.</summary>
    public readonly byte[] Palette;
    public readonly Half[] Shape;  // height; the slope, wider and softer, for the shore
    private Half[]? _form;   // for the ground itself: height, how it leans to the east and to the south, and its shade, less in hollows
    public readonly Thing[] Things;
    /// <summary>How much of the sea freezes at each point, or null on a map without ice.</summary>
    public readonly byte[]? Ice;
    public readonly Air Air;
    /// <summary>The swell over this ground. The work begins when somebody asks for the first time.</summary>
    public readonly Lazy<Task<SeaField>> Swell;
    /// <summary>What grows on the floor of the sea, in the same way.</summary>
    public readonly Lazy<Task<SeaFloor>> Floor;

    /// <summary>Fields, hedges, gardens and boats: what people have made of the land. The work begins when somebody asks for the first time.</summary>
    public LandPlan Worked => _worked.Value.GetAwaiter().GetResult();
    private readonly Lazy<Task<LandPlan>> _worked;
    /// <summary>The materials, as long as the graphics card has not taken them.</summary>
    internal byte[][]? Shares => _share;
    /// <summary>The height of one point of the painted world.</summary>
    internal float PointHeight(int column, int row) => _height[row * Wide + column];
    private Texture2D? _fieldPicture;
    /// <summary>The fields for the shader: see LandPlan.Paint.</summary>
    public Texture2D FieldPicture() => _fieldPicture ??= Handed.Texture(Image.CreateFromData(Worked.PaintWide, Worked.PaintHigh, false, Image.Format.Rgba8, Worked.Paint));

    private Texture2D? _homePicture;
    /// <summary>The ground of the bases for the painter: see LandPlan.Home. A map without it gets one empty point.</summary>
    public Texture2D HomePicture() => _homePicture ??= Handed.Texture(Worked.BaseGround is { Length: > 0 } home ? Image.CreateFromData(Worked.PaintWide, Worked.PaintHigh, false, Image.Format.Rgba8, home) : Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));

    /// <summary>The name of its files.</summary>
    public readonly string Id;

    private Landscape(string id, string title)
    {
        Id = id;
        _worked = new(() => Beside.Run(() => LoadClock.Of("the land: fields and villages", () => new LandPlan(this, title))));
        Swell = new(() => Beside.Run(() => LoadClock.Of("the land: how waves run", () => new SeaField(this))));
        Floor = new(() => { byte[][]? share = _share; return Beside.Run(() => LoadClock.Of("the land: floor of the sea", () => new SeaFloor(this, share))); }); // the materials are gone when the graphics card has them
        if (NewCoast.Coast.Knows(id))
        {
            // A coast that the game has drawn itself: nothing comes from the disk.
            NewCoast.View view = NewCoast.Coast.Of(id).View;
            (Wide, High, _height, _colour, _share, Palette, Ice, Air) = (view.Wide, view.High, view.Height, view.Colour, view.Share, view.Palette, view.Ice, System.Text.Json.JsonSerializer.Deserialize<Air>(view.Look, Air.Names)!);
            (MapWide, MapHigh) = (Wide - 2 * Beyond, High - 2 * Beyond);
            Things = [.. view.Pieces.Select(p => new Thing(p.Name, p.X, p.Z, p.Size, p.Turn, p.Sink))];
            (Shape, _form) = (new Half[Wide * High * 2], new Half[Wide * High * 4]);
            LeanAll();
            return;
        }
        string path = $"res://maps/{id}.view";
        if (!Godot.FileAccess.FileExists(path))
        {
            var plain = new PlainLand(id);
            (Wide, High, _height, _colour, _share, Palette, Things, Ice, Air) = (plain.Wide, plain.High, plain.Height, plain.Colour, plain.Share, plain.Palette, plain.Things, plain.Ice, new Air());
            (MapWide, MapHigh) = (Wide - 2 * Beyond, High - 2 * Beyond);
            (Shape, _form) = (new Half[Wide * High * 2], new Half[Wide * High * 4]);
            LeanAll();
            return;
        }
        byte[] file = Godot.FileAccess.GetFileAsBytes(path);
        ViewFile drawn = ViewFile.Read(file, $"maps/{id}.view");
        (Wide, High, _colour, _share, Palette, Ice, _packed) = (drawn.Wide, drawn.High, drawn.Colour, drawn.Shares, drawn.Palette, drawn.Ice, true);
        (MapWide, MapHigh) = (Wide - 2 * Beyond, High - 2 * Beyond);
        if (MapWide < 128 || MapHigh < 128) throw new FormatException($"maps/{id}.view is too small");
        (_height, Shape, _form) = (new float[Wide * High], new Half[Wide * High * 2], new Half[Wide * High * 4]);
        Things = ReadThings(drawn.Things);
        Air = drawn.Look.Length > 0 ? System.Text.Json.JsonSerializer.Deserialize<Air>(drawn.Look, Air.Names)! : new Air();
        Parallel.For(0, High, row => { for (int n = row * Wide; n < (row + 1) * Wide; n++) _height[n] = drawn.Heights[n] / 100f; });
        Things = [.. Things.Where(t => !IsStranded(t))];
        Things = OffVents(Things, MapFile.Plan(title));
        LeanAll();
    }

    /// <summary>The colour of the ground from above.</summary>
    private Image Picture()
    {
        if (!_packed) return Image.CreateFromData(Wide, High, false, Image.Format.Rgb8, _colour);
        var picture = new Image();
        picture.LoadWebpFromBuffer(_colour);
        return picture;
    }

    // ---- What the first match on this ground makes, and every other one uses again ----

    /// <summary>The ground in pieces: what is seen, and a coarser one that throws the shadows.</summary>
    /// <param name="Coarser">How much less exact than wished they had to be: see GroundShape.Fit.</param>
    public sealed record GroundMeshes(ArrayMesh[] Seen, ArrayMesh[] Dark, float Coarser, float CoarserShadow);

    private readonly record struct Ready(GroundShape.Part[] Seen, GroundShape.Part[] Dark, float Coarser, float CoarserShadow);
    private readonly System.Threading.Lock _work = new();
    private Ready? _parts;
    private Image? _picture; // with its smaller sizes
    private MiniGround? _mini;
    private GroundMeshes? _meshes;
    private Texture2D? _formPicture, _shapePicture, _colourPicture;
    private Texture2D[]? _sharePictures;

    /// <summary>Does all of it that needs no graphics card, beside the drawing. Whoever asks for something that is not ready does it then.</summary>
    public void Prepare()
    {
        _ = _worked.Value; // the plants wait for it, so the shape of the ground comes first
        _ = Swell.Value; // beside the ground, so that a match that was prepared in the menu does not wait for it
        _ = Floor.Value;
        lock (_work)
        {
            if (_meshes == null && _parts == null)
            {
                var shape = new GroundShape(this);
                // For the shadows of the cliffs a much coarser ground, a little lower, is enough.
                float[] bend = shape.Bend(GroundShape.Allowed);
                float more = shape.Fit(bend, Budget.Ground);
                GroundShape.Part[] seen = shape.Parts(bend, h => GroundShape.Sink(h) * more, more);
                shape.Bend(GroundShape.ForShadows, bend);
                float moreShadow = shape.Fit(bend, Budget.GroundShadow);
                _parts = new Ready(seen, shape.Parts(bend, h => GroundShape.ForShadows(h) * moreShadow, moreShadow), more, moreShadow);
            }
        }
        LoadClock.Of("the land: plants", () => Planting.Of(this));
        lock (_work)
        {
            if (_mini != null && (_picture != null || _colourPicture != null)) return;
            Image picture = Picture();
            _mini ??= new MiniGround(this, picture);
            if (_colourPicture != null) { picture.Dispose(); return; }
            if (Telling.Renderer == "gl_compatibility") _worked.Value.Result.PaintInto(picture);
            picture.GenerateMipmaps();
            _picture = picture;
        }
    }

    public GroundMeshes Meshes()
    {
        if (_meshes != null) return _meshes;
        Prepare();
        Ready ready = _parts!.Value;
        _parts = null;
        return _meshes = new GroundMeshes([.. ready.Seen.Select(GroundShape.Mesh)], [.. ready.Dark.Select(GroundShape.Mesh)], ready.Coarser, ready.CoarserShadow);
    }

    /// <summary>For the minimap.</summary>
    public MiniGround Mini { get { if (_mini == null) Prepare(); return _mini!; } }

    /// <summary>The colour of the ground for the shader.</summary>
    public Texture2D ColourPicture()
    {
        if (_colourPicture != null) return _colourPicture;
        Prepare();
        _colourPicture = Handed.Texture(_picture!);
        _picture!.Dispose();
        _picture = null;
        return _colourPicture;
    }

    /// <summary>The heights and slopes for the shader.</summary>
    public Texture2D ShapePicture() => _shapePicture ??= Handed.Texture(Image.CreateFromData(Wide, High, false, Image.Format.Rgh, System.Runtime.InteropServices.MemoryMarshal.AsBytes(Shape.AsSpan())));

    /// <summary>The form of the ground for the shader. Made once: after that only the graphics card has it, because a map of 2 km has 58 MB of it.</summary>
    public Texture2D FormPicture()
    {
        _formPicture ??= Handed.Texture(Image.CreateFromData(Wide, High, false, Image.Format.Rgbah, System.Runtime.InteropServices.MemoryMarshal.AsBytes(_form.AsSpan())));
        _form = null;
        return _formPicture;
    }

    /// <summary>The materials for the shader, four in each of the two pictures. Made once, like the form.</summary>
    public Texture2D[] SharePictures()
    {
        _ = Worked; // it reads them
        _sharePictures ??= [.. _share!.Select(s => Handed.Texture(Image.CreateFromData(Wide, High, false, Image.Format.Rgba8, s)))];
        _share = null;
        return _sharePictures;
    }

    /// <summary>What follows from the heights: how the ground leans.</summary>
    private void LeanAll()
    {
        float[] near = Blur(_height, 4), wide = Blur(_height, 7);
        Parallel.For(0, High, () => new float[Wide * 6], (row, _, line) =>
        {
            Span<float> shape = line.AsSpan(0, Wide * 2), form = line.AsSpan(Wide * 2);
            for (int column = 0; column < Wide; column++)
            {
                int n = row * Wide + column;
                float height = _height[n];
                shape[column * 2] = height;
                // The sea reads the slope to find the distance to its shore. A pool pretends to be flat, so it gets no surf.
                float still = height >= 0.2f || wide[n] <= -0.15f ? 0 : Mathf.SmoothStep(0.2f, 0, height) * Mathf.SmoothStep(-0.15f, 0.12f, wide[n]);
                shape[column * 2 + 1] = SlopeOf(near, column, row) * (1 - 0.75f * still);
                // In the middle of a point the height is the number itself. Only at the rim it takes the longer way.
                Vector3 lean = column > 0 && column < Wide - 2 && row > 0 && row < High - 2 ? new Vector3(_height[n - 1] - _height[n + 1], 2, _height[n - Wide] - _height[n + Wide]).Normalized()
                    : NormalAt(column + 0.5f - Beyond, row + 0.5f - Beyond);
                (form[column * 4], form[column * 4 + 1], form[column * 4 + 2], form[column * 4 + 3]) = (height, lean.X, lean.Z, Mathf.Clamp(1 - 0.28f * (near[n] - height), 0.5f, 1.08f));
            }
            Halves.Of(shape, Shape.AsSpan(row * Wide * 2, Wide * 2));
            Halves.Of(form, _form.AsSpan(row * Wide * 4, Wide * 4));
            return line;
        }, _ => { });
    }

    private static Thing[] ReadThings(byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        var names = new string[reader.ReadByte()];
        for (int n = 0; n < names.Length; n++) names[n] = reader.ReadString();
        var things = new Thing[reader.ReadInt32()];
        for (int n = 0; n < things.Length; n++) things[n] = new Thing(names[reader.ReadByte()], reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        return things;
    }

    private const float OpenAround = 15;            // m: nearly the ring of a vent

    /// <summary>No tree stands on a vent: some vents were moved after their coast was painted, into a grove.</summary>
    private static Thing[] OffVents(Thing[] things, MapPlan plan)
    {
        (float X, float Z)[] vents = [.. plan.Vents.SelectMany(v => v.Places).SelectMany(p => p).Select(p => (p[0] / 1000f, p[1] / 1000f))];
        return [.. things.Where(t => !Flora.IsPlant(t.Name) || !Array.Exists(vents, v => (v.X - t.X) * (v.X - t.X) + (v.Z - t.Z) * (v.Z - t.Z) < OpenAround * OpenAround))];
    }

    /// <summary>What belongs to the sea and lies in a meadow: no high water comes near it. Some map files have a few, from before their land was moved.</summary>
    private bool IsStranded(Thing thing)
    {
        if (thing.Name is not ("pier" or "shipwreck" or "trawler" or "felucca")) return false;
        for (int way = 0; way < 16; way++)
            for (int far = 0; far <= 24; far += 6)
                if (HeightAt(thing.X + far * Mathf.Cos(way * Mathf.Pi / 8), thing.Z + far * Mathf.Sin(way * Mathf.Pi / 8)) < FloodLine - 0.2f) return false;
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--landmap="))) GD.Print($"     stranded: {thing.Name} at {thing.X:F0}, {thing.Z:F0}, {HeightAt(thing.X, thing.Z):F1} m high");
        return true;
    }

    /// <summary>Height of the ground at a place, in m.</summary>
    public float HeightAt(float x, float z)
    {
        float fx = Math.Clamp(x + Beyond - 0.5f, 0, Wide - 1.001f), fz = Math.Clamp(z + Beyond - 0.5f, 0, High - 1.001f);
        int column = (int)fx, row = (int)fz, at = row * Wide + column;
        fx -= column;
        fz -= row;
        return Mathf.Lerp(Mathf.Lerp(_height[at], _height[at + 1], fx), Mathf.Lerp(_height[at + Wide], _height[at + Wide + 1], fx), fz);
    }

    public Vector3 NormalAt(float x, float z, float reach = 1) => new Vector3(
        HeightAt(x - reach, z) - HeightAt(x + reach, z), 2 * reach, HeightAt(x, z - reach) - HeightAt(x, z + reach)).Normalized();

    // ---- Numbers ----

    // The average of a square around each point. A running sum makes a wide one as quick as a narrow one.
    private float[] Blur(float[] from, int reach)
    {
        // The sums of the rows need as much room as Shape, which is filled only after this.
        Half[] room = Shape;
        var done = new float[from.Length];
        float part = 1f / (2 * reach + 1);
        Parallel.For(0, High, row =>
        {
            Span<float> half = System.Runtime.InteropServices.MemoryMarshal.Cast<Half, float>(room.AsSpan());
            int start = row * Wide;
            double sum = from[start] * (double)reach;
            for (int d = 0; d <= reach; d++) sum += from[start + d];
            for (int column = 0; column < Wide; column++)
            {
                half[start + column] = (float)sum * part;
                sum += from[start + Math.Min(column + reach + 1, Wide - 1)] - from[start + Math.Max(column - reach, 0)];
            }
        });
        const int strip = 64;
        Parallel.For(0, (Wide + strip - 1) / strip, n =>
        {
            int left = n * strip, wide = Math.Min(strip, Wide - left);
            Span<double> sum = stackalloc double[wide];
            ReadOnlySpan<float> half = System.Runtime.InteropServices.MemoryMarshal.Cast<Half, float>(room.AsSpan());
            for (int d = -reach; d <= reach; d++)
                for (int c = 0; c < wide; c++) sum[c] += half[Math.Max(d, 0) * Wide + left + c];
            for (int row = 0; row < High; row++)
            {
                int first = Math.Max(row - reach, 0) * Wide + left, next = Math.Min(row + reach + 1, High - 1) * Wide + left;
                int c = 0;
                for (; c + Vector<float>.Count <= wide; c += Vector<float>.Count)
                {
                    // Several beside each other at once: the same sums.
                    var low = new Vector<double>(sum[c..]);
                    var high = new Vector<double>(sum[(c + Vector<double>.Count)..]);
                    (Vector.Narrow(low, high) * part).CopyTo(done, row * Wide + left + c);
                    Vector.Widen(new Vector<float>(half[(next + c)..]) - new Vector<float>(half[(first + c)..]), out Vector<double> more, out Vector<double> evenMore);
                    (low + more).CopyTo(sum[c..]);
                    (high + evenMore).CopyTo(sum[(c + Vector<double>.Count)..]);
                }
                for (; c < wide; c++)
                {
                    done[row * Wide + left + c] = (float)sum[c] * part;
                    sum[c] += half[next + c] - half[first + c];
                }
            }
        });
        return done;
    }

    private float SlopeOf(float[] height, int column, int row)
    {
        int left = Math.Max(column - 1, 0), right = Math.Min(column + 1, Wide - 1), up = Math.Max(row - 1, 0), down = Math.Min(row + 1, High - 1);
        float dx = (height[row * Wide + right] - height[row * Wide + left]) / 2, dz = (height[down * Wide + column] - height[up * Wide + column]) / 2;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Smooth noise from about -1 to 1.</summary>
    public static float Noise(float x, float z, float size, int seed)
    {
        x = x / size + seed * 37.31f;
        z = z / size - seed * 19.77f;
        int cx = (int)MathF.Floor(x), cz = (int)MathF.Floor(z);
        float fx = x - cx, fz = z - cz;
        float sx = fx * fx * fx * (fx * (fx * 6 - 15) + 10), sz = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        return 1.5f * Mathf.Lerp(
            Mathf.Lerp(Lean(cx, cz, fx, fz), Lean(cx + 1, cz, fx - 1, fz), sx),
            Mathf.Lerp(Lean(cx, cz + 1, fx, fz - 1), Lean(cx + 1, cz + 1, fx - 1, fz - 1), sx), sz);
    }

    private static float Lean(int cx, int cz, float dx, float dz)
    {
        uint hash = (uint)(cx * 374761393 + cz * 668265263);
        hash = (hash ^ hash >> 13) * 1274126177;
        (float sin, float cos) = MathF.SinCos((hash ^ hash >> 16) % 6283 / 1000f);
        return cos * dx + sin * dz;
    }

    // ---- Proof ----

    /// <summary>Compares the picture with the rules, cell by cell. Gives a list of what a player would misread.</summary>
    public List<string> Check(Map map)
    {
        int dryButFloods = 0, wetButSafe = 0, off = 0, level = 0, sail = 0;
        float worst = 0;
        if ((MapWide, MapHigh) != (map.Wide * 2, map.High * 2)) return [$"the landscape is {MapWide} x {MapHigh} m and the map {map.Wide * 2} x {map.High * 2} m"];
        for (int cell = 0; cell < map.Cells; cell++)
        {
            if (!map.Has(cell)) continue;
            float x = map.CentreX(cell) / 1000f, z = map.CentreY(cell) / 1000f, seen = HeightAt(x, z), real = map.Ground[cell] / 1000f;
            // Along a cliff the picture may be one cell off: a tank is three cells long. So only count what no neighbour explains.
            if (seen > FloodLine && !Around(map, cell, c => map.NeverCloses(Mover.Tank, c))) dryButFloods++;
            if (real > FloodLine && seen < FloodLine - 0.4f && !Around(map, cell, c => !map.NeverCloses(Mover.Tank, c))) wetButSafe++;
            // At Ebb the colour of the water shows where ships fit. Under a bridge and under ice the player sees something else.
            bool deep = map.IsClosed(Mover.Ship, cell, 0) == false;
            if (!map.IsDeck(cell) && !map.IsIce(cell) && deep != seen < -Map.ShipDraft / 1000f && !Around(map, cell, c => map.IsClosed(Mover.Ship, c, 0) == deep, 2)) sail++;
            if (!map.CanPark(Mover.Tank, cell)) continue;
            level++;
            float gap = Math.Max(seen - Highest(map, cell), -seen - Highest(map, cell, -1));
            worst = Math.Max(worst, gap);
            if (gap > 1) off++;
        }
        var wrong = new List<string>();
        if (_height.Any(h => !float.IsFinite(h)) || Shape.Any(s => !Half.IsFinite(s))) wrong.Add("the landscape has broken numbers");
        if (dryButFloods > 5) wrong.Add($"{dryButFloods} cells look dry but flood");
        if (wetButSafe > 5) wrong.Add($"{wetButSafe} cells look flooded but are safe");
        if (sail > 60) wrong.Add($"{sail} cells show the wrong depth for ships");
        if (off > level / 800) wrong.Add($"{off} of {level} level cells are more than 1 m off, worst {worst:F1} m");
        GD.Print($"     landscape: look dry but flood {dryButFloods}, look flooded but safe {wetButSafe}, wrong depth for ships {sail}, more than 1 m off {off} of {level}, worst {worst:F1} m");
        return wrong;
    }

    // The highest ground of a cell and the eight around it, in m. With -1 the lowest, as a negative number.
    private static float Highest(Map map, int cell, int sign = 1)
    {
        int best = int.MinValue;
        Around(map, cell, c => { best = Math.Max(best, sign * map.Ground[c]); return false; });
        return best / 1000f;
    }

    /// <summary>Whether a cell close by is like this.</summary>
    private static bool Around(Map map, int cell, Func<int, bool> like, int reach = 1)
    {
        int x = cell % map.Width, y = cell / map.Width;
        for (int cy = Math.Max(0, y - reach); cy <= Math.Min(map.Height - 1, y + reach); cy++)
            for (int cx = Math.Max(0, x - reach); cx <= Math.Min(map.Width - 1, x + reach); cx++)
                if (like(cy * map.Width + cx)) return true;
        return false;
    }
}
