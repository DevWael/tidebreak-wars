using Godot;

namespace TidebreakWars.Game;

// What war and storms take from trees that stand: boughs that a shell breaks off lie below them, beside a fire leaves turn brown, and the wind carries leaves away.
// For the eye only, and a loaded match has whole trees again. See docs/wind-and-leaves.md.
public partial class Scenery
{
    private const int MostBoughs = 96, MostFalling = 10;
    private const float Brown = 0.46f; // so far burnt a crown is dry and brown, and has all its leaves: BROWN in plant.gdshader
    private MultiMesh? _boughs;
    private int _nextBough;
    private readonly List<(int Number, Vector3 From, Vector3 To, Basis Lies, float Age, float Takes)> _dropping = [];
    private readonly List<(Tree Tree, float To)> _drying = [];
    private float _untilLeaf;

    /// <summary>The colour of the leaves that fly, for each coast.</summary>
    private Color LeafTone => Rules.MapFile.Alike(_land.Id) switch { "estuary" => new Color(0.50f, 0.33f, 0.07f, 0.95f), "great-delta" or "malacca" or "coral" => new Color(0.16f, 0.25f, 0.07f, 0.95f), _ => new Color(0.24f, 0.28f, 0.10f, 0.95f) };

    private static bool HasBroadLeaves(string kind) => kind is "jungle" or "oak" or "plane" or "poplar" or "birch" or "birch-gold" or "larch" or "acacia" or "olive" or "fruit" or "mangrove"; // no text

