using System.IO.Compression;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The light that comes from around, worked out in Blender by tools/blender/light.py: how much of the sky each place sees, and what sunlight cliffs, rocks and walls
/// throw back. The land of a map has a picture of it (maps/NAME.light). Whatever can fall has a stamp of its own (maps/things.light), which is laid on the land where it
/// stands and taken away with it, over about a second. So a broken house leaves no dark place behind. Trees have no stamp: they shade the ground by a simple rule.
/// <para>The map is cut into squares, as in <see cref="Trails"/>, and only those where something has changed cost work. They are put together beside the drawing.</para>
/// </summary>
public sealed partial class GroundLight : Node
{
    public const int Square = 160;
    private const int Side = Square + 2, Fine = 2; // Fine: m for each point of the land's picture
    private const float Between = 0.08f, Step = 0.22f; // seconds from one step of a change to the next, and how much of it each does
    private const float Canopy = 0.42f;            // how much of the sky the middle of a tree hides

    /// <summary>The light around one thing. Bytes: the sky, then what comes back with the sun in the east, south, west and north.</summary>
    private sealed record Stamp(float Half, Vector3 Tint, byte[] Planes);
    /// <summary>Where one lies. Turn: as the thing stands.</summary>
    private readonly record struct Laid(Stamp Stamp, Vector2 Place, float Turn, float Size);

    private static readonly Lazy<Dictionary<string, Stamp>> _stamps = new(ReadStamps);
    private static int _cells;

    /// <summary>Reads the stamps, beside everything else and before the first match.</summary>
    public static void Prepare() => Beside.Run(() => _stamps.Value);

    private static Dictionary<string, Stamp> ReadStamps()
    {
        var all = new Dictionary<string, Stamp>();
        byte[] packed = Godot.FileAccess.GetFileAsBytes("res://maps/things.light");
        if (packed.Length == 0) return all;
        using var reader = new BinaryReader(new BufferedStream(new GZipStream(new MemoryStream(packed), CompressionMode.Decompress), 1 << 16));
        if (reader.ReadUInt32() != 0x4554494C) throw new FormatException("maps/things.light is something else");
        int many = reader.ReadUInt16();
        _cells = reader.ReadUInt16();
        for (int n = 0; n < many; n++)
        {
            string name = new([.. reader.ReadBytes(reader.ReadByte()).Select(b => (char)b)]);
            float half = reader.ReadSingle();
            var tint = new Vector3(reader.ReadByte(), reader.ReadByte(), reader.ReadByte()) / 255;
            all[name] = new Stamp(half, tint, reader.ReadBytes(_cells * _cells * 5));
        }
        return all;
    }

    private readonly Landscape _land;
    private readonly Scenery? _scenery;
    private readonly int _across, _down, _wide, _high;
    private readonly byte[]? _base;                 // the picture of the land, four bytes for each 2 m of the world
    private readonly Texture2DArray _texture;
    private readonly byte[][] _shown;               // as it is drawn now
    private readonly byte[]?[] _wanted;             // as it should be, while it changes
    private readonly List<Laid>[] _houses;          // those that belong to the land, for each square that they reach
    private readonly Dictionary<int, (string Model, Laid Laid, long Seen)> _built = [];
    private readonly HashSet<int> _stale = [];
    private readonly float _sunYaw;
    private Task<(int Square, byte[] Target, byte[] Next, bool Ends)>? _work;
    private readonly HashSet<int> _changing = [];
    private double _pause;
    private long _now;
    private static GroundLight? _newest;

    /// <summary>For tests: how much of the sky a place sees now, 0 to 1.</summary>
    public float SkyAt(Vector3 place)
    {
        Begin();
        int x = Math.Clamp((int)place.X, 0, _land.MapWide - 1), z = Math.Clamp((int)place.Z, 0, _land.MapHigh - 1);
        return _shown[z / Square * _across + x / Square][((z % Square + 1) * Side + x % Square + 1) * 4 + 3] / 255f;
    }

    /// <summary>For tests: whether something still changes.</summary>
    public bool Rests => _stale.Count == 0 && _changing.Count == 0 && _work == null;

