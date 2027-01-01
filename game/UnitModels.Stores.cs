using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/stores.py. Do not change it by hand.
public partial class UnitModels
{
    /// <summary>What hangs under the wings of a jet: where the missile of each of its shots is, the first one first.</summary>
    private static readonly Dictionary<string, Vector3[]> _stores = new()
    {
        ["arrow"] = [new(0, -0.42f, 0.9f)],
        ["comet"] = [new(3.16f, -0.76f, -0.38f), new(-3.16f, -0.76f, -0.38f), new(2.16f, -0.74f, 0.67f), new(-2.16f, -0.74f, 0.67f), new(0, -1.42f, 0.67f)],
        ["kestrel"] = [new(5.24f, 0.1f, -1.6f), new(-5.24f, 0.1f, -1.6f), new(3.9f, -0.24f, -0.65f), new(-3.9f, -0.24f, -0.65f), new(2.6f, -0.3f, 0.3f), new(-2.6f, -0.3f, 0.3f)],
        ["night-crane"] = [new(2, -0.72f, 0.62f), new(1.2f, -0.72f, 0.62f)],
        ["swallow"] = [new(2.55f, -0.04f, 0.95f), new(-2.55f, -0.04f, 0.95f), new(1.55f, -0.1f, 1.05f), new(-1.55f, -0.1f, 1.05f), new(0, -0.62f, 0.55f)],
        ["wren"] = [new(0.82f, -0.1f, 0.23f), new(-0.82f, -0.1f, 0.23f)],
    };
}
