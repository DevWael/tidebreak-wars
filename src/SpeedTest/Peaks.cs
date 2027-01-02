using System.Diagnostics;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>
/// The moments of a large war in which everything stood still once, one by one, and whether they are still short: the watch of docs/smooth.md. peaks [coast=NAME] [show] [save]
/// Eight sides with a full base and a full army each stand there from the start, because nobody waits for minute 25. Each moment comes four times from the same save, and the shortest counts:
/// what this computer does besides is not the fault of the game. show: with the parts of each tick. save: only the save.
/// </summary>
internal static class Peaks
{
    // The most that each may take on four processors of the cloud, in ms. Measured on December 31, in this order: 23, 60, 59, 2, 25, 24. Before the repairs of that day: 65, 123, 116, 13, 22, 17-24.
    private static readonly (string Name, double Most)[] _limits = [("a big weapon is aimed", 45), ("a bridge falls", 85), ("the match is saved", 45), ("a way is looked for everywhere", 8), ("helicopters look for cover", 40), ("a tick of the whole war", 45)];

    private const int Times = 4;

    public static int Run(string[] words)
    {
        string coast = words.FirstOrDefault(w => w.StartsWith("coast="))?[6..] ?? "Great Delta";
        bool show = words.Contains("show");
        (Match match, MatchState state) = War(coast);
        World world = match.World;
        Console.WriteLine($"{coast}: {Enumerable.Range(0, world.Count).Count(i => world.Alive[i])} units and buildings of eight sides, {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.TypeOf(i).IsBuilding)} of them buildings, at tick {world.Tick}.");
        var found = new Dictionary<string, double>();
        void Note(string name, double ms) => found[name] = Math.Max(found.GetValueOrDefault(name), ms);

        // The save comes first: it is also where all the others begin.
        double save = double.MaxValue;
        for (int n = 0; n < Times + 1; n++)
        {
            long from = Stopwatch.GetTimestamp();
            using (state.Hold()) save = Math.Min(save, Stopwatch.GetElapsedTime(from).TotalMilliseconds);
        }
        Note("the match is saved", save);
        byte[] bytes = state.Save();
        if (!bytes.AsSpan().SequenceEqual(state.SaveInTurn())) { Console.WriteLine("FAIL  the save that several processors make is another one"); return 1; }
        // The same while the war goes on: the bytes are put together when some ticks are over.
        for (int n = 0; n < 6; n++)
        {
            byte[] then = state.SaveInTurn();
            long from = Stopwatch.GetTimestamp();
            using MatchState.Held held = state.Hold();
            double took = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            for (int t = 0; t < 7; t++) { match.Step(); world.Events.Clear(); }
            if (!held.ToArray().AsSpan().SequenceEqual(then)) { Console.WriteLine("FAIL  a save changes while the match goes on"); return 1; }
            if (show || words.Contains("save")) Console.WriteLine($"  a save after some ticks {took,6:F1} ms, {then.Length / 1e6:F1} MB, the same bytes");
        }
        if (words.Contains("save")) { Console.WriteLine($"the match is saved: {save:F1} ms"); return 0; }

        // Each big weapon by itself: its owner has only this one, and it is loaded.
        foreach (Power power in Power.All)
        {
            (double ms, string parts) = Shortest(bytes, m => Arm(m, power), m => m.Strikes.Count > 0, 100);
            Note("a big weapon is aimed", ms);
            if (show) Console.WriteLine($"  {power.Id,-20} {ms,6:F1} ms: {parts}");
        }
        for (int bridge = 0; bridge < world.Bridges.Length; bridge += Math.Max(1, world.Bridges.Length / 4))
        {
            double ms = double.MaxValue;
            for (int n = 0; n < Times; n++)
            {
                World there = MatchState.Load(bytes).Match.World;
                long from = Stopwatch.GetTimestamp();
                there.HurtBridge(bridge, long.MaxValue / 4);
                ms = Math.Min(ms, Stopwatch.GetElapsedTime(from).TotalMilliseconds);
            }
            Note("a bridge falls", ms);
            if (show) Console.WriteLine($"  bridge {bridge,-13} {ms,6:F1} ms");
        }
        // When the quick search finds no way, it measures from the goal outwards as far as it has to.
        double far = 0;
        foreach (Tread tread in (Tread[])[Tread.Tracks, Tread.Wheels])
            for (byte p = 0; p < 8; p += 3)
            {
                var finder = new PathFinder(world.Map) { Unhurried = true };
                int home = world.Map.Home(world.StartOf(p), Mover.Land);
                // From about 400 m away: there an eighth of the map lies nearer, as in the middle of a real match.
                int Open(int from) => Enumerable.Range(0, 60).Select(n => from + n * world.Map.Width).First(c => world.Map.CanPark(Mover.Land, c));
                int goal = Open(home), start = Enumerable.Range(0, 16).Select(way => At(world.Map, home, 200, way)).First(c => c >= 0 && world.Map.CanPark(Mover.Land, c) && world.Map.Region(Mover.Land, c) == world.Map.Region(Mover.Land, goal));
                double ms = double.MaxValue;
                for (int n = 0; n < 2 * Times; n++)
                {
                    long from = Stopwatch.GetTimestamp();
                    finder.MeasureFrom(tread, 330, goal, world.Tick);
                    finder.DistanceFrom(start);
                    ms = Math.Min(ms, Stopwatch.GetElapsedTime(from).TotalMilliseconds);
                }
                far = Math.Max(far, ms);
                if (show) Console.WriteLine($"  to base {p}, {tread,-11} {ms,6:F1} ms");
            }
        Note("a way is looked for everywhere", far);
        (double air, string airParts) = Slowest(bytes, Fly, 60);
        Note("helicopters look for cover", air);
        if (show) Console.WriteLine($"  helicopters          {air,6:F1} ms: {airParts}");
        (double war, string warParts) = Slowest(bytes, _ => { }, 60);
        Note("a tick of the whole war", war);
        if (show) Console.WriteLine($"  the war              {war,6:F1} ms: {warParts}");

        int wrong = 0;
        foreach ((string name, double most) in _limits)
        {
            double ms = found.GetValueOrDefault(name, -1);
            bool good = ms >= 0 && ms <= most;
            if (!good) wrong++;
            Console.WriteLine($"{(good ? "PASS" : "FAIL")}  {name}: {(ms < 0 ? "it did not happen" : $"{ms:F1} ms")} (at most {most:F0})");
        }
        return wrong == 0 ? 0 : 1;
    }