    /// <summary>A bough breaks off and comes down beside its tree.</summary>
    private void Break(Tree tree, Vector3 way)
    {
        if (_boughs == null)
        {
            int shape = Flora.Commonest(_land) switch { "coconut" or "date" or "oil-palm" or "banana" => 3, "spruce" or "pine" or "scorched" => 2, "birch" or "birch-gold" or "larch" => 1, "jungle" or "mangrove" or "bamboo" or "fruit" => 4, _ => 0 }; // no text
            _boughs = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = PlantShapes.Of("branch").Mesh(shape, 1), InstanceCount = MostBoughs, VisibleInstanceCount = 0 }; // no text
            AddChild(new MultiMeshInstance3D { Multimesh = _boughs, MaterialOverride = LonePaint(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-10, -20, -10), new Vector3(_land.MapWide + 20, 90, _land.MapHigh + 20)) });
        }
        int n = _nextBough++ % MostBoughs;
        _boughs.VisibleInstanceCount = Math.Min(_nextBough, MostBoughs);
        _dropping.RemoveAll(d => d.Number == n);
        Vector3 root = tree.Where.Origin, to = root + way.Rotated(Vector3.Up, 1.4f * (_luck.NextSingle() - 0.5f)) * (1.3f + 2.6f * _luck.NextSingle());
        to.Y = _land.HeightAt(to.X, to.Z);
        Basis lies = new Basis(new Quaternion(Vector3.Up, _land.NormalAt(to.X, to.Z, 2))) * new Basis(Vector3.Up, Mathf.Tau * _luck.NextSingle()) * Basis.FromScale(Vector3.One * Mathf.Clamp(tree.High / 9, 0.5f, 1.1f) * (0.8f + 0.4f * _luck.NextSingle()));
        _boughs.SetInstanceColor(n, Colors.White);
        _boughs.SetInstanceCustomData(n, new Color(tree.Shade, Math.Min(tree.Char, 0.9f), tree.Warm, 0));
        Vector3 from = root + Vector3.Up * tree.High * 0.62f + (to - root) * 0.4f;
        bool falls = _dropping.Count < MostFalling;
        _boughs.SetInstanceTransform(n, new Transform3D(lies, falls ? from : to));
        if (falls) _dropping.Add((n, from, to, lies, 0, 0.45f * Mathf.Sqrt(Math.Max(0.3f, from.Y - to.Y))));
    }

    /// <summary>Something burns here: the crowns around it dry and turn brown, those beside it first. They stay so.</summary>
    /// <param name="reach">As far as one sees anything of it, in m.</param>
    public void Singe(Vector3 place, float reach)
    {
        for (int z = Mathf.FloorToInt((place.Z - reach) / Grove); z <= Mathf.FloorToInt((place.Z + reach) / Grove); z++)
            for (int x = Mathf.FloorToInt((place.X - reach) / Grove); x <= Mathf.FloorToInt((place.X + reach) / Grove); x++)
            {
                if (!_trees.TryGetValue((x, z), out var list)) continue;
                foreach (Tree tree in list)
                {
                    float far = new Vector2(tree.Where.Origin.X - place.X, tree.Where.Origin.Z - place.Z).Length() / reach, to = Brown * Mathf.Clamp(1.5f * (1 - far), 0, 1);
                    if (tree.Down || to < 0.06f || to <= tree.Char + 0.03f || _drying.Count > 200) continue;
                    int known = _drying.FindIndex(d => d.Tree == tree);
                    if (known < 0) _drying.Add((tree, to)); else if (to > _drying[known].To) _drying[known] = (tree, to);
                }
            }
    }

    /// <summary>The wind takes leaves out of the crowns near the view: now and then one, and in a storm many, and then one sees it at the crowns.</summary>
    /// <param name="storm">How hard it blows, 0 to 1.</param>
    public void Blow(Vector3 focus, float zoom, float storm, Vector3 way, float delta, Effects effects)
    {
        if (delta <= 0 || zoom > 130 || (_untilLeaf -= delta) > 0) return;
        _untilLeaf = (storm > 0.3f ? 0.10f : 1.1f) * (0.5f + _luck.NextSingle());
        float reach = zoom * 0.7f;
        Vector3 at = focus + new Vector3((_luck.NextSingle() * 2 - 1) * reach, 0, (_luck.NextSingle() * 2 - 1) * reach * 0.7f);
        if (!_trees.TryGetValue((Mathf.FloorToInt(at.X / Grove), Mathf.FloorToInt(at.Z / Grove)), out var list)) return;
        Tree tree = list[_luck.Next(list.Count)];
        if (tree.Down || !tree.Leafy || tree.High < 3 || tree.Char > 0.6f || !Seen(tree)) return;
        effects.Leaves(tree.Where.Origin + Vector3.Up * tree.High * 0.7f, tree.High * 0.22f, way * (storm > 0.3f ? 1.5f : 0.45f), LeafTone, storm > 0.3f ? 5 : 2);
        if (storm <= 0.3f || tree.Bare >= 0.34f) return;
        tree.Bare += 0.06f;
        Put(tree, tree.Char);
    }

    private void ShowBoughs(float delta)
    {
        for (int n = _dropping.Count - 1; n >= 0; n--)
        {
            var one = _dropping[n];
            float age = one.Age + delta, part = Math.Min(1, age / one.Takes);
            _boughs!.SetInstanceTransform(one.Number, new Transform3D(new Basis(Vector3.Right, 1.1f * (1 - part)) * one.Lies, one.From.Lerp(one.To, part) with { Y = Mathf.Lerp(one.From.Y, one.To.Y, part * part) }));
            if (part >= 1) _dropping.RemoveAt(n); else _dropping[n] = one with { Age = age };
        }
        for (int n = _drying.Count - 1; n >= 0; n--)
        {
            // A few times in a second, as nobody sees leaves dry.
            (Tree tree, float to) = _drying[n];
            if (tree.Down || tree.Char >= to) { _drying.RemoveAt(n); continue; }
            if (_luck.NextSingle() > delta * 3) continue;
            tree.Char = Math.Min(to, tree.Char + 0.05f);
            Put(tree, tree.Char);
        }
    }

    private void ForgetBoughs()
    {
        (_nextBough, _untilLeaf) = (0, 0);
        _dropping.Clear();
        _drying.Clear();
        if (_boughs != null) _boughs.VisibleInstanceCount = 0;
    }
}
