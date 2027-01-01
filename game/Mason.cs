using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Builds small things out of blocks: walls, gates, and what lies beside a gun. Each block knows where its middle is and how soon it breaks off,
/// so that wall.gdshader can throw single ones down where a shot has hit. docs/strongholds.md.
/// </summary>
public sealed class Mason
{
    /// <summary>What a face is made of. The numbers are those of the table in wall.gdshader.</summary>
    public enum Made { Cast, Steel, Team, Red, Stripes, Lamp, Brick, Stone, Bag, Wood, Ice, Snow, Basket, Boards, Earth, Brass, Core, Khaki, Mud, Rope, Bars }

    private readonly SurfaceTool _tool = new();
    private readonly Random _random;
    private Vector3 _pivot;
    private float _holds = 1;
    private Transform3D _set = Transform3D.Identity;

    public Mason(int seed = 3)
    {
        _random = new Random(seed);
        _tool.Begin(Mesh.PrimitiveType.Triangles);
        _tool.SetCustomFormat(0, SurfaceTool.CustomFormat.RgbaFloat);
    }

    public ArrayMesh Done() => _tool.Commit();
    public float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    public float Luck => _random.NextSingle();

    /// <summary>All that is built from now on stands there.</summary>
    public Mason At(Transform3D set) { _set = set; return this; }
    public Mason At(Vector3 place, float turn = 0) => At(new Transform3D(new Basis(Vector3.Up, turn), place));

    /// <summary>A block of its own, that can fall by itself.</summary>
    /// <param name="holds">0 to 1: how long it holds, compared with others at the same height. 2: it never falls. 3: it is the core, whose top sinks where its blocks are gone.</param>
    public Mason Own(Vector3 middle, float holds) { (_pivot, _holds) = (_set * middle, holds); return this; }

    /// <param name="to">Roughly the way out of the body, to know which side is seen.</param>
    /// <param name="shade">How light each corner is: 1 is as painted.</param>
    private void Face(ReadOnlySpan<Vector3> corners, Vector3 to, Made made, ReadOnlySpan<float> shade)
    {
        Vector3 normal = Vector3.Zero;
        for (int n = 1; n + 1 < corners.Length; n++) normal += (corners[n + 1] - corners[0]).Cross(corners[n] - corners[0]);
        if (normal.LengthSquared() < 1e-9f) return;
        bool flips = normal.Dot(to) < 0;
        if (flips) normal = -normal;
        normal = (_set.Basis * normal).Normalized();
        for (int n = 1; n + 1 < corners.Length; n++)
            for (int k = 0; k < 3; k++)
            {
                int c = k == 0 ? 0 : (k == 1) != flips ? n : n + 1;
                _tool.SetNormal(normal);
                _tool.SetUV(new Vector2(shade[c], _pivot.X * 0.37f % 1));
                _tool.SetUV2(new Vector2((int)made, 0));
                _tool.SetCustom(0, new Color(_pivot.X, _pivot.Y, _pivot.Z, _holds));
                _tool.AddVertex(_set * corners[c]);
            }
    }

    private static float Dirt(float y) => y < -0.2f ? 0.55f : Mathf.Lerp(0.62f, 1, Math.Clamp(y / 1.1f, 0, 1));

    /// <summary>Six planes with broken edges between them.</summary>
    /// <param name="size">Its whole width, height and depth.</param>
    /// <param name="edge">How much of each edge is cut off.</param>
    /// <param name="rough">How far its corners are from where they should be.</param>
    /// <param name="narrow">How much narrower it is on top, along x and along z, on each side in m.</param>
    public Mason Block(Vector3 middle, Vector3 size, Made made, float edge = 0.04f, float rough = 0, Vector2 narrow = default, Basis? turned = null, Made? top = null, bool floor = false, float light = 1)
    {
        Basis turn = turned ?? Basis.Identity;
        Vector3 half = size / 2;
        edge = Math.Min(edge, Math.Min(half.X, Math.Min(half.Y, half.Z)) * 0.8f);
        Span<Vector3> off = stackalloc Vector3[8];
        for (int n = 0; n < 8; n++) off[n] = rough > 0 ? new Vector3(Any(-rough, rough), Any(-rough, rough), Any(-rough, rough)) : Vector3.Zero;
        float bright = light * (rough > 0 ? Any(0.9f, 1.08f) : 1);
        Vector3 Corner(int n, int axis, Span<Vector3> off)
        {
            var sign = new Vector3((n & 1) == 0 ? -1 : 1, (n & 2) == 0 ? -1 : 1, (n & 4) == 0 ? -1 : 1);
            Vector3 at = half * sign;
            if (sign.Y > 0) { at.X -= narrow.X * sign.X; at.Z -= narrow.Y * sign.Z; }
            at += off[n];
            for (int a = 0; a < 3; a++) if (a != axis) at[a] -= edge * sign[a];
            return middle + turn * at;
        }
        Span<Vector3> face = stackalloc Vector3[4];
        Span<float> shade = stackalloc float[4];
        Span<int> ring = stackalloc int[4];
        for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            {
                if (axis == 1 && side == 0 && !floor) continue;
                int b = (axis + 1) % 3, c = (axis + 2) % 3;
                (ring[0], ring[1], ring[2], ring[3]) = (side << axis, side << axis | 1 << b, side << axis | 1 << b | 1 << c, side << axis | 1 << c);
                for (int n = 0; n < 4; n++) { face[n] = Corner(ring[n], axis, off); shade[n] = bright * Dirt(face[n].Y); }
                Vector3 way = Vector3.Zero;
                way[axis] = side * 2 - 1;
                Face(face, turn * way, axis == 1 && side == 1 ? top ?? made : made, shade);
            }
        if (edge <= 0.001f) return this;
        // Broken edges catch the light: without them a block is cut out of paper.
        for (int axis = 0; axis < 3; axis++)
            for (int k = 0; k < 4; k++)
            {
                int b = (axis + 1) % 3, c = (axis + 2) % 3, from = (k & 1) << b | (k >> 1) << c, to = from | 1 << axis;
                if (!floor && axis != 1 && (from & 2) == 0) continue;
                (face[0], face[1], face[2], face[3]) = (Corner(from, b, off), Corner(from, c, off), Corner(to, c, off), Corner(to, b, off));
                for (int n = 0; n < 4; n++) shade[n] = bright * 1.22f * Dirt(face[n].Y);
                Vector3 way = Vector3.Zero;
                (way[b], way[c]) = ((k & 1) * 2 - 1, (k >> 1) * 2 - 1);
                Face(face, turn * way, axis != 1 && (from & 2) != 0 ? top ?? made : made, shade);
            }
        return this;
    }

