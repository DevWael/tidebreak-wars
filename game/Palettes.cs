using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The colours of the light on one coast, by day, in the evening and at night: one of warm light, one of cool shade, and one that belongs only here. Who knows the game tells the coast from one picture. docs/night-and-colour.md.
/// <para>They are colours of two lamps and a few numbers for the shaders, so a picture costs what it did before. Each pair is as bright as on every other coast (see <see cref="As"/>): nobody sees more or less at night because of the map.</para>
/// </summary>
/// <param name="Sun">The sun of the day, and how much of it goes into the sun that the map has.</param>
/// <param name="Shade">What the sky gives into the shade by day.</param>
/// <param name="Low">The low sun of the evening.</param>
/// <param name="Dusk">The shade of the evening.</param>
/// <param name="Moon">The moon on the land.</param>
/// <param name="Dark">The shade of the night.</param>
/// <param name="Road">The light of the moon on the water.</param>
/// <param name="Sky">What the sea mirrors at night, and at its far end.</param>
/// <param name="Sea">What the water itself is at night: in the shallows, where a tank can go.</param>
/// <param name="Surf">What the foam gives of its own in the dark. Black on most coasts.</param>
public sealed record Palette(Color Sun, Color Shade, Color Low, Color Dusk, Color Moon, Color Dark, Color Road, Color Sky, Color Sea, Color Surf)
{
    private static Palette Of(string sun, string shade, string low, string dusk, string moon, string dark, string road, string sky, string sea, string surf = "000000") =>
        new(As(sun, 0.85f), As(shade, 0.62f), As(low, 0.77f), As(dusk, 0.55f), As(moon, 0.69f), As(dark, 0.41f), new(road), new(sky), new(sea), new(surf));

    /// <summary>The same colour with this much light in it.</summary>
    private static Color As(string colour, float light)
    {
        Color one = new(colour);
        float is_ = one.R * 0.30f + one.G * 0.59f + one.B * 0.11f;
        return new Color(one.R * light / is_, one.G * light / is_, one.B * light / is_);
    }

    /// <summary>What every coast had, for a land that has no colours of its own.</summary>
    private static readonly Palette Plain = Of("ffd48f", "809ed6", "ffc270", "788abd", "8ab5ff", "4d69a3", "9ec2ff", "46638f", "24496a");

    //                                    sun       shade     low       dusk      moon      dark      road      sky       sea       surf
    private static readonly Dictionary<string, Palette> All = new()
    {
        // The Atlantic: pewter and moss. Copper under a violet cloud, and a night of petrol.
        ["storm-coast"] = Of("ffdfb0", "7ea3c4", "ffb06a", "7a7fc0", "8fd0e0", "3f7286", "b4ecf0", "2f6a7c", "1d5a62"),
        // Salt and dunes: pale gold by day, rose in the evening, lilac sand under the moon.
        ["salt-coast"] = Of("ffdc98", "8aa2dc", "ff9f86", "8f78c4", "c0b0ff", "6a5aa8", "e0d0ff", "5c4f9c", "3a4a94"),
        // Rice and a walled city: jade, and red lanterns.
        ["great-delta"] = Of("ffe08c", "7fb0b4", "ffb262", "6f93a0", "9fe0c4", "3f7a6c", "c8ffe0", "2f7466", "1f6450"),
        // Ice and rock: rose on the snow in the evening, and at night the green of the northern lights.
        ["fjords"] = Of("ffdcae", "7fa6e0", "ffac9c", "7c8ed4", "8cc8ff", "3f6cb0", "7dffc0", "2a8a78", "1a5878"),
        // The south: turquoise and coral. At night the surf glows.
        ["coral"] = Of("ffe2a0", "74aede", "ff9c84", "8c7cc8", "9cb4ff", "4a5cb4", "b8c8ff", "3c48a0", "1c5c9c", "1ad8ff"),
        // Reeds and mud in the autumn: honey, and a harvest moon.
        ["estuary"] = Of("ffd07a", "8ea0c4", "ffb44c", "8a84a0", "ffdc9c", "566a94", "ffd898", "5a5c70", "3c5468"),
        // A volcano: ash by day, blood in the evening, and a red sky over black land at night.
        ["ember"] = Of("ffdcb4", "8c9ab8", "ff8858", "84688c", "c8b8d8", "6e5a7c", "ff9a78", "7c3a34", "4a3c54"),
        // Drowned walls in warm water: saffron and teal, and shallows that stay green in the dark.
        ["sunken"] = Of("ffd684", "78b0d4", "ffbe58", "5c94a8", "b4d4ff", "4a70a8", "d0f0ff", "2c6c8c", "10887c"),
    };

    /// <summary>The colours of a map. A coast that the game has drawn has those of the map that is like it.</summary>
    public static Palette For(string map) => All.GetValueOrDefault(MapFile.Alike(map)) ?? Plain;
}
