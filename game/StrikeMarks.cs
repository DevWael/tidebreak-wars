using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Marks of great heat on the ground: the track of a burning beam that glows and cools to glass, the star that lightning
/// burns, the heat that is left in a deep hole, and fallen ash. The holes and burnt earth are in Scars.cs. All of them are one drawing: see strike_mark.gdshader. They follow the clock of the match.
/// </summary>
public sealed partial class StrikeMarks : MultiMeshInstance3D
{
    public enum Kind { Glass, Star, Heat, Ash, Blast, Mud, Sand, Rift, Frost, Snow, Furrow, Print }
    private const int Most = 240;
    private record struct Mark(Kind Kind, Vector3 Place, float Size, float Born, float Lasts, float Turn, float Hot = 1, float Washed = Dry, float Broad = 0);
    private readonly Mark[] _marks = new Mark[Most];
    private int _next, _used;
    // Where something great has come down the ground stays burnt for the rest of the match. These are few and wide, so they have a finer sheet of their own.
    private const int MostBlasts = Past.MostBurnt;
    private const float Dry = -100;
    private const float ForEver = 1e6f;
    private readonly List<Mark> _blasts = [];
    // Wide ones that go again: they lie on the finer sheet too, or a hill would cut them into pieces.
    private const int MostLarge = 18;
    private const float Large = 22;
    private readonly List<Mark> _large = [];
    private readonly MultiMesh _wide;
    private bool _drew;

