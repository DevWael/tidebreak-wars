using TidebreakWars.Rules;

/// <summary>
/// Is an upgrade a choice or a must? One army has it, and the other has more units for the same money. They fight each other,
/// and both fight the same army of the other union. And whole matches of computers that buy upgrades against some that do not.
/// </summary>
internal static class UpgradeCheck
{
    private static readonly Role[] _never = [Role.BaseVehicle, Role.GoldTruck, Role.Scout, Role.Spy];

    /// <param name="worth">What the units cost that get the upgrade.</param>
    public static int Fights(int places, int worth, string? only, string map, int threads, ulong from)
    {
        Console.WriteLine($"Armies for {worth}, {places} places both ways round, on {map}. Points: what is left of one less what is left of the other, in percent");
        Console.WriteLine($"  {"",-15} {"won",4}:{"lost",-4} {"points",7}         against the other union, better by   a computer sees");
        foreach (Upgrade upgrade in Catalogue.Standard.Upgrades)
        {
            if (only != null && !only.Split(',').Contains(upgrade.Id)) continue;
            var scores = new List<double>();
            var others = new List<double>();
            var seen = new List<double>();
            int won = 0, lost = 0;
            Parallel.For(0, places, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
            {
                double sum = 0, apart = 0, sees = 0;
                for (int way = 0; way < 2; way++)
                {
                    ulong seed = from + (ulong)n;
                    var dice = new Random64(seed * 7919 + 17);
                    for (int k = 0; k < 4; k++) dice.Next(2);
                    int[] army = Army(upgrade, worth, dice, suited: true), more = [.. army, .. Army(upgrade, upgrade.Cost, dice, suited: true)], enemy = Army(upgrade, worth + upgrade.Cost / 2, dice, suited: false);
                    double score = Fight(map, seed, way, army, upgrade, more, null);
                    sum += score / 2;
                    if (way == 0) sees = Sees(map, seed, upgrade, army, enemy);
                    apart += (Fight(map, seed, way, army, upgrade, enemy, null) - Fight(map, seed, way, more, null, enemy, null)) / 2;
                    lock (scores) { if (score > 5) won++; else if (score < -5) lost++; }
                }
                lock (scores) { scores.Add(sum); others.Add(apart); seen.Add(sees); }
            });
            Console.WriteLine($"  {upgrade.Id,-15} {won,4}:{lost,-4} {scores.Average(),7:F1} (+-{Error(scores):F1})   {others.Average(),7:F1} (+-{Error(others):F1})   {seen.Average(),7:F0}% of its price");
        }
        return 0;
    }

