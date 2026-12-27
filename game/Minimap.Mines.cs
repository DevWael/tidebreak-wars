using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Mines on the small map: a small dot in the colour of whoever laid it, and a red cross for one of the enemy.
public sealed partial class Minimap
{
    private void PaintMines(Snapshot now, Vector2 corner, Vector2 scale)
    {
        foreach (MineView mine in now.Mines)
        {
            Vector2 at = corner + new Vector2(mine.Place.X, mine.Place.Z) * scale;
            if (mine.Friend)
            {
                DrawCircle(at, 3.2f, Edge, true, -1, true);
                DrawCircle(at, 2.1f, Sides.ColourOf(mine.Player).Lightened(0.35f), true, -1, true);
                continue;
            }
            foreach ((Color colour, float wide) in (ReadOnlySpan<(Color, float)>)[(Edge, 3.6f), (Look.Danger, 1.7f)])
            {
                DrawLine(at - new Vector2(2.6f, 2.6f), at + new Vector2(2.6f, 2.6f), colour, wide, true);
                DrawLine(at - new Vector2(2.6f, -2.6f), at + new Vector2(2.6f, -2.6f), colour, wide, true);
            }
        }
    }
}