    public GroundLight(Landscape land, Scenery? scenery, float sunYaw)
    {
        (_land, _scenery, _sunYaw) = (land, scenery, sunYaw);
        (_across, _down) = ((land.MapWide + Square - 1) / Square, (land.MapHigh + Square - 1) / Square);
        (_wide, _high) = (land.Wide / Fine, land.High / Fine);
        byte[] packed = Godot.FileAccess.FileExists($"res://maps/{land.Id}.light") ? Godot.FileAccess.GetFileAsBytes($"res://maps/{land.Id}.light") : [];
        if (packed.Length > 0)
        {
            using var picture = new Image();
            if (picture.LoadWebpFromBuffer(packed) == Error.Ok && (picture.GetWidth(), picture.GetHeight()) == (_wide, _high))
            {
                picture.Convert(Image.Format.Rgba8);
                _base = picture.GetData();
            }
            else GD.PushWarning($"maps/{land.Id}.light does not fit its map: tools/blender/light.py land {land.Id}"); // no text
        }
        int all = _across * _down;
        (_shown, _wanted, _houses) = (new byte[all][], new byte[]?[all], [.. Enumerable.Range(0, all).Select(_ => new List<Laid>())]);
        if (scenery != null)
            foreach (Landscape.Thing thing in land.Things)
                if (thing.Size >= 0.45f && _stamps.Value.TryGetValue(thing.Name, out Stamp? stamp))
                {
                    var laid = new Laid(stamp, new Vector2(thing.X, thing.Z), thing.Turn, thing.Size);
                    foreach (int square in Under(laid)) _houses[square].Add(laid);
                }
        // How a match begins depends on the land alone, and nobody writes into these: each change makes new ones. So the next match on it has them already.
        bool stands = scenery != null;
        if (_kept is { } kept && ReferenceEquals(kept.Land, land) && kept.Stands == stands) _begins = Task.FromResult(kept.Shown);
        // Beside everything else that the loading of a match does. The first picture takes it.
        List<Laid>[] stand = [.. _houses.Select(h => new List<Laid>(h))];
        _begins ??= Beside.Run(() =>
        {
            var made = new byte[all][];
            Parallel.For(0, all, square => made[square] = Compose(square, stand[square], []));
            _kept = new Kept(land, stands, made);
            return made;
        });
        _texture = new Texture2DArray();
    }

    private Task<byte[][]>? _begins;
    private sealed record Kept(Landscape Land, bool Stands, byte[][] Shown);
    private static volatile Kept? _kept;
    [ThreadStatic] private static Vector4[]? _light; // working memory of Compose

    /// <summary>What the loading has worked out goes to the graphics card.</summary>
    private void Begin()
    {
        if (_begins == null) return;
        _begins.Result.CopyTo(_shown, 0);
        _begins = null;
        _texture.CreateFromImages([.. _shown.Select(s => Image.CreateFromData(Side, Side, false, Image.Format.Rgba8, s))]);
        if (_newest == this) RenderingServer.GlobalShaderParameterSet(Telling.Name("around_map"), _texture);
    }

