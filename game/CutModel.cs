using Godot;

namespace TidebreakWars.Game;

/// <summary>What a piece of a broken model is. It tells how the piece comes off: see Collapse.</summary>
public enum Piece : byte { Wall, Roof, Tower, Turret, Spinner, Hull, Panel, Mast, Frame, Rubble }

/// <summary>
/// A model that has been cut into the pieces it breaks into. The pieces come from the model itself, so a new model needs no
/// line here: what is joined in the file stays together when it is small, large walls and roofs are cut along ragged lines,
/// and whatever turns is a piece of its own. All pieces lie in one mesh, so a building that falls is one drawing; where each
/// piece is comes from a picture: see Breakage. Works beside the drawing, on another thread.
/// </summary>
public sealed class CutModel
{
    public const int Most = 64; // pieces
    private const int Inside = 9; // of these, at most, are what is inside of a building: see CutFrame

    /// <param name="Middle">Where it is on the whole model.</param>
    /// <param name="Half">Half of its box.</param>
    /// <param name="Out">Where it faces, on average. Short when it is a corner or closed all around.</param>
    /// <param name="Part">The moving part of the model that it belongs to: UV2.x.</param>
    /// <param name="Group">Pieces of one mast or chimney fall together until they hit something. -1 for the others.</param>
    public sealed record Cut(Vector3 Middle, Vector3 Half, Vector3 Out, float Area, Piece Kind, int Part, int Group);

    /// <summary>What the mesh is made of. It is read on the thread of the drawing.</summary>
    public sealed record Raw(Vector3[] Points, Vector3[] Normals, float[] Tangents, Vector2[] Uv, Vector2[] Uv2, int[] Corners);

    /// <summary>How something is cut.</summary>
    /// <param name="Edge">No triangle is longer than this, in m, so that a cut can go through it.</param>
    /// <param name="Seeds">Into how many pieces the large parts are cut at most.</param>
    /// <param name="Thick">How thick a broken wall looks, in m.</param>
    /// <param name="Whole">The body stays in one piece, and only what is on it comes off: a vehicle.</param>
    /// <param name="Along">The body breaks across its length: a ship or an aircraft. How many pieces that makes.</param>
    /// <param name="Flies">An aircraft: there are no columns and floors in it, and no heap of stones comes out of it.</param>
    public readonly record struct Manner(float Edge, int Seeds, float Thick, bool Whole = false, int Along = 0, bool Flies = false);

    /// <summary>Places all over the walls and roofs, and where they look: for the marks of shots.</summary>
    public (Vector3 At, Vector3 Looks)[] Skin { get; private set; } = [];
    public Cut[] Pieces { get; private set; } = [];
    /// <summary>How high it is at each place, for what burns on it. Hull and Turret: of one that is whole, without what spins and without masts.</summary>
    public Hull Seen { get; }
    public Hull.Top? Hull { get; }
    public Hull.Top? Turret { get; }
    public Aabb Box { get; private set; }
    private Vector3[] _points = [], _normals = [];
    private float[] _tangents = [], _piece = [];
    private Vector2[] _uv = [], _uv2 = [];
    private int[] _corners = [];

