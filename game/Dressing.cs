using Godot;

namespace TidebreakWars.Game;

/// <summary>What somebody of a crew does.</summary>
public enum Duty
{
    /// <summary>He stands there and looks around.</summary>
    Stands,
    /// <summary>The same, and now and then he lifts his glasses.</summary>
    Looks,
    /// <summary>He scrubs the deck.</summary>
    Scrubs,
    /// <summary>His hands are at a gun.</summary>
    Serves,
    /// <summary>He goes to and fro between two places.</summary>
    Walks,
    /// <summary>He takes a round from below and pushes it into the gun.</summary>
    Loads,
    /// <summary>He sits on a bench.</summary>
    Sits,
}

/// <summary>One of a crew: where he stands on the model, in m of its file, and where he looks (0 ahead, in radians). Part 1 turns with the turret. To: the other end of his way.</summary>
public readonly record struct Hand(Duty Duty, float X, float Y, float Z, float Turn = 0, int Part = 0, float ToX = 0, float ToZ = 0)
{
    /// <summary>Where he is when nobody comes, and what he does there.</summary>
    public (float X, float Z, float Turn, Duty Duty)? Rests { get; init; }
    public Hand From(float x, float z, float turn = 0, Duty duty = Duty.Stands) => this with { Rests = (x, z, turn, duty) };
}

/// <summary>Blades that turn too fast to see: their mast, how far they reach, how many there are, and whether they pull ahead or lift.</summary>
public readonly record struct Blur(float X, float Y, float Z, float Wide, int Blades, bool Ahead = false);

/// <param name="Beat">0 burns, 1 blinks slowly, 2 flashes twice.</param>
public readonly record struct Lamp(float X, float Y, float Z, Glow Glow, int Beat = 0, float Size = 0.5f, int Part = 0);
public enum Glow { White, Red, Green, Amber, Side }

/// <summary>A piece of cut glass on a model, instead of the painted one below it.</summary>
public readonly record struct Gem(string Shape, float X, float Y, float Z, float Light = 1, int Part = 0, float Size = 1, float Tilt = 0, float Turn = 0);

/// <summary>What a model wears besides itself.</summary>
public sealed record Outfit(Hand[]? Crew = null, Blur[]? Blurs = null, Lamp[]? Lamps = null, Gem[]? Gems = null, CrewKind Kind = CrewKind.Sailor);

/// <summary>
/// What gives life to ships, aircraft and guns and is not part of their models: crews, the breath of spinning blades, lamps that blink, glass through which
/// one looks. All of it is for the eye. The places are in Dressing.Places.cs, tools/deck_places.py measures them. Each kind is one drawing for all models.
/// </summary>
public sealed partial class Dressing : Node3D
{
    private readonly Posts _crews;
    private readonly Throng _blurs, _lamps;
    private readonly Dictionary<string, Throng> _gems = [];
    private readonly Landscape? _land;
    private readonly bool _wide;
    private Vector3 _eye;
    private float _points;
    private double _clock;
    private const float Tall = 1.75f, Large = 1.12f; // a crew is a little larger than life
    /// <summary>Off for pictures of how it was before.</summary>
    public static bool Shows { get; } = !OS.GetCmdlineUserArgs().Contains("--bare");

