using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What moves on an aircraft, and how its wings bend: tools/blender/surfaces.py.</summary>
/// <param name="Swing">Where the wing begins beside the hull, where its tip is, how far the tip goes up at most, and how far one goes up while the other goes down. In m of the file.</param>
public sealed record Surfaces(Limb[] Parts, Vector4 Swing);

/// <summary>How an aircraft is steered now. All from -1 to 1.</summary>
/// <param name="Roll">It leans to the left: ailerons and rudder.</param>
/// <param name="Nose">It pulls its nose up.</param>
/// <param name="Opens">Flaps before it lands; the claws of a bird. Below 0 its legs lie back.</param>
/// <param name="Looks">Its head looks to the left.</param>
/// <param name="Bends">The tips of both wings are up.</param>
/// <param name="Beats">The left one is up and the right one down.</param>
public record struct Steering(float Roll, float Nose, float Opens, float Looks, float Bends, float Beats);

// Ailerons, flaps, elevators, rudders, heads and claws. They cost no drawing and no list: six small numbers lie over the colour of an aircraft,
// where vehicles have the way of their wheels. docs/sky-alive.md
public partial class UnitModels
{
    private readonly Steering[] _steering = new Steering[Snapshot.Capacity];

    /// <summary>How it is steered in this picture. Call it before it is drawn.</summary>
    public void Steers(int unit, in Steering how) => _steering[unit] = how;
    public static bool HasWings(UnitType type) => _surfaces.ContainsKey(type.Model);
    /// <summary>The tip of its left wing as the file has it, for lines of cloud. Nothing for what has no wings.</summary>
    public static float TipOf(UnitType type) => _surfaces.TryGetValue(type.Model, out Surfaces? has) ? has.Swing.Y * SizeOf(type) : 0;

    /// <summary>How far the wing is bent at a place beside the middle, in m.</summary>
    public float BentAt(int unit, UnitType type, float x)
    {
        if (!_surfaces.TryGetValue(type.Model, out Surfaces? has)) return 0;
        float off = Math.Clamp((Math.Abs(x) - has.Swing.X) / (has.Swing.Y - has.Swing.X), 0, 1.3f);
        return (_steering[unit].Bends * has.Swing.Z + _steering[unit].Beats * has.Swing.W * Math.Sign(x)) * off * off;
    }

    private static void TellSurfaces(string file, ShaderMaterial paint)
    {
        if (!_surfaces.TryGetValue(file, out Surfaces? has)) return;
        paint.SetShaderParameter("swing", has.Swing);
        if (has.Parts.Length == 0) return;
        var at = new Vector4[8];
        var way = new Vector4[8];
        for (int n = 0; n < has.Parts.Length; n++)
        {
            Limb one = has.Parts[n];
            (at[n], way[n]) = (new Vector4(one.Hinge.X, one.Hinge.Y, one.Hinge.Z, one.By), new Vector4(one.Way.X, one.Way.Y, one.Way.Z, one.Far));
        }
        if (has.Parts.FirstOrDefault(p => p.By == 8) is { By: 8 } leg) paint.SetShaderParameter("folding", new Vector3(leg.Hinge.Y, leg.Hinge.Z, leg.Far));
        paint.SetShaderParameter("limb_at", at);
        paint.SetShaderParameter("limb_way", way);
    }

    /// <summary>The older renderer keeps too few digits for this: there nothing moves.</summary>
    private (Color, Color) Steered(int unit, UnitType type, Color colour, Color pose)
    {
        if (!_tells || !_surfaces.ContainsKey(type.Model)) return (colour, pose);
        static int Six(float value) => Mathf.RoundToInt(Math.Clamp(value, -1, 1) * 31) & 63; // below 0 it is counted from 64 down, so that nothing told is 0
        Steering it = _steering[unit];
        colour.R += 2 * (Six(it.Roll) + 64 * Six(it.Nose));
        colour.G += 2 * (Six(it.Opens) + 64 * Six(it.Bends));
        pose.G += 2 * (Six(it.Looks) + 64 * Six(it.Beats));
        return (colour, pose);
    }

    /// <summary>For the self-test: models whose parts are in the table and not in the file. That happens when one is made anew: then run tools/blender/surfaces.py.</summary>
    internal static IEnumerable<string> WithoutTheirSurfaces() => _surfaces.Where(s => s.Value.Parts.Length > 0).Select(s => s.Key).Where(file =>
    {
        Vector2[] tells = ((ArrayMesh)LoadLevels($"res://assets/units/{file}.glb")[0]).SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        return Enumerable.Range(0, _surfaces[file].Parts.Length).Any(n => !tells.Any(t => Math.Abs(t.X - 110 - n) < 0.5f));
    });
}
