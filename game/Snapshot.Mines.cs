using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A mine that the player knows of.</summary>
/// <param name="Friend">He or an ally laid it.</param>
/// <param name="Left">How much of its time is left, from 1 to 0.</param>
public readonly record struct MineView(Vector3 Place, int Player, bool Sea, bool Friend, float Left);

public sealed partial class Snapshot
{
    public readonly List<MineView> Mines = [];
    /// <summary>How many of them the player has laid himself.</summary>
    public int OwnMines { get; private set; }

    private void ReadMines(World world, bool all, float water)
    {
        Mines.Clear();
        OwnMines = 0;
        foreach (Mine mine in world.Mines)
        {
            if (!all && !mine.IsKnownTo(_own)) continue;
            Mines.Add(new MineView(OnGroundAt(_map, mine.X, mine.Y, mine.Sea ? water : -100), mine.Player, mine.Sea, mine.Side == _own, 1 - (Tick - mine.Born) / (float)World.MineLasts));
            if (mine.Player == Battle.Player) OwnMines++;
        }
    }
}
