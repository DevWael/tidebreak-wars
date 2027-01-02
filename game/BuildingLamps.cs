using System.Globalization;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What shines on a building: its windows, lamps and furnaces, each where it is in the model. tools/building_lamps.py finds them. At night each one
/// throws its own light on the ground through NightView, so it costs no shader anything, and has a soft halo in the air. See docs/working-buildings.md.
/// </summary>
public partial class BuildingLamps : Node3D
{
    /// <param name="Place">On the model, in m.</param>
    /// <param name="Facing">Where it looks, along the ground. Short for one that shines to all sides.</param>
    /// <param name="Colour">Its strongest part is 1.</param>
    /// <param name="Area">How much of it shines, in m².</param>
    /// <param name="Fire">It is a fire and flickers.</param>
    public readonly record struct Lamp(Vector3 Place, Vector3 Facing, Color Colour, float Area, bool Fire)
    {
        public float Reach => 4.6f + 0.50f * Math.Min(Place.Y, 12) + 1.5f * Mathf.Sqrt(Math.Min(Area, 9));
        public float Strength => Math.Min(1.25f, 0.55f + 0.30f * Mathf.Sqrt(Area));
    }

    private static readonly Dictionary<string, Lamp[]> All = Read();
    /// <summary>The lamps of a model, the strongest first.</summary>
    public static Lamp[] Of(string model) => All.TryGetValue(model, out Lamp[]? lamps) ? lamps : [];

    private static Dictionary<string, Lamp[]> Read()
    {
        using Godot.FileAccess? file = Godot.FileAccess.Open("res://assets/buildings/places.lamps", Godot.FileAccess.ModeFlags.Read);
        if (file == null) return [];
        // The Fort Gun has no lamp in its model: its crew hang two lanterns on the carriage, or nobody finds it at night.
        Lamp Lantern(float side) => new(new Vector3(side * 1.25f, 2.35f, -1.5f), new Vector3(side * 0.1f, 0, 0), new Color(1, 0.60f, 0.24f), 0.5f, true);
        Dictionary<string, Lamp[]> read = file.GetAsText().Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split(',')).GroupBy(l => l[0]).ToDictionary(g => g.Key, g => g.Select(l =>
        {
            float N(int n) => float.Parse(l[n], CultureInfo.InvariantCulture);
            return new Lamp(new Vector3(N(1), N(2), N(3)), new Vector3(N(4), 0, N(5)), new Color(N(6), N(7), N(8)), N(9), N(6) > 2.4f * N(7));
        }).ToArray());
        read.TryAdd("fort-gun", [Lantern(1), Lantern(-1)]); // no text
        return read;
    }

    /// <summary>The colour of all its lamps together, and how much of them there is, 0 to 1.</summary>
    public static (Color Colour, float Much) MixOf(string model)
    {
        if (_mixes.TryGetValue(model, out var known)) return known;
        Color all = Colors.Black;
        float area = 0;
        foreach (Lamp lamp in Of(model)) (all, area) = (all + lamp.Colour * Math.Min(lamp.Area, 4), area + Math.Min(lamp.Area, 4));
        return _mixes[model] = (area > 0 ? (all / area) with { A = 1 } : Colors.Black, Math.Clamp(area / 14, 0, 1));
    }
    private static readonly Dictionary<string, (Color, float)> _mixes = [];

    private readonly Throng _halos;

    public BuildingLamps(Landscape land) =>
        _halos = Throng.Under(this, new QuadMesh { Size = new Vector2(2, 2) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://halo.gdshader"), RenderPriority = 2 }, Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)), GeometryInstance3D.ShadowCastingSetting.Off, false);

    public void Begin() => _halos.Begin();
    public void End() => _halos.End();

    /// <summary>The soft light around one flame. Its colour also says how strong it is.</summary>
    public void Halo(Vector3 at, float size, Color colour) => _halos.Put(new Transform3D(Basis.FromScale(Vector3.One * size), at), colour);

    /// <summary>All lamps of one building.</summary>
    /// <param name="where">Where its model stands.</param>
    /// <param name="busy">It makes something: its fires burn higher.</param>
    /// <param name="most">Only so many of them: from far away nobody counts them.</param>
    public void Light(NightView night, string model, in Transform3D where, bool busy, float now, int most, bool halos)
    {
        Lamp[] lamps = Of(model);
        for (int n = 0; n < lamps.Length && n < most; n++)
        {
            Lamp lamp = lamps[n];
            float own = where.Origin.X * 0.37f + where.Origin.Z * 0.21f + n * 2.4f, bright = 1;
            if (lamp.Fire) bright = (busy ? 1.15f : 0.75f) + 0.16f * Mathf.Sin(now * 7.3f + own) * Mathf.Sin(now * 3.1f + own * 2) + 0.10f * Mathf.Sin(now * 1.3f + own);
            else if (lamp.Colour.B > lamp.Colour.R) bright = 0.90f + 0.14f * Mathf.Sin(now * 1.6f + where.Origin.X); // what NATO splits atoms with breathes slowly
            Vector3 at = where * (lamp.Place + lamp.Facing * Math.Min(1.0f + 0.30f * lamp.Place.Y, 3.6f));
            night.Glow(at, lamp.Reach, lamp.Colour * (lamp.Strength * bright));
            if (halos && lamp.Area < 3.5f) _halos.Put(new Transform3D(Basis.FromScale(Vector3.One * (0.9f + 0.5f * Mathf.Sqrt(lamp.Area))), where * (lamp.Place + lamp.Facing * 0.25f)), lamp.Colour with { A = 0.34f * bright });
        }
    }
}
