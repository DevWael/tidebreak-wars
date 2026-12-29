using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// What the character of each commander is worth, and whether one can tell it: each country plays the same matches twice against computers
/// without a character, once with its own and once without. It writes a row for each match, with who won and what the other side saw of it:
/// what was built, when and where it attacked, with what and at which water. tools/characters.py reads the rows.
/// </summary>
internal static class Characters
{
    private const int Second = Tide.TicksPerSecond, Quiet = 40 * Second;
    private const long SamePlace = 120_000L * 120_000;

    /// <summary>What hits buildings of the enemy at one place, without a long pause.</summary>
    private sealed class Strike
    {
        public int Begun, Last, Cell;
        public bool Earner;
        public readonly Dictionary<(int, int), int> Who = []; // unit and generation, and its type
    }

    private sealed class Watch
    {
        public int Player;
        public readonly List<Strike> Strikes = [];
        public readonly long[] Built = new long[10];
        public int Scouts, Lost;
        public List<int> Vents = [];                // its extractors, by their ids
    }

    private static readonly string[] Kinds = ["heavy", "light", "foot", "hover", "ship", "air", "far", "guns", "earners", "all"];
    private static readonly string[] Facts = ["first", "strikes", "worth", "largest", "land", "float", "sea", "sky", "ebb", "rising", "flood", "falling", "beside", "lasts", "earner", "scouts", .. Kinds.SkipLast(1).Select(k => "b_" + k), "vents", "lost"];

