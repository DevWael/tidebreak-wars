using TidebreakWars.Rules;

/// <summary>
/// What a main tank is worth in the hand of a player: two armies for the same money drive at each other on open ground, each fight from both sides.
/// An army is a mixture, in percent of the money: fronts 12000 "bulwark:40 thunderhead:60" "thunderhead:100" "mule:100" units=FILE. Every army meets
/// every other. Who is hard and has a short gun starts in front, guns start behind. docs/main-tanks.md.
/// </summary>
internal static class Fronts
{
    public static int Show(int money, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        Catalogue types = Said("units") == null && Said("guns") == null ? Catalogue.Standard
            : new Catalogue(Said("units") is { } units ? File.ReadAllText(units) : Catalogue.BuiltIn("units.csv"), Catalogue.BuiltIn("damage.csv"), Said("guns") is { } guns ? File.ReadAllText(guns) : null);
        string[] armies = [.. args.Where(a => a.Contains(':'))];
        int rounds = int.Parse(Said("rounds") ?? "12");
        var left = new double[armies.Length, armies.Length];
        Parallel.For(0, armies.Length * armies.Length * rounds, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") }, n =>
        {
            int a = n / rounds / armies.Length, b = n / rounds % armies.Length;
            if (a >= b) return;
            double score = Fight(types, money, armies[a], armies[b], (ulong)(n % rounds / 2 + 1), n % 2 == 1) / rounds;
            lock (left) { left[a, b] += score; left[b, a] -= score; }
        });
        Console.WriteLine($"{money} each: what is left of the army of the row less what is left of the one of the column, in percent, {rounds} fights");
        Console.WriteLine($"{"",-36}" + string.Concat(armies.Select((_, n) => $"{n + 1,6}")));
        for (int a = 0; a < armies.Length; a++) Console.WriteLine($"{a + 1,2} {armies[a],-33}" + string.Concat(Enumerable.Range(0, armies.Length).Select(b => a == b ? "     ." : $"{left[a, b],6:F0}")));
        return 0;
    }

