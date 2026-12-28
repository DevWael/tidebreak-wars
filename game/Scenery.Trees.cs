using Godot;

namespace TidebreakWars.Game;

// Trees that a blast throws down. Each tree is one of many in a drawing for each level of detail, so a table says where it
// is in all of them. Only those that move just now are touched. A loaded match has all its trees again, as it has no tracks.
public partial class Scenery
{
    private const int Grove = 16; // m; the table is made of squares of this size
    private static readonly int[] MostMoving = [50, 110, 180], MostFlames = [4, 8, 14]; // by the Effects setting
    private const int MostTorches = 40;

    private sealed class Tree
    {
        public required Transform3D Where;
        public required float Shade;
        public required float High;       // m, 0 for a bush
        public float Warm = -1;           // the tone of a plant of Scenery.Plants.cs; below 0 for the others
        public readonly List<(MultiMesh Group, int Number, Vector3 Middle)> Drawn = new(3);
        public bool Down;
        // From here on only while it falls.
        public Vector3 Way;
        public float Wait, Fell, Takes, Angle, Turned, Burns, Burnt, Char;
        public bool Landed;
    }

    private readonly Dictionary<(int, int), List<Tree>> _trees = [];
    private readonly List<Tree> _moving = [], _waiting = [], _torches = [];
    private readonly Random _luck = new(77);
    private string? _planting;
    private object? _row;
    private readonly List<Tree> _planted = [];

    /// <summary>Notes the trees of one drawing. The levels of detail of a group come one after the other, with the same list.</summary>
    private void Plant(List<(Transform3D Where, float Shade)> objects, MultiMesh group, Vector3 middle)
    {
        if (_planting is not { } name) return;
        if (!ReferenceEquals(_row, objects))
        {
            _row = objects;
            _planted.Clear();
            foreach ((Transform3D where, float shade) in objects)
            {
                var tree = new Tree { Where = where, Shade = shade, High = name == "shrub" ? 0 : 6.6f * where.Basis.Y.Length() };
                _planted.Add(tree);
                Root(tree);
            }
        }
        for (int n = 0; n < objects.Count; n++) _planted[n].Drawn.Add((group, n, middle));
    }

    private void Root(Tree tree)
    {
        var key = (Mathf.FloorToInt(tree.Where.Origin.X / Grove), Mathf.FloorToInt(tree.Where.Origin.Z / Grove));
        if (!_trees.TryGetValue(key, out var list)) _trees[key] = list = [];
        list.Add(tree);
    }

    private static void Tone(Tree tree, MultiMesh group, int n, float shade, float burnt)
    {
        if (tree.Warm < 0) group.SetInstanceColor(n, new Color(shade, burnt, 0));
        else group.SetInstanceCustomData(n, new Color(shade, burnt, tree.Warm));
    }

    /// <summary>
    /// A blast throws down the trees around it, away from it, one after another. Call it once for each blast that the player sees.
    /// </summary>
    /// <param name="burn">They turn to charcoal, and some stand and burn first.</param>
    /// <param name="slow">Seconds until those at the edge are reached.</param>
    public void Fell(Vector3 place, float radius, bool burn, float slow = 0.8f)
    {
        for (int z = Mathf.FloorToInt((place.Z - radius) / Grove); z <= Mathf.FloorToInt((place.Z + radius) / Grove); z++)
            for (int x = Mathf.FloorToInt((place.X - radius) / Grove); x <= Mathf.FloorToInt((place.X + radius) / Grove); x++)
            {
                if (!_trees.TryGetValue((x, z), out var list)) continue;
                foreach (Tree tree in list)
                {
                    if (tree.Down) continue;
                    Vector3 way = (tree.Where.Origin - place) with { Y = 0 };
                    float far = way.Length(), part = far / radius;
                    if (part > 0.88f + 0.12f * _luck.NextSingle()) continue; // the edge of the hole is not round
                    tree.Down = true;
                    way = far > 0.3f ? way / far : Vector3.Right;
                    tree.Way = way.Rotated(Vector3.Up, 0.5f * (_luck.NextSingle() - 0.5f));
                    tree.Wait = part * slow + 0.22f * _luck.NextSingle();
                    tree.Char = burn ? Mathf.Clamp(1.35f - 0.75f * part, 0, 1) : 0;
                    if (tree.High <= 1.6f) { _waiting.Add(tree); continue; }
                    tree.Takes = (0.55f + 0.075f * tree.High) * (0.85f + 0.3f * _luck.NextSingle());
                    if (burn && part > 0.3f && _torches.Count < MostTorches && _luck.NextSingle() < 0.34f && Seen(tree)) { tree.Burns = 5 + 9 * _luck.NextSingle(); _torches.Add(tree); }
                    _waiting.Add(tree);
                }
            }
    }

