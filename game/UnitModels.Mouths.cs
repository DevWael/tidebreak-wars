using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the shots of a volley leave, one after the other: each out of a tube that one sees. docs/air-sea-guns.md
public partial class UnitModels
{
    /// <summary>In m of the model, seen from its ring as Muzzle is. A volley begins at the first and goes around.</summary>
    private static readonly Dictionary<string, Vector3[]> Mouths = new()
    {
        ["hammerhead"] = Twins((2.96f, 0.17f, 5.3f), (2.96f, -0.17f, 5.3f)),
        ["boar"] = Twins((1.83f, -0.56f, 1.42f), (3.37f, -0.56f, 1.42f), (2.27f, -0.56f, 1.42f), (2.93f, -0.56f, 1.42f)),
        ["wren"] = Twins((0.8f, -0.1f, 1.5f)),
        ["pike"] = Twins((1.05f, 2.62f - 3.9f, 10.2f - 6)),
    };

    private static Vector3[] Twins(params (float X, float Y, float Z)[] of) => [.. of.SelectMany(m => (Vector3[])[new(m.X, m.Y, m.Z), new(-m.X, m.Y, m.Z)])];

    /// <summary>The mouth of the nth shot of a volley, or null when a model has one for all.</summary>
    public Vector3? MouthOf(int unit, UnitType type, int n)
    {
        if (!Dressing.Shows || !_models.TryGetValue(type.Model, out int m) || !Mouths.TryGetValue(type.Model, out Vector3[]? mouths)) return null;
        Model model = Models[m];
        var turn = new Basis(Vector3.Up, !model.Turns ? 0 : Weighs ? Mathf.Wrap(_shotWay[unit] - _pose[unit].Basis.GetEuler().Y, -Mathf.Pi, Mathf.Pi) : _turret[unit]);
        return _pose[unit] * ((model.Ring + turn * mouths[n % mouths.Length]) * model.Scale);
    }

    /// <summary>Between which points of a machine small lightning jumps while it waits: horns, coils, a crown.</summary>
    private static readonly Dictionary<string, (Vector3 From, Vector3 To)[]> Arcs = new()
    {
        ["storm-glider"] = [(new(0.72f, 0.2f, 4.7f), new(-0.72f, 0.2f, 4.7f)), (new(0.45f, 1.6f, -0.35f), new(0, 2.3f, -0.7f)), (new(-0.5f, 1.2f, -0.9f), new(0.05f, 2.3f, -0.7f)), (new(0.5f, 0.9f, -0.2f), new(-0.45f, 1.9f, -0.6f))],
    };

    /// <summary>The next small lightning of a machine, or null when it has none.</summary>
    public (Vector3 From, Vector3 To)? ArcOf(int unit, UnitType type, int n) =>
        Dressing.Shows && Arcs.TryGetValue(type.Model, out var arcs) && arcs[n % arcs.Length] is var (from, to) ? (_pose[unit] * from, _pose[unit] * to) : null;
}
