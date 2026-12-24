using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Points, vents and army size of both sides.</summary>
public sealed partial class ScorePanel(Hud hud) : HudPart(hud)
{
    private const int WideBox = 400, High = 112;

    public float Bottom => 12 + High + NationPanel.HighIn(Battle);
    /// <summary>Where the strip with the two flags goes.</summary>
    public static float Edge => 12 + High;

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base != null) return; // there the base counts, not points
        var box = new Rect2(16, 12, WideBox, High);
        Box(this, box);
        Area(box);
        string[] name = ["YOU", "ENEMY"];
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 35 + team * 45, x = box.Position.X + 20, right = box.End.X - 20;
            Plain(this, new Vector2(x, y), name[team], 23, TeamColour[team], font: Title);
            // A flame for each vent on the map, lit for those that this side holds.
            int held = now.Owner.Count(o => o == team);
            for (int v = 0; v < now.Owner.Length; v++) Icon(this, "vent", new Vector2(x + 86 + v * 21, y - 8), 20, v < held ? TeamColour[team] : new Color(1, 1, 1, 0.13f));
            Icon(this, "tank", new Vector2(x + 190, y - 7), 20, Quiet);
            // Of the enemy only what is in sight is known.
            bool all = team == Battle.Player || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(x + 206, y), $"{now.Army[team]}{(all ? "" : " in sight")}", 19, new Color("c9dae2"), font: Strong);
            Plain(this, new Vector2(right, y), $"{now.Score[team]}", 27, Ink, HorizontalAlignment.Right, Title);
            var bar = new Rect2(x, y + 7, right - x, 6);
            Bar(this, bar, now.Score[team] / (float)Battle.Match.PointsToWin, TeamColour[team]);
        }
        Button(box, _ => { }, new Tip($"First to {Battle.Match.PointsToWin} points wins", "Each vent that a side holds earns one point a second."));
    }
}