    /// <summary>What a computer thinks that an upgrade is worth to this army against that one, in percent of its price.</summary>
    private static double Sees(string map, ulong seed, Upgrade upgrade, int[] army, int[] enemy)
    {
        string own = Country.Find(upgrade.Army)?.Id ?? (upgrade.Army == "nato" ? "usa" : "russia"), other = Country.Find(own)!.Union == Union.Nato ? "russia" : "usa";
        var match = new Match((MatchSetup.Bases(seed) with { Map = map }).With(own, other));
        int home = match.World.Map.Home(0, Mover.Land);
        foreach (int type in army) match.World.Add(type, 0, home);
        foreach (int type in enemy) match.World.Add(type, 1, home + 20);
        match.World.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 5; t++) match.World.Step();
        return 100.0 * new Builder(match, 0, BotLevel.Medium, seed).Judge(upgrade) / upgrade.Cost;
    }

    private static double Error(List<double> all) { double mean = all.Average(); return Math.Sqrt(all.Sum(s => (s - mean) * (s - mean)) / Math.Max(1, all.Count - 1) / all.Count); }

    /// <summary>Units for so much money: those that get the upgrade, or a mix of the other union. The last one comes with the chance that its price leaves.</summary>
    private static int[] Army(Upgrade upgrade, int money, Random64 dice, bool suited)
    {
        Catalogue types = Catalogue.Standard;
        string union = upgrade.Army is "nato" or "soviet" ? upgrade.Army : Country.Find(upgrade.Army)!.Union == Union.Nato ? "nato" : "soviet";
        if (!suited) union = union == "nato" ? "soviet" : "nato";
        bool sea = upgrade.Gift == Gift.Jets, air = upgrade.Tab == Tab.Aircraft;
        UnitType[] fit = [.. types.All.Where(t => (t.Army == union || suited && t.Army == upgrade.Army) && !t.IsBuilding && t.Damage > 0 && t.Tab != Tab.None && !t.Single && !_never.Contains(t.Role) && !t.OnlySinks && !t.OneWay
            && (suited ? upgrade.Suits(t) && (!sea || t.Mover == Mover.Ship) : sea ? t.Mover == Mover.Ship : t.Mover is Mover.Land or Mover.Hover or Mover.Foot) && !(t.Jet && t.Ammo > 0))];
        // Something that shoots at aircraft has to be there, or flares are for nothing.
        if (air && !suited) fit = [.. types.All.Where(t => t.Army == union && !t.OnWater && t.Mover != Mover.Ship && t.Cost < 2000 && t.Guns.Any(g => g.Prefers[(int)Armour.Air] > 0))];
        var list = new List<int>();
        while (money > 0)
        {
            UnitType one = fit[dice.Next(fit.Length)];
            // More of what is cheap, as in every army.
            if (dice.Next(2500) < one.Cost - 300) continue;
            if (one.Cost > money && dice.Next(one.Cost) >= money) break;
            money -= one.Cost;
            list.Add(one.Index);
        }
        return [.. list];
    }

    /// <returns>What is left of the first army less what is left of the second, in percent.</returns>
    private static double Fight(string map, ulong seed, int way, int[] first, Upgrade? its, int[] second, Upgrade? other)
    {
        var dice = new Random64(seed * 104_729 + 5);
        bool sea = first.Any(t => Catalogue.Standard[t].Mover == Mover.Ship);
        var land = new Map(map, seed, MatchMode.Vents, sea ? SeaSpeed.HighWater : SeaSpeed.Normal);
        var world = new World(seed, 400, WorldSettings.WithBases, map: land, starts: land.Plan.Starts.Length == 2 ? null : [0, land.Plan.Starts.Length / 2]);
        Mover mover = sea ? Mover.Ship : Mover.Land;
        int a = -1, b = -1;
        const int distance = 160_000;
        for (int tries = 0; tries < 200_000 && b < 0; tries++)
        {
            int x = dice.Next(land.Wide), y = dice.Next(land.High), turn = dice.Next(16);
            (int dx, int dy) = ((int)(Math.Cos(turn * Math.PI / 8) * distance / Map.CellSize), (int)(Math.Sin(turn * Math.PI / 8) * distance / Map.CellSize));
            if (x + dx < 4 || y + dy < 4 || x + dx >= land.Wide - 4 || y + dy >= land.High - 4) continue;
            int one = y * land.Width + x, two = (y + dy) * land.Width + x + dx;
            if (Good(one) && Good(two) && land.Region(mover, one) == land.Region(mover, two)) (a, b) = (one, two);
        }
        if (b < 0) return 0;
        byte p0 = (byte)way, p1 = (byte)(1 - way);
        int[] place = [a, b];
        if (its != null) world.Grant(p0, its);
        if (other != null) world.Grant(p1, other);
        for (int n = 0; n < Math.Max(first.Length, second.Length); n++)
        {
            if (n < first.Length) world.Add(first[n], p0, place[p0]);
            if (n < second.Length) world.Add(second[n], p1, place[p1]);
        }
        for (int i = 0; i < world.Count; i++) world.Auto[i] = true;
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 40; t++) world.Step();
        double[] start = [Worth(0), Worth(1)], paid = new double[2];
        for (int t = 0; t < 3 * 1200; t++)
        {
            if (t % 300 == 0)
            {
                if (Worth(0) < start[0] / 20 || Worth(1) < start[1] / 20) break;
                for (byte p = 0; p < 2; p++)
                {
                    int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p)], foes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] != p)];
                    if (own.Length == 0 || foes.Length == 0) continue;
                    int there = t < 1200 ? place[1 - p] : world.CellOf(foes.MinBy(f => world.DistanceBetween(own[0], f)));
                    int[] idle = t == 0 ? own : [.. own.Where(i => world.Order[i] == OrderKind.None)];
                    if (idle.Length > 0) world.Give(new Command(p, OrderKind.AttackMove, there, -1, [.. idle.Select(world.IdOf)]));
                }
            }
            world.Step();
            foreach ((int player, int money, _, _) in world.Parts) paid[player] += money;
            world.Parts.Clear();
        }
        // The money for lost ones counts, and what an army cost, not its parts: so both are measured by the same sum.
        double all = Math.Max(start[0], start[1]);
        return 100 * (Worth(p0) + paid[p0] - Worth(p1) - paid[p1]) / all;

        bool Good(int cell) => sea ? land.EverOpen(Mover.Ship, cell) && land.CanPark(Mover.Ship, cell) && !land.IsClosed(Mover.Ship, cell, 0) : land.NeverCloses(Mover.Land, cell) && land.CanPark(Mover.Land, cell);
        double Worth(int player)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.NativeOf(i) == player && !world.IsCopy(i)) sum += (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0);
            return sum;
        }
    }

    /// <summary>Whole matches of two equal computers of one country, of which only one buys upgrades. Each match twice with the sides changed.</summary>
    public static int Matches(string map, int matches, BotLevel level, string? only, ulong from, int threads, SeaSpeed sea)
    {
        var half = new System.Runtime.CompilerServices.ConditionalWeakTable<Match, object>();
        Builder.Unimproved = (match, player) => half.TryGetValue(match, out object? who) && (int)who == player;
        int won = 0, lost = 0, open = 0;
        long minutes = 0;
        var bought = new SortedDictionary<string, (int Times, long Minute)>();
        string[] countries = only?.Split(',') ?? [.. Country.All.Select(c => c.Id)];
        var by = countries.ToDictionary(c => c, _ => (Won: 0, Lost: 0));
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            string country = countries[n / 2 % countries.Length];
            int with = n % 2;
            var match = new Match((MatchSetup.Bases(from + (ulong)(n / 2), level, level) with { Map = map, Sea = sea }).With(country, country));
            half.Add(match, 1 - with);
            int had = 0;
            while (match.Winner < 0 && match.World.Tick < 60 * 1200)
            {
                match.Step();
                int has = match.World.Upgrades[with];
                if (has == had) continue;
                foreach (Upgrade u in match.World.Types.Upgrades)
                    if (((has & ~had) >> u.Number & 1) != 0) lock (bought) { var old = bought.GetValueOrDefault(u.Id); bought[u.Id] = (old.Times + 1, old.Minute + match.World.Tick / 1200); }
                had = has;
            }
            lock (by)
            {
                minutes += match.World.Tick / 1200;
                var old = by[country];
                if (match.Winner < 0) open++;
                else if (match.Winner == with) { won++; by[country] = (old.Won + 1, old.Lost); }
                else { lost++; by[country] = (old.Won, old.Lost + 1); }
            }
        });
        Builder.Unimproved = null;
        Console.WriteLine($"{map}, {level}: with upgrades {won} won, without {lost}, {open} open after an hour, {minutes / Math.Max(1, matches)} minutes on average");
        Console.WriteLine("  " + string.Join(", ", by.Select(c => $"{c.Key} {c.Value.Won}:{c.Value.Lost}")));
        foreach ((string id, (int times, long minute)) in bought) Console.WriteLine($"  {id,-15} bought in {times} matches, minute {minute / times} on average");
        return 0;
    }
}
