using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>
/// Makes the plan of a film out of what the scout has seen: which moments, and the name of the battle. The same tape gives the same
/// film: whole numbers, a fixed order, and no chance.
/// </summary>
public static class Editor
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>So near to each other in time two moments are one.</summary>
    private const int Apart = 20 * Second;

    /// <summary>How many scenes a match of this length can fill, the opening and the end included.</summary>
    public static int Room(int ticks) => (ticks / Second) switch { < 45 => 2, < 100 => 3, < 180 => 4, < 330 => 5, < 540 => 6, < 900 => 7, _ => 8 };

    public static Script Cut(Scout seen)
    {
        Scene[] all = Candidates(seen);
        Scene end = End(seen), opening = Opening(seen, all);
        var chosen = new List<Scene>();
        int room = Room(seen.Ticks) - 2;
        while (chosen.Count < room)
        {
            Scene? best = null;
            long most = 0;
            foreach (Scene one in all)
            {
                if (one.Tick < opening.Tick + Apart || end.Tick - one.Tick < Apart || chosen.Any(c => Math.Abs(c.Tick - one.Tick) < Apart)) continue;
                long worth = Rate(one, chosen, seen.Ticks);
                if (worth > most) (best, most) = (one, worth);
            }
            if (best == null) break;
            chosen.Add(best);
        }
        chosen.Sort((a, b) => a.Tick.CompareTo(b.Tick));
        Scene[] scenes = [opening, .. chosen, end];
        // The great moment is in the second half, or the film would be over before it ends.
        int climax = scenes.Length - 1;
        long top = end.Worth * 5 / 4;
        for (int n = 1; n < scenes.Length - 1; n++)
        {
            long worth = scenes[n].Worth * (n * 2 >= scenes.Length - 1 ? 4 : 2) / 3;
            if (worth > top) (climax, top) = (n, worth);
        }
        return new Script(scenes, NameOf(seen, scenes), seen.Ticks, seen.Winner) { Climax = climax };
    }

    /// <summary>What a moment is worth beside those that are chosen already: another kind, another place and another part of the match are worth more.</summary>
    private static long Rate(Scene one, List<Scene> chosen, int ticks)
    {
        long worth = Root(one.Worth) * 10;
        foreach (Scene other in chosen)
        {
            if (other.Kind == one.Kind) worth = worth * (one.Kind == SceneKind.Clash ? 80 : one.Kind == SceneKind.Strike ? 62 : one.Kind is SceneKind.BaseFalls or SceneKind.GiantFalls ? 70 : 45) / 100;
            long x = (one.X - other.X) / 1000, y = (one.Y - other.Y) / 1000;
            if (x * x + y * y < 90 * 90) worth = worth * 85 / 100;
        }
        const int parts = 5;
        if (!chosen.Any(c => c.Tick / (ticks / parts + 1) == one.Tick / (ticks / parts + 1))) worth = worth * 130 / 100;
        return one.Turn ? worth * 125 / 100 : worth;
    }

    internal static long Root(long number)
    {
        long root = (long)Math.Sqrt(number);
        while (root * root > number) root--;
        while ((root + 1) * (root + 1) <= number) root++;
        return root;
    }

    private static Scene[] Candidates(Scout seen)
    {
        List<Scene> all = [.. Clashes(seen), .. Heroes(seen)];
        foreach (Scene one in seen.Found)
        {
            Scene scene = one;
            if (one.Kind == SceneKind.Strike)
            {
                // What it has destroyed. One that hit nothing is still worth a look, but not much.
                long hit = seen.Losses.Where(l => l.Tick >= one.Tick - 5 && l.Tick <= one.Tick + 12 * Second && Near(l.X, l.Y, one.X, one.Y, 110)).Sum(l => (long)l.Value);
                scene = one with { Worth = hit == 0 ? 2000 : one.Worth + 2 * hit };
            }
            else if (one.Kind == SceneKind.GiantFalls)
                // And what it has buried.
                scene = one with { Worth = one.Worth + 2 * seen.Losses.Where(l => l.Tick >= one.Tick - 1 && l.Tick <= one.Tick + 5 && Near(l.X, l.Y, one.X, one.Y, 60)).Sum(l => (long)l.Value) };
            else if (one.Kind is SceneKind.FirstFight or SceneKind.Landing or SceneKind.Bridge)
                scene = one with { Worth = one.Worth + seen.Losses.Where(l => l.Tick >= one.Tick && l.Tick <= one.Tick + 10 * Second && Near(l.X, l.Y, one.X, one.Y, 90)).Sum(l => (long)l.Value) };
            all.Add(scene);
        }
        int turn = TurnOf(seen);
        if (turn >= 0) for (int n = 0; n < all.Count; n++) if (Math.Abs(all[n].Tick - turn) < 45 * Second && all[n].Kind is SceneKind.Clash or SceneKind.BaseFalls or SceneKind.Strike) all[n] = all[n] with { Turn = true };
        return [.. all.Where(s => s.Tick <= seen.Ticks).OrderBy(s => s.Tick).ThenBy(s => s.Kind).ThenBy(s => s.X).ThenBy(s => s.Y)];
    }

    private static bool Near(int x, int y, int otherX, int otherY, int metres)
    {
        long dx = (x - otherX) / 1000, dy = (y - otherY) / 1000;
        return dx * dx + dy * dy < (long)metres * metres;
    }

    /// <summary>Where much was lost in a short time and a small place. Each loss looks at those around it, and the best ones stay.</summary>
    private static List<Scene> Clashes(Scout seen)
    {
        const int before = 6 * Second, after = 5 * Second, wide = 70;
        List<Scout.Loss> losses = seen.Losses;
        var all = new List<(Scene Scene, long Worth)>();
        for (int n = 0, from = 0; n < losses.Count; n++)
        {
            Scout.Loss middle = losses[n];
            while (losses[from].Tick < middle.Tick - before) from++;
            long sum = 0, buildings = 0, sea = 0;
            int sides = 0, best = n, by = -1, fallen = 0;
            for (int k = from; k < losses.Count && losses[k].Tick <= middle.Tick + after; k++)
            {
                Scout.Loss one = losses[k];
                if (!Near(one.X, one.Y, middle.X, middle.Y, wide)) continue;
                sum += one.Value;
                sides |= 1 << one.Side;
                if (one.Building) { buildings += one.Value; fallen++; if (!losses[best].Building || one.Value > losses[best].Value) best = k; }
                if (one.Sea) sea += one.Value;
                if (one.By >= 0 && one.By != one.Side) by = one.By;
            }
            if (sea * 2 > sum) { if (sum >= 1200) all.Add((new Scene(SceneKind.Tide, middle.Tick, middle.X, middle.Y, sum * 3 / 2), sum)); continue; }
            Scout.Loss top = losses[best];
            // Both lose something: a fight, and not a hunt.
            long worth = (sides & (sides - 1)) != 0 ? sum * 5 / 4 : sum;
            // A base that falls apart is worth more than its price: one building after the other goes down.
            if (buildings * 3 > sum) worth = worth * (100 + 20 * Math.Min(5, fallen - 1)) / 100;
            if (buildings * 3 > sum) all.Add((new Scene(SceneKind.BaseFalls, top.Tick, top.X, top.Y, worth) { Unit = top.Id, Side = by }, worth));
            else all.Add((new Scene(SceneKind.Clash, middle.Tick, middle.X, middle.Y, worth) { Side = by }, worth));
        }
        // The best of each time and place. Not more than a film could ever choose from.
        var kept = new List<Scene>();
        foreach ((Scene scene, _) in all.OrderByDescending(c => c.Worth).ThenBy(c => c.Scene.Tick))
        {
            if (kept.Exists(k => Math.Abs(k.Tick - scene.Tick) < Apart / 2)) continue;
            kept.Add(scene);
            if (kept.Count == 60) break;
        }
        return kept;
    }

    /// <summary>One unit that beats at least three others within twenty seconds: for each such unit its best time.</summary>
    private static IEnumerable<Scene> Heroes(Scout seen)
    {
        foreach (var one in seen.Kills.GroupBy(k => k.Killer).Where(g => g.Count() >= 3).OrderBy(g => g.Key))
        {
            Scout.Kill[] kills = [.. one];
            (int count, long value, int last) best = default;
            for (int n = 0; n < kills.Length; n++)
            {
                int count = 0;
                long value = 0;
                for (int k = n; k >= 0 && kills[n].Tick - kills[k].Tick <= 20 * Second; k--) (count, value) = (count + 1, value + kills[k].Value);
                if (count > best.count || count == best.count && value > best.value) best = (count, value, n);
            }
            if (best.count < 3) continue;
            Scout.Kill at = kills[best.last];
            yield return new Scene(SceneKind.Hero, at.Tick, at.X, at.Y, best.value * 5 / 4 + 400 * best.count + 60 * kills.Length) { Unit = one.Key, Side = at.Side };
        }
    }

    /// <summary>The middle of the two minutes in which the strongest side changed for good, or -1.</summary>
    private static int TurnOf(Scout seen)
    {
        const int reach = 60;
        List<long[]> all = seen.Strength;
        int best = -1;
        long most = 120; // of 1000
        for (int n = reach; n < all.Count - reach; n += 5)
        {
            (int leader, long before) = Best(all[n - reach]);
            (int next, long after) = Best(all[n + reach]);
            if (leader == next) continue;
            long swing = before - ShareOf(all[n + reach], leader) + after - ShareOf(all[n - reach], next);
            if (swing > most) (best, most) = (n * Second, swing);
        }
        return best;

        static long ShareOf(long[] strength, int side) => strength[side] * 1000 / Math.Max(1, strength.Sum());
        static (int, long) Best(long[] strength) { int side = Array.IndexOf(strength, strength.Max()); return (side, ShareOf(strength, side)); }
    }

    /// <summary>Before the fighting, when there is something to see at home: some minutes in, but always before the first shot.</summary>
    private static Scene Opening(Scout seen, Scene[] all)
    {
        int fight = all.Length > 0 ? all.Min(s => s.Kind == SceneKind.Strike ? s.From.Tick : s.Tick) : seen.Ticks;
        int tick = Math.Clamp(Math.Min(Math.Min(fight - 25 * Second, 240 * Second), seen.Ticks / 5), Math.Min(3 * Second, seen.Ticks / 4), Math.Max(3 * Second, seen.Ticks / 4));
        return new Scene(SceneKind.Opening, tick, -1, -1, 0) { Side = 0 };
    }

    /// <summary>The last thing that fell, the largest of the last seconds, or simply the last moment.</summary>
    private static Scene End(Scout seen)
    {
        int last = Math.Max(0, seen.Ticks - 1);
        if (seen.IsleFell is { } isle && isle.Tick <= last) return isle with { Side = seen.Winner };
        // Whoever loses a giant at the very end has a picture for the end.
        if (seen.Found.FindLast(s => s.Kind == SceneKind.GiantFalls && s.Tick >= last - Apart) is { } giant) return giant with { Kind = SceneKind.End, Side = seen.Winner };
        Scout.Loss[] fell = [.. seen.Losses.Where(l => l.Tick >= seen.Ticks - (seen.Winner >= 0 ? 10 : 45) * Second)];
        if (seen.Winner >= 0 && fell.Any(l => l.Side != seen.Winner)) fell = [.. fell.Where(l => l.Side != seen.Winner)];
        if (fell.Length == 0) return new Scene(SceneKind.End, last, -1, -1, 1000) { Side = seen.Winner };
        // The very last building decides a match with bases, whatever it cost.
        Scout.Loss top = fell.Where(l => l.Building).Append(default).MaxBy(l => (l.Tick, l.Value));
        if (top.Value == 0) top = fell.MaxBy(l => (l.Value, l.Tick));
        long worth = 3000 + seen.Losses.Where(l => l.Tick >= top.Tick - 10 * Second && Near(l.X, l.Y, top.X, top.Y, 90)).Sum(l => (long)l.Value);
        return new Scene(SceneKind.End, top.Tick, top.X, top.Y, worth) { Unit = top.Id, Side = seen.Winner };
    }

    private static BattleName NameOf(Scout seen, Scene[] scenes)
    {
        MatchSetup setup = seen.Setup!;
        long lost = seen.Losses.Sum(l => (long)l.Value), sea = seen.Losses.Where(l => l.Sea).Sum(l => (long)l.Value);
        bool Has(SceneKind kind) => scenes.Any(s => s.Kind == kind);
        int minutes = seen.Ticks / Second / 60;
        if (setup.Isle) return BattleName.Isle;
        if (setup.Survival) return BattleName.LastStand;
        if (setup.Harbour) return BattleName.Harbour;
        if (Has(SceneKind.GiantFalls)) return BattleName.Giant;
        if (scenes.Any(s => s.Kind == SceneKind.Strike && Power.Of(Catalogue.Standard[s.Weapon]) is { Nuclear: true } && s.Worth > 9000)) return BattleName.Fire;
        if (lost > 0 && sea * 4 > lost && sea > 4000) return BattleName.Tide;
        if (lost == 0) return BattleName.Quiet;
        if (setup.Hour == DayChoice.Night) return BattleName.Night;
        if (setup.Hour == DayChoice.Dusk) return BattleName.Dusk;
        if (minutes < 4 && lost < 6000) return BattleName.Skirmish;
        if (scenes.Any(s => s.Turn)) return BattleName.Turn;
        if (seen.Units > 0 && seen.Ships * 2 > seen.Units) return BattleName.Fleet;
        if (minutes >= 45) return BattleName.Siege;
        if (minutes < 10 && seen.Winner >= 0) return BattleName.Storm;
        if (Has(SceneKind.Strike)) return BattleName.Fire;
        return setup.Players.Length > 4 && setup.Players.Select(p => p.Side).Distinct().Count() == 2 ? BattleName.Alliance : BattleName.Battle;
    }
}
