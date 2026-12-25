using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom: the two flags beside the time of the match.</summary>
public sealed partial class NationPanel(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        if (Battle.Nation is not { } own || Battle.EnemyNation is not { } enemy) return;
        Rect2 map = Hud.MapRoom;
        Flag(own, 0);
        Flag(enemy, 1);

        void Flag(Nation nation, int team)
        {
            var box = new Rect2(map.Position.X + 78 + team * 46, map.Position.Y - MatchControls.High + 6, 38, 24);
            DrawRect(box.Grow(3), TeamColour[team].Darkened(0.2f));
            DrawTextureRect(nation.Flag, box, false, new Color(0.80f, 0.80f, 0.78f));
            // Light from above and a brass edge, as an enamel badge.
            DrawRect(new Rect2(box.Position, box.Size.X, box.Size.Y * 0.45f), new Color(1, 1, 1, 0.10f));
            DrawRect(box, Brass.Darkened(0.15f), false, 1.6f);
            string gift = Battle.Base != null ? $" {nation.Gift}. Its own unit: {nation.OwnUnit}." : "";
            Button(box, _ => { }, new Tip($"{(team == 0 ? "You" : "The enemy")}: {nation.Name}", $"{nation.Specialty}.{gift}\n{(team == 0 ? "Your marks are plain blue." : "Its marks are red with dark bars, and diamonds on the small map.")}"));
        }
    }
}
