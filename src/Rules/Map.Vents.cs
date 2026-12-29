namespace TidebreakWars.Rules;

// A race for vents on a coast that somebody has drawn: it can have no seabed at all, or no vents.
public sealed partial class Map
{
    /// <summary>A race needs vents. Without any on the seabed those on the land count, except the ones in a base, and without those there are three wherever everybody gets to.</summary>
    private Vent[] Some(Vent[] vents, MatchMode mode)
    {
        if (vents.Length > 0 || mode != MatchMode.Vents) return vents;
        const long near = 120_000;
        int[] homes = [.. Enumerable.Range(0, Plan.Starts.Length).Select(s => Home(s, Mover.Land))], fleets = [.. Enumerable.Range(0, Plan.Starts.Length).Select(s => Home(s, Mover.Ship))];
        bool ByLand(int cell) => homes.All(h => Region(Mover.Land, h) >= 0 && Region(Mover.Land, h) == Region(Mover.Land, cell)) && CanPark(Mover.Land, cell);
        bool BySea(int cell) => fleets.All(f => Region(Mover.Ship, f) >= 0 && Region(Mover.Ship, f) == Region(Mover.Ship, cell));
        bool Away(int cell) => homes.All(h => Between(h, cell) > near * near);
        Vent[] dry = [.. Plan.Vents.SelectMany(v => v.Places[0].Select((p, n) => new Vent(v.Names[n], Place(p), p[0], p[1]))).Where(v => Away(v.Cell) && ByLand(v.Cell))];
        if (dry.Length > 0) return dry;

        // The places that are the most alike for all of them, first by land, then by sea, then any.
        foreach (Func<int, bool> fits in (Func<int, bool>[])[c => ByLand(c) && Away(c), c => BySea(c) && Away(c), c => CanPark(Mover.Land, c)])
        {
            var found = new List<(long Unlike, int Cell)>();
            for (int y = 12; y < High - 12; y += 6)
                for (int x = 12; x < Wide - 12; x += 6)
                {
                    int cell = y * Width + x;
                    if (!fits(cell)) continue;
                    long most = 0, least = long.MaxValue;
                    foreach (int home in homes) { long far = Between(home, cell); (most, least) = (Math.Max(most, far), Math.Min(least, far)); }
                    found.Add((most - least, cell));
                }
            found.Sort();
            var chosen = new List<int>();
            foreach ((_, int cell) in found) if (chosen.Count < 3 && chosen.TrueForAll(c => Between(c, cell) > 90_000L * 90_000)) chosen.Add(cell);
            if (chosen.Count > 0) return [.. chosen.Select((c, n) => new Vent(_ventNames[n], c, CentreX(c), CentreY(c)))];
        }
        return vents;
    }

    private static readonly string[] _ventNames = ["Middle Vent", "North Vent", "South Vent"];
}
