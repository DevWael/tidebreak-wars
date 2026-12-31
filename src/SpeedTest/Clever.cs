using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// Looks for what the computer does stupidly, and measures what a new thought is worth. "watch" plays matches and tells for each lost unit
/// why it was lost, and which minutes cost most. "walls" counts the lines of wall that they build. "duel" lets a computer with a thought play against the same one without it.
/// </summary>
internal static class Clever
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>One thing that cost money.</summary>
    private sealed record Loss(int Player, int Tick, string Why, string What, int Cost, int X, int Y, int Odds, string By);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, string[]> _killers = [];

    public static int Run(string map, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int matches = int.Parse(Said("matches") ?? "10"), from = int.Parse(Said("from") ?? "1"), threads = int.Parse(Said("threads") ?? "4"), minutes = int.Parse(Said("minutes") ?? "60");
        BotLevel level = Enum.Parse<BotLevel>(Said("level") ?? "Admiral", true), other = Enum.Parse<BotLevel>(Said("against") ?? level.ToString(), true);
        string teams = Said("teams") ?? "1v1";
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = threads };
        if (args.Contains("shore")) return ShoreCheck.Run(map, int.Parse(Said("tanks") ?? "24"), matches, Said("gun") ?? "thunderhead", threads);
        if (args.Contains("stands")) return Stands.Run(map, matches, from, level, teams, int.Parse(Said("with") ?? "-1", CultureInfo.InvariantCulture), parallel);
        if (args.Contains("targets")) return Targets.Run(map, matches, from, level, int.Parse(Said("with") ?? "-1", CultureInfo.InvariantCulture), parallel);
        return args.Contains("finish") ? Finish() : args.Contains("walls") ? Walls() : args.Contains("duel") ? Duel() : Watch();

        // The same matches as "armies MAP teams 1 LEVEL powers giants from=SEED": what the stronger one does while he does not finish.
        int Finish()
        {
            var tells = new System.Text.StringBuilder[matches];
            Parallel.For(0, matches, parallel, n =>
            {
                if (Said("with") is { } has) Builder.ThinksOf = (_, _) => (Thought)int.Parse(has, CultureInfo.InvariantCulture);
                var match = new Match(Usual.Of(MatchSetup.Teams((ulong)(from + n), map, teams, level)));
                World world = match.World;
                var tell = tells[n] = new System.Text.StringBuilder($"{map} {from + n}\n");
                long Army(int p) => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p && world.TypeOf(i) is { IsBuilding: false, Damage: > 0 }).Sum(i => (long)world.TypeOf(i).Cost);
                while (match.Winner < 0 && world.Tick < minutes * 60 * Second)
                {
                    match.Step();
                    if (world.Tick % (150 * Second) != 0) continue;
                    long one = Army(0), two = Army(1);
                    int ahead = one >= two ? 0 : 1;
                    if (Math.Max(one, two) < 2 * Math.Min(one, two) || world.Tick < 18 * 60 * Second) continue;
                    var cores = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 1 - ahead && world.TypeOf(i).IsCore).ToArray();
                    tell.AppendLine($"  {world.Tick / 1200.0:F1} {world.Map.Clock.Phase(world.Tick)} {match.Setup.Players[ahead].Country} {Math.Max(one, two) / 1000}k:{Math.Min(one, two) / 1000}k, money {match.Players[ahead].Money}, has {cores.Length} cores: {match.BuilderOf(ahead)?.Plans}");
                }
                tell.AppendLine($"  winner {match.Winner} after {world.Tick / 1200.0:F1} min");
            });
            foreach (var tell in tells) Console.Write(tell);
            return 0;
        }

        // How many lines of wall computers build, and when the first one stands.
        int Walls()
        {
            if (args.Contains("before")) Builder.ThinksOf = (_, _) => Thought.Believes;
            var tells = new string[matches];
            int some = 0;
            Parallel.For(0, matches, parallel, n =>
            {
                var match = new Match(Usual.Of(MatchSetup.Teams((ulong)(from + n), map, teams, level)));
                int first = -1;
                while (match.Winner < 0 && match.World.Tick < minutes * 60 * Second) { match.Step(); if (first < 0 && match.World.Walls.Count > 0) first = match.World.Tick; }
                int lines = match.World.Walls.GroupBy(w => w.Line).Count();
                if (lines > 0) Interlocked.Increment(ref some);
                tells[n] = $"seed {from + n}: {lines} lines, the first after {first / Second} s; {match.World.Tick / 1200.0:F1} min";
            });
            foreach (string tell in tells) Console.WriteLine(tell);
            Console.WriteLine($"{map}, {level}: walls in {some} of {matches} matches");
            return 0;
        }

        MatchSetup Setup(int n, bool swapped)
        {
            Country[] nato = [.. Country.All.Where(c => c.Union == Country.All[0].Union)], soviet = [.. Country.All.Where(c => c.Union != Country.All[0].Union)];
            MatchSetup setup = Usual.Of(MatchSetup.Teams((ulong)n, map, teams, level)); // "old" for the matches of before December 30, 2026
            if (Said("countries") is { } two) return setup.With(two.Split(',')); // the same match as in tools/look.sh with --teams and --countries, which has the seed 3
            // Each seed is another pair of countries, and both of them get every seat.
            return setup with { Players = [.. setup.Players.Select((p, i) => p with { Computer = p.Side == (swapped ? 1 : 0) ? level : other, Country = ((i + n) % 2 == 0 ? nato[(n / 2 + i) % nato.Length] : soviet[(n / 2 + n / 10 + i) % soviet.Length]).Id })] };
        }

        int Watch()
        {
            var all = new List<Loss>[matches];
            var tells = new string[matches];
            if (args.Contains("before")) Builder.ThinksOf = (_, _) => Thought.None;
            if (Said("with") is { } thoughts) Builder.ThinksOf = (_, _) => (Thought)int.Parse(thoughts, CultureInfo.InvariantCulture);
            World.Harmed = (world, by, victim, _) => { if (_killers.TryGetValue(world, out string[]? who)) who[victim] = world.TypeOf(by).Id; };
            Parallel.For(0, matches, parallel, n => (all[n], tells[n]) = Look(new Match(Setup(from + n, false)), from + n, minutes, args.Contains("story")));
            World.Harmed = null;
            foreach (string tell in tells) Console.Write(tell);
            long sum = all.Sum(l => l.Sum(o => (long)o.Cost));
            Console.WriteLine($"\n{matches} matches of {level} against {other}, {map}: lost for {sum / 1000}k in all");
            foreach (var why in all.SelectMany(l => l).GroupBy(o => o.Why).OrderByDescending(g => g.Sum(o => (long)o.Cost)))
                Console.WriteLine($"  {why.Key,-34} {why.Sum(o => (long)o.Cost) * 100.0 / sum,5:F1} % {why.Sum(o => (long)o.Cost) / matches / 1000,5}k a match, {why.Count() / matches,4} things; most: {string.Join(", ", why.GroupBy(o => o.What).OrderByDescending(g => g.Sum(o => (long)o.Cost)).Take(5).Select(g => g.Key))}{(why.Key.StartsWith("helpless") || why.Key.StartsWith("fair") || why.Key.StartsWith("alone") || why.Key.StartsWith("ship") ? "; by: " + string.Join(", ", why.GroupBy(o => o.By).OrderByDescending(g => g.Sum(o => (long)o.Cost)).Take(8).Select(g => $"{g.Key} {g.Sum(o => (long)o.Cost) * 100 / why.Sum(o => (long)o.Cost)}%")) : "")}");
            return 0;
        }

        int Duel()
        {
            int with = Convert.ToInt32(Said("with") ?? "-1", CultureInfo.InvariantCulture), without = Convert.ToInt32(Said("without") ?? "0", CultureInfo.InvariantCulture);
            var side = new System.Runtime.CompilerServices.ConditionalWeakTable<Match, object>();
            var news = new System.Runtime.CompilerServices.ConditionalWeakTable<MatchSetup, object>();
            Builder.ThinksOf = (match, player) => news.TryGetValue(match.Setup, out object? s) && match.Setup.Players[player].Side == (int)s ? (Thought)with : (Thought)without;
            double[] won = new double[matches];
            long ticks = 0, open = 0;
            int sprung = 0, turned = 0, feigned = 0;
            long lostMine = 0, lostTheirs = 0;
            var shares = new List<double>();
            int first = 0;
            Parallel.For(0, matches * 2, parallel, n =>
            {
                MatchSetup setup = Setup(from + n / 2, n % 2 == 1);
                int me = n % 2;
                news.Add(setup, me);
                var match = new Match(setup);
                // "plain=24576": what the crews of the other side do not do by themselves, the numbers of Wit added up.
                if (Said("plain") is { } plain) for (int p = 0; p < match.Players.Length; p++) if (setup.Players[p].Side != me) match.World.Wits[p] &= ~(Wit)int.Parse(plain, CultureInfo.InvariantCulture);
                // What each side loses, in brine-fire: units that are gone, without those that are made to fly once.
                World world = match.World;
                var was = new int[world.X.Length];
                long[] lose = new long[2];
                while (match.Winner < 0 && world.Tick < minutes * 60 * Second)
                {
                    match.Step();
                    for (int i = 0; i < world.Count; i++)
                    {
                        int now = world.Alive[i] ? world.Generation[i] + 1 : 0;
                        if (was[i] != 0 && now != was[i] && world.TypeOf(i) is { IsBuilding: false, OneWay: false } gone) lose[world.Team[i] == me ? 0 : 1] += gone.Cost;
                        was[i] = now;
                    }
                }
                // Who owns three fifths of everything when the time is over has as good as won.
                long mine = Worth(match, me), all = mine + Enumerable.Range(0, match.World.Sides).Where(s => s != me).Sum(s => Worth(match, s));
                double score = match.Winner < 0 ? mine * 5 > all * 3 ? 1 : mine * 5 < all * 2 ? 0 : 0.5 : match.Winner == me ? 1 : 0;
                if (args.Contains("each")) lock (won) Console.WriteLine($"{setup.Seed} new={me} winner={match.Winner} tick={match.World.Tick} {match.World.Fingerprint():x}");
                lock (won) { shares.Add(lose[0] * 100.0 / Math.Max(1, lose[0] + lose[1])); lostMine += lose[0]; lostTheirs += lose[1]; won[n / 2] += score / 2; ticks += match.World.Tick; for (int p = 0; p < match.Players.Length; p++) if (match.BuilderOf(p) is { } b) { sprung += b.Sprung; turned += b.Turned; feigned += b.Feigned; } if (match.Winner < 0) open++; if (me == 0) first += (int)(score * 2); }
            });
            double share = shares.Average(), mean = won.Average(), error = Math.Sqrt(won.Sum(w => (w - mean) * (w - mean)) / Math.Max(1, matches - 1) / matches);
            Console.WriteLine($"{level} against {other} {map} {teams}{(args.Contains("rich") ? " rich" : "")} with={with} without={without} from={from}: {mean * 100:F1} % +- {error * 100:F1} of {matches * 2}, {ticks / matches / 2 / 1200.0:F1} min, open {open}, traps {sprung}, retreats {turned}, feints {feigned}, lost {lostMine / matches / 2000}k a match against {lostTheirs / matches / 2000}k, {share:F1} % +- {Math.Sqrt(shares.Sum(s => (s - share) * (s - share)) / Math.Max(1, shares.Count - 1) / shares.Count):F1} of both");
            return 0;
        }
    }

    private static long Worth(Match match, int side) => Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Team[i] == side && !match.World.TypeOf(i).IsOfPlace).Sum(i => (long)match.World.TypeOf(i).Cost);

    /// <summary>Plays a match and asks of everything that is lost why.</summary>
    private static (List<Loss>, string) Look(Match match, int number, int minutes, bool story)
    {
        World world = match.World;
        world.KeepEvents = true;
        var killers = new string[world.X.Length];
        _killers.Add(world, killers);
        const long near = 80_000L * 80_000;
        var losses = new List<Loss>();
        int players = match.Players.Length;
        int[] seaTold = new int[players];
        int[,] flats = new int[players, Tide.Cycle / (30 * Second) + 1];
        long[] seaHeld = new long[players];
        long[] waits = new long[players], placed = new long[players], poor = new long[players], idle = new long[players], army = new long[players], dark = new long[players], rich = new long[players];
        int[] type = new int[world.X.Length], x = new int[world.X.Length], y = new int[world.X.Length], player = new int[world.X.Length], hit = new int[world.X.Length], hurt = new int[world.X.Length];
        var order = new OrderKind[world.X.Length];
        int[] wasTaken = new int[world.X.Length];
        int[] wasAboard = new int[world.X.Length], wasCarried = new int[world.X.Length];
        bool[] caught = new bool[world.X.Length], lived = new bool[world.X.Length];
        int[] since = new int[world.X.Length];
        bool[] young = new bool[world.X.Length]; // what another one carries and lets out costs nothing
        var fell = new Dictionary<(int, int), int>(); // where an extractor stood, and when it fell
        var text = new System.Text.StringBuilder();
        // Attacks: from when a group is away from home until it is gone or back. What it was, what it lost, what fell to it.
        var waves = new (int Begun, long Most, long Lost, long Won, int Cores)[players];
        var told = new List<(int Player, string Text, long Lost, long Won)>();
        bool AtHome(int p, int ax, int ay) { for (int b = 0; b < world.Count; b++) if (world.Alive[b] && world.Player[b] == p && world.Kind[b] == Mover.Fixed && !world.TypeOf(b).OnVent) { long dx = world.X[b] - ax, dy = world.Y[b] - ay; if (dx * dx + dy * dy < 130_000L * 130_000) return true; } return false; }
        while (match.Winner < 0 && world.Tick < minutes * 60 * Second)
        {
            match.Step();
            // What a person would see: where a trick is played, and where those who play it are some seconds later. For pictures with tools/look.sh.
            if (story)
                for (int p = 0; p < players; p++)
                {
                    if (match.BuilderOf(p)?.LastTrick is not { Tick: >= 0 } trick || (world.Tick - 1 - trick.Tick) is var ago && ago != 0 && ago != 12 * Second && ago != 24 * Second && ago != 36 * Second) continue;
                    int[] who = [.. trick.Who.Where(i => world.Alive[i])];
                    string there = who.Length == 0 ? "nobody left" : $"{who.Length} at {who.Sum(i => (long)world.X[i]) / who.Length / 1000},{who.Sum(i => (long)world.Y[i]) / who.Length / 1000}, spread {who.Max(i => Math.Abs(world.X[i] - who.Sum(o => (long)world.X[o]) / who.Length)) / 1000}";
                    text.AppendLine(ago > 0 ? $"      tick {world.Tick}: {there}, for {who.Sum(i => world.TypeOf(i).Cost)}" : $"   TRICK tick {trick.Tick} {world.Map.Clock.Phase(trick.Tick)}: {match.Setup.Players[p].Country} {trick.What}, {world.Map.CentreX(trick.From) / 1000},{world.Map.CentreY(trick.From) / 1000} to {world.Map.CentreX(trick.To) / 1000},{world.Map.CentreY(trick.To) / 1000}: {there}, for {who.Sum(i => world.TypeOf(i).Cost)}");
                }
            foreach (Event e in world.Events)
            {
                int i = e.Unit;
                if (e.Kind is not (EventKind.Destroyed or EventKind.Drowned) || !lived[i] || world.Alive[i]) continue;
                UnitType what = world.Types[type[i]];
                if (what.Cost == 0 || what.OneWay || young[i]) continue;
                for (int p = 0; p < players; p++)
                {
                    if (waves[p].Begun == 0) continue;
                    if (p == player[i]) { if (!what.IsBuilding && !what.Jet && what.Mover != Mover.Ship && !AtHome(p, x[i], y[i])) waves[p].Lost += what.Cost; }
                    else if (world.SideOf(p) != world.SideOf(player[i]) && !AtHome(p, x[i], y[i])) { waves[p].Won += what.Cost; if (what.IsCore) waves[p].Cores++; }
                }
                losses.Add(new Loss(player[i], world.Tick, Why(i, what, e.Kind, out int odds), what.Id, what.Cost, x[i] / 1000, y[i] / 1000, odds, killers[i] ?? "?"));
            }
            for (int i = 0; i < world.Count; i++)
            {
                if (world.Alive[i] && !lived[i] && world.TypeOf(i) is { IsBuilding: true, IsOfPlace: false } && world.Tick > 10) placed[world.Player[i]]++;
                if (world.Alive[i] && !lived[i]) since[i] = world.Tick;
                if (world.Alive[i]) young[i] = world.IsYoung(i);
                lived[i] = world.Alive[i];
                if (!lived[i]) continue;
                (type[i], x[i], y[i], player[i], order[i], caught[i]) = (world.Type[i], world.X[i], world.Y[i], world.Player[i], world.Order[i], world.Kind[i] == Mover.Land && !world.IsAboard(i) && world.IsCaught(i));
                if (world.IsLifted(i) && !world.IsAboard(i) && world.LifterOf(i) is >= 0 and var by && world.Team[by] != world.Team[i]) wasTaken[i] = world.Tick;
                if (world.IsAboard(i)) wasAboard[i] = world.Tick;
                if (world.Kind[i] == Mover.Land && world.IsCarried(i)) wasCarried[i] = world.Tick;
            }
            if (world.Tick % (5 * Second) != 0) continue;
            // What each of them has, and what of the enemy's nothing of it could hit.
            if (story && world.Tick % (60 * Second) == 0)
                for (int p = 0; p < players; p++)
                {
                    var own = Enumerable.Range(0, world.Count).Where(i => lived[i] && world.Player[i] == p && world.TypeOf(i) is { Damage: > 0 } or { Role: Role.Airfield }).GroupBy(i => world.Type[i]).Select(g => (Type: world.Types[g.Key], Count: g.Count())).OrderByDescending(g => g.Type.Cost * g.Count).ToArray();
                    text.AppendLine($"   HAS minute {world.Tick / 1200} {match.Setup.Players[p].Country} for {own.Sum(o => o.Type.Cost * o.Count) / 1000}k: {string.Join(", ", own.Take(12).Select(o => $"{o.Count} {o.Type.Id}"))}; against aircraft: {string.Join(", ", own.Where(o => world.Types.GunFor(o.Type.Index, world.Types.Find("zeppelin")) != null).Select(o => $"{o.Count} {o.Type.Id}"))}; {match.BuilderOf(p)?.Sky}; money {match.Players[p].Money}, income {match.Players[p].Income}; stands: {string.Join(", ", Enumerable.Range(0, world.Count).Where(i => lived[i] && world.Player[i] == p && world.TypeOf(i).IsBuilding).GroupBy(i => world.Type[i]).OrderByDescending(g => g.Count()).Select(g => $"{g.Count()} {world.Types[g.Key].Id}"))}");
                }
            // On the flats: at which second of the normal tide its fighting vehicles stand on ground that the sea will cover.
            for (int i = 0; i < world.Count; i++)
                if (lived[i] && !world.IsLifted(i) && world.Kind[i] == Mover.Land && world.TypeOf(i).Damage > 0 && world.CellOf(i) is var on && world.Map.EverOpen(Mover.Land, on) && !world.Map.NeverCloses(Mover.Land, on)) flats[player[i], world.Map.Clock.At(world.Tick) / (30 * Second)]++;
            // Five or more of one player in the water at once: who, with which order, and how long the sea is there already.
            for (int p = 0; p < players; p++)
            {
                int[] held = [.. Enumerable.Range(0, world.Count).Where(i => lived[i] && caught[i] && world.Player[i] == p && world.TypeOf(i).Damage > 0)];
                seaHeld[p] += held.Length;
                if (held.Length < 5 || world.Tick < seaTold[p] + 60 * Second) continue;
                seaTold[p] = world.Tick;
                text.AppendLine($"   SEA minute {world.Tick / 1200.0:F1} {world.Map.Clock.Phase(world.Tick)}, {world.Map.Clock.TicksToNextPhase(world.Tick) / Second} s to the next: {match.Setup.Players[p].Country} has {held.Length} in the water at {world.X[held[0]] / 1000},{world.Y[held[0]] / 1000}: {string.Join(", ", held.GroupBy(i => $"{world.TypeOf(i).Id} {world.Order[i]}{(world.Aim[i] >= 0 ? " fighting" : "")}{(world.IsMoving(i) ? " moving" : " standing")}").OrderByDescending(g => g.Count()).Take(5).Select(g => $"{g.Count()} {g.Key}"))}");
            }
            for (int p = 0; p < players; p++)
            {
                PlayerState state = match.Players[p];
                if (state.LowPower) dark[p]++;
                waits[p] += 5 * state.Queue.Count(j => j.Ready);
                rich[p] += state.Money;
                long away = 0;
                for (int i = 0; i < world.Count; i++) if (lived[i] && world.Player[i] == p && world.TypeOf(i) is { IsBuilding: false, Damage: > 0, Jet: false, Mover: not Mover.Ship } u && !AtHome(p, world.X[i], world.Y[i])) away += u.Cost;
                if (waves[p].Begun == 0 && away >= 3000) waves[p] = (world.Tick, away, 0, 0, 0);
                else if (waves[p].Begun > 0 && away < 1500)
                {
                    var w = waves[p];
                    told.Add((p, $"   {match.Setup.Players[p].Country}: minute {w.Begun / 1200.0:F1} {world.Map.Clock.Phase(w.Begun)} to {world.Tick / 1200.0:F1} {world.Map.Clock.Phase(world.Tick)}, {w.Most} went, lost {w.Lost}, destroyed {w.Won}, {w.Cores} cores", w.Lost, w.Won));
                    waves[p] = default;
                }
                else if (waves[p].Begun > 0) waves[p].Most = Math.Max(waves[p].Most, away);
                if (state.Queue.Any(j => j.State == JobState.NoMoney)) poor[p]++;
            }
            for (int i = 0; i < world.Count; i++)
                if (lived[i] && world.TypeOf(i) is { IsBuilding: false, Damage: > 0, Jet: false } t) { army[player[i]] += t.Cost; if (world.Order[i] == OrderKind.None && world.Aim[i] < 0) idle[player[i]] += t.Cost; }
        }
        long looks = Math.Max(1, world.Tick / (5 * Second));
        text.AppendLine($"match {number}: {string.Join(" against ", match.Setup.Players.Select(p => $"{p.Country} {p.Computer}"))}, winner {match.Winner} after {world.Tick / 1200} min; idle army {string.Join("/", idle.Select((v, p) => v * 100 / Math.Max(1, army[p])))} %, money lying {string.Join("/", rich.Select(v => v / looks))}, low power {string.Join("/", dark.Select(v => v * 100 / looks))} %, waits for money {string.Join("/", poor.Select(v => v * 100 / looks))} %, buildings {string.Join("/", placed)}, each waited {string.Join("/", waits.Select((v, p) => v / Math.Max(1, placed[p])))} s for its ground");
        // The most expensive half minutes: what one of them lost in one place, and what the other lost there.
        if (story)
            foreach (var g in losses.GroupBy(l => (l.Player, Time: l.Tick / (45 * Second), l.X / 150, l.Y / 150)).OrderByDescending(g => g.Sum(l => l.Cost) - Others(g.First(), g.Key.Player, g.Key.Time)).Take(6))
                text.AppendLine($"   minute {g.First().Tick / 1200.0:F1} {world.Map.Clock.Phase(g.First().Tick)}: {match.Setup.Players[g.Key.Player].Country} loses {g.Sum(l => l.Cost)} for {Others(g.First(), g.Key.Player, g.Key.Time)} at {g.First().X},{g.First().Y}: {string.Join(", ", g.GroupBy(l => l.Why + ": " + l.What).OrderByDescending(w => w.Sum(l => l.Cost)).Take(5).Select(w => $"{w.Count()} {w.Key}"))}");
        text.AppendLine($"   in the water: {string.Join("/", seaHeld.Select(v => v * 5))} unit seconds");
        if (story) for (int p = 0; p < players; p++) text.AppendLine($"   on the flats, for each half minute of the tide from low water on: {match.Setup.Players[p].Country} {string.Join(" ", Enumerable.Range(0, flats.GetLength(1)).Select(n => flats[p, n]))}");
        if (story) foreach (var t in told) text.AppendLine(t.Text);
        text.AppendLine($"   attacks: {string.Join(", ", Enumerable.Range(0, players).Select(p => told.Where(t => t.Player == p) is var own ? $"{own.Count()} ({own.Count(t => t.Lost > t.Won * 3 / 2)} bad), lost {own.Sum(t => t.Lost)}, destroyed {own.Sum(t => t.Won)}" : ""))}");
        return (losses, text.ToString());

        int Others(Loss at, int p, int time) => losses.Where(l => l.Player != p && l.Tick / (45 * Second) == time && Math.Abs(l.X - at.X) < 200 && Math.Abs(l.Y - at.Y) < 200).Sum(l => l.Cost);

        string Why(int i, UnitType what, EventKind how, out int odds)
        {
            long friends = 0, foes = 0, home = long.MaxValue;
            int side = world.SideOf(player[i]), guns = 0, idlers = 0, shooters = 0;
            for (int o = 0; o < world.Count; o++)
            {
                if (!world.Alive[o]) continue;
                UnitType t = world.TypeOf(o);
                long dx = world.X[o] - x[i], dy = world.Y[o] - y[i], far = dx * dx + dy * dy;
                if (t.IsBuilding && world.Player[o] == player[i]) home = Math.Min(home, far);
                if (t.Damage == 0) continue;
                if (world.Team[o] == side)
                {
                    if (far < near && !t.IsBuilding) friends += t.Cost;
                    if (!t.IsBuilding && !t.Jet && world.Player[o] == player[i] && world.Order[o] == OrderKind.None && world.Aim[o] < 0 && far < 9 * near) idlers += t.Cost;
                }
                else if (far < near) { foes += t.Cost; if (t.IsBuilding) guns += t.Cost; if (world.Types.GunFor(t.Index, what.Index) != null && world.Types.GunFor(what.Index, t.Index) == null) shooters += t.Cost; }
            }
            odds = (int)((friends + what.Cost) * 100 / Math.Max(1, foes));
            bool atHome = home < 110_000L * 110_000;
            if (wasAboard[i] > world.Tick - 5 * Second && wasAboard[i] > 0) return "lost with its transport";
            if (wasTaken[i] > world.Tick - 10 * Second && wasTaken[i] > 0) return "picked up by an enemy aircraft and let fall";
            if (wasCarried[i] > world.Tick - 20 * Second && wasCarried[i] > 0 && (caught[i] || how == EventKind.Drowned)) return "lost with the rig that carried it over the water";
            if (how == EventKind.Drowned) return $"drowned, order {order[i]}, {(atHome ? "at home" : "away")}";
            if (what.Role == Role.GoldTruck) return "truck";
            if (what.OnVent)
            {
                bool again = fell.TryGetValue((x[i], y[i]), out int before) && before > since[i] - 3 * 60 * Second;
                fell[(x[i], y[i])] = world.Tick;
                return world.Tick - since[i] > 2 * 60 * Second ? "extractor" : again ? "extractor, not paid back, where one fell before" : "extractor, not paid back"; // one pays for itself in two minutes
            }
            if (what.IsBuilding) return idlers > 3000 ? "building, with an idle army near" : "building";
            if (what.Role == Role.Scout) return "scout";
            if (what.Jet) return "aircraft";
            if (what.Mover == Mover.Ship) return odds < 60 ? "ship, outnumbered" : "ship";
            if (caught[i]) return $"shot while the sea held it, order {order[i]}, {(atHome ? "at home" : "away")}";
            string place = atHome ? "at home" : "away";
            if (what.Damage == 0) return "helper " + place;
            if (shooters * 2 > foes) return "helpless against its killers " + place;
            if (order[i] is OrderKind.Move or OrderKind.Retreat && !atHome) return "shot in the back, driving away";
            if (!atHome && friends < 1700 && foes > 1000) return "alone among enemies";
            if (!atHome && odds < 60) return guns * 2 > foes ? "too few against guns" : "too few against an army";
            if (idlers > 4000 && atHome) return "at home, others stand idle";
            return odds < 60 ? "outnumbered " + place : "fair fight " + place;
        }
    }
}