    /// <summary>Something presses down all trees in a strip across its way, below a height.</summary>
    /// <param name="half">Of the strip across the way, and how deep it is along it, in m.</param>
    public void Sweep(Vector3 middle, Vector3 way, float half, float deep, float top)
    {
        var side = new Vector3(-way.Z, 0, way.X);
        for (float across = -half; across < half + Grove; across += Grove * 0.7f)
        {
            Vector3 at = middle + side * across;
            (int cx, int cz) = (Mathf.FloorToInt(at.X / Grove), Mathf.FloorToInt(at.Z / Grove));
            for (int n = 0; n < 9; n++)
            {
                if (!_trees.TryGetValue((cx + n % 3 - 1, cz + n / 3 - 1), out var list)) continue;
                foreach (Tree tree in list)
                {
                    Vector3 off = tree.Where.Origin - middle;
                    float along = off.Dot(way);
                    if (tree.Down || along < 0 || along >= deep || Math.Abs(off.Dot(side)) > half || tree.Where.Origin.Y > top) continue;
                    (tree.Down, tree.Way, tree.Wait) = (true, way.Rotated(Vector3.Up, 0.4f * (_luck.NextSingle() - 0.5f)), 0.15f * _luck.NextSingle());
                    tree.Takes = 0.45f + 0.05f * tree.High;
                    _waiting.Add(tree);
                }
            }
        }
    }

    /// <summary>All trees stand again as at the beginning: the next battle takes the same ground.</summary>
    public void StandUp()
    {
        _waiting.Clear();
        _moving.Clear();
        _torches.Clear();
        foreach (Tree tree in _trees.Values.SelectMany(t => t).Where(t => t.Down))
        {
            (tree.Down, tree.Landed, tree.Way) = (false, false, Vector3.Zero);
            tree.Wait = tree.Fell = tree.Takes = tree.Angle = tree.Turned = tree.Burns = tree.Burnt = tree.Char = 0;
            foreach ((MultiMesh group, int n, Vector3 middle) in tree.Drawn)
            {
                group.SetInstanceTransform(n, tree.Where with { Origin = tree.Where.Origin - middle });
                Tone(tree, group, n, tree.Shade, 0);
            }
        }
    }

    /// <summary>The Scenery setting leaves some out.</summary>
    private static bool Seen(Tree tree) => tree.Drawn.Count > 0 && tree.Drawn[0].Group is var group && (group.VisibleInstanceCount < 0 || tree.Drawn[0].Number < group.VisibleInstanceCount);