    /// <summary>The tick in which something happens, as short as it was in one of the tries, with its parts.</summary>
    private static (double Ms, string Parts) Shortest(byte[] bytes, Action<Match> begin, Func<Match, bool> happened, int until)
    {
        (double Ms, string Parts) best = (double.MaxValue, "");
        for (int n = 0; n < Times; n++)
        {
            Match match = MatchState.Load(bytes).Match;
            begin(match);
            for (int t = 0; t < until; t++)
            {
                (double ms, string parts) = Tick(match);
                if (!happened(match)) continue;
                // The order is carried out in the tick after the thought, or in the same one: the longer of the two is the thought.
                if (Math.Max(ms, _last) < best.Ms) best = ms > _last ? (ms, parts) : (_last, _lastParts);
                break;
            }
        }
        return best.Ms == double.MaxValue ? (-1, "it never came") : best;
    }

    /// <summary>The longest of the next ticks, each as short as it was in one of the tries.</summary>
    private static (double Ms, string Parts) Slowest(byte[] bytes, Action<Match> begin, int ticks)
    {
        var least = new (double Ms, string Parts)[ticks];
        Array.Fill(least, (double.MaxValue, ""));
        for (int n = 0; n < Times; n++)
        {
            Match match = MatchState.Load(bytes).Match;
            begin(match);
            for (int t = 0; t < ticks; t++) if (Tick(match) is var now && now.Ms < least[t].Ms) least[t] = now;
        }
        return least.MaxBy(l => l.Ms);
    }

    private static double _last, _now;
    private static string _lastParts = "", _nowParts = "";

    private static (double Ms, string Parts) Tick(Match match)
    {
        (_last, _lastParts) = (_now, _nowParts);
        var parts = new Dictionary<string, double>();
        (string part, long since) = ("", 0);
        Steps.Listen(next => { long now = Stopwatch.GetTimestamp(); if (part != "") parts[part] = parts.GetValueOrDefault(part) + (now - since) * 1000.0 / Stopwatch.Frequency; (part, since) = (next, now); });
        long from = Stopwatch.GetTimestamp();
        match.Step();
        _now = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        Steps.To("");
        Steps.Listen(null);
        match.World.Events.Clear();
        _nowParts = string.Join(", ", parts.Where(p => p.Value > 0.5).OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key} {p.Value:F1}"));
        return (_now, _nowParts);
    }

