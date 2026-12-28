using TidebreakWars.Rules;

/// <summary>
/// ferries [matches=60] [from=0] [threads=2] [map="Salt Coast"]: transports fetch squads and vehicles from anywhere on their land and put them ashore
/// somewhere else, with nobody in their way. It tells who was called and never came in, who was carried and never came out, and who stays where he was.
/// </summary>
internal static class Ferries
{
    private const int Second = Tide.TicksPerSecond, Trips = 12;

    public static int Run(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int from = int.Parse(Said("from") ?? "0"), matches = int.Parse(Said("matches") ?? "60"), wrong = 0, calls = 0, refused = 0, came = 0, asked = 0, landings = 0;
        // trace=TRIP together with from= and matches=1: where everybody is, every five seconds.
        int traced = int.Parse(Said("trace") ?? "-1");
        MapPlan[] maps = [.. MapFile.All.Where(m => !m.Practice && (Said("map") is not { } only || m.Title == only))];
        Parallel.For(from, from + matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "2") }, n =>
        {
            var dice = new Random(n);
            string map = maps[n % maps.Length].Title;
            var sea = (SeaSpeed)dice.Next(5);
            var world = new World((ulong)n + 1, 200, WorldSettings.WithBases, map: new Map(map, (ulong)n + 1, MatchMode.Bases, sea)) { KeepEvents = false };
            Map land = world.Map;
            string[] ships = ["drawbridge", "oxcart"], flyers = ["haversack", "humpback"], loads = ["riflemen", "conscripts", "sappers", "halberd", "mule"];
            for (int trip = 0; trip < Trips; trip++)
            {
                bool sails = dice.Next(4) > 0;
                int start = dice.Next(land.Plan.Starts.Length), home = land.Home(start, Mover.Land);
                int carrier = world.Add(world.Types.Find((sails ? ships : flyers)[dice.Next(2)]), 0, sails ? land.Harbour(start) : home);
                if (carrier < 0) continue;
                UnitType ship = world.TypeOf(carrier);
                int kind = world.Types.Find(loads[dice.Next(loads.Length)]), seats = World.SeatsFor(ship, world.Types[kind]);
                // Somewhere on the land of the base, up to 200 m away.
                int gather = Draw(c => land.Between(c, home) < 200_000L * 200_000 && land.CanPark(Mover.Land, c) && land.Region(Mover.Land, c) == land.Region(Mover.Land, home));
                if (gather < 0) { world.Remove(carrier); continue; }
                int[] crew = [.. Enumerable.Range(0, Math.Max(1, dice.Next(1, ship.Seats / seats + 1))).Select(k => world.Add(kind, 0, gather + 2 * k)).Where(i => i >= 0)];
                for (int t = 0; t < Second; t++) world.Step();
                string what = $"{n}, trip {trip}: {map}, {sea}, tick {world.Tick}: {crew.Length} {loads.FirstOrDefault(l => world.Types.Find(l) == kind)} at {gather % land.Width},{gather / land.Width} and {ship.Id} at {world.CellOf(carrier) % land.Width},{world.CellOf(carrier) / land.Width}";
                Interlocked.Increment(ref calls);
                Give(OrderKind.Enter, crew, target: carrier);
                for (int t = 0; t < 3; t++) world.Step();
                int going = crew.Count(i => world.Order[i] == OrderKind.Enter || world.IsAboard(i));
                if (going == 0) { Interlocked.Increment(ref refused); Clear(); continue; }
                Interlocked.Add(ref asked, crew.Length);
                for (int t = 0; t < 240 * Second && crew.Any(i => world.Alive[i] && (world.Order[i] == OrderKind.Enter || world.WasCalled(i)) && !world.IsAboard(i)); t++)
                {
                    if (trip == traced && t % (5 * Second) == 0) Console.WriteLine($"  {world.Tick} {world.MindOf(carrier)}\n        " + string.Join("\n        ", crew.Where(i => !world.IsAboard(i)).Take(3).Select(i => $"{world.MindOf(i)}")));
                    world.Step();
                }
                int inside = crew.Count(world.IsAboard);
                Interlocked.Add(ref came, inside);
                if (inside < crew.Length)
                {
                    int left = crew.First(i => !world.IsAboard(i));
                    Say($"only {inside} came in. {world.MindOf(left)}; the transport: {world.MindOf(carrier)}");
                }
                if (inside == 0) { Clear(); continue; }
                int[] away = [.. crew.Where(world.IsAboard)];
                int goal = Draw(c => land.Between(c, home) < 500_000L * 500_000 && (sails ? land.Region(Mover.Ship, c) == land.Region(Mover.Ship, world.CellOf(carrier)) && land.CanPark(Mover.Ship, c) : land.CanPark(Mover.Land, c)));
                if (goal < 0) { Clear(); continue; }
                Give(OrderKind.Move, [carrier], goal);
                for (int t = 0; t < 3; t++) world.Step();
                for (int t = 0; t < 240 * Second && world.Order[carrier] != OrderKind.None; t++) world.Step();
                if (!world.Alive[carrier]) { Say("the transport was lost on its way"); Clear(); continue; }
                bool finds = world.FindsWayOut(carrier);
                Give(OrderKind.Leave, [carrier]);
                for (int t = 0; t < 3; t++) world.Step();
                for (int t = 0; t < 120 * Second && world.LetsOut(carrier); t++) world.Step();
                if (!finds) { Clear(); continue; }
                Interlocked.Increment(ref landings);
                int still = away.Count(world.IsAboard);
                if (still > 0) Say($"{still} of {away.Length} stay inside at {world.CellOf(carrier) % land.Width},{world.CellOf(carrier) / land.Width}, though the screen says that there is a way out");
                for (int t = 0; t < 5 * Second; t++) world.Step();
                foreach (int i in away) if (world.Alive[i] && !world.IsAboard(i) && !land.CanPark(world.Kind[i], world.CellOf(i)) && !world.IsMoving(i)) { Say($"he was put out where nobody can stand: {world.MindOf(i)}"); break; }
                Clear();

                void Say(string so) { Interlocked.Increment(ref wrong); Console.WriteLine($"{what}: {so}"); }
                void Clear() { foreach (int i in crew.Append(carrier)) if (world.Alive[i]) world.Remove(i); for (int t = 0; t < 3; t++) world.Step(); }
            }

            int Draw(Func<int, bool> fits) { for (int t = 0; t < 4000; t++) if (dice.Next(land.Cells) is var c && land.InGrid(c) && land.Has(c) && fits(c)) return c; return -1; }
            void Give(OrderKind kind, int[] units, int cell = -1, int target = -1) => world.Give(new Command(0, kind, cell, target < 0 ? -1 : world.IdOf(target), [.. units.Where(i => world.Alive[i]).Select(world.IdOf)]));
        });
        Console.WriteLine($"{calls} calls, {refused} refused because no shore fits both; {came} of {asked} came in; {landings} landings; {wrong} faults");
        return wrong;
    }
}
