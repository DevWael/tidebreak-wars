namespace TidebreakWars.Rules;

/// <summary>Who starts where on a map with more than two start places.</summary>
public static class Seating
{
    /// <summary>
    /// The start place of each player, or null on a map with two: there each side has its own. What the set-up does not say
    /// the seed decides. Allies sit beside each other, and when places are left over everybody has as much room as he can.
    /// </summary>
    public static int[]? Deal(MatchSetup setup, MapPlan plan)
    {
        int places = plan.Starts.Length, count = setup.Players.Length;
        if (places == 2) return null;
        if (count > places) throw new ArgumentException($"{plan.Title} has {places} start places, too few for {count} players", nameof(setup));
        var dice = new Random64(setup.Seed * 0x9E3779B97F4A7C15UL + 1704);
        for (int n = 0; n < 8; n++) dice.Next(2);
        int first = dice.Next(places);
        // The sides in a new order, and the players of each side too.
        int[] order = [.. Enumerable.Range(0, count)];
        for (int n = count - 1; n > 0; n--) { int other = dice.Next(n + 1); (order[n], order[other]) = (order[other], order[n]); }
        order = [.. order.GroupBy(p => setup.Players[p].Side).SelectMany(side => side)];
        var seat = new int[count];
        if (setup.Players.All(p => p.Start == null))
        {
            for (int n = 0; n < count; n++) seat[order[n]] = (first + n * places / count) % places;
            return seat;
        }
        // Some have chosen. The others go beside an ally, or as far from everybody as possible.
        Array.Fill(seat, -1);
        for (int p = 0; p < count; p++)
        {
            if (setup.Players[p].Start is not { } wanted) continue;
            if ((uint)wanted >= places || seat.Contains(wanted)) throw new ArgumentException($"{plan.Title} has no free start place {wanted}", nameof(setup));
            seat[p] = wanted;
        }
        foreach (int p in order)
        {
            if (seat[p] >= 0) continue;
            int best = -1, most = int.MinValue;
            for (int n = 0; n < places; n++)
            {
                int place = (first + n) % places, ally = places, enemy = places;
                if (seat.Contains(place)) continue;
                for (int other = 0; other < count; other++)
                {
                    if (seat[other] < 0) continue;
                    int apart = Math.Abs(seat[other] - place), around = Math.Min(apart, places - apart);
                    if (setup.Players[other].Side == setup.Players[p].Side) ally = Math.Min(ally, around); else enemy = Math.Min(enemy, around);
                }
                int worth = enemy - ally * places;
                if (worth > most) (most, best) = (worth, place);
            }
            seat[p] = best;
        }
        return seat;
    }
}
