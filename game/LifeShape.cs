using Godot;

namespace TidebreakWars.Game;

/// <summary>What a corner of a living thing belongs to, for life.gdshader, which moves it. Every part turns around its pivot.</summary>
public enum LifePart
{
    /// <summary>Stands still.</summary>
    Still = 0,
    /// <summary>Bends forward with the back.</summary>
    Torso = 1,
    /// <summary>Arms: they swing with the steps, are lifted and work, and bend with the back.</summary>
    LeftArm = 2, RightArm = 3,
    /// <summary>Legs of people and animals. Of four legs, the front left and the back right one are Left.</summary>
    LeftLeg = 4, RightLeg = 5,
    /// <summary>Rolls.</summary>
    Wheel = 6,
    /// <summary>A tool in the right hand: only there while the arms work.</summary>
    Tool = 7,
    /// <summary>What both arms carry: only there while they are lifted and do not work.</summary>
    Load = 8,
    /// <summary>The neck and head of an animal.</summary>
    Neck = 9,
    /// <summary>Wings (Left is at +X) turn around an axis from back to front.</summary>
    LeftWing = 10, RightWing = 11,
    /// <summary>Cloth in the wind: the farther below its pivot, the more it moves.</summary>
    Cloth = 12,
    /// <summary>A skirt or a long coat: it widens forward and back with the steps, so that no knee looks out of it.</summary>
    Skirt = 13,
}

/// <summary>
/// Builds the small models of people, animals, boats and carts out of a few simple shapes, painted corner by corner and without
/// pictures. +Z is ahead, +Y is up, and 0 is the ground. Lengths are in m.
/// </summary>
/// <param name="round">How many sides a round thing has. The same script with a smaller number makes the model for far away.</param>
public sealed class LifeShape(int round = 8)
{
    private readonly List<Vector3> _points = [], _leans = [];
    private readonly List<Color> _paints = [];
    private readonly List<Vector2> _parts = [], _pivots = [];
    private Color _paint = Colors.White;
    private Vector2 _pivot;
    private LifePart _part;
    private float _glow;
    private Transform3D _frame = Transform3D.Identity;

    public int Round => round;
    /// <summary>For near: with small parts. The model for far away leaves them out.</summary>
    public bool Fine => round > 5;
    /// <summary>How many sides a thin thing has: a leg, a post.</summary>
    public int Few => Fine ? 6 : 3;
    public int Triangles => _points.Count / 3;

    /// <summary>The colour of what comes next, as a web code.</summary>
    /// <param name="dye">How much of it takes the colour of the single person, cart or boat instead, 0 to 1. The paint then gives light and dark: use a light grey.</param>
    /// <param name="glow">How much it shines at night, for lamps and windows. Below 0 it shines red.</param>
    public LifeShape Paint(string colour, float dye = 0, float glow = 0) { (_paint, _glow) = (new Color(colour) with { A = dye }, glow); return this; }

    /// <summary>Skin: each person has a tone of its own, from the uniform skins of the shader.</summary>
    /// <param name="light">Lighter or darker than the rest of it.</param>
    public LifeShape Flesh(float light = 0.92f) { (_paint, _glow) = (new Color(light, light, light, 0), 8); return this; }

    /// <summary>What comes next moves like this.</summary>
    /// <param name="pivot">Around this point. Wings only use X and Y, everything else only Y and Z.</param>
    public LifeShape Part(LifePart part, Vector3 pivot = default)
    {
        (_part, _pivot) = (part, part is LifePart.LeftWing or LifePart.RightWing ? new Vector2(pivot.X, pivot.Y) : new Vector2(pivot.Y, pivot.Z));
        return this;
    }

    /// <summary>What comes next is made in this frame.</summary>
    public LifeShape In(Transform3D frame) { _frame = frame; return this; }
    public LifeShape In(Vector3 place, float turn = 0) => In(new Transform3D(new Basis(Vector3.Up, turn), place));
    public LifeShape Out() => In(Transform3D.Identity);

    private void Corner(Vector3 at, Vector3 lean)
    {
        lean = (_frame.Basis * lean).Normalized();
        _points.Add(_frame * at);
        _leans.Add(lean);
        // What looks down is darker, what looks up a little lighter: so a model of a few plain colours still has shape in flat light.
        float light = _part is LifePart.Wheel or LifePart.Cloth or LifePart.LeftWing or LifePart.RightWing || _glow is > 0 and < 3 ? 1 : lean.Y < 0 ? 1 + 0.34f * lean.Y : 1 + 0.07f * lean.Y;
        _paints.Add(new Color(Math.Min(1, _paint.R * light), Math.Min(1, _paint.G * light), Math.Min(1, _paint.B * light), _paint.A));
        _parts.Add(new Vector2((float)_part, _glow));
        _pivots.Add(_pivot);
    }

