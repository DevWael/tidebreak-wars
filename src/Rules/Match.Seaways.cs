namespace TidebreakWars.Rules;

// What the sea is worth to a fleet, for the computers: which harbours are joined, and which bases guns reach from the water.
// docs/arsenal.md, chapter 29e, has what this found on each map.
public sealed partial class Match
{
    /// <summary>How near ships come to a base: with guns that reach this far, in mm, they hit it from water with room for a large hull. Or int.MaxValue.</summary>
    internal readonly record struct Shore(int Always, int AtFlood);

    /// <summary>How far the sea of a start place brings ships to the base of another: at every tide, and at Flood.</summary>
    internal Shore ShoreOf(int from, int to)
    {
        _shores ??= new Shore?[Map.Plan.Starts.Length * Map.Plan.Starts.Length];
        return _shores[from * Map.Plan.Starts.Length + to] ??= Measure();

        Shore Measure()
        {
            int home = Map.Home(to, Mover.Land), harbour = Map.Harbour(from), basin = Basins[harbour], region = Map.Region(Mover.Ship, harbour), always = int.MaxValue, flood = int.MaxValue;
            for (int dy = -Farthest; dy <= Farthest; dy += 2)
                for (int dx = -Farthest; dx <= Farthest; dx += 2)
                {
                    int cell = home + dy * Map.Width + dx, far = dx * dx + dy * dy;
                    if (far > Farthest * Farthest || Math.Abs(home % Map.Width + dx - cell % Map.Width) > 0 || !Map.InGrid(cell) || !Map.Has(cell)) continue;
                    far = Numbers.Sqrt(far) * Map.CellSize;
                    if (basin > 0 && Basins[cell] == basin && far < always && IsRoomy(cell)) always = far;
                    if (far < flood && Map.Region(Mover.Ship, cell) == region && Map.EverOpen(Mover.Ship, cell)) flood = far;
                }
            return new Shore(always, flood);
        }
    }

    private Shore?[]? _shores;
    private const int Farthest = 65;                // cells: 130 m, further than any gun of a ship

    /// <summary>Whether there is water at every tide for 4 m around a cell.</summary>
    internal bool IsRoomy(int cell)
    {
        foreach (int near in (ReadOnlySpan<int>)[-2, 2, -2 * Map.Width, 2 * Map.Width]) if (!Map.InGrid(cell + near) || Basins[cell + near] == 0) return false;
        return Basins[cell] > 0;
    }
}
