using System.Collections.Concurrent;
using TidebreakWars.Rules;

/// <summary>Who wins with ships: what goes into them, what they destroy and where, at which water, who stops them, what the harbour brings and who loses it. For docs/sea-power.md.</summary>
internal static class SeaPower
{
    private sealed class Tally
    {
        public readonly long[] Harm = new long[6];          // what each mover has destroyed, in money
        public readonly long[] OnBuildings = new long[6];
        public readonly long[] OnCores = new long[6];
        public readonly long[] SeaByPhase = new long[4], SeaOnBuildings = new long[4];
        public readonly long[] SunkBy = new long[6];        // what its ships lost, by the mover that hit them
        public readonly HashSet<int> Fired = [], Ships = [];
        public long Spent, SpentAtSea;
        public int Shots, Sunk, Felled;                     // of its ships: volleys, ships that were sunk, buildings that they destroyed
        public int Yards, YardAt, YardLost;
        public readonly int[] YardsBy = new int[6];
        public long Idle, Afloat, Aground, SunkAground;                           // seconds of armed ships: doing nothing, and all
        public readonly Dictionary<string, (int Made, long Spent, long Harm)> Kinds = [];
    }

    private const int First = 9500; // just before the first high water of the slow sea

    /// <summary>The first high water that comes after the start: armed ships of both when it begins, seconds in which ships hit ships there, and buildings, and whether it came at all.</summary>
    private sealed class Moment { public bool Came; public int Ships, Most; public readonly HashSet<int> AtSea = [], OnBases = []; public int Felled; }

    private sealed record Row(int Winner, int Without, int Ticks, byte[] Side, Tally[] Of, int Battle, int Early, Moment High); // no match: hundreds of them would fill the memory

