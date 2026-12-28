using TidebreakWars.Rules;

namespace TidebreakWars.Rules.Tests;

/// <summary>Most tests only care how something moves. They use today's unit of that kind.</summary>
internal static class Today
{
    public static UnitType Unit(Mover kind) => Catalogue.Standard[Catalogue.Standard.Find(kind switch { Mover.Hover => "skiff-lancer", Mover.Ship => "lamplighter", _ => "halberd" })];
    public static int Add(this World world, Mover kind, byte team, int cell) => world.Add(Unit(kind).Index, team, cell);

    private static readonly Map Map = new();
    // The rule tests play on the two plain practice maps. MapTests looks at the real ones.
    public static int Home(int team, Mover mover) => Map.Home(team, mover);
    /// <summary>The cell nearest to a place, but not nearer than so many mm, that will do. Whether it does is only asked until one is found: that takes far longer than to measure.</summary>
    public static int Nearest(Map map, int place, long beyond, Func<int, bool> fits)
    {
        (long Far, int Cell)[] all = [.. Enumerable.Range(0, map.Cells).Select(c => (map.Between(c, place), c)).Where(c => c.Item1 > beyond * beyond)];
        Array.Sort(all);
        return all.First(c => fits(c.Cell)).Cell;
    }
    public static bool InBase(int team, int cell) => Map.InBase(team, cell);
    public static int Mirror(int cell) => Map.Mirror(cell);
    public static MatchSetup Duel(ulong seed, BotLevel? blue = null, BotLevel? red = null) => MatchSetup.Duel(seed, blue, red) with { Map = Map.Practice };
    public static MatchSetup Bases(ulong seed, BotLevel? blue = null, BotLevel? red = null) => MatchSetup.Bases(seed, blue, red) with { Map = Map.PracticeBases };
    /// <summary>The cell of a vent of the test map.</summary>
    public static int Vent(int n) => Map.Vents[n].Cell;
}
