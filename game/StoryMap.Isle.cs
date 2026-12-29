using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The walking island on the map of the story: its outline goes over the sea as it went in the match, with the same look as on the small map.
public sealed partial class StoryMap
{
    private void PaintIsle(Control on, double tick, Func<int, int, Vector2> at, float scale, float line)
    {
        if (_saga.Chart.IsleAt(tick) is not { } isle) return;
        Color colour = Sides.Colour(isle.Side);
        Vector2 ahead = new Vector2(isle.FaceX, isle.FaceY).Normalized(), side = new(ahead.Y, -ahead.X), middle = at((int)isle.X, (int)isle.Y);
        Vector2 At(float left, float front) => middle + (side * left + ahead * front) / 1000 * scale;
        float gone = isle.Fell ? 0.45f : 1;
        if (!isle.Fell) for (int n = 0; n < 6; n++) on.DrawLine(At(IslePlan.Hips[n].Side, IslePlan.Hips[n].Ahead), At(IslePlan.Feet[n].Side, IslePlan.Feet[n].Ahead), colour.Lightened(0.1f), 3 * line, true);
        Vector2[] rim = [.. Enumerable.Range(0, 28).Select(n => n * Mathf.Tau / 28).Select(a => At(Mathf.Cos(a) * IslePlan.Wide, Mathf.Sin(a) * IslePlan.Long))];
        on.DrawColoredPolygon(rim, new Color(colour.Darkened(0.35f), 0.85f * gone));
        on.DrawPolyline([.. rim, rim[0]], new Color(0, 0, 0, 0.8f * gone), 3.8f * line, true);
        on.DrawPolyline([.. rim, rim[0]], new Color(colour.Lightened(0.25f), gone), 1.8f * line, true);
        if (isle is { Act: 3, Fell: false }) Look.Icon(on, "heart", middle, 13 * line, new Color("ffc2a0"));
    }

    /// <summary>For the self-test: where it lies on the map, or nothing.</summary>
    internal Vector2? IslePlace => _saga.Chart.IsleAt(Tick) is { } isle ? new Vector2(isle.X, isle.Y) / 1000 : null;
}
