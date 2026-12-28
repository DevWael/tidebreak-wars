using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Survival of several persons: where each part of the next wave comes from, on the ground, in the colour of whoever has taken it. The small map has the same: Minimap.Waves.cs.</summary>
public sealed partial class SideMarks(Hud hud) : HudPart(hud)
{
    private const float Long = 46, Wide = 21, Shaft = 9;   // m
    /// <summary>How many are drawn in this picture, for the self-test.</summary>
    public int Shown { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Shown = 0;
        if (now.Winner >= 0 || now.Wave is not { Shared: not null, Fights: false } wave) return;
        for (int g = 0; g < wave.Groups.Length; g++)
        {
            WaveGroup group = wave.Groups[g];
            Vector3 from = Battle.GroundOf(group.From), home = Battle.GroundOf(Map.Home(Battle.Match.World.StartOf(group.Against), Mover.Land));
            if (Battle.SignAt(from) is not { } middle || !new Rect2(Vector2.Zero, Size).Grow(300).HasPoint(middle)) continue;
            Vector2 foot = new(from.X, from.Z), way = (new Vector2(home.X, home.Z) - foot).Normalized(), side = way.Orthogonal();
            Vector2[] shape = [foot + way * Long, foot + way * Long * 0.45f + side * Wide, foot + way * Long * 0.45f + side * Shaft, foot - way * Long * 0.5f + side * Shaft, foot - way * Long * 0.5f - side * Shaft, foot + way * Long * 0.45f - side * Shaft, foot + way * Long * 0.45f - side * Wide];
            Vector2[] seen = [.. shape.Select(p => Battle.SignAt(Battle.OnLand(p.X, p.Y))).OfType<Vector2>()];
            if (seen.Length < shape.Length) continue;
            int[] taken = Battle.TakenBy(g);
            Color colour = taken.Length > 0 ? AllyMarks.ColourOf(taken[0]) : WaveView.ColourOf(group.Kind);
            if (Geometry2D.TriangulatePolygon(seen).Length > 0) DrawColoredPolygon(seen, new Color(colour, taken.Length > 0 ? 0.42f : 0.14f));
            DrawPolyline([.. seen, seen[0]], new Color(Dark, 0.6f), 7, true);
            DrawPolyline([.. seen, seen[0]], colour, 3.4f, true);
            Icon(this, WaveView.IconOf(group.Kind), middle, 30, Ink);
            for (int n = 0; n < taken.Length; n++) AllyMarks.Flag(this, middle + new Vector2(26 + n * 26, 12), 40, AllyMarks.ColourOf(taken[n]));
            Shown++;
        }
    }
}
