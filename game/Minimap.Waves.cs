using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival: an arrow for each part of the wave that comes, from where it starts towards whom it goes for.
public sealed partial class Minimap
{
    private const int ArrowsStay = 25 * Tide.TicksPerSecond; // after it has started: then the units themselves show it

    private void PaintWave(Snapshot now, WaveView wave, Vector2 corner, Vector2 scale)
    {
        if (now.Winner >= 0 || wave.Fights && Survival.Longest - wave.Ticks > ArrowsStay) return;
        float beat = 0.75f + 0.25f * Mathf.Sin((float)Clock * (wave.Ticks < 15 * Tide.TicksPerSecond || wave.Fights ? 8 : 3));
        foreach (WaveGroup group in wave.Groups)
        {
            Vector2 from = corner + new Vector2(Map.CentreX(group.From), Map.CentreY(group.From)) / 1000 * scale;
            int home = Map.Home(Battle.Match.World.StartOf(group.Against), Mover.Land);
            Vector2 way = (corner + new Vector2(Map.CentreX(home), Map.CentreY(home)) / 1000 * scale - from).Normalized(), side = way.Orthogonal();
            Vector2 tip = from + way * 17;
            Vector2[] arrow = [tip, from + way * 5 + side * 8, from + way * 5 + side * 3.2f, from - way * 9 + side * 3.2f, from - way * 9 - side * 3.2f, from + way * 5 - side * 3.2f, from + way * 5 - side * 8];
            DrawPolyline([.. arrow, arrow[0]], new Color(0, 0, 0, 0.8f), 4, true);
            DrawColoredPolygon(arrow, new Color(WaveView.ColourOf(group.Kind), beat));
        }
    }
}