    public Dressing(Landscape? land, bool wide)
    {
        (_land, _wide) = (land, wide);
        _crews = new Posts(this, Field, CrewKind.Sailor, CrewKind.Gunner, CrewKind.Worker, CrewKind.Matros, CrewKind.Kanonier, CrewKind.Smith);
        _blurs = Add(new PlaneMesh { Size = Vector2.One * 2 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://rotor.gdshader") }, false);
        _lamps = Add(new QuadMesh { Size = Vector2.One * 2 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://night_dot.gdshader") }, false);
        foreach (string shape in Cuts.Keys) _gems[shape] = Add(ShapeOf(Cuts[shape]), Glass(Cuts[shape]), false);
        foreach ((string model, (_, Cut glass)) in Canopies) _gems[model] = Add(ShapeOf(glass), Glass(glass), false);
    }

    private Aabb Field => Landscape.Field(_land, new Vector3(-50, -20, -50), _wide ? new Vector3(900, 200, 700) : new Vector3(600, 120, 600));

    private Throng Add(Mesh mesh, Material paint, bool shadow) => Throng.Under(this, mesh, paint, Field, shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);

    private Throng[]? _all;
    private Throng[] All => _all ??= [_blurs, _lamps, .. _gems.Values];

    public void Begin(Vector3 eye, float points, double clock)
    {
        foreach (Throng one in All) one.Begin();
        (_eye, _points, _clock) = (eye, points, clock);
        _crews.Begin(eye, points, clock);
    }

    /// <summary>The lamp of a searchlight.</summary>
    public void Shine(Vector3 at, float size) => _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * size), at), new Color(1.5f, 1.45f, 1.3f), new Color(0, 0, 0));
    public void Shine(Vector3 at, float size, Color light) => _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * size), at), light, new Color(0, 0, 0));

    public void End() { foreach (Throng one in All) one.End(); _crews.End(); }

    /// <summary>How many hands stand on decks now: for the self-test.</summary>
    internal int Hands => _crews.Count;

    public static bool Has(string model) => Outfits.ContainsKey(model);
    public static bool HasLamps(string model) => Outfits.TryGetValue(model, out Outfit? one) && one.Lamps != null;

    /// <summary>Puts on what a model wears. Call it for each that is drawn.</summary>
    /// <param name="who">Its number, so that no two crews do the same at the same time.</param>
    /// <param name="where">Where the model is, with its size.</param>
    /// <param name="colour">The paint of its side, as Paint.Of gives it.</param>
    /// <param name="ring">Around what its turret turns, and how far it has turned.</param>
    /// <param name="spins">How fast its blades turn, 0 to 1.</param>
    /// <param name="burnt">0 for a whole one, 1 for a wreck.</param>
    /// <param name="lit">Whether its lamps burn.</param>
    /// <param name="since">How long ago it fired, in s: men duck.</param>
    /// <param name="larger">How much larger than life it is drawn, as on the coast of the conquest.</param>
    public void Wear(string model, int who, in Transform3D where, Color colour, Vector3 ring, float turret, float spins, float burnt, bool lit = true, float larger = 1, float since = 10, bool manned = true, float mans = 1, float lift = 0, Vector3 joint = default)
    {
        if (!Shows || !Outfits.TryGetValue(model, out Outfit? outfit)) return;
        float seen = _points / Math.Max(1, (where.Origin - _eye).Length()); // points of the picture for a metre
        Transform3D turned = where;
        if (turret != 0) { var turn = new Basis(Vector3.Up, turret); turned = where * new Transform3D(turn, ring - turn * ring); }
        if (outfit.Gems != null)
            foreach (Gem gem in outfit.Gems)
            {
                Transform3D held = gem.Part > 0 ? turned : where;
                if (gem.Part > 0 && lift != 0) { var up = new Basis(Vector3.Right, -lift); held *= new Transform3D(up, joint - up * joint); }
                Transform3D stands = held * new Transform3D(new Basis(Vector3.Up, gem.Turn) * new Basis(Vector3.Right, gem.Tilt) * Basis.FromScale(Vector3.One * gem.Size), new Vector3(gem.X, gem.Y, gem.Z));
                _gems[gem.Shape].Put(stands, Cuts[gem.Shape].Light is { } own ? own.Lerp((colour with { A = 1 }) * 2, 0.2f) : Inside(colour), new Color(lit ? gem.Light : 0.12f, who * 0.71f % 6, burnt, 0));
            }
        if (Canopies.TryGetValue(model, out var canopy) && seen > 4) _gems[model].Put(where * new Transform3D(Basis.Identity, canopy.Place), Inside(colour), new Color(lit ? 1 : 0.2f, who * 0.71f % 6, burnt, 0));
        if (burnt > 0) return;
        if (outfit.Blurs != null && spins > 0.004f && seen > 2)
            for (int n = 0; n < outfit.Blurs.Length; n++)
            {
                Blur blur = outfit.Blurs[n];
                // Where there are many, each starts a moment after the one before.
                float runs = outfit.Blurs.Length < 4 || spins >= 1 ? spins : Math.Clamp(Mathf.Sqrt(spins) * (1 + 0.55f * (outfit.Blurs.Length - 1)) - 0.55f * n, 0, 1);
                if (runs <= 0.05f) continue;
                Basis lies = blur.Ahead ? new Basis(Vector3.Right, Mathf.Pi / 2) : Basis.Identity;
                float round = (float)(_clock * (n % 2 == 0 ? 7.3 : -6.1) + who) % Mathf.Tau;
                _blurs.Put(where * new Transform3D(lies * Basis.FromScale(Vector3.One * blur.Wide), new Vector3(blur.X, blur.Y + Bent(blur.X), blur.Z)), new Color(0.95f, 0.62f, 0.16f, Mathf.SmoothStep(0.15f, 0.7f, runs)), new Color(round, blur.Blades, blur.Ahead ? 1 : 0, who * 0.37f % 1));
            }
        if (outfit.Lamps != null && lit && seen > 3)
            foreach (Lamp lamp in outfit.Lamps)
                _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * lamp.Size * larger), (lamp.Part > 0 ? turned : where) * new Vector3(lamp.X, lamp.Y + Bent(lamp.X), lamp.Z)), LightOf(lamp.Glow, colour), new Color(lamp.Beat, (who * 0.618f + (lamp.Beat == 1 ? 0.5f * (lamp.X > 0 ? 1 : 0) : 0)) % 1, 0));
        if (outfit.Crew == null || !manned || seen * larger * Tall * Large < 7) return;
        float grows = larger * Large * (1 + 0.08f * Mathf.SmoothStep(24, 9, seen)); // from the height of play a little more
        CrewKind kind = Posts.Under(outfit.Kind, colour);
        Basis stand = where.Basis.Orthonormalized(), swung = turret != 0 ? turned.Basis.Orthonormalized() : stand;
        for (int n = 0; n < outfit.Crew.Length; n++) Post(kind, outfit.Crew[n], n, who, outfit.Crew[n].Part > 0 ? turned : where, outfit.Crew[n].Part > 0 ? swung : stand, colour, grows, since, Math.Clamp(mans * (1 + 0.12f * outfit.Crew.Length) - 0.12f * n, 0, 1));
    }

    /// <summary>How the wings of the one that is dressed next are bent: see UnitModels.Wings.cs. Nothing for what has none.</summary>
    public Vector4 Swing { get; set; }
    public Vector2 Bends { get; set; }
    private float Bent(float x)
    {
        if (Swing.Y <= 0) return 0;
        float off = Math.Clamp((Math.Abs(x) - Swing.X) / (Swing.Y - Swing.X), 0, 1.3f);
        return (Bends.X * Swing.Z + Bends.Y * Swing.W * Math.Sign(x)) * off * off;
    }

    private static float Luck(int seed) { float s = Mathf.Sin(seed * 12.9898f) * 43758.547f; return s - MathF.Floor(s); }

    private void Post(CrewKind kind, in Hand hand, int n, int who, in Transform3D on, in Basis upright, Color coat, float grows, float since, float mans)
    {
        int own = who * 13 + n * 7, key = who * 16 + n;
        double now = _clock + Luck(own) * 40;
        var at = new Vector3(hand.X, hand.Y, hand.Z);
        float turn = hand.Turn, part = -1;
        string move = "stand"; // no text
        // Before anybody comes he is at his rest, and he walks to his place when the gun turns to somebody.
        Duty duty = hand.Duty;
        if (hand.Rests is { } rests && mans < 1)
        {
            var home = new Vector3(rests.X, hand.Y, rests.Z);
            if (mans > 0)
            {
                Vector3 path = at - home;
                float long_ = path.Length();
                _crews.Put(kind, key, new Transform3D(upright * new Basis(Vector3.Up, Mathf.Atan2(path.X, path.Z)) * Basis.FromScale(Vector3.One * grows), on * home.Lerp(at, mans)), "walk", mans * long_ / (Posts.Of(kind, "walk").Stride * grows), coat); // no text
                return;
            }
            (at, turn, duty) = (home, rests.Turn, rests.Duty);
        }
        switch (duty)
        {
            case Duty.Scrubs: move = "scrub"; break; // no text
            case Duty.Serves: move = "serve"; break; // no text
            case Duty.Loads: move = "load"; break; // no text
            case Duty.Sits: move = "sits"; break; // no text
            case Duty.Looks: move = Luck(own + (int)(now / 16)) < 0.7f ? "watch" : "stand"; break; // no text
            case Duty.Stands: move = Luck(own + (int)(now / 18)) switch { < 0.25f => "rubs", < 0.37f => "points", < 0.62f => "watch", _ => "stand" }; break; // no text
            case Duty.Walks:
                var to = new Vector3(hand.ToX, hand.Y, hand.ToZ);
                float far = at.DistanceTo(to), goes = far / 1.05f, waits = 4.5f, turns = 0.9f;
                float cycle = (float)(now % (2 * (goes + waits)));
                bool back = cycle > goes + waits;
                float into = back ? cycle - goes - waits : cycle, share = Math.Min(1, into / goes), round = Mathf.Clamp((into - goes - waits + turns) / turns, 0, 1);
                Vector3 way = (to - at) * (back ? -1 : 1);
                turn = Mathf.Atan2(way.X, way.Z) + Mathf.SmoothStep(0, 1, round) * Mathf.Pi; // he looks over the side, and turns back with small steps
                if (share < 1 || round > 0) (move, part) = ("walk", (share * far + round * 1.1f) / (Posts.Of(kind, "walk").Stride * grows)); // no text
                else if (Luck(own + (int)(now / 11)) < 0.5f) move = "watch"; // no text
                at = back ? to.Lerp(at, share) : at.Lerp(to, share);
                break;
        }
        float ducks = since - n * 0.07f;
        if (ducks is > 0 and < 1.5f && hand.Duty is not (Duty.Serves or Duty.Loads or Duty.Walks or Duty.Sits)) (move, part) = ("duck", ducks / 1.5f); // the gun beside him goes off // no text
        if (part < 0) part = (float)(now / Posts.Of(kind, move).Seconds % 1);
        _crews.Put(kind, key, new Transform3D(upright * new Basis(Vector3.Up, turn) * Basis.FromScale(Vector3.One * grows), on * at), move, part, coat);
    }

    /// <summary>Somebody who stands on the ground beside a gun: GunStores.cs.</summary>
    public void Man(CrewKind kind, int key, in Transform3D where, string move, float? part, Color coat) =>
        _crews.Put(kind, key, where.ScaledLocal(Vector3.One * Large), move, part ?? (float)((_clock + Luck(key) * 40) / Posts.Of(kind, move).Seconds % 1), coat);
    public float StrideOf(CrewKind kind, string move) => Posts.Of(kind, move).Stride * Large;

    private static Color LightOf(Glow glow, Color side) => glow switch
    {
        Glow.Red => new Color(1.6f, 0.12f, 0.06f), Glow.Green => new Color(0.10f, 1.5f, 0.40f), Glow.Amber => new Color(1.6f, 0.85f, 0.20f), Glow.Side => new Color(0.25f, 0.25f, 0.25f) + (side with { A = 1 }) * 1.5f, _ => new Color(1.4f, 1.45f, 1.5f),
    };

    /// <summary>The light in the glass: cold, with some of the colour of its side.</summary>
    private static Color Inside(Color side) => new Color(0.10f, 0.95f, 1.25f).Lerp((side with { A = 1 }) * 2.2f, 0.35f);

    // ---- Cut glass ----

    /// <summary>A body between planes: where each side looks, and how far it is from the middle.</summary>
    internal sealed record Cut(Vector4[] Sides, Vector3 Size, Vector3 Axis, Vector3? Drinks = null, Color? Light = null, float Splits = 0, float Edge = 1)
    {
        /// <summary>Of a canopy: the heads of its crew, and how large they are.</summary>
        public Vector4[] Heads { get; init; } = [];
    }

    private static ShaderMaterial Glass(Cut cut)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://glass.gdshader") };
        paint.SetShaderParameter("sides", (Vector4[])[.. cut.Sides, .. new Vector4[14 - cut.Sides.Length]]);
        paint.SetShaderParameter("count", cut.Sides.Length);
        paint.SetShaderParameter("size", cut.Size);
        paint.SetShaderParameter("stands", cut.Axis);
        paint.SetShaderParameter("splits", cut.Splits);
        paint.SetShaderParameter("edge", cut.Edge);
        paint.SetShaderParameter("heads", (Vector4[])[.. cut.Heads, .. new Vector4[2 - cut.Heads.Length]]);
        paint.SetShaderParameter("crew", cut.Heads.Length);
        if (cut.Drinks is { } drinks) paint.SetShaderParameter("drinks", drinks);
        return paint;
    }

    /// <summary>The flat sides that these planes cut out of each other.</summary>
    private static ArrayMesh ShapeOf(Cut cut)
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        foreach (Vector4 side in cut.Sides)
        {
            Vector3 way = new(side.X, side.Y, side.Z), a = way.Cross(Math.Abs(way.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(), b = way.Cross(a);
            List<Vector3> corners = [.. ((Vector2[])[new(-9, -9), new(9, -9), new(9, 9), new(-9, 9)]).Select(c => way * side.W + a * c.X + b * c.Y)];
            foreach (Vector4 other in cut.Sides)
            {
                if (other == side) continue;
                Vector3 off = new(other.X, other.Y, other.Z);
                List<Vector3> left = [];
                for (int n = 0; n < corners.Count; n++)
                {
                    (Vector3 p, Vector3 q) = (corners[n], corners[(n + 1) % corners.Count]);
                    float dp = off.Dot(p) - other.W, dq = off.Dot(q) - other.W;
                    if (dp <= 0) left.Add(p);
                    if (dp * dq < 0) left.Add(p.Lerp(q, dp / (dp - dq)));
                }
                corners = left;
                if (corners.Count < 3) break;
            }
            shape.SetNormal(way);
            for (int n = 1; n + 1 < corners.Count; n++)
            {
                bool flip = (corners[n] - corners[0]).Cross(corners[n + 1] - corners[0]).Dot(way) > 0; // seen from its front it goes with the clock
                foreach (Vector3 corner in flip ? (Vector3[])[corners[0], corners[n + 1], corners[n]] : [corners[0], corners[n], corners[n + 1]]) shape.AddVertex(corner);
            }
        }
        return shape.Commit();
    }
}
