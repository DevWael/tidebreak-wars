using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The parts that an upgrade puts on a unit: coils, plates, packs, a dish, a small drone. All of them are cut out of one model with one picture
/// (tools/blender/models/upgrade_parts.py), each with a shape for near and one for far. Where they sit the models of the units say themselves:
/// UnitModels.MountOf.
/// </summary>
public partial class UpgradeModels : Node3D
{
    /// <summary>In the order of PARTS in upgrade_parts.py.</summary>
    private enum Part { Tower, Mast, Dish, Jet, Drum, PlateFront, PlateSide, Flares, Rack, ArmFoot, ArmUpper, ArmLower, Wheel, Fork, Shock, Crate, OpenCrate, Tuft, Drone, Rotor, Vest, Pack }
    private const int Parts = 22, Row = 6;
    private const float Apart = 8, Big = 2; // so far they stand from each other in the file, and so much too large is what soldiers wear
    private const string File = "res://assets/units/upgrade-parts";
    private static readonly float[] FinerWithin = [.. Enumerable.Range(0, Parts).Select(n => (Part)n switch { Part.Tuft => 45f, Part.Vest or Part.Pack => 40f, Part.PlateSide => 50f, _ => 62f })]; // m, on a screen of 1080 lines

    private readonly Throng[] _groups; // the one for near and the one for far of each part, then the balls of light
    private Vector3 _eye;
    private float _lens = 1; // how much nearer everything looks through the lens of the camera
    private bool _close;

    private static readonly Color Violet = new("b58cff"), Blue = new("59b8ff"), Orange = new("ff7a1c"), White = new("eef3f5"), Golden = new("ffcf45"), Leaf = new("6f9440"), Straw = new("a49a4e"), Lime = new("c8f03c"), Dark = new("10161c");

