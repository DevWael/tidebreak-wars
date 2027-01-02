using Godot;

namespace TidebreakWars.Game;

// How puffs, streaks and rings get to the graphics card. Each is written once, when it is born; shots.gdshader moves it. There are
// two lists of a fixed length: what covers (smoke, spray, small pieces) and over it what shines. The oldest makes place for a new
// one, so a flash is never missing, however large the battle is.
public partial class Effects
{
    /// <summary>The numbers are those of shots.gdshader.</summary>
    private enum Kind { Light, Fire, Smoke, Spray, Flash, Spark, Tracer, Bolt, Beam, Ring, Star, Ribbon, Chip, Slash, Blast, Flame, Glow }
    /// <summary>The form of the light in the first moment. The numbers are those of shots.gdshader.</summary>
    private enum Glare { Ball, Splinters, Cross, Crooked, Crystal, Petals, Burn }
    /// <summary>The form of what flies in a straight line, told by the transparency of its colour: a bullet is a thin dash, a shell a slug with a tail, light a spindle with beads in it, ice a splinter. The numbers are those of shots.gdshader.</summary>
    private const float Slug = 0.75f, Spindle = 0.5f, Splinter = 0.25f;
    public const int MostHaze = 2400, MostGlow = 2400;
    private const float Nowhere = -900;

    /// <summary>One of the two lists.</summary>
    private sealed class Ring(MultiMesh draw)
    {
        public readonly MultiMesh Draw = draw;
        /// <summary>A copy of the places, only for measurements.</summary>
        public readonly Transform3D[]? Kept = OS.GetCmdlineUserArgs().Any(a => a == "--heavy" || a.StartsWith("--range=")) ? new Transform3D[draw.InstanceCount] : null;
        private readonly int _all = draw.InstanceCount; // noted, because each question to the engine takes as long as an answer that is needed
        private int _next, _visible = draw.VisibleInstanceCount;
        private double _lastEnds;
        private readonly double[] _until = [.. Enumerable.Repeat(-1.0, draw.InstanceCount)]; // when each ends
        private readonly int[] _ends = new int[80]; // how many end in each tenth of a second from now on
        private long _tenth;
        /// <summary>How many are alive now.</summary>
        public int Alive { get; private set; }
        public int Born { get; private set; }

        public void Put(in Transform3D where, Color colour, Color more, double now, float lasts)
        {
            int at = _next;
            _next = _next + 1 == _all ? 0 : _next + 1;
            Draw.SetInstanceTransform(at, where);
            if (Kept != null) Kept[at] = where;
            Draw.SetInstanceColor(at, colour);
            Draw.SetInstanceCustomData(at, more);
            if (_visible <= at) Draw.VisibleInstanceCount = _visible = at + 1;
            _lastEnds = Math.Max(_lastEnds, now + lasts);
            // One that makes place for another no longer counts.
            if (Tenth(_until[at]) > _tenth) (_ends[Tenth(_until[at]) % _ends.Length], Alive) = (_ends[Tenth(_until[at]) % _ends.Length] - 1, Alive - 1);
            _until[at] = Math.Min(now + lasts, (_tenth + _ends.Length - 2) / 10.0);
            _ends[Tenth(_until[at]) % _ends.Length]++;
            Alive++;
            Born++;
        }

        private static long Tenth(double ends) => (long)(ends * 10) + 1;

        public void Follow(double now)
        {
            for (long tenth = (long)(now * 10); _tenth < tenth; _tenth++)
            {
                if (tenth - _tenth > _ends.Length) _tenth = tenth - _ends.Length;
                long at = (_tenth + 1) % _ends.Length;
                Alive = Math.Max(0, Alive - _ends[at]);
                _ends[at] = 0;
            }
            if (now <= _lastEnds || _visible == 0) return;
            (Draw.VisibleInstanceCount, _visible, _next, Alive) = (0, 0, 0, 0); Array.Clear(_ends); Array.Fill(_until, -1); // quiet: nothing to look at for the graphics card either
        }
    }

