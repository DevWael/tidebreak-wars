using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/limbs.py. Do not change it by hand.
public partial class UnitModels
{
    private static readonly Dictionary<string, Limbs> _limbs = new()
    {
        ["base-carrier"] = new([new(new(0.25f, 5.06f, 4.64f), new(1, 0, 0), -1.815f, 0)], new(0.25f, 5.05f, 5.02f), [new(new(-2.78f, 3.92f, -6.02f), new(0, 1, -0.15f)), new(new(2.78f, 3.92f, -6.02f), new(0, 1, -0.15f))]),
        ["bulwark"] = new([new(new(0.72f, 3.25f, -0.78f), new(1, 0, 0), -1.815f, 0)], new(0.72f, 3.24f, -0.42f), [new(new(-1, 3.12f, -3.86f), new(0, 1, -0.15f)), new(new(1, 3.12f, -3.86f), new(0, 1, -0.15f))]),
        ["carrier-hunter"] = new([], null, [new(new(-1.36f, 2.64f, 3.1f), new(0, 1, -0.15f)), new(new(1.36f, 2.64f, 3.1f), new(0, 1, -0.15f))]),
        ["colossus"] = new([], null, [new(new(0, 7.32f, -4.1f), new(0, 1, -0.15f)), new(new(0, 7.32f, -2.7f), new(0, 1, -0.15f))]),
        ["crawling-bastion"] = new([], new(0, 6.31f, 3.62f), [new(new(-1.15f, 6.44f, -6.15f), new(0, 1, -0.15f)), new(new(1.15f, 6.44f, -6.15f), new(0, 1, -0.15f))]),
        ["crossing-rig"] = new([new(new(-1.2f, 3.4f, 1.62f), new(0, 1, 0), -0.593f, 2)], null, []),
        ["cuirassier"] = new([new(new(0.45f, 2.81f, -0.6f), new(1, 0, 0), -1.815f, 0)], new(0.45f, 2.8f, -0.34f), []),
        ["drone-truck"] = new([new(new(0, 3.14f, -4.1f), new(1, 0, 0), -0.297f, 2)], new(0.45f, 2.44f, 1.2f), [new(new(-1.1f, 2.88f, 0.46f), new(0, 1, -0.15f)), new(new(1.1f, 2.88f, 0.46f), new(0, 1, -0.15f))]),
        ["furnace"] = new([new(new(-0.55f, 1.64f, 1.01f), new(1, 0, 0), -1.815f, 0)], new(-0.55f, 1.63f, 1.3f), [new(new(-1.3f, 2.64f, -3.42f), new(0, 1, -0.15f)), new(new(1.3f, 2.64f, -3.42f), new(0, 1, -0.15f))]),
        ["gold-crawler"] = new([new(new(0, 1, 3.68f), new(1, 0, 0), 6.283f, 1)], null, [new(new(-1.52f, 3.34f, 0.92f), new(0, 1, -0.15f))]),
        ["gold-runner"] = new([new(new(0, 1.52f, 1), new(1, 0, 0), -0.367f, 2)], new(0.4f, 2.73f, 1.32f), [new(new(-1.5f, 0.52f, 0.3f), new(-0.8f, 0.1f, -0.5f))]),
        ["halberd"] = new([new(new(-0.7f, 2.69f, -0.72f), new(1, 0, 0), -1.815f, 0)], new(-0.7f, 2.68f, -0.36f), [new(new(-1.02f, 1.3f, -4.45f), new(0, 0.25f, -1)), new(new(1.02f, 1.3f, -4.45f), new(0, 0.25f, -1))]),
        ["icebreaker"] = new([], null, [new(new(0, 5.46f, -2.12f), new(0, 1, -0.15f))]),
        ["indus"] = new([new(new(0.3f, 3.02f, -1.15f), new(1, 0, 0), -1.815f, 0)], new(0.3f, 3.01f, -0.86f), []),
        ["lightkeeper"] = new([new(new(-0.56f, 2.21f, 1.09f), new(1, 0, 0), -1.815f, 0)], new(-0.56f, 2.2f, 1.4f), []),
        ["longhorn"] = new([new(new(0.46f, 2.61f, -1.59f), new(1, 0, 0), -1.815f, 0)], new(0.46f, 2.6f, -1.3f), []),
        ["markhor"] = new([], new(0.78f, 3.57f, -2.42f), []),
        ["mirror-tank"] = new([], null, [new(new(-1.44f, 2.48f, -3.62f), new(0, 1, -0.15f)), new(new(1.44f, 2.48f, -3.62f), new(0, 1, -0.15f))]),
        ["mule"] = new([new(new(-0.66f, 2.75f, 0.41f), new(1, 0, 0), -1.815f, 0)], new(-0.53f, 2.74f, 0.72f), [new(new(-0.8f, 3.64f, -3.38f), new(0, 1, -0.15f)), new(new(0.8f, 3.64f, -3.38f), new(0, 1, -0.15f))]),
        ["panther"] = new([new(new(-0.6f, 2.55f, -1.2f), new(1, 0, 0), -1.815f, 0)], new(-0.6f, 2.54f, -0.9f), [new(new(-0.76f, 1.35f, -3.82f), new(0, 0.25f, -1)), new(new(0.76f, 1.35f, -3.82f), new(0, 0.25f, -1))]),
        ["refractor"] = new([new(new(0.36f, 2.41f, 1.81f), new(1, 0, 0), -1.815f, 0)], new(0.36f, 2.4f, 2.1f), []),
        ["skiff-lancer"] = new([new(new(0, 1.79f, -0.69f), new(1, 0, 0), -1.815f, 0)], new(0, 1.78f, -0.42f), []),
        ["static"] = new([new(new(0, 2.8f, 0.74f), new(1, 0, 0), -1.815f, 0)], new(0, 2.79f, 1.06f), [new(new(-1.18f, 3.04f, 0.24f), new(0, 1, -0.15f)), new(new(1.18f, 3.04f, 0.24f), new(0, 1, -0.15f))]),
        ["steppe-raider"] = new([], new(0, 1.92f, 0.13f), []),
        ["thunderhead"] = new([new(new(0, 1.74f, -3.05f), new(1, 0, 0), -0.663f, 2), new(new(0, 1.66f, -1.9f), new(1, 0, 0), -0.908f, 2)], new(-0.4f, 2.91f, 1.75f), [new(new(-0.98f, 3.38f, 1.1f), new(0, 1, -0.15f)), new(new(0.98f, 3.38f, 1.1f), new(0, 1, -0.15f))]),
        ["turtle"] = new([new(new(0, 1.5f, 3.45f), new(0, 1, 0), 0.419f, 3)], null, [new(new(0, 1.5f, 5.3f), new(0, 0.25f, 1))]),
        ["wagon-fort"] = new([new(new(0.16f, 4.67f, -0.02f), new(1, 0, 0), -1.815f, 0)], new(0.16f, 4.66f, 0.215f), [new(new(0.98f, 4.34f, -1.3f), new(0, 1, -0.15f))]),
        ["workshop-walker"] = new([new(new(0, 6, 1.34f), new(1, 0, 0), 0.471f, 2)], null, [new(new(0.98f, 4.78f, -1.9f), new(0, 1, -0.15f))]),
    };
}