    public UpgradeModels(Landscape? land = null)
    {
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://parts.gdshader") };
        paint.SetShaderParameter("colour_map", Ahead.Load<Texture2D>(File + "_colour.webp"));
        paint.SetShaderParameter("detail_map", Ahead.Load<Texture2D>(File + "_detail.webp"));
        var light = new ShaderMaterial { Shader = _glow ??= new Shader { Code = Glow } };
        Aabb field = land != null ? Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600)) : new Aabb(Vector3.One * -60, Vector3.One * 120);
        _groups = new Throng[Parts * 2 + 1];
        for (int n = 0; n < _groups.Length; n++) _groups[n] = Throng.Under(this, n < Parts * 2 ? Shapes[n] : Ball, n < Parts * 2 ? paint : light, field, GeometryInstance3D.ShadowCastingSetting.Off, more: false);
    }

    private static Shader? _glow; // one for all matches, or the graphics card would get it ready for each

    /// <summary>In the menu: see Ahead.</summary>
    public static void Prepare() => _ = Shapes;

    private static Mesh[] Shapes => field ??= Cut();
    private static Mesh Ball => field ??= new SphereMesh { Radius = 0.5f, Height = 1, RadialSegments = 14, Rings = 8 };

    /// <summary>The parts one by one, each moved back to where it hangs or stands.</summary>
    private static Mesh[] Cut()
    {
        // Not by UnitModels.LoadLevels: this file has two levels only, and nobody needs it again.
        Node scene = Ahead.Load<PackedScene>(File + ".glb").Instantiate();
        Dictionary<int, Mesh> levels = scene.GetChildren().OfType<MeshInstance3D>().ToDictionary(shape => shape.Name.ToString()[^1] - '0', shape => shape.Mesh);
        scene.Free();
        var cut = new Mesh[Parts * 2];
        for (int far = 0; far < 2; far++)
        {
            Godot.Collections.Array whole = ((ArrayMesh)levels[far * 2]).SurfaceGetArrays(0);
            Vector3[] places = whole[(int)Mesh.ArrayType.Vertex].AsVector3Array(), ways = whole[(int)Mesh.ArrayType.Normal].AsVector3Array();
            Vector2[] spots = whole[(int)Mesh.ArrayType.TexUV].AsVector2Array(), told = whole[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            float[] along = whole[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
            foreach (IGrouping<int, int> part in whole[(int)Mesh.ArrayType.Index].AsInt32Array().GroupBy(c => Mathf.RoundToInt(told[c].X)))
            {
                int[] corners = [.. part.Distinct()];
                Dictionary<int, int> number = corners.Select((c, n) => (c, n)).ToDictionary(x => x.c, x => x.n);
                var home = new Vector3((part.Key % Row - 2.5f) * Apart, 0, part.Key / Row * Apart);
                var lists = new Godot.Collections.Array();
                lists.Resize((int)Mesh.ArrayType.Max);
                lists[(int)Mesh.ArrayType.Vertex] = (Vector3[])[.. corners.Select(c => places[c] - home)];
                lists[(int)Mesh.ArrayType.Normal] = (Vector3[])[.. corners.Select(c => ways[c])];
                lists[(int)Mesh.ArrayType.TexUV] = (Vector2[])[.. corners.Select(c => spots[c])];
                lists[(int)Mesh.ArrayType.TexUV2] = (Vector2[])[.. corners.Select(c => told[c])];
                if (along.Length == places.Length * 4) lists[(int)Mesh.ArrayType.Tangent] = (float[])[.. corners.SelectMany(c => along[(c * 4)..(c * 4 + 4)])];
                lists[(int)Mesh.ArrayType.Index] = (int[])[.. part.Select(c => number[c])];
                var mesh = new ArrayMesh();
                Handed.Surface(mesh, lists);
                cut[part.Key * 2 + far] = mesh;
            }
        }
        return cut;
    }

    // Light behind glass: bright in the middle, with a rim in its own colour.
    private const string Glow = """
        shader_type spatial;
        varying vec3 tint;
        void vertex() { tint = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), step(0.04045, COLOR.rgb)); }
        void fragment() {
            float middle = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
            ALBEDO = tint * 0.6;
            ROUGHNESS = 0.25;
            EMISSION = tint * (0.35 + 0.75 * middle * middle) + vec3(0.35) * pow(middle, 6.0) * max(tint.r, max(tint.g, tint.b));
        }
        """;

    public void Begin(Camera3D camera)
    {
        foreach (Throng group in _groups) group.Begin();
        _eye = camera.GlobalPosition;
        _lens = Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2) / Mathf.Tan(Mathf.DegToRad(20));
        if (_close == UnitModels.Close) return;
        _close = UnitModels.Close; // in a photo they throw shadows
        for (int n = 0; n < Parts * 2; n += 2) _groups[n].Casts(_close);
    }

    public void End()
    {
        foreach (Throng group in _groups) group.End();
    }

    /// <param name="tint">The colour of its lights, tips or leaves. Its fourth value says how bright they are.</param>
    private void Put(Part part, Transform3D on, Vector3 at, float size, Color? tint = null, Basis? turn = null) => Put(part, on, at, Vector3.One * size, tint, turn);

    private void Put(Part part, Transform3D on, Vector3 at, Vector3 size, Color? tint = null, Basis? turn = null)
    {
        Transform3D place = on * new Transform3D((turn ?? Basis.Identity) * Basis.FromScale(size), at);
        bool far = !_close && place.Origin.DistanceTo(_eye) * _lens > FinerWithin[(int)part] * Math.Max(1, size.Y);
        _groups[(int)part * 2 + (far ? 1 : 0)].Put(place, tint ?? Colors.White);
    }

    private void Light(Transform3D on, Vector3 at, float size, Color colour) => _groups[^1].Put(on * new Transform3D(Basis.FromScale(Vector3.One * size), at), colour);

    /// <summary>What a unit does just now, as far as its parts show it.</summary>
    /// <param name="Guard">What is left of its shield or plates, from 0 to 1.</param>
    /// <param name="Water">How high the water stands, or nothing on land.</param>
    /// <param name="Clock">In s, with a little of its own for each unit.</param>
    public readonly record struct Doing(float Guard, bool Moves, bool Works, float? Water, float Clock);

    /// <summary>Puts the parts of one upgrade on a unit.</summary>
    /// <param name="poses">How each one of it stands.</param>
    /// <returns>The place on it where something can be seen to work: a coil, an arm, a drone.</returns>
    public Vector3 Wear(Upgrade upgrade, UnitType type, IEnumerable<Transform3D> poses, Doing now)
    {
        Vector3 spot = default;
        if (type.Mover == Mover.Foot) { foreach (Transform3D man in poses) spot = WearOnBack(upgrade.Gift, man, UnitModels.ScaleOf(type), now); return spot; }
        Mount mount = UnitModels.MountOf(type);
        foreach (Transform3D pose in poses) spot = WearOnHull(upgrade, pose, mount, mount.Size * (type.Figures > 1 ? 0.7f : 1), now);
        return spot;
    }

    private Vector3 WearOnBack(Gift gift, Transform3D man, float s, Doing now)
    {
        if (gift == Gift.Vests)
        {
            // Rolls of thick cloth around the chest and a collar, in a colour that is seen on the water.
            Put(Part.Vest, man, Vector3.Zero, s / Big);
            return man * (new Vector3(0, 1.3f, 0) * s);
        }
        // The pack: a frame with two tubes of light that get darker while the shield is used up.
        Put(Part.Pack, man, Vector3.Zero, s / Big, now.Guard <= 0 ? Dark : Blue with { A = 0.25f + 0.75f * now.Guard });
        return man * (new Vector3(0, 1.2f, -0.3f) * s);
    }

    private Vector3 WearOnHull(Upgrade upgrade, Transform3D pose, Mount m, float s, Doing now)
    {
        Vector3 rear = m.RearTop;
        Vector3 Mirrored(Vector3 at, int side) => at with { X = at.X * side };
        switch (upgrade.Gift)
        {
            case Gift.Arc:
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = Mirrored(rear, side);
                    Put(Part.Tower, pose, foot, s, turn: new Basis(Vector3.Up, side));
                    Light(pose, foot + Vector3.Up * 1.65f * s, (0.62f + 0.08f * Mathf.Sin(now.Clock * 11 + side)) * s, Violet);
                }
                return pose * (rear + Vector3.Up * 1.7f * s);
            case Gift.Jets:
                for (int side = -1; side <= 1; side += 2)
                {
                    var stern = new Vector3(m.Half * 0.42f * side, 0, m.Rear + 0.1f);
                    if (now.Water is { } level) stern.Y = level + 0.35f - pose.Origin.Y; else stern.Y = m.Low;
                    Put(Part.Jet, pose, stern, s, Blue with { A = 0.85f + 0.15f * Mathf.Sin(now.Clock * 5) });
                }
                return pose * new Vector3(0, 0, m.Rear - 0.8f * s);
            case Gift.Fire:
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 drum = Mirrored(rear, side) + Vector3.Up * 0.42f * s;
                    Put(Part.Drum, pose, drum, s);
                    Light(pose, drum + new Vector3(0, 0.05f, -0.92f) * s, (0.42f + 0.06f * Mathf.Sin(now.Clock * 17 + side * 2)) * s, Orange);
                }
                return pose * (rear + Vector3.Up * 0.5f * s);
            case Gift.Plates:
                // Four times armour in bricks. The front ones go last, because they are seen best.
                int left = now.Guard <= 0 ? 0 : Mathf.CeilToInt(now.Guard * upgrade.Amount - 0.01f);
                for (int n = 0; n < Math.Min(left, 4); n++)
                {
                    int side = n % 2 == 0 ? 1 : -1;
                    if (n < 2) { Put(Part.PlateFront, pose, Mirrored(m.FrontTop, side) + new Vector3(0, 0.26f, 0.35f) * s, s, turn: new Basis(Vector3.Right, 0.32f)); continue; }
                    // As many side by side as the flank is long.
                    float from = -m.Long * 0.10f + (m.Front + m.Rear) / 2, room = m.Long * 0.42f;
                    int count = Math.Max(1, Mathf.RoundToInt(room / (1.19f * s)));
                    var turn = new Basis(Vector3.Back, 0.14f * side) * new Basis(Vector3.Up, side > 0 ? 0 : Mathf.Pi);
                    for (int k = 0; k < count; k++) Put(Part.PlateSide, pose, new Vector3((m.Side + 0.16f) * side, m.Low * 1.1f, from + ((k + 0.5f) / count - 0.5f) * room), new Vector3(s, s, room / count / 1.17f), turn: turn);
                }
                return pose * (Vector3.Up * m.Low);
            case Gift.Flares:
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pod = Mirrored(m.Middle, side) + Vector3.Up * 0.22f * s;
                    Put(Part.Flares, pose, pod, s, Orange.Lerp(Golden, 0.5f + 0.5f * Mathf.Sin(now.Clock * 3 + side)));
                }
                return pose * m.Middle;
            case Gift.Marks when upgrade.Army == "egypt":
            {
                // A golden dish that follows the sun.
                Vector3 foot = rear with { X = 0 };
                Basis way = new(Vector3.Up, 0.5f * Mathf.Sin(now.Clock * 0.7f));
                Put(Part.Mast, pose, foot, s, turn: way);
                Put(Part.Dish, pose, foot + Vector3.Up * 1.45f * s, s, new Color("fff3b0"), way * new Basis(Vector3.Right, 0.75f));
                return pose * (foot + Vector3.Up * 1.6f * s);
            }
            case Gift.Marks:
            {
                // A rack of shells with bright tips: green light for France, white salt for Pakistan.
                Color tip = ShotOf(upgrade) ?? White;
                for (int side = -1; side <= 1; side += 2) Put(Part.Rack, pose, Mirrored(rear, side), s, tip);
                return pose * (rear + Vector3.Up * s);
            }
            case Gift.Arms:
            {
                // An arm with two joints. It moves while there is something to repair.
                Vector3 foot = rear with { X = rear.X * 0.9f };
                float lift = now.Works ? 0.35f + 0.25f * Mathf.Sin(now.Clock * 3.1f) : 0.15f, bend = now.Works ? 0.5f * Mathf.Sin(now.Clock * 2.3f) : 0;
                var first = new Basis(Vector3.Up, bend) * new Basis(Vector3.Right, lift - 0.1f);
                var second = first * new Basis(Vector3.Right, 1.75f + lift);
                Vector3 elbow = foot + first * Vector3.Up * 1.9f * s, hand = elbow + second * Vector3.Up * 1.6f * s;
                Put(Part.ArmFoot, pose, foot, s, turn: new Basis(Vector3.Up, bend));
                foot += Vector3.Up * 0.3f * s;
                (elbow, hand) = (elbow + Vector3.Up * 0.3f * s, hand + Vector3.Up * 0.3f * s);
                Put(Part.ArmUpper, pose, foot, s, turn: first);
                Put(Part.ArmLower, pose, elbow, s, new Color("8fd8ff") with { A = now.Works ? 1 : 0.1f }, second);
                return pose * hand;
            }
            case Gift.Dust:
                // Two broad wheels with blades behind it, that throw up the ground.
                for (int side = -1; side <= 1; side += 2)
                {
                    var hub = new Vector3(m.Half * 0.62f * side, 0.72f * s, m.Rear - 0.35f * s);
                    Put(Part.Wheel, pose, hub, s, turn: new Basis(Vector3.Right, now.Moves ? now.Clock * 14 : 0.4f));
                    Put(Part.Fork, pose, hub, s);
                }
                return pose * new Vector3(0, 0.4f, m.Rear - 0.8f * s);
            case Gift.Shock:
                // A drum of steel and copper: something heavy is loaded here.
                Put(Part.Shock, pose, rear with { X = 0 } + Vector3.Up * 0.95f * s, s, new Color("ffa53a").Lerp(new Color("ffd98a"), 0.5f + 0.5f * Mathf.Sin(now.Clock * 5)));
                return pose * (rear + Vector3.Up * 0.6f * s);
            case Gift.Parts:
                for (int n = 0; n < 3; n++)
                {
                    Vector3 crate = Mirrored(rear, n == 1 ? -1 : 1) + new Vector3(0, n == 2 ? 1.11f : 0.40f, 0) * s;
                    var turn = new Basis(Vector3.Up, n * 0.35f - 0.15f);
                    Put(n == 2 ? Part.OpenCrate : Part.Crate, pose, crate, s, turn: turn);
                }
                return pose * (rear + Vector3.Up * s);
            case Gift.Nets:
                // Leaves on a net. When it stands still they spread and cover it.
                for (int n = 0; n < 22; n++)
                {
                    float along = (n % 11) / 10f, grow = now.Moves ? 1 : 1.35f;
                    Vector3 top = m.RearTop.Lerp(m.FrontTop, along);
                    top.X = (n < 11 ? 1 : -1) * m.Half * (0.62f + 0.32f * Mathf.Sin(n * 2.7f));
                    top.Y += (0.05f + 0.25f * Math.Abs(Mathf.Sin(n * 1.7f))) * s;
                    Color leaf = n % 4 == 0 ? Straw : Leaf.Lerp(Leaf.Darkened(0.4f), 0.5f + 0.5f * Mathf.Sin(n * 3.3f));
                    Put(Part.Tuft, pose, top, new Vector3(1.75f, 1.5f, 1.75f) * s * grow, leaf, new Basis(Vector3.Up, n * 1.3f));
                }
                return pose * m.RearTop;
            case Gift.Wing:
            {
                // It hangs in the air beside its vehicle and sways a little.
                Vector3 at = new(m.Half + 1.7f * s, m.RearTop.Y + (1.9f + 0.22f * Mathf.Sin(now.Clock * 2.1f)) * s, 0.5f * s * Mathf.Sin(now.Clock * 0.9f));
                Put(Part.Drone, pose, at, s, new Color("52ffb0"));
                for (int n = 0; n < 4; n++) Put(Part.Rotor, pose, at + new Vector3(n % 2 == 0 ? 0.78f : -0.78f, 0.12f, n < 2 ? 0.62f : -0.62f) * s, s, turn: new Basis(Vector3.Up, now.Clock * (n is 0 or 3 ? 31 : -31)));
                return pose * at;
            }
        }
        return pose.Origin;
    }

    /// <summary>The colour that an upgrade gives to every shot, or nothing.</summary>
    public static Color? ShotOf(Upgrade upgrade) => upgrade.Gift switch
    {
        Gift.Arc => Violet, Gift.Fire => new Color("ff4a14"), Gift.Shock => new Color("ffe2b0"),
        Gift.Marks => upgrade.Army switch { "egypt" => Golden, "france" => Lime, _ => White }, _ => null,
    };
}
