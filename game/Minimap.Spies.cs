using Godot;
using TidebreakWars.Rules;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

public partial class Minimap
{
    /// <summary>A spy has frozen the small map: nothing on it moves, and ice grows from its edges.</summary>
    private void PaintFrost(Snapshot now, Rect2 box)
    {
        DrawRect(box, new Color(0.62f, 0.82f, 0.95f, 0.34f));
        for (int n = 0; n < 40; n++)
        {
            float along = n / 40f, deep = 6 + 10 * (n * 7 % 5) / 4f;
            Vector2 a = box.Position + new Vector2(box.Size.X * along, 0), b = box.Position + new Vector2(0, box.Size.Y * along);
            Color ice = new(0.92f, 0.98f, 1, 0.55f);
            DrawLine(a, a + new Vector2(deep * 0.4f, deep), ice, 1.6f, true);
            DrawLine(a + new Vector2(0, box.Size.Y), a + new Vector2(-deep * 0.4f, box.Size.Y - deep), ice, 1.6f, true);
            DrawLine(b, b + new Vector2(deep, deep * 0.4f), ice, 1.6f, true);
            DrawLine(b + new Vector2(box.Size.X, 0), b + new Vector2(box.Size.X - deep, -deep * 0.4f), ice, 1.6f, true);
        }
        int left = now.Thefts.Where(t => t.What == Loot.Map && !t.Ours).Select(t => t.Left).DefaultIfEmpty(0).Max();
        Vector2 middle = box.GetCenter();
        Disc(this, middle, 26, new Color(Dark, 0.88f));
        Icon(this, Battle.SignOf(Loot.Map), middle - new Vector2(0, 5), 24, Danger);
        Plain(this, middle + new Vector2(-9, 19), T($"{Mathf.CeilToInt(left / (float)Tide.TicksPerSecond)} s"), Kit.Small, Ink);
    }
}
