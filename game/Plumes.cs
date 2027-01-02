using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Dust, smoke, fire and small pieces whose whole life is known when they are born. They lie in two lists of a fixed length,
/// and the graphics card moves them, so thousands cost no work after their birth. The oldest makes place for a new one.
/// A fire that burns for a while is a few puffs that begin again and again.
/// </summary>
public sealed partial class Plumes : Node3D
{
    private const int MostPuffs = 1800, MostChips = 700;
    private const int Lasting = 900; // the first of the list: what smokes and burns for long. Among the others it was gone after some seconds of a great fight, because each new puff takes the place of the oldest
    private const float Long = 12;    // s
    private int _nextLasting;
    private static readonly float[] Share = [0.4f, 0.75f, 1];
    public enum Of { Fire = 1, Smoke = 2, Spray = 3, Blast = 8, Flame = 9 } // the numbers are those of effect.gdshader

    public static readonly Color Soot = new(0.038f, 0.032f, 0.027f, 0.9f), Dust = new(0.44f, 0.37f, 0.29f, 0.62f), Foam = new(0.80f, 0.88f, 0.90f, 0.9f);

    internal const float Drop = -3; // the pieces need 3 s to go into the ground: see chip.gdshader
    private readonly MultiMesh _puffs, _chips;
    private readonly ShaderMaterial _paint, _stuff;
    private readonly Random _dice = new(11);
    private readonly Landscape _land;
    private readonly List<(Vector3 Place, float Size, double Born, float Lasts)> _fires = [];
    private readonly bool _none = OS.GetCmdlineUserArgs().Contains("--no-dust"); // for pictures of the pieces alone
    private int _nextPuff, _nextChip;
    private double _clock;
    private float _level;

    private static Shader? _look; // one for all matches, or the graphics card would get it ready for each

    private static Shader LookOf(Shader puff)
    {
        // The look of a puff is that of all others. Only how it moves is new.
        string code = puff.Code, own = Godot.FileAccess.GetFileAsString("res://plume.gdshaderinc");
        int from = code.IndexOf("void vertex()", StringComparison.Ordinal), to = code.IndexOf("void fragment()", StringComparison.Ordinal); // no text
        code = (code[..from] + own + "\n" + code[to..]).Replace("#include \"res://night.gdshaderinc\"", "#include \"res://night.gdshaderinc\"\nglobal uniform sampler2D fog_map : filter_linear, repeat_disable;\nglobal uniform float fog_on;\nglobal uniform vec2 fog_size;");
        return new Shader { Code = code };
    }

    public Plumes(Landscape land)
    {
        _land = land;
        _paint = Effects.PuffPaint();
        _paint.Shader = _look ??= LookOf(_paint.Shader);
        _paint.Tell("plume_wind", new Vector3(1.9f, 0, 0.7f));
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        _puffs = Fill(new QuadMesh { Size = new Vector2(2, 2), Material = _paint }, Lasting + MostPuffs);
        AddChild(new MultiMeshInstance3D { Multimesh = _puffs, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = field });
        _stuff = new ShaderMaterial { Shader = GD.Load<Shader>("res://chip.gdshader") };
        _chips = Fill(Splinter(), MostChips);
        AddChild(new MultiMeshInstance3D { Multimesh = _chips, MaterialOverride = _stuff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = field });
    }

