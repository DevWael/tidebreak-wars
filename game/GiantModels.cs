using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws the giants. Each is put together from parts that hang at joints: a body, what it carries, and legs of three pieces. The rules
/// say where the feet stand, and the legs are bent here so that they reach them; the body goes up and down with the ground under the
/// feet. The same parts are drawn while it grows in its dock, while it falls, and as a wreck. The measures are in docs/giants.md.
/// </summary>
public partial class GiantModels : Node3D
{
    /// <summary>How badly each looks, 0 to 1, by slot: Battle.Giants.cs says it.</summary>
    public readonly float[] Hurts = new float[Snapshot.Capacity];
    /// <param name="Plane">How high the hips are over the feet.</param>
    /// <param name="Top">The highest point over the feet, in m.</param>
    /// <param name="Thick">Half of its body, for when it lies there.</param>
    /// <param name="Step">How high a foot is lifted.</param>
    private sealed record Kit(string Name, int House, float Plane, float Top, float Thick, float Thigh, float Shin, float Step, Vector3[] Hips, Color Heat)
    {
        public bool Slender => Name == "longlight";
    }

    private static readonly Kit[] Kits =
    [
        new("longlight", 0, 26, 60, 7, 17, 19, 7.5f, [new(7, 0, 7), new(-7, 0, 7), new(7, 0, -7), new(-7, 0, -7)], new Color(0.5f, 0.85f, 1.5f)),
        new("domna", 1, 15, 51, 10, 9, 10, 4.5f, [new(9, 0, 10), new(-9, 0, 10), new(9, 0, 0), new(-9, 0, 0), new(9, 0, -10), new(-9, 0, -10)], new Color(1.5f, 0.6f, 0.15f)),
    ];

    private static readonly string[] Files = [.. ((string[])["body", "lantern", "ring", "bay", "thigh", "shin", "foot"]).Select(p => $"longlight-{p}"), .. ((string[])["body", "stack", "arm", "hammer", "ladle", "thigh", "shin", "foot"]).Select(p => $"domna-{p}")];
    /// <summary>The giant that a file belongs to, or nothing for other files.</summary>
    public static string? OwnerOf(string model) => Files.Contains(model) ? Kits.First(k => model.StartsWith(k.Name)).Name : null;
    /// <summary>All that it needs from the disk.</summary>
    public static IEnumerable<string> Needs => Files.SelectMany(f => (string[])[$"res://assets/units/{f}.glb", $"res://assets/units/{f}_colour.webp", $"res://assets/units/{f}_detail.webp"]); // no text
    /// <summary>All model files, for the budget.</summary>
    public static IEnumerable<string> All => Files.Select(f => $"res://assets/units/{f}.glb");

    private static Kit? Find(string model) { foreach (Kit kit in Kits) if (kit.Name == model) return kit; return null; } // for each unit in each picture
    public static bool Has(string model) => Find(model) != null;
    /// <summary>How high it is up to the top, over the ground.</summary>
    public static float HeightOf(string model) => Find(model)?.Top ?? 0;
    public static float LongOf(string model) => Find(model) is { } kit ? kit.Slender ? 40 : 44 : 0;

    /// <summary>A part that was shot off and lies about for a while.</summary>
    private sealed record Piece(string File, Transform3D From, Vector3 Way, Vector3 Axis, float Spin, double Born, Color Colour);
    private const float PieceStays = 45;

    /// <summary>How a giant stood when it was drawn last.</summary>
    internal sealed class Pose
    {
        public int Id = -1;
        public float Lantern, Ring, High, Wet, Tilt, Lean;
        public double Fired = -10;
        public float ShotWay;
        public int Frame = -1;              // the last picture in which it was drawn
        public bool Seen;                   // it was in the view then
        public Transform3D Body = Transform3D.Identity;
        public Vector3 Muzzle;
        public readonly Vector3[] Feet = new Vector3[6];
        public readonly bool[] Had = [true, true, true, true];
        public readonly Transform3D[] Places = new Transform3D[4]; // of the parts, for when one of them falls
        public Vector3 Hammer, Ladle;
    }

    private const int Levels = 4;
    private static readonly float[] FinerAbove = [900, 420, 150]; // points on the screen that the whole giant is high
    private readonly Dictionary<string, int> _files = Files.Select((f, n) => (f, n)).ToDictionary(f => f.f, f => f.n);
    private readonly Throng[] _groups = new Throng[Files.Length * Levels], _shadows = new Throng[Files.Length];
    private readonly ShaderMaterial[] _paintOf = new ShaderMaterial[Files.Length];
    private readonly Pose?[] _poses = new Pose?[Snapshot.Capacity]; // made for who is a giant
    private Pose PoseOf(int slot) => _poses[slot] ??= new Pose();
    private readonly List<Piece> _pieces = [];
    private readonly Landscape? _land;
    private readonly Edges _edges = new();
    private Vector3 _eye;
    private float _points, _delta;
    private double _clock;
    private int _frame;

