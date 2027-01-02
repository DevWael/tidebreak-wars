using TidebreakWars.Rules;

/// <summary>spots 4 [near=140] [far=330] [floods] map="Ember Island": where near a start place one more vent could lie, or with "floods" a field of salvage: good ground, and clearly nearer to this start than to any other. docs/fair-countries.md.</summary>
internal static class Spots
{
    public static int Show(string title, int start, int near, int far, bool floods)
    {
        var map = new Map(title);
        Catalogue types = Catalogue.Standard;
        UnitType plant = types[types.Find("fusion-plant")]; // an extractor only says that it needs a vent
        int home = map.Home(start, Mover.Land), others = map.Plan.Starts.Length;
        long Square(int metres) => 1_000_000L * metres * metres;
        int region = map.Region(Mover.Land, home);
        foreach (int y in Enumerable.Range(0, map.High / 12).Select(n => n * 12 + 6))
            foreach (int x in Enumerable.Range(0, map.Wide / 12).Select(n => n * 12 + 6))
            {
                int cell = y * map.Width + x;
                long way = map.Between(cell, home);
                if (way < Square(near) || way > Square(far) || map.Region(Mover.Land, cell) != region || !map.CanPark(Mover.Land, cell) || map.NeverCloses(Mover.Land, cell) == floods || map.IsClosed(Mover.Land, cell, 0)) continue;
                if (map.Vents.Any(v => map.Between(v.Cell, cell) < Square(75)) || map.Salvage.Any(s => map.Between(s, cell) < Square(30))) continue;
                if (!floods && map.SiteFor(plant, cell, false, 0) != Site.Fine) continue;
                long other = Enumerable.Range(0, others).Where(s => s != start).Min(s => map.Between(cell, map.Home(s, Mover.Land)));
                if (other * 10 < way * 16) continue; // a third nearer
                Console.WriteLine($"({x * 2 + 1}, {y * 2 + 1}) {Numbers.Sqrt(way) / 1000} m, the next start {Numbers.Sqrt(other) / 1000} m, {GroundKind.All[map.Kind[cell]].Name}");
            }
        return 0;
    }
}