    /// <summary>A flat triangle. Seen from its front the corners go around with the clock.</summary>
    public LifeShape Triangle(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 lean = (c - a).Cross(b - a);
        if (lean.LengthSquared() < 1e-12f) return this;
        Corner(a, lean); Corner(b, lean); Corner(c, lean);
        return this;
    }

    public LifeShape Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Triangle(a, b, c).Triangle(a, c, d);

    /// <summary>A box, upright. Its top can be smaller than its foot.</summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="taper">The size of the top as a part of the foot, along X and Z.</param>
    public LifeShape Box(Vector3 middle, Vector3 size, float taperX = 1, float taperZ = 1)
    {
        Vector3 h = size / 2;
        Vector3 At(int x, int y, int z) => middle + new Vector3(x * h.X * (y > 0 ? taperX : 1), y * h.Y, z * h.Z * (y > 0 ? taperZ : 1));
        Quad(At(-1, 1, 1), At(1, 1, 1), At(1, -1, 1), At(-1, -1, 1));
        Quad(At(1, 1, -1), At(-1, 1, -1), At(-1, -1, -1), At(1, -1, -1));
        Quad(At(1, 1, 1), At(1, 1, -1), At(1, -1, -1), At(1, -1, 1));
        Quad(At(-1, 1, -1), At(-1, 1, 1), At(-1, -1, 1), At(-1, -1, -1));
        Quad(At(-1, 1, -1), At(1, 1, -1), At(1, 1, 1), At(-1, 1, 1));
        return Fine ? Quad(At(-1, -1, 1), At(1, -1, 1), At(1, -1, -1), At(-1, -1, -1)) : this;
    }

    /// <summary>A round bar from one place to another, thicker or thinner at its ends, and closed.</summary>
    /// <param name="flat">How thick it is along the axis nearest to Z, as a part of its width: for bodies, which are wider than deep.</param>
    /// <param name="closed">Which ends have a lid: 0 none, 1 the first, 2 the last, 3 both.</param>
    public LifeShape Bar(Vector3 from, Vector3 to, float thick, float thickEnd, float flat = 1, int sides = 0, int closed = 3)
    {
        if (sides == 0) sides = round;
        Vector3 way = (to - from).Normalized(), across = way.Cross(Math.Abs(way.Z) < 0.9f ? Vector3.Back : Vector3.Up).Normalized(), deep = across.Cross(way);
        Vector3 Ring(int n) => across * Mathf.Cos(n * Mathf.Tau / sides) + deep * flat * Mathf.Sin(n * Mathf.Tau / sides);
        float slope = (thick - thickEnd) / Math.Max(0.001f, (to - from).Length());
        for (int n = 0; n < sides; n++)
        {
            Vector3 a = Ring(n), b = Ring(n + 1), la = a + way * slope, lb = b + way * slope;
            Vector3 p = from + a * thick, q = from + b * thick, r = to + b * thickEnd, s = to + a * thickEnd;
            Smooth(p, q, r, la, lb, lb);
            Smooth(p, r, s, la, lb, la);
            if ((closed & 1) != 0) Smooth(from, q, p, -way, -way, -way);
            if ((closed & 2) != 0) Smooth(to, s, r, way, way, way);
        }
        return this;
    }