    /// <summary>Something that lights the ground at night.</summary>
    private readonly record struct Shining(Kind Kind, Vector3 Place, Vector3 Way, float Size, Color Colour, double Born, float Life);

    private Ring _haze = null!, _glow = null!;
    private readonly List<Shining> _shining = [];
    private bool _dark;                  // it is night, so somebody asks for the lights
    private ShaderMaterial _hazePaint = null!, _glowPaint = null!;
    private Landscape _land = null!;
    private const float AirHigh = 45;     // m over the sea
    private Rect2 _view = new(-10000, -10000, 20000, 20000); // the ground in view, with a rim
    private float _far = 200;            // how far away the camera is
    private float _level;                // of the sea
    /// <summary>Where the living stand.</summary>
    internal Clearings Living { get; private set; } = null!;
    internal Rect2 View => _view;
    /// <summary>How high the sea stands.</summary>
    public float Level { set => _level = value; }

    private void SetUpEngine(Landscape land)
    {
        _land = land;
        Living = new Clearings(land);
        // Drawn after the water, which would otherwise cover what floats above it.
        (_hazePaint, _glowPaint) = (Paint(3), Paint(4));
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 160, 600));
        (_haze, _glow) = (new Ring(Fill(_hazePaint, MostHaze)), new Ring(Fill(_glowPaint, MostGlow)));

        static ShaderMaterial Paint(int priority)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shots.gdshader"), RenderPriority = priority };
            paint.Tell("lumps_map", LumpsMap);
            paint.Tell("blaze_map", BlazeMap);
            return paint;
        }

        MultiMesh Fill(ShaderMaterial paint, int most)
        {
            var list = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = paint }, InstanceCount = most, VisibleInstanceCount = 0 };
            AddChild(new MultiMeshInstance3D { Multimesh = list, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = field });
            return list;
        }
    }

    /// <summary>For measurements: how many are alive, and how often they cover the picture all together, as if all were in view.</summary>
    internal string Count => $"{_haze.Alive} of {MostHaze} that cover, {_glow.Alive} of {MostGlow} that shine, {Layers():F2} layers, {_haze.Born + _glow.Born} born so far";

    internal int Born => _haze.Born + _glow.Born;
    internal (int Haze, int Glow) Load => (_haze.Alive, _glow.Alive);

    private float Layers()
    {
        float area = 0, high = 2 * _far * Mathf.Tan(Mathf.DegToRad(GetViewport().GetCamera3D().Fov / 2)), wide = high * 16 / 9;
        foreach (Ring list in (Ring[])[_haze, _glow])
            foreach (Transform3D place in list.Kept!)
            {
                Basis puff = place.Basis; // way; size, growth, life; born, kind
                float age = (float)_clock - puff.Z.X, size = puff.Y.X + puff.Y.Y * (1 - Mathf.Exp(-1.6f * age)) / 1.6f;
                if (age >= 0 && age <= puff.Y.Z) area += puff.Z.Y is > 3.5f and not ((int)Kind.Star or (int)Kind.Ring) ? 2 * size * Math.Min(puff.X.Length(), 14) : 4 * size * size;
            }
        return area / (high * wide);
    }

    /// <summary>How much of what is not important is shown: less in a great battle and from far away, so that one can still read it.</summary>
    private float Calm => Mathf.Lerp(1, 0.35f, Mathf.SmoothStep(MostHaze * 0.25f, MostHaze * 0.8f, _haze.Alive)) * Mathf.Lerp(1, 0.6f, Mathf.SmoothStep(190, 330, _far));

    /// <summary>So many of something, or fewer when much is going on. Never none.</summary>
    private int Some(int count) => count <= 1 ? count : Math.Max(1, (int)(count * Calm + _random.NextSingle()));

    /// <summary>Whether somebody would see it.</summary>
    private bool InView(Vector3 place) => _view.HasPoint(new Vector2(place.X, place.Z));

    /// <summary>The ground or the sea below a place.</summary>
    private float Bottom(Vector3 at) => Math.Max(_land.HeightAt(at.X, at.Z), _level);

    /// <param name="wait">It is born so many seconds from now.</param>
    /// <param name="low">How low it may sink.</param>
    /// <param name="brake">How quickly it loses its speed.</param>
    /// <param name="fly">For a tracer how long it flies, in s; for smoke how fast it rises, 1 as usual.</param>
    /// <param name="more">One more number: see shots.gdshader.</param>
    private void Add(Kind kind, Vector3 place, Vector3 way, float size, float grow, float life, Color colour, float wait = 0, float low = Nowhere, float brake = 1.6f, float fly = 1, float more = 0)
    {
        if (!InView(place) && (kind is not (Kind.Tracer or Kind.Beam or Kind.Bolt) || !InView(place + way))) return;
        bool covers = kind is Kind.Smoke or Kind.Spray or Kind.Ribbon or Kind.Chip or Kind.Blast;
        // The Effects setting leaves out smoke, spray and sparks, but never the flashes and tracers that tell who shoots.
        if ((covers && kind != Kind.Blast || kind == Kind.Spark) && _random.NextSingle() > Share[Video.Get(Setting.Effects)]) return;
        if (kind == Kind.Tracer && grow < 0) (kind, grow) = (Kind.Beam, 0); // a line that is there at once
        // Seen from the usual height a flash is a few points wide, so what tells of a hit is a little larger there.
        float near = 1 + 0.35f * Mathf.SmoothStep(110, 230, _far);
        if (kind is Kind.Star or Kind.Flash) (size, way) = (size * near, way * near);
        else if (kind == Kind.Tracer) (size, more) = (size * (size < 0.45f ? near * near : near), more * near); // a rifle needs it more than a lance
        else if (kind == Kind.Fire && life < 1.3f) (size, grow) = (size * (near + 1) / 2, grow * (near + 1) / 2);
        // Over the living and in a great battle smoke goes sooner. Where something died it stays.
        if (kind == Kind.Smoke) life *= (1 - 0.35f * Living.At(place)) * Mathf.Lerp(1, 0.7f, Mathf.SmoothStep(MostHaze * 0.15f, MostHaze * 0.6f, _haze.Alive));
        if (low == Nowhere && kind is (Kind.Light or Kind.Star or Kind.Flash)) low = Bottom(place) - 0.05f; // where it ends softly
        float seed = kind == Kind.Ribbon ? brake : _random.NextSingle();
        (covers ? _haze : _glow).Put(new Transform3D(way, new Vector3(size, grow, life), new Vector3((float)(_clock + wait), (int)kind, fly), place), colour, new Color(seed, low, brake, more), _clock, wait + life);
        if (_dark && _shining.Count < 700 && (kind is Kind.Fire or Kind.Beam or Kind.Bolt or Kind.Star or Kind.Blast or Kind.Flame || kind == Kind.Tracer && size > 0.13f || kind == Kind.Light && size >= 1.4f && way == Vector3.Zero)) _shining.Add(new Shining(kind, place, way, size, colour, _clock + wait, life));
    }

    /// <summary>The light of a first moment. It is gone after a tenth of a second, so it never hides who was hit.</summary>
    private void Glares(Glare form, Vector3 place, float size, Color colour, float wait = 0, float life = 0.10f) =>
        Add(Kind.Star, place, Vector3.Zero, size, 0, life, colour, wait, fly: (int)form, more: form is Glare.Cross ? 0.785f : Any(0, Mathf.Tau));

    /// <summary>Everything follows this clock. Call it once in each picture.</summary>
    public void Draw(float delta)
    {
        _clock += delta;
        _frame = delta;
        _haze.Follow(_clock);
        _glow.Follow(_clock);
        _hazePaint.Tell("clock", (float)_clock);
        _glowPaint.Tell("clock", (float)_clock);
        if (_shining.Count > 0) _shining.RemoveAll(s => _clock - s.Born > s.Life);
        See();
    }

    /// <summary>Which ground is in view.</summary>
    private void See()
    {
        if (GetViewport()?.GetCamera3D() is not { } camera) return;
        Vector2 size = camera.GetViewport().GetVisibleRect().Size, least = new(float.MaxValue, float.MaxValue), most = -least;
        for (int n = 0; n < 5; n++)
        {
            Vector2 corner = (n switch { 0 => Vector2.Zero, 1 => Vector2.Right, 2 => Vector2.Down, 3 => Vector2.One, _ => new Vector2(0.5f, 0) }) * size;
            Vector3 from = camera.ProjectRayOrigin(corner), way = camera.ProjectRayNormal(corner);
            float far = way.Y < -0.05f ? Math.Clamp(from.Y / -way.Y, 0, 1200) : 1200; // never behind a camera that is under the ground
            var at = new Vector2(from.X + way.X * far, from.Z + way.Z * far);
            (least, most) = (least.Min(at), most.Max(at));
            // And the air over it, as high as aircraft fly: they stand in front of ground that is much farther away.
            float near = way.Y < -0.05f ? Math.Min(Math.Max(0, (from.Y - AirHigh) / -way.Y), far) : 0; // far is less than 0 for a camera under the water
            var air = new Vector2(from.X + way.X * near, from.Z + way.Z * near);
            (least, most) = (least.Min(air), most.Max(air));
        }
        const float rim = 45;
        _view = new Rect2(least - Vector2.One * rim, most - least + Vector2.One * 2 * rim);
        _far = camera.GlobalPosition.Y / Math.Max(0.3f, camera.GlobalBasis.Z.Y);
    }

    /// <summary>In the dark every shot, blast and fire lights the ground around it. Call it after Draw.</summary>
    public void Shine(NightView night)
    {
        _dark = true;
        foreach (Shining puff in _shining)
        {
            float age = (float)(_clock - puff.Born), part = age / puff.Life;
            if (age < 0 || part > 1) continue;
            switch (puff.Kind)
            {
                case Kind.Light:
                    // Small ones are lamps and sparks, which light nothing but themselves.
                    night.Glow(puff.Place, Math.Min(70, 5 + puff.Size * 3.4f), puff.Colour * (1.5f * (1 - part * part)));
                    break;
                case Kind.Tracer:
                    // What flies lights the ground below it, all along its way.
                    night.Glow(puff.Place + puff.Way * part, 5 + 9 * Math.Min(puff.Size, 1.2f), puff.Colour with { A = 1 } * (0.30f + 0.35f * Math.Min(puff.Size, 1)));
                    break;
                case Kind.Star:
                    night.Glow(puff.Place, Math.Min(70, 6 + puff.Size * 4), puff.Colour * (0.6f * (1 - part)));
                    break;
                case Kind.Fire:
                    night.Glow(puff.Place, 5 + puff.Size * 5, new Color(1f, 0.44f, 0.13f) * (0.2f * (1 - part)));
                    break;
                case Kind.Flame:
                    night.Glow(puff.Place, 4 + puff.Size * 5, new Color(1f, 0.44f, 0.13f) * (0.22f * Mathf.Sin(Mathf.Pi * part)));
                    break;
                case Kind.Blast:
                    // Its fire is out after a third of its time.
                    night.Glow(puff.Place, Math.Min(80, 8 + puff.Size * 3), new Color(1f, 0.50f, 0.17f) * (0.95f * Math.Max(0, 1 - part * 2.4f)));
                    break;
                case Kind.Bolt or Kind.Beam when puff.Size > 0.15f:
                    // A laser lights the ground all along.
                    float length = puff.Way.Length();
                    for (int n = 0; n < 6; n++) night.Glow(puff.Place + puff.Way * (n + 0.5f) / 6, 4 + length / 9, puff.Colour * (0.30f * (1 - part)));
                    break;
            }
        }
    }
}