    public override void _EnterTree()
    {
        _newest = this;
        if (_begins == null) RenderingServer.GlobalShaderParameterSet(Telling.Name("around_map"), _texture);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("around_size"), new Vector2(_land.MapWide, _land.MapHigh));
        Shine(default, 0);
    }

    public override void _ExitTree()
    {
        if (_newest != this) return;
        _newest = null;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("around_back"), Vector4.Zero); // the armoury and the map of the war have none
    }

    /// <summary>Development only, --no-around: as before.</summary>
    private static readonly bool _never = OS.GetCmdlineUserArgs().Contains("--no-around");

    /// <summary>The light of the sun at this moment. It comes back from where the sun of the map stands: at night, when the moon is somewhere else, nothing does.</summary>
    public void Shine(Color light, float yaw)
    {
        float fits = Math.Max(0, Mathf.Cos(yaw - _sunYaw));
        RenderingServer.GlobalShaderParameterSet(Telling.Name("around_back"), new Vector4(light.R * fits, light.G * fits, light.B * fits, _never ? 0 : _across));
    }

    // ---- What stands and falls ----

    private IEnumerable<int> Under(Laid laid)
    {
        float reach = laid.Stamp.Half * laid.Size * 1.42f;
        return Under(laid.Place, reach);
    }

    private IEnumerable<int> Under(Vector2 place, float reach)
    {
        int left = Math.Max(0, (int)((place.X - reach - 1) / Square)), right = Math.Min(_across - 1, (int)((place.X + reach + 1) / Square));
        int top = Math.Max(0, (int)((place.Y - reach - 1) / Square)), end = Math.Min(_down - 1, (int)((place.Y + reach + 1) / Square));
        for (int z = top; z <= end; z++) for (int x = left; x <= right; x++) yield return z * _across + x;
    }

    /// <summary>A building of a player stands here. Call it with each picture: who is not named any more has fallen.</summary>
    public void Stands(int slot, string model, Vector3 place, float heading)
    {
        var at = new Vector2(place.X, place.Z);
        if (_built.TryGetValue(slot, out var known) && known.Model == model && known.Laid.Place == at && known.Laid.Turn == heading) { _built[slot] = known with { Seen = _now }; return; }
        if (!_stamps.Value.TryGetValue(model, out Stamp? stamp)) return;
        if (known.Laid.Stamp != null) _stale.UnionWith(Under(known.Laid));
        var laid = new Laid(stamp, at, heading, 1);
        _built[slot] = (model, laid, _now);
        _stale.UnionWith(Under(laid));
    }

    /// <summary>A house of the land has fallen: everything that stood in this place goes.</summary>
    public void Falls(Vector3 place)
    {
        var at = new Vector2(place.X, place.Z);
        foreach (int square in Under(at, 60))
            if (_houses[square].RemoveAll(l => l.Place.DistanceSquaredTo(at) < 0.25f) > 0) _stale.Add(square);
    }

    /// <summary>Trees around here lie down.</summary>
    public void Thins(Vector3 place, float reach) => _stale.UnionWith(Under(new Vector2(place.X, place.Z), reach + 6));

    private readonly List<int> _gone = [];

    public override void _Process(double delta)
    {
        Begin();
        // Who was not drawn with the last picture is gone.
        foreach ((int slot, var built) in _built) if (built.Seen < _now) _gone.Add(slot);
        foreach (int slot in _gone) { _stale.UnionWith(Under(_built[slot].Laid)); _built.Remove(slot); }
        _gone.Clear();
        _now++;

        if (_work is { IsCompleted: true } done)
        {
            (int square, byte[] target, byte[] next, bool ends) = done.Result;
            _work = null;
            if (_kept?.Shown[square] != _shown[square]) _spare = _shown[square]; // the next step is written into it, if the next match on this map does not want it
            (_shown[square], _wanted[square]) = (next, target);
            if (ends) _changing.Remove(square); else _changing.Add(square);
            using Image picture = Image.CreateFromData(Side, Side, false, Image.Format.Rgba8, next);
            _texture.UpdateLayer(picture, square);
        }
        _pause -= delta;
        if (_work != null || _pause > 0 && _stale.Count == 0) return;
        if (_stale.Count > 0)
        {
            int square = _stale.First();
            _stale.Remove(square);
            List<Laid> houses = [.. _houses[square]], built = [.. _built.Values.Select(b => b.Laid).Where(l => Under(l).Contains(square))];
            byte[] shown = _shown[square], next = Spare();
            _work = Beside.Run(() => Nearer(next, square, shown, Compose(square, houses, built)));
        }
        else if (_changing.Count > 0)
        {
            int square = _changing.MinBy(s => (s * 7 + _now) % 1009);
            byte[] shown = _shown[square], target = _wanted[square]!, next = Spare();
            _work = Beside.Run(() => Nearer(next, square, shown, target));
            _pause = Between / _changing.Count;
        }
    }

    private byte[]? _spare;
    private byte[] Spare() => Interlocked.Exchange(ref _spare, null) ?? new byte[Side * Side * 4];

    // One step from what is shown to what should be.
    private static (int, byte[], byte[], bool) Nearer(byte[] next, int square, byte[] shown, byte[] target)
    {
        bool ends = true;
        for (int n = 0; n < next.Length; n++)
        {
            int off = target[n] - shown[n];
            int by = Math.Abs(off) <= 4 ? off : (int)(off * Step) is var some && some == 0 ? Math.Sign(off) : some;
            next[n] = (byte)(shown[n] + by);
            ends &= by == off;
        }
        return (square, target, next, ends);
    }

    // ---- Putting it together ----

    private byte[] Compose(int square, List<Laid> houses, List<Laid> built)
    {
        int left = square % _across * Square - 1, top = square / _across * Square - 1;
        Vector4[] light = _light ??= new Vector4[Side * Side]; // x, y, z: what comes back, in parts of the sun; w: the sky
        for (int row = 0; row < Side; row++)
            for (int column = 0; column < Side; column++) light[row * Side + column] = Land(left + column + 0.5f, top + row + 0.5f);
        foreach (Laid laid in houses) Lay(laid);
        foreach (Laid laid in built) Lay(laid);
        _scenery?.EachTree(new Rect2(left - 6, top - 6, Side + 12, Side + 12), Shade);
        var bytes = new byte[Side * Side * 4];
        for (int n = 0; n < light.Length; n++)
        {
            Vector4 one = light[n];
            bytes[n * 4] = Rooted(one.X);
            bytes[n * 4 + 1] = Rooted(one.Y);
            bytes[n * 4 + 2] = Rooted(one.Z);
            bytes[n * 4 + 3] = (byte)(Math.Clamp(one.W, 0.12f, 1) * 255 + 0.5f);
        }
        return bytes;
        static byte Rooted(float back) => (byte)(Math.Sqrt(Math.Clamp(back * 2, 0, 1)) * 255 + 0.5);

        void Lay(Laid laid)
        {
            float half = laid.Stamp.Half * laid.Size, reach = half * 1.42f, sin = Mathf.Sin(laid.Turn), cos = Mathf.Cos(laid.Turn);
            // The sun as the thing sees it: from which of its four sides.
            float sunny = _sunYaw - laid.Turn, east = Mathf.Sin(sunny), south = Mathf.Cos(sunny);
            Vector4 sides = new(east > 0 ? east * east : 0, south > 0 ? south * south : 0, east < 0 ? east * east : 0, south < 0 ? south * south : 0);
            byte[] planes = laid.Stamp.Planes;
            int all = _cells * _cells;
            for (int row = Math.Max(0, (int)(laid.Place.Y - reach) - top); row < Math.Min(Side, laid.Place.Y + reach - top); row++)
                for (int column = Math.Max(0, (int)(laid.Place.X - reach) - left); column < Math.Min(Side, laid.Place.X + reach - left); column++)
                {
                    float x = left + column + 0.5f - laid.Place.X, z = top + row + 0.5f - laid.Place.Y;
                    float u = ((x * cos - z * sin) / half * 0.5f + 0.5f) * _cells - 0.5f, v = ((x * sin + z * cos) / half * 0.5f + 0.5f) * _cells - 0.5f;
                    if (u < 0 || v < 0 || u >= _cells - 1 || v >= _cells - 1) continue;
                    int at = (int)v * _cells + (int)u;
                    float fu = u - (int)u, fv = v - (int)v;
                    float Of(int plane) { int n = plane * all + at; return (planes[n] * (1 - fu) + planes[n + 1] * fu) * (1 - fv) + (planes[n + _cells] * (1 - fu) + planes[n + _cells + 1] * fu) * fv; }
                    ref Vector4 here = ref light[row * Side + column];
                    float back = 0;
                    for (int side = 0; side < 4; side++) if (sides[side] > 0.001f) { float some = Of(side + 1) / 255; back += sides[side] * some * some * 0.5f; }
                    here = new Vector4(here.X + back * laid.Stamp.Tint.X, here.Y + back * laid.Stamp.Tint.Y, here.Z + back * laid.Stamp.Tint.Z, here.W * Of(0) / 255);
                }
        }

        void Shade(Vector2 place, float high)
        {
            float reach = Math.Clamp(high * 0.55f, 1.5f, 6);
            for (int row = Math.Max(0, (int)(place.Y - reach) - top); row < Math.Min(Side, place.Y + reach - top); row++)
                for (int column = Math.Max(0, (int)(place.X - reach) - left); column < Math.Min(Side, place.X + reach - left); column++)
                {
                    float x = left + column + 0.5f - place.X, z = top + row + 0.5f - place.Y, near = 1 - (x * x + z * z) / (reach * reach);
                    if (near > 0) light[row * Side + column].W *= 1 - Canopy * near;
                }
        }
    }

    private Vector4 Land(float x, float z)
    {
        if (_base == null) return new Vector4(0, 0, 0, 1);
        float u = Math.Clamp((x + Landscape.Beyond) / Fine - 0.5f, 0, _wide - 1.001f), v = Math.Clamp((z + Landscape.Beyond) / Fine - 0.5f, 0, _high - 1.001f);
        int column = (int)u, row = (int)v, at = (row * _wide + column) * 4, below = at + _wide * 4;
        u -= column;
        v -= row;
        float Of(int n) => ((_base[at + n] * (1 - u) + _base[at + 4 + n] * u) * (1 - v) + (_base[below + n] * (1 - u) + _base[below + 4 + n] * u) * v) / 255;
        (float red, float green, float blue) = (Of(0), Of(1), Of(2));
        return new Vector4(red * red * 0.5f, green * green * 0.5f, blue * blue * 0.5f, Of(3));
    }
}
