using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A drawing of the plan on the ground: ribbons of chalk that follow land and sea and lie under everything that stands or drives there. The look
/// is in chalk.gdshader. What is drawn when: Battle.Plans.cs. Nothing of it exists as long as nobody draws.
/// </summary>
internal sealed partial class ChalkLine : MeshInstance3D
{
    private static Shader? _shader;
    private readonly ShaderMaterial _paint = new() { Shader = _shader ??= GD.Load<Shader>("res://chalk.gdshader"), RenderPriority = 3 };
    private readonly float _seed;
    private readonly bool _pressed;

    /// <param name="points">In m. Of a cross the ends of its two strokes.</param>
    /// <param name="kind">Null while the hand still draws: then it is a plain line.</param>
    public ChalkLine(Terrain terrain, Vector2[] points, PlanKind? kind, Color colour, int seed)
    {
        (_seed, _pressed) = (seed * 0.618f % 1, kind != null);
        MaterialOverride = _paint;
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        terrain.Teach(_paint);
        _paint.SetShaderParameter("colour", colour);
        Shape(points, kind);
    }

    public void Shape(Vector2[] points, PlanKind? kind)
    {
        var made = new Ribbons(_seed);
        switch (kind)
        {
            case PlanKind.Avoid: made.Add([points[0], points[1]]); made.Add([points[2], points[3]]); break;
            case PlanKind.Hold:
                Vector2[] ring = Smooth(points, true);
                made.Add(ring, true);
                made.Shade(ring);
                break;
            case PlanKind.Go:
                Vector2[] line = Smooth(points, false);
                made.Add(line);
                made.Head(line);
                break;
            default: if (points.Length > 1) made.Add(points); break;
        }
        Mesh = made.Made();
    }

    public void Show(float level, float wide, float there, float grown = 1, float fill = 1, bool waits = false, float beat = 0)
    {
        _paint.Tell("level", level);
        _paint.Tell("wide", wide);
        _paint.Tell("there", there);
        _paint.Tell("grown", _pressed ? grown : 1.1f);
        _paint.Tell("fill", waits ? fill : 1.1f);
        _paint.Tell("waits", waits ? 1f : 0f);
        _paint.Tell("beat", beat);
    }

    /// <summary>The line without corners: the corners of a polygon are cut three times.</summary>
    internal static Vector2[] Smooth(Vector2[] points, bool ring)
    {
        var line = new List<Vector2>(points);
        if (ring) line.Add(points[0]);
        for (int round = 0; round < 3 && line.Count > 2; round++)
        {
            var next = new List<Vector2>(line.Count * 2) { };
            if (!ring) next.Add(line[0]);
            for (int n = 1; n < line.Count; n++)
            {
                if (ring || n > 1) next.Add(line[n - 1].Lerp(line[n], 0.25f));
                if (ring || n < line.Count - 1) next.Add(line[n - 1].Lerp(line[n], 0.75f));
            }
            next.Add(ring ? next[0] : line[^1]);
            line = next;
        }
        return [.. line];
    }

    /// <summary>Puts strokes together to one mesh.</summary>
    private sealed class Ribbons(float seed)
    {
        private const float Step = 3;               // m between two rows of points, so that the ribbon follows the ground
        private const int Across = 4, MostRows = 700;
        private readonly List<Vector3> _places = [], _sides = [];
        private readonly List<Vector2> _uv = [], _uv2 = [];
        private readonly List<float> _custom = [];
        private readonly List<int> _index = [];

        public void Add(Vector2[] line, bool ring = false) => Sweep(line, ring, 0);

        public void Shade(Vector2[] ring)
        {
            float area = 0;
            for (int n = 1; n < ring.Length; n++) area += ring[n - 1].Cross(ring[n]);
            Sweep(area > 0 ? ring : [.. ring.Reverse()], true, 2);
        }

        /// <summary>Two strokes back from the tip. How long they are follows from the width, so the shader draws them out.</summary>
        public void Head(Vector2[] line)
        {
            Vector2 tip = line[^1], back = tip;
            for (int n = line.Length - 2; n >= 0 && back.DistanceTo(tip) < 14; n--) back = line[n];
            Vector2 way = (back - tip).Normalized();
            foreach (float turn in (ReadOnlySpan<float>)[0.66f, -0.66f])
            {
                Vector2 along = way.Rotated(turn), side = along.Orthogonal();
                for (int row = 0; row <= 12; row++) Row(tip, side, 0, 1, 1, along, row / 12f, row > 0);
            }
        }

        private void Sweep(Vector2[] line, bool ring, float kind)
        {
            float whole = 0;
            for (int n = 1; n < line.Length; n++) whole += line[n].DistanceTo(line[n - 1]);
            if (whole < 0.1f) return;
            int rows = Math.Clamp((int)(whole / Step), 2, MostRows), at = 1;
            float gone = 0, piece = line[1].DistanceTo(line[0]);
            var middle = new Vector2[rows + 1];
            for (int row = 0; row <= rows; row++)
            {
                float far = whole * row / rows;
                while (at < line.Length - 1 && gone + piece < far) { gone += piece; at++; piece = line[at].DistanceTo(line[at - 1]); }
                middle[row] = piece < 0.001f ? line[at] : line[at - 1].Lerp(line[at], Math.Clamp((far - gone) / piece, 0, 1));
            }
            for (int row = 0; row <= rows; row++)
            {
                Vector2 before = middle[row > 0 ? row - 1 : ring ? rows - 1 : 0], after = middle[row < rows ? row + 1 : ring ? 1 : rows];
                Row(middle[row], (after - before).Normalized().Orthogonal() * (kind > 1 ? -1 : 1), whole * row / rows, whole, kind, default, 0, row > 0);
            }
        }

        private void Row(Vector2 middle, Vector2 side, float along, float whole, float kind, Vector2 way, float part, bool joins)
        {
            int first = _places.Count;
            for (int n = 0; n <= Across; n++)
            {
                _places.Add(new Vector3(middle.X, 0, middle.Y));
                _sides.Add(new Vector3(side.X, 0, side.Y));
                _uv.Add(new Vector2(along, n * 2f / Across - 1));
                _uv2.Add(new Vector2(whole, seed));
                _custom.AddRange([way.X, way.Y, part, kind]);
            }
            for (int n = 0; joins && n < Across; n++)
            {
                int a = first - Across - 1 + n, b = first + n;
                _index.AddRange([a, a + 1, b, b, a + 1, b + 1]);
            }
        }

        public ArrayMesh Made()
        {
            var mesh = new ArrayMesh();
            if (_index.Count == 0) return mesh;
            var all = new Godot.Collections.Array();
            all.Resize((int)Mesh.ArrayType.Max);
            all[(int)Mesh.ArrayType.Vertex] = _places.ToArray();
            all[(int)Mesh.ArrayType.Normal] = _sides.ToArray();
            all[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            all[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();
            all[(int)Mesh.ArrayType.Custom0] = _custom.ToArray();
            all[(int)Mesh.ArrayType.Index] = _index.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            return mesh;
        }
    }
}
