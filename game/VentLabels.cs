using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small plate above each vent: its name, who holds it, and who is taking it.</summary>
public sealed partial class VentLabels(Hud hud) : HudPart(hud)
{
    /// <summary>Where the plates stand now. The lines at the mouse keep clear of them.</summary>
    public IReadOnlyList<Rect2> Boxes => _boxes;
    private readonly List<Rect2> _boxes = [];

    protected override void Paint(Snapshot now)
    {
        _boxes.Clear();
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 foot = Battle.VentPlace(v), place = foot + Vector3.Up * (now.Contested[v] || Math.Abs(now.Capture[v]) is > 0 and < 1 ? 46 : 34); // room for the units that fight for it
            if (Battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = Battle.Camera.UnprojectPosition(place), ground = Battle.Camera.UnprojectPosition(foot + Vector3.Up * 6);
            if (!new Rect2(Vector2.Zero, Size).HasPoint(ground)) continue; // a vent out of sight needs no name
            int owner = now.Owner[v];
            Color colour = owner < 0 ? Ink : TeamColour[owner];
            float capture = now.Capture[v];
            bool changes = capture != 0 && !(owner == 0 && capture <= -1) && !(owner == 1 && capture >= 1);
            string name = Battle.Match.World.Map.Vents[v].Name.ToUpper();
            string state = now.Contested[v] ? "Contested" : changes ? capture < 0 == (Battle.Player == 0) ? "You are taking it" : "The enemy is taking it" : owner == Battle.Player ? "Yours" : owner < 0 ? "Free" : "Enemy";
            float wide = Math.Max(Wide(name, 18, Title), Wide(state, 16)) + 46;
            var box = new Rect2(at.X - wide / 2, at.Y - 30, wide, changes || now.Contested[v] ? 52 : 44);
            // The whole name stays on the screen, and never half under a panel.
            box.Position = box.Position.Clamp(new Vector2(8, 8), Size - box.Size - new Vector2(8, 8));
            if (Hud.IsUnderPanel(box)) continue;
            _boxes.Add(box);
            DrawLine(new Vector2(box.GetCenter().X, box.End.Y), ground, new Color(colour, 0.6f), 2, true);
            Color edge = now.Contested[v] && Clock % 0.5 < 0.25 ? Gold : colour;
            Part(this, box, new Color(Dark, 0.80f), new Color(edge, owner < 0 && !now.Contested[v] ? 0.35f : 0.85f), 1.4f);
            Corners(this, box);
            Icon(this, "vent", new Vector2(box.Position.X + 18, box.Position.Y + 21), 25, owner < 0 ? new Color(Ink, 0.55f) : colour);
            Plain(this, box.Position + new Vector2(35, 19), name, 18, Ink, font: Title);
            Plain(this, box.Position + new Vector2(35, 36), state, 16, now.Contested[v] ? Gold : Quiet);
            if (!changes && !now.Contested[v]) continue;
            // The bar fills towards the side that is taking the vent.
            var bar = new Rect2(box.Position.X + 6, box.End.Y - 9, wide - 12, 5);
            DrawRect(bar, new Color(1, 1, 1, 0.14f));
            float middle = bar.GetCenter().X, half = bar.Size.X / 2;
            DrawRect(capture < 0 ? new Rect2(middle + capture * half, bar.Position.Y, -capture * half, 5) : new Rect2(middle, bar.Position.Y, capture * half, 5), TeamColour[capture < 0 ? 0 : 1]);
            DrawRect(new Rect2(middle - 0.75f, bar.Position.Y - 1, 1.5f, 7), new Color(1, 1, 1, 0.6f));
        }
    }
}
