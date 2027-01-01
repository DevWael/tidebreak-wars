using TidebreakWars.Rules;

/// <summary>How long a building stands when fast vehicles come for it: from the first damage to the fall, with nobody there to help.</summary>
internal static class Raid
{
    private static readonly string[] Raiders = ["skiff-lancer", "mule", "steppe-raider", "strider", "chameleon", "halberd", "gun-truck", "thunderhead"];
    private static readonly string[] Targets = ["harbour-command", "bastion", "war-hangar", "foundry", "brine-extractor", "bunker-extractor"];

    public static int Run(int money, string[] only, Catalogue types)
    {
        UnitType[] who = [.. types.All.Where(t => only.Length == 0 ? Raiders.Contains(t.Id) : only.Contains(t.Id))], what = [.. Targets.Select(id => types.All.First(t => t.Id == id))];
        Console.WriteLine($"Seconds from the first damage to the fall, {money} money of each, nobody helps");
        Console.WriteLine($"{"",-18}{"units",6}" + string.Concat(what.Select(t => $"{t.Id,18}")));
        foreach (UnitType a in who)
        {
            int count = Math.Max(1, (money + a.Cost / 2) / a.Cost);
            Console.WriteLine($"{a.Id,-18}{count,6}" + string.Concat(what.Select(b => Enumerable.Range(1, 5).Average(seed => Time(a, b, count, (ulong)seed, types)) is var s && s > 0 ? $"{s,18:F1}" : $"{"stands",18}")));
        }
        return 0;
    }

    private static double Time(UnitType raider, UnitType target, int count, ulong seed, Catalogue types)
    {
        var world = new World(seed, 80, WorldSettings.WithBases, types);
        int y = 100, width = world.Map.Width, house = world.Add(target.Index, 1, y * width + 130);
        for (int n = 0; n < count; n++) world.Add(raider.Index, 0, (y + (n % 8 - 4) * 3) * width + 90 - n / 8 * 4);
        world.OpenEyes(mapKnown: true, light: false);
        int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Player[i] == 0).Select(world.IdOf)];
        int full = world.Health[house], from = -1;
        world.Give(new Command(0, OrderKind.Attack, 0, world.IdOf(house), own));
        for (int t = 0; t < 180 * Tide.TicksPerSecond; t++)
        {
            world.Step();
            if (from < 0 && world.Health[house] < full) from = t;
            if (!world.Alive[house]) return (t - from) / (double)Tide.TicksPerSecond;
        }
        return double.NegativeInfinity;
    }
}
