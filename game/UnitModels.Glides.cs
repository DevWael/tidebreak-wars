using Godot;

namespace TidebreakWars.Game;

// What hovers over its own air has nothing to hold on to: it slides on where others stop, and swings back once. docs/motion-two.md
public partial class UnitModels
{
    /// <summary>The skirt fills before it leaves and sinks together when it has stood for a moment. How far it lies lower than usual, in m.</summary>
    private static float SkirtOf(ref Heft it, float dt)
    {
        bool goes = Math.Abs(it.Speed) + Math.Abs(it.Turn) * 3 > 0.5f;
        it.Skirt = Mathf.MoveToward(it.Skirt, goes ? 1 : 0, dt * (goes ? 2.6f : 0.55f));
        return 0.20f * (1 - Mathf.SmoothStep(0, 1, it.Skirt)) - 0.05f * it.Skirt;
    }

    /// <summary>It is heavier than its brakes: in a stop the hull goes on, and at the start it stays behind. In a curve it drifts outwards.</summary>
    /// <param name="pull">How its way has changed in this picture, to the side and ahead, in m/s.</param>
    private static Vector2 Coasts(Vector2 pull, float speed, float full, float dt)
    {
        float much = 4.2f / Math.Max(3, full);
        return new Vector2(-pull.X * 0.55f, -pull.Y) * much;
    }

    /// <summary>How full of air the skirt of a hovercraft is, from 0 to 1, or 1 for whatever has none.</summary>
    public float SkirtOf(int unit) => _heft[unit].Skirt;

    /// <summary>It loses speed now.</summary>
    public bool Brakes(int unit) => Math.Abs(_heft[unit].Speed) < Math.Abs(_heft[unit].Slow);
}
