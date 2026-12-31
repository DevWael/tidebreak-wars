using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>A thin breath of steam over a crack in the ground: far less than over a vent, so that nobody takes it for one.</summary>
    public void Breathe(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 0.8f) Add(Kind.Smoke, place + new Vector3(Any(-5, 5), 0.3f, Any(-5, 5)), new Vector3(0.5f, 1.3f, 0.2f), 0.8f, 1.5f, Any(3, 5), Steam with { A = 0.20f });
    }
}
