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
        public required float Warm;       // its tone: 0 cool, 1 warm
        public required MultiMesh[] Drawn; // the drawings of its piece of the world, one for each level of detail
        public required int Number;       // which one it is in them
        public required Vector3 Middle;   // of its piece
        public bool Down;
        public bool Leafy;               // it has leaves that fly
        public bool Sown;                // the rules know nothing of it: a fruit tree or one in a hedge, see LandPlan
        // From here on only while it falls.
        public Vector3 Way;
        public float Wait, Fell, Takes, Angle, Turned, Burns, Burnt, Char, Was;
        public bool Landed;
        public float Bare;               // how many of its leaves a blast has torn off, 0 to 1
        public bool Stays;               // it burns out as it stands, and stays there black
    }

    private readonly Dictionary<(int, int), List<Tree>> _trees = [];
    private readonly List<Tree> _moving = [], _waiting = [], _torches = [];
    private readonly Random _luck = new(77);
    private const float Broken = 4.5f; // m beyond the blast: there boughs come down
    private const float Torn = 1.45f; // so many times as far as trees fall, a blast takes leaves
    private readonly List<(Vector3 Place, float Size, Vector3 Way)> _leaves = [];

    /// <summary>Something fell or burned down: the place, and how far around it. For the light on the ground, see GroundLight.</summary>
    internal event Action<Vector3, float>? Thinned;

    /// <summary>All trees that stand in a part of the map: where, and how high. It may be asked beside the drawing: the table stays as it is after loading.</summary>
    internal void EachTree(Rect2 part, Action<Vector2, float> told)
    {
        for (int z = Mathf.FloorToInt(part.Position.Y / Grove); z <= Mathf.FloorToInt(part.End.Y / Grove); z++)
            for (int x = Mathf.FloorToInt(part.Position.X / Grove); x <= Mathf.FloorToInt(part.End.X / Grove); x++)
                if (_trees.TryGetValue((x, z), out var list))
                    foreach (Tree tree in list) if (!tree.Down && tree.High > 1.6f) told(new Vector2(tree.Where.Origin.X, tree.Where.Origin.Z), tree.High);
    }

    private void Root(Tree tree)
    {
        var key = (Mathf.FloorToInt(tree.Where.Origin.X / Grove), Mathf.FloorToInt(tree.Where.Origin.Z / Grove));
        if (!_trees.TryGetValue(key, out var list)) _trees[key] = list = [];
        list.Add(tree);
    }

    private static void Tone(Tree tree, MultiMesh group, int n, float shade, float burnt)
    {
        group.SetInstanceCustomData(n, new Color(shade, burnt, tree.Warm, tree.Bare));
    }

    /// <summary>For pictures: whether trees stand in this square of the land.</summary>
    internal bool HasTrees(float x, float z) => _trees.ContainsKey((Mathf.FloorToInt(x / Grove), Mathf.FloorToInt(z / Grove)));

    /// <summary>A vehicle rolls over the bushes in its way.</summary>
    public void DriveOver(Vector3 place, float reach)
    {
        if (!_trees.TryGetValue((Mathf.FloorToInt(place.X / Grove), Mathf.FloorToInt(place.Z / Grove)), out var list)) return;
        foreach (Tree tree in list)
        {
            if (tree.High > 0 && !tree.Sown || tree.Down) continue;
            Vector3 off = tree.Where.Origin - place;
            if (off.X * off.X + off.Z * off.Z > reach * reach) continue;
            tree.Down = true;
            if (tree.High <= 1.6f) { Flatten(tree); continue; }
            // A tree that no rule knows gives way like a bush: it falls before the vehicle.
            (tree.Way, tree.Takes, tree.Was) = (off.LengthSquared() > 0.1f ? (off with { Y = 0 }).Normalized() : Vector3.Right, 0.5f + 0.06f * tree.High, tree.Char);
            _waiting.Add(tree);
        }
    }

    /// <summary>Somebody has built here: what people had planted is gone. The woods of the map are nowhere where one can build.</summary>
    /// <param name="half">Half of its width, and of its depth, in m.</param>
    public void MakeRoom(Vector3 place, float half, float deep)
    {
        for (int z = Mathf.FloorToInt((place.Z - deep - 3) / Grove); z <= Mathf.FloorToInt((place.Z + deep + 3) / Grove); z++)
            for (int x = Mathf.FloorToInt((place.X - half - 3) / Grove); x <= Mathf.FloorToInt((place.X + half + 3) / Grove); x++)
                if (_trees.TryGetValue((x, z), out var list))
                    foreach (Tree tree in list)
                    {
                        Vector3 at = tree.Where.Origin;
                        if (!tree.Sown || Math.Abs(at.X - place.X) > half + 2.5f || Math.Abs(at.Z - place.Z) > deep + 2.5f) continue;
                        tree.Down = true;
                        foreach (MultiMesh group in tree.Drawn) group.SetInstanceTransform(tree.Number, new Transform3D(Basis.FromScale(Vector3.One * 0.001f), at - tree.Middle));
                    }
    }

    /// <summary>
    /// A blast throws down the trees around it, away from it, one after another. Call it once for each blast that the player sees.
    /// </summary>
    /// <param name="burn">They turn to charcoal, and some stand and burn first.</param>
    /// <param name="slow">Seconds until those at the edge are reached.</param>
    public void Fell(Vector3 place, float radius, bool burn, float slow = 0.8f)
    {
        float wide = Math.Max(radius * Torn, burn ? radius * 1.9f + 3 : radius + Broken);
        int bursts = 0, fallen = 0, breaks = 0;
        if (burn) Singe(place, radius * 1.9f + 3);
        for (int z = Mathf.FloorToInt((place.Z - wide) / Grove); z <= Mathf.FloorToInt((place.Z + wide) / Grove); z++)
            for (int x = Mathf.FloorToInt((place.X - wide) / Grove); x <= Mathf.FloorToInt((place.X + wide) / Grove); x++)
            {
                if (!_trees.TryGetValue((x, z), out var list)) continue;
                foreach (Tree tree in list)
                {
                    if (tree.Down) continue;
                    Vector3 way = (tree.Where.Origin - place) with { Y = 0 };
                    float far = way.Length(), part = far / radius;
                    if (part > 0.88f + 0.12f * _luck.NextSingle()) // the edge of the hole is not round
                    {
                        // Beyond it they stand, but the blast tears leaves off, and fire scorches them.
                        if (tree.High <= 1.6f) continue;
                        // A splinter takes a bough, and beside a fire the crown dries.
                        if (tree.High > 3 && far < radius + Broken && breaks < 5 && _luck.NextSingle() < 0.45f) { breaks++; Break(tree, way / Math.Max(far, 0.3f)); }
                        if (part > Torn) continue;
                        float torn = Mathf.Clamp((Torn - part) / (Torn - 0.9f), 0, 1) * (0.55f + 0.45f * _luck.NextSingle());
                        if (torn <= tree.Bare) continue;
                        tree.Bare = torn;
                        if (burn) tree.Char = Math.Max(tree.Char, 0.45f * torn);
                        if (bursts++ < 10) _leaves.Add((tree.Where.Origin + Vector3.Up * tree.High * 0.75f, tree.High * 0.3f, way / Math.Max(far, 0.3f)));
                        Put(tree, tree.Char);
                        continue;
                    }
                    fallen++;
                    tree.Down = true;
                    way = far > 0.3f ? way / far : Vector3.Right;
                    tree.Way = way.Rotated(Vector3.Up, 0.5f * (_luck.NextSingle() - 0.5f));
                    tree.Wait = part * slow + 0.22f * _luck.NextSingle();
                    tree.Was = tree.Char; // what burnt before stays black
                    tree.Char = Math.Max(tree.Was, burn ? Mathf.Clamp(1.5f - 0.6f * part, 0, 1) : 0);
                    if (tree.High <= 1.6f) { _waiting.Add(tree); continue; }
                    tree.Takes = (0.55f + 0.075f * tree.High) * (0.85f + 0.3f * _luck.NextSingle());
                    if (burn && part > 0.3f && _torches.Count < MostTorches && _luck.NextSingle() < 0.34f && Seen(tree)) { tree.Burns = 5 + 9 * _luck.NextSingle(); tree.Stays = part > 0.45f && _luck.NextSingle() < 0.6f; _torches.Add(tree); }
                    _waiting.Add(tree);
                }
            }
        if (fallen > 0) Thinned?.Invoke(place, radius);
    }

    /// <summary>These trees burnt down long ago: they lie there, black, and nothing moves.</summary>
    public void Lay(Vector3 place, float radius)
    {
        for (int z = Mathf.FloorToInt((place.Z - radius) / Grove); z <= Mathf.FloorToInt((place.Z + radius) / Grove); z++)
            for (int x = Mathf.FloorToInt((place.X - radius) / Grove); x <= Mathf.FloorToInt((place.X + radius) / Grove); x++)
                foreach (Tree tree in _trees.GetValueOrDefault((x, z)) ?? [])
                {
                    if (tree.Down || new Vector2(tree.Where.Origin.X - place.X, tree.Where.Origin.Z - place.Z).Length() > radius) continue;
                    (tree.Down, tree.Landed, tree.Char, tree.Way) = (true, true, 0.85f + 0.15f * _luck.NextSingle(), Vector3.Right.Rotated(Vector3.Up, Mathf.Tau * _luck.NextSingle()));
                    if (tree.High <= 1.6f) { Flatten(tree); continue; }
                    tree.Turned = tree.Angle = Mathf.Pi / 2 - 0.07f;
                    Put(tree, tree.Char);
                }
        Thinned?.Invoke(place, radius);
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
                    tree.Was = tree.Char;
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
        ForgetBoughs();
        foreach ((MultiMesh group, int n, _, _) in _solid) if (group.GetInstanceColor(n) is { A: < 1 } dark) group.SetInstanceColor(n, dark with { A = 1 }); // and all lamps are lit
        foreach (Tree tree in _trees.Values.SelectMany(t => t).Where(t => t.Down || t.Bare > 0 || t.Char > 0))
        {
            (tree.Down, tree.Landed, tree.Way, tree.Stays, tree.Bare) = (false, false, Vector3.Zero, false, 0);
            tree.Wait = tree.Fell = tree.Takes = tree.Angle = tree.Turned = tree.Burns = tree.Burnt = tree.Char = tree.Was = 0;
            foreach (MultiMesh group in tree.Drawn)
            {
                group.SetInstanceTransform(tree.Number, tree.Where with { Origin = tree.Where.Origin - tree.Middle });
                Tone(tree, group, tree.Number, tree.Shade, 0);
            }
        }
    }

    /// <summary>For the self-test: how many lie or burn, and how many only lost leaves.</summary>
    public (int Fallen, int Torn) Harmed() => (_trees.Values.Sum(l => l.Count(t => t.Down)), _trees.Values.Sum(l => l.Count(t => !t.Down && t.Bare > 0)));
    /// <summary>For the self-test: where some bush stands.</summary>
    public Vector3 AnyBush() => _trees.Values.SelectMany(l => l).First(t => t.High <= 0).Where.Origin;

    /// <summary>The Scenery setting leaves some out.</summary>
    private static bool Seen(Tree tree) => tree.Drawn[0] is var group && (group.VisibleInstanceCount < 0 || tree.Number < group.VisibleInstanceCount);

    /// <summary>Call it for every picture.</summary>
    public void Show(float delta, Vector3 eye, Effects effects)
    {
        foreach ((Vector3 place, float size, Vector3 way) in _leaves) effects.Leaves(place, size, way, LeafTone);
        _leaves.Clear();
        if (delta > 0) ShowBoughs(delta);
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
            if (tree.Stays) { Put(tree, 1); continue; }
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
            Put(tree, tree.Burns > 0 ? tree.Char : Math.Max(tree.Was, tree.Char * Math.Min(1, part)));
            if (after < 0.6f) continue;
            _moving[n] = _moving[^1];
            _moving.RemoveAt(_moving.Count - 1);
        }
    }

    private static void Put(Tree tree, float burnt)
    {
        Transform3D where = tree.Turned > 0 ? new Transform3D(new Basis(Vector3.Up.Cross(tree.Way).Normalized(), tree.Turned) * tree.Where.Basis, tree.Where.Origin + Vector3.Up * 0.12f * tree.Turned) : tree.Where;
        foreach (MultiMesh group in tree.Drawn)
        {
            if (tree.Turned > 0) group.SetInstanceTransform(tree.Number, where with { Origin = where.Origin - tree.Middle });
            Tone(tree, group, tree.Number, tree.Shade, burnt);
        }
    }

    /// <summary>A bush is pressed flat and black.</summary>
    private static void Flatten(Tree tree)
    {
        foreach (MultiMesh group in tree.Drawn)
        {
            group.SetInstanceTransform(tree.Number, new Transform3D(Basis.FromScale(new Vector3(1.1f, 0.45f, 1.1f)) * tree.Where.Basis, tree.Where.Origin - tree.Middle));
            Tone(tree, group, tree.Number, tree.Shade * 0.8f, tree.Char);
        }
    }
}
