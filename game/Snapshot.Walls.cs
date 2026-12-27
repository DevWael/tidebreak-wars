using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A piece of a wall as the player knows it.</summary>
/// <param name="Number">Its number in the match. Orders name the cell.</param>
/// <param name="Cell">Its north-west cell.</param>
/// <param name="Rises">Ticks for which it still grows or is repaired: see <see cref="Wall.Rises"/>.</param>
public readonly record struct WallView(int Number, int Cell, byte Player, byte Side, int Line, bool Gate, float Health, int Rises);

// The walls that the player knows of. One of an enemy that is out of sight stays as he saw it last, also when it is gone.
public sealed partial class Snapshot
{
    public readonly List<WallView> Walls = [];
    private readonly Dictionary<int, int> _wallOn = []; // the north-west cell of a piece, and its place in the list

    /// <summary>The piece on a cell, as far as the player knows.</summary>
    public WallView? WallAt(int cell) => Walls.Count > 0 && cell >= 0 && _wallOn.TryGetValue(Wall.Corner(_map.Width, cell), out int n) ? Walls[n] : null;

    private void ReadWalls(World world, TeamView view, bool all, Snapshot? before)
    {
        if (!world.Map.HasWalls) return;
        Walls.Clear();
        _wallOn.Clear();
        for (int n = 0; n < world.Walls.Count; n++)
        {
            Wall wall = world.Walls[n];
            if (all ? wall.Gone : !wall.IsKnownTo(_own)) continue;
            bool sees = all || wall.Side == _own || view.Sees(wall.Cell);
            if (wall.Gone && sees) continue; // he sees the hole. The rules only look a few times a second
            var now = new WallView(n, wall.Cell, wall.Player, wall.Side, wall.Line, wall.Gate, wall.Gone ? 1 : wall.Health / (Wall.Full * 100f), sees ? wall.Rises : 0);
            if (!sees && before?.WallAt(wall.Cell) is { } old && old.Number == n) now = old with { Rises = 0 };
            _wallOn[wall.Cell] = Walls.Count;
            Walls.Add(now);
        }
    }
}
