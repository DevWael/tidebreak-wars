using TidebreakWars.Rules;

namespace TidebreakWars.Rules.Tests;

/// <summary>Most tests only care how something moves. They use today's unit of that kind.</summary>
internal static class Today
{
    public static UnitType Unit(Mover kind) => Catalogue.Standard[Catalogue.Standard.Find(kind switch { Mover.Hover => "skiff-lancer", Mover.Ship => "lamplighter", _ => "halberd" })];
    public static int Add(this World world, Mover kind, byte team, int cell) => world.Add(Unit(kind).Index, team, cell);

    private static readonly Map Map = new();
    /// <summary>The cell of a vent of the test map.</summary>
    public static int Vent(int n) => Map.Vents[n].Cell;
}
