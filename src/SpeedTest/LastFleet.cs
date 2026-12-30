using System.Globalization;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

/// <summary>The last battle of a war for one person: when the ships of whoever leads the others come, how many they are, and how it ends. docs/third-stranger.md</summary>
internal static class LastFleet
{
    // lastfleet N LEVEL [player=beginner|LEVEL] [seed=1] [threads=2] [minutes=45] [before]: "before" lets his fleet come as in 0.26
    public static int Run(string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        (int count, BotLevel start) = (int.Parse(args[0]), Enum.Parse<BotLevel>(args[1], true));
        (string who, int first, int most) = (Word("player", "beginner"), int.Parse(Word("seed", "1")), int.Parse(Word("minutes", "45")));
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Contains("before")) Builder.Unled = (_, _) => true;
        int won = 0, open = 0;
        var harms = new System.Runtime.CompilerServices.ConditionalWeakTable<World, long[]>();
        World.Harmed = (world, by, victim, harm) =>
        {
            if (world.Player[victim] != 0 || !world.TypeOf(victim).IsBuilding || world.Team[by] == 0 || !harms.TryGetValue(world, out long[]? sum)) return;
            sum[world.Kind[by] switch { Mover.Ship => 0, Mover.Air => 1, _ => 2 }] += (long)world.TypeOf(victim).Cost * harm / (world.TypeOf(victim).Health * 100);
        };
        Parallel.For(first, first + count, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "2")) }, seed =>
        {
            MatchSetup setup = Setup(ref seed, start);
            var match = new Match(setup);
            World world = match.World;
            long[] harm = new long[3];                  // what ships, aircraft and all others destroyed of his buildings, in money
            harms.Add(world, harm);
            int leader = setup.Leader, minute = 60 * Tide.TicksPerSecond, near = -1, fell = -1;
            Beginner.Pilot? pilot = null;
            if (who == "beginner") pilot = new Beginner.Pilot(match, 0, (byte)leader, new("sends", 15, 5), new() { LastHit = new int[world.X.Length + 1] }, (ulong)seed);
            else match.StandIn(0, Enum.Parse<BotLevel>(who, true));
            var ships = new int[most / 5 + 1];          // the most of his ships near a building of the person, in every five minutes
            var armies = new List<int>();               // what the army of the leader is worth, every three minutes, in hundreds
            world.KeepEvents = false;
            while (match.Winner < 0 && world.Tick < most * minute)
            {
                pilot?.Think();
                match.Step();
                world.Events.Clear();
                if (fell < 0 && match.Players[0].Out) fell = world.Tick;
                if (world.Tick % (5 * Tide.TicksPerSecond) != 0) continue;
                if (world.Tick % (3 * minute) == 0) armies.Add(Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == leader && world.TypeOf(i) is { IsBuilding: false, Damage: > 0 }).Sum(i => world.TypeOf(i).Cost) / 100);
                int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsBuilding)];
                int here = Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == leader && world.Kind[i] == Mover.Ship && world.TypeOf(i) is { Seats: 0, Dives: 0, Damage: > 0 } type && own.Any(b => Near(world, i, b, type.Range + 6000)));
                if (here > 0 && near < 0) near = world.Tick;
                ref int part = ref ships[world.Tick / (5 * minute)];
                part = Math.Max(part, here);
            }
            if (match.Winner == 0) Interlocked.Increment(ref won); else if (match.Winner < 0) Interlocked.Increment(ref open);
            string Time(int tick) => tick < 0 ? "never" : $"{tick / (double)minute:F1}";
            Console.WriteLine($"F seed={seed} against={string.Join('/', setup.Players.Where(p => p.Side == 1).Select(p => p.Computer))} sea={setup.Sea} second={Time(world.Map.Clock.Still ? -1 : world.Map.Clock.TicksUntil(TidePhase.Flood, 0) + world.Map.Clock.Cycle)} ships={Time(near)} most={string.Join(' ', ships)} army={string.Join(' ', armies)} out={Time(fell)} by={string.Join('/', harm)} winner={match.Winner} minutes={Time(world.Tick)}");
        });
        Console.WriteLine($"{count} last battles of a war on {start}, for {who}{(args.Contains("before") ? ", as before" : "")}: won {won}, open {open}, lost {count - won - open}");
        World.Harmed = null;
        return 0;
    }

    private static bool Near(World world, int a, int b, long far) { long x = world.X[a] - world.X[b], y = world.Y[a] - world.Y[b]; return x * x + y * y < far * far; }

    private static MatchSetup Setup(ref int seed, BotLevel start)
    {
        for (int turn = seed; ; turn += 1000)
        {
            TidebreakWars.Conquest.War war = TidebreakWars.Conquest.War.Begin((ulong)turn * 7919, Country.All[turn % Country.All.Count].Id, start);
            var dice = new Random(turn);
            for (int n = 0; n < 60 && !war.Over && !war.IsLast; n++) { war.Choose(Best(war)); war.Finish(dice.NextDouble() < 0.7); }
            if (war.Over || !war.IsLast || war.LevelNow != start) continue;
            war.Choose(Best(war));
            return war.Setup();
        }
        static int Best(TidebreakWars.Conquest.War war) => Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null).MaxBy(r => war.Gains(r).Length);
    }
}
