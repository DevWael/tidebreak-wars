using System.Text;
using TidebreakWars.Rules;

/// <summary>
/// What each start place of a big map is worth: whole matches in which the countries take turns over all start places, so that
/// the land is measured and not the country. It also tells how each start gets on: money by source, vents, places and army over
/// time, when it is attacked first and by whom, and who brings it down.
/// </summary>
internal static class StartCheck
{
    private static readonly int[] Minutes = [3, 6, 10, 14, 18, 24, 30];
    private static readonly Source[] Sources = [Source.Vents, Source.Gold, Source.Oil, Source.Salvage, Source.Places];

    private sealed class Row
    {
        public ulong Seed;
        public int Start, Side, First = -1, FirstBy = -1, FellBy = -1;
        public int Fell = int.MaxValue;
        public bool Won;
        public double Place;
        public string Country = "";
        public readonly int[] Army = new int[Minutes.Length], Vents = new int[Minutes.Length], Held = new int[Minutes.Length];
        public readonly int[,] From = new int[Minutes.Length, Sources.Length];
        public readonly bool[] There = new bool[Minutes.Length];
        public readonly int[] Worth = new int[Minutes.Length], Guns = new int[Minutes.Length]; // what the army cost, in thousands, and how many defences stand
        public readonly long[] By = new long[4], Side8 = new long[8]; // enemies near the base: walking and driving, hovering, on ships, flying; and from where, clockwise from the north
        public string Where = ""; // which vents and places it held at minute 10, by name
    }

