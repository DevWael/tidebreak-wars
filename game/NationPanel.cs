using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom: a strip with the two flags under the panel at the upper left.</summary>
public sealed partial class NationPanel(Hud hud) : HudPart(hud)
{
    private const int High = 38;

    /// <summary>How much room it takes. None in a match without countries.</summary>
    public static float HighIn(Battle battle) => battle.Nation != null && battle.EnemyNation != null ? High + 2 : 0;

    protected override void Paint(Snapshot now)
    {
        if (Battle.Nation is not { } own || Battle.EnemyNation is not { } enemy) return;
        var box = new Rect2(16, (Battle.Base != null ? ResourcePanel.Edge : ScorePanel.Edge) + 2, Battle.Base != null ? 430 : 400, High);
        Box(this, box);
        Area(box);
        Part(own, 0);
        Part(enemy, 1);

        void Part(Nation nation, int team)
        {
            var half = new Rect2(box.Position.X + 8 + team * (box.Size.X / 2 - 4), box.Position.Y + 5, box.Size.X / 2 - 12, High - 10);
            SetupScreen.DrawFlag(this, nation.Flag, new Rect2(half.Position + new Vector2(4, 1), 42, 26));
            Plain(this, half.Position + new Vector2(54, 20), nation.Name, 18, TeamColour[team], font: Strong);
            string gift = Battle.Base != null ? $" {nation.Gift}." : "";
            Button(half, _ => { }, new Tip($"{(team == 0 ? "You" : "The enemy")}: {nation.Name}", $"{nation.Specialty}.{gift}\n{(team == 0 ? "Your marks are plain blue." : "Its marks are red with dark bars, and diamonds on the small map.")}"));
        }
    }
}