    /// <summary>A soft body along a line: a trunk, a leg, a neck. Each ring has a middle and half a width (along X) and half a depth (across). For far away only the first, the middle and the last ring are used.</summary>
    /// <param name="closed">Which ends have a lid: 0 none, 1 the first, 2 the last, 3 both.</param>
    public LifeShape Tube((Vector3 At, float Wide, float Deep)[] rings, int sides = 0, int closed = 0)
    {
        if (sides == 0) sides = round;
        if (!Fine && rings.Length > 2) rings = rings.Length > 3 ? [rings[0], rings[rings.Length / 2], rings[^1]] : [rings[0], rings[^1]];
        int long_ = rings.Length;
        var skin = new Vector3[long_, sides];
        var leans = new Vector3[long_, sides];
        Vector3 Way(int r) => (rings[Math.Min(r + 1, long_ - 1)].At - rings[Math.Max(r - 1, 0)].At).Normalized();
        for (int r = 0; r < long_; r++)
        {
            Vector3 deep = Vector3.Right.Cross(Way(r)).Normalized();
            for (int n = 0; n < sides; n++)
            {
                float turn = (n + 0.5f) * Mathf.Tau / sides;
                skin[r, n] = rings[r].At + Vector3.Right * (rings[r].Wide * Mathf.Cos(turn)) + deep * (rings[r].Deep * Mathf.Sin(turn));
            }
        }
        for (int r = 0; r < long_; r++)
            for (int n = 0; n < sides; n++)
            {
                Vector3 along = skin[Math.Min(r + 1, long_ - 1), n] - skin[Math.Max(r - 1, 0), n], around = skin[r, (n + 1) % sides] - skin[r, (n + sides - 1) % sides];
                Vector3 lean = along.Cross(around);
                leans[r, n] = lean.Dot(skin[r, n] - rings[r].At) < 0 ? -lean : lean;
            }
        for (int n = 0; n < sides; n++)
        {
            int m = (n + 1) % sides;
            for (int r = 0; r < long_ - 1; r++)
            {
                Smooth(skin[r, n], skin[r, m], skin[r + 1, m], leans[r, n], leans[r, m], leans[r + 1, m]);
                Smooth(skin[r, n], skin[r + 1, m], skin[r + 1, n], leans[r, n], leans[r + 1, m], leans[r + 1, n]);
            }
            // A lid is a fan from its first corner.
            if (n == 0 || m == 0) continue;
            if ((closed & 1) != 0) { Vector3 way = -Way(0); Smooth(skin[0, 0], skin[0, n], skin[0, m], way, way, way); }
            if ((closed & 2) != 0) { Vector3 way = Way(long_ - 1); Smooth(skin[long_ - 1, 0], skin[long_ - 1, n], skin[long_ - 1, m], way, way, way); }
        }
        return this;
    }

    /// <summary>A ring that stands across X, like the rim of a wheel.</summary>
    public LifeShape Hoop(Vector3 middle, float radius, float inner, float wide, int sides = 0)
    {
        if (sides == 0) sides = Fine ? round + 4 : 7;
        for (int n = 0; n < sides; n++)
        {
            (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / sides);
            (float sb, float cb) = MathF.SinCos((n + 1) * Mathf.Tau / sides);
            Vector3 a = new(0, ca, sa), b = new(0, cb, sb), h = Vector3.Right * (wide / 2);
            Smooth(middle + a * radius - h, middle + b * radius - h, middle + b * radius + h, a, b, b);
            Smooth(middle + a * radius - h, middle + b * radius + h, middle + a * radius + h, a, b, a);
            for (int side = -1; side <= (Fine ? 1 : -1); side += 2)
            {
                Vector3 out_ = Vector3.Right * side, k = Fine ? h * side : Vector3.Zero;
                Smooth(middle + a * radius + k, middle + b * radius + k, middle + b * inner + k, out_, out_, out_);
                Smooth(middle + a * radius + k, middle + b * inner + k, middle + a * inner + k, out_, out_, out_);
            }
        }
        return this;
    }

