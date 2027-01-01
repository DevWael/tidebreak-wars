using Godot;

namespace TidebreakWars.Game;

// What a great blow throws up far from its place: Battle.Felt.cs. All of it is made of the same few puffs as everything else.
public partial class Effects
{
    /// <summary>One piece of the line of dust that runs over the land with the front of a blast.</summary>
    /// <param name="thin">1 where it begins, 0 where it dies away.</param>
    public void Front(Vector3 place, Vector3 way, float size, float thin) =>
        Add(Kind.Smoke, place + Vector3.Up * 0.8f * size, way * Any(9, 15) + Vector3.Up * Any(1.5f, 5) * size, Any(1.3f, 2.1f) * size, 2.4f * size, Any(0.7f, 1.3f), DustOf(place) with { A = 0.25f + 0.45f * thin });

    /// <summary>One puff of steam that is let off.</summary>
    public void Hiss(Vector3 place, Vector3 way, float size) => Add(Kind.Smoke, place + Around(0.4f), way, 0.8f * size, 1.7f * size, Any(0.8f, 1.5f), Billow);

    /// <summary>A flake of ash that sails down.</summary>
    public void Flake(Vector3 place) =>
        Add(Kind.Smoke, place, new Vector3(Any(-0.6f, 0.6f), -Any(2.6f, 3.8f), Any(-0.6f, 0.6f)), Any(0.20f, 0.42f), 0, Any(4.5f, 7), new Color(0.30f, 0.29f, 0.28f, 1) * Any(0.6f, 1.2f), brake: 0.1f);
}
