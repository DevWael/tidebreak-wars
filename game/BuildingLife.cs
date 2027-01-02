using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What a building does while it works or waits: a pump that goes up and down, steam on each stroke, a flower that opens the more its weapon is loaded.
/// The parts of the models move in building_life.gdshaderinc, things beside them in BuildingWork.cs, people in LifeView.Bases.cs. Only for the eye. See docs/bases-work.md.
/// </summary>
public static class BuildingLife
{
    /// <summary>Off for pictures and counts of how it was before.</summary>
    public static bool Shows { get; internal set; } = !OS.GetCmdlineUserArgs().Contains("--still-bases");

    /// <summary>Steam, drones, ore on belts and more people. With Effects on Low only the models themselves move, which costs nothing.</summary>
    public static bool Rich => Shows && Video.Get(Setting.Effects) > 0;

    /// <summary>Development only, --loaded=0.9: every great weapon is loaded so far. Below 0 the match says it.</summary>
    public static float Forced { get; } = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--loaded=")) is { } said ? said[9..].ToFloat() : -1;

    /// <param name="Lives">Its lines in building_life.gdshaderinc, 0 for none.</param>
    /// <param name="Calm">How fast its clock goes while it waits, in radians a second.</param>
    /// <param name="Busy">And while it makes something, or when its weapon is loaded.</param>
    public readonly record struct Pace(int Lives, float Calm = 0.9f, float Busy = 1.25f);

    private static readonly Pace Usual = new(0);
    private static readonly Dictionary<string, Pace> Paces = new()
    {
        ["concord-extractor"] = new(1), ["ironward-extractor"] = new(2), ["ironward-bastion"] = new(3, 0.20f, 0.30f), ["ironward-mast"] = new(4, 0.32f, 0.5f),
        ["concord-halo"] = new(5, 0.16f, 0.5f), ["dragon-battery"] = new(6, 0.55f, 1.05f), ["high-dam"] = new(7, 0.18f, 0.7f), ["ash-mast"] = new(8, 0.35f, 1.9f), ["bomber-base"] = new(9, 1.1f, 2.4f),
        ["thunder-gun"] = new(11, 0.5f, 1.4f), ["orbital-uplink"] = new(12, 0.35f, 1.3f), ["crystal-spire"] = new(13), ["casting-pit"] = new(14), ["deep-cradle"] = new(15), ["missile-silo"] = new(18), ["oil-rig"] = new(16, 0.55f, 0.8f), ["concord-airfield"] = new(17, 0.13f, 0.2f), ["concord-oilworks"] = new(20), ["concord-power"] = new(22), ["ironward-oilworks"] = new(21),
    };

    public static Pace PaceOf(string model) => Shows && Paces.TryGetValue(model, out Pace pace) ? pace : Usual;

    /// <summary>One number for the shader: the angle of what turns, and above it how far the weapon is loaded, in whole rounds.</summary>
    public static float Told(float turns, float load) => Shows ? Math.Clamp(turns, 0.001f, Mathf.Tau - 0.001f) + Mathf.Tau * Mathf.Round(Math.Clamp(load, 0, 1) * 64) : turns;

    // ---- Steam, foam and sparks ----

    public enum Breath { Steam, Smoke, Foam, Spark, Ember, Ash }

    /// <param name="At">On the model, in m.</param>
    /// <param name="Way">How it flies, in m/s.</param>
    /// <param name="Calm">So many in a second while it waits.</param>
    /// <param name="Busy">And while it works, or when its weapon is loaded.</param>
    /// <param name="Stroke">Above 0: it comes all at once, when the clock of the building passes this part of its round. Calm and Busy say how many.</param>
    public readonly record struct Vent(Breath Kind, Vector3 At, Vector3 Way, float Size, float Calm, float Busy, float Stroke = 0, float Wide = 0.15f);

