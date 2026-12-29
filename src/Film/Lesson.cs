using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>What one can learn from a match. Most: the unit that did the most. Nothing: the kind of which many fell and that destroyed next to nothing. Money: it lay unused.</summary>
public enum LessonKind : byte { Most, Nothing, Money }

/// <summary>One thing that was different in this match, in numbers: the game makes a picture of it and no advice.</summary>
/// <param name="From">The part of the match that it is about, in ticks.</param>
/// <param name="Type">The unit in the catalogue, or -1.</param>
/// <param name="Count">Most: how many it destroyed. Nothing: how many fell. Money: how much lay there at the most.</param>
/// <param name="Other">Nothing: how many they destroyed together. Money: what the strongest enemy had unused on average in that time.</param>
/// <param name="Weight">How different it was, in thousandths. Only for the order.</param>
public readonly record struct Lesson(LessonKind Kind, int From, int Until, int Type, int Count, int Other, int Rank, int Weight)
{
    public const int Most = 3;
    private const int Second = Tide.TicksPerSecond;
    private const int Much = 4000;      // money that lies there is much from here on
    private const int LongEnough = 60;  // seconds

    internal static Lesson[] Of(Chart chart, Story story, long[][] strength, Chart.Loss[] losses, byte[] sides, int own)
    {
        var found = new List<Lesson>();
        Hero[] mine = [.. story.Heroes.Where(h => h.Side == own)];
        if (story.Best(own) is { Beaten: >= 2 } best) found.Add(new Lesson(LessonKind.Most, Math.Max(0, best.Began - 10 * Second), best.FellAt < 0 ? chart.Ticks : best.FellAt, best.Type, best.Beaten, 0, best.Rank, 500));

        // Of the kinds of which at least four fell: the one that gave the least for what it cost.
        long all = losses.Where(l => l.Side == own && !l.Building).Sum(l => (long)l.Worth);
        foreach (IGrouping<int, Chart.Loss> kind in losses.Where(l => l.Side == own && !l.Building && !l.Sea).GroupBy(l => l.Type).OrderBy(g => g.Key))
        {
            long cost = kind.Sum(l => (long)l.Worth), brought = mine.Where(h => h.Type == kind.Key).Sum(h => h.Worth);
            if (kind.Count() < 4 || cost < 2000 || cost * 8 < all || brought * 4 > cost) continue;
            found.Add(new Lesson(LessonKind.Nothing, kind.First().Tick, kind.Last().Tick, kind.Key, kind.Count(), mine.Where(h => h.Type == kind.Key).Sum(h => h.Beaten), 0, (int)(1000 * (cost - brought) / Math.Max(1, all))));
        }
        if (!chart.IsMission && Idle(chart, strength, sides, own) is { } idle) found.Add(idle);
        // One of each kind, and the most different ones.
        return [.. found.OrderByDescending(l => l.Weight).DistinctBy(l => l.Kind).Take(Most)];
    }

    /// <summary>The longest time in which a side had much money that it did not spend, when it was more than what the enemy left lying.</summary>
    private static Lesson? Idle(Chart chart, long[][] strength, byte[] sides, int own)
    {
        int[][] money = chart.Money;
        long Of(int n, bool enemy)
        {
            var sum = new long[8];
            for (int p = 0; p < money[n].Length; p++) sum[sides[p]] += Math.Max(0, money[n][p]);
            if (!enemy) return sum[own];
            sum[own] = 0;
            return sum.Max();
        }
        // Much is also much beside what stands in the field.
        bool IsMuch(int n) => Of(n, false) is var lies && lies >= Much && lies * 6 >= strength[Math.Min(strength.Length - 1, n * chart.Every)][own];
        (int From, int Until) longest = (0, 0);
        for (int n = 0; n < money.Length; n++)
        {
            if (!IsMuch(n)) continue;
            int from = n;
            while (n < money.Length && IsMuch(n)) n++;
            if (n - from > longest.Until - longest.From) longest = (from, n);
        }
        int seconds = (longest.Until - longest.From) * chart.Every;
        if (seconds < LongEnough) return null;
        long most = 0, lay = 0, others = 0;
        for (int n = longest.From; n < longest.Until; n++) (most, lay, others) = (Math.Max(most, Of(n, false)), lay + Of(n, false), others + Of(n, true));
        int count = longest.Until - longest.From;
        if (chart.Eyes < 0 && others * 3 > lay * 2) return null; // the enemy did the same
        return new Lesson(LessonKind.Money, longest.From * chart.Every * Second, longest.Until * chart.Every * Second, -1, (int)most, (int)(others / count), 0, (int)Math.Min(1000, 300 + 1000L * seconds * Second / Math.Max(1, chart.Ticks)));
    }
}
