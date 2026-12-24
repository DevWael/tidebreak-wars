using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Points, vents and army size of both sides.</summary>
public sealed partial class ScorePanel(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        var box = new Rect2(20, 14, 400, 118);
        Box(this, box);
        Area(box);
        string[] name = ["You", "Enemy"];
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 34 + team * 46;
            int held = now.Owner.Count(o => o == team);
            Text(this, new Vector2(36, y), name[team], 22, TeamColour[team]);
            Text(this, new Vector2(404, y), $"{now.Score[team]}", 24, Ink, HorizontalAlignment.Right);
            Text(this, new Vector2(118, y), $"{held} {(held == 1 ? "vent" : "vents")} · {now.Army[team]} {(team == Battle.Player || now.Open ? "units" : "in sight")}", 18, Quiet);
            DrawRect(new Rect2(36, y + 9, 368, 8), new Color(1, 1, 1, 0.12f));
            DrawRect(new Rect2(36, y + 9, 368 * Math.Min(1, now.Score[team] / (float)Battle.Match.PointsToWin), 8), TeamColour[team]);
        }
        Text(this, new Vector2(22, 158), $"First to {Battle.Match.PointsToWin} points wins. Each vent you hold earns 1 point a second.", 17, Quiet);
        Text(this, new Vector2(Size.X - 20, 36), "Esc: pause and keys", 17, Quiet, HorizontalAlignment.Right);
    }
}
