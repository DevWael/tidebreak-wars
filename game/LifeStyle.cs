using Godot;

namespace TidebreakWars.Game;

/// <summary>What life looks like on a map: who lives there, what they wear, drive and sail, and which animals they keep.</summary>
/// <param name="People">The kinds of people, some more than once.</param>
/// <param name="Cloth">Colours of what they wear: never the blue and red of the sides.</param>
/// <param name="Boats">With people, and the same without.</param>
/// <param name="Cars">What drives on its roads.</param>
/// <param name="Animals">What grazes there.</param>
/// <param name="Shore">Which birds stand in the shallows.</param>
/// <param name="Drying">What stands on its shore.</param>
/// <param name="Wagons">What a small train pulls, or null where there is none.</param>
public sealed record LifeStyle(LifeKind[] People, Color[] Cloth, (LifeKind With, LifeKind Empty)[] Boats, Color[] Sails, LifeKind[] Cars, LifeKind[] Animals, LifeKind[] Shore, LifeKind[] Drying, LifeKind[]? Wagons = null, bool Ropeway = false)
{
    /// <summary>The great animal that one may see far out: a whale, dolphins, or none.</summary>
    public LifeKind? Deep { get; init; }
    /// <summary>Whether couples go to their wedding by boat.</summary>
    public bool Weddings { get; init; }

    /// <summary>Colours of skin, from 0, fair, to 1, deep brown: people of every land are of many kinds.</summary>
    public Vector2 Skins { get; init; } = new(0.05f, 0.45f);

    private static Color[] Of(params string[] codes) => [.. codes.Select(c => new Color(c))];

    private static readonly Color[]
        Muted = Of("8f8a6d", "a9764f", "6f7f68", "b9a987", "7c6a58", "c2b79c", "94705e", "5f6b6a", "b58f56"),
        Warm = Of("d9a441", "c97b4a", "e3d3b0", "8f9b57", "b7693f", "f0e6cf", "6f8f7a", "caa27a", "9a6c86"),
        Light = Of("efe6d2", "d8c7a3", "c9ae7f", "e9dcc4", "a98d62", "b9a58a", "8c8f6e", "d3b07a"),
        Wool = Of("8a5a44", "6d7a5e", "a78a5c", "5c6468", "b8a184", "7b5d6b", "9a7f4f", "c7bda8", "b06a3c", "4f6e66"),
        Nile = Of("e9dfc8", "6f8f8a", "b9714c", "8d6c88", "cfa54a", "7f8a5a", "dccdb0", "5d7480", "a98d62", "c98f7a"), // long shirts in many quiet colours
        Batik = Of("c98a3c", "8a5a3a", "5f8577", "b5654a", "e0c98f", "7a5f86", "a3a055", "d3a48a", "4f7379", "efe2c4"),
        Gulf = Of("efe8d8", "d9cdb2", "9a7a56", "6c6f5c", "b98a5a", "7c6470", "e6dcc4", "8aa09a");
    private static readonly Color[] Brown = Of("9a5f3c", "b07a48", "d9cba9", "7d5138"), Cream = Of("e8dcc0", "d9c49a", "f1ead8");

    private static readonly (LifeKind, LifeKind)[]
        North = [(LifeKind.Smack, LifeKind.SmackEmpty), (LifeKind.Dinghy, LifeKind.Skiff), (LifeKind.Sailboat, LifeKind.SailboatEmpty)],
        South = [(LifeKind.Longboat, LifeKind.LongboatEmpty), (LifeKind.Dinghy, LifeKind.Skiff), (LifeKind.Longboat, LifeKind.LongboatEmpty)],
        Reef = [(LifeKind.Sailboat, LifeKind.SailboatEmpty), (LifeKind.Dinghy, LifeKind.Skiff), (LifeKind.Longboat, LifeKind.LongboatEmpty)];

    private static readonly LifeKind[] Haul = [LifeKind.Wader, LifeKind.Heron, LifeKind.Seal, LifeKind.Wader]; // seals too

