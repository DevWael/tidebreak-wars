using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>
/// Finds the moment that turned a match, from its numbers alone: the minute after which the winner was further ahead and never fell back, in
/// which the others lost much, and before which it was still open. A base that burns when all is over turns nothing. See docs/story.md.
/// </summary>
public static class Tipping
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>The swing is looked for between two means of so many seconds, a minute apart.</summary>
    private const int Calm = 6, Apart = 60;
    /// <summary>With this 1.2 times as much as the enemy is as good as 67% of a victory, 1.5 times 84% and twice 94%.</summary>
    private const double Sharp = 4;

    /// <param name="Tick">The height of it. From, Until: the minute around it.</param>
    /// <param name="X">The place in mm, or -1 when it was no fight.</param>
    public readonly record struct Point(int Tick, int From, int Until, int Side, int X, int Y, TurnKind Kind);

    /// <summary>The turning point, or null for a match that nobody won.</summary>
    /// <param name="worth">What each side has, with its money, for each second: see <see cref="Chart.Worth"/>.</param>
    public static Point? Find(long[][] worth, Chart.Fight[] fights, Chart.Blow[] blows, int winner)
    {
        if (winner < 0 || worth.Length < Apart) return null;
        double[] ahead = Ahead(worth, winner, out double[] enemy);
        int count = ahead.Length;
        // What was never given back: the lowest that comes after each second.
        var least = new double[count];
        double low = double.MaxValue;
        for (int n = count - 1; n >= 0; n--) least[n] = low = Math.Min(low, ahead[n]);
        // Where somebody fought. Without that a side that spends its first money looks as if it had lost something.
        var fought = new bool[count + 1];
        foreach (Chart.Fight fight in fights) if (fight.All >= 1000) Mark(fight.From, fight.Until);
        foreach (Chart.Blow blow in blows) Mark(blow.Hits, blow.Hits);
        (double Gain, int At) best = (0, -1), quiet = (0, -1);
        int seen = 0; // seconds with a fight in the minute that is looked at
        for (int n = 0; n < Math.Min(Apart, count); n++) if (fought[n]) seen++;
        for (int n = 0; n + 5 < count; n++)
        {
            int after = Math.Min(count - 1, n + Apart);
            // How open it still was, how much further ahead the winner is a minute later and stays, and how much of the others is gone.
            double open = 1 / (1 + Math.Exp(Sharp * ahead[n])), gain = open * (Math.Min(ahead[after], least[after]) - ahead[n]);
            if (gain > quiet.Gain) quiet = (gain, n);
            gain *= 0.01 + Math.Max(0, enemy[n] - enemy[after]) / Math.Max(1, enemy[n]);
            if (seen > 0 && gain > best.Gain) best = (gain, n);
            if (fought[n]) seen--;
            if (n + Apart < count && fought[n + Apart]) seen++;
        }
        bool inFight = best.At >= 0;
        int from = inFight ? best.At : quiet.At;
        if (from < 0) return null;
        int until = Math.Min(count - 1, from + Apart);
        // The big weapon or the fight that did it: where the others lost the most more than the winner.
        foreach (Chart.Blow blow in blows)
            if (blow.Side == winner && blow.Hits >= from * Second && blow.Hits <= until * Second) return new Point(blow.Hits, from * Second, until * Second, winner, blow.X, blow.Y, TurnKind.Strike);
        long most = 0;
        Chart.Fight? where = null;
        foreach (Chart.Fight fight in fights)
        {
            if (fight.Until < from * Second || fight.From > until * Second) continue;
            long so = fight.All - 2 * fight.Lost[winner];
            if (so > most) (most, where) = (so, fight);
        }
        // Its height is where the others fell the fastest.
        int steep = from + (until - from) / 2;
        double fall = 0;
        for (int n = from; n + 10 <= until; n++) if (enemy[n] - enemy[n + 10] > fall) (steep, fall) = (n + 5, enemy[n] - enemy[n + 10]);
        return new Point(steep * Second, from * Second, until * Second, winner, where?.X ?? -1, where?.Y ?? -1, TurnKind.Battle);

        void Mark(int first, int last) { for (int n = Math.Max(0, first / Second); n <= Math.Min(count - 1, last / Second); n++) fought[n] = true; }
    }

    /// <summary>
    /// The turning point of a race for points: from there on the winner earned more than the others, minute for minute, than before, while the race was
    /// still open. It is where the vent changed hands that did it.
    /// </summary>
    public static Point? InRace(long[][] points, (int Tick, int Vent, int Side)[] vents, Func<int, (int X, int Y)> placeOf, int winner)
    {
        if (winner < 0 || points.Length < Apart) return null;
        long goal = Math.Max(1, points[^1][winner]);
        long Lead(int n) { long most = 0; for (int s = 0; s < points[n].Length; s++) if (s != winner) most = Math.Max(most, points[n][s]); return points[n][winner] - most; }
        double best = 0;
        (int Tick, int Vent, int Side)? found = null;
        foreach (var taken in vents)
        {
            int at = Math.Min(points.Length - 1, taken.Tick / Second), before = Math.Max(0, at - Apart), after = Math.Min(points.Length - 1, at + Apart);
            if (taken.Side != winner || after - at < 10) continue;
            // How much faster the lead grows for the rest of the match than in the minute before, and how much of the race was still to run.
            double grew = at == before ? 0 : (Lead(at) - Lead(before)) / (double)(at - before), grows = (Lead(points.Length - 1) - Lead(at)) / (double)(points.Length - at);
            double soon = (Lead(after) - Lead(at)) / (double)(after - at), gain = (Math.Min(grows, soon) - grew) * (1 - Math.Max(points[at].Max(), Math.Abs(Lead(at))) / (double)goal);
            if (gain > best) (best, found) = (gain, taken);
        }
        if (found is not { } turn) return null;
        (int x, int y) = placeOf(turn.Vent);
        return new Point(turn.Tick, Math.Max(0, turn.Tick - Apart / 2 * Second), turn.Tick + Apart / 2 * Second, winner, x, y, TurnKind.Vent);
    }

    /// <summary>For each second the logarithm of how many times stronger a side was than its strongest enemy, and what that one had.</summary>
    private static double[] Ahead(long[][] worth, int side, out double[] enemy)
    {
        var ahead = new double[worth.Length];
        enemy = new double[worth.Length];
        for (int n = 0; n < worth.Length; n++)
        {
            double own = 0, other = 0;
            for (int m = Math.Max(0, n - Calm / 2); m <= Math.Min(worth.Length - 1, n + Calm / 2); m++)
            {
                own += worth[m][side];
                long most = 0;
                for (int s = 0; s < worth[m].Length; s++) if (s != side) most = Math.Max(most, worth[m][s]);
                other += most;
                if (m == n) enemy[n] = most;
            }
            ahead[n] = Math.Log(Math.Max(1, own) / Math.Max(100, other));
        }
        return ahead;
    }
}
