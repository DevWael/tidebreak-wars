using Godot;

namespace TidebreakWars.Game;

// A long lens brings a wood near that is far away: then it has to be as fine as if one stood before it.
public partial class Scenery
{
    private float _nearer = 1;
    private static float _told = 1; // the paint of the leaves belongs to all battles, also to one of an earlier moment
    internal static float Told => _told; // for the self-test
    private List<(GeometryInstance3D Part, float Begin, float End)>? _ranges;

    /// <summary>For the photo mode: every level of detail reaches so much further. 1 is as in the match.</summary>
    internal void Reach(float times)
    {
        times = Mathf.Snapped(times, 0.25f);
        if (_told != times) TellTurns(times);
        if (times == _nearer) return;
        _nearer = times;
        _ranges ??= [.. GetChildren().OfType<GeometryInstance3D>().Where(p => p.VisibilityRangeBegin > 0 || p.VisibilityRangeEnd > 0).Select(p => (p, p.VisibilityRangeBegin, p.VisibilityRangeEnd))];
        foreach (var (part, begin, end) in _ranges) if (IsInstanceValid(part)) (part.VisibilityRangeBegin, part.VisibilityRangeEnd) = (begin * times, end * times);
    }
}