    /// <summary>
    /// Attacks of computers in the moment in which they meet the enemy: how far the tanks are ahead of the guns and of the others, on the way to the enemy.
    /// fronts arrive 20 Hard map="Storm Coast" from=3. The best moments are printed for tools/look.sh.
    /// </summary>
    public static int Arrive(string map, int matches, BotLevel level, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int minutes = int.Parse(Said("minutes") ?? "30");
        ulong from = ulong.Parse(Said("from") ?? "3");
        string[][] pairs = [["france", "russia"], ["usa", "russia"], ["germany", "egypt"], ["ukraine", "north-korea"], ["usa", "egypt"], ["pakistan", "iran"], ["germany", "china"]];
        var met = new List<(double Guns, double Others, int Size, int Worth, string Words)>();
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "2") }, n =>
        {
            string[] pair = pairs[n % pairs.Length];
            MatchSetup setup = MatchSetup.Teams(from + (ulong)n, map, "1v1", level).With(pair);
            var match = new Match(setup with { Sea = SeaSpeed.Slow, SeaFrom = UsualMatch.BeginsAt(SeaSpeed.Slow, setup) }); // as tools/look.sh plays it
            World w = match.World;
            if (args.Contains("before")) for (int p = 0; p < 2; p++) w.Wits[p] &= ~Wit.Passes;
            int[] last = [-9999, -9999];
            while (match.Winner < 0 && w.Tick < minutes * 1200)
            {
                match.Step();
                if (w.Tick % 20 != 0) continue;
                for (int p = 0; p < 2; p++)
                {
                    if (w.Tick - last[p] < 45 * 20 || match.BuilderOf(p) is not { } builder) continue;
                    int[] all = [.. builder.Out.Where(o => !o.Raids && w.Alive[o.Unit] && !w.IsAboard(o.Unit) && w.Kind[o.Unit] is Mover.Land or Mover.Hover or Mover.Foot && w.TypeOf(o.Unit).Damage > 0).Select(o => o.Unit)];
                    int first = -1, foe = -1;
                    double near = 75;
                    foreach (int i in all)
                        for (int e = 0; e < w.Count; e++)
                            if (w.Alive[e] && w.Player[e] == 1 - p && w.TypeOf(e).Damage > 0 && Metres(w, i, e) is var far && far < near) (near, first, foe) = (far, i, e);
                    if (first < 0) continue;
                    int[] group = [.. all.Where(i => Metres(w, i, first) < 110)];
                    int[] tanks = [.. group.Where(i => w.TypeOf(i).Armour == Armour.Heavy && w.TypeOf(i).Range < 70_000)], guns = [.. group.Where(i => w.TypeOf(i).Range >= 70_000)], rest = [.. group.Except(tanks).Except(guns)];
                    if (group.Length < 6 || tanks.Length < 2 || guns.Length < 2) continue;
                    last[p] = w.Tick;
                    double x = group.Average(i => w.X[i] / 1000.0), y = group.Average(i => w.Y[i] / 1000.0), dx = w.X[foe] / 1000.0 - x, dy = w.Y[foe] / 1000.0 - y, long_ = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
                    double Ahead(int[] some) => some.Length == 0 ? 0 : some.Average(i => ((w.X[i] / 1000.0 - x) * dx + (w.Y[i] / 1000.0 - y) * dy) / long_);
                    string words = $"--map=\"{map}\" --sea=Slow --seed={from + (ulong)n} --teams=1v1 --countries={string.Join(',', pair)} --level={level} at {w.Tick},{(int)((x + w.X[foe] / 1000.0) / 2)},{(int)((y + w.Y[foe] / 1000.0) / 2)} ({pair[p]}: {string.Join(", ", group.GroupBy(i => w.TypeOf(i).Id).OrderByDescending(g => g.Count()).Select(g => $"{g.Count()} {g.Key}"))}), foe {dx:F0},{dy:F0}";
                    lock (met) met.Add((Ahead(tanks) - Ahead(guns), rest.Length == 0 ? 0 : Ahead(tanks) - Ahead(rest), group.Length, tanks.Length, words));
                }
            }
        });
        if (met.Count == 0) { Console.WriteLine("no attack with tanks and guns"); return 0; }
        Console.WriteLine($"{map}, {level}: {met.Count} attacks with two tanks and two guns or more met the enemy; tanks ahead of the guns by {met.Average(m => m.Guns):F0} m on average, ahead at all in {met.Count(m => m.Guns > 0)}, by 8 m and more in {met.Count(m => m.Guns >= 8)}; ahead of the others by {met.Average(m => m.Others):F0} m; {met.Average(m => m.Size):F0} units, {met.Average(m => m.Worth):F1} tanks");
        foreach (var m in met.OrderByDescending(m => m.Size).Take(10)) Console.WriteLine($"  {m.Guns,4:F0} m, {m.Size} units, {m.Words}");
        return 0;

        static double Metres(World w, int a, int b) => Math.Sqrt(Math.Pow((w.X[a] - w.X[b]) / 1000.0, 2) + Math.Pow((w.Y[a] - w.Y[b]) / 1000.0, 2));
    }

    /// <summary>Who only helps others destroys nothing himself: the same army on both sides with two of him, and on one side he may not use his ability.</summary>
    public static int Helps(string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int rounds = int.Parse(Said("rounds") ?? "60");
        string army = Said("army") ?? "halberd:40 missile-team:20 skiff-lancer:25 riflemen:15";
        foreach (string helper in (Said("only") ?? "engineers,illusionist,sand-conjurer,stork,static,hush,workshop-walker,furnace,halberd").Split(','))
        {
            UnitType type = Catalogue.Standard[Catalogue.Standard.Find(helper)];
            var left = new double[rounds];
            string with = $"{army} {helper}:{(type.Cost * 2 + 119) / 120}";
            Parallel.For(0, rounds, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "2") }, n => left[n] = Fight(Catalogue.Standard, 12000, with, with, (ulong)(n / 2 + 1), n % 2 == 1, type.Ability.Id));
            double mean = left.Average(), off = Math.Sqrt(left.Sum(l => (l - mean) * (l - mean)) / (rounds - 1) / rounds);
            Console.WriteLine($"{type.Ability.Id,-16} {helper,-16} {mean,6:F1} points of 100 more are left with it, give or take {off * 2:F1}");
        }
        return 0;
    }

    private static double Fight(Catalogue types, int money, string one, string other, ulong seed, bool turned, string? without = null)
    {
        var world = new World(seed, 160, WorldSettings.WithBases, types: types);
        string[] sides = turned ? [other, one] : [one, other];
        for (byte player = 0; player < 2; player++)
        {
            int front = 0, middle = 0, behind = 0;
            foreach (string part in sides[player].Split(' '))
            {
                UnitType type = types[types.Find(part.Split(':')[0])];
                int share = money * int.Parse(part.Split(':')[1]) / 100, count = Math.Max(1, (share + type.Cost / 2) / type.Cost);
                for (int n = 0; n < count; n++)
                {
                    bool leads = type.Armour == Armour.Heavy && type.Range < 70_000, far = type.Range >= 80_000;
                    int place = leads ? front++ : far ? behind++ : middle++, back = leads ? 24 : far ? 36 : 30;
                    int side = place % 9, y = 100 + (side % 2 == 0 ? side / 2 : -side / 2 - 1) * 3, x = 112 + (player == 0 ? -1 : 1) * (back + place / 9 * 2);
                    world.Add(type.Index, player, y * world.Map.Width + x);
                }
            }
        }
        for (int i = 0; i < world.Count; i++) world.Auto[i] = true;
        double[] start = [Worth(0), Worth(1)];
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 120 * Tide.TicksPerSecond && Worth(0) > 0 && Worth(1) > 0; t++)
        {
            if (t % 100 == 0)
                for (byte player = 0; player < 2; player++)
                {
                    int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player)], foes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] != player)];
                    int there = world.Map.CellAt((int)foes.Average(i => world.X[i]), (int)foes.Average(i => world.Y[i]));
                    world.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. own.Select(world.IdOf)]));
                }
            if (without != null) for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == (turned ? 0 : 1) && world.TypeOf(i).Ability.Id == without) world.AbilityReady[i] = int.MaxValue / 2;
            world.Step();
        }
        double left = 100 * Worth(0) / start[0] - 100 * Worth(1) / start[1];
        return turned ? -left : left;

        double Worth(int player)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player && !world.IsCopy(i)) sum += (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0);
            return sum;
        }
    }
}
