using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Of the transports: who is inside, and how many places are taken.
public sealed partial class Snapshot
{
    /// <summary>A unit of the player that sits in a transport. It is not on the field, so it is not alive for the screen, but it is not lost.</summary>
    public readonly bool[] Aboard = new bool[Capacity];
    /// <summary>Of an aboard unit the slot of its transport.</summary>
    public readonly int[] Ferry = new int[Capacity];
    /// <summary>Of a unit of the player the transport that it is about to get into, or -1.</summary>
    public readonly int[] Boards = new int[Capacity];
    /// <summary>Of a transport: the places that are taken, and those that somebody is on his way to.</summary>
    public readonly int[] Cargo = new int[Capacity], Coming = new int[Capacity];
    /// <summary>Somebody gets in or out now, so an aircraft is low.</summary>
    public readonly bool[] Loads = new bool[Capacity], LetsOut = new bool[Capacity];

    private const float LoadsAt = 2.4f, RopesAt = 8; // m over the ground: soldiers slide down ropes, so that it is over their heads

    private readonly int[] _ropesTill = new int[Capacity];

    /// <summary>Soldiers slide down from it now, or have not reached the ground yet.</summary>
    private bool IsOnRopes(World world, int i, Snapshot? before)
    {
        bool lets = world.LetsOut(i) && world.PassengersOf(i).All(p => world.TypeOf(p).Mover == Mover.Foot);
        _ropesTill[i] = lets ? world.Tick + 24 : before != null && i < before.Count && before.Id[i] == Id[i] ? before._ropesTill[i] : 0;
        return world.Tick < _ropesTill[i];
    }

    private void ReadTransports(World world)
    {
        for (int i = 0; i < Count; i++)
        {
            Boards[i] = Alive[i] && Player[i] == Battle.Player ? world.BoardsOf(i) : -1;
            Aboard[i] = world.Alive[i] && world.IsAboard(i);
            if (Aboard[i])
            {
                // Also when everything is shown: nobody stands in the water under a ship.
                Alive[i] = false;
                Ferry[i] = world.LifterOf(i);
                continue;
            }
            if (!Alive[i] || world.TypeOf(i).Seats == 0) { Cargo[i] = Coming[i] = 0; Loads[i] = LetsOut[i] = false; continue; }
            Cargo[i] = world.SeatsTaken(i);
            Coming[i] = Player[i] == Battle.Player ? world.SeatsTaken(i, coming: true) - Cargo[i] : 0;
            LetsOut[i] = world.LetsOut(i);
            Loads[i] = LetsOut[i] || world.IsLoading(i);
        }
    }
}