    /// <param name="without">Units and buildings that nobody can make: shows whether they are the reason.</param>
    /// <param name="seats">Only these start places, each for himself.</param>
    /// <param name="teams">"4" and "8": so many, each for himself. "2v2" and "4v4": allies on places in a row.</param>
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, SeaSpeed sea, bool landmarks, ulong from, int threads, string? file, int[]? seats, string[]? without, bool harbour)
    {
        int places = MapFile.Plan(map).Starts.Length;
        if (seats != null) teams = $"{seats.Length}";
        string form = int.TryParse(teams, out int count) ? string.Join('v', Enumerable.Repeat(1, count)) : teams;
        var rows = new Row[matches][];
        var ticks = new int[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => rows[n] = Play(n, out ticks[n]));

        Row[] all = [.. rows.SelectMany(r => r)];
        if (file != null)
            File.AppendAllLines(file, all.Select(r => string.Join('\t', map, teams, (landmarks ? "places" : "plain") + (harbour ? "+harbour" : ""), r.Seed, r.Start + 1, r.Country, r.Won ? 1 : 0, r.Place.ToString("F1"), r.Fell == int.MaxValue ? "-" : $"{r.Fell / 1200.0:F1}", r.FellBy + 1, r.First < 0 ? "-" : $"{r.First / 1200.0:F1}", r.FirstBy + 1,
                string.Join(';', Minutes.Select((m, k) => r.There[k] ? $"{m}:{r.Army[k]}/{r.Worth[k]}/{r.Guns[k]}:{r.Vents[k]}:{r.Held[k]}:{string.Join(':', Enumerable.Range(0, Sources.Length).Select(s => r.From[k, s]))}" : $"{m}:-")), r.Where)));

        Console.WriteLine($"{map}, {teams}, {(landmarks ? "with" : "without")} places{(harbour ? ", king of the harbour" : "")}, {level}, {sea} sea, seeds {from} to {from + (ulong)matches - 1}: finished {rows.Count(r => r.Any(x => x.Won))} of {matches}, {ticks.Average() / 1200:F0} min on average");
        Console.WriteLine($"  {"start",-6}{"wins",9}{"place",7}{"falls",7}{"attacked",10}  first by      brought down by");
        for (int s = 0; s < places; s++)
        {
            Row[] own = [.. all.Where(r => r.Start == s)];
            if (own.Length == 0) continue;
            string By(Func<Row, int> of) => string.Join(" ", own.Select(of).Where(b => b >= 0).GroupBy(b => b).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key + 1}:{g.Count()}"));
            Console.WriteLine($"  {s + 1,-6}{own.Count(r => r.Won),4} of {own.Length,-3}{own.Average(r => r.Place),5:F1}{own.Select(r => r.Fell == int.MaxValue ? 99 : r.Fell / 1200.0).Order().ElementAt(own.Length / 2),7:F0}{own.Select(r => r.First < 0 ? 99 : r.First / 1200.0).Order().ElementAt(own.Length / 2),10:F0}  {By(r => r.FirstBy),-14}{By(r => r.FellBy)}");
        }
        for (int s = 0; s < places; s++)
        {
            Row[] own = [.. all.Where(r => r.Start == s)];
            if (own.Length == 0) continue;
            string Share(Func<Row, long[]> of, string[] names) => string.Join(" ", names.Select((name, n) => $"{name} {100.0 * own.Sum(r => of(r)[n]) / Math.Max(1, own.Sum(r => of(r).Sum())):F0}%"));
            Console.WriteLine($"  enemies at base {s + 1}: {own.Sum(r => r.By.Sum()) / own.Length,5} a match; {Share(r => r.By, ["land", "hover", "ships", "air"])}; from {Share(r => r.Side8, ["N", "NE", "E", "SE", "S", "SW", "W", "NW"])}");
        }
        Console.WriteLine($"  on average of those still there: army, its worth, defences / vents / places, then money so far from {string.Join(", ", Sources).ToLowerInvariant()}");
        for (int s = 0; s < places; s++)
        {
            var line = new StringBuilder($"  {s + 1,-3}");
            for (int k = 0; k < Minutes.Length; k++)
            {
                Row[] own = [.. all.Where(r => r.Start == s && r.There[k])];
                if (own.Length == 0) continue;
                line.Append($" | {Minutes[k]} min {own.Average(r => r.Army[k]):F0} {own.Average(r => r.Worth[k]) / 1000:F0}k {own.Average(r => r.Guns[k]):F0}/{own.Average(r => r.Vents[k]):F1}/{own.Average(r => r.Held[k]):F1} {string.Join(" ", Enumerable.Range(0, Sources.Length).Select(q => $"{own.Average(r => r.From[k, q]) / 1000:F1}"))}");
            }
            Console.WriteLine(line);
        }
        for (int s = 0; s < places; s++)
        {
            Row[] own = [.. all.Where(r => r.Start == s && r.There[2])];
            if (own.Length > 0) Console.WriteLine($"  {s + 1} holds at 10 min: {string.Join(", ", own.SelectMany(r => r.Where.Split(", ", StringSplitOptions.RemoveEmptyEntries)).GroupBy(w => w).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key} {100 * g.Count() / own.Length}%"))}");
        }
        return 0;

        Row[] Play(int n, out int end)
        {
            ulong seed = from + (ulong)n;
            // By the seed and not by the number of the match, so that rounds can be split and put together again.
            int turn = (int)(seed % 100_000);
            MatchSetup plain = MatchSetup.Teams(seed, map, form, level);
            int players = plain.Players.Length;
            IReadOnlyList<Country> lands = Country.All;
            int Seat(int p) => seats != null ? seats[(p + turn) % players] : plain.Players[^1].Side == players - 1
                ? ((p + turn / 2) % players * places / players + turn) % places                 // each for himself, as far apart as the rules put them
                : (turn / 2 + (p + turn % 2 * (players / 2)) % players) % places;               // allies in a row, and the sides change
            var match = new Match(plain with { Sea = sea, Forbidden = without, Landmarks = landmarks, Harbour = harbour, Players = [.. plain.Players.Select((p, i) => p with { Start = Seat(i), Country = lands[(turn / 2 + turn / 20 + Seat(i) * 3) % lands.Count].Id })] });
            World world = match.World;
            Row[] result = [.. match.Players.Select((_, p) => new Row { Seed = seed, Start = world.StartOf(p), Side = world.SideOf(p), Country = match.Setup.Players[p].Country! })];
            var near = new int[players, players]; // who stood last at whose base
            while (match.Winner < 0 && world.Tick < minutes * 1200)
            {
                match.Step();
                if (world.Tick % 100 == 0) Look();
                for (int p = 0; p < players; p++)
                {
                    if (result[p].Fell < int.MaxValue || !match.Players[p].Out) continue;
                    result[p].Fell = world.Tick;
                    int most = Enumerable.Range(0, players).MaxBy(q => near[q, p]);
                    if (near[most, p] > 0) result[p].FellBy = world.StartOf(most);
                }
                int k = Array.IndexOf(Minutes, world.Tick / 1200);
                if (world.Tick % 1200 != 0 || k < 0) continue;
                for (int p = 0; p < players; p++)
                {
                    if (match.Players[p].Out) continue;
                    result[p].There[k] = true;
                    result[p].Army[k] = match.ArmySize(p);
                    for (int i = 0; i < world.Count; i++)
                    {
                        if (!world.Alive[i] || world.Player[i] != p) continue;
                        UnitType type = world.TypeOf(i);
                        if (type.IsBuilding && type.Damage > 0) result[p].Guns[k]++;
                        else if (!type.IsBuilding && type.Damage > 0) result[p].Worth[k] += type.Cost * world.Health[i] / Math.Max(1, type.Health * 100);
                    }
                    int[] vents = [.. Enumerable.Range(0, world.Map.Vents.Length).Where(v => match.Extractors[v] is >= 0 and var at && world.Player[at] == p)];
                    Landmark[] held = [.. match.Landmarks.Where(l => l.Owner == p)];
                    (result[p].Vents[k], result[p].Held[k]) = (vents.Length, held.Length);
                    for (int q = 0; q < Sources.Length; q++) result[p].From[k, q] = match.Players[p].EarnedFrom(Sources[q]);
                    if (k == 2) result[p].Where = string.Join(", ", vents.Select(v => world.Map.Vents[v].Name).Concat(held.Select(l => l.Name)));
                }
            }
            end = world.Tick;
            for (int p = 0; p < players; p++)
            {
                result[p].Won = match.Winner == world.SideOf(p);
                (int, int) Strength(int side) => (Enumerable.Range(0, players).Where(q => world.SideOf(q) == side).Max(q => result[q].Fell), Enumerable.Range(0, players).Where(q => world.SideOf(q) == side).Sum(match.ArmySize));
                result[p].Place = 1 + Enumerable.Range(0, world.Sides).Count(side => side != world.SideOf(p) && Strength(side).CompareTo(Strength(world.SideOf(p))) > 0);
            }
            return result;

            // Every five seconds: how many armed units of each player stand near the buildings of another side.
            void Look()
            {
                int[] buildings = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i) is { IsBuilding: true, OnVent: false })];
                var there = new int[players, players];
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || world.TypeOf(i) is not { IsBuilding: false, Damage: > 0, Jet: false }) continue;
                    int at = Array.FindIndex(buildings, b => world.Team[b] != world.Team[i] && world.DistanceBetween(b, i) < 90_000L * 90_000);
                    if (at < 0) continue;
                    int foe = world.Player[buildings[at]], home = world.Map.Home(world.StartOf(foe), Mover.Land);
                    there[world.Player[i], foe]++;
                    if (result[foe].Fell < int.MaxValue) continue;
                    result[foe].By[world.Kind[i] switch { Mover.Hover => 1, Mover.Ship => 2, Mover.Air => 3, _ => 0 }]++;
                    double turn = Math.Atan2(world.X[i] - world.Map.CentreX(home), world.Map.CentreY(home) - world.Y[i]) / Math.PI * 4;
                    result[foe].Side8[((int)Math.Round(turn) + 8) % 8]++;
                }
                for (int q = 0; q < players; q++)
                    for (int p = 0; p < players; p++)
                    {
                        if (there[q, p] >= 4 && result[p].First < 0) (result[p].First, result[p].FirstBy) = (world.Tick, world.StartOf(q));
                        near[q, p] = near[q, p] * 9 / 10 + there[q, p] * 10; // the last minute counts most
                    }
            }
        }
    }
}
