using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

public sealed partial class Alliance
{
    /// <summary>
    /// Where three or four friends and their enemies start on a map with eight places around a ring: each side has its places
    /// beside each other, and the two meet at both ends. One and two of a side have pairs and rows that were measured: MatchChoice.Near.
    /// </summary>
    public static MatchSetup Seats(MatchSetup match)
    {
        int places = MapFile.PlacesOf(match.Map), half = match.Players.Count(p => p.Side == 0);
        if (half < 3 || match.Players.All(p => p.Start != null) || places < match.Players.Length) return match;
        ulong dice = match.Seed;
        int first = (int)(Mix(ref dice) % (ulong)places);
        var next = new int[] { 0, half };
        bool turned = Mix(ref dice) % 2 == 1;
        return match with { Players = [.. match.Players.Select(p => p with { Start = (first + next[turned ? 1 - p.Side : p.Side]++) % places })] };
    }

    private static ulong Mix(ref ulong state)
    {
        ulong x = state += 0x9E3779B97F4A7C15UL;
        x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9UL;
        x = (x ^ x >> 27) * 0x94D049BB133111EBUL;
        return x ^ x >> 31;
    }
}
