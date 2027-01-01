using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/surfaces.py. Do not change it by hand.
public partial class UnitModels
{
    private static readonly Dictionary<string, Surfaces> _surfaces = new()
    {
        ["arrow"] = new([new(new(2.05f, 0, -6.15f), new(0.956f, 0, -0.294f), -0.349f, 4), new(new(-2.05f, 0, -6.15f), new(0.956f, 0, 0.294f), 0.349f, 4)], new(1.8f, 4.1f, 0.12f, 0.02f)),
        ["blizzard"] = new([new(new(5.05f, 0, -1.2f), new(1, 0, 0.017f), -0.384f, 4), new(new(-5.05f, 0, -1.2f), new(1, 0, -0.017f), 0.384f, 4), new(new(2.2f, 0, -1.48f), new(0.999f, 0, 0.048f), -0.524f, 6), new(new(-2.2f, 0, -1.48f), new(0.999f, 0, -0.048f), -0.524f, 6), new(new(0, 0, -6.25f), new(1, 0, 0), 0.384f, 5), new(new(0, 1, -6.15f), new(0, 1, 0), 0.314f, 4)], new(1.2f, 7.5f, 0.34f, 0.03f)),
        ["cloudbreaker"] = new([new(new(6.75f, 0, 0.42f), new(1, 0, 0.031f), -0.349f, 4), new(new(-6.75f, 0, 0.42f), new(1, 0, -0.031f), 0.349f, 4), new(new(3.6f, 0, -0.08f), new(0.992f, 0, 0.125f), -0.524f, 6), new(new(-3.6f, 0, -0.08f), new(0.992f, 0, -0.125f), -0.524f, 6), new(new(0, 0, -8.12f), new(1, 0, 0), 0.384f, 5), new(new(3.15f, 0.3f, -8.05f), new(0, 1, 0), 0.349f, 4), new(new(-3.15f, 0.3f, -8.05f), new(0, 1, 0), 0.349f, 4)], new(2, 9.6f, 0.48f, 0.03f)),
        ["comet"] = new([new(new(2.72f, 0, -2.1f), new(0.997f, 0, 0.073f), -0.384f, 4), new(new(-2.72f, 0, -2.1f), new(0.997f, 0, -0.073f), 0.384f, 4), new(new(1.5f, 0, -2.35f), new(0.99f, 0, 0.141f), -0.524f, 6), new(new(-1.5f, 0, -2.35f), new(0.99f, 0, -0.141f), -0.524f, 6), new(new(0, 0, -5.05f), new(1, 0, 0), 0.384f, 5), new(new(0, 1.6f, -4.72f), new(0, 1, 0), 0.349f, 4)], new(1.4f, 3.9f, 0.09f, 0.02f)),
        ["ghost"] = new([new(new(5.6f, 0, -1.72f), new(0.97f, 0, -0.243f), -0.384f, 4), new(new(-5.6f, 0, -1.72f), new(0.97f, 0, 0.243f), 0.384f, 4)], new(3.5f, 8.6f, 0.42f, 0.05f)),
        ["kestrel"] = new([new(new(3.35f, 0, -1.98f), new(1, 0, -0.023f), -0.419f, 4), new(new(-3.35f, 0, -1.98f), new(1, 0, 0.023f), 0.419f, 4), new(new(1.55f, 0, -2.02f), new(1, 0, 0.011f), -0.524f, 6), new(new(-1.55f, 0, -2.02f), new(1, 0, -0.011f), -0.524f, 6), new(new(0, 0, -4), new(1, 0, 0), 0.384f, 5), new(new(1.525f, 0.52f, -3.85f), new(0, 1, 0), 0.349f, 4), new(new(-1.525f, 0.52f, -3.85f), new(0, 1, 0), 0.349f, 4)], new(1.5f, 5.2f, 0.16f, 0.02f)),
        ["lammergeier"] = new([new(new(0, 0.5f, 4.62f), new(0, 1, 0), 0.454f, 7), new(new(0, -1.32f, 0.16f), new(1, 0, 0), 0.803f, 6), new(new(0, -1.32f, 0.16f), new(1, 0, 0), -0.803f, 6), new(new(0, -0.5f, 0.3f), new(1, 0, 0), 1.361f, 8), new(new(0, 0, -3.6f), new(1, 0, 0), 0.349f, 5)], new(0.9f, 5, 1.25f, 0.34f)),
        ["night-crane"] = new([new(new(2, 0, 0.38f), new(1, 0, 0), -0.349f, 4), new(new(-2, 0, 0.38f), new(1, 0, 0), 0.349f, 4), new(new(0, 0, -3.86f), new(1, 0, 0), 0.384f, 5), new(new(0, 0.5f, -3.86f), new(0, 1, 0), 0.419f, 4)], new(1, 5, 0.08f, 0.02f)),
        ["night-owl"] = new([new(new(0, 0, -3.02f), new(1, 0, 0), 0.349f, 5)], new(1.5f, 7, 0.66f, 0.16f)),
        ["nightjar"] = new([new(new(5.6f, 0, -2.28f), new(0.979f, 0, -0.203f), -0.384f, 4), new(new(-5.6f, 0, -2.28f), new(0.979f, 0, 0.203f), 0.384f, 4), new(new(3.25f, 0, -1.88f), new(0.986f, 0, -0.167f), -0.489f, 6), new(new(-3.25f, 0, -1.88f), new(0.986f, 0, 0.167f), -0.489f, 6), new(new(2.425f, 0.3f, -2.5f), new(0, 1, 0), 0.349f, 4), new(new(-2.425f, 0.3f, -2.5f), new(0, 1, 0), 0.349f, 4)], new(2.8f, 8.5f, 0.5f, 0.05f)),
        ["simurgh"] = new([new(new(0, 0.9f, 4.75f), new(0, 1, 0), 0.419f, 7), new(new(0, 0, -3.75f), new(1, 0, 0), 0.279f, 5)], new(0, 0, 0, 0)),
        ["solar-ibis"] = new([new(new(0, 0, -4.72f), new(1, 0, 0), 0.314f, 5)], new(1.2f, 11.8f, 1.9f, 0.26f)),
        ["storm-glider"] = new([], new(1, 5.2f, 0.34f, 0.06f)),
        ["swallow"] = new([new(new(0, 0, -3.95f), new(1, 0, 0), 0.279f, 5)], new(1, 6.1f, 0.62f, 0.2f)),
        ["wren"] = new([], new(0.5f, 1.6f, 0.05f, 0.02f)),
        ["zeppelin"] = new([new(new(0, 0, -20.12f), new(1, 0, 0), 0.349f, 5), new(new(0, 0, -20.12f), new(0, 1, 0), 0.419f, 4), new(new(0, 0, -20.12f), new(0, 1, 0), 0.419f, 4)], new(0, 0, 0, 0)),
    };
}