    public StrikeMarks(Terrain terrain)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://strike_mark.gdshader"), RenderPriority = 0 };
        terrain.Teach(paint);
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 7, SubdivideDepth = 7, Material = paint }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CastShadow = ShadowCastingSetting.Off;
        _wide = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 39, SubdivideDepth = 39, Material = paint }, InstanceCount = MostBlasts + MostLarge, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _wide, CastShadow = ShadowCastingSetting.Off, CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676)) });
        CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676));
    }

    /// <summary>A new mark. The oldest one goes when there are too many.</summary>
    /// <param name="now">Seconds of the match.</param>
    public void Burn(Kind kind, Vector3 place, float size, float now, float lasts)
    {
        if (size > Large)
        {
            if (_large.Count == MostLarge) _large.RemoveAt(0);
            _large.Add(new Mark(kind, place, size, now, lasts, GD.Randf() * Mathf.Tau));
            return;
        }
        _marks[_next] = new Mark(kind, place, size, now, lasts, GD.Randf() * Mathf.Tau);
        _next = (_next + 1) % Most;
        _used = Math.Max(_used, _next == 0 ? Most : _next);
    }

    /// <summary>A long furrow that is torn open from one end to the other. It glows, and cools slowly.</summary>
    /// <param name="broad">Half of its width with the burnt earth beside it, in m.</param>
    /// <param name="takes">Seconds until it is as long as it gets, at most 10.</param>
    public void Tear(Vector3 from, Vector3 to, float broad, float now, float takes, float lasts)
    {
        if (_large.Count == MostLarge) _large.RemoveAt(0);
        Vector3 way = to - from;
        _large.Add(new Mark(Kind.Furrow, (from + to) / 2, way.Length() / 2 + broad, now, lasts, Mathf.Atan2(-way.Z, way.X), takes / 10, Dry, broad));
    }

    /// <summary>Burnt and thrown earth around the place of a great blow. It stays.</summary>
    /// <param name="size">How far the last rays of it reach, in m.</param>
    /// <param name="hot">0 to 1: how much it glows at first.</param>
    public void Blast(Vector3 place, float size, float now, float hot = 1, float washed = Dry)
    {
        // A second one in the same place makes no new sheet, or the ground would get blacker each time and the older ones would be pushed out.
        int old = _blasts.FindIndex(b => b.Size >= size * 0.8f && new Vector2(b.Place.X - place.X, b.Place.Z - place.Z).Length() < b.Size * 0.3f);
        if (old >= 0) { _blasts[old] = _blasts[old] with { Born = now, Washed = washed }; return; }
        if (_blasts.Count == MostBlasts) _blasts.RemoveAt(0); // the oldest
        _blasts.Add(new Mark(Kind.Blast, place, size, now, ForEver, GD.Randf() * Mathf.Tau, hot, washed));
    }

    /// <summary>All of it for a save and for who comes late, in mm, ticks and small parts.</summary>
    internal int[][] Kept => [.. _blasts.Select(b => (int[])[Whole(b.Place.X), Whole(b.Place.Z), Whole(b.Size), Mathf.RoundToInt(b.Born * Tide.TicksPerSecond), Mathf.RoundToInt(b.Hot * 100), Whole(b.Turn), Whole(b.Washed)])];
    private static int Whole(float far) => Mathf.RoundToInt(far * 1000);

    internal void Know(int[][] before)
    {
        _blasts.Clear();
        foreach (int[] b in before) _blasts.Add(new Mark(Kind.Blast, new Vector3(b[0] / 1000f, 0, b[1] / 1000f), b[2] / 1000f, b[3] / (float)Tide.TicksPerSecond, ForEver, b[5] / 1000f, b[4] / 100f, b[6] / 1000f));
    }

    /// <summary>Whether this can be a list of burnt places. It comes out of a file or over the network.</summary>
    internal static bool Fit(int[][]? all) => all is { Length: <= MostBlasts } && all.All(b => b is { Length: Past.OfBurnt } && b[2] is > 0 and < 300_000 && b[4] is >= 0 and <= 100);

    private void ShowBlasts(float now, float level)
    {
        int shown = 0;
        for (int n = 0; n < _blasts.Count; n++)
        {
            Mark mark = _blasts[n];
            if (now < mark.Born) { _blasts[n] = mark with { Washed = Dry }; continue; } // a replay has jumped back
            // The sea washes it away, as high as it comes.
            if (level > mark.Washed) _blasts[n] = mark = mark with { Washed = level };
            _wide.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Up, mark.Turn) * Basis.FromScale(new Vector3(mark.Size, 1, mark.Size)), mark.Place with { Y = 0 }));
            _wide.SetInstanceCustomData(shown++, new Color((int)mark.Kind, now - mark.Born, mark.Hot, mark.Washed));
        }
        for (int n = 0; n < _large.Count; n++)
        {
            Mark mark = _large[n];
            float age = now - mark.Born;
            if (age > mark.Lasts) { _large.RemoveAt(n--); continue; }
            if (age < 0) continue;
            _wide.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Up, mark.Turn) * Basis.FromScale(new Vector3(mark.Size, 1, mark.Broad > 0 ? mark.Broad : mark.Size)), mark.Place with { Y = 0 }));
            _wide.SetInstanceCustomData(shown++, new Color((int)mark.Kind, age, age / mark.Lasts, mark.Broad > 0 ? mark.Hot : mark.Turn / Mathf.Tau));
        }
        _wide.VisibleInstanceCount = shown;
    }

    public void Show(float now, float level)
    {
        if (_blasts.Count + _large.Count > 0 || _wide.VisibleInstanceCount > 0) ShowBlasts(now, level);
        int shown = 0;
        // From the oldest to the newest, so that the hot end of a track lies on top.
        for (int k = 0; k < _used; k++)
        {
            ref Mark mark = ref _marks[_used < Most ? k : (_next + k) % Most];
            float age = now - mark.Born;
            if (age < 0 || age > mark.Lasts) continue;
            Multimesh.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Up, mark.Turn) * Basis.FromScale(new Vector3(mark.Size, 1, mark.Size)), mark.Place with { Y = 0 }));
            Multimesh.SetInstanceCustomData(shown++, new Color((int)mark.Kind, age, age / mark.Lasts, mark.Turn / Mathf.Tau));
        }
        if (shown == 0 && !_drew) return;
        _drew = shown > 0;
        Multimesh.VisibleInstanceCount = shown;
    }
}
