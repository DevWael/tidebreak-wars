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
}

/// <summary>One of a crew: where he stands on the model, in m of its file, and where he looks (0 ahead, in radians). Part 1 turns with the turret. To: the other end of his way.</summary>
public readonly record struct Hand(Duty Duty, float X, float Y, float Z, float Turn = 0, int Part = 0, float ToX = 0, float ToZ = 0);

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
    private readonly Throng[] _crews;               // two for each kind: near and far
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
        var living = new ShaderMaterial { Shader = GD.Load<Shader>("res://life.gdshader") };
        living.SetShaderParameter("skins", new Vector2(0.15f, 0.7f));
        _crews = [.. Enum.GetValues<CrewKind>().SelectMany(kind => (Throng[])[Add(LifeModels.CrewOf(kind, true), living, true), Add(LifeModels.CrewOf(kind, false), living, false)])];
        _blurs = Add(new PlaneMesh { Size = Vector2.One * 2 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://rotor.gdshader") }, false);
        _lamps = Add(new QuadMesh { Size = Vector2.One * 2 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://night_dot.gdshader") }, false);
        foreach (string shape in Cuts.Keys) _gems[shape] = Add(ShapeOf(Cuts[shape]), Glass(Cuts[shape]), false);
        foreach ((string model, (_, Cut glass)) in Canopies) _gems[model] = Add(ShapeOf(glass), Glass(glass), false);
    }

    private Throng Add(Mesh mesh, Material paint, bool shadow) => Throng.Under(this, mesh, paint, Landscape.Field(_land, new Vector3(-50, -20, -50), _wide ? new Vector3(900, 200, 700) : new Vector3(600, 120, 600)), shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);

    private IEnumerable<Throng> All => [.. _crews, _blurs, _lamps, .. _gems.Values];

    public void Begin(Vector3 eye, float points, double clock)
    {
        foreach (Throng one in All) one.Begin();
        (_eye, _points, _clock) = (eye, points, clock);
    }

    /// <summary>The lamp of a searchlight.</summary>
    public void Shine(Vector3 at, float size) => _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * size), at), new Color(1.5f, 1.45f, 1.3f), new Color(0, 0, 0));
    public void Shine(Vector3 at, float size, Color light) => _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * size), at), light, new Color(0, 0, 0));

    public void End() { foreach (Throng one in All) one.End(); }

    /// <summary>How many hands stand on decks now: for the self-test.</summary>
    internal int Hands => _crews.Sum(c => c.Count);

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
    public void Wear(string model, int who, in Transform3D where, Color colour, Vector3 ring, float turret, float spins, float burnt, bool lit = true, float larger = 1, float since = 10, bool manned = true)
    {
        if (!Shows || !Outfits.TryGetValue(model, out Outfit? outfit)) return;
        float seen = _points / Math.Max(1, (where.Origin - _eye).Length()); // points of the picture for a metre
        Transform3D turned = where;
        if (turret != 0) { var turn = new Basis(Vector3.Up, turret); turned = where * new Transform3D(turn, ring - turn * ring); }
        if (outfit.Gems != null)
            foreach (Gem gem in outfit.Gems)
            {
                Transform3D stands = (gem.Part > 0 ? turned : where) * new Transform3D(new Basis(Vector3.Up, gem.Turn) * new Basis(Vector3.Right, gem.Tilt) * Basis.FromScale(Vector3.One * gem.Size), new Vector3(gem.X, gem.Y, gem.Z));
                _gems[gem.Shape].Put(stands, Cuts[gem.Shape].Light is { } own ? own.Lerp((colour with { A = 1 }) * 2, 0.2f) : Inside(colour), new Color(lit ? gem.Light : 0.12f, who * 0.71f % 6, burnt, 0));
            }
        if (Canopies.TryGetValue(model, out var canopy) && seen > 4) _gems[model].Put(where * new Transform3D(Basis.Identity, canopy.Place), Inside(colour), new Color(lit ? 1 : 0.2f, who * 0.71f % 6, burnt, 0));
        if (burnt > 0) return;
        if (outfit.Blurs != null && spins > 0.05f && seen > 2)
            for (int n = 0; n < outfit.Blurs.Length; n++)
            {
                Blur blur = outfit.Blurs[n];
                Basis lies = blur.Ahead ? new Basis(Vector3.Right, Mathf.Pi / 2) : Basis.Identity;
                float round = (float)(_clock * (n % 2 == 0 ? 7.3 : -6.1) + who) % Mathf.Tau;
                _blurs.Put(where * new Transform3D(lies * Basis.FromScale(Vector3.One * blur.Wide), new Vector3(blur.X, blur.Y, blur.Z)), new Color(0.95f, 0.62f, 0.16f, Mathf.SmoothStep(0.15f, 0.7f, spins)), new Color(round, blur.Blades, blur.Ahead ? 1 : 0, who * 0.37f % 1));
            }
        if (outfit.Lamps != null && lit && seen > 3)
            foreach (Lamp lamp in outfit.Lamps)
                _lamps.Put(new Transform3D(Basis.FromScale(Vector3.One * lamp.Size * larger), (lamp.Part > 0 ? turned : where) * new Vector3(lamp.X, lamp.Y, lamp.Z)), LightOf(lamp.Glow, colour), new Color(lamp.Beat, (who * 0.618f + (lamp.Beat == 1 ? 0.5f * (lamp.X > 0 ? 1 : 0) : 0)) % 1, 0));
        if (outfit.Crew == null || !manned || seen * larger * Tall * Large < 7) return;
        float grows = larger * Large * (1 + 0.22f * Mathf.SmoothStep(24, 9, seen)); // from the height of play a little more
        int list = (int)outfit.Kind * 2 + (seen * Tall > 60 ? 0 : 1);
        Color dye = (colour with { A = 1 }).LinearToSrgb();
        dye = dye.Lerp(Colors.White, 0.24f);
        Basis stand = where.Basis.Orthonormalized(), swung = turret != 0 ? turned.Basis.Orthonormalized() : stand;
        for (int n = 0; n < outfit.Crew.Length; n++) Post(_crews[list], outfit.Crew[n], n, who, outfit.Crew[n].Part > 0 ? turned : where, outfit.Crew[n].Part > 0 ? swung : stand, dye, grows, since);
    }

    private static float Luck(int seed) { float s = Mathf.Sin(seed * 12.9898f) * 43758.547f; return s - MathF.Floor(s); }

    private void Post(Throng crew, in Hand hand, int n, int who, in Transform3D on, in Basis upright, Color dye, float grows, float since)
    {
        int own = who * 13 + n * 7;
        double now = _clock + Luck(own) * 40;
        // He looks somewhere for a while, then somewhere else.
        int glance = (int)(now / 3.4);
        float part = Mathf.SmoothStep(0, 0.22f, (float)(now / 3.4 - glance)), looks = Mathf.Lerp(Luck(own + glance), Luck(own + glance + 1), part) * 2 - 1;
        var at = new Vector3(hand.X, hand.Y, hand.Z);
        (float turn, float phase, float stride, float lift, float work, float bend) = (hand.Turn, (float)(now * 1.3 % Mathf.Tau), 0f, 0.06f, 0f, 0.015f + 0.015f * Mathf.Sin((float)now * 1.4f));
        switch (hand.Duty)
        {
            case Duty.Stands: turn += looks * 0.9f; break;
            case Duty.Looks:
                turn += looks * 0.8f;
                lift = Mathf.Lerp(0.08f, 2.0f, Luck(own + glance + 1) > 0.4f ? Mathf.SmoothStep(0.22f, 0.36f, (float)(now / 3.4 - glance)) * Mathf.SmoothStep(1, 0.9f, (float)(now / 3.4 - glance)) : 0);
                break;
            case Duty.Scrubs: (turn, lift, work, bend, phase) = (turn + looks * 0.3f, 0.75f, 0.35f, 0.38f, (float)(now * 4.2 % Mathf.Tau)); break;
            case Duty.Serves: (turn, lift, bend) = (turn + looks * 0.08f, 1.18f, 0.14f); break;
            case Duty.Walks:
                var to = new Vector3(hand.ToX, hand.Y, hand.ToZ);
                float far = at.DistanceTo(to), goes = far / 1.05f, waits = 3.5f;
                float cycle = (float)(now % (2 * (goes + waits)));
                bool back = cycle > goes + waits;
                float into = back ? cycle - goes - waits : cycle, share = Math.Min(1, into / goes);
                Vector3 way = (to - at) * (back ? -1 : 1);
                turn = Mathf.Atan2(way.X, way.Z);
                if (share < 1) (stride, phase) = (0.52f, into * 6.6f % Mathf.Tau);
                else turn += Mathf.SmoothStep(0, 1, Math.Min(1, (into - goes) / waits)) * Mathf.Pi + looks * 0.5f; // he looks over the side, and turns back
                at = back ? to.Lerp(at, share) : at.Lerp(to, share);
                break;
        }
        if (hand.Duty is Duty.Stands or Duty.Looks && since < 1.6f)
        {
            // The gun beside him goes off: he ducks away from it, and straightens up again.
            float ducks = Mathf.SmoothStep(0, 0.12f, since) * Mathf.SmoothStep(1.6f, 0.7f, since) * (0.75f + 0.25f * Luck(own));
            (bend, lift, turn) = (Mathf.Lerp(bend, 0.55f, ducks), Mathf.Lerp(lift, 1.7f, ducks), turn + 0.35f * ducks * (n % 2 == 0 ? 1 : -1));
        }
        crew.Put(new Transform3D(upright * new Basis(Vector3.Up, turn) * Basis.FromScale(Vector3.One * grows), on * at), dye with { A = bend }, new Color(phase, stride, lift, work));
    }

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