    /// <param name="whole">False: nothing is there yet, and each call of More makes one part of the giants. All of them in one picture were a stop of 20 to 40 ms.</param>
    public GiantModels(Landscape? land = null, bool whole = true)
    {
        _land = land;
        if (whole) MakeAll();
    }

    private int _made;
    private bool IsWhole => _made == Files.Length;
    public void MakeAll() { while (!IsWhole) More(); }

    /// <summary>Makes one more part, if one is missing. True when all are there.</summary>
    public bool More()
    {
        if (!IsWhole)
        {
            int m = _made++;
            string file = Files[m];
            Mesh[] meshes = Standins.Levels($"res://assets/units/{file}.glb");
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://giant.gdshader") };
            paint.Tell("colour_map", Standins.Paint($"res://assets/units/{file}_colour.webp"));
            paint.Tell("detail_map", Standins.Paint($"res://assets/units/{file}_detail.webp"));
            _paintOf[m] = paint;
            Kit kit = Kits.First(k => file.StartsWith(k.Name));
            paint.Tell("house", kit.House);
            paint.Tell("heat", new Vector3(kit.Heat.R, kit.Heat.G, kit.Heat.B));
            for (int level = 0; level < Levels; level++) _groups[m * Levels + level] = Add(meshes[level], paint, GeometryInstance3D.ShadowCastingSetting.Off);
            _shadows[m] = Add(meshes[2], paint, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        }
        return IsWhole;
    }

    private Throng Add(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow) =>
        Throng.Under(this, mesh, paint, Landscape.Field(_land, new Vector3(-50, -30, -50), new Vector3(600, 150, 600)), shadow);

    private bool _close; // see UnitModels.Close

    public void Begin(Camera3D camera, float delta)
    {
        _frame++;
        foreach (Throng group in _groups) group.Begin();
        foreach (Throng shadow in _shadows) shadow.Begin();
        if (_close != UnitModels.Close) { _close = UnitModels.Close; for (int n = 0; n < _groups.Length; n++) if (n % Levels < 2) _groups[n].Casts(_close); }
        _edges.Look(camera);
        _eye = camera.GlobalPosition;
        _points = (Weigh.Lines > 0 ? Weigh.Lines : camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale) / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2));
        _delta = delta;
        _clock += delta;
    }

    // ---- One that lives ----

    /// <param name="tick">The time of the match, with the part of the tick that has passed.</param>
    /// <param name="aim">Direction in which it shoots, in the world. Without one its lantern looks around.</param>
    /// <param name="ground">The height of the ground at a place.</param>
    public void Draw(GiantView giant, UnitType type, int team, int player, Vector3 place, float heading, float level, float tick, float? aim, Func<float, float, float> ground, bool sleeps = false, float shines = 1, Color? coat = null)
    {
        if (Find(type.Model) is not { } kit) return;
        Pose pose = PoseOf(giant.Slot);
        if (pose.Id != giant.Id) pose = _poses[giant.Slot] = new Pose { Id = giant.Id };
        // Of one that comes into sight, or out of a save, nothing falls: what it has lost lies elsewhere since long.
        bool known = pose.Frame == _frame - 1;
        pose.Frame = _frame;
        if (!known) for (int n = 0; n < 4; n++) pose.Had[n] = giant.Parts[n] > 0;
        GiantPlan plan = GiantPlan.Of(type);
        Color colour = coat ?? Paint.Of(team, player);

        // The feet, and the ground that carries it.
        int feet = kit.Hips.Length, stand = 0;
        float carries = 0, lean = 0;
        for (int n = 0; n < feet; n++)
        {
            (Vector3 to, Vector3 from, int lifted) = giant.Feet[n];
            float part = lifted > 0 ? Math.Clamp((tick - lifted) / plan.Lift, 0, 1) : 1;
            Vector3 foot = from.Lerp(to, Mathf.SmoothStep(0.08f, 0.92f, part));
            // It goes up quickly, hangs there, and comes down hard.
            foot.Y = Mathf.Lerp(from.Y, to.Y, part) + (part < 1 ? kit.Step * Mathf.Sin(Mathf.Pi * Mathf.Pow(part, 0.8f)) : 0);
            pose.Feet[n] = foot;
            if (n == giant.LostLeg) { lean += Math.Sign(kit.Hips[n].X) * 0.05f; continue; }
            carries += to.Y;
            stand++;
            if (part < 1) lean += Math.Sign(kit.Hips[n].X) * 0.018f; // it hangs a little to the side of a lifted leg
        }
        carries /= Math.Max(1, stand);
        float wakes = Math.Clamp(1 - (giant.WakesAt - tick) / World.Wakes, 0, 1);
        // In its dock it crouches. Then it stands up, slowly, and the last half with a jerk.
        float up = wakes >= 1 ? 1 : 0.58f + 0.42f * (0.45f * Mathf.SmoothStep(0.25f, 0.6f, wakes) + 0.55f * Mathf.SmoothStep(0.68f, 0.92f, wakes));
        float high = carries + kit.Plane * up - (giant.LostLeg >= 0 ? kit.Plane * 0.07f : 0) + 0.25f * Mathf.Sin((float)_clock * 0.9f + giant.Slot) * wakes;
        (pose.High, pose.Lean) = known ? (Mathf.Lerp(pose.High, high, 1 - Mathf.Exp(-2.6f * _delta)), Mathf.Lerp(pose.Lean, lean, 1 - Mathf.Exp(-3 * _delta))) : (high, lean);
        Basis turn = new Basis(Vector3.Up, heading) * new Basis(Vector3.Back, -pose.Lean) * new Basis(Vector3.Right, 0.012f * Mathf.Sin((float)_clock * 1.1f));
        var body = new Transform3D(turn, new Vector3(place.X, pose.High, place.Z));

        // Its lights come on one after the other, and the sea puts out the fire.
        float glow = wakes < 1 ? Mathf.SmoothStep(0.15f, 0.9f, wakes) * (wakes < 0.75f && Mathf.Sin((float)_clock * 23) + Mathf.Sin((float)_clock * 37) > 1.1f ? 0.25f : 1) : giant.Cold ? 0.12f : 1;
        glow = sleeps ? shines : glow * shines;
        pose.Wet = wakes < 1 && !sleeps ? 1 : Mathf.MoveToward(pose.Wet, 0, _delta / 18);
        if (giant.FellAt > 0)
        {
            float since = (tick - giant.FellAt) / Tide.TicksPerSecond;
            glow *= since < World.HitsGround / 20f && Mathf.Sin((float)_clock * 19) + Mathf.Sin((float)_clock * 31) > 0 ? 0.9f - 0.08f * since : 0.05f;
            Topple(kit, body, pose.Feet, giant.Fall, since, ground, out body);
        }
        float wanted = aim is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : 0;
        if (_clock - pose.Fired < 1.6) (aim, wanted) = (0, Mathf.Wrap(pose.ShotWay - heading, -Mathf.Pi, Mathf.Pi));
        pose.Lantern = Mathf.Wrap(aim != null ? Mathf.RotateToward(pose.Lantern, wanted, 2.4f * _delta) : pose.Lantern + 0.42f * _delta * glow, -Mathf.Pi, Mathf.Pi);
        pose.Ring = (pose.Ring + _delta * (0.25f + 1.1f * giant.Shield) * glow) % Mathf.Tau;
        int left = 0;
        for (int n = 0; n < 4; n++) if (giant.Parts[n] > 0) left |= 1 << n;
        float struck = (tick - giant.Struck) / Tide.TicksPerSecond;
        Assemble(kit, pose, body, pose.Feet, left, giant.LostLeg, colour, new Color(glow, 1000, pose.Wet, giant.FellAt > 0 ? 0.35f : -Hurts[giant.Slot]), level, giant.FellAt == 0 && struck < 2.2f ? (struck, giant.At) : null);
        for (int n = 0; n < 4; n++)
        {
            if (giant.Parts[n] <= 0 && pose.Had[n] && pose.Seen) Drop(kit, pose, n, giant.LostLeg, colour);
            pose.Had[n] = giant.Parts[n] > 0;
        }
    }

    /// <summary>
    /// The fall. It shudders, its knees give way, and then it goes over like a tower, slowly at first and faster and faster. The legs are
    /// drawn together under it.
    /// </summary>
    private static void Topple(Kit kit, Transform3D body, Vector3[] feet, Vector3 way, float since, Func<float, float, float> ground, out Transform3D fallen)
    {
        const float begins = 1.8f, hits = World.HitsGround / 20f;
        Vector3 root = new(body.Origin.X, body.Origin.Y - kit.Plane, body.Origin.Z), top = root + way * kit.Top;
        root.Y = ground(root.X, root.Z);
        float part = Math.Clamp((since - begins) / (hits - begins), 0, 1), most = Mathf.Pi / 2 - Mathf.Atan2(ground(top.X, top.Z) + 2.5f - (root.Y + kit.Thick * 0.75f), kit.Top * 0.9f);
        float angle = since < hits ? 0.02f * Mathf.Min(since, begins) * (1 + 0.6f * Mathf.Sin(since * 21)) + most * Mathf.Pow(part, 2.7f) : most - 0.035f * Mathf.Exp(-(since - hits) * 3) * Mathf.Abs(Mathf.Cos((since - hits) * 9));
        float sinks = kit.Plane * 0.22f * Mathf.SmoothStep(0.3f, 3.2f, since), drawn = 1 - 0.62f * Mathf.SmoothStep(0.1f, 0.9f, part);
        var over = new Basis(Vector3.Up.Cross(way).Normalized(), angle);
        Vector3 lift = Vector3.Up * kit.Thick * 0.75f * Mathf.Sin(angle);
        fallen = new Transform3D(over * body.Basis, root + lift + over * (body.Origin - root + Vector3.Down * sinks));
        for (int n = 0; n < feet.Length; n++)
        {
            Vector3 foot = feet[n] - root;
            foot = root + lift + over * new Vector3(foot.X * drawn, foot.Y, foot.Z * drawn);
            foot.Y = Math.Max(foot.Y, ground(foot.X, foot.Z) - 0.5f);
            feet[n] = foot;
        }
    }

    /// <summary>For the pictures of the cards: one that stands there, awake.</summary>
    public void DrawStanding(UnitType type, float heading)
    {
        GiantPlan plan = GiantPlan.Of(type);
        var turn = new Basis(Vector3.Up, heading);
        (Vector3, Vector3, int)[] feet = [.. plan.Feet.Select(f => turn * new Vector3(f.Side, 0, f.Ahead) / 1000f).Select(f => (f, f, 0))];
        Draw(new GiantView(0, type.Index, -1000, 0, Vector3.Zero, feet, [1, 1, 1, 1], -1, 1, -1000, -1000, Vector3.Zero, false), type, 0, 0, Vector3.Zero, heading, -100, 0, heading - 0.35f, (_, _) => 0);
    }

    // ---- One that lies there ----

    public void DrawWreck(WreckView wreck, UnitType type, int team, int player, Func<float, float, float> ground)
    {
        if (Find(type.Model) is not { } kit) return;
        GiantPlan plan = GiantPlan.Of(type);
        var turn = new Basis(Vector3.Up, wreck.Heading);
        var feet = new Vector3[6];
        float carries = 0;
        for (int n = 0; n < kit.Hips.Length; n++)
        {
            feet[n] = wreck.Place + turn * new Vector3(plan.Feet[n].Side, 0, plan.Feet[n].Ahead) / 1000f;
            feet[n].Y = ground(feet[n].X, feet[n].Z);
            carries += feet[n].Y / kit.Hips.Length;
        }
        Topple(kit, new Transform3D(turn, new Vector3(wreck.Place.X, carries + kit.Plane, wreck.Place.Z)), feet, wreck.Fall, 100, ground, out Transform3D body);
        Assemble(kit, new Pose { Lantern = 0.7f, Ring = 0.4f }, body, feet, wreck.Left, wreck.LostLeg, Paint.Of(team, player), new Color(0, 1000, 0, 0.72f), -100, null);
    }

    // ---- One that is built ----

    /// <summary>How it grows in its dock: the feet first, then the body from below, and at last cranes set down what it carries.</summary>
    /// <param name="part">From 0 to 1.</param>
    /// <returns>Where the welders work now.</returns>
    public Vector3 DrawGrowing(UnitType type, int team, int player, Vector3 place, float heading, float part, Func<float, float, float> ground)
    {
        if (Find(type.Model) is not { } kit) return place;
        GiantPlan plan = GiantPlan.Of(type);
        var turn = new Basis(Vector3.Up, heading);
        var feet = new Vector3[6];
        float carries = 0;
        for (int n = 0; n < kit.Hips.Length; n++)
        {
            feet[n] = place + turn * new Vector3(plan.Feet[n].Side, 0, plan.Feet[n].Ahead) / 1000f;
            feet[n].Y = ground(feet[n].X, feet[n].Z);
            carries += feet[n].Y / kit.Hips.Length;
        }
        float tall = kit.Plane * 0.58f + (kit.Slender ? 26 : 22) + 1, edge = carries + tall * Math.Clamp(part / 0.72f, 0, 1);
        Assemble(kit, new Pose(), new Transform3D(turn, new Vector3(place.X, carries + kit.Plane * 0.58f, place.Z)), feet, 15, -1, Paint.Of(team, player), new Color(0.04f, part >= 0.72f ? 1000 : edge, 0, 0), -100, null, part);
        return new Vector3(place.X, Math.Min(edge, carries + tall), place.Z);
    }

    // ---- One whose dock was broken ----

    /// <summary>A giant that was never finished. It lies in the ruin of its dock as long as that is seen.</summary>
    public sealed class Half
    {
        internal UnitType Type = null!;
        internal Color Colour;
        internal float Heading, Part, Side;      // how far it was, and to which side it leans
        internal double Born;
        internal readonly Pose Pose = new();
        public Vector3 Place { get; internal set; }
        /// <summary>Seconds since its dock was broken, and until it goes into the ground.</summary>
        public float Age { get; internal set; }
        public float Stays { get; set; } = 48;
        /// <summary>The middle of what is left of it.</summary>
        public Vector3 Heart { get; internal set; }
        /// <summary>From 0 to 1: how much of it was there.</summary>
        public float Whole => Part;
        internal bool Began, Lay;
    }

    /// <summary>When its belly hits the ground, in seconds.</summary>
    private const float HalfFalls = 1.9f, HalfSinks = 7;
    private readonly List<Half> _halves = [];
    public IReadOnlyList<Half> Halves => _halves;

    public void Abandon(UnitType type, int team, int player, Vector3 place, float heading, float part) =>
        _halves.Add(new Half { Type = type, Colour = Paint.Of(team, player), Place = place, Heading = heading, Part = part, Side = place.X * 0.7f + place.Z, Born = _clock, Heart = place });

    /// <summary>Its legs give way, it comes down between them and leans over, and what the cranes had set on it falls off.</summary>
    /// <param name="lands">Called once for each, when it hits the ground.</param>
    public void DrawHalves(Func<float, float, float> ground, Action<Half> lands)
    {
        _halves.RemoveAll(h => _clock - h.Born > h.Stays + HalfSinks);
        foreach (Half half in _halves)
        {
            if (Find(half.Type.Model) is not { } kit) continue;
            GiantPlan plan = GiantPlan.Of(half.Type);
            float age = half.Age = (float)(_clock - half.Born), fell = Math.Min(1, age / HalfFalls), down = fell * fell;
            var turn = new Basis(Vector3.Up, half.Heading);
            var way = new Vector3(Mathf.Sin(half.Side), 0, Mathf.Cos(half.Side));
            // Down between its legs, a little bounce, and over to the side where the first leg broke.
            float tilt = (kit.Slender ? 0.24f : 0.17f) * (down + 0.10f * Mathf.Exp(-(age - HalfFalls) * 4) * (age > HalfFalls ? Mathf.Sin((age - HalfFalls) * 11) : 0)), gone = 36 * Mathf.SmoothStep(half.Stays, half.Stays + HalfSinks, age);
            int feet = kit.Hips.Length, broken = -1;
            float carries = 0, most = -1;
            for (int n = 0; n < feet; n++)
            {
                Vector3 foot = turn * new Vector3(plan.Feet[n].Side, 0, plan.Feet[n].Ahead) / 1000f;
                if (foot.Normalized().Dot(way) is var towards && towards > most) (most, broken) = (towards, n);
                foot = half.Place + foot * (1 + 0.28f * down);
                foot.Y = ground(foot.X, foot.Z);
                carries += foot.Y / feet;
                half.Pose.Feet[n] = foot with { Y = foot.Y - gone };
            }
            float stood = kit.Plane * 0.58f, sinks = (stood - (kit.Slender ? 3.2f : 2.2f)) * down, tall = stood + (kit.Slender ? 26 : 22) + 1;
            var over = new Basis(Vector3.Up.Cross(way).Normalized(), tilt);
            var body = new Transform3D(over * turn, new Vector3(half.Place.X, carries + stood - sinks - gone, half.Place.Z) + way * 2.5f * down);
            float edge = half.Part >= 0.72f ? 1000 : carries + tall * half.Part / 0.72f - sinks - gone;
            half.Heart = body.Origin + Vector3.Up * Math.Min(5, half.Part * 8);
            if (half.Part < 0.35f) broken = -1; // nothing but feet yet
            bool first = !half.Began;
            half.Began = true;
            Assemble(kit, half.Pose, body, half.Pose.Feet, 0, first ? -1 : broken, half.Colour, new Color(0.04f * (1 - down), edge, 0, 0.6f * Mathf.SmoothStep(0, 3, age)), -100, null, half.Part);
            if (first && half.Pose.Seen)
            {
                if (broken >= 0) Drop(kit, half.Pose, (int)GiantPart.Leg, broken, half.Colour);
                foreach ((GiantPart part, float from) in kit.Slender ? [(GiantPart.Side, 0.74f), (GiantPart.Back, 0.82f), (GiantPart.Main, 0.90f)] : ((GiantPart, float)[])[(GiantPart.Back, 0.74f), (GiantPart.Side, 0.82f), (GiantPart.Main, 0.90f)])
                    if (half.Part >= from) Drop(kit, half.Pose, (int)part, -1, half.Colour);
            }
            if (half.Lay || age < HalfFalls) continue;
            half.Lay = true;
            lands(half);
        }
    }

    // ---- To put it together ----

    /// <param name="left">The parts that it still has, one bit each.</param>
    /// <param name="state">What the shader wants to know: see giant.gdshader.</param>
    /// <param name="strike">Seconds since the hammer was raised, and where it comes down.</param>
    /// <param name="built">Below 1 it is still in its dock, and what is not there yet hangs from the cranes or is missing.</param>
    private void Assemble(Kit kit, Pose pose, Transform3D body, Vector3[] feet, int left, int lostLeg, Color colour, Color state, float level, (float Since, Vector3 At)? strike, float built = 1)
    {
        pose.Body = body;
        pose.Seen = false;
        // Its shots start there, also when it stands beside the view.
        pose.Muzzle = body * (kit.Slender ? new Transform3D(new Basis(Vector3.Up, pose.Lantern), new Vector3(0, 26, 0)) * new Vector3(0, 3.7f, 4.4f) : new Vector3(-16, 9, 23));
        if (!_edges.See(body.Origin, kit.Top + 15)) return;
        pose.Seen = true;
        float size = kit.Top * _points / (body.Origin - _eye).Length() * (_close ? UnitModels.Closer : Video.Get(Setting.UnitDetail) is var fine && fine == 0 ? 0.6f : fine == 3 ? 1.6f : 1);
        int coarse = 0;
        while (coarse < Levels - 1 && size < FinerAbove[coarse]) coarse++;
        bool Has(GiantPart part) => (left & 1 << (int)part) != 0;
        void Put(string part, Transform3D where, float wet = -1)
        {
            int m = _files[$"{kit.Name}-{part}"];
            Color with = wet < 0 ? state : state with { B = Math.Max(state.B, wet) };
            _groups[m * Levels + coarse].Put(where, colour, with);
            if (!_close || coarse > 1) _shadows[m].Put(where, colour, with);
        }
        // What a crane sets down comes from above. False: it is not there yet.
        bool Hangs(float from, out Vector3 up)
        {
            up = built >= 1 ? Vector3.Zero : Vector3.Up * 15 * (1 - Mathf.SmoothStep(from, from + 0.09f, built));
            return built >= from;
        }

        Put("body", body);
        if (kit.Slender)
        {
            pose.Places[0] = body * new Transform3D(new Basis(Vector3.Up, pose.Lantern), new Vector3(0, 26, 0));
            pose.Places[1] = body * new Transform3D(new Basis(Vector3.Up, pose.Ring), new Vector3(0, 17, 0));
            pose.Places[2] = body * new Transform3D(Basis.Identity, new Vector3(0, 7, -8));
            pose.Muzzle = pose.Places[0] * new Vector3(0, 3.7f, 4.4f);
            if (Has(GiantPart.Side) && Hangs(0.74f, out Vector3 up)) Put("ring", Moved(pose.Places[1], up));
            if (Has(GiantPart.Back) && Hangs(0.82f, out up)) Put("bay", Moved(pose.Places[2], up));
            if (Has(GiantPart.Main) && Hangs(0.90f, out up)) Put("lantern", Moved(pose.Places[0], up));
        }
        else
        {
            pose.Places[2] = body * new Transform3D(Basis.Identity, new Vector3(0, 18, -7));
            if (Has(GiantPart.Back) && Hangs(0.74f, out Vector3 up)) Put("stack", Moved(pose.Places[2], up));
            if (Hangs(0.82f, out up)) Arm(1, "hammer", GiantPart.Side, up);
            if (Hangs(0.90f, out up)) Arm(-1, "ladle", GiantPart.Main, up);
        }
        for (int n = 0; n < kit.Hips.Length; n++)
        {
            if (n == lostLeg) { Put("thigh", Limb(body * kit.Hips[n], body.Basis * new Vector3(Math.Sign(kit.Hips[n].X), -1.4f, 0), body.Basis.Y, 1)); continue; }
            Vector3 hip = body * kit.Hips[n], ankle = feet[n] + Vector3.Up * 2, outward = body.Basis * (kit.Hips[n] with { Y = 0 } + (kit.Slender ? Vector3.Zero : new Vector3(Math.Sign(kit.Hips[n].X) * 9, 0, 0)));
            Vector3 knee = Bend(ref hip, ankle, kit.Thigh, kit.Shin, outward.Normalized() + body.Basis.Y * (kit.Slender ? 1.1f : 0.7f), out float longer);
            float wet = feet[n].Y < level - 0.5f ? 1 : -1;
            Put("thigh", Limb(hip, knee - hip, body.Basis.Y, longer), knee.Y < level + 2 ? wet : -1);
            Put("shin", Limb(knee, ankle - knee, outward, longer), wet);
            var stands = new Basis(Vector3.Up, Mathf.Atan2(body.Basis.Z.X, body.Basis.Z.Z));
            if (Math.Abs(body.Basis.Y.Y) < 0.8f) stands = body.Basis; // it lies there
            Put("foot", new Transform3D(stands, ankle), wet);
            pose.Places[3] = new Transform3D(stands, ankle);
        }

        void Arm(int side, string tool, GiantPart part, Vector3 up)
        {
            Vector3 shoulder = body * new Vector3(13 * side, 14, 5) + up, rest = body * (side > 0 ? new Vector3(17, 1, 19) : new Vector3(-16, 8, 23)) + up, to = rest;
            if (side > 0 && strike is { } blow)
            {
                // Up and back, down like a rock, a rest on the ground, and slowly home.
                Vector3 raised = body * new Vector3(15, 33, 9), hits = blow.At + Vector3.Up * 4;
                to = blow.Since < 0.38f ? rest.Lerp(raised, Mathf.SmoothStep(0, 0.38f, blow.Since)) : blow.Since < 0.6f ? raised.Lerp(hits, Mathf.Pow((blow.Since - 0.38f) / 0.22f, 2)) : hits.Lerp(rest, Mathf.SmoothStep(1.0f, 2.2f, blow.Since));
            }
            float fired = (float)(_clock - pose.Fired);
            if (side < 0 && fired < 1.6f) to += body.Basis * (fired < 0.25f ? new Vector3(0, 9, 3) * (fired / 0.25f) : new Vector3(0, 9, 3) * (1 - Mathf.SmoothStep(0.25f, 1.6f, fired)));
            if (state.A > 0) to = body * (side > 0 ? new Vector3(20, 4, 12) : new Vector3(-21, 7, 11));
            Vector3 elbow = Bend(ref shoulder, to, 11, 12, body.Basis * new Vector3(side * 0.8f, 0.7f, -0.7f), out _);
            Put("arm", Limb(shoulder, elbow - shoulder, body.Basis.Y, 1));
            Transform3D fore = Limb(elbow, to - elbow, body.Basis.Y, 1);
            pose.Places[side > 0 ? 1 : 0] = fore;
            if (side > 0) pose.Hammer = fore * new Vector3(0, 0, 11); else { pose.Ladle = fore * new Vector3(0, 1.4f, 9); pose.Muzzle = pose.Ladle; }
            if (Has(part)) Put(tool, fore);
        }
    }

    private static Transform3D Moved(Transform3D where, Vector3 by) => new(where.Basis, where.Origin + by);

    /// <summary>A piece from one joint towards the next, with its back as near to this direction as it can be.</summary>
    private static Transform3D Limb(Vector3 from, Vector3 way, Vector3 back, float longer)
    {
        Vector3 z = way.Normalized(), x = back.Cross(z);
        x = x.LengthSquared() < 0.001f ? Vector3.Right : x.Normalized();
        return new Transform3D(new Basis(x, z.Cross(x), z * longer), from);
    }

    /// <summary>Where the knee is between a hip and an ankle. When they are too far apart the pieces slide out of each other a little.</summary>
    private static Vector3 Bend(ref Vector3 hip, Vector3 ankle, float upper, float lower, Vector3 towards, out float longer)
    {
        Vector3 way = ankle - hip;
        float far = Math.Max(way.Length(), Math.Abs(upper - lower) + 0.5f);
        longer = Math.Max(1, far / ((upper + lower) * 0.995f));
        (upper, lower) = (upper * longer, lower * longer);
        way = way.Normalized();
        float along = (far * far + upper * upper - lower * lower) / (2 * far), aside = Mathf.Sqrt(Math.Max(0, upper * upper - along * along));
        Vector3 bow = towards - way * towards.Dot(way);
        return hip + way * along + (bow.LengthSquared() < 0.001f ? Vector3.Up : bow.Normalized()) * aside;
    }

    // ---- Parts that fall ----

    private void Drop(Kit kit, Pose pose, int part, int leg, Color colour)
    {
        string[] files = (GiantPart)part switch
        {
            GiantPart.Main => kit.Slender ? ["lantern"] : ["ladle"],
            GiantPart.Side => kit.Slender ? ["ring"] : ["hammer"],
            GiantPart.Back => kit.Slender ? ["bay"] : ["stack"],
            _ => ["shin", "foot"],
        };
        for (int n = 0; n < files.Length; n++)
        {
            Transform3D from = pose.Places[part];
            if (part == (int)GiantPart.Leg && leg >= 0) from = new Transform3D(pose.Body.Basis, pose.Feet[leg] + Vector3.Up * (2 + 6 * (1 - n)));
            Vector3 way = from.Origin - pose.Body.Origin with { Y = from.Origin.Y };
            way = way.LengthSquared() < 9 ? pose.Body.Basis.X : way.Normalized();
            _pieces.Add(new Piece($"{kit.Name}-{files[n]}", from, way * 7 + Vector3.Up * 6, Vector3.Up.Cross(way).Normalized(), 0.9f + 0.3f * n, _clock, colour));
        }
    }

    /// <summary>What was shot off falls, lies there and later sinks into the ground.</summary>
    /// <param name="lands">Called once where one hits the ground.</param>
    public void DrawPieces(Func<float, float, float> ground, Action<Vector3> lands, Action<Vector3, float> burns)
    {
        _pieces.RemoveAll(p => _clock - p.Born > PieceStays);
        foreach (Piece piece in _pieces)
        {
            float age = (float)(_clock - piece.Born), before = age - _delta, time = LandsAfter(piece, ground), fell = Math.Min(age, time);
            Vector3 place = At(piece, fell);
            if (age >= time) place.Y = ground(place.X, place.Z) + 1.5f - 6 * Mathf.SmoothStep(PieceStays - 6, PieceStays, age);
            if (before < time && age >= time) lands(place);
            burns(place, Math.Clamp(1 - age / (PieceStays * 0.6f), 0, 1));
            var where = new Transform3D(new Basis(piece.Axis, piece.Spin * fell) * piece.From.Basis, place);
            int m = _files[piece.File], level = 1;
            _groups[m * Levels + level].Put(where, piece.Colour, new Color(0.1f, 1000, 0, 0.55f));
            _shadows[m].Put(where, piece.Colour, new Color(0, 1000, 0, 0));
        }

        static Vector3 At(Piece piece, float age) => piece.From.Origin + piece.Way * age + Vector3.Down * 9 * age * age;

        static float LandsAfter(Piece piece, Func<float, float, float> ground)
        {
            for (float age = 0; age < 5; age += 0.1f) if (At(piece, age) is var at && at.Y < ground(at.X, at.Z) + 1.5f) return age;
            return 5;
        }
    }

    public void End()
    {
        foreach (Throng group in _groups) group.End();
        foreach (Throng shadow in _shadows) shadow.End();
    }

    // ---- For the effects ----

    /// <summary>Its great weapon fires. Returns the lamp or the ladle, where the shot starts.</summary>
    public Vector3 Fire(int slot, Vector3 target)
    {
        Pose pose = PoseOf(slot);
        pose.ShotWay = Mathf.Atan2(target.X - pose.Body.Origin.X, target.Z - pose.Body.Origin.Z);
        if (_clock - pose.Fired > 1) pose.Fired = _clock;
        return pose.Muzzle;
    }

    /// <summary>A place on its body as it was last drawn, and the direction of its lantern in the world.</summary>
    public Vector3 PlaceOn(int slot, Vector3 spot) => PoseOf(slot).Body * spot;
    public Vector3 MuzzleOf(int slot) => PoseOf(slot).Muzzle;
    public Vector3 LadleOf(int slot) => PoseOf(slot).Ladle;
    public Vector3 FootOf(int slot, int foot) => PoseOf(slot).Feet[foot];
    public float LanternOf(int slot) => PoseOf(slot).Body.Basis.GetEuler().Y + PoseOf(slot).Lantern;
}