    private static readonly LifeStyle
        Coast = new([LifeKind.Man, LifeKind.Woman, LifeKind.Man, LifeKind.Woman, LifeKind.Fisher], Muted, North, Brown, [LifeKind.Car, LifeKind.Van, LifeKind.Tractor, LifeKind.Bicycle, LifeKind.Bicycle, LifeKind.Pickup], [LifeKind.Sheep, LifeKind.Sheep, LifeKind.Cow], [LifeKind.Wader, LifeKind.Heron, LifeKind.Wader], [LifeKind.Nets, LifeKind.CrabPots]),
        Cold = new([LifeKind.Winter, LifeKind.Winter, LifeKind.Woman, LifeKind.Fisher], Wool, North, Brown, [LifeKind.Van, LifeKind.Pickup, LifeKind.Car, LifeKind.Tractor], [LifeKind.Sheep, LifeKind.Goat], Haul, [LifeKind.FishRack, LifeKind.FishRack, LifeKind.Nets]),
        Delta = new([LifeKind.Man, LifeKind.Woman, LifeKind.Farmer, LifeKind.Woman], Light, South, Cream, [LifeKind.Cart, LifeKind.Bicycle, LifeKind.Pickup, LifeKind.Moped, LifeKind.Tractor, LifeKind.Bicycle], [LifeKind.Buffalo, LifeKind.Buffalo, LifeKind.Goat, LifeKind.Goose], [LifeKind.Heron, LifeKind.Heron, LifeKind.Wader], [LifeKind.Nets, LifeKind.Baskets]) { Skins = new(0.30f, 0.75f) },
        Tropic = new([LifeKind.Man, LifeKind.Woman, LifeKind.Woman, LifeKind.Farmer], Warm, Reef, Cream, [LifeKind.Moped, LifeKind.Pickup, LifeKind.Bicycle, LifeKind.Van, LifeKind.Moped], [LifeKind.Goat, LifeKind.Hen, LifeKind.Buffalo], [LifeKind.Heron, LifeKind.Wader], [LifeKind.Nets, LifeKind.FishRack, LifeKind.Baskets]) { Skins = new(0.35f, 0.85f) },
        Desert = new([LifeKind.Man, LifeKind.Woman, LifeKind.Farmer, LifeKind.Man], Light, Reef, Cream, [LifeKind.Pickup, LifeKind.Cart, LifeKind.Van, LifeKind.Cart], [LifeKind.Goat, LifeKind.Goat, LifeKind.Sheep, LifeKind.Donkey], [LifeKind.Heron, LifeKind.Wader], [LifeKind.Nets, LifeKind.Baskets]) { Skins = new(0.30f, 0.85f) };

    public static LifeStyle Of(string map) => Rules.MapFile.Alike(map) switch
    {
        "fjords" => Cold with { Ropeway = true, Deep = LifeKind.Whale }, "white-sea" => Cold with { Deep = LifeKind.Whale }, "great-delta" => Delta with { Weddings = true, Cloth = Batik }, "nile-delta" or "sunken" => Delta with { Cloth = Nile, Animals = [LifeKind.Buffalo, LifeKind.Goat, LifeKind.Donkey], Weddings = true }, "coral" or "malacca" => Tropic with { Cloth = Batik, Weddings = true, Deep = LifeKind.Dolphin }, "salt-coast" => Desert with { Cloth = Gulf, Wagons = [LifeKind.Wagon, LifeKind.Wagon, LifeKind.Wagon], Deep = LifeKind.Dolphin }, // salt
        "estuary" => Coast with { Wagons = [LifeKind.Coach, LifeKind.Wagon, LifeKind.Wagon] },
        "ember" => Cold with { People = [LifeKind.Winter, LifeKind.Man, LifeKind.Woman, LifeKind.Fisher], Animals = [LifeKind.Sheep, LifeKind.Goat, LifeKind.Goose], Deep = LifeKind.Whale },
        "wadden-sea" => Coast with { Shore = Haul },
        "cranes" => Coast with { Shore = Haul, Wagons = [LifeKind.Wagon, LifeKind.Wagon, LifeKind.Coach], People = [LifeKind.Man, LifeKind.Man, LifeKind.Woman, LifeKind.Fisher] },
        "storm-coast" => Coast with { Shore = Haul, Deep = LifeKind.Dolphin, Wagons = [LifeKind.Coach, LifeKind.Coach], People = [LifeKind.Man, LifeKind.Woman, LifeKind.Fisher, LifeKind.Winter], Animals = [LifeKind.Sheep, LifeKind.Sheep, LifeKind.Cow, LifeKind.Goose] }, _ => Coast, // no text
    };
}
