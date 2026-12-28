using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Matches in which everybody may raise a giant: when they come, what becomes of them, and who wins.</summary>
internal static class GiantCheck
{
    private sealed record Life(byte Player, bool Soviet, int Begun, int Done, int Fell, int Left, int Parts, int Deeds);

    private sealed record Played(Match Match, bool[] Soviet, List<Life> Lives, int Docks, int Broken, double Tick, double Worst);

    public static int Show(string map, int matches, BotLevel level, string teams, SeaSpeed sea, ulong from, bool off, bool story, bool full, ParallelOptions parallel)
    {
        var played = new Played[matches];
        Parallel.For(0, matches, parallel, n => played[n] = Play(from + (ulong)n));
        Life[] all = [.. played.SelectMany(p => p.Lives)];
        bool Won(Played p, Life l) => p.Match.Winner == p.Match.Setup.Players[l.Player].Side;
        Console.WriteLine($"{matches} matches {teams} on {map}, {level}, sea {sea}{(off ? ", without giants" : "")}: {played.Average(p => p.Match.World.Tick / 1200.0):F1} minutes, {played.Count(p => p.Match.Winner < 0)} without an end, tick {played.Average(p => p.Tick):F2} ms, worst {played.Max(p => p.Worst):F0} ms");
        Console.WriteLine($"  the Soviet Union wins {played.Count(p => p.Match.Winner >= 0 && p.Soviet[p.Match.Winner % p.Soviet.Length] && p.Soviet.Length == 2)} of {played.Count(p => p.Match.Winner >= 0)}");
        Console.WriteLine($"  docks {played.Sum(p => p.Docks)}, of them broken before the giant was done {played.Sum(p => p.Broken)}; giants {all.Length} in {played.Count(p => p.Lives.Count > 0)} matches");
        foreach (bool soviet in (bool[])[false, true])
        {
            var own = played.SelectMany(p => p.Lives.Where(l => l.Soviet == soviet && p.Match.Winner >= 0).Select(l => (p, l))).ToArray();
            if (own.Length == 0) continue;
            var alone = own.Where(o => o.p.Lives.Count == 1).ToArray();
            Console.WriteLine($"  {(soviet ? "Domna    " : "Longlight")} {own.Length}: owner wins {100 * own.Count(o => Won(o.p, o.l)) / own.Length}%, as the only one {alone.Count(o => Won(o.p, o.l))} of {alone.Length}; done at {own.Average(o => o.l.Done / 1200.0):F1} min, fell {own.Count(o => o.l.Fell > 0)}, lives {own.Average(o => ((o.l.Fell > 0 ? o.l.Fell : o.p.Match.World.Tick) - o.l.Done) / 1200.0):F1} min, lost parts {own.Average(o => o.l.Parts):F1}, destroyed for {own.Average(o => o.l.Deeds):F0}");
        }
        var first = played.Where(p => p.Lives.Count > 0 && p.Match.Winner >= 0).Select(p => (p, l: p.Lives.MinBy(l => l.Done)!)).ToArray();
        if (first.Length > 0) Console.WriteLine($"  who has the first or only one wins {first.Count(f => Won(f.p, f.l))} of {first.Length} ({100 * first.Count(f => Won(f.p, f.l)) / first.Length}%)");
        if (first.Length > 0 && !off)
        {
            // Who builds one is often ahead already. So the same matches again without giants: how often do the same players win those?
            var again = new int[first.Length];
            bool with = off;
            off = true;
            Parallel.For(0, first.Length, parallel, n => again[n] = Play(first[n].p.Match.Setup.Seed).Match is var m && m.Winner == m.Setup.Players[first[n].l.Player].Side ? 1 : 0);
            off = with;
            Console.WriteLine($"  the same players win the same matches without giants: {again.Sum()} of {first.Length} ({100 * again.Sum() / first.Length}%)");
        }
        if (story) foreach (Played p in played) Console.WriteLine($"  seed {p.Match.Setup.Seed}: {p.Match.World.Tick / 1200.0:F0} min, side {p.Match.Winner} wins; {string.Join("; ", p.Lives.Select(l => $"{(l.Soviet ? "Domna" : "Longlight")} of {l.Player} {l.Done / 1200.0:F0}-{(l.Fell > 0 ? $"{l.Fell / 1200.0:F0}" : $"end {l.Left}%")} parts lost {l.Parts} did {l.Deeds}"))}");
        return 0;

        Played Play(ulong seed)
        {
            MatchSetup setup = MatchSetup.Teams(seed, map, teams, level) with { Sea = sea, Giants = !off };
            bool[] soviet = [.. setup.Players.Select((_, n) => (n + (int)(seed % 2)) % 2 == 1)];
            setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Army = soviet[n] ? Union.Soviet : Union.Nato })] };
            var match = new Match(setup);
            World world = match.World;
            world.KeepEvents = true;
            var lives = new List<Life>();
            var now = new Dictionary<int, int>();   // the id of a giant, and its place in lives
            var docks = new HashSet<int>();
            var giants = world.Types.All.Where(t => t.IsGiant).Select(t => t.Index).ToArray();
            int broken = 0;
            double total = 0, worst = 0;
            while (match.Winner < 0 && world.Tick < 45 * 1200)
            {
                long start = Stopwatch.GetTimestamp();
                match.Step();
                double time = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                (total, worst) = (total + time, Math.Max(worst, time));
                foreach (Event e in world.Events)
                    if (e.Kind == EventKind.GiantWakes) { now[world.IdOf(e.Unit)] = lives.Count; lives.Add(new Life(world.Player[e.Unit], world.TypeOf(e.Unit).Army == "soviet", 0, world.Tick, 0, 100, 0, 0)); }
                    else if (e.Kind == EventKind.GiantPart && now.TryGetValue(world.IdOf(e.Unit), out int a)) lives[a] = lives[a] with { Parts = lives[a].Parts + 1 };
                    else if (e.Kind == EventKind.GiantFalls && now.TryGetValue(world.IdOf(e.Unit), out int b)) lives[b] = lives[b] with { Fell = world.Tick };
                world.Events.Clear();
                foreach ((int id, int life) in now) if (world.SlotOf(id) is >= 0 and var slot) lives[life] = lives[life] with { Left = world.Health[slot] / world.TypeOf(slot).Health, Deeds = world.DeedsOf(slot) };
                // From the third minute on everybody has one, and they fight in the middle of the map. The time counts from there.
                if (full && world.Tick == 3 * 1200)
                {
                    int middle = world.Map.CellAt(world.Map.Wide * 1000, world.Map.High * 1000);
                    for (int p = 0; p < setup.Players.Length; p++) world.Add(match.Own(p, Role.Giant), (byte)p, middle + (p - setup.Players.Length / 2) * 24);
                    (total, worst) = (0, 0);
                }
                if (full && world.Tick == 7 * 1200) { Console.WriteLine($"  {world.Giants.Count} of {setup.Players.Length} giants still walk after four minutes: {total / (4 * 1200):F2} ms a tick, worst {worst:F0} ms"); break; }
                if (world.Tick % 20 != 0) continue;
                for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.TypeOf(i).Role == Role.GiantDock) docks.Add(world.IdOf(i));
                foreach (int dock in docks) if (world.SlotOf(dock) < 0 && !match.HasRaised(world.Player[dock & 0xFFFF])) { broken++; docks.Remove(dock); break; }
            }
            return new Played(match, soviet, lives, docks.Count + broken, broken, total / world.Tick, worst);
        }
    }
}