    private static MultiMesh Fill(Mesh mesh, int count)
    {
        var list = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 };
        for (int n = 0; n < count; n++) list.SetInstanceTransform(n, new Transform3D(Vector3.Zero, Vector3.Zero, new Vector3(-1000, 0, 0), Vector3.Zero));
        return list;
    }

    /// <summary>What a small piece is: a lump, a torn plate that is bent, a beam, a piece of a wall or a floor, a pipe or a wheel. Its size goes along its length, its thickness and its width.</summary>
    public enum Form { Lump, Plate, Beam, Slab, Pipe }

    /// <summary>All forms in one mesh; chip.gdshader shows the one that an instance asks for. The number of a form lies in the UV.</summary>
    private static ArrayMesh Splinter()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Box(Form.Lump, [new(-0.5f, -0.45f, -0.4f), new(0.42f, -0.5f, -0.5f), new(0.5f, -0.4f, 0.45f), new(-0.4f, -0.5f, 0.5f), new(-0.42f, 0.35f, -0.5f), new(0.5f, 0.5f, -0.32f), new(0.34f, 0.42f, 0.5f), new(-0.5f, 0.5f, 0.30f)]);
        // A plate is bent in two places and torn at both ends.
        Vector2[] bends = [new(-0.5f, 1.6f), new(-0.16f, 0), new(0.2f, 0.2f), new(0.5f, 2.6f)];
        float[] left = [-0.30f, -0.5f, -0.44f, -0.5f], right = [0.5f, 0.42f, 0.5f, 0.16f];
        for (int n = 0; n < 3; n++)
        {
            (Vector2 a, Vector2 b) = (bends[n], bends[n + 1]);
            Box(Form.Plate, [new(a.X, a.Y - 0.5f, left[n]), new(b.X, b.Y - 0.5f, left[n + 1]), new(b.X, b.Y - 0.5f, right[n + 1]), new(a.X, a.Y - 0.5f, right[n]), new(a.X, a.Y + 0.5f, left[n]), new(b.X, b.Y + 0.5f, left[n + 1]), new(b.X, b.Y + 0.5f, right[n + 1]), new(a.X, a.Y + 0.5f, right[n])]);
        }
        Block(Form.Beam, new(-0.5f, 0.32f, -0.5f), new(0.5f, 0.5f, 0.5f));
        Block(Form.Beam, new(-0.5f, -0.5f, -0.5f), new(0.46f, -0.32f, 0.5f));
        Block(Form.Beam, new(-0.48f, -0.32f, -0.11f), new(0.49f, 0.32f, 0.11f));
        // A slab has five corners and one that is broken off, and iron looks out of its edge.
        Prism(Form.Slab, [new(-0.5f, -0.5f), new(0.28f, -0.5f), new(0.5f, -0.12f), new(0.36f, 0.5f), new(-0.12f, 0.36f), new(-0.5f, 0.44f)]);
        Block(Form.Slab, new(0.40f, -0.08f, -0.02f), new(0.78f, 0.08f, 0.04f));
        Block(Form.Slab, new(0.30f, -0.08f, 0.26f), new(0.62f, 0.08f, 0.32f));
        Prism(Form.Pipe, [.. Enumerable.Range(0, 9).Select(n => new Vector2(0.5f * Mathf.Cos(n * Mathf.Tau / 9), 0.5f * Mathf.Sin(n * Mathf.Tau / 9)))]);
        return tool.Commit();

        void Block(Form form, Vector3 a, Vector3 b) => Box(form, [new(a.X, a.Y, a.Z), new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z), new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), new(b.X, b.Y, b.Z), new(a.X, b.Y, b.Z)]);

        void Box(Form form, Vector3[] points)
        {
            int[] sides = [0, 1, 2, 3, 7, 6, 5, 4, 0, 4, 5, 1, 1, 5, 6, 2, 2, 6, 7, 3, 3, 7, 4, 0];
            Vector3 middle = points.Aggregate(Vector3.Zero, (sum, p) => sum + p) / 8;
            for (int n = 0; n < sides.Length; n += 4) { Three(form, middle, points[sides[n]], points[sides[n + 1]], points[sides[n + 2]]); Three(form, middle, points[sides[n]], points[sides[n + 2]], points[sides[n + 3]]); }
        }

        void Prism(Form form, Vector2[] round)
        {
            Vector3 At(int n, float high) => new(round[n % round.Length].X, high, round[n % round.Length].Y);
            for (int n = 0; n < round.Length; n++)
            {
                Three(form, Vector3.Zero, new Vector3(0, 0.5f, 0), At(n, 0.5f), At(n + 1, 0.5f));
                Three(form, Vector3.Zero, new Vector3(0, -0.5f, 0), At(n, -0.5f), At(n + 1, -0.5f));
                Three(form, Vector3.Zero, At(n, -0.5f), At(n + 1, -0.5f), At(n + 1, 0.5f));
                Three(form, Vector3.Zero, At(n, -0.5f), At(n + 1, 0.5f), At(n, 0.5f));
            }
        }

        void Three(Form form, Vector3 middle, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 flat = (c - a).Cross(b - a).Normalized();
            if (flat.Dot(a + b + c - 3 * middle) < 0) (b, c, flat) = (c, b, -flat);
            foreach (Vector3 point in (ReadOnlySpan<Vector3>)[a, b, c]) { tool.SetNormal(flat); tool.SetUV(new Vector2((int)form, 0)); tool.AddVertex(point); }
        }
    }

    public float Any(float from, float to) => from + (to - from) * _dice.NextSingle();
    public Vector3 Around(float reach) => new(Any(-reach, reach), Any(-reach, reach), Any(-reach, reach));
    private float Bottom(Vector3 at) => Math.Max(_land.HeightAt(at.X, at.Z), _level);

    /// <summary>Whether something that does not matter much is left out, by the setting Effects.</summary>
    private bool Skips => _none || _dice.NextSingle() > Share[Video.Get(Setting.Effects)];

    /// <summary>For pictures after a jump in time: no smoke of before is left.</summary>
    public void Forget()
    {
        for (int n = 0; n < _puffs.InstanceCount; n++) _puffs.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * 0.001f), Vector3.Down * 999));
        _fires.Clear();
    }

    /// <param name="wait">It is born so many seconds from now.</param>
    /// <param name="burns">It comes again and again for so long, in s.</param>
    /// <param name="brake">How quickly it loses its speed.</param>
    public void Puff(Of kind, Vector3 place, Vector3 way, float size, float grow, float life, Color colour, float rise = 0, float wait = 0, float burns = 0, float brake = 1.6f)
    {
        if (Skips) return;
        bool stays = burns > Long || life > Long; // a flame has all its time as its life
        int at = stays ? _nextLasting : Lasting + _nextPuff;
        _puffs.SetInstanceTransform(at, new Transform3D(way, new Vector3(size, grow, life), new Vector3((float)_clock + wait, rise, (int)kind), place));
        _puffs.SetInstanceColor(at, colour);
        _puffs.SetInstanceCustomData(at, new Color(_dice.NextSingle(), burns, brake, kind == Of.Spray ? -30 : Bottom(place)));
        if (stays) _nextLasting = (_nextLasting + 1) % Lasting; else _nextPuff = (_nextPuff + 1) % MostPuffs;
        if (_puffs.VisibleInstanceCount < Lasting + MostPuffs) _puffs.VisibleInstanceCount = Math.Max(Math.Max(_puffs.VisibleInstanceCount, Lasting), !stays && _nextPuff == 0 ? Lasting + MostPuffs : Lasting + _nextPuff);
    }

    /// <summary>One small piece.</summary>
    /// <param name="hot">1 for one that glows.</param>
    /// <param name="shines">1 for glass.</param>
    /// <param name="stays">How long it lies there, in s. Drop: it is gone when it lands.</param>
    public void Chip(Vector3 place, Vector3 way, Vector3 size, Color colour, float stays, float hot = 0, float shines = 0, float wait = 0, Form form = Form.Lump)
    {
        if (Skips) return;
        // When it lands: where the ground is there, and once more from there.
        float flies = 1, low = Bottom(place);
        for (int n = 0; n < 3; n++)
        {
            float fall = Math.Max(0, place.Y - low), up = way.Y;
            flies = (up + Mathf.Sqrt(Math.Max(0, up * up + 19.6f * fall))) / 9.8f;
            low = Math.Max(_land.HeightAt(place.X + way.X * flies, place.Z + way.Z * flies), _level - 1.5f);
        }
        bool sinks = low < _level - 0.3f;
        _chips.SetInstanceTransform(_nextChip, new Transform3D(way, size, new Vector3((float)_clock + wait, flies, sinks && stays > 0 ? 0.1f : stays), place));
        _chips.SetInstanceColor(_nextChip, colour);
        _chips.SetInstanceCustomData(_nextChip, new Color(_dice.NextSingle(), low + size.Y * 0.3f, hot, shines + 2 * (int)form));
        _nextChip = (_nextChip + 1) % MostChips;
        if (_chips.VisibleInstanceCount < MostChips) _chips.VisibleInstanceCount = Math.Max(_chips.VisibleInstanceCount, _nextChip == 0 ? MostChips : _nextChip);
    }

    // ---- What is made of them ----

    /// <summary>Dust that rolls away from a place over the ground and out over the water.</summary>
    /// <param name="size">About half the width of what fell, in m.</param>
    public void Roll(Vector3 place, float size, Color colour, float wait = 0, int count = 0)
    {
        if (count == 0) count = Math.Clamp((int)(12 + size * 2.1f), 12, 46);
        for (int n = 0; n < count; n++)
        {
            float angle = n * Mathf.Tau / count + Any(-0.2f, 0.2f), pace = Any(0.65f, 1.15f);
            var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Puff(Of.Smoke, place + way * size * Any(0.3f, 0.8f) + Vector3.Up * 0.8f, way * (3 + size * 0.95f) * pace + Vector3.Up * Any(0, 1.6f), 0.8f + size * Any(0.20f, 0.36f), 0.5f + size * 0.17f, Any(4, 8), colour with { A = colour.A * Any(0.7f, 1) }, Any(0.05f, 0.35f), wait + Any(0, 0.35f), brake: 1.15f);
        }
    }

    /// <summary>A bank of dust that stands over something that has come down.</summary>
    public void Billow(Vector3 place, float size, float high, Color colour, float wait = 0)
    {
        int count = Math.Clamp((int)(5 + size), 5, 22);
        for (int n = 0; n < count; n++)
            Puff(Of.Smoke, place + new Vector3(Any(-1, 1) * size * 0.7f, Any(0.1f, 0.7f) * high, Any(-1, 1) * size * 0.7f), new Vector3(Any(-2, 2), Any(0.5f, 4), Any(-2, 2)), 0.6f + size * Any(0.30f, 0.46f), 0.4f + size * 0.14f, Any(4, 8.5f), colour with { A = colour.A * Any(0.65f, 1) }, Any(0.3f, 1.1f), wait + Any(0, 0.7f));
    }

    /// <summary>A place that burns for a while, with its smoke.</summary>
    /// <param name="size">As high as this, or a little higher, and about as wide.</param>
    /// <param name="smoke">How much of the smoke of such a fire: 0 none, 1 a thick black thread.</param>
    public void Fire(Vector3 place, float size, float seconds, float smoke = 1, float wait = 0)
    {
        for (int n = 0; n < 2; n++) Puff(Of.Flame, place + (n == 0 ? Vector3.Zero : Around(size * 0.7f) with { Y = 0 }), Vector3.Zero, size * (n == 0 ? Any(1.5f, 1.9f) : Any(0.8f, 1.2f)), 0, seconds * (n == 0 ? 1 : Any(0.5f, 0.85f)), Colors.White, 0, wait + n * 0.2f);
        if (smoke > 0) Pillar(place + Vector3.Up * size * 1.2f, size * 0.85f, seconds * 1.2f, Math.Min(1, 0.35f + 0.5f * smoke), wait + 0.2f, smoke < 0.6f ? 3 : 5);
        if (_fires.Count < 90) _fires.Add((place, size, _clock + wait, seconds));
    }

    /// <summary>A column of smoke that stands over a place and leans with the wind. Its pieces come again and again until it ends, and it gets thin before.</summary>
    /// <param name="size">Half its width at the foot, in m. At its top, ten times as high, it is three times as wide.</param>
    /// <param name="dark">1 for the black smoke of oil, less for thinner smoke.</param>
    public void Pillar(Vector3 place, float size, float seconds, float dark = 1, float wait = 0, int count = 9, Color? colour = null)
    {
        float life = 3.4f + 2.6f * Mathf.Sqrt(size);
        for (int n = 0; n < count; n++)
            Puff(Of.Smoke, place + Around(size * 0.25f), new Vector3(Any(-0.4f, 0.4f), Any(2.6f, 3.2f) * Mathf.Sqrt(size), Any(-0.4f, 0.4f)), size * Any(1.0f, 1.2f), size * Any(0.75f, 0.95f), life, (colour ?? Soot) with { A = 0.92f * dark }, 1.7f * Mathf.Sqrt(size), wait + n * life / count, seconds, brake: 0.45f);
    }

    /// <summary>A ball of fire that turns into black smoke.</summary>
    /// <param name="size">Half the width of the fire, in m.</param>
    public void Ball(Vector3 place, float size, float wait = 0)
    {
        Puff(Of.Blast, place, Vector3.Up * size * 0.4f, size * 2.2f, size * 0.2f, 1.5f + 0.45f * size, Soot with { A = 1 }, 1.0f, wait);
        Puff(Of.Blast, place + Around(size * 0.7f) + Vector3.Up * size * 0.5f, Vector3.Up * size * 0.5f, size * Any(1.2f, 1.6f), size * 0.2f, 1.2f + 0.4f * size, Soot with { A = 1 }, 1.4f, wait + Any(0.08f, 0.22f));
        for (int n = 0; n < 3; n++) Puff(Of.Smoke, place + Around(size * 0.4f) + Vector3.Up * size * 0.8f, Around(size * 0.6f) + Vector3.Up * size * 1.1f, size * Any(0.6f, 0.9f), size * 0.5f, Any(3, 5), Soot with { A = 0.7f }, 2.2f, wait + Any(0.5f, 1.1f), brake: 2);
    }

    /// <summary>Bricks, plaster, splinters: a handful of small pieces.</summary>
    public void Scatter(Vector3 place, float reach, float speed, int count, Color colour, float size = 0.4f, float hot = 0, float wait = 0)
    {
        for (int n = 0; n < count; n++)
        {
            Vector3 way = new Vector3(Any(-1, 1), Any(0.5f, 1.8f), Any(-1, 1)) * speed * Any(0.4f, 1);
            Chip(place + Around(reach) with { Y = Any(0, reach * 0.6f) }, way, new Vector3(Any(0.4f, 1.5f), Any(0.3f, 0.8f), Any(0.4f, 1)) * size, colour * Any(0.6f, 1.25f), Any(9, 20), _dice.NextSingle() < 0.4f ? hot : 0, 0, wait + Any(0, 0.1f));
        }
    }

    /// <summary>Pieces that one can tell: plates of a hull, beams, pieces of a wall, pipes and wheels. Some glow at first.</summary>
    /// <param name="size">The length of a piece in m.</param>
    public void Shards(Form form, Vector3 place, float reach, float speed, int count, Color colour, float size, float hot = 0, float wait = 0, float stays = 14)
    {
        for (int n = 0; n < count; n++)
        {
            float round = (n + _dice.NextSingle()) * Mathf.Tau / count, large = size * Any(0.6f, 1.25f);
            Vector3 way = new Vector3(Mathf.Cos(round), Any(0.7f, 1.9f), Mathf.Sin(round)) * speed * Any(0.45f, 1);
            Vector3 shape = form switch { Form.Plate => new(1, 0.09f, Any(0.5f, 0.9f)), Form.Beam => new(1.5f, 0.22f, 0.20f), Form.Slab => new(1, 0.20f, Any(0.6f, 1)), Form.Pipe => new(0.5f, Any(0.25f, 1.6f), 0.5f), _ => new(0.7f, 0.5f, 0.6f) };
            Chip(place + Around(reach) with { Y = Any(0, reach * 0.6f) }, way, shape * large, colour * Any(0.7f, 1.2f), stays * Any(0.7f, 1.3f), hot * Any(0.3f, 1), 0, wait + Any(0, 0.08f), form);
        }
    }

    /// <summary>Glass that flies from windows.</summary>
    public void Glass(Vector3 place, float reach, float speed, int count, float wait = 0)
    {
        for (int n = 0; n < count; n++)
        {
            float angle = Any(0, Mathf.Tau);
            var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Chip(place + way * reach + Vector3.Up * Any(0, 4), way * speed * Any(0.4f, 1.2f) + Vector3.Up * Any(0, 4), new Vector3(Any(0.2f, 0.5f), 0.05f, Any(0.2f, 0.45f)), new Color(0.42f, 0.52f, 0.56f), Any(4, 9), 0, 1, wait + Any(0, 0.25f));
        }
    }

    /// <summary>A column of water where something heavy falls in.</summary>
    public void Column(Vector3 place, float size, float wait = 0)
    {
        for (int n = 0; n < 6; n++) Puff(Of.Spray, place, new Vector3(Any(-1, 1), Any(5, 10) + n * 1.5f, Any(-1, 1)) * Mathf.Sqrt(size) * 1.5f, size * Any(0.35f, 0.55f), size * 0.5f, Any(0.9f, 1.5f), Foam, 0, wait + n * 0.03f, brake: 0.6f);
        for (int n = 0; n < 6; n++) { float angle = Any(0, Mathf.Tau); Puff(Of.Spray, place, new Vector3(Mathf.Cos(angle) * 4, Any(3, 7), Mathf.Sin(angle) * 4) * Mathf.Sqrt(size), size * 0.35f, size * 0.7f, Any(0.8f, 1.3f), Foam, 0, wait, brake: 0.8f); }
        if (size < 1.6f) return;
        for (int n = 0; n < 5 * size; n++) { float angle = Any(0, Mathf.Tau); Chip(place + Vector3.Up, new Vector3(Mathf.Cos(angle) * Any(1, 5), Any(6, 12), Mathf.Sin(angle) * Any(1, 5)) * Mathf.Sqrt(size), Vector3.One * Any(0.12f, 0.26f) * Mathf.Sqrt(size), Foam, Drop, 0, 0.6f, wait + Any(0, 0.15f)); }
        Haze(place, 2.2f * size, 3, wait + 0.5f);
    }

    /// <summary>One stretch of something very large that falls flat into the sea: sheets of water rise on both sides and fold over, drops
    /// fly out of their edges, the hole closes with a jet, and mist stays and thins out.</summary>
    /// <param name="side">Across the thing that falls.</param>
    public void Surge(Vector3 place, Vector3 side, float size, float wait = 0)
    {
        Vector3 along = Vector3.Up.Cross(side);
        foreach (int to in (ReadOnlySpan<int>)[-1, 1])
        {
            for (int n = 0; n < 9; n++)
            {
                // The lower ones run out, the higher ones stand like a wall.
                float up = n / 8f, pace = Any(0.85f, 1.15f);
                Puff(Of.Spray, place + side * to * 3 * size + along * Any(-5, 5), (side * to * (18 - 11 * up) + Vector3.Up * (6 + 15 * up) + along * Any(-2.5f, 2.5f)) * pace * size, Any(1.5f, 2.3f) * size, 1.5f * size, Any(1.3f, 1.8f) + 0.7f * up, Foam with { A = 0.95f - 0.3f * up }, 0, wait + Any(0, 0.12f), brake: 0.35f);
            }
            for (int n = 0; n < 9; n++)
                Chip(place + side * to * 5 * size + along * Any(-5, 5) + Vector3.Up, (side * to * Any(6, 18) + Vector3.Up * Any(7, 15) + along * Any(-4, 4)) * size, Vector3.One * Any(0.12f, 0.34f) * size, Foam, Drop, 0, 0.6f, wait + Any(0, 0.2f));
        }
        for (int n = 0; n < 4; n++) Puff(Of.Spray, place + along * Any(-3, 3), new Vector3(Any(-1.5f, 1.5f), Any(10, 19), Any(-1.5f, 1.5f)) * size, Any(1.1f, 1.7f) * size, 1.0f * size, Any(1.5f, 2.2f), Foam, 0, wait + Any(0.7f, 1.1f), brake: 0.35f);
        Haze(place, 7 * size, 5, wait + 0.4f);
    }

    /// <summary>Fine drops that hang over the sea after a great splash, drift with the wind and thin out.</summary>
    private void Haze(Vector3 place, float reach, int count, float wait)
    {
        for (int n = 0; n < count; n++) Puff(Of.Smoke, place + Around(reach) with { Y = Any(1, reach * 0.6f) }, Around(reach * 0.4f) with { Y = Any(0, 1.5f) }, reach * Any(0.4f, 0.65f), reach * 0.25f, Any(4, 8), new Color(0.72f, 0.81f, 0.85f, Any(0.30f, 0.46f)), 0.35f, wait + Any(0, 0.9f));
    }

    /// <summary>Everything follows this clock. Call it in every picture before anything is born.</summary>
    public void Draw(double clock, float level)
    {
        (_clock, _level) = (clock, level);
        _paint.Tell("plume_clock", (float)clock);
        _stuff.Tell("chip_clock", (float)clock);
        _fires.RemoveAll(f => clock - f.Born > f.Lasts);
    }

    /// <summary>In the dark every fire lights the ground around it.</summary>
    public void Shine(NightView night)
    {
        foreach ((Vector3 place, float size, double born, float lasts) in _fires)
        {
            float age = (float)(_clock - born);
            if (age > 0) night.Glow(place, 7 + size * 9, new Color(1f, 0.44f, 0.13f) * (0.85f * Mathf.Min(1, (lasts - age) / lasts * 2) * (0.88f + 0.12f * Mathf.Sin(age * 5.3f + place.X))));
        }
    }
}
