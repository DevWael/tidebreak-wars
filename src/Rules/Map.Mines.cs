namespace TidebreakWars.Rules;

// Where each side knows of mines, for whoever looks for a way: round them when the detour is short, and through them when
// there is no other way. World.Mines.cs says which mines there are.
public sealed partial class Map
{
    /// <summary>What a cell beside a mine costs on a way, in ticks: beside one of the own side hardly anything, beside one of an enemy a lot.</summary>
    internal const int OwnMine = 6, EnemyMine = 60;
    private ushort[]?[]? _mineCost;         // two for each side, land and sea. Made with the first mine, so other matches ask no further

    /// <summary>The extra ticks for each cell of the map that a side counts because of mines. Null: there never was one.</summary>
    internal ushort[]? MineCost(int side, Mover mover) => _mineCost?[side * 2 + (mover == Mover.Ship ? 1 : 0)];

    /// <summary>A side learns of a mine, or it is gone: the costs around it go up, or down again by the same.</summary>
    internal void MarkMine(int side, bool sea, int x, int y, int reach, int cost)
    {
        _mineCost ??= new ushort[]?[World.MostPlayers * 2];
        ushort[] costs = _mineCost[side * 2 + (sea ? 1 : 0)] ??= new ushort[Cells];
        foreach (int cell in Circle(x, y, reach)) costs[cell] = (ushort)(costs[cell] + cost);
    }
}
