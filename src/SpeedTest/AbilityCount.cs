using System.Collections.Concurrent;
using TidebreakWars.Rules;

/// <summary>
/// What becomes of the special abilities in whole matches of computers. docs/abilities.md.
/// count: how often each is used by those who have it. half: in the same matches every second unit of a type may not use its ability, by the dice,
/// so the two halves meet the same enemies in the same weather, and the difference between them is the ability.
/// </summary>
internal static class AbilityCount
{
    private sealed class Half { public int Units, Lost, Users, Uses; public long Seconds, Fighting, Destroyed, Paid, LostWorth; }
    private sealed class One { public bool Barred; public int Uses, Fighting, Type, Player; public long Destroyed; public bool Held; }

    public static int Show(string[] maps, int matches, BotLevel level, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        bool half = args.Contains("half");
        int minutes = int.Parse(Said("minutes") ?? "35");
        ulong from = ulong.Parse(Said("from") ?? "1");
        string[]? only = Said("only")?.Split(',');
        Catalogue types = Catalogue.Standard;
        var halves = new Half[types.Count, 2];
        for (int t = 0; t < types.Count; t++) (halves[t, 0], halves[t, 1]) = (new(), new());
        int[] had = new int[types.Count], used = new int[types.Count];
        var live = new ConcurrentDictionary<World, Dictionary<int, One>>();
        World.Harmed = (world, by, victim, harm) =>
        {
            if (world.IsYoung(victim) || !live.TryGetValue(world, out var all)) return;
            if (world.MotherOf(by) is >= 0 and var mother) by = mother;
            if (all.TryGetValue(world.IdOf(by), out One? one)) one.Destroyed += (long)world.TypeOf(victim).Cost * harm / (world.TypeOf(victim).Health * 100);
        };
        int[] won = new int[2];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") }, n =>
        {
            ulong seed = from + (ulong)n;
            string map = maps[n / 2 % maps.Length];
            string[] names = Armies.Draw(seed, [1, 1]);
            MatchSetup setup = Usual.Of(MatchSetup.Teams(seed, map, "1v1", level));
            var match = new Match(setup with { Players = [.. setup.Players.Select((p, k) => p with { Country = names[k], Bonus = Country.All.First(c => c.Id == names[k]).Bonus })] });
            World w = match.World;
            w.KeepEvents = true;
            var all = live[w] = [];
            while (match.Winner < 0 && w.Tick < minutes * 1200)
            {
                match.Step();
                foreach (Event e in w.Events)
                {
                    if (e.Kind == EventKind.Used && all.TryGetValue(w.IdOf(e.Unit), out One? user)) user.Uses++;
                    if (e.Kind is EventKind.Destroyed or EventKind.Drowned && !w.IsCopy(e.Unit) && w.TypeOf(e.Unit).Ability.Use != AbilityUse.None) lock (halves) { Half h = halves[w.Type[e.Unit], half && Barred(w.IdOf(e.Unit)) ? 1 : 0]; h.Lost++; h.LostWorth += w.TypeOf(e.Unit).Cost; }
                }
                w.Events.Clear();
                for (int i = 0; i < w.Count; i++)
                {
                    if (!w.Alive[i] || w.TypeOf(i).Ability.Use == AbilityUse.None || w.IsCopy(i) || w.IsYoung(i)) continue;
                    int id = w.IdOf(i);
                    if (!all.TryGetValue(id, out One? one)) all[id] = one = new One { Type = w.Type[i], Player = w.Player[i], Barred = half && Barred(id) && (only == null || only.Contains(w.TypeOf(i).Ability.Id) || only.Contains(w.TypeOf(i).Id)) };
                    if (one.Barred) w.AbilityReady[i] = int.MaxValue / 2;
                    if (w.Locked[i] && !one.Held) one.Uses++;
                    one.Held = w.Locked[i];
                    if (w.Tick % 20 != 0) continue;
                    Interlocked.Increment(ref halves[w.Type[i], one.Barred ? 1 : 0].Seconds);
                    if (w.Aim[i] >= 0) one.Fighting++;
                }
            }
            live.TryRemove(w, out _);
            lock (halves)
            {
                if (match.Winner >= 0) won[Country.All.First(c => c.Id == names[match.Winner]).Union == Union.Nato ? 0 : 1]++;
                foreach (var side in all.Values.GroupBy(o => (o.Type, o.Player))) { had[side.Key.Type]++; if (side.Any(o => o.Uses > 0)) used[side.Key.Type]++; }
                foreach (One one in all.Values)
                {
                    Half h = halves[one.Type, one.Barred ? 1 : 0];
                    h.Units++; h.Uses += one.Uses; if (one.Uses > 0) h.Users++;
                    h.Fighting += one.Fighting; h.Destroyed += one.Destroyed; h.Paid += types[one.Type].Cost;
                }
            }
        });
        World.Harmed = null;
        Console.WriteLine($"{matches} matches, {level}, {string.Join(" and ", maps)}, seeds from {from}; NATO won {won[0]}, the Soviet Union {won[1]}");
        Console.WriteLine(half ? "ability           unit               with/without: units     lost %      destroyed for 100 paid    for 100 lost" : "ability           unit              players  used it   units  users  uses each  uses in 10 min of fight");
        foreach (UnitType t in types.All.Where(t => t.Ability.Use != AbilityUse.None).OrderBy(t => t.Ability.Id).ThenBy(t => t.Id))
        {
            Half a = halves[t.Index, 0], b = halves[t.Index, 1];
            if (a.Units == 0) { Console.WriteLine($"{t.Ability.Id,-17} {t.Id,-17} never built"); continue; }
            if (half) Console.WriteLine($"{t.Ability.Id,-17} {t.Id,-17} {a.Units,6}/{b.Units,-6} {100.0 * a.Lost / a.Units,5:F0}/{100.0 * b.Lost / Math.Max(1, b.Units),-5:F0}  {100.0 * a.Destroyed / a.Paid,6:F0}/{100.0 * b.Destroyed / Math.Max(1, b.Paid),-6:F0} {100.0 * a.Destroyed / Math.Max(1, a.LostWorth),6:F0}/{100.0 * b.Destroyed / Math.Max(1, b.LostWorth),-6:F0} raw {a.Destroyed} {a.Paid} {b.Destroyed} {b.Paid}");
            else Console.WriteLine($"{t.Ability.Id,-17} {t.Id,-17} {had[t.Index],6} {100.0 * used[t.Index] / Math.Max(1, had[t.Index]),7:F0}% {a.Units,7} {100.0 * a.Users / a.Units,5:F0}% {(double)a.Uses / a.Units,8:F1} {600.0 * a.Uses / Math.Max(1, a.Fighting),10:F1}");
        }
        return 0;
    }

    /// <summary>A coin for each unit, the same in every run.</summary>
    private static bool Barred(int id) => ((uint)id * 2654435761u >> 17 & 1) == 1;
}