    private static readonly Vector3 Up = Vector3.Up;
    private static readonly Dictionary<string, Vent[]> Vents = new()
    {
        ["concord-extractor"] = [new(Breath.Steam, new(3.0f, 4.0f, -1.9f), Up * 2.2f, 0.62f, 3, 4, 0.375f), new(Breath.Steam, new(-3.0f, 3.1f, -1.8f), Up * 1.8f, 0.5f, 3, 4, 0.875f), new(Breath.Ember, new(0, 0.9f, 1.3f), Up * 3, 0.11f, 1.2f, 2.5f, Wide: 0.9f)],
        ["ironward-extractor"] = [new(Breath.Ember, new(0, 5.3f, 0), Up * 6.5f, 0.24f, 9, 12, 0.94f, 1.9f), new(Breath.Steam, new(0, 5.4f, 0), Up * 1.8f, 0.9f, 4, 5, 0.94f, 1.9f), new(Breath.Steam, new(-3.3f, 4.1f, 3.6f), Up * 1.6f, 0.4f, 0.5f, 1.2f)],
        ["concord-hq"] = [new(Breath.Steam, new(-4.9f, 5.9f, -7.6f), Up * 1.5f, 0.55f, 0.5f, 1.1f), new(Breath.Steam, new(-2, 5.9f, -7.6f), Up * 1.5f, 0.55f, 0.4f, 1.1f)],
        ["concord-hangar"] = [new(Breath.Steam, new(7, 4.4f, 1.2f), Up * 1.5f, 0.45f, 0.4f, 1.2f)],
        ["concord-oilworks"] = [new(Breath.Steam, new(-5.9f, 3.9f, 3.8f), Up * 2.2f, 1.1f, 1.5f, 2.2f, Wide: 0.9f), new(Breath.Steam, new(-3, 10.6f, -4.5f), Up * 1.6f, 0.45f, 0.7f, 1.3f), new(Breath.Steam, new(6, 7, -4.2f), Up * 1.4f, 0.4f, 0.5f, 0.9f)],
        ["concord-barracks"] = [new(Breath.Steam, new(2.2f, 5.9f, -3.9f), Up * 1.2f, 0.4f, 0.5f, 1)],
        ["ironward-foundry"] = [new(Breath.Ember, new(-4.6f, 3.2f, 7.6f), Up * 3.2f, 0.13f, 1.5f, 7, Wide: 0.8f), new(Breath.Steam, new(12.75f, 7.9f, -8.2f), Up * 2.2f, 0.9f, 0.9f, 1.8f, Wide: 0.7f)],
        ["ironward-mast"] = [new(Breath.Steam, new(6.2f, 2.0f, 0), Up * 1.4f, 0.5f, 0.6f, 1.2f)],
        ["oil-rig"] = [new(Breath.Steam, new(-3.4f, 10.5f, 2.05f), Up * 1.4f, 0.4f, 0.8f, 1), new(Breath.Smoke, new(4.3f, 19.2f, -2.5f), Up * 2.6f, 0.9f, 2.2f, 2.2f, Wide: 0.3f), new(Breath.Ember, new(4.05f, 16.5f, -2.6f), Up * 3, 0.13f, 1.5f, 1.5f, Wide: 0.6f)],
        // The great weapons.
        ["missile-silo"] = [new(Breath.Steam, new(0, 2.4f, 6.4f), new(0, 1.0f, 1.0f), 0.8f, 0.35f, 3.2f, Wide: 1.5f), new(Breath.Steam, new(0, 2.4f, -6.4f), new(0, 1.0f, -1.0f), 0.8f, 0.35f, 3.2f, Wide: 1.5f)],
        ["concord-halo"] = [new(Breath.Spark, new(0, 15.2f, 0), Up * 2.2f, 0.10f, 0, 7, Wide: 2.6f)],
        ["high-dam"] = [new(Breath.Foam, new(0, 1.7f, 4.7f), new(0, 1.5f, 1.2f), 0.8f, 5, 11, Wide: 4.0f), new(Breath.Foam, new(7.7f, 1.7f, 4.8f), new(0, 1.9f, 0.9f), 0.9f, 5, 8, Wide: 0.7f), new(Breath.Foam, new(-7.7f, 1.7f, 4.8f), new(0, 1.9f, 0.9f), 0.9f, 5, 8, Wide: 0.7f),
            new(Breath.Steam, new(7.7f, 2.4f, 5.0f), new(0, 0.9f, 0.5f), 1.6f, 0.8f, 1.4f, Wide: 0.8f), new(Breath.Steam, new(-7.7f, 2.4f, 5.0f), new(0, 0.9f, 0.5f), 1.6f, 0.8f, 1.4f, Wide: 0.8f), new(Breath.Steam, new(0, 2.6f, 5.0f), new(0, 1.0f, 0.5f), 1.8f, 0.7f, 2.4f, Wide: 3.6f)],
        ["ash-mast"] = [new(Breath.Ember, new(0, 16.4f, 0), Up * 6, 0.34f, 1, 16, Wide: 5), new(Breath.Ash, new(0, 16.9f, 0), Up * 4.4f, 2.4f, 0.5f, 7, Wide: 3.4f)],
        ["bomber-base"] = [new(Breath.Steam, new(-8.7f, 3.8f, 5.2f), new(0.4f, 0.9f, 0), 0.5f, 0.3f, 2.4f, Wide: 0.5f)],
        ["thunder-gun"] = [new(Breath.Spark, new(7.75f, 4.9f, -5.9f), Up * 2, 0.09f, 0.3f, 4, Wide: 0.7f), new(Breath.Spark, new(-7.75f, 4.9f, -8.9f), Up * 2, 0.09f, 0.3f, 4, Wide: 0.7f)],
        ["crystal-spire"] = [new(Breath.Ember, new(0, 2.1f, 0), Up * 2.6f, 0.12f, 5, 5, Wide: 1.9f), new(Breath.Ember, new(0.9f, 9.3f, 0.2f), Up * 1.6f, 0.16f, 2.5f, 2.5f, Wide: 0.5f)],
        ["casting-pit"] = [new(Breath.Ember, new(0, 0.8f, 0), Up * 4.5f, 0.15f, 3, 10, Wide: 7), new(Breath.Smoke, new(-9.4f, 6.3f, -4.2f), Up * 2, 0.7f, 0.7f, 1.6f), new(Breath.Smoke, new(9.4f, 6.3f, -4.2f), Up * 2, 0.7f, 0.7f, 1.6f)],
        ["deep-cradle"] = [new(Breath.Foam, new(0, 0.7f, 0), Up * 0.8f, 0.45f, 1.2f, 5, Wide: 7), new(Breath.Steam, new(-13.2f, 2.6f, 7), Up * 1.4f, 0.5f, 0.3f, 1)],
    };

