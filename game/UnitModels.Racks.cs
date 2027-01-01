using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A rocket that lies open on its rail is gone after its shot, until the next one is loaded. Once it still lay there while its smoke was far away. docs/open-mistakes.md.
public partial class UnitModels
{
    /// <summary>How many rockets lie open on a model. tools/blender/racks.py wrote into the model which corners belong to which one.</summary>
    private static readonly Dictionary<string, int> _racks = new() { ["steppe-raider"] = 2, ["lenj-boat"] = 1 };
    private const float Reloads = 0.72f; // of the time between two shots

    private readonly byte[] _launched = new byte[Snapshot.Capacity];

    /// <summary>Which rocket is missing now, from 1, or 0 when all of them are there.</summary>
    internal int Lacks(int unit, UnitType type) =>
        _launched[unit] > 0 && _clock - _fired[unit] < Reloads * type.Reload / Tide.TicksPerSecond && Find(type, out int m) && _racks.ContainsKey(Models[m].File) ? _launched[unit] : 0;
}
