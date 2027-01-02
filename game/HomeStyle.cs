namespace TidebreakWars.Game;

/// <summary>What lies about on the ground of a base, for each coast. What is painted there is in ground_home.gdshaderinc.</summary>
/// <param name="Number">Of its row in the tables of ground_home.gdshaderinc.</param>
/// <param name="Ditches">How many lie side by side in a base.</param>
public sealed record HomeStyle(int Number, int Ditches, HomeStyle.Lies[] Things)
{
    /// <summary>The ground has cracks with fire in them, instead of foot paths.</summary>
    public bool Fire { get; init; }

    /// <summary>How thick grass stands from near on ground that carries none elsewhere, 0 to 1.</summary>
    public float Grass { get; init; } = 0.5f;

    /// <summary>How much of the grass from near is straw and not green, 0 to 1.</summary>
    public float Straw => Number switch { 7 or 8 or 10 => 0.72f, 2 or 12 => 0.5f, 3 or 5 => 0.45f, 4 => 0.55f, _ => 0.12f };

    /// <param name="Shape">A shape of LandShapes, or a plant of Flora.</param>
    /// <param name="Many">In a base.</param>
    /// <param name="Room">m around it in which nothing else stands.</param>
    /// <param name="Together">Up to so many stand beside it.</param>
    /// <param name="Rim">How far out it begins, 0 in the middle and 1 at the edge.</param>
    /// <param name="Loose">-1: anywhere. 0: in half of the places. Things that belong together lie together.</param>
    /// <param name="Group">How wide such a place is, in m.</param>
    /// <param name="Low">Not on lower ground than this, in m.</param>
    /// <param name="Sink">How deep it lies in the ground at size 1, in m.</param>
    public readonly record struct Lies(string Shape, int Many, float Small, float Large, float Room = 1, int Together = 0, float Rim = 0, float Loose = -0.1f, float Group = 34, float Low = 3.4f, float Sink = 0, float Shade = 1);

    private static readonly Lies _stones = new("stones", 16, 0.7f, 1.3f, 1.2f, 1), _boulder = new("boulder", 14, 0.16f, 0.36f, 0.9f, 3, 0.4f, 0, Sink: 0.5f);

