using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the shots of a volley leave, one after the other: each out of a tube that one sees. docs/air-sea-guns.md
public partial class UnitModels
{
    /// <summary>In m of the model, seen from its ring as Muzzle is. A volley begins at the first and goes around. A name with the id of a weapon is for that one only, and one that ends with ! is a tube in the hull: it does not turn with the gun, and is seen from the middle of the model.</summary>
    private static readonly Dictionary<string, Vector3[]> Mouths = new()
    {
        ["hammerhead"] = Twins((2.96f, 0.17f, 5.3f), (2.96f, -0.17f, 5.3f)),
        ["boar"] = Twins((1.83f, -0.56f, 1.42f), (3.37f, -0.56f, 1.42f), (2.27f, -0.56f, 1.42f), (2.93f, -0.56f, 1.42f)),
        ["thunderhead"] = [new(-0.84f, 3.77f, 0.66f), new(0.84f, 3.77f, 0.66f), new(0, 3.77f, 0.66f), new(-0.84f, 3.17f, 1.25f), new(0.84f, 3.17f, 1.25f), new(0, 3.17f, 1.25f)], // with its launcher up: tools/blender/limbs.py
        ["wren"] = Twins((0.8f, -0.1f, 1.5f)),
        ["fledgling"] = [new(0, -0.15f, 2.4f)], // under the breast; it is gone a little farther when the light is seen
        ["pike/torpedoes!"] = Twins((1.05f, 2.62f, 10.2f)),
        ["moray/hunter-torpedoes!"] = Twins((1.5f, 1.8f, 9.4f)),
        ["splinter"] = Twins((1.08f, 4.44f, 2.27f), (0.52f, 4.44f, 2.27f)),
        ["lenj"] = Twins((0.47f, 5.25f, 1.1f), (0.47f, 4.55f, 1.3f)),
        ["sky-carrier"] = Twins((4.8f, 0.66f, 5), (4.8f, 0.66f, -1.8f)),
        ["dovecote"] = [new(0, 8.8f, 1.6f), new(0, 8.8f, -0.2f), new(0, 8.8f, -2), new(0, 8.8f, -3.8f), new(0, 8.8f, -5.6f), new(0, 8.8f, 2.4f)],
    };

    private static Vector3[] Twins(params (float X, float Y, float Z)[] of) => [.. of.SelectMany(m => (Vector3[])[new(m.X, m.Y, m.Z), new(-m.X, m.Y, m.Z)])];

    /// <summary>The mouth of the nth shot of a volley, or null when a model has one for all.</summary>
    public Vector3? MouthOf(int unit, UnitType type, Weapon gun, int n)
    {
        if (!Dressing.Shows || !_models.TryGetValue(type.Model, out int m)) return null;
        Model model = Models[m];
        if (Mouths.TryGetValue($"{type.Model}/{gun.Id}!", out Vector3[]? hull)) return _pose[unit] * (hull[n % hull.Length] * model.Scale);
        if (!Mouths.TryGetValue($"{type.Model}/{gun.Id}", out Vector3[]? mouths) && !Mouths.TryGetValue(type.Model, out mouths)) return null;
        var turn = new Basis(Vector3.Up, !model.Turns ? 0 : Weighs ? Mathf.Wrap(_shotWay[unit] - _pose[unit].Basis.GetEuler().Y, -Mathf.Pi, Mathf.Pi) : _turret[unit]);
        return _pose[unit] * ((model.Ring + turn * mouths[n % mouths.Length]) * model.Scale);
    }

    /// <summary>Between which points of a machine small lightning jumps while it waits: horns, coils, a crown.</summary>
    private static readonly Dictionary<string, (Vector3 From, Vector3 To)[]> Arcs = new()
    {
        ["coil-crawler"] = [(new(0.9f, 3.45f, -0.9f), new(0, 4.9f, -0.4f)), (new(-0.9f, 3.45f, 0.2f), new(0.1f, 4.9f, -0.4f)), (new(0.4f, 4.7f, -0.4f), new(-0.8f, 3.9f, 0)), (new(-0.3f, 4.8f, -0.5f), new(0.5f, 3.5f, 0.6f)), (new(0.2f, 3.9f, 0.5f), new(0, 2.9f, 2.6f))],
        ["storm-glider"] = [(new(0.72f, 0.2f, 4.7f), new(-0.72f, 0.2f, 4.7f)), (new(0.45f, 1.6f, -0.35f), new(0, 2.3f, -0.7f)), (new(-0.5f, 1.2f, -0.9f), new(0.05f, 2.3f, -0.7f)), (new(0.5f, 0.9f, -0.2f), new(-0.45f, 1.9f, -0.6f))],
    };

    /// <summary>The next small lightning of a machine, or null when it has none.</summary>
    public (Vector3 From, Vector3 To)? ArcOf(int unit, UnitType type, int n) =>
        Dressing.Shows && Arcs.TryGetValue(type.Model, out var arcs) && arcs[n % arcs.Length] is var (from, to) ? (_pose[unit] * Turned(unit, type, from), _pose[unit] * Turned(unit, type, to)) : null;

    /// <summary>A point of a turret, after it has turned. What has none stays as it is.</summary>
    private Vector3 Turned(int unit, UnitType type, Vector3 of) => _models.TryGetValue(type.Model, out int m) && Models[m] is { Turns: true } model && model.Ring != default ? model.Ring + new Basis(Vector3.Up, _turret[unit]) * (of - model.Ring) : of;

    /// <summary>A point of a machine, where it is in the picture now.</summary>
    public Vector3 On(int unit, Vector3 of) => _pose[unit] * of;
}
