using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What is inside of a building: columns, beams and floors, and the heap of rubble that is left of it. No model has that, so it
/// is made from the shape of its roof when the model is cut. One sees it through holes and in ruins. Works beside the drawing.
/// </summary>
internal sealed class CutFrame
{
    /// <summary>What a face is made of. It lies in CUSTOM0.y, where 0 is the skin of the model and 1 a torn edge: see Breakage.</summary>
    internal const float Steel = 2, Floor = 3, Heap = 4;
    private const float Storey = 3.1f;

    public readonly List<Vector3> Points = [], Normals = [];
    public readonly List<Vector2> Shade = [];     // x: how much light comes there, y: a number of its own
    public readonly List<float> Pieces = [];      // the piece and what it is made of, for each point
    public readonly List<int> Corners = [];
    public readonly List<CutModel.Cut> Cuts = [];

    private readonly float[] _high;               // the height of the roof over each point of a grid, 0 where nothing stands
    private readonly int _wide, _deep;
    private readonly float _grid;
    private readonly Aabb _box;
    private readonly Random _dice;
    private readonly bool _bare;
    private Vector3 _least, _most;
    private int _piece;
    private float _stuff, _coarse;

    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();

    /// <param name="shell">The triangles of walls and roofs, without masts and moving parts.</param>
    /// <param name="first">The number of the first piece that is made here.</param>
    /// <param name="bare">Only columns and beams: the frame of a new building, see RiseModel.</param>
    /// <param name="room">So many triangles it may have at most. If they are not enough, there are fewer columns and larger stones.</param>
    public CutFrame(Aabb box, List<(Vector3 A, Vector3 B, Vector3 C)> shell, int first, int room, bool bare = false)
    {
        (_box, _dice, _bare) = (box, new Random(shell.Count), bare);
        _grid = Math.Max(0.4f, Math.Max(box.Size.X, box.Size.Z) / 64);
        (_wide, _deep) = ((int)(box.Size.X / _grid) + 2, (int)(box.Size.Z / _grid) + 2);
        _high = new float[_wide * _deep];
        foreach ((Vector3 a, Vector3 b, Vector3 c) in shell) Cover(a - box.Position, b - box.Position, c - box.Position);
        for (_coarse = 1; ; _coarse *= 1.2f)
        {
            MakeFrame(first);
            if (!bare) MakeHeap();
            if (Corners.Count / 3 <= room || _coarse > 2.4f) return;
            foreach (System.Collections.IList list in (System.Collections.IList[])[Points, Normals, Shade, Pieces, Corners, Cuts]) list.Clear();
        }
    }

    /// <summary>A triangle, seen from above.</summary>
    private void Cover(Vector3 a, Vector3 b, Vector3 c)
    {
        float whole = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
        if (Math.Abs(whole) < 1e-4f) return;
        int left = Math.Max(0, (int)(Math.Min(a.X, Math.Min(b.X, c.X)) / _grid)), right = Math.Min(_wide - 1, (int)(Math.Max(a.X, Math.Max(b.X, c.X)) / _grid) + 1);
        int top = Math.Max(0, (int)(Math.Min(a.Z, Math.Min(b.Z, c.Z)) / _grid)), low = Math.Min(_deep - 1, (int)(Math.Max(a.Z, Math.Max(b.Z, c.Z)) / _grid) + 1);
        for (int z = top; z <= low; z++)
            for (int x = left; x <= right; x++)
            {
                float px = x * _grid, pz = z * _grid, u = ((px - a.X) * (c.Z - a.Z) - (c.X - a.X) * (pz - a.Z)) / whole, v = ((b.X - a.X) * (pz - a.Z) - (px - a.X) * (b.Z - a.Z)) / whole;
                if (u < -0.02f || v < -0.02f || u + v > 1.02f) continue;
                ref float high = ref _high[z * _wide + x];
                high = Math.Max(high, a.Y + (b.Y - a.Y) * u + (c.Y - a.Y) * v);
            }
    }

