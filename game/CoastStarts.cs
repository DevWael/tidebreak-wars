namespace TidebreakWars.Game;

/// <summary>
/// Which start places a small match gets on a coast that the game has drawn. Nobody has played matches on it, as on the maps made by hand, but it is only shown
/// when all its places are equally good. So all neighbours will do. Numbers from 1 on. It needs nothing of Godot, so the tests of the rules look at it too.
/// </summary>
public static class CoastStarts
{
    /// <summary>For one against one: every place and the next one around the coast.</summary>
    public static (int One, int Other)[] Pairs(int places) => [.. Enumerable.Range(1, places).Select(n => (n, n % places + 1))];

    /// <summary>For two against two: the first of four places in a row, which can be any.</summary>
    public static int[] Rows(int places) => [.. Enumerable.Range(1, places)];

    /// <summary>Two places are near each other when nobody starts between them. Counted from 0 on here, as in a match.</summary>
    public static bool AreNear(int places, int one, int other) => Math.Abs(one - other) is var apart && (apart == 1 || apart == places - 1);
}