    /// <summary>An egg.</summary>
    public LifeShape Ball(Vector3 middle, Vector3 radius, int rows = 0, int sides = 0)
    {
        if (rows == 0) rows = Math.Max(3, round / 2);
        int round_ = sides == 0 ? round : sides;
        Vector3 At(int n, int row) { float up = Mathf.Pi * row / rows, round1 = Mathf.Tau * n / round_; return new Vector3(Mathf.Sin(up) * Mathf.Cos(round1), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round1)); }
        for (int row = 0; row < rows; row++)
            for (int n = 0; n < round_; n++)
            {
                Vector3 a = At(n, row), b = At(n + 1, row), c = At(n + 1, row + 1), d = At(n, row + 1);
                if (row < rows - 1) Smooth(middle + a * radius, middle + c * radius, middle + d * radius, a / radius, c / radius, d / radius);
                if (row > 0) Smooth(middle + a * radius, middle + b * radius, middle + c * radius, a / radius, b / radius, c / radius);
            }
        return this;
    }

    /// <summary>A skin over cross-sections, for hulls and bodies: each is a row of points, all of the same number. The other side of a mirrored one comes by itself.</summary>
    /// <param name="mirrored">The rows are only the half with X from 0 up, from the top to the keel.</param>
    /// <param name="soft">Whether edges between the pieces are rounded in the light.</param>
    public LifeShape Skin(Vector3[][] rows, bool mirrored = true, bool soft = true)
    {
        int wide = rows[0].Length;
        var leans = new Vector3[rows.Length, wide];
        for (int r = 0; r < rows.Length - 1; r++)
            for (int n = 0; n < wide - 1; n++)
            {
                Vector3 lean = (rows[r + 1][n + 1] - rows[r][n]).Cross(rows[r][n + 1] - rows[r + 1][n]);
                foreach ((int a, int b) in (ReadOnlySpan<(int, int)>)[(r, n), (r + 1, n), (r, n + 1), (r + 1, n + 1)]) leans[a, b] += lean;
            }
        // The outside is where the rows look away from their own middle.
        Vector3 centre = rows.SelectMany(r => r).Aggregate(Vector3.Zero, (s, p) => s + p) / (rows.Length * wide);
        if (mirrored) centre.X = 0;
        float outward = 0;
        for (int r = 0; r < rows.Length; r++) for (int n = 0; n < wide; n++) outward += leans[r, n].Dot(rows[r][n] - centre);
        float sign = outward < 0 ? -1 : 1;
        for (int side = 1; side >= (mirrored ? -1 : 1); side -= 2)
        {
            var flip = new Vector3(side, 1, 1);
            for (int r = 0; r < rows.Length - 1; r++)
                for (int n = 0; n < wide - 1; n++)
                {
                    One(r, n, r, n + 1, r + 1, n + 1);
                    One(r, n, r + 1, n + 1, r + 1, n);
                }
            void One(int ra, int na, int rb, int nb, int rc, int nc)
            {
                Vector3 a = rows[ra][na] * flip, b = rows[rb][nb] * flip, c = rows[rc][nc] * flip, la = leans[ra, na] * flip * sign, lb = leans[rb, nb] * flip * sign, lc = leans[rc, nc] * flip * sign;
                Vector3 flat = (c - a).Cross(b - a);
                if (flat.LengthSquared() < 1e-12f) return;
                if (flat.Dot(la + lb + lc) < 0) (b, c, lb, lc, flat) = (c, b, lc, lb, -flat);
                // An edge sharper than about 40 degrees stays an edge.
                Vector3 up = flat.Normalized();
                Vector3 Soft(Vector3 lean) => lean.Normalized().Dot(up) > 0.86f ? lean : up;
                if (soft) Smooth(a, b, c, Soft(la), Soft(lb), Soft(lc)); else { Corner(a, flat); Corner(b, flat); Corner(c, flat); }
            }
        }
        return this;
    }

    private void Smooth(Vector3 a, Vector3 b, Vector3 c, Vector3 la, Vector3 lb, Vector3 lc)
    {
        Vector3 flat = (c - a).Cross(b - a);
        if (flat.LengthSquared() < 1e-12f) return;
        if (flat.Dot(la + lb + lc) < 0) (b, c, lb, lc) = (c, b, lc, lb);
        Corner(a, la); Corner(b, lb); Corner(c, lc);
    }

    /// <summary>The parts of the mesh. This can be done beside the game, on another thread.</summary>
    public Godot.Collections.Array Data()
    {
        var paints = new byte[_paints.Count * 4]; // not Color: Godot would mix it with that of the single one
        for (int n = 0; n < _paints.Count; n++)
        {
            Color paint = _paints[n];
            (paints[n * 4], paints[n * 4 + 1], paints[n * 4 + 2], paints[n * 4 + 3]) = ((byte)paint.R8, (byte)paint.G8, (byte)paint.B8, (byte)paint.A8);
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        data[(int)Mesh.ArrayType.Normal] = _leans.ToArray();
        data[(int)Mesh.ArrayType.Custom0] = paints;
        data[(int)Mesh.ArrayType.TexUV] = _parts.ToArray();
        data[(int)Mesh.ArrayType.TexUV2] = _pivots.ToArray();
        return data;
    }

    /// <summary>The box around everything, as it stands still. Tools and loads do not count: they are not always there.</summary>
    public Aabb Room()
    {
        if (_points.Count == 0) return default;
        var room = new Aabb(_points[0], Vector3.Zero);
        for (int n = 0; n < _points.Count; n++) if ((LifePart)_parts[n].X is not (LifePart.Tool or LifePart.Load)) room = room.Expand(_points[n]);
        return room;
    }

    public ArrayMesh Done() => Made(Data());

    public static ArrayMesh Made(Godot.Collections.Array data)
    {
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        return mesh;
    }
}