    public static int Show(string[] maps, SeaSpeed[] seas, int matches, BotLevel level, int minutes, ulong from, int threads, string teams, bool kinds, string? lift)
    {
        var watched = new ConcurrentDictionary<World, Tally[]>();
        var moments = new ConcurrentDictionary<World, Moment>();
        var battles = new ConcurrentDictionary<World, int>(); // when ships first hit ships
        World.Harmed = (world, by, victim, harm) =>
        {
            if (!watched.TryGetValue(world, out Tally[]? of)) return;
            UnitType hit = world.TypeOf(victim);
            Tally tally = of[world.Player[by]];
            int kind = (int)world.Kind[by];
            long worth = (long)hit.Cost * harm / Math.Max(1, hit.Health);  // in hundredths of money
            tally.Harm[kind] += worth;
            if (hit.IsBuilding) tally.OnBuildings[kind] += worth;
            if (hit.IsCore) tally.OnCores[kind] += worth;
            if (world.Kind[victim] == Mover.Ship) { of[world.Player[victim]].SunkBy[kind] += worth; if (world.Map.IsClosed(Mover.Ship, world.CellOf(victim), world.Tick)) of[world.Player[victim]].SunkAground += worth; }
            if (hit.Role == Role.Yard && world.Health[victim] <= harm) { of[world.Player[victim]].YardLost++; of[world.Player[victim]].YardsBy[kind]++; }
            if (world.Kind[victim] == Mover.Ship && world.Health[victim] <= harm) of[world.Player[victim]].Sunk++;
            if (kind != (int)Mover.Ship) return;
            if (moments.TryGetValue(world, out Moment? now))
            {
                if (world.Kind[victim] == Mover.Ship) now.AtSea.Add(world.Tick / 20);
                if (hit.IsBuilding && !hit.OnWater && !hit.OnVent) { now.OnBases.Add(world.Tick / 20); if (world.Health[victim] <= harm) now.Felled++; }
            }
            if (hit.IsBuilding && world.Health[victim] <= harm) tally.Felled++;
            if (world.Kind[victim] == Mover.Ship) battles.TryAdd(world, world.Tick);
            int phase = (int)world.Map.Clock.Phase(world.Tick);
            tally.SeaByPhase[phase] += worth;
            if (hit.IsBuilding) { tally.SeaOnBuildings[phase] += worth; tally.Fired.Add(world.IdOf(by)); }
            (int made, long spent, long all) = tally.Kinds.GetValueOrDefault(world.TypeOf(by).Id);
            tally.Kinds[world.TypeOf(by).Id] = (made, spent, all + worth);
        };
        if (lift is "noyard" or "none") Builder.Yardless = (_, _) => true;
        if (lift is "yard" or "all") Builder.Yardless = (match, player) => (Half(match.Setup.Seed) >> match.Setup.Players[player].Side & 1) != 0;
        if (lift == "notide") Builder.Tideless = (_, _) => true;
        if (lift == "nofleet") Builder.Adrift = (_, _) => true;
        if (lift == "none") Builder.Tideless = Builder.Adrift = (_, _) => true;
        if (lift is "fleet" or "all") Builder.Adrift = (match, player) => (Half(match.Setup.Seed) >> match.Setup.Players[player].Side & 1) != 0;
        if (lift is "tide" or "all") Builder.Tideless = (match, player) => (Half(match.Setup.Seed) >> match.Setup.Players[player].Side & 1) != 0;
        var jobs = (from map in maps from sea in seas from n in Enumerable.Range(0, matches) select (Map: map, Sea: sea, N: n)).ToArray();
        var rows = new Row[jobs.Length];
        Header();
        var left = Enumerable.Repeat(matches, jobs.Length / matches).ToArray();
        Parallel.For(0, jobs.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, j =>
        {
            rows[j] = Play(jobs[j].Map, jobs[j].Sea, from + (ulong)jobs[j].N);
            int row = j / matches;
            if (Interlocked.Decrement(ref left[row]) == 0) lock (rows) Line(jobs[j].Map, jobs[j].Sea.ToString(), rows[(row * matches)..((row + 1) * matches)]);
        });
        World.Harmed = null;
        if (lift is "half" or "tide" or "fleet" or "yard" or "all") Console.WriteLine($"those {(lift == "all" ? "with all of the new" : lift == "fleet" ? "whose ships are not sent back and forth" : lift == "tide" ? "that sail with the tide" : lift == "yard" ? "with an early yard on small coasts" : "whose guns reach further at high water")} won {rows.Count(r => r.Winner >= 0 && (r.Without >> r.Winner & 1) == 0)} of {rows.Count(r => r.Winner >= 0)}");
        if (jobs.Length > matches)
        {
            foreach (SeaSpeed sea in seas) if (maps.Length > 1) Line("all", sea.ToString(), [.. rows.Where((_, j) => jobs[j].Sea == sea)]);
            Line("all", "all", rows);
        }
        if (kinds) Console.WriteLine($"    yards lost to land, air, sea, guns: {string.Join(", ", new[] { new[] { Mover.Land, Mover.Hover, Mover.Foot }, [Mover.Air], [Mover.Ship], [Mover.Fixed] }.Select(m => rows.SelectMany(r => r.Of).Sum(t => m.Sum(k => t.YardsBy[(int)k]))))}");
        if (kinds)
            foreach (var kind in rows.SelectMany(r => r.Of).SelectMany(t => t.Kinds).GroupBy(k => k.Key).OrderByDescending(g => g.Sum(k => k.Value.Spent)))
                Console.WriteLine($"    {kind.Key,-16} made {kind.Sum(k => k.Value.Made),5}, for {kind.Sum(k => k.Value.Spent) / 1000,6}k, destroyed {kind.Sum(k => k.Value.Harm) / 100.0 / Math.Max(1, kind.Sum(k => k.Value.Spent)) * 100,4:F0}% of its price");
        return 0;

        void Header()
        {
            Console.WriteLine($"{matches} matches {teams} each, {level}{(lift == null ? "" : $", lift: {lift}")}. Money: thousands for each player. Won by the fleet: ships did at least half of the harm to what the losers lost that makes something");
            Console.WriteLine($"{"",-18}{"sea",-10}{"over",5}{"min",5} | {"ships %",7}{"returns",8}{"harm %",7}{"on homes %",11}{"fired home",11}{"fleet won",10}{"idle %",7} | {"yard",5}{"at",5}{"lost",5} | sunk by land, air, sea, guns | harm of ships at ebb, rising, flood, falling | won with more ships | aground % of time, of losses");
        }

        void Line(string map, string sea, Row[] of)
        {
            Tally[] all = [.. of.SelectMany(r => r.Of)];
            double Part(long some, long whole) => 100.0 * some / Math.Max(1, whole);
            Row[] over = [.. of.Where(r => r.Winner >= 0)];
            int byFleet = over.Count(r => r.Of.Where((_, p) => r.Side[p] == r.Winner).ToArray() is var won && won.Sum(t => t.OnCores[(int)Mover.Ship]) * 2 >= won.Sum(t => t.OnCores.Sum()) && won.Sum(t => t.OnCores.Sum()) > 0);
            int sea2 = over.Count(r => MoreShips(r) >= 0), more = over.Count(r => MoreShips(r) == r.Winner);
            int[] yards = [.. all.Where(t => t.YardAt > 0).Select(t => t.YardAt).Order()];
            long sunk = all.Sum(t => t.SunkBy.Sum()), harm = all.Sum(t => t.SeaByPhase.Sum());
            Console.WriteLine($"{map,-18}{sea,-10}{over.Length + "/" + of.Length,5}{of.Average(r => r.Ticks / 1200.0),5:F0} | {Part(all.Sum(t => t.SpentAtSea), all.Sum(t => t.Spent)),7:F0}{all.Sum(t => t.Harm[(int)Mover.Ship]) / 100.0 / Math.Max(1, all.Sum(t => t.SpentAtSea)) * 100,7:F0}%{Part(all.Sum(t => t.Harm[(int)Mover.Ship]), all.Sum(t => t.Harm.Sum())),7:F0}{Part(all.Sum(t => t.OnBuildings[(int)Mover.Ship]), all.Sum(t => t.OnBuildings.Sum())),11:F0}{all.Sum(t => t.Fired.Count) + "/" + all.Sum(t => t.Ships.Count),11}{byFleet + "/" + over.Length,10}{Part(all.Sum(t => t.Idle), all.Sum(t => t.Afloat)),7:F0} | {Part(yards.Length, all.Length),4:F0}%{(yards.Length > 0 ? yards[yards.Length / 2] / 1200.0 : 0),5:F0}{all.Sum(t => t.YardLost),5} | "
                + $"{Part(all.Sum(t => t.SunkBy[(int)Mover.Land] + t.SunkBy[(int)Mover.Hover] + t.SunkBy[(int)Mover.Foot]), sunk),4:F0}{Part(all.Sum(t => t.SunkBy[(int)Mover.Air]), sunk),4:F0}{Part(all.Sum(t => t.SunkBy[(int)Mover.Ship]), sunk),4:F0}{Part(all.Sum(t => t.SunkBy[(int)Mover.Fixed]), sunk),4:F0} | {string.Join(" ", Enumerable.Range(0, 4).Select(f => $"{Part(all.Sum(t => t.SeaByPhase[f]), harm),3:F0}"))} | {more} of {sea2} | {Part(all.Sum(t => t.Aground), all.Sum(t => t.Afloat)):F0} {Part(all.Sum(t => t.SunkAground), sunk):F0}");
            int[] fought = [.. of.Select(r => r.Battle == 0 ? int.MaxValue : r.Battle).Order()];
            int half = fought[fought.Length / 2];
            Console.WriteLine($"{"",28}for each match: {all.Sum(t => t.Ships.Count) / (double)of.Length:F1} armed ships, {all.Sum(t => t.Shots) / (double)of.Length:F0} volleys of ships, {all.Sum(t => t.Sunk) / (double)of.Length:F1} ships sunk ({of.Average(r => r.Early):F1} before {First / 1200.0:F1} min, in {of.Count(r => r.Early > 0)} matches), {all.Sum(t => t.Felled) / (double)of.Length:F1} buildings felled by ships. First battle at sea: {(half == int.MaxValue ? "none in half of them" : $"{half / 1200.0:F1} min")}, none in {of.Count(r => r.Battle == 0)}");
            Row[] came = [.. of.Where(r => r.High.Came)];
            if (came.Length > 0) Console.WriteLine($"{"",28}first high water after the start, in {came.Length} of {of.Length}: {came.Average(r => r.High.Ships / (double)r.Of.Length):F1} armed ships for each player, the stronger one {came.Average(r => r.High.Most):F1}. A battle at sea (5 s of hits or more) in {Part(came.Count(r => r.High.AtSea.Count >= 5), came.Length):F0}%, a base under fire from ships in {Part(came.Count(r => r.High.OnBases.Count >= 5), came.Length):F0}%, one of both in {Part(came.Count(r => r.High.AtSea.Count >= 5 || r.High.OnBases.Count >= 5), came.Length):F0}%, {came.Average(r => r.High.OnBases.Count):F0} s of fire and {came.Average(r => r.High.Felled):F1} buildings felled");
        }

        static int MoreShips(Row r)
        {
            long[] each = new long[8];
            for (int p = 0; p < r.Of.Length; p++) each[r.Side[p]] += r.Of[p].SpentAtSea;
            long most = each.Max();
            return most > 0 && each.Count(e => e * 3 > most * 2) == 1 ? Array.IndexOf(each, most) : -1;
        }

        // One side of each match does without, in turn, whatever its union is.
        static int Half(ulong seed) => seed / 2 % 2 == 0 ? 1 : 2;

        Row Play(string map, SeaSpeed sea, ulong seed)
        {
            MatchSetup plain = UsualSeats.InTurn(MatchSetup.Teams(seed, map, teams, level), seed / 4); // the start places of the game
            Country[] nato = [.. Country.All.Where(c => c.Union == Union.Nato)], soviet = [.. Country.All.Where(c => c.Union == Union.Soviet)];
            PlayerSetup Dressed(PlayerSetup p, int at)
            {
                Country[] own = (at + (int)(seed % 2)) % 2 == 0 ? nato : soviet;
                Country one = own[(int)((seed / 2 + (ulong)at) % (ulong)own.Length)];
                return p with { Country = one.Id, Bonus = one.Bonus };
            }
            var match = new Match(UsualMatch.Of(plain) with { Sea = sea, SeaFrom = UsualMatch.BeginsAt(sea, plain), Players = [.. plain.Players.Select(Dressed)] });
            World world = match.World;
            world.Unlifted = lift switch { "none" => ~0, "half" or "all" => Half(seed), _ => 0 };
            var of = new Tally[match.Players.Length];
            for (int p = 0; p < of.Length; p++) of[p] = new();
            watched[world] = of;
            world.KeepEvents = true;
            var known = new HashSet<int>();
            int early = 0;
            var high = new Moment();
            bool low = false;
            while (match.Winner < 0 && world.Tick < minutes * 1200)
            {
                match.Step();
                foreach (Event happened in world.Events) if (happened.Kind is EventKind.Shot or EventKind.Miss && happened.Unit >= 0 && world.Kind[happened.Unit] == Mover.Ship) of[world.Player[happened.Unit]].Shots++;
                world.Events.Clear();
                low |= world.Map.Clock.Phase(world.Tick) == TidePhase.Ebb;
                if (low && !high.Came && world.IsHighWater)
                {
                    high.Came = true;
                    int[] each = [.. Enumerable.Range(0, of.Length).Select(p => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == p && world.Kind[i] == Mover.Ship && world.TypeOf(i).Damage > 0))];
                    (high.Ships, high.Most) = (each.Sum(), each.Max());
                    moments[world] = high;
                }
                else if (high.Came && !world.IsHighWater) moments.TryRemove(world, out _);
                if (world.Tick == First) early = of.Sum(t => t.Sunk);
                if (world.Tick % 20 != 0) continue;
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || world.IsCopy(i)) continue;
                    UnitType type = world.TypeOf(i);
                    Tally tally = of[world.Player[i]];
                    int id = world.IdOf(i);
                    bool ship = world.Kind[i] == Mover.Ship && type.Tab == Tab.Ships;
                    if (ship && type.Damage > 0) { tally.Afloat++; if (world.Map.IsClosed(Mover.Ship, world.CellOf(i), world.Tick)) tally.Aground++; if (world.Order[i] == OrderKind.None && world.Aim[i] < 0) tally.Idle++; }
                    if (!known.Add(id)) continue;
                    if (type.Role == Role.Yard) { tally.Yards++; if (tally.YardAt == 0) tally.YardAt = world.Tick; }
                    if (type.IsBuilding) continue;
                    tally.Spent += type.Cost;
                    if (!ship) continue;
                    tally.SpentAtSea += type.Cost;
                    if (type.Damage > 0) tally.Ships.Add(id);
                    (int made, long spent, long harm) = tally.Kinds.GetValueOrDefault(type.Id);
                    tally.Kinds[type.Id] = (made + 1, spent + type.Cost, harm);
                }
            }
            watched.TryRemove(world, out _);
            battles.TryRemove(world, out int battle);
            moments.TryRemove(world, out _);
            return new Row(match.Winner, lift is "half" or "tide" or "fleet" or "yard" or "all" ? Half(seed) : world.Unlifted, world.Tick, [.. match.Setup.Players.Select(p => (byte)p.Side)], of, battle, early, high);
        }
    }
}
