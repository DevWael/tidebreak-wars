using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>
/// Plays a match of computers, keeps its tape and lists what is worth a picture in the trailer: columns and fights on the bottom of the sea, fleets,
/// ships that sit on the flats, units that the sea takes, giants, and what the land does. See docs/trailer.md.
///   dotnet run -c Release --project src/SpeedTest -- trailer 1v1 Admiral from=5009 map="Storm Coast" minutes=26 countries=germany,usa out=FILE
/// </summary>
internal static class TrailerCheck
{
    private readonly record struct Found(string Kind, int Tick, int X, int Z, int Worth, string What);

    public static int Run(string teams, string map, int minutes, BotLevel level, ulong seed, SeaSpeed sea, string[] args)
    {
        string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        string[] countries = (Option("countries") ?? "egypt,russia,usa,iran,france,china,germany,north-korea").Split(',');
        MatchSetup setup = MatchSetup.Teams(seed, map, teams, level) with { Landmarks = true, Giants = true, Wild = !args.Contains("tame"), Sea = sea };
        setup = setup.With([.. setup.Players.Select((_, n) => countries[n % countries.Length])]);
        setup = setup with { Hour = Enum.Parse<DayChoice>(Option("hour") ?? "Day", true), Weather = Enum.Parse<WeatherChoice>(Option("weather") ?? "None", true) };
        MatchState whole = MatchState.Begin(new Match(setup));
        Match match = whole.Match;
        World world = match.World;
        world.KeepEvents = true;
        var chronicle = new Chronicle();
        var found = new List<Found>();
        var fallen = new HashSet<int>();
        while (match.Winner < 0 && world.Tick < minutes * Chronicle.Minute)
        {
            // A state every minute, so that a shot late in the match does not wait for all that was before it.
            if (Option("out") is { } beside && world.Tick >= 4 * Chronicle.Minute && world.Tick % Chronicle.Minute == 0)
            {
                Directory.CreateDirectory(beside + ".states");
                using var zip = new System.IO.Compression.DeflateStream(File.Create($"{beside}.states/{world.Tick}"), System.IO.Compression.CompressionLevel.Fastest);
                zip.Write(whole.Save());
            }
            chronicle.Print(match);
            world.Events.Clear();
            match.Step();
            chronicle.Note(match);
            Look(match, found, fallen);
        }
        Tape tape = Tape.Of(match, chronicle);
        Console.WriteLine($"== {teams} on {map}, seed {seed}: {tape.Ticks / 1200.0:F1} min, winner {match.Winner}");
        foreach (Upheaval one in match.Wild.All) Console.WriteLine($"  wild {one.Kind} place {one.Place}: from tick {one.From} to {one.Until}, at {one.X / 1000},{one.Y / 1000}, sea {Tide.Phase(one.From)}; way {string.Join(" ", one.Way.Where((_, n) => n % Math.Max(1, one.Way.Length / 8) == 0).Select(w => $"{w.X / 1000},{w.Y / 1000}@{w.Tick}"))}; line {string.Join(",", one.Line.Select(v => v / 1000))}");
        if (Option("out") is { } file)
        {
            ReplayHead head = ReplayHead.Of(match, 0, match.Winner < 0 ? ReplayResult.Left : match.Winner == world.SideOf(0) ? ReplayResult.Won : ReplayResult.Lost) with { Match = $"trailer-{seed}", Played = DateTime.UtcNow, Game = "0", Build = ReplayFile.Build };
            File.WriteAllBytes(file, ReplayFile.Pack(head, tape));
        }
        foreach (var kind in found.GroupBy(f => f.Kind))
        {
            // The best of each kind, no two of them near each other.
            var best = new List<Found>();
            foreach (Found one in kind.OrderByDescending(f => f.Worth))
                if (best.Count < 7 && best.All(b => Math.Abs(b.Tick - one.Tick) > 500 || Math.Abs(b.X - one.X) + Math.Abs(b.Z - one.Z) > 200)) best.Add(one);
            foreach (Found one in best) Console.WriteLine($"  {one.Kind,-8} {one.Worth,4} at tick {one.Tick,6} ({one.Tick / 1200}:{one.Tick / 20 % 60:D2} {Tide.Phase(one.Tick)} {Tide.Level(one.Tick) / 1000.0:F1}m) {one.X},{one.Z}: {one.What}");
        }
        return 0;
    }

    private static readonly Dictionary<(int, int), List<int>> _shots = [], _drowned = [];