    /// <summary>How high the building is at a place at least, so that nothing in it looks out. In m over its floor.</summary>
    private float Under(float x, float z, float reach)
    {
        float least = float.MaxValue;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = (int)MathF.Round((x + dx * reach) / _grid), gz = (int)MathF.Round((z + dz * reach) / _grid);
                if (gx < 0 || gz < 0 || gx >= _wide || gz >= _deep) return 0;
                least = Math.Min(least, _high[gz * _wide + gx]);
            }
        return least;
    }

    // ---- Columns, beams and floors ----

    private void MakeFrame(int first)
    {
        float tall = _box.Size.Y, inset = Math.Min(0.9f, 0.08f * Math.Min(_box.Size.X, _box.Size.Z));
        int across = Math.Clamp((int)MathF.Round(_box.Size.X / 4.4f / _coarse), 2, 6), along = Math.Clamp((int)MathF.Round(_box.Size.Z / 4.4f / _coarse), 2, 6);
        float X(int n) => inset + (_box.Size.X - 2 * inset) * n / across;
        float Z(int n) => inset + (_box.Size.Z - 2 * inset) * n / along;
        var high = new float[across + 1, along + 1];
        for (int x = 0; x <= across; x++) for (int z = 0; z <= along; z++) high[x, z] = Under(X(x), Z(z), 0.5f) - 0.35f is > 1.6f and var up ? up : 0;
        float thick = Math.Clamp(Math.Max(_box.Size.X, _box.Size.Z) * 0.018f, 0.24f, 0.46f), half = tall > 7.5f ? MathF.Round(tall * 0.45f / Storey) * Storey : 1000;
        _piece = first;
        for (int part = 0; part < 8; part++)
        {
            bool upper = part >= 4, right = (part & 1) == 1, back = (part & 2) == 2;
            float low = upper ? half : 0, top = upper ? 1000 : half;
            if (upper && half > 900) break;
            Begin();
            for (int x = 0; x <= across; x++)
                for (int z = 0; z <= along; z++)
                {
                    if (x * 2 > across != right || z * 2 > along != back || high[x, z] <= low) continue;
                    float up = high[x, z];
                    _stuff = Steel;
                    Beam(new Vector3(X(x), low, Z(z)), new Vector3(X(x), Math.Min(top, up), Z(z)), thick, thick);
                    foreach ((int nx, int nz) in (ReadOnlySpan<(int, int)>)[(x + 1, z), (x, z + 1)])
                    {
                        if (nx > across || nz > along || high[nx, nz] <= low) continue;
                        float other = high[nx, nz], least = Math.Min(up, other);
                        for (float level = Storey; level < least - 0.8f; level += Storey) if (level >= low && level < top && _dice.NextSingle() < 0.86f) Beam(new Vector3(X(x), level, Z(z)), new Vector3(X(nx), level, Z(nz)), thick * 0.8f, thick * 1.2f);
                        // The rafters go from the top of one column to the next.
                        if (up <= top && up > low && Under((X(x) + X(nx)) / 2, (Z(z) + Z(nz)) / 2, 0.2f) > (up + other) / 2 - 0.2f) Beam(new Vector3(X(x), up, Z(z)), new Vector3(X(nx), Math.Min(top, other), Z(nz)), thick * 0.8f, thick);
                    }
                    if (x == across || z == along || _bare) continue;
                    // Floors, with a corner broken out here and there.
                    float all = Math.Min(Math.Min(up, high[x + 1, z]), Math.Min(high[x, z + 1], high[x + 1, z + 1]));
                    _stuff = Floor;
                    for (float level = Storey; level < all - 0.9f; level += Storey) if (level >= low && level < top && _dice.NextSingle() < 0.74f) Slab(X(x), Z(z), X(x + 1), Z(z + 1), level + 0.2f);
                }
            End(Piece.Frame, part);
        }
    }

    /// <summary>A plate of concrete with one corner missing.</summary>
    private void Slab(float x, float z, float right, float back, float level)
    {
        int gone = _dice.Next(7);
        float bite = Any(0.35f, 0.75f);
        Vector3[] round = [new(x, level, z), new(right, level, z), new(right, level, back), new(x, level, back)];
        var outline = new List<Vector3>();
        for (int n = 0; n < 4; n++)
        {
            if (n != gone) { outline.Add(round[n]); continue; }
            Vector3 before = round[(n + 3) % 4], after = round[(n + 1) % 4];
            outline.Add(round[n].Lerp(before, bite));
            outline.Add(round[n].Lerp(round[(n + 2) % 4], bite * 0.55f));
            outline.Add(round[n].Lerp(after, bite * Any(0.6f, 1)));
        }
        Plate(outline, 0.24f);
    }

    private void Plate(List<Vector3> outline, float thick)
    {
        Vector3 middle = outline.Aggregate(Vector3.Zero, (sum, p) => sum + p) / outline.Count, down = Vector3.Down * thick;
        float luck = _dice.NextSingle();
        for (int n = 0; n < outline.Count; n++)
        {
            Vector3 a = outline[n], b = outline[(n + 1) % outline.Count];
            Face(middle, a, b, Vector3.Up, 1, luck);
            Vector3 side = (b - a).Cross(Vector3.Up).Normalized();
            if (side.Dot(a - middle) < 0) side = -side;
            Face(a, b, b + down, side, 0.75f, luck);
            Face(a, b + down, a + down, side, 0.75f, luck);
        }
    }

    // ---- The heap ----

    /// <summary>Broken stone lies where the building stood, highest in its middle, and the larger blocks and bars look out of it.</summary>
    private void MakeHeap()
    {
        Begin();
        _stuff = Heap;
        float wide = Math.Max(_box.Size.X, _box.Size.Z), tall = _box.Size.Y, hill = Math.Clamp(0.11f * tall + 0.35f, 0.6f, 2.6f), step = Math.Clamp(wide / 15, 0.7f, 2.1f) * _coarse, over = step * 0.9f;
        int across = (int)((_box.Size.X + 2 * over) / step) + 2, along = (int)((_box.Size.Z + 2 * over) / step) + 2;
        var ground = new Vector3[across, along];
        for (int x = 0; x < across; x++)
            for (int z = 0; z < along; z++)
            {
                float px = x * step - over + Any(-0.3f, 0.3f) * step, pz = z * step - over + Any(-0.3f, 0.3f) * step;
                // How much of the house stood around here.
                float stood = 0;
                for (int n = 0; n < 9; n++) stood += HighAt(px + (n % 3 - 1) * step * 1.3f, pz + (n / 3 - 1) * step * 1.3f) > 1.2f ? 1 / 9f : 0;
                ground[x, z] = new Vector3(px, stood <= 0.12f ? -0.5f : hill * Mathf.SmoothStep(0, 1, stood) * Any(0.35f, 1.15f), pz);
            }
        for (int x = 0; x + 1 < across; x++)
            for (int z = 0; z + 1 < along; z++)
            {
                Vector3 a = ground[x, z], b = ground[x + 1, z], c = ground[x + 1, z + 1], d = ground[x, z + 1];
                if (a.Y < 0 && b.Y < 0 && c.Y < 0 && d.Y < 0) continue;
                float luck = _dice.NextSingle();
                Hill(a, b, c, luck);
                Hill(a, c, d, luck);
                float high = (a.Y + b.Y + c.Y + d.Y) / 4;
                if (high < 0.1f) continue;
                Vector3 at = (a + b + c + d) / 4;
                for (int n = 0; n < 2; n++) if (_dice.NextSingle() < 0.62f) Block(at + new Vector3(Any(-0.5f, 0.5f) * step, Any(0, 0.25f), Any(-0.5f, 0.5f) * step), new Vector3(Any(0.35f, 0.95f), Any(0.16f, 0.4f), Any(0.3f, 0.7f)) * step * 0.62f);
                // Bars of the frame, bent by the fall.
                if (_dice.NextSingle() < 0.24f)
                {
                    _stuff = Steel;
                    Vector3 way = new Vector3(Any(-1, 1), Any(0.15f, 1.1f), Any(-1, 1)).Normalized(), knee = at + way * Any(0.8f, 1.7f) * step * 0.7f, tip = knee + (way + new Vector3(Any(-0.8f, 0.8f), Any(-0.9f, 0.1f), Any(-0.8f, 0.8f))).Normalized() * Any(0.5f, 1.2f) * step * 0.7f;
                    float thin = Math.Clamp(step * 0.12f, 0.1f, 0.2f);
                    Beam(at + Vector3.Down * 0.2f, knee, thin, thin);
                    Beam(knee, tip, thin, thin);
                    _stuff = Heap;
                }
            }
        End(Piece.Rubble, 0);
    }

    private float HighAt(float x, float z)
    {
        int gx = (int)MathF.Round(x / _grid), gz = (int)MathF.Round(z / _grid);
        return gx < 0 || gz < 0 || gx >= _wide || gz >= _deep ? 0 : _high[gz * _wide + gx];
    }

    private void Hill(Vector3 a, Vector3 b, Vector3 c, float luck)
    {
        Vector3 up = (c - a).Cross(b - a).Normalized();
        if (up.Y < 0) up = -up;
        float hollow = Math.Min(a.Y, Math.Min(b.Y, c.Y)) / Math.Max(0.4f, Math.Max(a.Y, Math.Max(b.Y, c.Y)));
        Face(a, b, c, up, 0.35f + 0.55f * Math.Clamp(hollow, 0, 1), luck);
    }

    /// <summary>A block that lies askew.</summary>
    private void Block(Vector3 at, Vector3 size)
    {
        var turn = Basis.FromEuler(new Vector3(Any(-0.6f, 0.6f), Any(0, 6.3f), Any(-0.6f, 0.6f)));
        Vector3 x = turn.X * size.X, y = turn.Y * size.Y, z = turn.Z * size.Z;
        float luck = _dice.NextSingle();
        foreach ((Vector3 side, Vector3 one, Vector3 two) in (ReadOnlySpan<(Vector3, Vector3, Vector3)>)[(y, x, z), (x, y, z), (-x, y, z), (z, x, y), (-z, x, y)])
        {
            Vector3 cut = one * Any(0.1f, 0.35f); // no block is quite square
            Vector3 a = at + side - one - two, b = at + side + one - two - cut, c = at + side + one + two, d = at + side - one + two + cut;
            Face(a, b, c, side.Normalized(), 0.6f + 0.4f * Math.Max(0, side.Normalized().Y), luck);
            Face(a, c, d, side.Normalized(), 0.6f + 0.4f * Math.Max(0, side.Normalized().Y), luck);
        }
    }

    // ---- Faces ----

    private void Beam(Vector3 from, Vector3 to, float wide, float high)
    {
        Vector3 way = (to - from).Normalized(), side = way.Cross(Math.Abs(way.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(), up = side.Cross(way);
        (side, up) = (side * wide / 2, up * high / 2);
        float luck = _dice.NextSingle();
        foreach ((Vector3 one, Vector3 two) in (ReadOnlySpan<(Vector3, Vector3)>)[(side, up), (up, -side), (-side, -up), (-up, side)])
        {
            Vector3 a = from + one - two, b = from + one + two, c = to + one + two, d = to + one - two;
            Face(a, b, c, one.Normalized(), 0.85f, luck);
            Face(a, c, d, one.Normalized(), 0.85f, luck);
        }
        Face(to + side + up, to - side + up, to - side - up, way, 0.85f, luck);
        Face(to + side + up, to - side - up, to + side - up, way, 0.85f, luck);
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, float light, float luck)
    {
        if ((c - a).Cross(b - a).Dot(normal) < 0) (b, c) = (c, b);
        foreach (Vector3 at in (ReadOnlySpan<Vector3>)[a, b, c])
        {
            Vector3 point = at + _box.Position;
            (_least, _most) = (_least.Min(point), _most.Max(point));
            Corners.Add(Points.Count);
            Points.Add(point);
            Normals.Add(normal);
            Shade.Add(new Vector2(light, luck));
            Pieces.Add(_piece);
            Pieces.Add(_stuff);
        }
    }

    private void Begin() => (_least, _most) = (Vector3.One * 1e6f, Vector3.One * -1e6f);

    private void End(Piece kind, int group)
    {
        if (_most.X < _least.X) return; // nothing was made
        Cuts.Add(new CutModel.Cut((_least + _most) / 2, (_most - _least) / 2, Vector3.Zero, 0, kind, 0, -1));
        _piece++;
    }
}
