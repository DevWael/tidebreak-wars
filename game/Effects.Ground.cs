using Godot;

namespace TidebreakWars.Game;

// The smoke over what lies on ground and water: see Scars.cs and WaterMarks.cs.
public partial class Effects
{
    /// <summary>A thin breath out of a new crater.</summary>
    public void Reek(Vector3 place, float radius) =>
        Add(Kind.Smoke, place + new Vector3(Any(-0.5f, 0.5f) * radius, 0.2f, Any(-0.5f, 0.5f) * radius), Vector3.Up * Any(0.2f, 1), 0.35f + radius * 0.14f, 0.7f + radius * 0.10f, Any(1.6f, 2.8f), Haze with { A = 0.20f });

    /// <summary>Thick black smoke over burning oil.</summary>
    public void OilSmoke(Vector3 place, float size) =>
        Add(Kind.Smoke, place + new Vector3(Any(-0.6f, 0.6f) * size, 1.4f * size, Any(-0.6f, 0.6f) * size), Vector3.Up * Any(1.5f, 3) + Around(0.4f), 0.65f * size, 0.9f + 0.35f * size, Any(3, 4.6f), Soot with { A = 0.62f });
}
