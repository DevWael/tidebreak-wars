using Godot;

namespace TidebreakWars.Game;

/// <summary>How a part of a new building gets to its place: see building.gdshader. The order is that of the shader.</summary>
public enum Rises : byte { Push, Fold, Lift, Grow, Spread, Frame }

/// <summary>
/// A building in the parts that it is put together from. They come from the model itself, so a new model needs no line here: what is joined in the file
/// stays whole when it is small, walls and roofs are cut along straight lines into plates, and what is high and thin pushes up out of the house. NATO folds
/// its walls up and closes the roof over them. The Soviet Union pushes a frame of beams out of the ground, lifts plates and slams them on. Each part knows
/// when it begins and how long it takes, so the graphics card moves them all from one number. Works beside the drawing. See docs/working-buildings.md.
/// </summary>
public sealed partial class RiseModel
{
    /// <summary>A plate that comes to its place: here it sparks and sounds.</summary>
    /// <param name="At">When, from 0 to 1.</param>
    /// <param name="Place">On the model, in m.</param>
    public readonly record struct Beat(float At, Vector3 Place, float Size);

    private const int Finest = 4700; // triangles of the model that is cut
    private static readonly Dictionary<string, CutModel.Raw> Raws = [];
    private static readonly Dictionary<string, Task<RiseModel>> All = []; // kept from match to match, like those of Breakage
    private static readonly TaskFactory Worker = new(new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, 1).ConcurrentScheduler);

    /// <summary>Asks the graphics card for the shape. It holds up the drawing, so it belongs to the time of loading.</summary>
    public static void Read(string name, Mesh[] levels) { if (!All.ContainsKey(name) && !Raws.ContainsKey(name)) Raws[name] = CutModel.Read(levels, Finest); }

    /// <summary>The parts of a model, or nothing as long as somebody still cuts.</summary>
    /// <param name="brick">The way of the Soviet Union.</param>
    public static RiseModel? Of(string name, bool brick, Func<Mesh[]> levels)
    {
        if (!All.TryGetValue(name, out Task<RiseModel>? work))
        {
            Read(name, levels());
            Raws.Remove(name, out CutModel.Raw? raw);
            All[name] = work = Worker.StartNew(() =>
            {
                var parts = new RiseModel(raw!, brick);
                _ = parts.Shape; // 15 to 25 ms of packing for the graphics card: here, or the picture in which the first one of its kind is placed waits for it
                return parts;
            });
        }
        return work.IsCompletedSuccessfully ? work.Result : null;
    }

    /// <summary>A shape that is written down like all of them, and no larger than it has to be: with it the shader is made ready beside the menu, see Ahead.Shaders.cs.</summary>
    public static ArrayMesh Small()
    {
        Vector3[] points = [Vector3.Zero, Vector3.Right * 0.01f, Vector3.Back * 0.01f], up = [Vector3.Up, Vector3.Up, Vector3.Up];
        return new RiseModel(new CutModel.Raw(points, up, [1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1], new Vector2[3], new Vector2[3], [0, 1, 2]), false).Shape;
    }

    public Beat[] Beats { get; private set; } = [];
    public Aabb Box { get; }
    public int Triangles { get; private set; }
    /// <summary>The shape with all parts. CUSTOM0: the joint and when it begins. CUSTOM1: how it moves with a number of its own behind the point, the way it faces, how far, and how long it takes.</summary>
    public ArrayMesh Shape => _shape ??= ToMesh();
    private ArrayMesh? _shape;

    private readonly List<Vector3> _points = [], _normals = [];
    private readonly List<float> _tangents = [], _joint = [], _way = [];
    private readonly List<Vector2> _uv = [], _uv2 = [];

    private readonly record struct Corner(Vector3 At, Vector3 Normal, Vector4 Tangent, Vector2 Uv, Vector2 Uv2)
    {
        public static Corner Between(in Corner a, in Corner b, float part) => new(a.At.Lerp(b.At, part), a.Normal.Lerp(b.Normal, part), a.Tangent.Lerp(b.Tangent, part), a.Uv.Lerp(b.Uv, part), a.Uv2);
    }

    private sealed class Plate
    {
        public Vector3 Least = Vector3.One * 1e6f, Most = Vector3.One * -1e6f, Facing;
        public readonly List<Corner> Corners = [];
        public Rises Kind;
        public Vector3 Joint;
        public float Start, Lasts, Turn, Far;
        public void Take(Corner a, Corner b, Corner c)
        {
            foreach (Corner one in (ReadOnlySpan<Corner>)[a, b, c]) { Corners.Add(one); (Least, Most) = (Least.Min(one.At), Most.Max(one.At)); }
            Facing += (c.At - a.At).Cross(b.At - a.At) / 2;
        }
        public Vector3 Middle => (Least + Most) / 2;
        public Vector3 Size => Most - Least;
    }

    private RiseModel(CutModel.Raw raw, bool brick)
    {
        Corner[] all = [.. Enumerable.Range(0, raw.Points.Length).Select(n => new Corner(raw.Points[n], raw.Normals[n], new Vector4(raw.Tangents[n * 4], raw.Tangents[n * 4 + 1], raw.Tangents[n * 4 + 2], raw.Tangents[n * 4 + 3]), raw.Uv[n], raw.Uv2[n]))];
        Aabb box = new(all[0].At, Vector3.Zero);
        foreach (Corner one in all) box = box.Expand(one.At);
        Box = box;
        float tall = box.Size.Y, wide = Math.Max(box.Size.X, box.Size.Z), side = Math.Clamp(wide / (brick ? 7 : 8), 1.5f, 4.2f), storey = Math.Clamp(tall / (brick ? 3.4f : 4), 1.3f, 3.6f);
        Vector3 middle = box.GetCenter();

        // Which triangles hang together.
        var places = new Dictionary<Vector4I, int>();
        int[] place = [.. all.Select(c => { var at = new Vector4I(Mathf.RoundToInt(c.At.X * 500), Mathf.RoundToInt(c.At.Y * 500), Mathf.RoundToInt(c.At.Z * 500), UnitModels.PartOf(c.Uv2.X)); return places.TryGetValue(at, out int known) ? known : places[at] = places.Count; })];
        int[] root = [.. Enumerable.Range(0, places.Count)];
        int Root(int n) { while (root[n] != n) n = root[n] = root[root[n]]; return n; }
        int[] corners = raw.Corners;
        for (int n = 0; n < corners.Length; n += 3) { root[Root(place[corners[n]])] = Root(place[corners[n + 1]]); root[Root(place[corners[n + 1]])] = Root(place[corners[n + 2]]); }
        var shells = new Dictionary<int, (Vector3 Least, Vector3 Most, int Part)>();
        for (int n = 0; n < corners.Length; n++)
        {
            int shell = Root(place[corners[n]]);
            Vector3 at = all[corners[n]].At;
            shells[shell] = shells.TryGetValue(shell, out var known) ? (known.Least.Min(at), known.Most.Max(at), known.Part) : (at, at, UnitModels.PartOf(all[corners[n]].Uv2.X));
        }

        var plates = new Dictionary<(int Shell, int Face, int A, int B, int C), Plate>();
        Plate At((int, int, int, int, int) key) => plates.TryGetValue(key, out Plate? known) ? known : plates[key] = new Plate();
        for (int n = 0; n < corners.Length; n += 3)
        {
            Corner a = all[corners[n]], b = all[corners[n + 1]], c = all[corners[n + 2]];
            int shell = Root(place[corners[n]]);
            (Vector3 least, Vector3 most, int part) = shells[shell];
            Vector3 size = most - least;
            // What turns is one piece, and so is what is small, thin or lies flat on the ground.
            if (part > 0) { At((-part, 0, 0, 0, 0)).Take(a, b, c); continue; }
            if (IsHigh(size, tall) || IsBase(least, size, box, wide) || Math.Max(size.X, Math.Max(size.Y, size.Z)) < 1.5f * side) { At((shell, 0, 0, 0, 0)).Take(a, b, c); continue; }
            Vector3 face = (c.At - a.At).Cross(b.At - a.At);
            if (face.LengthSquared() < 1e-9f) continue;
            face = face.Normalized();
            if (Math.Abs(face.Y) > 0.72f)
            {
                foreach (List<Corner> strip in Split([a, b, c], new Vector4(1 / side, 0, 0, 0.5f - middle.X / side)))
                    foreach (List<Corner> tile in Split(strip, new Vector4(0, 0, 1 / side, 0.5f - middle.Z / side)))
                    {
                        Vector3 in_ = Middle(tile);
                        Fan(tile, At((shell, face.Y > 0 ? 9 : 10, Mathf.FloorToInt((in_.X - middle.X) / side + 0.5f), Mathf.FloorToInt((in_.Z - middle.Z) / side + 0.5f), Mathf.FloorToInt(in_.Y / 2.2f))));
                    }
                continue;
            }
            // A wall: strips along it, and storeys.
            int sector = Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(face.X, face.Z) / (Mathf.Tau / 8)), 8);
            float heading = sector * Mathf.Tau / 8;
            Vector3 along = new(Mathf.Cos(heading), 0, -Mathf.Sin(heading)), outward = new(Mathf.Sin(heading), 0, Mathf.Cos(heading));
            foreach (List<Corner> strip in Split([a, b, c], new Vector4(along.X / side, 0, along.Z / side, 0.5f - middle.Dot(along) / side)))
                foreach (List<Corner> tile in Split(strip, new Vector4(0, 1 / storey, 0, -box.Position.Y / storey)))
                {
                    Vector3 in_ = Middle(tile);
                    Fan(tile, At((shell, sector, Mathf.FloorToInt((in_ - middle).Dot(along) / side + 0.5f), Mathf.FloorToInt((in_.Y - box.Position.Y) / storey), Mathf.FloorToInt((in_ - middle).Dot(outward) / 1.8f))));
                }
        }

        var beats = new List<Beat>();
        foreach (((int shell, int face, _, int row, _), Plate plate) in plates)
        {
            if (brick) Slam(plate, shell, face, tall, wide, middle); else Unfold(plate, shell, face, row, tall, wide, middle);
        }
        Settle([.. plates.Select(p => (p.Value, p.Key.Shell < 0, p.Key.Face == 9))]);
        foreach (Plate plate in plates.Values)
        {
            Lay(plate);
            if (plate.Kind is Rises.Lift or Rises.Fold && plate.Size.Length() > 1.6f) beats.Add(new Beat(plate.Start + plate.Lasts, plate.Middle, plate.Size.Length()));
        }
        Beats = [.. beats.OrderBy(b => b.At)];
        if (brick) Skeleton(plates.Where(p => p.Key.Shell >= 0 && p.Key.Face != 0).Select(p => p.Value));
        Triangles = _points.Count / 3;
    }

    private static bool IsHigh(Vector3 size, float tall) => size.Y > Math.Max(2.6f, 0.24f * tall) && size.Y > 2.0f * Math.Max(size.X, size.Z);
    private static bool IsBase(Vector3 least, Vector3 size, Aabb box, float wide) => least.Y + size.Y < box.Position.Y + 0.09f * box.Size.Y + 0.5f && Math.Max(size.X, size.Z) > 0.4f * wide;
    private static float Luck(Vector3 at) { float n = Mathf.Sin(at.X * 12.9898f + at.Y * 78.233f + at.Z * 37.719f) * 43758.547f; return n - Mathf.Floor(n); }

    // ---- The two ways ----

    /// <summary>NATO: a packet opens, walls fold up storey by storey, the roof closes over them, then come masts, dishes and small things.</summary>
    private void Unfold(Plate plate, int shell, int face, int row, float tall, float wide, Vector3 middle)
    {
        Vector3 at = plate.Middle, size = plate.Size, away = (at - middle) with { Y = 0 };
        float up = Math.Clamp((plate.Least.Y - Box.Position.Y) / tall, 0, 1), luck = Luck(at), round = Mathf.PosMod(Mathf.Atan2(away.X, away.Z) / Mathf.Tau, 1);
        if (shell < 0) { Set(plate, Rises.Push, 0.66f, 0.24f, new Vector3(at.X, plate.Least.Y, at.Z), 0, plate.Most.Y - Box.Position.Y + 0.5f); return; }
        if (face == 0)
        {
            if (IsBase(plate.Least, size, Box, wide)) { Set(plate, Rises.Spread, 0, 0.20f, middle with { Y = Box.Position.Y }, 0, 0.12f); return; }
            if (IsHigh(size, tall)) { Set(plate, Rises.Push, 0.28f + 0.16f * luck, 0.24f, new Vector3(at.X, plate.Least.Y, at.Z), 0, size.Y + 0.4f); return; }
            Set(plate, Rises.Grow, 0.22f + 0.56f * up + 0.12f * luck, 0.12f, at with { Y = plate.Least.Y }, 0, 0);
            return;
        }
        if (face >= 9)
        {
            // It hangs at its outer edge and closes towards the middle. What lies in the middle comes last.
            Vector3 way = away.Length() < 0.3f ? Vector3.Back : away.Normalized();
            float half = Math.Abs(way.X) * size.X / 2 + Math.Abs(way.Z) * size.Z / 2, inner = 1 - Math.Clamp(away.Length() / (wide * 0.5f), 0, 1);
            Set(plate, Rises.Fold, 0.18f + 0.40f * up + 0.16f * inner + 0.03f * luck, 0.18f, new Vector3(at.X + way.X * half, at.Y, at.Z + way.Z * half), Mathf.Atan2(way.X, way.Z), 0.85f); // not wider, or a roof that is half done is a cloud of plates above the house
            return;
        }
        // One wall after another around the house.
        Set(plate, Rises.Fold, 0.12f + 0.46f * up + 0.07f * round + 0.02f * luck, 0.17f, new Vector3(at.X, plate.Least.Y, at.Z), Mathf.Atan2(plate.Facing.X, plate.Facing.Z), row == 0 ? 1.57f : 2.9f);
    }

    /// <summary>The Soviet Union: the frame stands first, then plates are lifted from the ground and slammed on, from below to above, and chimneys push up through the roof.</summary>
    private void Slam(Plate plate, int shell, int face, float tall, float wide, Vector3 middle)
    {
        Vector3 at = plate.Middle, size = plate.Size, away = (at - middle) with { Y = 0 };
        float up = Math.Clamp((plate.Least.Y - Box.Position.Y) / tall, 0, 1), luck = Luck(at), round = Mathf.PosMod(Mathf.Atan2(away.X, away.Z) / Mathf.Tau, 1);
        if (shell < 0) { Set(plate, Rises.Push, 0.70f, 0.20f, new Vector3(at.X, plate.Least.Y, at.Z), 0, plate.Most.Y - Box.Position.Y + 0.5f); return; }
        if (face == 0)
        {
            if (IsBase(plate.Least, size, Box, wide)) { Set(plate, Rises.Push, 0, 0.12f, new Vector3(at.X, plate.Least.Y, at.Z), 0, size.Y + 0.3f); return; }
            if (IsHigh(size, tall)) { Set(plate, Rises.Push, 0.62f + 0.10f * luck, 0.24f, new Vector3(at.X, plate.Least.Y, at.Z), 0, size.Y + 0.4f); return; }
        }
        Vector3 way = face is > 0 and < 9 || face == 0 && plate.Facing.Length() > 0.3f * size.LengthSquared() ? plate.Facing with { Y = 0 } : away;
        if (way.Length() < 0.05f) way = Vector3.Back;
        bool small = size.Length() < 2.1f;
        // Pipes, lamps and railings are not lifted one by one: they are there when the plates around them are on.
        if (small && face == 0) { Set(plate, Rises.Grow, Math.Min(0.82f, 0.34f + 0.42f * up + 0.08f * luck), 0.10f, at with { Y = plate.Least.Y }, 0, 0); return; }
        Set(plate, Rises.Lift, Math.Min(0.76f, 0.15f + 0.42f * up + (face >= 9 ? 0.05f : 0) + 0.12f * round + 0.05f * luck), small ? 0.11f : 0.17f, at, Mathf.Atan2(way.X, way.Z), at.Y - Box.Position.Y);
    }

    private static void Set(Plate plate, Rises kind, float start, float lasts, Vector3 joint, float turn, float far) =>
        (plate.Kind, plate.Start, plate.Lasts, plate.Joint, plate.Turn, plate.Far) = (kind, start, Math.Min(lasts, 0.94f - start), joint, turn, far);

    /// <summary>The frame of steel that the plates are put on: columns and beams that stay below the roof.</summary>
    private void Skeleton(IEnumerable<Plate> walls)
    {
        var skin = walls.SelectMany(p => Enumerable.Range(0, p.Corners.Count / 3).Select(n => (p.Corners[n * 3].At, p.Corners[n * 3 + 1].At, p.Corners[n * 3 + 2].At))).ToList();
        if (skin.Count == 0) return;
        var frame = new CutFrame(Box, skin, 0, 2600, bare: true);
        for (int n = 0; n < frame.Corners.Count; n += 3)
        {
            var plate = new Plate();
            Corner Of(int c) => new(frame.Points[c], frame.Normals[c], new Vector4(1, 0, 0, 1), frame.Shade[c], Vector2.Zero);
            plate.Take(Of(frame.Corners[n]), Of(frame.Corners[n + 1]), Of(frame.Corners[n + 2]));
            Set(plate, Rises.Frame, 0.02f, 0.24f, Vector3.Zero, 0, Box.Size.Y + 0.5f);
            Lay(plate);
        }
    }

    // ---- Cutting ----

    private static Vector3 Middle(List<Corner> tile) { Vector3 sum = Vector3.Zero; foreach (Corner one in tile) sum += one.At; return sum / tile.Count; }

    private static void Fan(List<Corner> tile, Plate into) { for (int n = 2; n < tile.Count; n++) into.Take(tile[0], tile[n - 1], tile[n]); }

    /// <summary>Cuts a flat piece wherever a number that grows evenly over it passes a whole one.</summary>
    private static List<List<Corner>> Split(List<Corner> tile, Vector4 even)
    {
        float number(Vector3 at) => at.X * even.X + at.Y * even.Y + at.Z * even.Z + even.W;
        float least = float.MaxValue, most = float.MinValue;
        foreach (Corner one in tile) { float at = number(one.At); (least, most) = (Math.Min(least, at), Math.Max(most, at)); }
        int from = Mathf.FloorToInt(least + 0.002f), to = Mathf.CeilToInt(most - 0.002f);
        if (to - from <= 1) return [tile];
        var done = new List<List<Corner>>();
        List<Corner> rest = tile;
        for (int line = from + 1; line < to && rest.Count > 2; line++)
        {
            List<Corner> low = [], high = [];
            for (int n = 0; n < rest.Count; n++)
            {
                Corner a = rest[n], b = rest[(n + 1) % rest.Count];
                float x = number(a.At) - line, y = number(b.At) - line;
                (x <= 0 ? low : high).Add(a);
                if (x <= 0 == y <= 0) continue;
                Corner cut = Corner.Between(a, b, x / (x - y));
                low.Add(cut);
                high.Add(cut);
            }
            if (low.Count > 2) done.Add(low);
            rest = high;
        }
        if (rest.Count > 2) done.Add(rest);
        return done;
    }

    private void Lay(Plate plate)
    {
        float kind = (int)plate.Kind + 0.98f * Luck(plate.Middle);
        foreach (Corner one in plate.Corners)
        {
            _points.Add(one.At);
            _normals.Add(one.Normal.Normalized());
            _tangents.AddRange([one.Tangent.X, one.Tangent.Y, one.Tangent.Z, one.Tangent.W < 0 ? -1 : 1]);
            _uv.Add(one.Uv);
            _uv2.Add(one.Uv2);
            _joint.AddRange([plate.Joint.X, plate.Joint.Y, plate.Joint.Z, plate.Start]);
            _way.AddRange([kind, plate.Turn, plate.Far, plate.Lasts]);
        }
    }

    private ArrayMesh ToMesh()
    {
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        (data[(int)Mesh.ArrayType.Vertex], data[(int)Mesh.ArrayType.Normal], data[(int)Mesh.ArrayType.Tangent]) = (_points.ToArray(), _normals.ToArray(), _tangents.ToArray());
        (data[(int)Mesh.ArrayType.TexUV], data[(int)Mesh.ArrayType.TexUV2], data[(int)Mesh.ArrayType.Custom0], data[(int)Mesh.ArrayType.Custom1]) = (_uv.ToArray(), _uv2.ToArray(), _joint.ToArray(), _way.ToArray());
        var mesh = new ArrayMesh();
        foreach (System.Collections.IList list in (System.Collections.IList[])[_points, _normals, _tangents, _joint, _way, _uv, _uv2]) list.Clear(); // the graphics card has them
        Handed.Surface(mesh, data, (Mesh.ArrayFormat)(((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift)));
        return mesh;
    }
}
