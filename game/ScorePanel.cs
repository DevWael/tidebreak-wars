using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Points, vents and army size of both sides.</summary>
public sealed partial class ScorePanel(Hud hud) : HudPart(hud)
{
    private const int WideBox = 430, High = 122;

    public float Bottom => 12 + High + NationPanel.HighIn(Battle);
    /// <summary>Where the strip with the two flags goes.</summary>
    public static float Edge => 12 + High;

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base != null) return; // there the base counts, not points
        var box = new Rect2(16, 12, WideBox, Bottom - 12); // the flags stand in the same frame
        Box(this, box);
        Area(box);
        string[] name = ["YOU", "ENEMY"];
        float x = box.Position.X + 20, right = box.End.X - 20, vents = x + 74, army = vents + Math.Max(64, now.Owner.Length * 20) + 12;
        Plain(this, new Vector2(vents, box.Position.Y + 26), "VENTS", 15, Quiet, font: Title);
        Plain(this, new Vector2(army, box.Position.Y + 26), "ARMY", 15, Quiet, font: Title);
        Plain(this, new Vector2(right, box.Position.Y + 26), $"POINTS, {Battle.Match.PointsToWin:N0} WIN", 15, Quiet, HorizontalAlignment.Right, Title);
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 54 + team * 42;
            Plain(this, new Vector2(x, y), name[team], 23, TeamColour[team], font: Title);
            // A flame for each vent on the map, lit for those that this side holds.
            int held = now.Owner.Count(o => o == team);
            for (int v = 0; v < now.Owner.Length; v++) Icon(this, "vent", new Vector2(vents + 8 + v * 20, y - 8), 20, v < held ? TeamColour[team] : new Color(1, 1, 1, 0.13f));
            // Of the enemy only what is in sight is known.
            bool all = team == Battle.Player || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(army, y), $"{now.Army[team]}{(all ? "" : " seen")}", 19, new Color("c9dae2"), font: Strong);
            Plain(this, new Vector2(right, y), $"{now.Score[team]:N0}", 28, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 7, right - x, 6), now.Score[team] / (float)Battle.Match.PointsToWin, TeamColour[team]);
        }
        Button(new Rect2(box.Position, box.Size.X, High), _ => { }, new Tip($"First to {Battle.Match.PointsToWin:N0} points wins", "Each vent that a side holds earns one point a second."));
    }
}
