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
/// <param name="Lamp">What people light: the glow of their homes and the torches of the forts, as a light and not as a colour of the screen.</param>
public sealed record Palette(Color Sun, Color Shade, Color Low, Color Dusk, Color Moon, Color Dark, Color Road, Color Sky, Color Sea, Color Surf, Color Lamp)
{
    private static Palette Of(string sun, string shade, string low, string dusk, string moon, string dark, string road, string sky, string sea, string surf = "000000", string lamp = "ffcb8e") =>
        new(As(sun, 0.85f), As(shade, 0.62f), As(low, 0.77f), As(dusk, 0.55f), As(moon, 0.69f), As(dark, 0.41f), new(road), new(sky), new(sea), new(surf), new Color(lamp).SrgbToLinear() * 1.05f);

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
        ["storm-coast"] = Of("ffe0b4", "7c9cc4", "ffc07c", "7a80b8", "a2bcdc", "4c6a8c", "c0e4f0", "3a6678", "285a68"),
        // Salt and dunes: pale gold by day, rose in the evening, lilac sand under the moon.
        ["salt-coast"] = Of("ffdc98", "88a0dc", "ffbe7e", "867cc4", "b4b2e4", "626492", "dcd6fa", "4e5080", "486480"),
        // Rice and a walled city: jade, and red lanterns.
        ["great-delta"] = Of("ffe090", "7cacb8", "ffba6a", "74909c", "b0c8cc", "56747c", "d0f0e4", "38685f", "2a6458", lamp: "ff8040"),
        // Ice and rock: rose on the snow in the evening, and at night the green of the northern lights.
        ["fjords"] = Of("ffdcb0", "7fa4e0", "ffbc90", "7c8acc", "8cbcf8", "4668a4", "90f4c8", "348070", "285c70"),
        // The south: turquoise and coral. At night the surf glows.
        ["coral"] = Of("ffe2a4", "76a8dc", "ffba80", "847cbc", "98b0f4", "4e5ca4", "b8ccff", "444e8c", "2c6088", "18c8f4"),
        // Reeds and mud in the autumn: honey, and a harvest moon.
        ["estuary"] = Of("ffd484", "8a9cc4", "ffba58", "84849c", "f4dcac", "5c6c90", "ffdca0", "566070", "346480", lamp: "ffb040"),
        // A volcano: ash by day, embers in the evening, and at night a red moon on an ink-blue sea.
        ["ember"] = Of("ffdeb8", "8898b8", "ffb47c", "7c7498", "c8c0c8", "686878", "ff8c64", "4c4a5c", "345070"),
        // Drowned walls in warm water: saffron and teal, and shallows that stay green in the dark.
        ["sunken"] = Of("ffd88c", "78acd4", "ffc067", "6490a8", "acc8ec", "4e6c9c", "d0f0ff", "306478", "1c7c74"),
        // Steel under a high northern sky: a sea of grey green, and at night the orange lamps of the yards.
        ["cranes"] = Of("ffe6c4", "7ea0b8", "ffb878", "6e86ac", "a4b8d0", "48607c", "ffcf98", "44586c", "27606a", lamp: "ffa848"),
    };

    /// <summary>The colours of a map. A coast that the game has drawn has those of the map that is like it.</summary>
    public static Palette For(string map) => All.GetValueOrDefault(MapFile.Alike(map)) ?? Plain;
}