    public static Vent[] VentsOf(string model) => Vents.TryGetValue(model, out Vent[]? all) ? all : [];

    /// <summary>The middle of its gate at the front, on the model, in m.</summary>
    public static Vector3 GateOf(UnitType type) => new(type.Model switch { "concord-hangar" => -2.2f, "ironward-foundry" => 3, "concord-barracks" => 2.4f, _ => 0 }, 0, type.Deep * Map.CellSize / 2000f);

    // ---- The dragon ----

    /// <summary>Where its nostrils are, and where they blow: the same sum as in building_life.gdshaderinc.</summary>
    public static (Vector3 At, Vector3 Way) NoseOf(float clock, float load, float side)
    {
        var at = new Vector3(0.6f * side, 9.0f, 5.1f);
        Vector3 root = new(0, 4.5f, -3.2f);
        float nods = 0.05f * Mathf.Sin(clock * 2 + 0.6f) - 0.10f * load, sways = 0.17f * Mathf.Sin(clock) + 0.05f * Mathf.Sin(clock * 3);
        at = root + new Basis(Vector3.Right, nods) * (at - root) + Up * 0.5f * load;
        var turn = new Basis(Up, sways);
        return (root + turn * (at - root), turn * new Vector3(0.5f * side, 0.1f, 2.4f));
    }
}
