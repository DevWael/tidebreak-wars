using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival: an arrow for each part of the wave that comes, from where it starts towards whom it goes for.
public sealed partial class Minimap
{
    private const int ArrowsStay = 25 * Tide.TicksPerSecond; // after it has started: then the units themselves show it

    private readonly List<(Vector2 Middle, int Group)> _arrows = [];
    /// <summary>The arrows of the wave and what they stand for, when several persons can share them out.</summary>
    public IReadOnlyList<(Vector2 Middle, int Group)> Arrows => _arrows;
    private int ArrowAt(Vector2 point) => Battle.CanTakeSides && _arrows.Count > 0 && _arrows.MinBy(a => a.Middle.DistanceTo(point)) is var near && near.Middle.DistanceTo(point) < 15 ? near.Group : -1;

    private void PaintWave(Snapshot now, WaveView wave, Vector2 corner, Vector2 scale)
    {
        _arrows.Clear();
        if (now.Winner >= 0 || wave.Fights && Survival.Longest - wave.Ticks > ArrowsStay) return;
        float beat = 0.75f + 0.25f * Mathf.Sin((float)Clock * (wave.Ticks < 15 * Tide.TicksPerSecond || wave.Fights ? 8 : 3));
        for (int g = 0; g < wave.Groups.Length; g++)
        {
            WaveGroup group = wave.Groups[g];
            Vector2 from = corner + new Vector2(Map.CentreX(group.From), Map.CentreY(group.From)) / 1000 * scale;
            int home = Map.Home(Battle.Match.World.StartOf(group.Against), Mover.Land);
            // Two from the same place lie beside each other, so that each can be clicked.
            while (wave.Shared != null && _arrows.Exists(a => a.Middle.DistanceTo(from) < 15)) from += new Vector2(0, 17);
            Vector2 way = (corner + new Vector2(Map.CentreX(home), Map.CentreY(home)) / 1000 * scale - from).Normalized(), side = way.Orthogonal();
            Vector2 tip = from + way * 17;
            Vector2[] arrow = [tip, from + way * 5 + side * 8, from + way * 5 + side * 3.2f, from - way * 9 + side * 3.2f, from - way * 9 - side * 3.2f, from + way * 5 - side * 3.2f, from + way * 5 - side * 8];
            if (wave.Shared == null)
            {
                DrawPolyline([.. arrow, arrow[0]], new Color(0, 0, 0, 0.8f), 4, true);
                DrawColoredPolygon(arrow, new Color(WaveView.ColourOf(group.Kind), beat));
                continue;
            }
            // Somebody has taken it: it is filled with his colour and stands still. Each further one is a dot behind it.
            _arrows.Add((from + way * 4, g));
            int[] taken = Battle.TakenBy(g);
            bool hot = Hud.Mouse.DistanceTo(from + way * 4) < 15;
            DrawPolyline([.. arrow, arrow[0]], new Color(0, 0, 0, 0.85f), 6, true);
            // A free one is hollow, with an edge as its key in the panel: a colour inside is always a person.
            DrawPolyline([.. arrow, arrow[0]], taken.Length > 0 ? Ink : new Color(Gold, beat), 3.4f, true);
            Color inside = taken.Length > 0 ? Sides.ColourOf(taken[0]) : Dark;
            DrawColoredPolygon(arrow, hot ? inside.Lerp(Ink, 0.4f) : inside);
            for (int n = 1; n < taken.Length; n++)
            {
                Vector2 dot = from - way * (5 + 9 * n);
                DrawCircle(dot, 5, Ink, true, -1, true);
                DrawCircle(dot, 3.6f, Sides.ColourOf(taken[n]), true, -1, true);
            }
        }
    }
}
