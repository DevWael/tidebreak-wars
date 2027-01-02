namespace TidebreakWars.Rules;

// Who has driven into a building and shut the gate. What is meant for him hits the walls. Who drives in and when he comes out: Match.Gates.cs.
public sealed partial class World
{
    private readonly int[] _housed;         // the slot of the building + 1, or 0
    private readonly int[] _housedAt;       // the tick in which the gate was shut, 0 while it is open

    /// <summary>The building in which a unit waits behind a shut gate, or -1.</summary>
    public int HousedIn(int i) => _housed[i] - 1;
    /// <summary>For how many ticks the gate is shut.</summary>
    public int HousedFor(int i) => _housed[i] > 0 ? Tick - _housedAt[i] : 0;

    /// <param name="building">-1: the gate opens.</param>
    internal void House(int i, int building)
    {
        if (building < 0) _housedAt[i] = 0; else if (_housed[i] == 0) _housedAt[i] = Tick;
        _housed[i] = building + 1;
    }

    /// <summary>Whom a hit on a unit really hits.</summary>
    private int BehindGates(int i) => _housed[i] > 0 && Alive[_housed[i] - 1] ? _housed[i] - 1 : i;

    private void AddHoused(ref Hash hash, int i) { if ((_housed[i] | _housedAt[i]) != 0) hash.Add((long)_housed[i] << 32 | (uint)_housedAt[i]); }
}