    public static int Show(string map, BotLevel level, int matches, SeaSpeed sea, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int minutes = int.Parse(Said("minutes") ?? "60"), begin = int.Parse(Said("from") ?? "0");
        int[] until = [.. (Said("until") ?? "10,60").Split(',').Select(int.Parse)];
        Character[] table = [.. Said("table") is { } file ? Character.Read(File.ReadAllText(file)) : Character.All];
        // counters=FILE: whoever plays against a commander fights as the row of that commander says there: somebody who knows him and uses it.
        Character[] counters = Said("counters") is { } known ? Character.Read(File.ReadAllText(known)) : [];
        string[] only = Said("only")?.Split(',') ?? [.. Country.All.Select(c => c.Id)], halves = (Said("half") ?? "without,with").Split(',');
        string teams = Said("teams") ?? "1v1";
        var watches = new System.Runtime.CompilerServices.ConditionalWeakTable<World, Watch>();
        var players = new System.Runtime.CompilerServices.ConditionalWeakTable<MatchSetup, Tuple<int, Character, Character>>();
        Builder.CharacterFor = (match, player) => !players.TryGetValue(match.Setup, out var with) ? Character.None : with.Item1 == player ? with.Item2 : with.Item3;
        World.Harmed = (world, by, victim, _) => { if (watches.TryGetValue(world, out Watch? watch) && world.Player[by] == watch.Player && world.TypeOf(victim).IsBuilding && world.TypeOf(victim).Tab != Tab.None) Note(watch, world, by, victim); };
        var list = (from m in Enumerable.Range(begin, matches) from half in halves from country in only select (m, half, country)).ToArray();
        var rows = new string[list.Length];
        Parallel.For(0, list.Length, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") }, n => rows[n] = Play(list[n].m, list[n].half, list[n].country));
        World.Harmed = null;
        Builder.CharacterFor = null;
        string head = "map,level,rich,country,half,match,won,minutes," + string.Join(',', until.SelectMany(u => Facts.Select(f => $"{f}_{u}")));
        if (Said("to") is { } to) File.WriteAllLines(to, rows.Prepend(head)); else foreach (string row in rows.Prepend(head)) Console.WriteLine(row);
        return 0;

        string Play(int m, string half, string id)
        {
            Country me = Country.Find(id)!;
            Country[] others = [.. Country.All.Where(c => c.Union != me.Union)];
            int[] sizes = [.. teams.Split('v').Select(int.Parse)];
            int own = m % 2 == 0 ? 0 : sizes[0];        // from both ends of the map
            int seed = m / 2 + 1, turn = m / 2;
            MatchSetup setup = MatchSetup.Teams((ulong)seed, map, teams, level) with { Sea = sea, UnlimitedMoney = args.Contains("rich"), Landmarks = args.Contains("places") };
            int next = 0;
            setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = n == own ? id : others[(turn + next++) % others.Length].Id })] };
            if (args.Contains("war")) (setup, own) = (Battle(m, id, level), 1);
            if (half == "with") players.Add(setup, new(own, Character.In(table, setup.Players[own]), Character.In(counters, setup.Players[own])));
            var match = new Match(setup);
            World world = match.World;
            var watch = new Watch { Player = own };
            watches.Add(world, watch);
            var cells = new List<string>();
            List<string>? paths = Said("paths") == null ? null : Ground(world.Map);
            int asked = 0;
            while (match.Winner < 0 && world.Tick < minutes * 60 * Second && !match.IsOut(own < 0 ? 0 : setup.Players[own].Side))
            {
                match.Step();
                if (world.Tick % 10 == 0) Count(watch, world);
                if (paths != null && world.Tick % Second == 0) Where(paths, world, own);
                if (asked < until.Length && world.Tick == until[asked] * 60 * Second) { cells.AddRange(Tell(watch, world)); asked++; }
            }
            for (; asked < until.Length; asked++) cells.AddRange(Tell(watch, world));
            watches.Remove(world);
            if (paths != null) File.WriteAllLines($"{Said("paths")}/{id}-{half}-{m}.txt", paths);
            string won = match.Winner < 0 && !match.IsOut(setup.Players[own].Side) ? "0.5" : match.Winner == setup.Players[own].Side ? "1" : "0";
            return string.Join(',', [map, level.ToString(), args.Contains("rich") ? "1" : "0", id, half, m.ToString(), won, (world.Tick / 60.0 / Second).ToString("F1", CultureInfo.InvariantCulture), .. cells]);
        }
    }

    /// <summary>war: a battle of the war for the coast after some rounds, in which this commander is the enemy, against a computer in place of the player.</summary>
    private static MatchSetup Battle(int m, string id, BotLevel level)
    {
        for (ulong seed = (ulong)m * 1000 + 1; ; seed++)
        {
            var war = TidebreakWars.Conquest.War.Begin(seed, Country.All.First(c => c.Union != Country.Find(id)!.Union).Id, level);
            for (int round = 0; round < 4 && !war.Over; round++)
                foreach (int region in TidebreakWars.Conquest.Coast.Regions.Select(r => r.Number))
                {
                    if (!war.Choose(region)) continue;
                    MatchSetup setup = war.Setup();
                    if (setup.Players[1].Country == id && setup.Players[1].Computer == level) return setup with { Players = [setup.Players[0] with { Computer = level }, setup.Players[1]] };
                    war.Finish(round % 3 != 1);
                    break;
                }
        }
    }

    /// <summary>paths=FOLDER: where everybody of the commander who can fight was, each second, for tools/characters.py draw.</summary>
    private static void Where(List<string> paths, World world, int own)
    {
        for (int i = 0; i < world.Count; i++)
        {
            UnitType type = world.TypeOf(i);
            if (!world.Alive[i] || type.IsBuilding ? world.Tick % (60 * Second) != 0 || !world.Alive[i] || type.Tab == Tab.None : world.Player[i] != own || type.Damage == 0) continue;
            paths.Add($"{(type.IsBuilding ? "b" : "u")} {world.Tick / Second} {world.IdOf(i)} {world.X[i] / 1000} {world.Y[i] / 1000} {(world.Player[i] == own ? 1 : 0)} {type.Mover} {type.Cost}");
        }
    }

    private static List<string> Ground(Map map) => [$"map {map.Wide} {map.High} {Map.CellSize / 1000}", .. Enumerable.Range(0, map.High / 2).Select(row => "g " + string.Join(' ', Enumerable.Range(0, map.Wide / 2).Select(x => map.Ground[row * 2 * map.Width + x * 2] / 100)))];

    private static void Note(Watch watch, World world, int by, int victim)
    {
        int cell = world.CellOf(victim), tick = world.Tick;
        Strike? at = null;
        for (int n = watch.Strikes.Count - 1; n >= 0 && at == null; n--) if (tick - watch.Strikes[n].Last < Quiet && world.Map.Between(watch.Strikes[n].Cell, cell) < SamePlace) at = watch.Strikes[n];
        if (at == null) watch.Strikes.Add(at = new() { Begun = tick, Cell = cell, Earner = world.TypeOf(victim).OnVent });
        at.Last = tick;
        at.Who[(by, world.Generation[by])] = world.Type[by];
    }

    private static void Count(Watch watch, World world)
    {
        List<int> vents = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == watch.Player && world.TypeOf(i).OnVent).Select(world.IdOf)];
        watch.Lost += watch.Vents.Except(vents).Count();
        watch.Vents = vents;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Player[i] != watch.Player || world.Born[i] < world.Tick - 10 || world.Born[i] >= world.Tick || world.Born[i] == 0 || world.IsCopy(i)) continue;
            UnitType type = world.TypeOf(i);
            if (type.Role == Role.Scout) watch.Scouts++;
            if (type.OnVent) { watch.Built[8]++; continue; }
            if (type.Tab == Tab.Defences) { watch.Built[7] += type.Cost; continue; }
            if (type.IsBuilding || type.Damage == 0) continue;
            watch.Built[9] += type.Cost;
            watch.Built[type.Mover switch { Mover.Air => 5, Mover.Ship => 4, Mover.Foot => 2, Mover.Hover => 3, _ => type.Armour == Armour.Heavy ? 0 : 1 }] += type.Cost;
            if (type.Range >= 74_000 && type.Mover != Mover.Air) watch.Built[6] += type.Cost;
        }
    }

    private static IEnumerable<string> Tell(Watch watch, World world)
    {
        Catalogue types = world.Types;
        // One stray shot is no attack.
        var strikes = watch.Strikes.Select(s => (Strike: s, Worth: s.Who.Values.Sum(t => types[t].Cost))).Where(s => s.Worth >= 700).ToArray();
        double all = Math.Max(1, strikes.Sum(s => s.Worth)), count = Math.Max(1, strikes.Length), time = world.Tick / 60.0 / Second, built = Math.Max(1, watch.Built[9]);
        double By(Func<Mover, bool> mover) => strikes.Sum(s => s.Strike.Who.Values.Where(t => mover(types[t].Mover)).Sum(t => types[t].Cost)) / all;
        double At(TidePhase phase) => strikes.Count(s => world.Map.Clock.Phase(s.Strike.Begun) == phase) / count;
        double[] facts =
        [
            strikes.Length == 0 ? time : strikes[0].Strike.Begun / 60.0 / Second, strikes.Length / time * 10, all / count, strikes.Length == 0 ? 0 : strikes.Max(s => s.Worth),
            By(m => m is Mover.Land or Mover.Foot), By(m => m == Mover.Hover), By(m => m == Mover.Ship), By(m => m == Mover.Air), At(TidePhase.Ebb), At(TidePhase.Rising), At(TidePhase.Flood), At(TidePhase.Falling),
            strikes.Count(s => strikes.Any(o => o.Strike != s.Strike && Math.Abs(o.Strike.Begun - s.Strike.Begun) < 60 * Second && world.Map.Between(o.Strike.Cell, s.Strike.Cell) >= SamePlace)) / count,
            strikes.Length == 0 ? 0 : strikes.Average(s => s.Strike.Last - s.Strike.Begun) / (double)Second, strikes.Count(s => s.Strike.Earner) / count, watch.Scouts / time * 10,
            .. watch.Built[..7].Select(b => b / built), watch.Built[7] / (built + watch.Built[7]), watch.Built[8] / time * 10, watch.Vents.Count, watch.Lost,
        ];
        return facts.Select(f => f.ToString("0.###", CultureInfo.InvariantCulture));
    }
}
