using System.Globalization;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What shines on a vehicle, a ship, an aircraft or a soldier, and on the turning parts of a building, each where it is in the model. tools/unit_lamps.py finds them in
/// the paint, so a new model needs no line here. Battle.Lamps.cs lights what is before them. See docs/light-and-fire.md.
/// </summary>
public static class UnitLamps
{
    /// <summary>What a lamp does to the ground: a beam ahead, a pool around it, or only a red or coloured breath.</summary>
    public enum Kind : byte { Head, Great, Shine, Tail }

    /// <param name="Part">The moving part that it sits on.</param>
    /// <param name="Way">Where it looks, along the ground. Short for one that shines to all sides.</param>
    /// <param name="Colour">Its strongest part is 1.</param>
    /// <param name="Area">How much of it shines, in m².</param>
    public readonly record struct Lamp(int Part, Vector3 Place, Vector3 Way, Color Colour, float Area, Kind Kind, bool Fire);

    private static readonly Dictionary<string, Lamp[]> Units = Read("res://assets/units/places.lamps"), Turning = Read("res://assets/buildings/turning.lamps");

    public static Lamp[] Of(string model) => Units.TryGetValue(model, out Lamp[]? lamps) ? lamps : [];
    public static Lamp[] TurningOn(string building) => Turning.TryGetValue(building, out Lamp[]? lamps) ? lamps : [];

    private static Dictionary<string, Lamp[]> Read(string path)
    {
        using Godot.FileAccess? file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file == null) return [];
        return file.GetAsText().Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split(',')).GroupBy(l => l[0]).ToDictionary(g => g.Key, g => g.Select(l =>
        {
            float N(int n) => float.Parse(l[n], CultureInfo.InvariantCulture);
            var way = new Vector3(N(5), 0, N(7));
            (float red, float green, float blue, float area) = (N(8), N(9), N(10), N(11));
            bool pale = Math.Min(green, blue) > 0.45f, warning = red > 0.9f && green < 0.25f && blue < 0.25f;
            Kind kind = warning ? Kind.Tail : way.Length() > 0.7f ? pale && area < 0.15f ? Kind.Head : area > 0.25f && N(1) is 1 or 2 && way.Z > 0.6f ? Kind.Great : Kind.Shine : Kind.Shine; // a window only shines; what throws a beam is aimed, or looks ahead
            return new Lamp((int)N(1), new Vector3(N(2), N(3), N(4)), way, new Color(red, green, blue), area, kind, !warning && red > 2.0f * green && blue < 0.3f);
        }).ToArray());
    }
}
