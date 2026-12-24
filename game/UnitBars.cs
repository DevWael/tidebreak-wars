using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Health bars, group numbers and warnings above the units.</summary>
public sealed partial class UnitBars(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            bool chosen = Battle.Selected.Contains(i);
            if (!Settings.Has(Habit.HealthBars) && !chosen && now.Health[i] > 0.995f && i != Battle.HoverUnit && !now.Caught[i]) continue;
            Vector3 place = Battle.PlaceOf(i) + Vector3.Up * (UnitModels.Height[(int)now.Kind[i]] + 2.2f);
            if (Battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = Battle.Camera.UnprojectPosition(place);
            float width = now.Kind[i] == Mover.Ship ? 46 : 34, health = Mathf.Clamp(now.Health[i], 0, 1);
            DrawRect(new Rect2(at.X - width / 2 - 1, at.Y - 1, width + 2, 7), new Color(0, 0, 0, 0.7f));
            DrawRect(new Rect2(at.X - width / 2, at.Y, width * health, 5), now.Team[i] != Battle.Player ? TeamColour[1] : health > 0.6f ? Good : health > 0.3f ? Gold : Bad);
            for (int g = 0; g < 10 && chosen; g++) if (Battle.GroupMembers(g)?.Contains(i) == true) { Text(this, at + new Vector2(-width / 2 - 12, 7), $"{g}", 14, Ink); break; }
            if (now.Caught[i] && now.Team[i] == Battle.Player && Clock % 0.8 < 0.55)
                Text(this, at + new Vector2(0, -6), now.Kind[i] == Mover.Tank ? "Swamped" : "Beached", 15, Bad, HorizontalAlignment.Center);
        }
    }
}
