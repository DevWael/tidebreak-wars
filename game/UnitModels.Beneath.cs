using Godot;

namespace TidebreakWars.Game;

// Who stands below a great aircraft shines through it from the height at which people play, but only who is chosen or under the mouse, or all of them while
// the mouse rests on that aircraft. In every other moment it is whole and nothing of this is worked out or drawn: beneath.gdshader, docs/apart.md. Only for the eye.
public partial class UnitModels
{
    private static readonly HashSet<string> Vast = ["zeppelin", "sky-carrier", "solar-ibis", "cloudbreaker"];
    private readonly Throng?[] _beneath = new Throng?[Models.Length];
    private readonly List<(Vector3 Place, float Reach, bool All)> _covers = [], _covered = []; // of this picture, and of the one before

    /// <summary>Whom the player has chosen, and what the mouse rests on, or -1.</summary>
    public IReadOnlySet<int>? Chosen { get; set; }
    public int Pointed { get; set; } = -1;
    private int _whom = -1; // who is drawn now, if it lives
    private bool _asked;

    /// <summary>For the test: so many forms are drawn below aircraft, without their edges.</summary>
    internal int Shining() => _beneath.Sum(g => g?.Count ?? 0) / 2;

    private void BeginBeneath()
    {
        _asked = Pointed >= 0 || Chosen is { Count: > 0 };
        if (!_asked && _covers.Count + _covered.Count == 0) return;
        _covered.Clear();
        _covered.AddRange(_covers);
        _covers.Clear();
        foreach (Throng? group in _beneath) group?.Begin();
    }

    private void EndBeneath() { foreach (Throng? group in _beneath) group?.End(); }

    /// <summary>Something is drawn: is it such an aircraft, or does one of them hide it?</summary>
    private void Beneath(int m, in Transform3D where, Color colour, Color pose)
    {
        if (!_asked) return;
        Model model = Models[m];
        Vector3 at = where.Origin;
        if (Vast.Contains(model.File)) { _covers.Add((at, model.Long * 0.62f, Pointed >= 0 && Pointed == _whom)); return; }
        bool own = _whom >= 0 && (_whom == Pointed || Chosen?.Contains(_whom) == true);
        float high = _eye.Y - at.Y;
        if (_covered.Count == 0 || high < 60 || model.Style != "" && where.Basis.Y.Y < 0.7f * where.Basis.Y.Length()) return; // no text: who lies on the ground is only some lines
        foreach ((Vector3 place, float reach, bool all) in _covered)
        {
            if (!own && !all) continue;
            float over = place.Y - at.Y;
            if (over < 7 || over > high) continue;
            Vector3 seen = at + (_eye - at) * (over / high) - place;
            if (seen.X * seen.X + seen.Z * seen.Z > (reach + model.Long * 0.5f) * (reach + model.Long * 0.5f)) continue;
            Throng group = _beneath[m] ??= Veil(m);
            group.Put(where, colour, pose with { G = 100 }); // the bright edge around it
            group.Put(where, colour, pose with { G = 0 });
            return;
        }
    }

    private Throng Veil(int m)
    {
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://beneath.gdshader"), RenderPriority = -1 };
        paint.SetShaderParameter("colour_map", _paints[m].GetShaderParameter("colour_map"));
        paint.SetShaderParameter("ring", Models[m].Ring);
        paint.SetShaderParameter("turns", Models[m].Style == "" ? 1f : 0f);
        return Add(_skins[m][2], paint, GeometryInstance3D.ShadowCastingSetting.Off);
    }
}