    /// <summary>The finest level that is not too much for something that is drawn once more in its shadow.</summary>
    public static Raw Read(Mesh[] levels, int most)
    {
        Mesh fit = levels.Take(4).FirstOrDefault(l => ((ArrayMesh)l).SurfaceGetArrayIndexLen(0) / 3 <= most) ?? levels[3];
        Godot.Collections.Array data = ((ArrayMesh)fit).SurfaceGetArrays(0);
        Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Vector2[] Two(Mesh.ArrayType kind) => data[(int)kind].VariantType == Variant.Type.Nil || data[(int)kind].AsVector2Array() is { Length: 0 } ? new Vector2[points.Length] : data[(int)kind].AsVector2Array();
        float[] tangents = data[(int)Mesh.ArrayType.Tangent].VariantType == Variant.Type.Nil ? [] : data[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
        if (tangents.Length == 0) { tangents = new float[points.Length * 4]; for (int n = 0; n < points.Length; n++) (tangents[n * 4], tangents[n * 4 + 3]) = (1, 1); }
        return new Raw(points, data[(int)Mesh.ArrayType.Normal].AsVector3Array(), tangents, Two(Mesh.ArrayType.TexUV), Two(Mesh.ArrayType.TexUV2), data[(int)Mesh.ArrayType.Index].AsInt32Array());
    }

    /// <summary>The mesh with all pieces. CUSTOM0.x is the number of the piece, and CUSTOM0.y is 1 where it is torn.</summary>
    public ArrayMesh Shape => _shape ??= ToMesh();
    private ArrayMesh? _shape;

    private ArrayMesh ToMesh()
    {
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        (data[(int)Mesh.ArrayType.Vertex], data[(int)Mesh.ArrayType.Normal], data[(int)Mesh.ArrayType.Tangent]) = (_points, _normals, _tangents);
        (data[(int)Mesh.ArrayType.TexUV], data[(int)Mesh.ArrayType.TexUV2], data[(int)Mesh.ArrayType.Custom0], data[(int)Mesh.ArrayType.Index]) = (_uv, _uv2, _piece, _corners);
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        return mesh;
    }

    public int Triangles => _corners.Length / 3;

    /// <summary>For tests: every triangle and the piece that it belongs to.</summary>
    internal IEnumerable<(Vector3 A, Vector3 B, Vector3 C, int Piece)> Faces => Enumerable.Range(0, Triangles).Select(n => (_points[_corners[n * 3]], _points[_corners[n * 3 + 1]], _points[_corners[n * 3 + 2]], (int)_piece[_corners[n * 3] * 2]));

    public CutModel(Raw raw, Manner manner)
    {
        var points = new List<Vector3>(raw.Points);
        var normals = new List<Vector3>(raw.Normals);
        var tangents = new List<float>(raw.Tangents);
        var uv = new List<Vector2>(raw.Uv);
        var uv2 = new List<Vector2>(raw.Uv2);
        var triangles = new List<(int A, int B, int C, int Shell)>();

        // Which triangles hang together: those that share a place and belong to the same moving part.
        var places = new Dictionary<Vector4I, int>();
        int Weld(int n) { var at = new Vector4I(Mathf.RoundToInt(points[n].X * 500), Mathf.RoundToInt(points[n].Y * 500), Mathf.RoundToInt(points[n].Z * 500), PartOf(n)); return places.TryGetValue(at, out int known) ? known : places[at] = places.Count; }
        int PartOf(int n) => UnitModels.PartOf(uv2[n].X);
        int[] place = [.. Enumerable.Range(0, points.Count).Select(Weld)];
        int[] root = [.. Enumerable.Range(0, places.Count)];
        int Root(int n) { while (root[n] != n) n = root[n] = root[root[n]]; return n; }
        for (int n = 0; n < raw.Corners.Length; n += 3) { root[Root(place[raw.Corners[n]])] = Root(place[raw.Corners[n + 1]]); root[Root(place[raw.Corners[n + 1]])] = Root(place[raw.Corners[n + 2]]); }
        for (int n = 0; n < raw.Corners.Length; n += 3) triangles.Add((raw.Corners[n], raw.Corners[n + 1], raw.Corners[n + 2], Root(place[raw.Corners[n]])));

        Aabb box = new(points[0], Vector3.Zero);
        foreach (Vector3 p in points) box = box.Expand(p);
        Box = box;

        var shells = new Dictionary<int, (Vector3 Least, Vector3 Most, int Part, float Area)>();
        foreach ((int a, int b, int c, int shell) in triangles)
        {
            (Vector3 least, Vector3 most, int part, float area) = shells.TryGetValue(shell, out var known) ? known : (points[a], points[a], PartOf(a), 0);
            foreach (int n in (ReadOnlySpan<int>)[a, b, c]) (least, most) = (least.Min(points[n]), most.Max(points[n]));
            shells[shell] = (least, most, part, area + (points[b] - points[a]).Cross(points[c] - points[a]).Length() / 2);
        }

        // What a shell becomes: a piece of its own (0 and up), or it is cut together with the rest (-1).
        var own = new Dictionary<int, int>();
        var kinds = new List<(Piece Kind, int Part, int Group)>();
        int groups = 0;
        int Piece_(Piece kind, int part, int group) { kinds.Add((kind, part, group)); return kinds.Count - 1; }
        float tall = box.Size.Y, wide = Math.Max(box.Size.X, box.Size.Z);
        // Whatever turns or slides is a piece for each part. The turret takes its barrel along.
        foreach (int part in shells.Values.Select(s => s.Part).Where(p => p > 0).Distinct().Order().ToArray())
        {
            // A crane on legs stands on the ground: it falls over like a mast.
            var all = shells.Values.Where(s => s.Part == part).ToArray();
            float foot = all.Min(s => s.Least.Y), top = all.Max(s => s.Most.Y), broad = Math.Max(all.Max(s => s.Most.X) - all.Min(s => s.Least.X), all.Max(s => s.Most.Z) - all.Min(s => s.Least.Z));
            bool crane = part == 1 && !manner.Whole && manner.Along == 0 && foot < box.Position.Y + 0.3f * tall && top > box.Position.Y + 0.75f * tall && top - foot > 6 && broad > 9;
            int its = crane ? Piece_(Piece.Tower, part, groups++) : part == 2 && kinds.FindIndex(k => k.Part == 1) is >= 0 and var turret ? turret : Piece_(part is 1 or 2 ? Piece.Turret : Piece.Spinner, part == 2 ? 1 : part, -1);
            foreach ((int shell, var s) in shells) if (s.Part == part) own[shell] = its;
        }
        // Masts, chimneys and cranes: high and thin. They are cut across, and fall together until they hit the ground.
        var masts = new Dictionary<int, (int First, int Count, float Low, float High)>();
        if (!manner.Whole)
            foreach ((int shell, var s) in shells.Where(s => s.Value.Part == 0).OrderByDescending(s => s.Value.Most.Y - s.Value.Least.Y).Take(40))
            {
                Vector3 size = s.Most - s.Least;
                if (size.Y < Math.Max(3.2f, 0.30f * tall) || size.Y < 2.3f * Math.Max(size.X, size.Z) || kinds.Count > 14) continue;
                // One that stands inside of another one, such as the pipe in a chimney, belongs to it.
                Vector3 middle = (s.Least + s.Most) / 2;
                int beside = masts.Keys.FirstOrDefault(m => shells[m] is var o && middle.X > o.Least.X - 0.8f && middle.X < o.Most.X + 0.8f && middle.Z > o.Least.Z - 0.8f && middle.Z < o.Most.Z + 0.8f, -1);
                if (beside >= 0) { masts[shell] = masts[beside]; continue; }
                int count = Math.Clamp((int)(size.Y / 4), 1, 3), first = kinds.Count;
                for (int n = 0; n < count; n++) Piece_(manner.Along > 0 ? Piece.Mast : Piece.Tower, 0, groups);
                groups++;
                masts[shell] = (first, count, s.Least.Y, s.Most.Y);
            }
        // Small things on a body: hatches, boxes, wheels, lamps.
        int body = -1;
        if (manner.Whole || manner.Along > 0)
        {
            if (manner.Whole) body = Piece_(Piece.Hull, 0, -1);
            float least = 0.028f * wide, most = manner.Whole ? 0.36f * wide : 0.20f * wide;
            foreach ((int shell, var s) in shells.Where(s => s.Value.Part == 0 && !masts.ContainsKey(s.Key)).OrderByDescending(s => s.Value.Area))
            {
                Vector3 size = s.Most - s.Least;
                float longest = Math.Max(size.X, Math.Max(size.Y, size.Z));
                if (longest > least && longest < most && s.Area > 0.0012f * wide * wide && kinds.Count < (manner.Whole ? 15 : 22)) own[shell] = Piece_(Piece.Panel, 0, -1);
                else if (manner.Whole) own[shell] = body;
            }
        }

        // The rest is cut. First the long triangles are halved until a ragged line can run between them.
        for (int n = 0; n < triangles.Count && triangles.Count < 9000; n++)
        {
            (int a, int b, int c, int shell) = triangles[n];
            if (own.ContainsKey(shell)) continue;
            float ab = points[a].DistanceSquaredTo(points[b]), bc = points[b].DistanceSquaredTo(points[c]), ca = points[c].DistanceSquaredTo(points[a]), longest = Math.Max(ab, Math.Max(bc, ca));
            if (longest <= manner.Edge * manner.Edge) continue;
            if (longest == bc) (a, b, c) = (b, c, a); else if (longest == ca) (a, b, c) = (c, a, b);
            int middle = points.Count;
            points.Add((points[a] + points[b]) / 2);
            normals.Add((normals[a] + normals[b]).Normalized());
            uv.Add((uv[a] + uv[b]) / 2);
            uv2.Add(uv2[a]);
            for (int t = 0; t < 4; t++) tangents.Add(t == 3 ? tangents[a * 4 + 3] : (tangents[a * 4 + t] + tangents[b * 4 + t]) / 2);
            triangles[n--] = (a, middle, c, shell);
            triangles.Add((middle, b, c, shell));
        }

        Vector3 MiddleOf((int A, int B, int C, int Shell) t) => (points[t.A] + points[t.B] + points[t.C]) / 3;
        Vector3 FacingOf((int A, int B, int C, int Shell) t) => (points[t.C] - points[t.A]).Cross(points[t.B] - points[t.A]) / 2; // as long as its area
        var piece = new int[triangles.Count];
        Array.Fill(piece, -1);
        for (int n = 0; n < piece.Length; n++)
        {
            if (own.TryGetValue(triangles[n].Shell, out int is_)) piece[n] = is_;
            else if (masts.TryGetValue(triangles[n].Shell, out var mast)) piece[n] = mast.First + Math.Clamp((int)((MiddleOf(triangles[n]).Y - mast.Low) / Math.Max(0.1f, mast.High - mast.Low) * mast.Count + 0.25f * (Luck(MiddleOf(triangles[n])) - 0.5f)), 0, mast.Count - 1);
        }
        int[] loose = [.. Enumerable.Range(0, piece.Length).Where(n => piece[n] < 0)];
        if (manner.Along > 0)
        {
            int first = kinds.Count;
            for (int n = 0; n < manner.Along; n++) Piece_(Piece.Hull, 0, -1);
            foreach (int n in loose)
            {
                Vector3 at = MiddleOf(triangles[n]);
                float along = (at.Z - box.Position.Z) / box.Size.Z + 0.05f * (Luck(at) - 0.5f) + 0.035f * Mathf.Sin(at.Y * 1.7f + at.X);
                piece[n] = first + Math.Clamp((int)(along * manner.Along), 0, manner.Along - 1);
            }
        }
        else if (loose.Length > 0)
        {
            // Seeds as far apart as possible, and every triangle goes to the nearest one, with some luck at the border.
            Vector3[] spots = [.. loose.Select(n => MiddleOf(triangles[n]))];
            float area = loose.Sum(n => FacingOf(triangles[n]).Length());
            int count = Math.Clamp((int)(area / 11), 6, Math.Min(manner.Seeds, Most - Inside - kinds.Count)), first = kinds.Count;
            var seeds = new List<Vector3> { spots.MinBy(s => s.Y * 2 + s.X + s.Z) };
            float[] far = [.. spots.Select(s => Far(s, seeds[0]))];
            while (seeds.Count < count)
            {
                int next = Array.IndexOf(far, far.Max());
                seeds.Add(spots[next]);
                for (int n = 0; n < far.Length; n++) far[n] = Math.Min(far[n], Far(spots[n], spots[next]));
            }
            for (int n = 0; n < count; n++) Piece_(Piece.Wall, 0, -1);
            // A small thing stays whole.
            var small = shells.Where(s => (s.Value.Most - s.Value.Least).Length() < 3).ToDictionary(s => s.Key, s => (s.Value.Least + s.Value.Most) / 2);
            for (int n = 0; n < loose.Length; n++)
            {
                bool whole = small.TryGetValue(triangles[loose[n]].Shell, out Vector3 at);
                if (!whole) at = spots[n];
                float best = float.MaxValue;
                for (int s = 0; s < count; s++)
                {
                    float away = Far(at, seeds[s]) * (whole ? 1 : 0.94f + 0.12f * Luck(at * 1.3f + seeds[s]));
                    if (away < best) (best, piece[loose[n]]) = (away, first + s);
                }
            }
        }

        // Numbers without gaps, and what each piece is.
        int[] used = [.. piece.Distinct().Order()];
        var number = used.Select((old, now) => (old, now)).ToDictionary(p => p.old, p => p.now);
        Pieces = new Cut[used.Length];
        var least_ = new Vector3[used.Length];
        var most_ = new Vector3[used.Length];
        var facing = new Vector3[used.Length];
        var size_ = new float[used.Length];
        Array.Fill(least_, Vector3.One * 1e6f);
        Array.Fill(most_, Vector3.One * -1e6f);
        for (int n = 0; n < piece.Length; n++)
        {
            int p = piece[n] = number[piece[n]];
            foreach (int corner in (ReadOnlySpan<int>)[triangles[n].A, triangles[n].B, triangles[n].C]) (least_[p], most_[p]) = (least_[p].Min(points[corner]), most_[p].Max(points[corner]));
            Vector3 way = FacingOf(triangles[n]);
            facing[p] += way;
            size_[p] += way.Length();
        }
        for (int p = 0; p < used.Length; p++)
        {
            (Piece kind, int part, int group) = kinds[used[p]];
            Vector3 middle = (least_[p] + most_[p]) / 2, looks = facing[p] / Math.Max(size_[p], 0.001f);
            if (kind == Piece.Wall && looks.Y > 0.45f && middle.Y > box.Position.Y + 0.3f * tall) kind = Piece.Roof;
            Pieces[p] = new Cut(middle, ((most_[p] - least_[p]) / 2).Max(Vector3.One * 0.12f), looks, size_[p], kind, part, group);
        }

        Lay(points, normals, tangents, uv, uv2, triangles, piece, manner.Thick);
        if (manner.Whole || manner.Along > 0 || manner.Flies) { (Seen, Hull, Turret) = Look(points, [.. triangles.Select((t, n) => (t.A, t.B, t.C, piece[n]))]); return; }
        int[] outer = [.. Enumerable.Range(0, piece.Length).Where(n => Pieces[piece[n]].Kind is Piece.Wall or Piece.Roof or Piece.Tower or Piece.Turret && FacingOf(triangles[n]).Length() > 0.05f && MiddleOf(triangles[n]).Y > box.Position.Y + 0.8f)];
        int each = outer.Length / 400 + 1;
        Skin = [.. outer.Where((_, n) => n % each == 0).Select(n => (MiddleOf(triangles[n]), FacingOf(triangles[n]).Normalized()))];
        var frame = new CutFrame(box, [.. Enumerable.Range(0, piece.Length).Where(n => Pieces[piece[n]].Kind is Piece.Wall or Piece.Roof).Select(n => (points[triangles[n].A], points[triangles[n].B], points[triangles[n].C]))], Pieces.Length, Math.Max(1500, 15_500 - _corners.Length / 3));
        Pieces = [.. Pieces, .. frame.Cuts];
        int from = _points.Length;
        (_points, _normals, _uv, _uv2, _piece) = ([.. _points, .. frame.Points], [.. _normals, .. frame.Normals], [.. _uv, .. frame.Shade], [.. _uv2, .. new Vector2[frame.Points.Count]], [.. _piece, .. frame.Pieces]);
        _corners = [.. _corners, .. frame.Corners.Select(c => c + from)];
        var flat = new float[frame.Points.Count * 4];
        for (int n = 0; n < frame.Points.Count; n++) (flat[n * 4], flat[n * 4 + 3]) = (1, 1);
        _tangents = [.. _tangents, .. flat];

        int first_ = points.Count;
        (Seen, Hull, Turret) = Look([.. points, .. frame.Points], [.. triangles.Select((t, n) => (t.A, t.B, t.C, piece[n])), .. Enumerable.Range(0, frame.Corners.Count / 3).Select(n => (first_ + frame.Corners[n * 3], first_ + frame.Corners[n * 3 + 1], first_ + frame.Corners[n * 3 + 2], (int)frame.Pieces[frame.Corners[n * 3] * 2]))]);

        static float Far(Vector3 a, Vector3 b) { Vector3 d = a - b; return Mathf.Sqrt(d.X * d.X + 3.2f * d.Y * d.Y + d.Z * d.Z); }
    }

    private (Hull, Hull.Top?, Hull.Top?) Look(IReadOnlyList<Vector3> points, (int, int, int, int)[] triangles)
    {
        var seen = new Hull(Box, points, triangles);
        return (seen, seen.Of(p => Pieces[p].Part == 0 && Pieces[p].Kind is not (Piece.Mast or Piece.Tower or Piece.Spinner or Piece.Rubble or Piece.Frame)) ?? seen.Of(p => Pieces[p].Kind != Piece.Spinner) ?? seen.Of(_ => true),
            Pieces.Any(p => p.Kind == Piece.Turret) ? seen.Of(p => Pieces[p].Kind == Piece.Turret) : null);
    }

    private static float Luck(Vector3 at) { float n = Mathf.Sin(at.X * 12.9898f + at.Y * 78.233f + at.Z * 37.719f) * 43758.547f; return n - Mathf.Floor(n); }

    /// <summary>Puts the pieces into lists for the graphics card. Where one was torn off it gets an edge as thick as the wall.</summary>
    private void Lay(List<Vector3> points, List<Vector3> normals, List<float> tangents, List<Vector2> uv, List<Vector2> uv2, List<(int A, int B, int C, int Shell)> triangles, int[] piece, float thick)
    {
        var outPoints = new List<Vector3>();
        var outNormals = new List<Vector3>();
        var outTangents = new List<float>();
        var outUv = new List<Vector2>();
        var outUv2 = new List<Vector2>();
        var outPiece = new List<float>();
        var corners = new List<int>();
        var known = new Dictionary<(int, int), int>();
        var welded = new Dictionary<Vector3I, int>();
        int[] spot = [.. points.Select(p => { var at = (Vector3I)(p * 500).Round(); return welded.TryGetValue(at, out int n) ? n : welded[at] = welded.Count; })];
        int Corner(int n, int p)
        {
            if (known.TryGetValue((n, p), out int at)) return at;
            return known[(n, p)] = Put(points[n], normals[n], n, p, 0);
        }
        int Put(Vector3 point, Vector3 normal, int like, int p, float torn)
        {
            outPoints.Add(point);
            outNormals.Add(normal);
            for (int t = 0; t < 4; t++) outTangents.Add(tangents[like * 4 + t]);
            outUv.Add(uv[like]);
            outUv2.Add(uv2[like]);
            outPiece.Add(p);
            outPiece.Add(torn);
            return outPoints.Count - 1;
        }

        // An edge between two pieces is torn.
        var sides = new Dictionary<(int, int), (int Piece, bool Torn)>();
        for (int n = 0; n < triangles.Count; n++)
            foreach ((int a, int b) in (ReadOnlySpan<(int, int)>)[(triangles[n].A, triangles[n].B), (triangles[n].B, triangles[n].C), (triangles[n].C, triangles[n].A)])
            {
                var key = (Math.Min(spot[a], spot[b]), Math.Max(spot[a], spot[b]));
                sides[key] = sides.TryGetValue(key, out var side) ? (side.Piece, side.Torn || side.Piece != piece[n]) : (piece[n], false);
            }
        for (int n = 0; n < triangles.Count; n++)
        {
            (int a, int b, int c, _) = triangles[n];
            int p = piece[n];
            corners.AddRange([Corner(a, p), Corner(b, p), Corner(c, p)]);
            Vector3 face = (points[c] - points[a]).Cross(points[b] - points[a]).Normalized();
            foreach ((int from, int to) in (ReadOnlySpan<(int, int)>)[(a, b), (b, c), (c, a)])
            {
                if (!sides[(Math.Min(spot[from], spot[to]), Math.Max(spot[from], spot[to]))].Torn || corners.Count > 39_000) continue;
                Vector3 inward = -face * thick * (0.7f + 0.6f * Luck(points[from])), way = (points[to] - points[from]).Cross(face).Normalized();
                int one = Put(points[from], way, from, p, 1), two = Put(points[to], way, to, p, 1), three = Put(points[to] + inward, way, to, p, 1), four = Put(points[from] + inward, way, from, p, 1);
                corners.AddRange([one, two, three, one, three, four]);
            }
        }
        (_points, _normals, _tangents, _uv, _uv2, _piece, _corners) = ([.. outPoints], [.. outNormals], [.. outTangents], [.. outUv], [.. outUv2], [.. outPiece], [.. corners]);
    }
}
