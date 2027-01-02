using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Where every plant of a map stands and which one it is, put together for the graphics card. It follows from the map alone and
/// needs no graphics card, so it is worked out beside the menu, once for all matches on this ground: see Landscape.Prepare.
/// </summary>
public sealed class Planting
{
    public const int Piece = 128; // m; plants of one piece of the world are drawn together
    public const float MiddleHigh = 10; // m, of every piece. The shader finds the middle by itself from where a plant stands, so no drawing needs a value of its own
    public const int SmallPiece = 240; // the same for small ones, which are far apart and have few triangles
    private const int Few = 12;
    private const int Numbers = 20; // of one plant in the list: its place, a colour that is always white, and its tone. The simple renderer mixes them up without the colour
    private const int Crowded = 950; // trees in three by three pieces: from there on the coarsest shape comes sooner

    /// <summary>Plants of one shape in one piece of the world.</summary>
    /// <param name="Small">Too small for more than its simplest level.</param>
    /// <param name="Middle">The middle of its piece and of its box, from which the distance to the camera is measured.</param>
    /// <param name="Reach">Half of the box.</param>
    /// <param name="List">What the graphics card gets.</param>
    public sealed record Group(string Kind, int Shape, bool Small, Vector3 Middle, Vector3 Reach, Plant[] Plants, float[] List);
    /// <param name="Shade">How bright.</param>
    /// <param name="Warm">0 a cool green, 1 a warm one.</param>
    public readonly record struct Plant(Transform3D Where, float Shade, float Warm);

    public readonly Group[] Groups;
    /// <summary>From how far away on the coarsest shape is drawn, in m. A thick wood changes sooner.</summary>
    public readonly float LastTurn;

    private static readonly object _door = new();
    private static (Landscape Land, Planting Planting)? _last;

    /// <summary>The plants of a ground. Only those of the last one are kept, like the ground itself.</summary>
    public static Planting Of(Landscape land)
    {
        lock (_door)
        {
            if (_last is { } last && last.Land == land) return last.Planting;
            var planting = new Planting(land);
            _last = (land, planting);
            return planting;
        }
    }

    private readonly Landscape _land;
    private readonly Dictionary<(string Kind, int Shape, bool Small, int X, int Z), List<int>> _found = []; // numbers in _all
    private readonly List<Plant> _all;

    private Planting(Landscape land)
    {
        _land = land;
        _all = new(land.Things.Length + 4000);
        Undergrowth.MakeReady();
        // Reading the files takes longest, so several are read at a time.
        Parallel.ForEach([.. Flora.KindsOf(land), .. Undergrowth.Kinds, "branch"], kind => PlantShapes.Of(kind));
        if (OS.GetCmdlineUserArgs().Contains("--nursery")) PlantNursery();
        else
        {
            // Beyond the edge, where nobody drives, a village has its clearing, or one would never see it in the wood.
            HashSet<Landscape.Thing> cleared = Cleared(land);
            foreach (Landscape.Thing thing in land.Things) if (!cleared.Contains(thing)) Grow(thing);
            foreach (Landscape.Thing thing in land.Worked.Trees) Grow(thing);
            WashAshore();
        }
        Join();
        LastTurn = Fullest() > Crowded ? 212 : 300;
        var dice = new Random(1961);
        Groups = [.. _found.OrderBy(g => g.Key).Select(g => Gather(g.Key.Kind, g.Key.Shape, g.Key.Small, g.Value, new Vector3(g.Key.X + 0.5f, 0, g.Key.Z + 0.5f) * (g.Key.Small ? SmallPiece : Piece) + Vector3.Up * MiddleHigh, dice))];
        _found.Clear();
        _all = null!;
        if (OS.GetCmdlineUserArgs().Contains("--times")) foreach (var kind in Groups.GroupBy(g => (g.Kind, g.Small))) GD.Print($"{kind.Key.Kind}{(kind.Key.Small ? ", small" : "")}: {kind.Sum(g => g.Plants.Length)} in {kind.Count()} drawings");
    }

/// <summary>The plants that make room for a village beyond the edge of the map. Inside of it none does, because units hide where the map has a wood.</summary>
    internal static HashSet<Landscape.Thing> Cleared(Landscape land)
    {
        bool Outside(Vector2 at) => at.X < 0 || at.Y < 0 || at.X > land.MapWide || at.Y > land.MapHigh;
        Vector2[] homes = [.. land.Worked.Homes.Select(h => h.Place).Where(Outside)];
        return homes.Length == 0 ? [] : [.. land.Things.Where(t => Flora.IsPlant(t.Name) && Outside(new Vector2(t.X, t.Z)) && homes.Any(h => (h - new Vector2(t.X, t.Z)).LengthSquared() < 15 * 15))];
    }

    private void Add(string kind, int shape, bool small, Transform3D where, float shade, float warm)
    {
        int piece = small ? SmallPiece : Piece;
        var key = (kind, shape, small, Mathf.FloorToInt(where.Origin.X / piece), Mathf.FloorToInt(where.Origin.Z / piece));
        if (!_found.TryGetValue(key, out var list)) _found[key] = list = new(32);
        list.Add(_all.Count);
        _all.Add(new Plant(where, shade, warm));
    }

