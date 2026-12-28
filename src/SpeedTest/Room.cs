using TidebreakWars.Rules;

/// <summary>How much room each start place has to build on, by the rules for people: close together, on gentle slopes and beside ramps, but only where no sea ever comes.</summary>
internal static class Room
{
    private const int Second = 150;     // m: a second base is at least this far from every start place and from the next second place
    private const int Around = 60;      // m: and has its room within this
    private const int Enough = 6;       // factories that fit there

    public static void Show(string? only)
    {
        foreach (MapPlan plan in only != null ? [MapFile.Plan(only)] : MapFile.All.Where(p => !p.Practice).ToArray()) One(plan);
    }

    private static void One(MapPlan plan)
    {
        var map = new Map(plan.Title);
        Catalogue types = Catalogue.Standard;
        UnitType command = types[types.Find("harbour-command")], factory = types[types.Find("war-hangar")], turret = types[types.Find("sentinel-turret")];
        var places = new Places(map, 1);
        int starts = plan.Starts.Length, reach = command.BuildRange;
        Console.WriteLine($"{plan.Title}, {map.Wide * 2} x {map.High * 2} m, {starts} start places. In reach of the command ({reach / 1000} m): ground for a turret, for a factory, and how many factories fit; the same within 200 m; second places nearest to this start");
        bool[] small = Fits(map, turret), large = Fits(map, factory);
        int[] homes = [.. Enumerable.Range(0, starts).Select(s => map.Home(s, Mover.Land))];
        List<int> seconds = Seconds(map, command, factory, large, homes, places);
        for (int s = 0; s < starts; s++)
        {
            int home = homes[s];
            int[] near = Within(map, home, reach), wide = Within(map, home, 200_000);
            int mine = seconds.Count(c => Nearest(places, starts, c) == s);
            Console.WriteLine($"  start {s + 1}: turret {Share(near, small)}%, factory {Share(near, large)}%, {Pack(map, factory, near, large, command, home)} factories; 200 m: turret {Share(wide, small)}%, factory {Share(wide, large)}%, {Pack(map, factory, wide, large, command, home)} factories; {mine} second places"
                + $", the nearest {(seconds.Count == 0 ? "none" : $"{seconds.Min(c => places.TimeTo(s, false, c)) / 16 / Tide.TicksPerSecond} s")}");
        }
        // What keeps a factory away, in reach of each command. One place can have several reasons.
        for (int s = 0; s < starts; s++)
        {
            int[] near = Within(map, homes[s], reach);
            string Of(string what, Func<int, bool> like) => $"{what} {100 * near.Count(like) / near.Length}%";
            Console.WriteLine($"  start {s + 1}, no room for a factory: {string.Join(", ", Of("steep or half in the sea", c => map.FootingOf(factory, c, rough: true) is Footing.Uneven or Footing.Deep), Of("floods", c => map.FootingOf(factory, c, rough: true) == Footing.Floods),
                Of("something stands there", c => map.Under(factory, c, 1).Any(map.IsBlocked)), Of("a wood", c => map.Under(factory, c).Any(map.Hides)), Of("a vent", c => NearVent(map, factory, c)))}");
        }
        Console.WriteLine($"  {seconds.Count} second places: {string.Join(" ", seconds.Select(c => $"({map.CentreX(c) / 1000},{map.CentreY(c) / 1000})"))}");
    }

    /// <summary>For each start place of every map, also those for tests: where the first player may put each building with only his base building standing, by the rules of a match. A place for a yard is worth nothing without the second number, that of places for a pier.</summary>
    public static int Circle(string? only)
    {
        bool fine = true;
        foreach (MapPlan plan in only != null ? [MapFile.Plan(only)] : MapFile.All)
        {
            int starts = plan.Starts.Length;
            for (int s = 0; s < starts; s++)
            {
                MatchSetup setup = MatchSetup.Bases(1, null, null) with { Map = plan.Title, MapKnown = true };
                if (starts > 2) setup = setup with { Players = [setup.Players[0] with { Start = s }, setup.Players[1] with { Start = (s + 1) % starts }] };
                var match = new Match(setup);
                match.Step();
                int player = starts > 2 ? 0 : s;
                int home = match.World.Map.Home(s, Mover.Land);
                string Of(string id)
                {
                    int type = match.World.Types.Find(id), known = 0, seen = 0;
                    var at = new List<int>();
                    foreach (int cell in Within(match.World.Map, home, 140_000))
                    {
                        Site site = match.CheckPlace(player, type, cell, false);
                        if (site == Site.Fine) { seen++; at.Add(cell); }
                        else if (site == Site.Unseen) known++;
                    }
                    if (seen == 0) fine = false;
                    // How many fit beside each other.
                    var taken = new HashSet<int>();
                    int fit = 0;
                    foreach (int cell in at)
                    {
                        if (match.World.Map.Under(match.World.Types[type], cell).Any(taken.Contains)) continue;
                        fit++;
                        taken.UnionWith(match.World.Map.Under(match.World.Types[type], cell, Map.Street));
                    }
                    return $"{id} {seen} cells, {fit} fit{(known > 0 ? $" ({known} unseen)" : "")}";
                }
                Console.WriteLine($"{plan.Title}, start {s + 1}: {Of("war-hangar")}; {Of("naval-yard")}; {Of("harpoon-pier")}");
            }
        }
        return fine ? 0 : 1;
    }

    private static int Nearest(Places places, int starts, int cell) => Enumerable.Range(0, starts).MinBy(s => places.TimeTo(s, false, cell));

    private static int Share(int[] cells, bool[] fits) => (int)Math.Round(100.0 * cells.Count(c => fits[c]) / cells.Length);

    private static int[] Within(Map map, int middle, long reach) => [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, middle) <= reach * reach)];

    // What stands on the map counts, and vents. Whether a building would shut somebody in is not asked: that is slow, and rare on open ground.
    private static bool[] Fits(Map map, UnitType type)
    {
        var fits = new bool[map.Cells];
        foreach (int cell in Enumerable.Range(0, map.Cells).Where(map.Has))
            fits[cell] = map.FootingOf(type, cell, rough: true) == Footing.Dry && !map.Under(type, cell, 1).Any(map.IsBlocked) && !map.Under(type, cell).Any(map.Hides) && !NearVent(map, type, cell);
        return fits;
    }

    private static bool NearVent(Map map, UnitType type, int cell) =>
        map.Vents.Any(v => Math.Abs(v.X - map.CentreX(cell)) < Match.VentRadius + type.Wide * Map.CellSize / 2 && Math.Abs(v.Y - map.CentreY(cell)) < Match.VentRadius + type.Deep * Map.CellSize / 2);

    /// <summary>How many of a building fit, one after the other from the top, with a street around each and around the command.</summary>
    private static int Pack(Map map, UnitType type, int[] cells, bool[] fits, UnitType? command, int home)
    {
        var taken = new HashSet<int>();
        if (command != null) taken.UnionWith(map.Under(command, home, Map.Street));
        int count = 0;
        foreach (int cell in cells)
        {
            if (!fits[cell] || map.Under(type, cell).Any(taken.Contains)) continue;
            count++;
            taken.UnionWith(map.Under(type, cell, Map.Street));
        }
        return count;
    }

    private static List<int> Seconds(Map map, UnitType command, UnitType factory, bool[] large, int[] homes, Places places)
    {
        var found = new List<int>();
        bool[] middle = Fits(map, command);
        // The roomiest first.
        var all = Enumerable.Range(0, map.Cells).Where(c => c % map.Width % 6 == 0 && c / map.Width % 6 == 0 && middle[c] && places.TimeTo(0, false, c) < int.MaxValue && homes.All(h => Far(c, h)))
            .Select(c => (Cell: c, Room: Within(c).Count(n => large[n]))).Where(c => c.Room > 300).OrderByDescending(c => c.Room).ThenBy(c => c.Cell);
        foreach ((int cell, _) in all)
            if (found.TrueForAll(f => Far(cell, f)) && Pack(map, factory, [.. Within(cell)], large, command, cell) >= Enough) found.Add(cell);
        return found;

        bool Far(int a, int b) => map.Between(a, b) >= Second * 1000L * Second * 1000;
        IEnumerable<int> Within(int at)
        {
            int cells = Around * 1000 / Map.CellSize;
            for (int y = -cells; y <= cells; y++)
                for (int x = -cells; x <= cells; x++)
                    if (x * x + y * y <= cells * cells && at % map.Width + x is var cx && at / map.Width + y is var cy && cx >= 0 && cy >= 0 && cx < map.Wide && cy < map.High) yield return cy * map.Width + cx;
        }
    }
}
