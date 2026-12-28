namespace TidebreakWars.NewCoast;

/// <summary>Rain on a coarse field of heights: it cuts valleys that branch and join, and says where rivers run. One processor, one order.</summary>
internal static class Rain
{
    /// <summary>A pile from which the lowest comes first, and of two that are equally low the one with the smaller number.</summary>
    internal sealed class Pile(int room)
    {
        private float[] _key = new float[room];
        private int[] _what = new int[room];
        public int Count { get; private set; }

        public void Clear() => Count = 0;
        private static bool Before(float a, int x, float b, int y) => a < b || a == b && x < y;

        public void Add(float key, int what)
        {
            if (Count == _key.Length) { Array.Resize(ref _key, Count * 2); Array.Resize(ref _what, Count * 2); }
            int at = Count++;
            while (at > 0 && Before(key, what, _key[(at - 1) >> 1], _what[(at - 1) >> 1])) { (_key[at], _what[at]) = (_key[(at - 1) >> 1], _what[(at - 1) >> 1]); at = (at - 1) >> 1; }
            (_key[at], _what[at]) = (key, what);
        }

        public (float Key, int What) Take()
        {
            var first = (_key[0], _what[0]);
            Count--;
            (float key, int what) = (_key[Count], _what[Count]);
            int at = 0;
            while (true)
            {
                int next = 2 * at + 1;
                if (next >= Count) break;
                if (next + 1 < Count && Before(_key[next + 1], _what[next + 1], _key[next], _what[next])) next++;
                if (!Before(_key[next], _what[next], key, what)) break;
                (_key[at], _what[at]) = (_key[next], _what[next]);
                at = next;
            }
            (_key[at], _what[at]) = (key, what);
            return first;
        }
    }

    /// <summary>Fills every hollow to its lowest rim. order: the lowest first; to: where the water of each place goes, or -1 into the sea.</summary>
    private static void Pour(float[] height, int wide, int high, float[] full, int[] order, int[] to, Pile pile)
    {
        int count = wide * high, done = 0;
        var seen = new bool[count];
        pile.Clear();
        for (int n = 0; n < count; n++)
        {
            to[n] = -1;
            int c = n % wide, r = n / wide;
            bool out_ = height[n] <= 0 || r == 0 || c == 0 || r == high - 1 || c == wide - 1;
            full[n] = out_ ? height[n] : float.MaxValue;
            if (out_) pile.Add(height[n], n);
        }
        while (pile.Count > 0)
        {
            (float level, int n) = pile.Take();
            if (seen[n]) continue;
            seen[n] = true;
            order[done++] = n;
            int c = n % wide, r = n / wide;
            for (int d = 0; d < 9; d++)
            {
                int rr = r + d / 3 - 1, cc = c + d % 3 - 1, m = rr * wide + cc;
                if (d == 4 || (uint)rr >= (uint)high || (uint)cc >= (uint)wide || seen[m]) continue;
                float rise = Math.Max(height[m], level + 0.002f);
                if (rise < full[m]) { full[m] = rise; to[m] = n; pile.Add(rise, m); }
            }
        }
    }

    /// <summary>Valleys. soft says how easily each place is cut, 0 for hard rock.</summary>
    public static void Cut(float[] height, int wide, int high, int times, float[] soft, float strong)
    {
        int count = wide * high;
        float[] full = new float[count], water = new float[count], round = new float[count];
        int[] order = new int[count], to = new int[count];
        var pile = new Pile(count);
        for (int step = 0; step < times; step++)
        {
            Pour(height, wide, high, full, order, to, pile);
            Array.Fill(water, 1);
            for (int k = count - 1; k >= 0; k--) if (to[order[k]] >= 0) water[to[order[k]]] += water[order[k]];
            for (int k = 0; k < count; k++)
            {
                int n = order[k], m = to[n];
                if (m < 0 || height[m] >= height[n]) continue;
                float f = soft[n] * strong * Exact.Sqrt(water[n]);
                height[n] = (height[n] + f * height[m]) / (1 + f);
            }
            for (int n = 0; n < count; n++)
            {
                int c = n % wide, r = n / wide;
                round[n] = height[n] <= 0 || c == 0 || r == 0 || c == wide - 1 || r == high - 1 ? height[n] : height[n] + 0.05f * (height[n - 1] + height[n + 1] + height[n - wide] + height[n + wide] - 4 * height[n]);
            }
            Array.Copy(round, height, count);
        }
    }

    /// <summary>
    /// Creeks in the flats: from every open place the easiest way to the water, crooked because the ground is. Returns how many points drain through each one.
    /// </summary>
    public static float[] Creeks(Grid g, Func<int, bool> open, Func<int, bool> sea, float[] rough)
    {
        int wide = g.Wide, high = g.High;
        var time = new float[g.Count];
        var to = new int[g.Count];
        var order = new List<int>();
        var pile = new Pile(65536);
        Array.Fill(time, float.MaxValue);
        Array.Fill(to, -1);
        for (int n = 0; n < g.Count; n++)
        {
            int c = n % wide, r = n / wide;
            if (!sea(n) || c == 0 || r == 0 || c == wide - 1 || r == high - 1) continue;
            time[n] = 0;
            if (open(n - 1) || open(n + 1) || open(n - wide) || open(n + wide)) pile.Add(0, n);
        }
        while (pile.Count > 0)
        {
            (float now, int n) = pile.Take();
            if (now > time[n]) continue;
            if (to[n] >= 0) order.Add(n);
            int c = n % wide, r = n / wide;
            for (int d = 0; d < 9; d++)
            {
                int rr = r + d / 3 - 1, cc = c + d % 3 - 1, m = rr * wide + cc;
                if (d == 4 || rr <= 0 || cc <= 0 || rr >= high - 1 || cc >= wide - 1 || !open(m)) continue;
                float next = now + (d % 2 == 0 ? 1.41421f : 1) * rough[m];
                if (next < time[m]) { (time[m], to[m]) = (next, n); pile.Add(next, m); }
            }
        }
        var water = new float[g.Count];
        foreach (int n in order) water[n] = 1;
        for (int k = order.Count - 1; k >= 0; k--) water[to[order[k]]] += water[order[k]];
        return water;
    }
}