    private static void Look(Match match, List<Found> found, HashSet<int> fallen)
    {
        World world = match.World;
        (int, int) Square(int i, int size) => (world.X[i] / 1000 / size, world.Y[i] / 1000 / size);
        bool Bottom(int i) => world.Map.Ground[world.Map.CellAt(world.X[i], world.Y[i])] < Tide.FloodLevel - 600;
        foreach (Event one in world.Events)
        {
            if (one.Kind == EventKind.Shot && one.Unit >= 0) Put(_shots, Square(one.Unit, 100), one.Unit);
            if (one.Kind == EventKind.Drowned && one.Unit >= 0) Put(_drowned, Square(one.Unit, 100), one.Unit);
        }
        foreach (Giant giant in world.Giants)
            if (giant.Falls && fallen.Add(giant.Unit) && world.SlotOf(giant.Unit) is >= 0 and var s) found.Add(new("falls", world.Tick, world.X[s] / 1000, world.Y[s] / 1000, 100 + (Bottom(s) ? 50 : 0), world.TypeOf(s).Id));
        if (world.Tick % 100 != 0) return;
        string Names(IEnumerable<int> units) => string.Join(", ", units.GroupBy(i => (world.TypeOf(i).Id, world.Player[i])).OrderByDescending(g => g.Count()).Take(7).Select(g => $"{g.Count()} {g.Key.Id}/{g.Key.Item2}"));
        void Note(string kind, IEnumerable<int> units, int worth) { int[] all = [.. units]; found.Add(new(kind, world.Tick, (int)all.Average(i => world.X[i] / 1000), (int)all.Average(i => world.Y[i] / 1000), worth, Names(all))); }
        int[] alive = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Kind[i] != Mover.Fixed)];
        foreach (var group in alive.Where(i => world.Kind[i] is Mover.Land or Mover.Foot && Bottom(i) && world.IsMoving(i)).GroupBy(i => (Square(i, 70), world.Player[i]))) if (group.Count() > 4) Note("march", group, group.Count());
        foreach (var group in alive.Where(i => world.Kind[i] == Mover.Ship).GroupBy(i => Square(i, 110))) if (group.Count() > 3) Note("fleet", group, group.Count());
        foreach (var group in alive.Where(i => world.Kind[i] == Mover.Ship && Tide.Level(world.Tick) - world.Map.Ground[world.Map.CellAt(world.X[i], world.Y[i])] < 500).GroupBy(i => Square(i, 60))) Note("aground", group, group.Count() * 10 + group.Max(i => world.TypeOf(i).Reach / 1000));
        foreach (var group in alive.Where(i => world.Kind[i] == Mover.Air && world.IsMoving(i)).GroupBy(i => Square(i, 100))) if (group.Count() > 4) Note("air", group, group.Count());
        foreach (List<int> all in _shots.Values)
        {
            int[] ground = [.. all.Where(i => world.Kind[i] != Mover.Ship && world.Kind[i] != Mover.Air && world.Kind[i] != Mover.Fixed && Bottom(i))], ships = [.. all.Where(i => world.Kind[i] == Mover.Ship)];
            if (ground.Length > 8) Note("clash", ground.Distinct(), ground.Length + 5 * ground.Distinct().Count() * ground.Select(i => world.Team[i]).Distinct().Count());
            if (ships.Length > 5) Note("salvo", ships.Distinct(), ships.Length + 5 * ships.Distinct().Count());
        }
        foreach (List<int> all in _drowned.Values) Note("drowned", all, all.Count);
        (int Slot, int Unit)[] giants = [.. world.Giants.Where(g => !g.Falls).Select(g => (world.SlotOf(g.Unit), g.Unit)).Where(g => g.Item1 >= 0)];
        foreach ((int slot, int unit) in giants)
        {
            long nearest = giants.Where(o => o.Unit != unit && world.Team[o.Slot] != world.Team[slot]).Select(o => (long)Math.Sqrt(Math.Pow((world.X[o.Slot] - world.X[slot]) / 1000.0, 2) + Math.Pow((world.Y[o.Slot] - world.Y[slot]) / 1000.0, 2))).DefaultIfEmpty(9999).Min();
            if (nearest < 220) found.Add(new("duel", world.Tick, world.X[slot] / 1000, world.Y[slot] / 1000, (int)(300 - nearest), $"{world.TypeOf(slot).Id}, {nearest} m apart"));
            int with = alive.Count(i => i != slot && Math.Abs(world.X[i] - world.X[slot]) < 120_000 && Math.Abs(world.Y[i] - world.Y[slot]) < 120_000);
            if (world.IsMoving(slot)) found.Add(new(Tide.Level(world.Tick) - world.Map.Ground[world.Map.CellAt(world.X[slot], world.Y[slot])] > 1500 ? "wades" : "walks", world.Tick, world.X[slot] / 1000, world.Y[slot] / 1000, with, $"{world.TypeOf(slot).Id}/{world.Player[slot]} with {with} others"));
        }
        _shots.Clear();
        _drowned.Clear();
    }

    private static void Put(Dictionary<(int, int), List<int>> into, (int, int) where, int unit) { if (!into.TryGetValue(where, out List<int>? list)) into[where] = list = []; list.Add(unit); }
}
