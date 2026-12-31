using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Marks of great heat on the ground: the track of a burning beam that glows and cools to glass, the star that lightning
/// burns, the heat that is left in a deep hole, and fallen ash. The holes and burnt earth are in Scars.cs. All of them are one drawing: see strike_mark.gdshader. They follow the clock of the match.
/// </summary>
public sealed partial class StrikeMarks : MultiMeshInstance3D
{
    public enum Kind { Glass, Star, Heat, Ash, Blast, Mud, Sand }
    private const int Most = 240;
    private record struct Mark(Kind Kind, Vector3 Place, float Size, float Born, float Lasts, float Turn, float Hot = 1);
    private readonly Mark[] _marks = new Mark[Most];
    private int _next, _used;
    // Where something great has come down the ground stays burnt for the rest of the match. These are few and wide, so they have a finer sheet of their own.
    private const int MostBlasts = 24;
    private const float ForEver = 1e6f;
    private readonly List<Mark> _blasts = [];
    private readonly MultiMesh _wide;
    private bool _drew;

    public StrikeMarks(Terrain terrain)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://strike_mark.gdshader"), RenderPriority = 0 };
        terrain.Teach(paint);
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 7, SubdivideDepth = 7, Material = paint }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CastShadow = ShadowCastingSetting.Off;
        _wide = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 39, SubdivideDepth = 39, Material = paint }, InstanceCount = MostBlasts, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _wide, CastShadow = ShadowCastingSetting.Off, CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676)) });
        CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676));
    }

    /// <summary>A new mark. The oldest one goes when there are too many.</summary>
    /// <param name="now">Seconds of the match.</param>
    public void Burn(Kind kind, Vector3 place, float size, float now, float lasts)
    {
        _marks[_next] = new Mark(kind, place, size, now, lasts, GD.Randf() * Mathf.Tau);
        _next = (_next + 1) % Most;
        _used = Math.Max(_used, _next == 0 ? Most : _next);
    }

    /// <summary>Burnt and thrown earth around the place of a great blow. It stays.</summary>
    /// <param name="size">How far the last rays of it reach, in m.</param>
    /// <param name="hot">0 to 1: how much it glows at first.</param>
    public void Blast(Vector3 place, float size, float now, float hot = 1)
    {
        // A second one in the same place makes no new sheet, or the ground would get blacker each time and the older ones would be pushed out.
        int old = _blasts.FindIndex(b => b.Size >= size * 0.8f && new Vector2(b.Place.X - place.X, b.Place.Z - place.Z).Length() < b.Size * 0.3f);
        if (old >= 0) { _blasts[old] = _blasts[old] with { Born = Math.Min(now, _blasts[old].Born + 3) }; return; }
        if (_blasts.Count == MostBlasts) _blasts.RemoveAt(_blasts.IndexOf(_blasts.MinBy(b => b.Size)));
        _blasts.Add(new Mark(Kind.Blast, place, size, now, ForEver, GD.Randf() * Mathf.Tau, hot));
    }

    private void ShowBlasts(float now)
    {
        int shown = 0;
        foreach (Mark mark in _blasts)
        {
            if (now < mark.Born) continue; // a replay has jumped back
            _wide.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Up, mark.Turn) * Basis.FromScale(new Vector3(mark.Size, 1, mark.Size)), mark.Place with { Y = 0 }));
            _wide.SetInstanceCustomData(shown++, new Color((int)mark.Kind, now - mark.Born, mark.Hot, mark.Turn / Mathf.Tau));
        }
        _wide.VisibleInstanceCount = shown;
    }

    public void Show(float now)
    {
        if (_blasts.Count > 0) ShowBlasts(now);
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
