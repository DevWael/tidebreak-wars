using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// What happens between minute 5 and minute 15: the usual match, computer against computer, as the game itself sets it up.
/// Writes a row for each match and half minute; tools/middle.py reads them. See docs/middle-game.md.
/// middle 1v1 [matches] [level] [from=1] [minutes=60] [threads=3] [seafrom=0] [with=THOUGHTS] [table=FILE] map="Storm Coast"
/// </summary>
internal static class Middle
{
    private const int Second = Tide.TicksPerSecond, Row = 30 * Second;
    private const long Near = 90_000;           // mm: who is this near to a building of the enemy attacks it
    private const int Party = 1500;             // what an attack is worth at least

    public static int Show(string map, SeaSpeed sea, string teams, int matches, BotLevel level, string[] args)
    {
        string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Said("from", "1"), CultureInfo.InvariantCulture);
        int minutes = int.Parse(Said("minutes", "60"), CultureInfo.InvariantCulture);
        int begins = int.Parse(Said("seafrom", "0"), CultureInfo.InvariantCulture);
        if (Said("with", "") is { Length: > 0 } has) Builder.ThinksOf = (_, _) => (Thought)int.Parse(has, CultureInfo.InvariantCulture);
        if (args.Contains("story")) Story = TextWriter.Synchronized(Console.Out);
        // setups: only who plays where, to count by start places and unions
        if (args.Contains("setups")) { for (int n = 0; n < matches; n++) { MatchSetup one = Setup(map, sea, teams, level, from + (ulong)n); Console.WriteLine($"{map}\t{one.Seed}\t{string.Join(' ', one.Players.Select(p => $"{p.Side}:{p.Start + 1}:{p.Union}:{p.Country}"))}"); } return 0; }
        // falls: how the first main buildings fell early, and what the friend did
        if (args.Contains("falls")) { var tales = new string[matches]; Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "3"), CultureInfo.InvariantCulture) }, n => tales[n] = Falls.Tell(Setup(map, sea, teams, level, from + (ulong)n) with { SeaFrom = begins })); foreach (string tale in tales) Console.WriteLine(tale); return 0; }
        var rows = new List<string>[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "3"), CultureInfo.InvariantCulture) }, n => rows[n] = Play(Setup(map, sea, teams, level, from + (ulong)n) with { SeaFrom = begins }, minutes));
        string[] all = [.. rows.SelectMany(r => r)];
        if (Said("table", "") is { Length: > 0 } file) File.WriteAllLines(file, all); else foreach (string row in all) Console.WriteLine(row);
        return 0;
    }

    /// <summary>The match as START makes it when nobody changes anything, with a computer in the place of the player.</summary>
    internal static MatchSetup Setup(string map, SeaSpeed sea, string teams, BotLevel level, ulong seed)
    {
        MatchSetup setup = MatchSetup.Teams(seed, map, teams, level);
        // look=egypt,usa from=3: the same match as tools/look.sh shows with --teams and --countries
        if (Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("look="))?[5..] is { } two) return setup.With(two.Split(',')) with { Sea = sea };
        var dice = new Random((int)seed * 7919 + 26);
        Union union = Country.All[dice.Next(Country.All.Count)].Union;
        Country[] own = [.. Country.All.Where(c => c.Union == union)], theirs = [.. Country.All.Where(c => c.Union != union)];
        dice.Shuffle(own); dice.Shuffle(theirs);
        int half = setup.Players.Length / 2;
        int[] row = half == 1 ? (Pairs.GetValueOrDefault(map) ?? [[1, 2]]) is var pairs ? pairs[dice.Next(pairs.Length)] : [] : [.. Enumerable.Range(0, 4).Select(n => (Rows[map][seed % (ulong)Rows[map].Length] - 1 + n) % MapFile.PlacesOf(map) + 1)];
        if (dice.Next(2) == 1) row = [.. row[half..], .. row[..half]];
        return setup with
        {
            Sea = sea, Landmarks = MapFile.PlacesOf(map) > 2, Boons = true, Giants = true, Wild = WildPlan.IsThere(map),
            Players = [.. setup.Players.Select((p, i) => p with { Country = (i < half ? own[i] : theirs[i - half]).Id, Start = row[i] - 1 })],
        };
    }

    // The neighbours that the game gives to a small match: MatchChoice.Starts.cs.
    private static readonly Dictionary<string, int[][]> Pairs = new() { ["Storm Coast"] = [[2, 3], [3, 4], [4, 5], [5, 6]], ["Salt Coast"] = [[4, 5], [6, 7]], ["Great Delta"] = [[3, 4], [5, 6], [7, 8]] };
    private static readonly Dictionary<string, int[]> Rows = new() { ["Storm Coast"] = [2, 4], ["Salt Coast"] = [3, 6, 8], ["Great Delta"] = [2, 8] };

    /// <summary>seafrom=240: the second of the normal tide at which the matches of this and some other modes begin.</summary>
    internal static readonly int Begins = int.Parse(Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("seafrom="))?[8..] ?? "0", CultureInfo.InvariantCulture);

    /// <summary>With the word story: what the stronger one is about to do.</summary>
    private static TextWriter? Story;

    private static List<string> Play(MatchSetup setup, int minutes)
    {
        var rows = new List<string>();
        var match = new Match(setup);
        World world = match.World;
        world.KeepEvents = true;
        int sides = world.Sides;
        int[] lost = new int[sides], fell = new int[sides], drowned = new int[sides];
        int attack = -1, second = -1, great = -1, shots = 0, vents = 0, places = 0;
        bool fallen = false;
        string name = $"{setup.Map}\t{setup.Players.Length / 2}v{setup.Players.Length / 2}\t{setup.Players[0].Computer}\t{setup.Seed}";
        while (match.Winner < 0 && world.Tick < minutes * 60 * Second)
        {
            match.Step();
            foreach (Event e in world.Events)
            {
                if (e.Kind == EventKind.Shot) shots++;
                if (e.Kind is EventKind.VentTaken) vents++;
                if (e.Kind is EventKind.PlaceTaken) places++;
                if (e.Kind == EventKind.Unfolded && second < 0) second = world.Tick;
                if (e.Kind is EventKind.GiantWakes or EventKind.PowerBuilt && great < 0) great = world.Tick;
                if (e.Kind is not (EventKind.Destroyed or EventKind.Drowned) || e.Unit < 0 || e.Unit >= world.Count) continue;
                UnitType type = world.TypeOf(e.Unit);
                (type.IsBuilding ? fell : e.Kind == EventKind.Drowned ? drowned : lost)[world.Team[e.Unit]] += type.Cost;
            }
            world.Events.Clear();
            if (Story != null && !fallen && Enumerable.Range(0, setup.Players.Length).Any(match.IsCollapsing))
            {
                fallen = true;
                int player = Enumerable.Range(0, setup.Players.Length).First(match.IsCollapsing);
                Story.WriteLine($"{setup.Seed} tick {world.Tick}: the base of player {player} blows up: " + string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.TypeOf(i).IsBuilding).Select(i => $"{world.TypeOf(i).Id}({world.X[i] / 1000},{world.Y[i] / 1000})")));
            }
            if (attack < 0 && world.Tick % Second == 0) for (int side = 0; side < sides; side++) if (Before(world, side) >= Party) { attack = world.Tick; break; }
            if (world.Tick % Row != 0 && match.Winner < 0) continue;
            long[] army = new long[sides], built = new long[sides], away = new long[sides], money = new long[sides], income = new long[sides];
            int[] cores = new int[sides], bases = new int[sides];
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.IsCopy(i)) continue;
                UnitType type = world.TypeOf(i);
                int side = world.Team[i];
                if (type.IsBuilding) { built[side] += type.Cost; if (type.IsCore) cores[side]++; if (type.Role == Role.Command) bases[side]++; continue; }
                if (type.Damage == 0) continue;
                army[side] += type.Cost;
                if (!world.Map.InBase(side, world.CellOf(i))) away[side] += type.Cost;
            }
            for (int p = 0; p < setup.Players.Length; p++) { int side = world.SideOf(p); money[side] += match.Players[p].Money; income[side] += match.Players[p].Income; }
            if (Story != null && army.Max() > 3 * army.Min() && world.Tick > 8 * 60 * Second)
            {
                int ahead = army[0] > army[1] ? 0 : 1;
                for (int p = 0; p < setup.Players.Length; p++) if (setup.Players[p].Side == ahead && match.BuilderOf(p) is { } b) Story.WriteLine($"{setup.Seed} {world.Tick / 1200.0:F1} {world.Map.Clock.Phase(world.Tick)} {army[ahead] / 1000}k:{army[1 - ahead] / 1000}k cores {cores[1 - ahead]} money {match.Players[p].Money} {(b.IsEnding ? "ENDS " : "")}{b.Plans}");
            }
            string Both<T>(T[] of) => string.Join('\t', of);
            rows.Add($"{name}\t{world.Tick / Second}\t{match.Winner}\t{world.Map.Clock.Phase(world.Tick)}\t{Both(army)}\t{Both(built)}\t{Both(away)}\t{Both(money)}\t{Both(income)}\t{Both(cores)}\t{Both(bases)}\t{Both(lost)}\t{Both(fell)}\t{Both(drowned)}\t{shots}\t{vents}\t{places}\t{attack / Second}\t{second / Second}\t{great / Second}");
            Array.Clear(lost); Array.Clear(fell); Array.Clear(drowned);
            shots = vents = places = 0;
        }
        return rows;
    }

    /// <summary>What the units of a side are worth that stand before a building of an enemy.</summary>
    private static int Before(World world, int side)
    {
        int sum = 0;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Team[i] != side || world.TypeOf(i) is not { IsBuilding: false, Damage: > 0 } type) continue;
            for (int b = 0; b < world.Count; b++)
            {
                if (!world.Alive[b] || world.Team[b] == side || !world.TypeOf(b).IsBuilding) continue;
                long dx = world.X[i] - world.X[b], dy = world.Y[i] - world.Y[b];
                if (dx * dx + dy * dy < Near * Near) { sum += type.Cost; break; }
            }
        }
        return sum;
    }
}
