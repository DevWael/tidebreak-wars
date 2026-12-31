using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public sealed partial class LandPlan
{
    /// <summary>The name of the ground of each cell, kept in one byte: with the names themselves a map of 2 km would have 9 MB of them.</summary>
    private sealed class Kinds(int cells)
    {
        private static readonly string[] _names = [.. GroundKind.All.Select(k => k.Id).Concat(["grass", "field", "forest", "jungle", "rock", "wall", "snow", "desert", "mud", "gravel", "sand"]).Distinct()]; // no text
        private static readonly Dictionary<string, byte> _numbers = _names.Select((name, n) => (name, n)).ToDictionary(k => k.name, k => (byte)k.n);
        private readonly byte[] _of = new byte[cells];

        public int Length => _of.Length;
        public string this[int cell] { get => _names[_of[cell]]; set => _of[cell] = _numbers[value]; }
    }
}
