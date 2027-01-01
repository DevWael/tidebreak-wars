using System.Runtime.InteropServices;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The ground, painted once. What does not change while one plays (the colour of the map, the grains of up to three materials, their bumps) takes up to 28 looks into
/// pictures for one point. So the graphics card paints it into pages when a part of the ground comes into view, a few in each picture, and ground_pages.gdshader only
/// reads them. The sea, tracks, snow, clouds and lamps change, so they stay outside.
/// <para>
/// A page has 256 x 256 points. Level 0 has 128 points for each m, and each level after it half as many: 2 m of ground in a page, then 4, 8 and so on. A page of a coarser level lies
/// under each finer one, so there is always something to show: after a jump of the camera the ground is soft for some pictures and then sharp.
/// </para>
/// </summary>
public sealed partial class GroundPages : Node
{
    private const int Levels = 10, Side = 256, Rim = 2, Whole = Side + 2 * Rim, Window = 64;
    private const float Finest = 128;             // points for each m at level 0
    private const int EachPicture = 12, Ahead = 4; // work for one picture: of what is seen, and of what lies beside it. A page is 1, one from near with all its small things 2
    private const float Sharper = 0.75f;           // a page is read once more, which makes it softer: so it is painted a little sharper

    // ---- What the graphics card has: once for the whole program ----

    private static RenderingDevice? _card;
    private static Rid _shader, _pipeline, _sampler, _edge;
    private static Rid[] _pictures = [];      // colour, form, list
    private static readonly Texture2DArrayRD[] _shown = [new(), new(), new()];
    private static int _room;                 // pages
    private static GroundPages? _owner;       // after a jump in a replay the new battle comes before the old one goes
    private static bool _broken;

    /// <summary>So many pages for a picture with so many lines. 1 page is 0.68 MB.</summary>
    private static int RoomFor(float lines) => _wish > 0 ? _wish : lines <= 1100 ? 256 : lines <= 1500 ? 352 : 512;

    /// <summary>MB that the pages take.</summary>
    public static double Memory => _room * (double)(Whole * Whole * 5 / 4 * 8) / (1 << 20);

    /// <summary>Makes the program that paints ready, once and before it is needed.</summary>
    public static void Prepare() => RenderingServer.CallOnRenderThread(Callable.From(Make));

    private static void Make()
    {
        if (_card != null || _broken || RenderingServer.GetRenderingDevice() is not { } card) return;
        _broken = true; // until everything has worked
        using var file = GD.Load<RDShaderFile>("res://ground_paint.glsl");
        if (_fails != "shader") _shader = card.ShaderCreateFromSpirV(file.GetSpirV()); // no text
        if (!_shader.IsValid) { Say(); return; }
        if (_fails != "pipeline") _pipeline = card.ComputePipelineCreate(_shader); // no text
        if (!_pipeline.IsValid) { card.FreeRid(_shader); Say(); return; }
        RDSamplerState Reads(RenderingDevice.SamplerRepeatMode edge) => new() { MagFilter = RenderingDevice.SamplerFilter.Linear, MinFilter = RenderingDevice.SamplerFilter.Linear, MipFilter = RenderingDevice.SamplerFilter.Linear, RepeatU = edge, RepeatV = edge };
        (_sampler, _edge) = (card.SamplerCreate(Reads(RenderingDevice.SamplerRepeatMode.Repeat)), card.SamplerCreate(Reads(RenderingDevice.SamplerRepeatMode.ClampToEdge)));
        (_card, _broken) = (card, false);
    }

    /// <summary>Development only, --fail-paint=shader, pipeline, memory or empty: as on a graphics card where the painting goes wrong there.</summary>
    private static readonly string _fails = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--fail-paint=")) is { } wish ? wish[13..] : "";
    private static void Say() => GD.Print("The ground cannot be painted into pages here. It is worked out for each picture, as before."); // no text

    /// <summary>Painting does not work on this graphics card: the ground is worked out for each point again, for as long as the game runs.</summary>
    private static void GiveUp() { _broken = true; Say(); Leave(); }

    // A graphics card could take every order and yet paint nothing, and then the ground would be black. So the first page is looked at once. The pictures begin empty, and no ground is.
    private static bool _checked;
    private static void LookAtFirst(RenderingDevice card, int layer)
    {
        if (_checked) return;
        _checked = true;
        card.TextureGetDataAsync(_pictures[0], (uint)layer, Callable.From((byte[] page) => { if (_card != null && page.AsSpan().IndexOfAnyExcept((byte)0) < 0) GiveUp(); }));
    }

