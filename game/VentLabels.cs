using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The name and state of each vent, above it.</summary>
public sealed partial class VentLabels(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 place = Battle.VentPlace(v) + Vector3.Up * 25;
            if (Battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = Battle.Camera.UnprojectPosition(place);
            Color colour = now.Owner[v] < 0 ? Ink : TeamColour[now.Owner[v]];
            Text(this, at, Battle.Match.World.Map.Vents[v].Name, 20, colour, HorizontalAlignment.Center);
            string state = now.Contested[v] ? "Contested" : now.Owner[v] == Battle.Player ? "Yours" : now.Owner[v] < 0 ? "Free" : "Enemy";
            Text(this, at + new Vector2(0, 20), state, 16, now.Contested[v] ? Gold : Quiet, HorizontalAlignment.Center);
            // The bar fills towards the side that is taking the vent.
            float capture = now.Capture[v];
            if (now.Owner[v] == 0 && capture <= -1 || now.Owner[v] == 1 && capture >= 1 || capture == 0) continue;
            DrawRect(new Rect2(at.X - 50, at.Y + 28, 100, 7), new Color(0, 0, 0, 0.6f));
            DrawRect(capture < 0 ? new Rect2(at.X + capture * 50, at.Y + 28, -capture * 50, 7) : new Rect2(at.X, at.Y + 28, capture * 50, 7), TeamColour[capture < 0 ? 0 : 1]);
        }
    }
}