    /// <summary>Call it for every picture.</summary>
    public void Show(float delta, Vector3 eye, Effects effects)
    {
        if (delta <= 0 || _waiting.Count + _moving.Count + _torches.Count == 0) return;
        int most = MostMoving[Video.Get(Setting.Effects)];
        for (int n = _torches.Count - 1; n >= 0; n--)
        {
            Tree tree = _torches[n];
            if (tree.Wait > 0) continue;
            tree.Burnt += delta;
            if (tree.Burnt > tree.Burns + 5) { _torches.RemoveAt(n); continue; } // it lies and has burnt out
        }
        if (_torches.Count > MostFlames[Video.Get(Setting.Effects)]) _torches.Sort((a, b) => a.Where.Origin.DistanceSquaredTo(eye).CompareTo(b.Where.Origin.DistanceSquaredTo(eye)));
        for (int n = 0; n < Math.Min(_torches.Count, MostFlames[Video.Get(Setting.Effects)]); n++)
        {
            Tree tree = _torches[n];
            if (tree.Burnt <= 0) continue;
            Basis turned = tree.Turned > 0 ? new Basis(Vector3.Up.Cross(tree.Way), tree.Turned) : Basis.Identity;
            effects.Torch(tree.Where.Origin, turned * Vector3.Up * tree.High, Mathf.Clamp(tree.Burnt * 1.5f, 0, 1) * Mathf.Clamp((tree.Burns + 5 - tree.Burnt) / 5, 0, 1), delta);
        }
        for (int n = _waiting.Count - 1; n >= 0; n--)
        {
            Tree tree = _waiting[n];
            if (tree.Wait > 0) { tree.Wait -= delta; continue; }
            // It stands and burns, and gets darker, a few times in a second.
            if (tree.Burnt < tree.Burns) { if (_luck.NextSingle() < delta * 5) Put(tree, tree.Char * Mathf.Clamp(tree.Burnt / 4, 0, 1)); continue; }
            _waiting[n] = _waiting[^1];
            _waiting.RemoveAt(_waiting.Count - 1);
            if (tree.High <= 1.6f) { Flatten(tree); continue; }
            // It comes to rest on the slope behind it.
            Vector3 root = tree.Where.Origin, tip = root + tree.Way * tree.High * 0.85f;
            tree.Angle = Mathf.Clamp(Mathf.Pi / 2 - 0.07f - Mathf.Atan2(_land.HeightAt(tip.X, tip.Z) - root.Y, tree.High * 0.85f), 0.7f, 2.0f);
            if (_moving.Count >= most || !Seen(tree)) { tree.Turned = tree.Angle; Put(tree, tree.Char); continue; }
            _moving.Add(tree);
        }
        for (int n = _moving.Count - 1; n >= 0; n--)
        {
            Tree tree = _moving[n];
            float age = tree.Fell += delta, part = age / tree.Takes, after = age - tree.Takes;
            if (part < 1) tree.Turned = tree.Angle * Mathf.Pow(part, 2.3f);
            else
            {
                // Two bounces, the second one small.
                float hop = after < 0.36f ? 0.13f * Mathf.Sin(after / 0.36f * Mathf.Pi) : after < 0.6f ? 0.045f * Mathf.Sin((after - 0.36f) / 0.24f * Mathf.Pi) : 0;
                tree.Turned = tree.Angle - hop;
                if (!tree.Landed) { tree.Landed = true; if (n % 3 == 0) effects.Thud(tree.Where.Origin + tree.Way * tree.High * 0.7f + Vector3.Up * 0.4f); }
            }
            Put(tree, tree.Burns > 0 ? tree.Char : tree.Char * Math.Min(1, part));
            if (after < 0.6f) continue;
            _moving[n] = _moving[^1];
            _moving.RemoveAt(_moving.Count - 1);
        }
    }

    private static void Put(Tree tree, float burnt)
    {
        Transform3D where = tree.Turned > 0 ? new Transform3D(new Basis(Vector3.Up.Cross(tree.Way).Normalized(), tree.Turned) * tree.Where.Basis, tree.Where.Origin + Vector3.Up * 0.12f * tree.Turned) : tree.Where;
        foreach ((MultiMesh group, int n, Vector3 middle) in tree.Drawn)
        {
            if (tree.Turned > 0) group.SetInstanceTransform(n, where with { Origin = where.Origin - middle });
            Tone(tree, group, n, tree.Shade, burnt);
        }
    }

    /// <summary>A bush is pressed flat and black.</summary>
    private static void Flatten(Tree tree)
    {
        foreach ((MultiMesh group, int n, Vector3 middle) in tree.Drawn)
        {
            group.SetInstanceTransform(n, new Transform3D(Basis.FromScale(new Vector3(1.1f, 0.45f, 1.1f)) * tree.Where.Basis, tree.Where.Origin - middle));
            Tone(tree, group, n, tree.Shade * 0.8f, tree.Char);
        }
    }
}
