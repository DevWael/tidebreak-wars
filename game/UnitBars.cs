using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Health bars, group numbers and warnings above the units.</summary>
public sealed partial class UnitBars(Hud hud) : HudPart(hud)
{
    private readonly int[] _group = new int[Snapshot.Capacity];
    private const int Notch = 150; // hit points for each part of a bar, so that a strong unit looks strong

    protected override void Paint(Snapshot now)
    {
        // The number of the group of each selected unit. The smallest one counts.
        Array.Fill(_group, -1);
        for (int g = 9; g >= 0; g--) foreach (int i in Battle.UnitsOf(g)) _group[i] = g;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            bool chosen = Battle.Selected.Contains(i), pointed = i == Battle.HoverUnit;
            if (!Settings.Has(Habit.HealthBars) && !chosen && now.Health[i] > (now.Kind[i] == Mover.Fixed ? 0.97f : 0.995f) && !pointed && !now.Caught[i]) continue;
            Vector3 place = Battle.PlaceOf(i) + Vector3.Up * (UnitModels.HeightOf(Battle.Match.World.Types[now.Type[i]]) + 2.2f);
            if (Battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = Battle.Camera.UnprojectPosition(place);
            if (at.X < -60 || at.Y < -20 || at.X > Size.X + 60 || at.Y > Size.Y + 20) continue;
            UnitType type = Battle.Match.World.Types[now.Type[i]];
            float health = Mathf.Clamp(now.Health[i], 0, 1);
            int parts = type.Figures > 1 ? type.Figures : Math.Clamp(type.Health / Notch, 3, 14); // of a squad one part for each man
            float wide = Math.Clamp(24 + type.Health / 60f, 30, 90), high = chosen || pointed ? 7 : 6;
            Color colour = now.Team[i] != Battle.Player ? TeamColour[1] : OfHealth(health);
            var bar = new Rect2(at.X - wide / 2, at.Y, wide, high);
            DrawRect(bar.Grow(1.5f), new Color(0, 0.02f, 0.03f, 0.8f));
            DrawRect(bar with { Size = new Vector2(wide * health, high) }, colour);
            DrawRect(bar with { Size = new Vector2(wide * health, 1.5f) }, new Color(1, 1, 1, 0.35f));
            for (int n = 1; n < parts; n++) DrawRect(new Rect2(bar.Position.X + wide * n / parts - 0.5f, bar.Position.Y, 1, high), new Color(0, 0.02f, 0.03f, 0.75f));
            if (chosen && _group[i] >= 0) { var tag = new Rect2(at.X - wide / 2 - 19, at.Y - 6, 16, 19); DrawRect(tag, new Color(Dark, 0.85f)); Plain(this, new Vector2(tag.GetCenter().X, tag.End.Y - 4), $"{_group[i]}", 17, Ink, HorizontalAlignment.Center, Title); }
            if (pointed) Name(at + new Vector2(0, -9), (now.Team[i] == Battle.Player ? "" : Battle.EnemyNation is { } nation ? nation.Name + ": " : "Enemy ") + type.Name, now.Team[i] == Battle.Player ? Ink : TeamColour[1].Lightened(0.35f));
            if (now.Caught[i] && now.Team[i] == Battle.Player && Clock % 0.8 < 0.55)
                Name(at + new Vector2(0, pointed ? -34 : -9), now.Kind[i] == Mover.Ship ? "Aground" : "Drowning", Bad);
        }

        void Name(Vector2 at, string text, Color colour) => Plate(this, at - new Vector2(Wide(text, 16, Strong) / 2, 0), text, 16, colour);
    }
}
