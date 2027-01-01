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

    private static double Fight(Catalogue types, int money, string one, string other, ulong seed, bool turned)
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
            world.Step();
        }
        double left = 100 * Worth(0) / start[0] - 100 * Worth(1) / start[1];
        return turned ? -left : left;

        double Worth(int player)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player) sum += (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0);
            return sum;
        }
    }
}