    // ---- What stands there ----

    private static (Match, MatchState) War(string coast)
    {
        var match = new Match(MatchSetup.Teams(3, coast, "1v1v1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = true, PointsToWin = 1_000_000 });
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        Map map = world.Map;
        // A wave is only thought of when the sea is high as it comes. Until then the computers build a little by themselves.
        int warning = Power.All.First(p => p.Works == Works.Wave).Warning;
        while (map.Clock.Phase(world.Tick + 60 + warning) != TidePhase.Flood) { match.Step(); world.Events.Clear(); }
        UnitType[] buildings = [.. world.Types.All.Where(t => t is { IsBuilding: true, IsOfPlace: false, OnVent: false, Upgrade: null, Wide: <= 8, Deep: <= 8 } && Power.Of(t) == null)];
        UnitType[] units = [.. world.Types.All.Where(t => !t.IsBuilding && t.Mover is Mover.Land or Mover.Hover or Mover.Air && t is { IsFree: false, Single: false, OfGiants: false })];
        for (byte p = 0; p < 8; p++)
        {
            int home = map.Home(world.StartOf(p), Mover.Land), had = 0;
            for (int ring = 9; ring < 80 && had < 130; ring += 3)
                for (int way = 0; way < 16 && had < 130; way++)
                {
                    int cell = At(map, home, ring, way);
                    UnitType type = buildings[(had * 7 + p) % buildings.Length];
                    if (cell < 0 || !world.CanPlace(type.Index, cell)) continue;
                    world.Add(type.Index, p, cell);
                    had++;
                }
            for (int n = 0; n < 90; n++) if (At(map, home, 14 + n % 6 * 9, n * 5) is >= 0 and var cell && map.CanPark(units[n * 3 % units.Length].Mover, cell)) world.Add(units[n * 3 % units.Length].Index, p, cell);
        }
        // Everybody has seen everybody's base.
        foreach (TeamView view in world.Views)
            for (byte p = 0; p < 8; p++)
                if (world.SideOf(p) != view.Team && map.Home(world.StartOf(p), Mover.Land) is var home)
                    view.Light(-1, map.CentreX(home), map.CentreY(home), 200_000, 150_000, 40);
        for (int t = 0; t < 60; t++) { match.Step(); world.Events.Clear(); }
        return (match, state);
    }

    private static int At(Map map, int cell, int far, int way)
    {
        (int X, int Y)[] ways = [(100, 0), (92, 38), (71, 71), (38, 92), (0, 100), (-38, 92), (-71, 71), (-92, 38), (-100, 0), (-92, -38), (-71, -71), (-38, -92), (0, -100), (38, -92), (71, -71), (92, -38)];
        int x = cell % map.Width + ways[way & 15].X * far / 100, y = cell / map.Width + ways[way & 15].Y * far / 100;
        return x < 8 || y < 8 || x >= map.Width - 8 || y >= map.Height - 8 ? -1 : y * map.Width + x;
    }

    private static void Arm(Match match, Power power)
    {
        World world = match.World;
        Match.AtOnce = true;
        int home = world.Map.Home(world.StartOf(0), Mover.Land), type = world.Types.Find(power.Id), plant = world.Types.Find("fusion-plant");
        for (int n = 0; n < 6; n++) Put(plant);
        Put(type);
        match.Players[0].Charge = Power.FirstCharge;

        void Put(int what)
        {
            foreach (int middle in (int[])[home, world.Map.Home(world.StartOf(0), Mover.Ship)]) // a yard of submarines needs water
                for (int n = 0; n < 27 * 16; n++)
                    if (At(world.Map, middle, 10 + n / 16 * 3, n % 16) is >= 0 and var cell && world.CanPlace(what, cell)) { world.Add(what, 0, cell); return; }
        }
    }

    /// <summary>Two sides with a hundred and fifty helicopters each, that all see the same enemies.</summary>
    private static void Fly(Match match)
    {
        World world = match.World;
        UnitType[] low = [.. world.Types.All.Where(t => t is { IsBuilding: false, Mover: Mover.Air, Jet: false } && t.Low)];
        for (int n = 0; n < 300; n++)
        {
            byte player = (byte)(n % 2);
            int home = world.Map.Home(world.StartOf(1 - player), Mover.Land);
            if (At(world.Map, home, 30 + n % 7 * 4, n / 2) is >= 0 and var cell) world.Add(low[n / 2 % low.Length].Index, player, cell);
        }
    }
}
