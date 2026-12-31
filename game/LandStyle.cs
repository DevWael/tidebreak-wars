namespace TidebreakWars.Game;

/// <summary>What people grow, build and leave lying about on a coast. A map without a line takes the first one that fits its ground.</summary>
/// <param name="Tilled">How much of the free land is worked, 0 to 1.</param>
/// <param name="Long">Of a block of fields, in m.</param>
/// <param name="Wide">Of a field about.</param>
/// <param name="Least">A field with less than this times this is not worth it.</param>
/// <param name="Strip">Grass between two fields.</param>
/// <param name="Hay">How it stands on the field.</param>
/// <param name="Gaps">How much of the borders is missing.</param>
/// <param name="Homes">For names of the map files: the houses that may stand there, all of the same ground.</param>
/// <param name="Church">Instead of which house, and what.</param>
/// <param name="Yard">What stands around a house.</param>
/// <param name="Coast">What lies on the beach before a village.</param>
public sealed record LandStyle(float Tilled, float Long, float Wide, float Least, float Strip, string Hay, float Gaps, (Crop Crop, float Weight, float Near)[] Crops, Dictionary<string, string[]> Homes, (string Instead, string Shape)[] Church, string[] Yard, string[] Garden, string[] Coast, bool Poles = true)
{
    private static readonly Dictionary<string, string[]> _west = new() { ["norman-a"] = ["a1", "a2", "a3", "a4"], ["norman-b"] = ["b1", "b2", "b3"], ["farmhouse"] = ["f1", "f2"], ["fishing-hut"] = ["h1", "h2", "h3"] };

    private static readonly LandStyle _granite = new(0.80f, 96, 46, 17, 2.4f, "bale", 0.05f,
        [(Crop.Hay, 2.2f, 1), (Crop.Wheat, 2.0f, 0.8f), (Crop.Pasture, 2.2f, 1), (Crop.Ploughed, 1.1f, 0.8f), (Crop.Young, 1.5f, 1), (Crop.Stubble, 1.2f, 0.7f), (Crop.Greens, 0.8f, 3), (Crop.Rape, 0.5f, 0.3f), (Crop.Orchard, 0.8f, 2.2f)],
        _west, [("norman-b", "church"), ("farmhouse", "church")],
        ["outhouse", "coop", "washing", "crates", "cart", "bench", "logs", "hives", "trough", "stones"], ["garden", "beans", "garden", "glasshouse"], ["boat", "boat-blue", "boat-over", "nets", "pots", "netrack", "crates", "boat"]);

    private static readonly Dictionary<string, LandStyle> _all = new() { ["storm-coast"] = _granite, ["bay"] = _granite with { Long = 110, Wide = 50, Tilled = 0.92f } };

    public static LandStyle Of(string map) => _all.GetValueOrDefault(map) ?? _granite;
    /// <summary>Whether this coast has its own things already.</summary>
    public static bool Knows(string map) => _all.ContainsKey(map);

    /// <param name="home">How far it is to the next house, in m: vegetables grow near to it.</param>
    public Crop Choose(float luck, float home, float size)
    {
        float Weight((Crop Crop, float Weight, float Near) c) => c.Weight * (home < 70 ? c.Near : c.Near > 2 ? 0.4f : 1) * (c.Crop == Crop.Greens && size > 2400 ? 0.2f : 1);
        float at = luck * Crops.Sum(Weight);
        foreach (var crop in Crops) if ((at -= Weight(crop)) <= 0) return crop.Crop;
        return Crops[0].Crop;
    }

    /// <summary>What stands around a field, or nothing.</summary>
    public string? BorderOf(Crop crop, float luck, bool wild) => crop switch
    {
        Crop.Pasture => luck < 0.6f ? "fence" : wild ? "wall" : "hedge",
        Crop.Paddy or Crop.Rice or Crop.RiceGold or Crop.Salt => null,
        Crop.Orchard => wild ? "wall" : "hedge",
        Crop.Greens => luck < 0.5f ? "fence" : null,
        _ => luck < 0.22f ? null : wild ? "wall" : "hedge",
    };
}
