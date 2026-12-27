namespace TidebreakWars.Rules;

// Mines cost money, one by one as they are laid. World.Mines.cs has everything else.
public sealed partial class Match
{
    /// <summary>Whether a player can lay mines in this match at all: where nobody has money there are none.</summary>
    public bool HasMines => HasBases;

    private void PayForMines()
    {
        if (World.MineAsks.Count == 0) return;
        foreach ((int unit, int cell) in World.MineAsks)
        {
            if (!World.Alive[unit] || World.Order[unit] != OrderKind.LayMines) continue;
            byte player = World.Player[unit];
            int price = MineField.PriceOf(World.LaysAtSea(World.TypeOf(unit)));
            if (World.MinesOf(player) >= MineField.Most) { World.StopLaying(unit); continue; }
            if (World.HasOwnMine(World.Team[unit], World.LaysAtSea(World.TypeOf(unit)), cell)) continue; // somebody else was first in this step
            if (Players[player].Money < price) continue; // it waits there, and the player sees that he has no money
            Spend(Players[player], price);
            World.PutMine(unit, cell);
        }
        World.MineAsks.Clear();
    }
}
