namespace TidebreakWars.Rules.Tests;

/// <summary>
/// The numbers of cells on all maps that are not larger than 320 x 288 cells, which is every map that these tests play on
/// unless they say so. On a larger map ask the map itself.
/// </summary>
internal static class Grid
{
    public const int Width = 320, Height = 288, Cells = Width * Height;
    private static readonly Map _map = new();
    public static readonly Sightlines Sight = new(_map);

    public static int CellAt(int x, int y) => _map.CellAt(x, y);
    public static int CentreX(int cell) => _map.CentreX(cell);
    public static int CentreY(int cell) => _map.CentreY(cell);
    public static int MiddleX(UnitType building, int cell) => _map.MiddleX(building, cell);
    public static int MiddleY(UnitType building, int cell) => _map.MiddleY(building, cell);
    public static IEnumerable<int> Under(UnitType building, int cell, int extra = 0) => _map.Under(building, cell, extra);
    public static long Between(int a, int b) => _map.Between(a, b);
}
