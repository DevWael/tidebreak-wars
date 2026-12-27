using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// King of the harbour: a round plate with an anchor that is larger than all others, and a ring that beats where it moves to.
public sealed partial class Minimap
{
    /// <summary>Where the harbour that counts lies on the screen, for the self-test.</summary>
    public Vector2? HarbourSpot { get; private set; }

    private void PaintHarbour(HarbourView harbour, Vector2 corner, Vector2 scale)
    {
        Vector2 Of(int cell) => corner + new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000 * scale;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 5);
        Vector2 at = Of(harbour.Cell);
        HarbourSpot = at;
        Color side = harbour.Holder < 0 ? new Color("f4f1e2") : Sides.Colour(harbour.Holder);
        bool blinks = harbour.Contested && Clock % 0.6 < 0.3;
        DrawCircle(at, 15, new Color("0a141b"), true, -1, true);
        DrawCircle(at, 13, harbour.Holder < 0 ? new Color("33454f") : side, true, -1, true);
        DrawArc(at, 13.5f, 0, Mathf.Tau, 40, blinks ? Look.Gold : side.Lightened(0.35f), 2.2f, true);
        Look.Icon(this, "anchor", at, 19, harbour.Holder < 0 ? side : new Color("07131c"));
        if (harbour.Next < 0) return;
        Vector2 next = Of(harbour.Next), way = (next - at).Normalized();
        DrawDashedLine(at + way * 18, next - way * 16, new Color(Look.Gold, 0.8f), 2, 6, true, true);
        DrawCircle(next, 13, new Color("0a141b", 0.8f), true, -1, true);
        DrawArc(next, 12 + 3 * beat, 0, Mathf.Tau, 40, new Color(Look.Gold, 1 - 0.4f * beat), 2, true);
        Look.Icon(this, "anchor", next, 16, Look.Gold);
    }
}