    /// <summary>A full sack of sand: round on top, flat below.</summary>
    public Mason Bag(Vector3 middle, float turn, float long_ = 0.62f, Made made = Made.Bag, float wide = 0.36f, float high = 0.20f)
    {
        var basis = new Basis(Vector3.Up, turn + Any(-0.10f, 0.10f));
        float light = Any(0.80f, 1.10f);
        const int round = 6;
        Span<Vector3> face = stackalloc Vector3[4];
        Span<float> shade = stackalloc float[4];
        ReadOnlySpan<(float X, float Size)> rings = [(-0.5f, 0.30f), (-0.34f, 0.92f), (0.34f, 0.92f), (0.5f, 0.30f)];
        Vector3 Point(float x, float size, int n)
        {
            float a = (n + 0.5f) / round * Mathf.Tau;
            return middle + basis * new Vector3(x * long_, Math.Max(-0.42f, Mathf.Sin(a)) * high / 2 * size + 0.01f, Mathf.Cos(a) * wide / 2 * size);
        }
        for (int r = 0; r < 3; r++)
            for (int n = 0; n < round; n++)
            {
                (face[0], face[1], face[2], face[3]) = (Point(rings[r].X, rings[r].Size, n), Point(rings[r + 1].X, rings[r + 1].Size, n), Point(rings[r + 1].X, rings[r + 1].Size, n + 1), Point(rings[r].X, rings[r].Size, n + 1));
                float a = (n + 1f) / round * Mathf.Tau;
                shade.Fill(light * (0.66f + 0.46f * Mathf.Sin(a)));
                Face(face, basis * new Vector3(r - 1, Mathf.Sin(a), Mathf.Cos(a)), made, shade);
            }
        return this;
    }

    /// <summary>A round bar, log, pipe or shell between two points.</summary>
    /// <param name="ends">How thick it is at its other end. 0: a point.</param>
    public Mason Bar(Vector3 from, Vector3 to, float thick, Made made, float? ends = null, int sides = 6, Made? cap = null, float light = 1)
    {
        Vector3 way = (to - from).Normalized(), across = way.Cross(Math.Abs(way.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(), up = way.Cross(across);
        float over = ends ?? thick;
        Span<Vector3> face = stackalloc Vector3[4];
        Span<float> shade = stackalloc float[4];
        Span<Vector3> lid = stackalloc Vector3[sides], low = stackalloc Vector3[sides];
        Span<float> lit = stackalloc float[sides];
        for (int n = 0; n < sides; n++)
        {
            (float s, float c) = Mathf.SinCos(n * Mathf.Tau / sides);
            (float s2, float c2) = Mathf.SinCos((n + 1) * Mathf.Tau / sides);
            Vector3 a = across * c + up * s, b = across * c2 + up * s2;
            (face[0], face[1], face[2], face[3]) = (from + a * thick, to + a * over, to + b * over, from + b * thick);
            for (int k = 0; k < 4; k++) shade[k] = light * Dirt(face[k].Y);
            if (over > 0.001f) Face(face, a + b, made, shade); else Face([face[0], face[1], face[3]], a + b, made, shade);
            (lid[n], low[n], lit[n]) = (to + a * over, from + a * thick, 1.1f * light);
        }
        if (over > 0.001f) Face(lid, way, cap ?? made, lit);
        Face(low, -way, cap ?? made, lit);
        return this;
    }

    /// <summary>A heap with a soft, uneven top: snow, sand or earth.</summary>
    public Mason Drift(Vector3 middle, Vector2 size, float high, Made made, int cells = 3)
    {
        int nx = Math.Max(1, (int)(cells * size.X / size.Y + 0.5f)), nz = 2;
        var tops = new Vector3[nx + 1, nz + 1];
        for (int x = 0; x <= nx; x++)
            for (int z = 0; z <= nz; z++)
            {
                float u = x / (float)nx * 2 - 1, v = z / (float)nz * 2 - 1;
                bool rim = z == 0 || z == nz;
                tops[x, z] = middle + new Vector3(u * size.X / 2, rim ? -0.05f : high * Any(0.8f, 1.2f), v * size.Y / 2);
            }
        Span<Vector3> face = stackalloc Vector3[4];
        for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                (face[0], face[1], face[2], face[3]) = (tops[x, z], tops[x + 1, z], tops[x + 1, z + 1], tops[x, z + 1]);
                Face(face, Vector3.Up, made, [1, 1, 1, 1]);
            }
        return this;
    }
}
