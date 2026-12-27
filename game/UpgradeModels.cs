using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The parts that an upgrade puts on a unit: coils, plates, packs, a dish, a small drone. All of them are made of seven simple
/// shapes, so an army with every upgrade costs seven more calls. Where they sit the models say themselves: UnitModels.MountOf.
/// </summary>
public partial class UpgradeModels : Node3D
{
    private enum Shape { Box, Tube, Coil, Dish, Tuft, Pad, Ball }
    private readonly MultiMesh[] _groups;
    private readonly int[] _next;

    private static readonly Color Steel = new("8d979d"), Dark = new("2b3136"), Copper = new("d0793a"), Violet = new("b58cff"), Blue = new("59b8ff"), Orange = new("ff7a1c"), Red = new("d8301f"), White = new("eef3f5"),
        Yellow = new("f2b52a"), Golden = new("ffcf45"), Leaf = new("6f9440"), Straw = new("a49a4e"), Lime = new("c8f03c");

    public UpgradeModels(Landscape? land = null)
    {
        Mesh[] shapes =
        [
            Block(), new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1, RadialSegments = 10, Rings = 1 }, new TorusMesh { InnerRadius = 0.32f, OuterRadius = 0.5f, Rings = 12, RingSegments = 5 },
            new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.12f, Height = 0.22f, RadialSegments = 14, Rings = 1, CapTop = false }, Leaves(), new SphereMesh { Radius = 0.5f, Height = 1, RadialSegments = 9, Rings = 5 }, new SphereMesh { Radius = 0.5f, Height = 1, RadialSegments = 10, Rings = 6 },
        ];
        (_groups, _next) = (new MultiMesh[shapes.Length], new int[shapes.Length]);
        for (int n = 0; n < shapes.Length; n++)
        {
            Material paint = n == (int)Shape.Ball ? new ShaderMaterial { Shader = new Shader { Code = Glow } } : new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = n == (int)Shape.Tuft ? 0.95f : 0.45f, Metallic = n is (int)Shape.Coil or (int)Shape.Dish ? 0.35f : 0, CullMode = n is (int)Shape.Dish or (int)Shape.Tuft ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back };
            _groups[n] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = shapes[n], InstanceCount = 32 };
            var draw = new MultiMeshInstance3D { Multimesh = _groups[n], MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            if (land != null) draw.CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600)); else draw.CustomAabb = new Aabb(Vector3.One * -60, Vector3.One * 120);
            AddChild(draw);
        }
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

    /// <summary>A block with cut edges, 1 m to each side.</summary>
    private static ArrayMesh Block()
    {
        const float cut = 0.07f, half = 0.5f;
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        Vector3[] axes = [Vector3.Right, Vector3.Up, Vector3.Back];
        for (int a = 0; a < 3; a++)
            for (int one = -1; one <= 1; one += 2)
            {
                (Vector3 up, Vector3 u, Vector3 v) = (axes[a] * one, axes[(a + 1) % 3], axes[(a + 2) % 3]);
                const float inner = half - cut;
                Four(up * half - u * inner - v * inner, up * half + u * inner - v * inner, up * half + u * inner + v * inner, up * half - u * inner + v * inner, up);
                for (int two = -1; two <= 1; two += 2)
                {
                    // The edge to the next side, and with it the corners at its end.
                    Vector3 to = u * two;
                    Four(up * half + to * inner - v * inner, up * half + to * inner + v * inner, up * inner + to * half + v * inner, up * inner + to * half - v * inner, up + to);
                    if (a == 0) for (int three = -1; three <= 1; three += 2) Three(up * half + to * inner + v * three * inner, up * inner + to * half + v * three * inner, up * inner + to * inner + v * three * half, up + to + v * three);
                }
            }
        return shape.Commit();

        void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 way) { Three(a, b, c, way); Three(a, c, d, way); }
        void Three(Vector3 a, Vector3 b, Vector3 c, Vector3 way)
        {
            // Godot shows the side from which the corners run clockwise.
            if ((b - a).Cross(c - a).Dot(way) > 0) (b, c) = (c, b);
            foreach (Vector3 point in (Vector3[])[a, b, c]) { shape.SetColor(Colors.White); shape.SetNormal(way.Normalized()); shape.AddVertex(point); }
        }
    }

    /// <summary>A handful of pointed leaves that spread from one place, about 1 m wide.</summary>
    private static ArrayMesh Leaves()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        const int count = 9;
        for (int n = 0; n < count; n++)
        {
            float turn = n * 2.4f, rise = 0.10f + 0.55f * (n % 3) / 2, light = 0.72f + 0.28f * (n % 4) / 3;
            Vector3 way = new Vector3(Mathf.Sin(turn), rise, Mathf.Cos(turn)).Normalized(), side = new Vector3(way.Z, 0, -way.X).Normalized() * 0.13f, up = way.Cross(side).Normalized();
            if (up.Y < 0) up = -up;
            Vector3 middle = way * 0.30f + Vector3.Up * 0.05f, tip = way * (0.62f - 0.05f * (n % 3)) - Vector3.Up * 0.04f;
            foreach (Vector3 point in (Vector3[])[Vector3.Zero, middle - side, tip, Vector3.Zero, tip, middle + side]) { shape.SetColor(new Color(light, light, light)); shape.SetNormal((up + Vector3.Up).Normalized()); shape.AddVertex(point); }
        }
        return shape.Commit();
    }

    public void Begin() => Array.Clear(_next);

    public void End()
    {
        for (int n = 0; n < _groups.Length; n++)
        {
            // Always one of each, or the first would hold up a frame. With nothing to show it is too small to see.
            if (_next[n] == 0) { _groups[n].SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50)); _groups[n].SetInstanceColor(0, Colors.Black); }
            _groups[n].VisibleInstanceCount = Math.Max(1, _next[n]);
        }
    }

    private void Put(Shape shape, Transform3D on, Vector3 at, Vector3 size, Color colour, Basis? turn = null)
    {
        int n = (int)shape;
        Crowds.MakeRoom(_groups[n], _next[n]);
        _groups[n].SetInstanceTransform(_next[n], on * new Transform3D((turn ?? Basis.Identity) * Basis.FromScale(size), at));
        _groups[n].SetInstanceColor(_next[n]++, colour);
    }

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
            // Thick pads around the chest and a collar, in a colour that is seen on the water.
            for (int side = -1; side <= 1; side += 2) Put(Shape.Pad, man, new Vector3(0.115f * side, 1.24f, 0.13f) * s, new Vector3(0.23f, 0.50f, 0.20f) * s, Orange);
            Put(Shape.Pad, man, new Vector3(0, 1.26f, -0.14f) * s, new Vector3(0.42f, 0.52f, 0.20f) * s, Orange);
            Put(Shape.Coil, man, new Vector3(0, 1.49f, 0) * s, new Vector3(0.40f, 0.55f, 0.36f) * s, Orange.Lightened(0.2f));
            Put(Shape.Coil, man, new Vector3(0, 1.18f, 0) * s, new Vector3(0.50f, 0.35f, 0.46f) * s, White);
            return man * (new Vector3(0, 1.3f, 0) * s);
        }
        // The pack: a frame with a tube of light that gets darker while the shield is used up.
        Color light = Dark.Lerp(Blue, now.Guard <= 0 ? 0 : 0.45f + 0.55f * now.Guard);
        Put(Shape.Box, man, new Vector3(0, 1.22f, -0.24f) * s, new Vector3(0.36f, 0.52f, 0.16f) * s, Steel);
        for (int side = -1; side <= 1; side += 2) Put(Shape.Ball, man, new Vector3(0.10f * side, 1.24f, -0.34f) * s, new Vector3(0.15f, 0.50f, 0.15f) * s, light);
        Put(Shape.Ball, man, new Vector3(0, 1.58f, -0.26f) * s, new Vector3(0.14f, 0.14f, 0.14f) * s, light.Lightened(0.3f));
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
                    Put(Shape.Tube, pose, foot + Vector3.Up * 0.75f * s, new Vector3(0.28f, 1.5f, 0.28f) * s, Dark);
                    for (int n = 0; n < 3; n++) Put(Shape.Coil, pose, foot + Vector3.Up * (0.45f + n * 0.36f) * s, new Vector3(0.95f - 0.13f * n, 1.1f, 0.95f - 0.13f * n) * s, Copper);
                    Put(Shape.Ball, pose, foot + Vector3.Up * 1.65f * s, Vector3.One * (0.62f + 0.08f * Mathf.Sin(now.Clock * 11 + side)) * s, Violet);
                }
                return pose * (rear + Vector3.Up * 1.7f * s);
            case Gift.Jets:
                for (int side = -1; side <= 1; side += 2)
                {
                    var stern = new Vector3(m.Half * 0.42f * side, 0, m.Rear + 0.1f);
                    if (now.Water is { } level) stern.Y = level + 0.35f - pose.Origin.Y; else stern.Y = m.Low;
                    var back = new Basis(Vector3.Right, Mathf.Pi / 2);
                    Put(Shape.Tube, pose, stern, new Vector3(1.0f, 1.9f, 1.0f) * s, White, back);
                    Put(Shape.Coil, pose, stern + Vector3.Back * -0.95f * s, new Vector3(1.25f, 1.4f, 1.25f) * s, Blue, back);
                }
                return pose * new Vector3(0, 0, m.Rear - 0.8f * s);
            case Gift.Fire:
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 drum = Mirrored(rear, side) + Vector3.Up * 0.42f * s;
                    var lies = new Basis(Vector3.Right, Mathf.Pi / 2);
                    Put(Shape.Tube, pose, drum, new Vector3(0.86f, 1.7f, 0.86f) * s, Red, lies);
                    for (int n = -1; n <= 1; n += 2) Put(Shape.Coil, pose, drum + Vector3.Back * 0.5f * n * s, new Vector3(1.05f, 0.9f, 1.05f) * s, Yellow, lies);
                    Put(Shape.Ball, pose, drum + new Vector3(0, 0.05f, -0.92f) * s, Vector3.One * (0.42f + 0.10f * Mathf.Sin(now.Clock * 17 + side * 2)) * s, Orange);
                }
                return pose * (rear + Vector3.Up * 0.5f * s);
            case Gift.Plates:
                // Four thick blocks. The front ones go last, because they are seen best.
                int left = now.Guard <= 0 ? 0 : Mathf.CeilToInt(now.Guard * upgrade.Amount - 0.01f);
                for (int n = 0; n < Math.Min(left, 4); n++)
                {
                    int side = n % 2 == 0 ? 1 : -1;
                    bool ahead = n < 2;
                    Vector3 at = ahead ? Mirrored(m.FrontTop, side) + new Vector3(0, 0.26f, 0.35f) * s : new Vector3((m.Side + 0.16f) * side, m.Low * 1.1f, -m.Long * 0.10f + (m.Front + m.Rear) / 2);
                    Vector3 size = ahead ? new Vector3(1.35f, 0.42f, 1.15f) * s : new Vector3(0.40f, 1.05f * s, m.Long * 0.42f);
                    Basis turn = ahead ? new Basis(Vector3.Right, 0.32f) : new Basis(Vector3.Back, 0.14f * side);
                    Put(Shape.Box, pose, at, size, new Color("b4483a"), turn);
                    Put(Shape.Box, pose, at + turn * (ahead ? Vector3.Up * 0.20f * s : Vector3.Right * 0.18f * side), ahead ? size * new Vector3(0.72f, 0.5f, 0.68f) : size * new Vector3(0.6f, 0.62f, 0.86f), Steel, turn);
                }
                return pose * (Vector3.Up * m.Low);
            case Gift.Flares:
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pod = Mirrored(m.Middle, side) + Vector3.Up * 0.22f * s;
                    Put(Shape.Box, pose, pod, new Vector3(0.62f, 0.36f, 1.5f) * s, White);
                    for (int n = -1; n <= 1; n++) Put(Shape.Ball, pose, pod + new Vector3(0, 0.16f, n * 0.45f) * s, new Vector3(0.40f, 0.34f, 0.34f) * s, Orange.Lerp(Golden, 0.5f + 0.5f * Mathf.Sin(now.Clock * 3 + n)));
                }
                return pose * m.Middle;
            case Gift.Marks when upgrade.Army == "egypt":
            {
                // A golden dish that follows the sun.
                Vector3 foot = rear with { X = 0 };
                Put(Shape.Tube, pose, foot + Vector3.Up * 0.6f * s, new Vector3(0.26f, 1.3f, 0.26f) * s, Dark);
                var turn = new Basis(Vector3.Up, 0.5f * Mathf.Sin(now.Clock * 0.7f)) * new Basis(Vector3.Right, 0.75f);
                Put(Shape.Dish, pose, foot + Vector3.Up * 1.45f * s, new Vector3(2.5f, 2.6f, 2.5f) * s, Golden, turn);
                Put(Shape.Ball, pose, foot + Vector3.Up * 1.45f * s + turn * Vector3.Up * 0.55f * s, Vector3.One * 0.44f * s, new Color("fff3b0"));
                return pose * (foot + Vector3.Up * 1.6f * s);
            }
            case Gift.Marks:
            {
                // A rack of shells with bright tips: green light for France, white salt for Pakistan.
                Color tip = ShotOf(upgrade) ?? White;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 rack = Mirrored(rear, side);
                    Put(Shape.Box, pose, rack + Vector3.Up * 0.22f * s, new Vector3(1.15f, 0.44f, 1.2f) * s, Dark);
                    for (int n = 0; n < 4; n++)
                    {
                        Vector3 shell = rack + new Vector3((n % 2 - 0.5f) * 0.55f, 0.62f, (n / 2 - 0.5f) * 0.6f) * s;
                        Put(Shape.Tube, pose, shell, new Vector3(0.36f, 0.7f, 0.36f) * s, Steel);
                        Put(Shape.Ball, pose, shell + Vector3.Up * 0.38f * s, new Vector3(0.42f, 0.62f, 0.42f) * s, tip);
                    }
                }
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
                Put(Shape.Tube, pose, foot + Vector3.Up * 0.15f * s, new Vector3(0.95f, 0.4f, 0.95f) * s, Dark);
                Put(Shape.Box, pose, (foot + elbow) / 2, new Vector3(0.34f, 1.95f, 0.40f) * s, Yellow, first);
                Put(Shape.Ball, pose, elbow, Vector3.One * 0.50f * s, Dark);
                Put(Shape.Box, pose, (elbow + hand) / 2, new Vector3(0.26f, 1.6f, 0.30f) * s, Yellow, second);
                Put(Shape.Box, pose, hand, new Vector3(0.62f, 0.26f, 0.36f) * s, Steel, second);
                return pose * hand;
            }
            case Gift.Dust:
                // Two broad wheels with blades behind it, that throw up the ground.
                for (int side = -1; side <= 1; side += 2)
                {
                    var hub = new Vector3(m.Half * 0.62f * side, 0.72f * s, m.Rear - 0.35f * s);
                    Basis roll = new Basis(Vector3.Right, now.Moves ? now.Clock * 14 : 0) * new Basis(Vector3.Back, Mathf.Pi / 2);
                    Put(Shape.Tube, pose, hub, new Vector3(1.15f, 0.8f, 1.15f) * s, Dark, roll);
                    for (int n = 0; n < 3; n++) Put(Shape.Box, pose, hub, new Vector3(1.62f, 0.72f, 0.16f) * s, Yellow, roll * new Basis(Vector3.Up, n * Mathf.Pi / 3));
                }
                return pose * new Vector3(0, 0.4f, m.Rear - 0.8f * s);
            case Gift.Shock:
                // A drum of steel rings: something heavy is loaded here.
                for (int n = -1; n <= 1; n++)
                {
                    Vector3 ring = rear with { X = 0 } + new Vector3(0, 0.95f, n * 0.62f) * s;
                    Put(Shape.Coil, pose, ring, new Vector3(1.75f, 1.7f, 1.75f) * s, n == 0 ? Copper : Steel, new Basis(Vector3.Right, Mathf.Pi / 2));
                }
                Put(Shape.Ball, pose, rear with { X = 0 } + Vector3.Up * 0.95f * s, new Vector3(0.80f, 0.80f, 2.3f) * s, new Color("ffa53a").Lerp(new Color("ffd98a"), 0.5f + 0.5f * Mathf.Sin(now.Clock * 5)));
                return pose * (rear + Vector3.Up * 0.6f * s);
            case Gift.Parts:
                for (int n = 0; n < 3; n++)
                {
                    Vector3 crate = Mirrored(rear, n == 1 ? -1 : 1) + new Vector3(0, n == 2 ? 1.15f : 0.40f, 0) * s;
                    var turn = new Basis(Vector3.Up, n * 0.35f - 0.15f);
                    Put(Shape.Box, pose, crate, Vector3.One * (n == 2 ? 0.66f : 0.84f) * s, Yellow, turn);
                    Put(Shape.Box, pose, crate, new Vector3(0.9f, 0.16f, 0.9f) * (n == 2 ? 0.80f : 1) * s, Dark, turn);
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
                    Put(Shape.Tuft, pose, top, new Vector3(1.75f, 1.5f, 1.75f) * s * grow, leaf, new Basis(Vector3.Up, n * 1.3f));
                }
                return pose * m.RearTop;
            case Gift.Wing:
            {
                // It hangs in the air beside its vehicle and sways a little.
                Vector3 at = new(m.Half + 1.7f * s, m.RearTop.Y + (1.9f + 0.22f * Mathf.Sin(now.Clock * 2.1f)) * s, 0.5f * s * Mathf.Sin(now.Clock * 0.9f));
                Put(Shape.Ball, pose, at, new Vector3(0.62f, 0.42f, 1.15f) * s, White);
                for (int n = 0; n < 4; n++)
                {
                    Vector3 rotor = at + new Vector3(n % 2 == 0 ? 0.78f : -0.78f, 0.12f, n < 2 ? 0.62f : -0.62f) * s;
                    Put(Shape.Box, pose, (at + rotor) / 2, new Vector3(1.0f, 0.12f, 0.14f) * s, Dark, new Basis(Vector3.Up, n is 0 or 3 ? -0.67f : 0.67f));
                    Put(Shape.Coil, pose, rotor, new Vector3(0.95f, 0.5f, 0.95f) * s, new Color("2f6f86"));
                }
                Put(Shape.Ball, pose, at + new Vector3(0, -0.06f, 0.58f) * s, Vector3.One * 0.24f * s, new Color("52ffb0"));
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
