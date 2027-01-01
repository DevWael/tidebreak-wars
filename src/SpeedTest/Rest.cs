using TidebreakWars.Rules;

/// <summary>
/// How the ships and the armies of computers stand while they wait, in whole matches: rest [map=Storm Coast] [plays=4] [minutes=20] [from=1] [without=HABIT] [say].
/// Every two seconds it looks at each one that got no further than 5 m in ten seconds, though it may turn and push. Ships that are aground do not count. say: names the worst moments. docs/drills.md
/// </summary>
internal static class Rest
{
    private const int Second = Tide.TicksPerSecond;

    private sealed class Sum
    {
        public long Afloat, Aground, Looks, Inside, Tight, Berth, Beside, Askew;
        public double Air;
        public readonly Dictionary<string, int> Why = [], What = [], Cross = [];
        public void Add(Sum o) { Afloat += o.Afloat; Aground += o.Aground; Looks += o.Looks; Inside += o.Inside; Tight += o.Tight; Berth += o.Berth; Beside += o.Beside; Askew += o.Askew; Air += o.Air; foreach ((string k, int v) in o.Why) Why[k] = Why.GetValueOrDefault(k) + v; foreach ((string k, int v) in o.What) What[k] = What.GetValueOrDefault(k) + v; foreach ((string k, int v) in o.Cross) Cross[k] = Cross.GetValueOrDefault(k) + v; }
        public override string ToString() => $"{Looks,7} looks: {100.0 * Inside / Math.Max(1, Looks),5:F1} % in another, {100.0 * Tight / Math.Max(1, Looks),5:F1} % closer than 1.5 m, {Air / Math.Max(1, Looks),5:F1} m of air (at most 20), {100.0 * Berth / Math.Max(1, Looks),3:F0} % with a berth, {100.0 * Askew / Math.Max(1, Beside),3:F0} % of those with a neighbour within 12 m have the bow another way\n        all: {string.Join(", ", What.OrderByDescending(w => w.Value).Take(8).Select(w => $"{w.Key} {w.Value}"))}\n        bows: {string.Join(", ", Cross.OrderByDescending(w => w.Value).Take(10).Select(w => $"{w.Key} {w.Value}"))}\n        in another: {string.Join(", ", Why.OrderByDescending(w => w.Value).Take(8).Select(w => $"{w.Key} {w.Value}"))}";
    }

    public static int Show(string map, string[] args, Wit without)
    {
        string Word(string name, string other) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? other;
        int plays = int.Parse(Word("plays", "4")), minutes = int.Parse(Word("minutes", "20")), from = int.Parse(Word("from", "1"));
        var all = new (Sum Ships, Sum Cars, Sum Dock)[plays];
        Parallel.For(0, plays, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => all[n] = One(map, (ulong)(from + n), minutes, without, args.Contains("say")));
        Sum ships = new(), cars = new(), docks = new();
        foreach ((Sum s, Sum c, Sum d) in all) { ships.Add(s); cars.Add(c); docks.Add(d); }
        Console.WriteLine($"{map}, {plays} matches of Hard against Hard, up to minute {minutes}\n  ships    {ships}\n  {100.0 * ships.Aground / Math.Max(1, ships.Aground + ships.Afloat):F2} % of all ships are aground\n  within 80 m of the dock {docks}\n  vehicles {cars}");
        return 0;
    }

    private static string Name(World world, int i) => $"{world.Order[i]}{(world.BerthAt(i) is >= 0 and var at ? world.Map.Between(at, world.CellOf(i)) < 9_000_000L ? " at its berth" : " away from its berth" : " no berth")}{(world.TypeOf(i).Dives > 0 ? " dives" : "")}{(world.TypeOf(i).Seats > 0 ? " ferry" : "")}" + (world.Aim[i] >= 0 ? " aims" : "");

    private static (Sum, Sum, Sum) One(string map, ulong seed, int minutes, Wit without, bool say)
    {
        var match = new Match(MatchSetup.Teams(seed, map, "1v1", BotLevel.Hard));
        World world = match.World;
        for (int p = 0; p < world.Wits.Length; p++) world.Wits[p] &= ~without;
        Sum ships = new(), cars = new(), docks = new();
        var last = new Dictionary<int, (int X, int Y, int Since)>();
        while (match.Winner < 0 && world.Tick < minutes * 60 * Second)
        {
            match.Step();
            world.Events.Clear();
            if (world.Tick % (2 * Second) != 0) continue;
            var rest = new List<int>();
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.Kind[i] is not (Mover.Ship or Mover.Land or Mover.Hover)) continue;
                int id = world.IdOf(i);
                if (world.Kind[i] == Mover.Ship) { if (world.Map.IsClosed(Mover.Ship, world.CellOf(i), world.Tick)) ships.Aground++; else ships.Afloat++; }
                if (!last.TryGetValue(id, out var was) || Math.Abs(was.X - world.X[i]) + Math.Abs(was.Y - world.Y[i]) > 5000) { last[id] = (world.X[i], world.Y[i], world.Tick); continue; }
                if (world.Tick - was.Since >= 10 * Second && !(world.Kind[i] == Mover.Ship && world.Map.IsClosed(Mover.Ship, world.CellOf(i), world.Tick))) rest.Add(i);
            }
            foreach (int i in rest)
            {
                bool ship = world.Kind[i] == Mover.Ship;
                double air = 20;
                int by = -1;
                foreach (int o in rest) if (o != i && world.Team[o] == world.Team[i] && world.Kind[o] == Mover.Ship == ship && Math.Abs(world.X[o] - world.X[i]) + Math.Abs(world.Y[o] - world.Y[i]) < 60_000 && ParkDrill.Gap(world, i, o) / 1000 is var gap && gap < air) (air, by) = (gap, o);
                bool home = ship && Enumerable.Range(0, world.Count).Any(o => world.Alive[o] && world.Player[o] == world.Player[i] && world.Kind[o] == Mover.Fixed && world.TypeOf(o).OnWater && Math.Abs(world.X[o] - world.X[i]) + Math.Abs(world.Y[o] - world.Y[i]) < 80_000);
                foreach (Sum sum in home ? (Sum[])[ships, docks] : [ship ? ships : cars])
                {
                    sum.Looks++;
                    sum.Air += Math.Max(0, air);
                    if (world.BerthAt(i) >= 0) sum.Berth++;
                    if (air < 1.5) sum.Tight++;
                    bool askew = by >= 0 && Math.Abs((long)world.FaceX[i] * world.FaceX[by] + (long)world.FaceY[i] * world.FaceY[by]) < 906_000; // 25 degrees
                    if (air < 12) { sum.Beside++; if (askew) { sum.Askew++; string k = $"{Name(world, i)} / {Name(world, by)}"; sum.Cross[k] = sum.Cross.GetValueOrDefault(k) + 1; } }
                    string why = Name(world, i);
                    sum.What[why] = sum.What.GetValueOrDefault(why) + 1;
                    if (air >= -0.3) continue;
                    sum.Inside++;
                    sum.Why[why] = sum.Why.GetValueOrDefault(why) + 1;
                    if (say && ship && sum == ships && world.Tick % (30 * Second) == 0) lock (typeof(Rest)) Console.WriteLine($"seed {seed} {world.Tick / 1200.0:F1} min player {world.Player[i]} {world.TypeOf(i).Id} {why}, {-air:F1} m in {world.TypeOf(by).Id} ({world.Order[by]}), quiet {(world.Tick - last[world.IdOf(i)].Since) / Second} s at {world.X[i] / 1000},{world.Y[i] / 1000}");
                }
            }
        }
        return (ships, cars, docks);
    }
}
