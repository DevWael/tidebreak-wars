using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The area that a weapon of mass destruction can hurt, in the shape of that weapon: circles, a line, or a way with arrows.
/// The same drawing shows what the player aims at and what everybody is warned of.
/// </summary>
public sealed partial class TargetArea(Terrain terrain, Color colour) : Node3D
{
    private readonly List<Spot> _spots = [];

    /// <param name="places">Where it is aimed: see Match.AimAt.</param>
    /// <param name="hits">The tick of the first hit. It decides how high a wave will be.</param>
    /// <param name="moved">Where something that is steered is now.</param>
    public void Show(Power power, IReadOnlyList<Vector3> places, int hits, float level, float strength, float turn, Vector3? moved = null)
    {
        bool line = power.Aim is Aim.Line or Aim.Way;
        Vector3[] middles = moved is { } now ? [now] : line ? [places[0]] : [.. places.Distinct()];
        while (_spots.Count < middles.Length) { var spot = new Spot(terrain, Spot.Kind.Target, colour); _spots.Add(spot); AddChild(spot); }
        for (int n = middles.Length; n < _spots.Count; n++) _spots[n].Hide();
        Visible = true;
        if (line)
        {
            var top = new Vector2(1000, 1000);
            if (power.Works == Works.Wave) top = new Vector2(Match.TopOfWave(terrain.Tides, power, hits, 0), Match.TopOfWave(terrain.Tides, power, hits + power.Lasts, power.Length)) / 1000;
            _spots[0].ShowLine(places[0], places[1], power.Aim == Aim.Way, power.Inner / 1000f, power.Outer / 1000f, level, strength, turn, top);
            return;
        }
        // What falls all over a circle has no middle where it is worst.
        float inner = power.Spread > 0 ? 3 : power.Inner / 1000f;
        for (int n = 0; n < middles.Length; n++) _spots[n].Show(middles[n], inner, power.Reach / 1000f, level, strength, turn);
    }
}
