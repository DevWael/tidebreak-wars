using Godot;

namespace TidebreakWars.Game;

// What a base breathes while it works: small, pale and soon gone, and it gives way to everything else. BuildingLife.cs says where.
public partial class Effects
{
    /// <summary>One puff, drop or spark of a building.</summary>
    /// <param name="wide">How far around the place it may begin, in m.</param>
    internal void Breathes(BuildingLife.Breath kind, Vector3 place, Vector3 way, float size, float wide)
    {
        if (_haze.Alive > MostHaze / 4) return;
        float angle = Any(0, Mathf.Tau), far = wide * Mathf.Sqrt(_random.NextSingle());
        place += new Vector3(Mathf.Cos(angle) * far, 0, Mathf.Sin(angle) * far);
        way *= Any(0.75f, 1.25f);
        switch (kind)
        {
            case BuildingLife.Breath.Steam: Add(Kind.Smoke, place, way + Wind * 0.15f, 0.55f * size, 1.25f * size, Any(1.5f, 2.5f), new Color(0.86f, 0.88f, 0.89f, 0.34f)); break;
            case BuildingLife.Breath.Smoke: Add(Kind.Smoke, place, way + Wind * 0.2f, 0.6f * size, 1.3f * size, Any(2.2f, 3.4f), Haze with { A = 0.34f }); break;
            case BuildingLife.Breath.Ash: Add(Kind.Smoke, place, way + Wind * 0.35f, 0.7f * size, 1.9f * size, Any(3.4f, 5.0f), new Color(0.115f, 0.105f, 0.10f, 0.50f)); break;
            case BuildingLife.Breath.Foam: Add(Kind.Smoke, place, way, 0.5f * size, 1.2f * size, Any(0.8f, 1.5f), Foam with { A = 0.42f }, fly: 0.2f); break;
            case BuildingLife.Breath.Spark: Add(Kind.Spark, place, way + Around(0.7f), size, 0, Any(0.6f, 1.1f), new Color(0.55f, 0.95f, 1.5f)); break;
            default: Add(Kind.Spark, place, way + Around(1.5f), size, 0, Any(0.9f, 1.9f), Ember * 1.5f, brake: 0.7f); break;
        }
    }
}
