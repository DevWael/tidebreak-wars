using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Teams of computers who help each other against teams who do not, each match twice with the sides changed: who wins, how often help comes in time, and what a tick costs.</summary>
internal static class Allies
{
    private sealed class Counts
    {
        public int Won, Lost, Open, Defends, Attacks, AskedDefence, AskedAttack, SavedInTime, Late, Turned, Reached, Rings;
        public long Way, Ticks;
        public double With, Slowest; // ms of all ticks, and of the slowest in a hundred
        public void Add(Counts c)
        {
            (Won, Lost, Open, Defends, Attacks) = (Won + c.Won, Lost + c.Lost, Open + c.Open, Defends + c.Defends, Attacks + c.Attacks);
            (AskedDefence, AskedAttack, SavedInTime, Late, Turned, Reached, Rings) = (AskedDefence + c.AskedDefence, AskedAttack + c.AskedAttack, SavedInTime + c.SavedInTime, Late + c.Late, Turned + c.Turned, Reached + c.Reached, Rings + c.Rings);
            (Way, Ticks, With) = (Way + c.Way, Ticks + c.Ticks, With + c.With);
        }
    }

    public static int Show(string map, string teams, int pairs, BotLevel level, string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Word("from", "1"));
        int minutes = int.Parse(Word("minutes", "45"));
        bool story = args.Contains("story"), none = args.Contains("nobody"), both = args.Contains("both");
        Builder.Alone = (match, player) => none || !both && match.Setup.Players[player].Side != (match.Setup.StartMoney - 6000);
        var all = new Counts();
        Parallel.For(0, pairs * 2, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "1")) }, n =>
        {
            // The side that helps is told by one brine-fire more at the start.
            int helps = n % 2;
            MatchSetup setup = MatchSetup.Teams(from + (ulong)(n / 2), map, teams, level) with { StartMoney = 6000 + helps };
            Counts c = Play(setup, helps, minutes, story);
            lock (all)
            {
                all.Add(c);
                Console.WriteLine($"seed {setup.Seed} side {helps} helps: {(c.Won > 0 ? "won" : c.Lost > 0 ? "LOST" : "open")} after {c.Ticks / 1200.0:F0} min, {c.With / c.Ticks:F2} ms a tick, 99% {c.Slowest:F1}; asked for defence {c.AskedDefence}, helped {c.Defends}, in time {c.SavedInTime}; asked to attack {c.AskedAttack}, went {c.Attacks}, got there {c.Reached}");
            }
        });
        Console.WriteLine($"{map} {teams} {level}: with help {all.Won}, without {all.Lost}, open {all.Open}");
        Console.WriteLine($"bases in danger: asked {all.AskedDefence} times ({all.AskedDefence / (double)(pairs * 2):F1} in a match), somebody went {all.Defends} times, in time {all.SavedInTime}, after it was over {all.Late}, turned round {all.Turned}, {all.Way / 20.0 / Math.Max(1, all.SavedInTime + all.Reached):F0} s on the way");
        Console.WriteLine($"attacks together: asked {all.AskedAttack} times, went {all.Attacks} times, got there or destroyed it on the way {all.Reached}; rings that a person in place of the first player would see {all.Rings / (double)(pairs * 2):F1} in a match");
        return 0;
    }

    /// <summary>A person who only asks, every three minutes, in turn for a vent and for the nearest enemy building: how often his allies come, how soon, with how much, and how it ends.</summary>
    public static int Asked(string map, string teams, int matches, BotLevel level, string[] args)
    {
        var lines = new List<(bool Attack, bool Came, int After, int Way, string End, int Strong)>();
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(args.FirstOrDefault(a => a.StartsWith("threads="))?[8..] ?? "1") }, n =>
        {
            MatchSetup setup = MatchSetup.Teams((ulong)n + 1, map, teams, level, person: true);
            if (args.FirstOrDefault(a => a.StartsWith("countries="))?[10..].Split(',') is { } countries) setup = setup.With([.. setup.Players.Select((_, i) => countries[i % countries.Length])]);
            var match = new Match(setup);
            World world = match.World;
            int turn = 0;
            while (match.Winner < 0 && !match.Players[0].Out && world.Tick < 30 * 1200)
            {
                if (world.Tick < 5 * 1200 || world.Tick % 3600 != 0) { match.Step(); continue; }
                int ally = Enumerable.Range(0, match.Players.Length).FirstOrDefault(p => match.IsHelper(0, p), -1), home = ally < 0 ? 0 : world.Map.Home(world.StartOf(ally), Mover.Land), target = -1, asked = world.Tick;
                if (ally < 0) return;
                int cell = world.Map.Vents.OrderBy(v => Math.Abs(Math.Sqrt(world.Map.Between(v.Cell, home)) - 450_000)).ElementAt(turn).Cell;
                bool attack = turn++ % 2 == 1;
                if (attack)
                {
                    for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] != 0 && world.TypeOf(i).IsBuilding && world.Views[0].HasMet(i) && (target < 0 || world.Map.Between(world.CellOf(i), home) < world.Map.Between(world.CellOf(target), home))) target = i;
                    if (target < 0) { match.Step(); continue; }
                    cell = world.CellOf(target);
                }
                int id = target < 0 ? -1 : world.IdOf(target);
                match.Give(new Command(0, OrderKind.AskAllies, -1, -1, []));
                match.Give(new Command(0, OrderKind.AskAllies, cell, id, []));
                int came = -1, there = -1, strong = 0;
                string end = "never came";
                for (int t = 0; t < 3500 && match.Winner < 0; t++)
                {
                    match.Step();
                    if (attack && world.SlotOf(id) < 0) { end = "destroyed"; if (came < 0) end = "gone before"; break; }
                    var help = Enumerable.Range(0, match.Players.Length).Select(p => match.BuilderOf(p)?.Helping).FirstOrDefault(h => h is { From: 0, Kind: not CallKind.Defend });
                    if (help is { } h)
                    {
                        if (came < 0) { came = world.Tick; end = "still under way"; }
                        if (h.Arrived <= 0 || there >= 0) continue;
                        (there, end) = (world.Tick, "got there");
                        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == 0 && world.Player[i] != 0 && world.TypeOf(i) is { IsBuilding: false, Damage: > 0 } type && world.Map.Between(world.CellOf(i), cell) < 120_000L * 120_000) strong += type.Cost;
                    }
                    else if (came >= 0) { if (there < 0) end = "turned round"; break; }
                }
                lock (lines) { lines.Add((attack, came >= 0, (came - asked) / 20, (there - came) / 20, end, strong / 550)); if (args.Contains("story")) Console.WriteLine($"{match.Setup.Seed} {asked / 1200} min {(attack ? "attack" : "hold")}: {end}, set off after {(came < 0 ? -1 : (came - asked) / 20)} s, there after {(there < 0 ? -1 : (there - came) / 20)} s more, strength {strong / 550}"); }
            }
        });
        foreach (bool attack in (bool[])[false, true])
        {
            var those = lines.Where(l => l.Attack == attack && l.End != "gone before").ToArray();
            var arrived = those.Where(l => l.Way > 0).ToArray();
            Console.WriteLine($"{(attack ? "attack this" : "hold this")}: asked {those.Length} times, came {those.Count(l => l.Came)}, set off after {(those.Any(l => l.Came) ? those.Where(l => l.Came).Average(l => l.After) : 0):F0} s, {(arrived.Length == 0 ? 0 : arrived.Average(l => l.Way)):F0} s on the way, strength there {(arrived.Length == 0 ? 0 : arrived.Average(l => l.Strong)):F0}; {string.Join(", ", those.GroupBy(l => l.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}");
        }
        return 0;
    }

    private static Counts Play(MatchSetup setup, int side, int minutes, bool story)
    {
        var match = new Match(setup);
        var c = new Counts();
        var times = new List<double>();
        int players = match.Players.Length, last = 0, rest = 0;
        var busy = new (CallKind Kind, byte From, int Began, int Arrived, int Target)?[players];
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            foreach (Call call in match.Calls)
            {
                if (call.Number <= last || setup.Players[call.From].Side != side) continue;
                last = call.Number;
                if (call.Kind == CallKind.Defend) c.AskedDefence++; else c.AskedAttack++;
                if (call.To == (side == 0 ? 0 : players / 2) && match.World.Tick >= rest) { c.Rings++; rest = match.World.Tick + (call.Kind == CallKind.Defend ? 150 : 330) * 20; }
                if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {call.From} asks {call.To}: {call.Kind}");
            }
            for (int p = 0; p < players; p++)
            {
                var now = match.BuilderOf(p)?.Helping;
                if (now is { } n && (busy[p] is not { } old || old.Began != n.Began))
                {
                    if (n.Kind == CallKind.Defend) c.Defends++; else c.Attacks++;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} GOES for {n.From}: {n.Kind}, army {match.ArmySize(p)}");
                }
                if (now is { Arrived: > 0 } there && busy[p] is { Arrived: 0 })
                {
                    if (there.Kind == CallKind.Defend) c.SavedInTime++; else c.Reached++;
                    c.Way += there.Arrived - there.Began;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} is there for {there.From} after {(there.Arrived - there.Began) / 20} s");
                }
                if (now == null && busy[p] is { Arrived: 0 } gone)
                {
                    if (gone.Kind == CallKind.Defend && !match.Calls.Any(k => k.From == gone.From && k.Kind == CallKind.Defend)) c.Late++; else if (gone.Target >= 0 && match.World.SlotOf(gone.Target) < 0) { c.Reached++; c.Way += match.World.Tick - gone.Began; } else c.Turned++;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} gives up for {gone.From}: {gone.Kind} after {(match.World.Tick - gone.Began) / 20} s");
                }
                if (now == null && story && busy[p] is { Arrived: > 0 } done) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} is done for {done.From}: {done.Kind} after {(match.World.Tick - done.Arrived) / 20} s there");
                busy[p] = now;
            }
        }
        c.Ticks = match.World.Tick;
        (c.With, c.Slowest) = (times.Sum(), times.Order().ElementAt(times.Count * 99 / 100));
        if (match.Winner < 0) c.Open = 1; else if (match.Winner == side) c.Won = 1; else c.Lost = 1;
        return c;
    }
}
