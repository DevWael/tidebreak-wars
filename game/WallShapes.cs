using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The parts of the walls of both unions, made here and not loaded. An arm goes from the middle of a piece to its edge, so
/// that one shape makes straight runs, corners and crossings, and follows every slope when it is leaned.
/// </summary>
public static class WallShapes
{
    /// <summary>Arm: x from 0 to 2 m. Post: around the middle. Leaf and Sill: a gate, x from -2 to 2 m. Stone: 1 m, for rubble.</summary>
    public enum Part { Arm, Post, Leaf, Sill, Stone }
    // What a face is made of: see wall.gdshader.
    private const int Concrete = 0, Steel = 1, Team = 2, Red = 3, Stripes = 4, Lamp = 5;
    private const float Deep = -2.2f; // m: so far they go down into uneven ground

    /// <summary>How far a leaf goes down until the ground hides it.</summary>
    public const float LeafHigh = 3.6f;

    public static ArrayMesh Of(Union union, Part part)
    {
        var shape = new Shape();
        switch (union, part)
        {
            case (Union.Nato, Part.Arm):
                // A broad foot, a slim wall, a steel edge and a band in the colour of the side.
                shape.Along([(1.0f, Deep), (0.95f, 0.35f), (0.56f, 0.75f), (0.48f, 2.75f), (0.66f, 2.78f), (0.66f, 3.12f), (0.50f, 3.26f), (0.23f, 3.26f), (0.23f, 3.21f)], [Concrete, Concrete, Concrete, Steel, Steel, Steel, Concrete, Steel], Team, 0, 2, 4);
                foreach (int side in (int[])[1, -1]) shape.Buttress(0.98f, 0.24f, side * 0.5f, side * 1.45f, side * 0.62f, 1.75f);
                break;
            case (Union.Nato, Part.Post):
                shape.Tower(1.02f, 0.98f, Deep, 0.55f, Concrete, Concrete);
                shape.Tower(0.80f, 0.76f, 0.55f, 3.45f, Concrete, Concrete);
                shape.Tower(0.90f, 0.90f, 2.85f, 3.2f, Steel, Steel);
                shape.Tower(0.92f, 0.62f, 3.45f, 3.78f, Team, Team);
                shape.Tower(0.20f, 0.14f, 3.78f, 4.02f, Lamp, Lamp);
                break;
            case (Union.Nato, Part.Leaf):
                shape.Along([(0.16f, -0.5f), (0.16f, 1.05f), (0.24f, 1.1f), (0.24f, 1.95f), (0.16f, 2.0f), (0.16f, 2.62f), (0.36f, 2.66f), (0.36f, 2.95f)], [Steel, Steel, Stripes, Steel, Steel, Steel, Steel], Stripes, -2, 2, 1);
                for (int n = 0; n < 4; n++) shape.Tower(0.09f, 0.09f, -0.3f, 2.66f, Steel, Steel, -1.5f + n, 0, 0.27f);
                break;
            case (Union.Soviet, Part.Arm):
                // Two rows of leaning blocks, and on top a beam of red steel with stakes to both sides.
                shape.Along([(1.55f, Deep), (1.42f, 0.1f), (1.18f, 1.7f), (0.98f, 1.7f), (0.70f, 3.1f), (0.86f, 3.12f), (0.86f, 3.42f), (0.28f, 3.46f), (0.28f, 3.40f)], [Concrete, Concrete, Concrete, Concrete, Red, Red, Red, Red], Team, 0, 2, 4);
                foreach (float x in (float[])[0.5f, 1.5f]) foreach (int side in (int[])[1, -1]) shape.Stake(new Vector3(x, 3.2f, side * 0.72f), new Vector3(x, 4.05f, side * 1.45f), 0.15f, Red);
                break;
            case (Union.Soviet, Part.Post):
                shape.Tower(1.75f, 1.55f, Deep, 1.3f, Concrete, Concrete);
                shape.Tower(1.42f, 1.18f, 1.3f, 3.75f, Concrete, Concrete);
                shape.Tower(1.36f, 1.33f, 2.95f, 3.35f, Red, Red);
                shape.Tower(1.18f, 0.55f, 3.75f, 4.25f, Team, Team);
                shape.Tower(0.24f, 0.16f, 4.25f, 4.5f, Lamp, Lamp);
                break;
            case (Union.Soviet, Part.Leaf):
                shape.Along([(0.30f, -0.5f), (0.30f, 0.5f), (0.38f, 0.55f), (0.38f, 1.05f), (0.30f, 1.1f), (0.30f, 1.9f), (0.38f, 1.95f), (0.38f, 2.45f), (0.42f, 2.5f), (0.42f, 2.75f)], [Red, Steel, Stripes, Steel, Red, Steel, Red, Steel, Steel], Stripes, -2, 2, 1);
                for (int n = 0; n < 5; n++) shape.Stake(new Vector3(-1.6f + n * 0.8f, 2.7f, 0), new Vector3(-1.6f + n * 0.8f, 3.45f, 0), 0.2f, Red);
                break;
            case (_, Part.Sill):
                // A plate in the ground with stripes on both sides: the way through is seen also when it is open.
                shape.Along([(2.05f, -1), (2.0f, 0.10f), (1.35f, 0.14f)], [Steel, Stripes], Steel, -2, 2, 2);
                break;
            default: shape.Rock(union == Union.Nato ? 5 : 9); break;
        }
        return shape.Done();
    }

    private sealed class Shape
    {
        private readonly SurfaceTool _tool = new();
        private int _plain; // 1: a body without joints

        public Shape() => _tool.Begin(Mesh.PrimitiveType.Triangles);
        public ArrayMesh Done() => _tool.Commit();

