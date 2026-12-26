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
        if (Sides.Many) { Signs(); return; }
        Flag(enemy, 1);

        // More than one enemy: their signs in two rows. Who is out goes dark.
        void Signs()
        {
            var box = new Rect2(map.Position.X + 122, map.Position.Y - MatchControls.High + 5, 50, 27);
            int n = 0;
            foreach (int side in Enumerable.Range(0, Sides.Count).Where(s => s != Sides.Own))
            {
                int across = Sides.Count > 5 ? 4 : 2;
                float step = across == 4 ? 12.4f : 15;
                Sides.Draw(this, box.Position + new Vector2(6 + n % across * step, 7 + n / across * 13.5f), 4.6f, side, now.Out[side] ? 0.18f : 1);
                n++;
            }
            string Players(int side) => Sides.NationsOf(side) is { Length: > 0 } nations ? string.Join(", ", nations.Select(c => c.Name)) : Sides.FullName(side);
            Button(box, _ => { }, new Tip($"You are against {Sides.Count - 1} teams", string.Join("\n", Enumerable.Range(0, Sides.Count).Where(s => s != Sides.Own).Select(s => $"{Sides.SignOf(s)}: {Players(s)}{(now.Out[s] ? ", out" : "")}"))));
        }

        void Flag(Nation nation, int team)
        {
            var box = new Rect2(map.Position.X + 78 + team * 46, map.Position.Y - MatchControls.High + 6, 38, 24);
            DrawRect(box.Grow(3), Sides.Colour(team == 0 ? Sides.Own : 1 - Sides.Own).Darkened(0.2f));
            DrawTextureRect(nation.Flag, box, false, new Color(0.80f, 0.80f, 0.78f));
            // Light from above and a brass edge, as an enamel badge.
            DrawRect(new Rect2(box.Position, box.Size.X, box.Size.Y * 0.45f), new Color(1, 1, 1, 0.10f));
            DrawRect(box, Brass.Darkened(0.15f), false, 1.6f);
            string gift = Battle.Base != null ? $" {nation.Gift}. Its own unit: {nation.OwnUnit}." : "";
            Button(box, _ => { }, new Tip($"{(team == 0 ? "You" : "The enemy")}: {nation.Name}{(team == 1 && Battle.Match.Players.Length > 2 ? " and allies" : "")}", $"{nation.Specialty}.{gift}\n{(team == 0 ? $"Your marks are plain {Sides.ColourName(Sides.Own)}." : Battle.Match.Players.Length > 2 && Battle.Match.Survival == null ? "Their marks have dark bars, and are diamonds on the small map." : $"Its marks are {Sides.ColourName(1 - Sides.Own)} with dark bars, and diamonds on the small map.")}"));
        }
    }
}
