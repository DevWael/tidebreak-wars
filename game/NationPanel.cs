using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom: the two flags beside the time of the match.</summary>
public sealed partial class NationPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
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
            var box = new Rect2(map.Position.X + 107, map.Position.Y - MatchControls.High + 7, 50, 27);
            int n = 0;
            foreach (int side in Enumerable.Range(0, Sides.Count).Where(s => s != Sides.Own))
            {
                int across = Sides.Count > 5 ? 4 : 2;
                float step = across == 4 ? 12.4f : 15;
                Sides.Draw(this, box.Position + new Vector2(6 + n % across * step, 7 + n / across * 13.5f), 4.6f, side, now.Out[side] ? 0.18f : 1);
                n++;
            }
            string Players(int side) => Sides.NationsOf(side) is { Length: > 0 } nations ? string.Join(T(", ", "list"), nations.Select(c => T(c.Name))) : Sides.FullName(side);
            Button(box, _ => { }, new Tip(P(Sides.Count - 1, $"You are against {Sides.Count - 1} team", $"You are against {Sides.Count - 1} teams"), string.Join("\n", Enumerable.Range(0, Sides.Count).Where(s => s != Sides.Own).Select(s => now.Out[s] ? T($"{Sides.SignName(s)}: {Players(s)}, out") : $"{Sides.SignName(s)}: {Players(s)}"))));
        }

        void Flag(Nation nation, int team)
        {
            int place = Language.Rtl && !Sides.Many ? 1 - team : team; // the own flag stands where reading begins
            var box = new Rect2(map.Position.X + 66 + place * 42, map.Position.Y - MatchControls.High + 9, 36, 24);
            DrawRect(box.Grow(2), Sides.Colour(team == 0 ? Sides.Own : 1 - Sides.Own).Darkened(0.45f));
            // Everybody of that side, the player himself first: two beside each other, up to four in two rows.
            Nation[] all = Sides.Many ? [nation] : [nation, .. Sides.NationsOf(team == 0 ? Sides.Own : 1 - Sides.Own).Where(n => n != nation).Take(3)];
            Color light = Hud.Mouse.DistanceTo(box.GetCenter()) < 120 ? Colors.White : new Color(0.55f, 0.58f, 0.62f);
            Vector2 part = new(all.Length > 1 ? (box.Size.X - 1) / 2 : box.Size.X, all.Length > 2 ? (box.Size.Y - 1) / 2 : box.Size.Y);
            for (int n = 0; n < all.Length; n++)
            {
                Vector2 whole = all[n].Flag.GetSize(), cut = all.Length == 2 ? new Vector2(whole.Y * part.X / part.Y, whole.Y) : whole; // the middle of it
                DrawTextureRectRegion(all[n].Flag, new Rect2(box.Position + new Vector2(n % 2, n / 2) * (part + Vector2.One), part), new Rect2((whole - cut) / 2, cut), light);
            }
            string gift = Battle.Base != null ? $" {nation.Gift}. {T($"Its own unit: {nation.OwnUnit}.")}" : "";
            string who = team == 0 ? T($"You: {nation.Name}") : Battle.Match.Players.Length > 2 ? T($"The enemy: {nation.Name} and allies") : T($"The enemy: {nation.Name}");
            Button(box, _ => { }, new Tip(who, $"{T(nation.Specialty)}.{gift}"));
        }
    }
}