        /// <param name="to">Roughly the way out of the body, to know which side is seen.</param>
        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 to, int sort)
        {
            Vector3 normal = (c - a).Cross(b - a);
            if (normal.LengthSquared() < 1e-9f) return;
            if (normal.Dot(to) < 0) (b, c, normal) = (c, b, -normal);
            foreach (Vector3 point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                _tool.SetNormal(normal.Normalized());
                _tool.SetUV(new Vector2(_plain, 0));
                _tool.SetUV2(new Vector2(sort, Mathf.Clamp((point.Y - 1.1f) / 2.2f, 0, 1)));
                _tool.AddVertex(point);
            }
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, int sort) { Face(a, b, c, to, sort); Face(a, c, d, to, sort); }

        /// <summary>Half an outline from the ground to the top, the same on both sides, drawn along x. Both ends are closed.</summary>
        /// <param name="sorts">What the face above each point is made of.</param>
        /// <param name="top">What closes it between the last points of both sides.</param>
        public void Along((float Z, float Y)[] half, int[] sorts, int top, float from, float to, int parts)
        {
            (float Z, float Y)[] line = [.. half, .. half.Reverse().Select(p => (-p.Z, p.Y))];
            int[] made = [.. sorts, top, .. sorts.Reverse()];
            for (int n = 0; n < line.Length - 1; n++)
            {
                (float z, float y) = line[n];
                (float nextZ, float nextY) = line[n + 1];
                var way = new Vector3(0, z - nextZ, nextY - y);
                for (int part = 0; part < parts; part++)
                {
                    float left = Mathf.Lerp(from, to, part / (float)parts), right = Mathf.Lerp(from, to, (part + 1f) / parts);
                    Face(new(left, y, z), new(left, nextY, nextZ), new(right, nextY, nextZ), new(right, y, z), way, made[n]);
                }
                foreach (float end in (ReadOnlySpan<float>)[from, to]) Face(new(end, 1.2f, 0), new(end, y, z), new(end, nextY, nextZ), new(end == from ? -1 : 1, 0, 0), made[n] is Team or Stripes ? Steel : made[n]);
            }
        }

        /// <summary>A square body that gets narrower.</summary>
        /// <param name="wide">Half its width along x, when that is another one than across.</param>
        public void Tower(float below, float above, float from, float to, int sort, int top, float x = 0, float z = 0, float deep = 0)
        {
            _plain = 1;
            float under = deep > 0 ? deep : below, over = deep > 0 ? deep : above;
            Vector3[] low = [new(x - below, from, z - under), new(x + below, from, z - under), new(x + below, from, z + under), new(x - below, from, z + under)];
            Vector3[] high = [new(x - above, to, z - over), new(x + above, to, z - over), new(x + above, to, z + over), new(x - above, to, z + over)];
            for (int n = 0; n < 4; n++) Face(low[n], high[n], high[(n + 1) % 4], low[(n + 1) % 4], (low[n] + low[(n + 1) % 4]) / 2 - new Vector3(x, from, z), sort);
            Face(high[0], high[1], high[2], high[3], Vector3.Up, top);
            _plain = 0;
        }

        /// <summary>A low support that leans against the wall.</summary>
        public void Buttress(float x, float half, float inside, float foot, float head, float high)
        {
            float out_ = Math.Sign(foot);
            Vector3 At(int side, float y, float z) => new(x + side * half, y, z);
            Face(At(-1, Deep, foot), At(-1, 0.3f, foot), At(1, 0.3f, foot), At(1, Deep, foot), new(0, 0, out_), Concrete);
            Face(At(-1, 0.3f, foot), At(-1, high, head), At(1, high, head), At(1, 0.3f, foot), new(0, 0.5f, out_), Concrete);
            Face(At(-1, high, head), At(-1, high, inside), At(1, high, inside), At(1, high, head), Vector3.Up, Concrete);
            for (int side = -1; side <= 1; side += 2)
            {
                Face(At(side, Deep, foot), At(side, 0.3f, foot), At(side, 0.3f, inside), At(side, Deep, inside), new(side, 0, 0), Concrete);
                Face(At(side, 0.3f, foot), At(side, high, head), At(side, high, inside), At(side, 0.3f, inside), new(side, 0, 0), Concrete);
            }
        }

        /// <summary>A pointed bar.</summary>
        public void Stake(Vector3 from, Vector3 to, float thick, int sort)
        {
            Vector3 way = (to - from).Normalized(), side = Vector3.Right * thick, up = way.Cross(Vector3.Right).Normalized() * thick;
            Vector3[] ring = [from + side + up, from - side + up, from - side - up, from + side - up];
            for (int n = 0; n < 4; n++) Face(ring[n], to, ring[(n + 1) % 4], (ring[n] + ring[(n + 1) % 4]) / 2 - from, sort);
        }

        /// <summary>A broken block with eight uneven corners.</summary>
        public void Rock(int seed)
        {
            _plain = 1;
            var random = new Random(seed);
            float Any() => 0.34f + 0.26f * random.NextSingle();
            Vector3[] c = [.. Enumerable.Range(0, 8).Select(n => new Vector3((n & 1) == 0 ? -Any() : Any(), (n & 2) == 0 ? -Any() * 0.8f : Any() * 0.8f, (n & 4) == 0 ? -Any() : Any()))];
            Face(c[0], c[1], c[3], c[2], Vector3.Forward, Concrete); Face(c[4], c[5], c[7], c[6], Vector3.Back, Concrete);
            Face(c[0], c[2], c[6], c[4], Vector3.Left, Concrete); Face(c[1], c[3], c[7], c[5], Vector3.Right, Concrete);
            Face(c[2], c[3], c[7], c[6], Vector3.Up, Concrete); Face(c[0], c[1], c[5], c[4], Vector3.Down, Concrete);
        }
    }
}
