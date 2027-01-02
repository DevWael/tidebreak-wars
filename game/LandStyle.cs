namespace TidebreakWars.Game;

/// <summary>Where a thing belongs. Flat: where the sea goes away twice a day. Beach: it swims when the sea comes. Shore: just above the highest water.</summary>
public enum LandSpot { Village, Meadow, Flat, Beach, Water, Ditch, Outside, Landing, Shore }

/// <summary>What people grow, build and leave lying about on a coast. A coast that was drawn or conquered takes the line of the one it is like.</summary>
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
    private static readonly Dictionary<string, string[]> _west = new() { ["norman-a"] = ["a1", "a2", "a3", "a4"], ["norman-b"] = ["b1", "b2", "b3"], ["farmhouse"] = ["f1", "f2"], ["fishing-hut"] = ["h1", "h2", "h3"], ["house-a"] = ["a1", "a2", "a3", "a4"], ["house-b"] = ["b1", "b2", "b3"], ["house-c"] = ["b2", "b3", "a3"] };

    private static readonly LandStyle _granite = new(0.80f, 96, 46, 17, 2.4f, "bale", 0.01f,
        [(Crop.Hay, 2.2f, 1), (Crop.Wheat, 2.0f, 0.8f), (Crop.Pasture, 2.2f, 1), (Crop.Ploughed, 1.1f, 0.8f), (Crop.Young, 1.5f, 1), (Crop.Stubble, 1.2f, 0.7f), (Crop.Greens, 0.8f, 3), (Crop.Rape, 0.5f, 0.3f), (Crop.Orchard, 0.8f, 2.2f)],
        _west, [("norman-b", "church"), ("farmhouse", "church")],
        ["outhouse", "coop", "washing", "crates", "cart", "bench", "logs", "hives", "trough", "stones"], ["garden", "beans", "garden", "glasshouse"], ["boat", "boat-blue", "boat-over", "nets", "pots", "netrack", "crates", "boat"]);

    private static readonly LandStyle _wooden = new(0.66f, 88, 42, 16, 2.6f, "hayrack", 0.02f,
        [(Crop.Hay, 3.4f, 1.2f), (Crop.Pasture, 2.6f, 1), (Crop.Young, 1.2f, 1), (Crop.Greens, 0.8f, 3), (Crop.Ploughed, 0.7f, 0.8f), (Crop.Stubble, 0.6f, 0.7f)],
        new() { ["fishing-hut"] = ["n1", "n2", "n3", "n4", "n5"], ["farmhouse"] = ["n6", "n7"], ["norman-a"] = ["n1", "n2", "n4"], ["norman-b"] = ["n6", "n7"], ["house-a"] = ["n1", "n2", "n4"], ["house-b"] = ["n6", "n7"], ["house-c"] = ["n6", "n2"] }, [("farmhouse", "n8"), ("norman-b", "n8")],
        ["logs", "logs", "outhouse", "coop", "washing", "crates", "sledge", "hives", "cart", "stones"], ["garden", "beans", "garden"], ["boat", "boat-blue", "boat-over", "fishrack", "fishrack", "nets", "crates", "boat"]);

    private static readonly LandStyle _rice = new(0.94f, 72, 25, 11, 0.4f, "stook", 0.03f,
        [(Crop.Rice, 3.6f, 1), (Crop.Paddy, 2.2f, 1), (Crop.RiceGold, 1.6f, 1), (Crop.Greens, 0.8f, 3), (Crop.Orchard, 0.9f, 2.4f), (Crop.Pasture, 0.4f, 1), (Crop.Stubble, 0.4f, 1)],
        new() { ["fishing-hut"] = ["s1", "s2", "s3", "s9"], ["farmhouse"] = ["s8", "s5"], ["house-a"] = ["s4", "s2", "s3"], ["house-b"] = ["s5", "s8"], ["house-c"] = ["s6", "s4"], ["delta-house"] = ["s4", "s1", "s2", "s3", "s9"] }, [("house-b", "s7"), ("farmhouse", "s7"), ("house-c", "s7")],
        ["jars", "jars", "drying", "coop", "washing", "crates", "bench", "shelter", "cart"], ["garden", "beans", "garden", "beans"], ["long-boat", "boat", "long-boat", "nets", "drying", "netrack", "pots", "boat-over"]) { Oven = "oven", Doorstep = ["jars", "flowerpots", "grain", "tea", "handcart", "sacks"], Around = "bamboo", Canopies = ["canopy-b"], Tree = "palm" };

    private static readonly LandStyle _palms = new(0.40f, 66, 27, 12, 1.4f, "stook", 0.03f,
        [(Crop.Young, 2.2f, 1), (Crop.Greens, 1.6f, 2.2f), (Crop.Wheat, 1.8f, 1), (Crop.Orchard, 1.8f, 2.2f), (Crop.Hay, 1.0f, 1), (Crop.Ploughed, 1.0f, 1), (Crop.Pasture, 0.7f, 0.8f)],
        new() { ["house-a"] = ["d1", "d2", "d3"], ["house-b"] = ["d4", "d5"], ["house-c"] = ["d5", "d2", "d1"], ["delta-house"] = ["d1", "d2", "d3", "d5"], ["farmhouse"] = ["d5", "d3"], ["fishing-hut"] = ["d1", "d3"] }, [("house-c", "d6"), ("house-b", "d6"), ("delta-house", "d6")],
        ["jars", "jars", "shelter", "bench", "crates", "washing", "cart", "coop"], ["garden", "beans", "shelter"], ["long-boat", "boat", "boat-blue", "nets", "drying", "netrack", "crates"]) { Oven = "oven", Doorstep = ["jars", "tea", "rugs", "grain", "handcart", "sacks"], Around = "mudwall", Canopies = ["canopy", "canopy-b"], Tree = "palm" };

    private static readonly Dictionary<string, LandStyle> _all = new()
    {
        ["storm-coast"] = _granite with { Around = "wall", Vines = 0.35f, Homes = new(_west) { ["norman-a"] = ["storm1", "a1", "a3", "storm4"], ["norman-b"] = ["storm2", "b1", "b3"], ["farmhouse"] = ["storm3", "f1"], ["fishing-hut"] = ["storm4", "storm1", "h3", "h2"] }, Known = [("bakery", 10, LandSpot.Village, 2.0f), ("footbridge", 12, LandSpot.Ditch, 3), ("flock", 6, LandSpot.Meadow, 3)] },
        ["cranes"] = _granite with { Church = [], Known = [("rolls", 10, LandSpot.Village, 2.0f), ("flock", 10, LandSpot.Meadow, 3), ("jetty", 5, LandSpot.Landing, 3)], Long = 120, Wide = 42, Tilled = 0.85f, Vines = 0.3f },
        ["bay"] = _granite with { Vines = 0.5f, Around = "hedge", Homes = new(_west) { ["norman-a"] = ["a3", "bay1", "a2", "bay4", "a1"], ["norman-b"] = ["b2", "bay2", "b1", "b3"], ["farmhouse"] = ["bay3", "f1"] }, Known = [("creperie", 10, LandSpot.Village, 2.0f), ("oysters", 14, LandSpot.Flat, 4), ("flock", 12, LandSpot.Meadow, 3)], Long = 110, Wide = 50, Tilled = 0.92f },
        ["wadden-sea"] = _granite with { Homes = new(_west) { ["fishing-hut"] = ["wadden1", "wadden2", "wadden3", "wadden4"] }, Known = [("rolls", 10, LandSpot.Village, 2.0f), ("footbridge", 16, LandSpot.Ditch, 3), ("flock", 30, LandSpot.Meadow, 3), ("mill", 6, LandSpot.Outside, 4), ("jetty", 5, LandSpot.Landing, 3), ("smokehouse", 4, LandSpot.Village, 2.6f)], Long = 120, Wide = 40, Tilled = 0.8f, Hedge = "fence" },
        ["fjords"] = _wooden with { Homes = new(_wooden.Homes) { ["fishing-hut"] = ["fjord1", "fjord2", "fjord4", "n4", "n1"], ["farmhouse"] = ["fjord3", "n7", "n6"] }, Known = [("landing", 10, LandSpot.Village, 2.0f), ("smokehouse", 5, LandSpot.Village, 2.6f), ("flock", 8, LandSpot.Meadow, 3)] },
        // Under snow nobody sees a field, and a fence is only a broken line: a judge liked it better without.
        ["white-sea"] = _wooden with { Tree = null, Homes = new(_wooden.Homes) { ["fishing-hut"] = ["white1", "white2", "white3", "white4"] }, Known = [("ryba", 10, LandSpot.Village, 2.0f), ("reindeer", 12, LandSpot.Meadow, 3.4f), ("smokehouse", 5, LandSpot.Village, 2.6f)], Tilled = 0, Yard = ["logs", "sledge", "tent", "outhouse", "logs"], Hedge = "fence", Wall = "fence" },
        ["ember"] = _wooden with { Around = "wall", Homes = new(_wooden.Homes) { ["fishing-hut"] = ["ember2", "ember3", "ember4", "n3"], ["farmhouse"] = ["ember1", "n7"] }, Known = [("wool", 10, LandSpot.Village, 2.0f), ("horses", 14, LandSpot.Meadow, 3), ("flock", 12, LandSpot.Meadow, 3)], Tilled = 0.42f, Hedge = "wall", Hay = "haycock" },
        ["estuary"] = _wooden with
        { Homes = new(_wooden.Homes) { ["fishing-hut"] = ["amber-house", "estuary3", "estuary4", "estuary2"], ["farmhouse"] = ["estuary1", "amber-smoke"] }, Church = [("farmhouse", "amber-church"), ("fishing-hut", "amber-church")], Known = [("smoked", 10, LandSpot.Village, 2.0f), ("smokehouse", 8, LandSpot.Village, 2.6f), ("amber-smoke", 6, LandSpot.Village, 6.2f), ("amber-wash", 10, LandSpot.Shore, 5), ("horses", 6, LandSpot.Meadow, 3)],
            Tilled = 0.74f, Hay = "haystack", Hedge = "fence", Wall = "fence",
            Crops = [(Crop.Stubble, 2.4f, 0.8f), (Crop.Ploughed, 2.0f, 0.8f), (Crop.Hay, 1.8f, 1), (Crop.Pasture, 1.6f, 1), (Crop.Greens, 1.0f, 3), (Crop.Orchard, 0.9f, 2.4f), (Crop.Wheat, 0.7f, 0.6f)],
        },
        ["great-delta"] = _rice with { Beds = 2, Tree = null, Homes = new(_rice.Homes) { ["fishing-hut"] = ["delta3", "s1", "s9", "s2"], ["farmhouse"] = ["s8", "delta2", "s5"], ["house-a"] = ["s4", "delta2", "s3"], ["house-b"] = ["delta1", "s5", "s8"], ["house-c"] = ["delta4", "s6", "s4"], ["delta-house"] = ["delta2", "s4", "delta3", "s1", "s9"] }, Known = [("soup", 12, LandSpot.Village, 2.0f), ("footbridge", 40, LandSpot.Ditch, 3)] },
        ["malacca"] = _rice with { Homes = new(_rice.Homes) { ["fishing-hut"] = ["malacca1", "malacca2", "malacca3", "malacca4"] }, Known = [("kedai", 10, LandSpot.Village, 2.0f), ("kelong", 12, LandSpot.Water, 4)], Tilled = 0.8f },
        ["coral"] = _rice with { Homes = new(_rice.Homes) { ["fishing-hut"] = ["coral1", "coral2", "coral4", "s3"], ["delta-house"] = ["coral3", "coral2", "coral1", "s2"] }, Known = [("warung", 10, LandSpot.Village, 2.0f), ("outrigger", 16, LandSpot.Beach, 2.6f), ("kelong", 7, LandSpot.Water, 4)], Tilled = 0.55f, Crops = [(Crop.Orchard, 3.0f, 1.5f), (Crop.Greens, 2.0f, 2), (Crop.Rice, 1.2f, 1), (Crop.Paddy, 0.8f, 1), (Crop.Pasture, 0.8f, 1)] },
        // Long narrow strips between the canals, each with its own crop: clover, cotton, cane, wheat, maize.
        ["nile-delta"] = _palms with
        {
            Nile = true, Beds = 1, Homes = new(_palms.Homes) { ["house-a"] = ["nile1", "d2", "d3"], ["house-b"] = ["nile4", "nile2", "cafe", "d4"], ["house-c"] = ["nile3", "d5"], ["delta-house"] = ["nile1", "nile2", "d3"] }, Known = [("nile-cafe", 6, LandSpot.Village, 2.0f), ("footbridge", 24, LandSpot.Ditch, 3)], Tilled = 1, Long = 84, Wide = 11, Least = 6.5f, Strip = 0.2f,
            Crops = [(Crop.Clover, 6.5f, 1), (Crop.Cane, 2.0f, 0.8f), (Crop.Young, 1.2f, 1), (Crop.Rice, 1.2f, 1), (Crop.Greens, 0.7f, 2), (Crop.Wheat, 0.6f, 1), (Crop.Ploughed, 0.4f, 1), (Crop.Orchard, 0.4f, 1.5f)],
            Yard = ["jars", "jars", "shelter", "crates", "washing", "coop", "bench"],
        },
        ["sunken"] = _palms with { Beds = 2, Vines = 0.5f, Homes = new(_palms.Homes) { ["house-a"] = ["sunken1", "sunken4", "d2"], ["house-b"] = ["sunken2", "d4"], ["house-c"] = ["sunken3", "d5", "sunken4"] }, Known = [("sea-cafe", 10, LandSpot.Village, 2.0f), ("camels", 7, LandSpot.Meadow, 3.4f)], Tilled = 0.30f, Yard = ["jars", "jars", "shade", "bench", "crates", "washing", "cart"] },
        ["salt-coast"] = _palms with { Vines = 0.3f, Homes = new(_palms.Homes) { ["house-a"] = ["salt1", "salt4", "d2"], ["house-b"] = ["salt2", "d4"], ["house-c"] = ["salt3", "salt1", "d5"] }, Known = [("dates", 10, LandSpot.Village, 2.0f), ("camels", 12, LandSpot.Meadow, 3.4f)], Tilled = 0.34f, Crops = [(Crop.Salt, 2.6f, 0.8f), .. _palms.Crops], Yard = ["jars", "shade", "bench", "crates", "shade", "cart", "jars"] },
    };

    public static LandStyle Of(string map) => _all.GetValueOrDefault(Rules.MapFile.Alike(map)) ?? _granite;

    /// <summary>What stands in a border of bushes, and in one of stones.</summary>
    public string Hedge { get; init; } = "hedge";
    public string Wall { get; init; } = "wall";

    /// <param name="home">How far it is to the next house, in m: vegetables grow near to it.</param>
    /// <param name="calm">Near to a base: nothing bright and nothing with trees.</param>
    public Crop Choose(float luck, float home, float size, bool calm)
    {
        // What is bright from high above stays small, or it catches the eye before a tank does.
        float Weight((Crop Crop, float Weight, float Near) c) => c.Weight * (c.Crop is Crop.Stubble or Crop.Wheat or Crop.Rape or Crop.RiceGold ? calm ? 0 : size > 4500 ? 0.12f : size > 3000 ? 0.5f : 1 : calm && c.Crop == Crop.Orchard ? 0 : c.Crop == Crop.Rice && size > 3500 ? 0.35f : 1) * (home < 70 ? c.Near : c.Near > 2 ? 0.4f : 1) * (c.Crop == Crop.Greens ? (size > 2400 ? 0.2f : 1) * (Beds > 0 && !Nile && home < 45 ? 2.5f : 1) : 1);
        float at = luck * Crops.Sum(Weight);
        foreach (var crop in Crops) if ((at -= Weight(crop)) <= 0) return crop.Crop;
        return Crops[0].Crop;
    }

    /// <summary>What stands around a field, or nothing.</summary>
    public string? BorderOf(Crop crop, float luck, bool wild)
    {
        if (Homes.ContainsKey("delta-house")) // the south and the sun: only what goats and buffaloes would eat has a fence
            return Nile ? luck < 0.24f ? "palms" : null : Dry ? crop == Crop.Orchard ? "mudwall" : null : crop is Crop.Greens or Crop.Pasture or Crop.Orchard && luck < 0.6f ? "bamboo" : null;
        return crop switch
        {
            Crop.Pasture => luck < 0.6f ? "fence" : wild ? Wall : Hedge,
            Crop.Paddy or Crop.Rice or Crop.RiceGold or Crop.Salt => null,
            Crop.Orchard => wild ? Wall : Hedge,
            Crop.Greens => luck < 0.5f ? "fence" : null,
            _ => luck < 0.22f ? null : wild ? Wall : Hedge,
        };
    }

    /// <summary>What this coast is known for: shape, how many of it on a large map, where, and how much room it needs in m.</summary>
    public (string Shape, int Many, LandSpot Where, float Room)[] Known { get; init; } = [];

    /// <summary>What stands in its streets: LandPlan.Street.cs. Where somebody bakes, what is sold, what stands beside a door, what lies at the shore, and what goes around a yard.</summary>
    public string Oven { get; init; } = "bakehouse";
    public string[] Market { get; init; } = ["greens", "fishes", "cloths", "sacks", "greens", "tubs"];
    public string[] Doorstep { get; init; } = ["flowerpots", "chopping", "flowerpots", "handcart", "bench", "crates"];
    public string[] Landing { get; init; } = ["netline", "netline", "repair", "tubs", "crates"];
    public string Around { get; init; } = "fence";
    /// <summary>Cloth over the market, where the sun is strong, and the tree that one plants beside a house.</summary>
    public string[] Canopies { get; init; } = [];
    public string? Tree { get; init; } = "orchard";

    /// <summary>All green lies on the black earth between the canals, and the desert begins where it ends.</summary>
    public bool Nile { get; init; }

    /// <summary>Ditches with green beds run beside its villages: how many for each. Nile has one.</summary>
    public int Beds { get; init; }

    /// <summary>How many of its orchards are vineyards, 0 to 1.</summary>
    public float Vines { get; init; }

    /// <summary>A coast where it hardly rains.</summary>
    public bool Dry => Homes.TryGetValue("house-a", out string[]? homes) && homes.Any(h => h is "d1" or "d2"); // no text
}
