namespace TidebreakWars.NewCoast;

/// <summary>The kinds of ground, as they stand in data/game/ground.csv. A test compares the two.</summary>
public enum Soil : byte { Plain, Sand, Mud, Meadow, Field, Grass, Road, Dune, Rock, Snow, Packed, Ice, Gravel, Forest, Reef, Mangrove, Jungle, Block, Farm, Desert, Reeds, Grove, House, Quicksand, Hedge, Wall, Ruin }

/// <summary>What the ground is painted with: the sixteen pictures of game/assets/terrain, in their order.</summary>
public enum Paint : byte { Sand, Grass, Rock, Wet, Mud, Ripples, Soil, Meadow, Snow, Ice, Forest, Paving, Desert, Gravel, Salt, Jungle }

/// <summary>What the land of a coast is made of: colours as web codes, plants, stone and light.</summary>
/// <param name="Fort">The style of its fortresses, see tools/maps/forts.py.</param>
/// <param name="Shore">The kind of ground of the flats, of the land, of bare hills and of the woods.</param>
/// <param name="Wet">Colours of the flats: under water, wet, dry, and what the sea leaves on them.</param>
/// <param name="Green">Colours of the land: the main one, a lighter one, dry patches, bare patches.</param>
/// <param name="Stone">Colours of rock: dark, light, a warm band, and what grows on it or lies on it.</param>
/// <param name="Yard">Colours of the ground of a base.</param>
/// <param name="Track">Roads.</param>
/// <param name="Floor">The ground under trees.</param>
/// <param name="Trees">The models of its woods and of lone plants: name, least and most size, and how many of ten.</param>
internal sealed record Climate(string Name, string Fort, Soil Shore, Soil Land, Soil Hill, Soil Wood, string[] Wet, string[] Green, string[] Stone, string[] Yard, string[] Track, string[] Floor, Paint[] Paints,
    (string Name, float Least, float Most, int Part)[] Trees, (string Name, float Least, float Most)[] Bushes, string[] Houses, string[] Boats, float WoodGap, string Look, float Snow = 0, bool Ice = false, bool Fields = false)
{
    // Paints: flats, land, hill, yard, wood, and three more that the painter knows by their names.
    public static readonly Climate[] All =
    [
        new("storm", "storm", Soil.Sand, Soil.Grass, Soil.Rock, Soil.Forest, ["4c5046", "8a7e66", "b3a282", "5f6548"], ["5c6b34", "77813f", "8f8752", "6f6146"], ["4a4742", "77716a", "8a7358", "5a6238"], ["7d7458", "8d8468"], ["8b7a5c", "5f523e"], ["343c20", "4c5429"],
            [Paint.Sand, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Meadow, Paint.Ripples, Paint.Forest, Paint.Paving], [("jungle", 0.4f, 0.8f, 10)], [("shrub", 0.35f, 0.8f)], ["norman-a", "norman-b", "farmhouse"], ["trawler"], 4.6f,
            """{"sun":[-40,-52],"sun_colour":"ffe9cc","sun_energy":1.8,"sky_top":"64809a","sky_horizon":"ccd3d2","exposure":0.92,"saturation":0.98,"water":[0.96,1.0,0.98]}""", Fields: true),
        new("desert", "desert", Soil.Sand, Soil.Desert, Soil.Rock, Soil.Grove, ["8a7a5a", "c0a57c", "dcc7a0", "8f8a5a"], ["d0a97a", "dfc095", "c08a58", "a98a62"], ["7a4a30", "b98458", "c9683e", "d8b283"], ["c0a07a", "cfb48e"], ["b8946a", "8e6e4e"], ["8a7a48", "a08c58"],
            [Paint.Sand, Paint.Desert, Paint.Rock, Paint.Soil, Paint.Salt, Paint.Ripples, Paint.Gravel, Paint.Paving], [("palm", 0.8f, 1.35f, 10)], [("shrub", 0.25f, 0.6f)], ["house-a", "house-b", "house-c"], ["felucca"], 6.5f,
            """{"sun":[-46,-38],"sun_colour":"ffe4ba","sun_energy":2.2,"sky_top":"4f86b4","sky_horizon":"ecdcbe","exposure":0.88,"saturation":1.02,"water":[1.3,1.1,0.85]}"""),
        new("delta", "delta", Soil.Mud, Soil.Grass, Soil.Rock, Soil.Jungle, ["4a4a38", "75684c", "96835c", "5d6a3a"], ["4c6a2c", "6b8538", "94934a", "7c6a42"], ["5a584e", "85806f", "8a6a4a", "4a6a2e"], ["7c6c4a", "8f7d58"], ["9a7f58", "6a5238"], ["2c4220", "3f5628"],
            [Paint.Mud, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Meadow, Paint.Ripples, Paint.Jungle, Paint.Paving], [("jungle", 0.6f, 1.15f, 7), ("palm", 0.7f, 1.2f, 3)], [("shrub", 0.3f, 0.7f), ("reeds", 0.7f, 1.3f)], ["fishing-hut", "house-a", "farmhouse"], ["felucca", "trawler"], 5f,
            """{"sun":[-52,-58],"sun_colour":"fff0d2","sun_energy":2.0,"sky_top":"5d89a6","sky_horizon":"d9ddd0","exposure":0.92,"saturation":1.02,"water":[1.4,1.12,0.86]}""", Fields: true),
        new("north", "north", Soil.Gravel, Soil.Grass, Soil.Rock, Soil.Forest, ["3c4240", "625f58", "837d72", "5a5f48"], ["6e6748", "837b58", "9aa0a2", "5a5648"], ["3e4248", "6d7278", "7c6a5c", "dfe6ec"], ["77736a", "8a867c"], ["7c705c", "575046"], ["333a2c", "4a4c38"],
            [Paint.Gravel, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Snow, Paint.Ice, Paint.Forest, Paint.Paving], [("pine", 0.6f, 1.35f, 10)], [("shrub", 0.25f, 0.6f)], ["fishing-hut", "fishing-hut", "farmhouse"], ["trawler"], 4.6f,
            """{"sun":[-30,-122],"sun_colour":"ffe4c8","sun_energy":1.8,"sky_top":"5f80a4","sky_horizon":"d3dbe1","exposure":0.86,"saturation":0.97,"snow":0.25,"water":[0.6,0.8,0.98]}""", Snow: 1, Ice: true),
        new("coral", "coral", Soil.Reef, Soil.Grass, Soil.Rock, Soil.Jungle, ["7d8c74", "c2b48e", "e4d8b4", "a08a62"], ["5a7a30", "789540", "a8a054", "93744e"], ["55564e", "8c8a7c", "a08c6c", "3f6526"], ["9a7f56", "b09468"], ["c4a878", "8e7450"], ["28451c", "3c5c24"],
            [Paint.Sand, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Jungle, Paint.Ripples, Paint.Mud, Paint.Paving], [("jungle", 0.65f, 1.25f, 8), ("palm", 0.75f, 1.25f, 2)], [("shrub", 0.3f, 0.7f), ("palm", 0.7f, 1.2f)], ["fishing-hut", "fishing-hut", "house-a"], ["felucca", "trawler"], 5f,
            """{"sun":[-56,-64],"sun_colour":"fff2d8","sun_energy":2.05,"sky_top":"4a86b8","sky_horizon":"d6e6e4","exposure":0.84,"saturation":1.05,"water":[1.12,1.26,1.14]}"""),
        new("autumn", "yard", Soil.Mud, Soil.Grass, Soil.Rock, Soil.Forest, ["4e5250", "777672", "95928a", "9a4a42"], ["82703c", "9a8446", "b0622e", "6a5c40"], ["4c4a48", "7c7872", "8a6a4c", "c9ced2"], ["84765a", "968868"], ["8c785a", "5e5040"], ["7a5a24", "96702c"],
            [Paint.Mud, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Ripples, Paint.Gravel, Paint.Forest, Paint.Paving], [("larch", 0.6f, 1.3f, 9), ("pine", 0.6f, 1.1f, 1)], [("shrub-red", 0.35f, 0.8f)], ["fishing-hut", "fishing-hut", "farmhouse"], ["trawler"], 4.8f,
            """{"sun":[-38,-52],"sun_colour":"ffe2b8","sun_energy":1.95,"sky_top":"6f8fae","sky_horizon":"e2dccf","exposure":0.87,"saturation":0.98,"water":[0.8,0.86,0.8]}"""),
        new("ash", "ash", Soil.Sand, Soil.Grass, Soil.Rock, Soil.Forest, ["22252a", "4a4846", "66625c", "4e5238"], ["545a2e", "7a8040", "6e5140", "3c3a38"], ["302e30", "565150", "74432f", "6c7838"], ["5a5048", "6c6056"], ["7a5646", "463830"], ["3a3e24", "565a30"],
            [Paint.Sand, Paint.Grass, Paint.Rock, Paint.Soil, Paint.Gravel, Paint.Ripples, Paint.Forest, Paint.Paving], [("pine", 0.6f, 1.3f, 10)], [("shrub", 0.3f, 0.75f)], ["fishing-hut", "fishing-hut", "farmhouse"], ["trawler"], 4.6f,
            """{"sun":[-42,-66],"sun_colour":"fff0dc","sun_energy":2.0,"sky_top":"5c86a6","sky_horizon":"dfe4e0","exposure":0.92,"saturation":0.98,"water":[0.86,1.06,1.04]}"""),
    ];

    public static Climate Of(string name) => All.First(c => c.Name == name);
}