    /// <summary>The program ends: nothing of it stays on the graphics card.</summary>
    public static void Leave() => RenderingServer.CallOnRenderThread(Callable.From(() =>
    {
        if (_card is not { } card) return;
        _card = null;
        foreach (Texture2DArrayRD shown in _shown) shown.TextureRdRid = default;
        if (_owner is { _reads.IsValid: true } owner && card.UniformSetIsValid(owner._reads)) card.FreeRid(owner._reads);
        foreach (Rid thing in (Rid[])[.. _pictures, _sampler, _edge, _pipeline, _shader]) if (thing.IsValid) card.FreeRid(thing);
        (_pictures, _sizes, _room) = ([], [], 0);
    }));

    private static void MakeRoom(int pages)
    {
        if (_card is not { } card || pages <= _room) return;
        Rid[] old = _pictures;
        Rid Of(int side, int layers, uint sizes, bool painted) => card.TextureCreate(new RDTextureFormat
        {
            TextureType = RenderingDevice.TextureType.Type2DArray, Format = RenderingDevice.DataFormat.R8G8B8A8Unorm, Width = (uint)side, Height = (uint)side, ArrayLayers = (uint)layers, Mipmaps = sizes,
            UsageBits = RenderingDevice.TextureUsageBits.SamplingBit | (painted ? RenderingDevice.TextureUsageBits.StorageBit | RenderingDevice.TextureUsageBits.CanCopyFromBit | RenderingDevice.TextureUsageBits.CanCopyToBit : RenderingDevice.TextureUsageBits.CanUpdateBit),
        }, new RDTextureView());
        _pictures = _fails == "memory" ? [default, default, default] : [Of(Whole, pages, 2, true), Of(Whole, pages, 2, true), Of(Window, Levels, 1, false)]; // no text
        if (_pictures.Any(p => !p.IsValid)) { foreach (Rid picture in old) card.FreeRid(picture); GiveUp(); return; }
        if (!_checked) card.TextureClear(_pictures[0], new Color(0, 0, 0, 0), 0, 2, 0, (uint)pages);
        // One set for each of the two sizes of a page.
        _sizes = [.. Enumerable.Range(0, 2).Select(size => card.UniformSetCreate([.. Enumerable.Range(0, 2).Select(n =>
        {
            var place = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = n };
            place.AddId(card.TextureCreateSharedFromSlice(new RDTextureView(), _pictures[n], 0, (uint)size, 1, RenderingDevice.TextureSliceType.Slice2DArray));
            return place;
        })], _shader, 1))];
        for (int n = 0; n < 3; n++) _shown[n].TextureRdRid = _pictures[n];
        _room = pages;
        foreach (Rid picture in old) card.FreeRid(picture); // what was made of it goes with it
    }

    private static Rid[] _sizes = [];

    // ---- What one battle shows ----

    private readonly record struct Page(int Level, int X, int Z);
    private sealed class Lies { public int Layer; public long Wanted; }

    private readonly Terrain _terrain;
    private readonly Landscape _land;
    private readonly ShaderMaterial _paint;
    private readonly int _home; // the row of this coast in ground_home.gdshaderinc
    private readonly Dictionary<Page, Lies> _there = [];
    private readonly Stack<int> _free = new();
    private readonly List<(float Order, Page Page)> _missing = [];
    private readonly byte[][] _lists = [.. Enumerable.Range(0, Levels).Select(_ => new byte[Window * Window * 4])];
    private readonly float[][] _low = new float[Levels][], _high = new float[Levels][]; // of the ground under each page of 32 m and more
    private readonly uint[] _next = new uint[Levels * Window * Window];
    private readonly HashSet<Page> _asked = [];
    private Rid _reads;
    private bool _first = true, _stale = true;
    private long _now;
    private float _coarser;                     // when a view needs more pages than there are

    /// <summary>For the speed test, tools and tests: pages of the last view that were wanted, and that were painted since the beginning.</summary>
    public int Wanted { get; private set; }
    public long Painted { get; private set; }
    public int Missing => _missing.Count;
    /// <summary>The ground is read from pages now, and not worked out for each point.</summary>
    public bool Works { get; private set; }
    /// <summary>Development only, --bare-ground: without stones, blades and the rest, to compare it with --live.</summary>
    private static readonly bool _bare = OS.GetCmdlineUserArgs().Contains("--bare-ground");
    /// <summary>--old-ground (or --live): the ground is worked out for each picture as before, to compare the two on one computer.</summary>
    private static readonly bool _never = OS.GetCmdlineUserArgs().Any(a => a is "--live" or "--old-ground");
    /// <summary>Development only, --page-lines=1440: as many pages as for a picture with so many lines, to count them with a small window.</summary>
    private static readonly float _lines = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--page-lines=")) is { } wish ? wish[13..].ToFloat() : 0;
    // A tool that takes one picture after a jump cannot wait for the pages.
    /// <summary>Development only, --page-room=900: so many pages. The inspection looks at one place from many sides, and painting is slow without a graphics card.</summary>
    private static readonly int _wish = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--page-room=")) is { } wish ? wish[12..].ToInt() : 0;
    private static readonly bool _atOnce = OS.GetCmdlineUserArgs() is { Length: > 0 } words && !words.Contains("--speedtest") && !words.Contains("--bit-by-bit"); // --bit-by-bit: as for a player

    public GroundPages(Terrain terrain, ShaderMaterial paint)
    {
        (_terrain, _land, _paint) = (terrain, terrain.Land, paint);
        _home = OS.GetCmdlineUserArgs().Contains("--bare-home") ? -1 : HomeStyle.Of(_land.Id).Number; // development only: without it, to compare
        Prepare();
        Measure();
    }

    public override void _EnterTree() => RenderingServer.FramePreDraw += Look;
    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Look;
        if (_owner == this) _owner = null;
        Rid reads = _reads;
        if (reads.IsValid) RenderingServer.CallOnRenderThread(Callable.From(() => { if (_card is { } card && card.UniformSetIsValid(reads)) card.FreeRid(reads); }));
    }

    // The height of the ground under each page, so that one knows which are in view.
    private void Measure()
    {
        const int smallest = 4; // level of the pages of 32 m
        int across = Math.Max(_land.Wide, _land.High);
        for (int level = smallest; level < Levels; level++)
        {
            int side = 2 << level, many = (across + side - 1) / side;
            float[] low = _low[level] = new float[many * many], high = _high[level] = new float[many * many];
            Array.Fill(low, float.MaxValue);
            Array.Fill(high, float.MinValue);
            if (level == smallest)
                Parallel.For(0, many, z =>
                {
                    for (int row = z * side; row < Math.Min((z + 1) * side, _land.High); row++)
                        for (int column = 0; column < _land.Wide; column++)
                        {
                            float at = (float)_land.Shape[(row * _land.Wide + column) * 2];
                            ref float least = ref low[z * many + column / side], most = ref high[z * many + column / side];
                            (least, most) = (Math.Min(least, at), Math.Max(most, at));
                        }
                });
            else
            {
                int before = (across + side / 2 - 1) / (side / 2);
                for (int n = 0; n < before * before; n++)
                {
                    int to = n / before / 2 * many + n % before / 2;
                    (low[to], high[to]) = (Math.Min(low[to], _low[level - 1][n]), Math.Max(high[to], _high[level - 1][n]));
                }
            }
        }
        _least = smallest;
        _most = across;
    }

    private int _least, _most;

    /// <summary>ms of the processor for the last picture, without the painting itself.</summary>
    public double Cost { get; private set; }

    private void Look()
    {
        long from = System.Diagnostics.Stopwatch.GetTimestamp();
        Choose();
        Cost = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    }

    private void Choose()
    {
        if (GetViewport().Disable3D) return; // no picture of the land is drawn: the inspection while it waits
        bool can = _card != null && !_never && !_terrain.Dived && GetViewport().GetCamera3D() is { } eye && Watch(eye);
        if (can == Works) return;
        Works = can;
        _paint.Shader = can ? _pages : _live;
    }

    private static readonly Shader _live = GD.Load<Shader>("res://ground.gdshader"), _pages = GD.Load<Shader>("res://ground_pages.gdshader");

    private Plane[] _sides = [];
    private Vector3 _eye, _ahead;
    private float _fit;

    private (Transform3D Eye, float Lens, float Lines, float Coarser) _looked;

    private bool Watch(Camera3D eye)
    {
        if (_owner != this)
        {
            _owner = this;
            _there.Clear();
            (_first, _stale) = (true, true);
            for (int n = 0; n < 3; n++) _paint.Tell(_names[n], _shown[n]);
        }
        Viewport view = GetViewport();
        float lines = Math.Min(2200, view.GetVisibleRect().Size.Y * view.GetScreenTransform().Scale.Y * view.Scaling3DScale);
        if (_lines > 0) lines = _lines;
        // The same view as before, and all of it is painted: nothing to do.
        var look = (eye.GlobalTransform, eye.Fov, lines, _coarser);
        if (!_first && _missing.Count == 0 && look == _looked) return true;
        _looked = look;
        _now++;
        int room = Math.Max(_room, RoomFor(lines));
        if (room > _room || _free.Count + _there.Count != room)
        {
            _there.Clear();
            _free.Clear();
            for (int n = room - 1; n >= 0; n--) _free.Push(n);
            _first = _stale = true;
        }
        _sides = [.. eye.GetFrustum()];
        (_eye, _ahead) = (eye.GlobalPosition, -eye.GlobalBasis.Z);
        // How fine the ground must be at a distance of 1 m: as in ground_whole.gdshaderinc.
        float per = Math.Min(3000, lines / (2 * Mathf.Tan(Mathf.DegToRad(eye.Fov / 2))));
        _fit = Mathf.Log(Finest / per) / Mathf.Log(2) + _coarser;
        _paint.Tell("page_lod", _fit);

        _missing.Clear();
        _asked.Clear();
        Wanted = 0;
        int far = Levels - 1, many = (_most + (2 << far) - 1) / (2 << far);
        for (int z = 0; z < many; z++) for (int x = 0; x < many; x++) Ask(new Page(far, x, z), 0, 0);
        int seen = Wanted;
        // Too many for the room: a little coarser, and finer again when there is room.
        if (seen > room * 0.85f) _coarser = Math.Min(2, _coarser + 0.1f);
        else if (_coarser > 0 && seen < room * 0.65f) _coarser = Math.Max(0, _coarser - 0.05f);
        if (!_atOnce) for (int z = 0; z < many; z++) for (int x = 0; x < many; x++) Ask(new Page(far, x, z), 1, 0.2f);
        Wanted = seen;
        List<(Page Page, int Layer)> work = Choose(room);
        if (work.Count == 0 && !_stale) return true;
        byte[]?[] lists = Lay();
        byte[][] orders = [.. work.Select(Order)];
        Painted += work.Count;
        (_first, _stale) = (false, false);
        RenderingServer.CallOnRenderThread(Callable.From(() => Paint(room, orders, lists)));
        return true;
    }

    private static readonly string[] _names = ["page_colour", "page_form", "page_list"]; // no text

    /// <summary>This page is wanted when it is in view, and the four finer ones on it where the screen can show more.</summary>
    /// <param name="round">0: what is seen. 1: what lies beside it, or will be needed when the camera comes a little nearer.</param>
    private void Ask(Page page, int round, float early)
    {
        float side = 2 << page.Level, x = page.X * side - Landscape.Beyond, z = page.Z * side - Landscape.Beyond;
        if (page.X * side >= _land.Wide || page.Z * side >= _land.High) return;
        int level = Math.Max(_least, page.Level), many = (_most + (2 << level) - 1) / (2 << level), at = (page.Z >> (level - page.Level)) * many + (page.X >> (level - page.Level));
        (float low, float high) = (_low[level][at] - 0.5f, _high[level][at] + 0.5f);
        float more = round == 0 ? 0 : Math.Min(side * 0.6f, 12);
        Vector3 middle = new(x + side / 2, (low + high) / 2, z + side / 2), half = new(side / 2 + more, (high - low) / 2, side / 2 + more);
        foreach (Plane plane in _sides)
            if (plane.DistanceTo(middle) > half.X * Math.Abs(plane.Normal.X) + half.Y * Math.Abs(plane.Normal.Y) + half.Z * Math.Abs(plane.Normal.Z)) return;
        // The nearest it can be, and the steepest look onto it.
        float depth = Math.Max(0.05f, (middle - _eye).Dot(_ahead) - half.X * Math.Abs(_ahead.X) - half.Y * Math.Abs(_ahead.Y) - half.Z * Math.Abs(_ahead.Z));
        float beside = new Vector2(Math.Max(0, Math.Abs(_eye.X - middle.X) - half.X), Math.Max(0, Math.Abs(_eye.Z - middle.Z) - half.Z)).Length(), over = Math.Max(0, _eye.Y - low);
        float steep = Mathf.Clamp(over / Math.Max(0.01f, Mathf.Sqrt(over * over + beside * beside)), 0.1f, 1);
        float want = Mathf.Log(depth / Mathf.Sqrt(steep)) / Mathf.Log(2) + _fit - early;
        if (_there.TryGetValue(page, out Lies? lies)) lies.Wanted = Math.Max(lies.Wanted, round == 0 ? _now : _now - 1);
        else if (_asked.Add(page)) _missing.Add((round * 100 - page.Level, page));
        Wanted++;
        if (page.Level == 0 || want >= page.Level) return;
        for (int n = 0; n < 4; n++) Ask(new Page(page.Level - 1, page.X * 2 + (n & 1), page.Z * 2 + (n >> 1)), round, early);
    }

    /// <summary>Which pages are painted now, and where: the coarse ones first. The page that nobody has looked at for longest makes room.</summary>
    private List<(Page, int)> Choose(int room)
    {
        var work = new List<(Page, int)>();
        if (_missing.Count == 0) return work;
        _missing.Sort((a, b) => a.Order.CompareTo(b.Order));
        int beside = 0, done = 0;
        Queue<KeyValuePair<Page, Lies>>? old = null;
        foreach ((float order, Page page) in _missing)
        {
            bool seen = order < 50;
            if (!_first && !_atOnce && (done >= EachPicture || !seen && beside >= Ahead)) break;
            if (!_free.TryPop(out int layer))
            {
                old ??= new(_there.Where(t => t.Value.Wanted < _now - 1).OrderBy(t => t.Value.Wanted).ThenBy(t => t.Key.Level));
                if (!old.TryDequeue(out var goes)) break;
                layer = goes.Value.Layer;
                _there.Remove(goes.Key);
            }
            _there[page] = new Lies { Layer = layer, Wanted = seen ? _now : _now - 1 };
            work.Add((page, layer));
            int costs = page.Level <= 2 ? 2 : 1;
            done += costs;
            if (!seen) beside += costs;
        }
        if (work.Count > 0) _stale = true;
        return work;
    }

    /// <summary>The lists: which page lies at a place, or the finest one of those that are coarser.</summary>
    /// <returns>Those that are not as before.</returns>
    private byte[]?[] Lay()
    {
        var changed = new byte[]?[Levels];
        Span<int> lefts = stackalloc int[Levels], tops = stackalloc int[Levels];
        for (int level = Levels - 1; level >= 0; level--)
        {
            Span<uint> list = _next.AsSpan(level * Window * Window, Window * Window);
            int side = 2 << level;
            int left = lefts[level] = Math.Max(0, (int)((_eye.X + Landscape.Beyond) / side) - Window / 2), top = tops[level] = Math.Max(0, (int)((_eye.Z + Landscape.Beyond) / side) - Window / 2);
            if (level == Levels - 1) { list.Clear(); continue; }
            ReadOnlySpan<uint> coarser = _next.AsSpan((level + 1) * Window * Window, Window * Window);
            // First everything as the coarser level has it, and then the pages that are there. From coarse to fine, so each finds what lies under it.
            if (level < Levels - 1) Own(level + 1, lefts[level + 1], tops[level + 1]);
            for (int z = top; z < top + Window; z++)
            {
                Span<uint> row = list.Slice((z & (Window - 1)) * Window, Window);
                ReadOnlySpan<uint> under = coarser.Slice((z / 2 & (Window - 1)) * Window, Window);
                for (int x = left; x < left + Window; x++) row[x & (Window - 1)] = under[x / 2 & (Window - 1)];
            }
        }
        Own(0, lefts[0], tops[0]);
        for (int level = 0; level < Levels; level++)
        {
            ReadOnlySpan<byte> now = MemoryMarshal.AsBytes(_next.AsSpan(level * Window * Window, Window * Window));
            if (!_first && now.SequenceEqual(_lists[level])) continue;
            changed[level] = _lists[level] = now.ToArray();
        }
        return changed;

        void Own(int level, int left, int top)
        {
            foreach ((Page page, Lies lies) in _there)
                if (page.Level == level && page.X >= left && page.X < left + Window && page.Z >= top && page.Z < top + Window)
                    _next[level * Window * Window + (page.Z & (Window - 1)) * Window + (page.X & (Window - 1))] = (uint)(lies.Layer | level << 16);
        }
    }

    /// <summary>What ground_paint.glsl must know to paint a page. The two sizes differ in 12 bytes: see Paint.</summary>
    private byte[] Order((Page Page, int Layer) work)
    {
        var given = new byte[112];
        Span<float> numbers = MemoryMarshal.Cast<byte, float>(given.AsSpan());
        Span<int> whole = MemoryMarshal.Cast<byte, int>(given.AsSpan());
        float side = 2 << work.Page.Level;
        (numbers[0], numbers[1], numbers[2], numbers[3]) = (-Landscape.Beyond, -Landscape.Beyond, _land.Wide, _land.High);
        for (int n = 0; n < 8; n++) whole[4 + n] = n < _land.Palette.Length && _land.Palette[n] != 255 ? _land.Palette[n] : -1;
        (numbers[12], numbers[13], numbers[14], whole[15]) = (work.Page.X * side - Landscape.Beyond, work.Page.Z * side - Landscape.Beyond, side / Side, work.Layer);
        (whole[16], whole[17], numbers[18]) = (Whole, Rim, Sharper);
        numbers[19] = _bare ? 1 : 0;
        whole[20] = _home;
        if (_land.Worked.PlaceNear(numbers[12] + side / 2, numbers[13] + side / 2, side) is { } place) (numbers[24], numbers[25], numbers[26], numbers[27]) = (place.At.X, place.At.Y, place.Turn, place.Wide);
        return given;
    }

    // On the thread that draws, before the picture.
    private void Paint(int room, byte[][] orders, byte[]?[] lists)
    {
        if (_card is not { } card || !IsInstanceValid(this)) return;
        MakeRoom(room);
        if (_card == null) return;
        for (int level = 0; level < Levels; level++) if (lists[level] is { } list) card.TextureUpdate(_pictures[2], (uint)level, list);
        if (orders.Length == 0) return;
        if (!_reads.IsValid || !card.UniformSetIsValid(_reads)) _reads = card.UniformSetCreate([.. Reads()], _shader, 0);
        long work = card.ComputeListBegin();
        card.ComputeListBindComputePipeline(work, _pipeline);
        card.ComputeListBindUniformSet(work, _reads, 0);
        for (int size = 0; size < 2; size++)
        {
            card.ComputeListBindUniformSet(work, _sizes[size], 1);
            foreach (byte[] order in orders)
            {
                if (_fails == "empty") continue; // no text
                if (size == 1)
                {
                    BitConverter.TryWriteBytes(order.AsSpan(56), 2 * BitConverter.ToSingle(order, 56));
                    BitConverter.TryWriteBytes(order.AsSpan(64), Whole / 2);
                    BitConverter.TryWriteBytes(order.AsSpan(68), Rim / 2);
                }
                card.ComputeListSetPushConstant(work, order, (uint)order.Length);
                uint groups = (uint)((Whole >> size) + 7) / 8;
                card.ComputeListDispatch(work, groups, groups, 1);
            }
        }
        card.ComputeListEnd();
        LookAtFirst(card, BitConverter.ToInt32(orders[0], 60));
    }

    private IEnumerable<RDUniform> Reads()
    {
        (Texture Picture, bool Colours, bool Again)[] from =
        [
            (_land.ColourPicture(), true, false), (_land.SharePictures()[0], false, false), (_land.SharePictures()[1], false, false), (_land.FormPicture(), false, false),
            (GD.Load<Texture>("res://assets/terrain/ground_colour.webp"), false, true), (GD.Load<Texture>("res://assets/terrain/ground_detail.webp"), false, true), (Fog.Paper, false, true), (_land.FieldPicture(), false, false), (_land.HomePicture(), false, false),
        ];
        for (int n = 0; n < from.Length; n++)
        {
            var one = new RDUniform { UniformType = RenderingDevice.UniformType.SamplerWithTexture, Binding = n };
            one.AddId(from[n].Again ? _sampler : _edge);
            one.AddId(RenderingServer.TextureGetRdTexture(from[n].Picture.GetRid(), from[n].Colours));
            yield return one;
        }
    }
}
