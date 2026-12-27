namespace TidebreakWars.Rules;

/// <summary>
/// A place that soldiers can enter: a house, a row of houses under one roof, a bunker, or the wall of a fort with its towers.
/// It is every piece of ground of the kinds "house" and "wall" that hangs together, so a map needs no list of them.
/// What happens to it in a match is in World.Houses.cs.
/// </summary>
/// <param name="IsWall">The wall of a fort: too thick to be shot down.</param>
/// <param name="Cells">The ground it covers.</param>
/// <param name="Windows">Where the soldiers stand: one place for each squad, all around.</param>
/// <param name="Doors">For each window the cell in front of it, where one comes out.</param>
/// <param name="X">The middle in mm.</param>
/// <param name="Health">In hit points. 0 for a wall.</param>
public sealed record House(int Index, bool IsWall, int[] Cells, int[] Windows, int[] Doors, int X, int Y, int Health)
{
    /// <summary>So many squads of one side fit in.</summary>
    public int Room => Windows.Length;
}

public sealed partial class Map
{
    private const int MostRoom = 8, MostOnWall = 12, RoomOf = 8, WallOf = 14; // cells for each squad
    private const int LeastHealth = 1000, MostHealth = 3600, HealthOf = 60;     // hit points: for each cell

    /// <summary>All places that soldiers can enter.</summary>
    public readonly House[] Houses;
    private readonly int[] _houseAt;            // for each cell the number of its house plus 1. Empty on a map without any

    /// <summary>The number of the house at a cell, or -1.</summary>
    public int HouseAt(int cell) => _houseAt.Length == 0 ? -1 : _houseAt[cell] - 1;

    /// <summary>Finds what hangs together. Only where soldiers get in at all.</summary>
    private House[] FindHouses(out int[] at)
    {
        int house = Array.FindIndex(GroundKind.All, g => g.Id == "house"), wall = Array.FindIndex(GroundKind.All, g => g.Id == "wall");
        var found = new List<House>();
        at = [];
        for (int start = 0; start < Cells; start++)
        {
            if (Kind[start] != house && Kind[start] != wall || !Has(start)) continue;
            if (at.Length == 0) at = new int[Cells];
            if (at[start] != 0) continue;
            var cells = new List<int> { start };
            at[start] = -1;
            for (int n = 0; n < cells.Count; n++)
                foreach (int side in Sides(cells[n]))
                    if (Kind[side] == Kind[start] && at[side] == 0) { at[side] = -1; cells.Add(side); }
            // A window is a cell at the rim with open ground in front of it.
            var rim = new List<(int Window, int Door)>();
            foreach (int cell in cells)
                foreach (int side in Sides(cell))
                    if (Kind[side] != house && Kind[side] != wall && CanStep(Mover.Foot, cell, side) && CanStep(Mover.Foot, side, cell) && EverOpen(Mover.Land, side)) { rim.Add((cell, side)); break; }
            if (rim.Count == 0) continue;
            bool isWall = Kind[start] == wall;
            int room = Math.Clamp(cells.Count / (isWall ? WallOf : RoomOf), 2, isWall ? MostOnWall : MostRoom);
            // As far from each other as they can be.
            var chosen = new List<(int Window, int Door)> { rim[0] };
            while (chosen.Count < room)
            {
                (int Window, int Door) best = default;
                long most = 0;
                foreach ((int Window, int Door) one in rim)
                {
                    long near = chosen.Min(c => Between(c.Window, one.Window));
                    if (near > most) (most, best) = (near, one);
                }
                if (most == 0) break;
                chosen.Add(best);
            }
            found.Add(new House(found.Count, isWall, [.. cells], [.. chosen.Select(c => c.Window)], [.. chosen.Select(c => c.Door)],
                (int)(cells.Sum(c => (long)CentreX(c)) / cells.Count), (int)(cells.Sum(c => (long)CentreY(c)) / cells.Count), isWall ? 0 : Math.Clamp(cells.Count * HealthOf, LeastHealth, MostHealth)));
            foreach (int cell in cells) at[cell] = found.Count;
        }
        for (int cell = 0; cell < at.Length; cell++) at[cell] = Math.Max(0, at[cell]);
        return [.. found];

        IEnumerable<int> Sides(int cell)
        {
            int x = cell % Width, y = cell / Width;
            if (y > 0) yield return cell - Width;
            if (x > 0) yield return cell - 1;
            if (x < Width - 1) yield return cell + 1;
            if (y < Height - 1) yield return cell + Width;
        }
    }
}
