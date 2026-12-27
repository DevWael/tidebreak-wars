using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The upgrades of the units in sight.
public sealed partial class Snapshot
{
    /// <summary>What a unit has: a bit for each row of data/game/upgrades.csv.</summary>
    public readonly int[] Upgrades = new int[Capacity];
    /// <summary>What is left of its shield or its plates, from 0 to 1. Below 0 it has none.</summary>
    public readonly float[] Guard = new float[Capacity];
    private int[] _suits = []; // of each type: all that would fit it

    private void ReadUpgrades(World world)
    {
        if (_suits.Length == 0) _suits = [.. world.Types.All.Select(t => world.Types.Upgrades.Where(u => u.Suits(t)).Sum(u => 1 << u.Number))];
        for (int i = 0; i < Count; i++)
        {
            Upgrades[i] = Alive[i] ? world.Upgrades[Player[i]] & _suits[Type[i]] : 0;
            Guard[i] = Upgrades[i] == 0 ? -1 : world.GuardOf(i) / 1000f;
        }
    }
}