    private static readonly Dictionary<string, HomeStyle> _all = new()
    {
        ["bay"] = new(0, 0, [new("shrub", 44, 0.42f, 0.8f, 1.2f, 4, 0.4f, 0), _stones, _boulder with { Many = 10 }, new("ferns", 40, 0.8f, 1.2f, 0.8f, 2, 0.4f)]),
        ["coral"] = new(1, 0, [new("palm", 22, 0.62f, 0.95f, 1.6f, 3, 0.55f), new("shrub", 52, 0.4f, 0.75f, 1.1f, 3, 0.4f, 0), new("drift", 8, 0.7f, 1.1f, 1.6f, 0, 0.5f), _stones with { Many = 10 }]),
        ["ember"] = new(2, 0, [_boulder with { Many = 60, Large = 0.46f, Shade = 0.42f, Loose = 0.05f, Together = 4 }, _stones with { Many = 26, Shade = 0.55f }, new("shrub", 18, 0.4f, 0.7f, 1.1f, 2, 0.45f, 0)]) { Grass = 0.16f, Fire = true },
        ["estuary"] = new(3, 0, [new("shrub", 44, 0.42f, 0.8f, 1.2f, 4, 0.4f, 0), new("ferns", 24, 0.8f, 1.2f, 0.8f, 2, 0.4f), new("larch", 7, 0.5f, 0.8f, 2, 1, 0.8f), new("stump", 8, 0.8f, 1.1f, 1.2f, 1, 0.5f), _stones, _boulder with { Many = 8 }]) { Grass = 0.6f },
        ["fjords"] = new(4, 0, [_boulder with { Many = 44, Large = 0.5f, Together = 4 }, _stones with { Many = 26 }, new("shrub", 60, 0.4f, 0.75f, 1.1f, 4, 0.35f, 0)]),
        ["great-delta"] = new(5, 0, [new("palm", 6, 0.62f, 0.9f, 1.6f, 1, 0.8f), new("shrub", 14, 0.4f, 0.7f, 1.1f, 2, 0.5f, 0), new("stook", 16, 0.8f, 1.1f, 1.4f, 3, 0.5f, 0.05f), new("jars", 3, 0.9f, 1.1f, 1.6f, 0, 0.6f)]) { Grass = 0.45f },
        ["malacca"] = new(6, 0, [new("palm", 7, 0.62f, 0.92f, 1.6f, 1, 0.78f), new("shrub", 40, 0.4f, 0.8f, 1.1f, 4, 0.38f, 0), new("ferns", 26, 0.9f, 1.3f, 0.8f, 3, 0.4f), _stones with { Many = 8 }]),
        ["nile-delta"] = new(7, 0, [new("shrub", 34, 0.38f, 0.75f, 1.1f, 3, 0.38f, 0), _stones with { Many = 24 }, _boulder with { Many = 10 }, new("jars", 3, 0.9f, 1.1f, 1.6f, 0, 0.6f)]) { Grass = 0.2f },
        ["salt-coast"] = new(8, 0, [new("shrub", 40, 0.38f, 0.75f, 1.1f, 3, 0.38f, 0), _stones with { Many = 24 }, _boulder with { Many = 12 }]) { Grass = 0.2f },
        ["storm-coast"] = new(9, 0, [_boulder with { Many = 34, Together = 3 }, _stones with { Many = 20 }, new("shrub", 40, 0.4f, 0.78f, 1.1f, 4, 0.35f, 0), new("ferns", 20, 0.8f, 1.2f, 0.8f, 2, 0.4f)]),
        ["cranes"] = new(11, 0, [new("crates", 9, 0.8f, 1.1f, 2.0f, 2, 0.6f), new("logs", 4, 0.9f, 1, 2.2f, 0, 0.7f), _stones with { Many = 24 }, _boulder with { Many = 10 }, new("shrub", 46, 0.4f, 0.8f, 1.1f, 4, 0.38f, 0), new("reeds", 14, 0.5f, 0.8f, 0.9f, 3, 0.5f, -0.2f)]),
        ["sunken"] = new(10, 0, [new("sunk-drums", 7, 0.34f, 0.52f, 4.2f, 0, 0.42f, -1, Sink: 0.45f), new("sunk-column", 7, 0.24f, 0.40f, 1.7f, 2, 0.66f, -1, Sink: 0.4f), new("shrub", 52, 0.36f, 0.75f, 1.1f, 4, 0.36f, 0), _stones with { Many = 34 }, _boulder with { Many = 26, Shade = 1.1f }, new("jars", 3, 0.9f, 1.1f, 1.6f, 0, 0.6f)]) { Grass = 0.3f },
        ["wadden-sea"] = new(11, 3, [new("reeds", 26, 0.5f, 0.8f, 0.9f, 3, 0.4f, -0.2f), new("shrub", 22, 0.4f, 0.75f, 1.1f, 3, 0.42f, 0), new("stakes", 5, 0.8f, 1, 2.4f, 0, 0.7f), _stones with { Many = 6 }]),
        ["white-sea"] = new(12, 0, [_boulder with { Many = 26 }, new("shrub", 20, 0.4f, 0.7f, 1.1f, 2, 0.4f, 0), new("stump", 8, 0.8f, 1.1f, 1.2f, 1, 0.5f), new("logs", 3, 0.9f, 1, 2.2f, 0, 0.7f)]) { Grass = 0.08f },
    };

    public static HomeStyle Of(string map) => _all.GetValueOrDefault(Rules.MapFile.Alike(map)) ?? _all["storm-coast"];
}