    private void Grow(in Landscape.Thing thing)
    {
        if (Flora.Of(_land.Id, thing) is not (string kind, float size)) return;
        float x = thing.X, z = thing.Z;
        // No two are alike: each is a little wider or higher, leans its own way and has a tone of its own.
        float wide = 0.90f + 0.20f * Flora.Luck(x, z, 2), high = 0.88f + 0.26f * Flora.Luck(x, z, 3), lean = 0.07f * Flora.Luck(x, z, 4), side = Mathf.Tau * Flora.Luck(x, z, 5);
        Basis basis = new Basis(new Vector3(Mathf.Cos(side), 0, Mathf.Sin(side)), lean) * new Basis(Vector3.Up, thing.Turn) * Basis.FromScale(new Vector3(wide, high, wide) * size);
        float warm = Mathf.Clamp(0.5f + 0.42f * Landscape.Noise(x, z, 57, 9) + 0.5f * (Flora.Luck(x, z, 6) - 0.5f), 0, 1);
        Add(kind, Flora.Shape(x, z, PlantShapes.Of(kind).Count), IsSmall(thing), new Transform3D(basis, new Vector3(x, _land.HeightAt(x, z) - thing.Sink, z)), 0.84f + 0.30f * Flora.Luck(x, z, 7), warm);
    }

    public static bool IsSmall(in Landscape.Thing thing) => thing.Size < 0.45f || thing.Sink == LandPlan.Bush;

    /// <summary>Driftwood and seaweed along the line that the highest water reaches.</summary>
    private void WashAshore()
    {
        const int step = 9;
        for (int row = -4; row < _land.MapHigh / step + 4; row++)
            for (int column = -4; column < _land.MapWide / step + 4; column++)
            {
                float x = (column + Flora.Luck(column, row, 21)) * step, z = (row + Flora.Luck(column, row, 22)) * step, above = _land.HeightAt(x, z) - Landscape.FloodLine;
                if (above is < -0.55f or > 0.25f) continue;
                float luck = Flora.Luck(x, z, 23);
                string? kind = luck < 0.055f && above > -0.25f ? "drift" : luck < 0.42f ? "kelp" : null;
                // The sea leaves things in heaps: here much, there nothing.
                if (kind == null || Landscape.Noise(x, z, 70, 31) < -0.05f) continue;
                Vector3 up = _land.NormalAt(x, z, 3);
                if (up.Y < 0.965f) continue;
                // They lie along the shore.
                float turn = Mathf.Atan2(up.X, up.Z) + 0.9f * (Flora.Luck(x, z, 25) - 0.5f);
                Basis basis = new Basis(new Quaternion(Vector3.Up, up)) * new Basis(Vector3.Up, turn) * Basis.FromScale(Vector3.One * (0.7f + 0.6f * Flora.Luck(x, z, 24)));
                Add(kind, (int)(Flora.Luck(x, z, 26) * 1.999f), true, new Transform3D(basis, new Vector3(x, above + Landscape.FloodLine, z)), 0.85f + 0.3f * luck, 0.5f);
            }
    }

    /// <summary>Development only, with --nursery: every kind in all its shapes, in rows from the corner of the map.</summary>
    private void PlantNursery()
    {
        string[] kinds = [.. DirAccess.GetFilesAt("res://assets/nature").Where(f => f.EndsWith(".plant")).Select(f => f[..^6]).Order()];
        for (int n = 0; n < kinds.Length; n++)
            for (int shape = 0; shape < PlantShapes.Of(kinds[n]).Count; shape++)
            {
                float x = 200 + n % 8 * 28 + shape * 8.5f, z = 200 + n / 8 * 20;
                Add(kinds[n], shape, false, new Transform3D(Basis.Identity, new Vector3(x, _land.HeightAt(x, z), z)), 1, 0.5f);
            }
        GD.Print(string.Join(' ', kinds));
    }

    /// <summary>A drawing for two or three plants is not worth it: where few of a shape stand, they take the shape that most of their kind have there.</summary>
    private void Join()
    {
        foreach (var kind in _found.GroupBy(g => (g.Key.Kind, g.Key.Small, g.Key.X, g.Key.Z)).Where(g => g.Count() > 1).ToArray())
        {
            var shapes = kind.OrderByDescending(g => g.Value.Count).ThenBy(g => g.Key.Shape).ToArray();
            foreach (var few in shapes[1..].Where(g => g.Value.Count < Few)) { shapes[0].Value.AddRange(few.Value); _found.Remove(few.Key); }
        }
    }

    /// <summary>The most trees in three by three pieces of the map.</summary>
    private int Fullest()
    {
        var all = _found.Where(g => !g.Key.Small && !Flora.IsLow(g.Key.Kind)).GroupBy(g => (g.Key.X, g.Key.Z)).ToDictionary(g => g.Key, g => g.Sum(p => p.Value.Count));
        return all.Count == 0 ? 0 : all.Keys.Max(k => Enumerable.Range(0, 9).Sum(n => all.GetValueOrDefault((k.X + n % 3 - 1, k.Z + n / 3 - 1))));
    }

    private Group Gather(string kind, int shape, bool small, List<int> plants, Vector3 middle, Random dice)
    {
        // In any order, so that leaving out the last ones thins the whole piece evenly.
        var all = new Plant[plants.Count];
        for (int n = 0; n < all.Length; n++) all[n] = _all[plants[n]];
        dice.Shuffle(all);
        Vector3 reach = Vector3.Zero;
        float high = PlantShapes.Of(kind).High;
        var list = new float[all.Length * Numbers];
        for (int n = 0; n < all.Length; n++)
        {
            (Transform3D where, float shade, float warm) = all[n];
            Vector3 at = where.Origin - middle;
            reach = reach.Max(at.Abs() + Vector3.One * high * where.Basis.Y.Length() * 1.6f);
            Basis b = where.Basis;
            ReadOnlySpan<float> row = [b.X.X, b.Y.X, b.Z.X, at.X, b.X.Y, b.Y.Y, b.Z.Y, at.Y, b.X.Z, b.Y.Z, b.Z.Z, at.Z, 1, 1, 1, 1, shade, 0, warm, 0];
            row.CopyTo(list.AsSpan(n * Numbers));
        }
        return new Group(kind, shape, small, middle, reach, all, list);
    }
}
