using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Health bars, group numbers and warnings above the units.</summary>
public sealed partial class UnitBars(Hud hud) : HudPart(hud)
{
    private readonly int[] _group = new int[Snapshot.Capacity];
    /// <summary>Over the building: what is happening to it, whose work it is, and for how long. It can be read from the normal height.</summary>
    private void PaintHack(Snapshot now, HackView hack)
    {
        UnitType type = Battle.Match.World.Types[now.Type[hack.Building]];
        Vector3 place = now.Place[hack.Building] + Vector3.Up * (5 + type.Wide * 0.5f);
        if (Battle.Camera.IsPositionBehind(place)) return;
        Vector2 at = Battle.Camera.UnprojectPosition(place);
        if (at.X < -80 || at.Y < -30 || at.X > Size.X + 80 || at.Y > Size.Y + 30) return;
        Color colour = hack.Ours ? Good : Danger;
        string text = hack.Done ? $"{(hack.Ours ? "Hacked by you" : "Hacked")}  {Mathf.CeilToInt(hack.Ticks / (float)Tide.TicksPerSecond)} s" : hack.Ours ? "Breaking in" : "Somebody breaks in";
        float wide = Wide(text, 16, Strong) + 34;
        var box = new Rect2(at.X - wide / 2, at.Y - 30, wide, 27);
        Part(this, box, new Color(Dark, 0.88f), hack.Done || Clock % 0.6 < 0.35 ? colour : null);
        Icon(this, "link", box.Position + new Vector2(14, 12), 17, colour);
        Plain(this, box.Position + new Vector2(27, 18), text, 16, Ink, font: Strong);
        DrawRect(new Rect2(box.Position.X + 3, box.End.Y - 5, (wide - 6) * Mathf.Clamp(hack.Part, 0, 1), 3), colour);
    }

    /// <summary>The level of a crew: one, two or three golden chevrons, one above the other, with a dark edge so that they stand out from everything.</summary>
    public static void Chevrons(CanvasItem on, Vector2 middle, int rank, float scale)
    {
        float half = 5.5f * scale, step = 4.4f * scale;
        for (int pass = 0; pass < 2; pass++)
            for (int n = 0; n < rank; n++)
            {
                float y = middle.Y + step * ((rank - 1) / 2f - n) + 2 * scale;
                on.DrawPolyline([new(middle.X - half, y), new(middle.X, y - 3.4f * scale), new(middle.X + half, y)], pass == 0 ? new Color(0, 0.02f, 0.03f, 0.9f) : new Color("ffd35c"), (pass == 0 ? 4.6f : 2.1f) * scale, true);
            }
    }

    private const int Notch = 150; // hit points for each part of a bar, so that a strong unit looks strong

    protected override void Paint(Snapshot now)
    {
        foreach (HackView hack in now.Hacks) PaintHack(now, hack);
        // The number of the group of each selected unit. The smallest one counts.
        Array.Fill(_group, -1);
        for (int g = 9; g >= 0; g--) foreach (int i in Battle.UnitsOf(g)) _group[i] = g;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            bool chosen = Battle.Selected.Contains(i), pointed = i == Battle.HoverUnit;
            bool plain = !Settings.Has(Habit.HealthBars) && !chosen && now.Health[i] > 0.995f && !pointed && !now.Caught[i] && !now.Exposed[i];
            if (plain && now.Rank[i] == 0) continue;
            Vector3 place = Battle.PlaceOf(i) + Vector3.Up * (UnitModels.HeightOf(Battle.Match.World.Types[now.Type[i]]) + 2.2f);
            if (Battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = Battle.Camera.UnprojectPosition(place);
            if (at.X < -60 || at.Y < -20 || at.X > Size.X + 60 || at.Y > Size.Y + 20) continue;
            UnitType type = Battle.Match.World.Types[now.Type[i]];
            if (now.Rank[i] > 0) Chevrons(this, plain ? at + new Vector2(0, 3) : at + new Vector2(Math.Clamp(24 + type.Health / 60f, 30, 90) / 2 + 12, 3), now.Rank[i], 1.55f);
            if (plain) continue;
            float health = Mathf.Clamp(now.Health[i], 0, 1);
            int parts = type.Figures > 1 ? type.Figures : Math.Clamp(type.Health / Notch, 3, 14); // of a squad one part for each man
            float wide = Math.Clamp(24 + type.Health / 60f, 30, 90), high = chosen || pointed ? 6 : 5;
            Color colour = now.Team[i] != Battle.Player ? TeamColour[1] : OfHealth(health);
            var bar = new Rect2(at.X - wide / 2, at.Y, wide, high);
            DrawRect(bar.Grow(1.5f), new Color(0, 0.02f, 0.03f, 0.8f));
            DrawRect(bar with { Size = new Vector2(wide * health, high) }, colour);
            DrawRect(bar with { Size = new Vector2(wide * health, 1.5f) }, new Color(1, 1, 1, 0.35f));
            for (int n = 1; n < parts; n++) DrawRect(new Rect2(bar.Position.X + wide * n / parts - 0.5f, bar.Position.Y, 1, high), new Color(0, 0.02f, 0.03f, 0.75f));
            if (chosen && _group[i] >= 0) Text(this, at + new Vector2(-wide / 2 - 11, 8), $"{_group[i]}", 15, Ink, font: Strong);
            if (pointed) Text(this, at + new Vector2(0, -7), (now.Team[i] == Battle.Player ? "" : Battle.EnemyNation is { } nation ? nation.Name + ": " : "Enemy ") + type.Name, 16, now.Team[i] == Battle.Player ? Ink : TeamColour[1].Lightened(0.25f), HorizontalAlignment.Center, Strong);
            if (now.Exposed[i] && !now.Caught[i]) Text(this, at + new Vector2(0, pointed ? -26 : -6), "Found", 15, Bad, HorizontalAlignment.Center, Strong);
            if (now.Caught[i] && now.Team[i] == Battle.Player && Clock % 0.8 < 0.55)
                Text(this, at + new Vector2(0, pointed ? -26 : -6), now.Kind[i] == Mover.Ship ? "Aground" : "Drowning", 16, Bad, HorizontalAlignment.Center, Strong);
        }
    }
}
