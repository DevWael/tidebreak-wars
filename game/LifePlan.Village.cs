using Godot;

namespace TidebreakWars.Game;

// What belongs to the streets of a village and moves: doors, smoke, hens, dogs, and who sweeps before his door. Where the houses and ovens stand says LandPlan.
public sealed partial class LifePlan
{
    /// <param name="Hinge">The foot of its leaf, on the left of who looks at it.</param>
    /// <param name="Turn">Where it looks.</param>
    public readonly record struct Doorway(int Home, Vector3 Middle, Vector3 Hinge, float Turn, float Wide, float High, int Colour, float Luck);

    /// <param name="Early">It smokes only while people cook or bake: all of them in the morning, few at noon.</param>
    public readonly record struct Flue(Vector3 Place, int Home, int Village, float Luck);

    /// <summary>A dog that sleeps before a door and now and then goes to see who is at the well.</summary>
    public readonly record struct Hound(Vector3 Bed, float Turn, LifeWay Way, int Village, float Luck);

    public readonly List<Doorway> Doorways = [];
    public readonly List<Flue> Flues = [];
    public readonly List<Hound> Hounds = [];
    /// <summary>The lamp on the largest house of a village, which one sees from far.</summary>
    public readonly List<(Vector3 Place, int Village)> Beacons = [];

    // Of the houses with a tower: where its lamp hangs, at size 1.
    private static readonly Dictionary<string, Vector3> _towers = new() { ["church"] = new(-4.6f, 9.5f, 2.15f), ["n8"] = new(-4.4f, 10.4f, 1.6f), ["amber-church"] = new(-5.6f, 8.5f, 2.9f), ["s7"] = new(0, 3.3f, 3.6f), ["d6"] = new(-4.7f, 13.6f, 4.0f) };

    private static readonly string[] _small = ["pole", "ferns", "caps", "stones", "drift", "hedge", "hedge-b"]; // one can stand beside them
    private readonly Dictionary<(float X, float Z), LandPlan.Home> _built = [];

    /// <summary>Nothing of life stands in what the land has put there.</summary>
    private void KeepStreets()
    {
        foreach (LandPlan.Home home in _land.Worked.Homes) _built.TryAdd((home.Place.X, home.Place.Y), home);
        foreach (LandPlan.Put thing in _land.Worked.Things)
            if (thing.X > 4 && thing.Z > 4 && thing.X < _land.MapWide - 4 && thing.Z < _land.MapHigh - 4 && Array.IndexOf(_small, thing.Shape) < 0) Take(new Vector2(thing.X, thing.Z), 0);
    }

    private Vector2? WellOf(Village village)
    {
        Vector2 middle = new(village.Middle.X, village.Middle.Z);
        float near = Math.Min(village.Reach, 30);
        Vector2? best = null;
        foreach (LandPlan.Put thing in _land.Worked.Things)
            if (thing.Shape == "well" && new Vector2(thing.X, thing.Z).DistanceTo(middle) is var far && far < near) (near, best) = (far, new Vector2(thing.X, thing.Z));
        return best;
    }

    private void LiveInStreets()
    {
        int hens = 0;
        for (int h = 0; h < Homes.Count; h++)
        {
            Home home = Homes[h];
            Furnish(h);
            Vector2 at = new(home.Door.X, home.Door.Z);
            if (hens < 14 && Chance(0.34f) && FreeSpot(at, 3, 10, 0, c => !IsForWar(Flat(c), 6), 12) is { } yard) { hens++; Hens(yard, home.Village); }
        }
        foreach (Village village in Villages)
        {
            // One in four houses has somebody who sweeps, and each village one at least.
            int sweepers = 1 + village.Homes.Length / 4;
            foreach (int number in village.Homes.OrderBy(h => Homes[h].Door.DistanceSquaredTo(village.Middle)).Take(Math.Min(sweepers, 9)))
            {
                Home home = Homes[number];
                _search.Spread(home.Cell, _onFoot, 900, 30);
                List<int> near = Find(c => _search.CostOf(c) is > 2.5f and < 9);
                if (near.Count > 0 && People.Count < MostPeople + 120) AddPerson(LifeTask.Sweep, number, _search.WayTo(One(near)), null);
            }
            if (village.Homes.Length < 2 || Hounds.Count > 24) continue;
            Home own = Homes[One(village.Homes)];
            _search.Spread(own.Cell, _onFoot, 900, 70);
            List<int> far = Find(c => _search.CostOf(c) is > 14 and < 40 && Flat(c).DistanceTo(new Vector2(village.Middle.X, village.Middle.Z)) < 16);
            if (far.Count == 0) far = Find(c => _search.CostOf(c) is > 12 and < 24);
            if (far.Count > 0) Hounds.Add(new Hound(own.Door, Any(0, Mathf.Tau), WayOf(_search.WayTo(One(far))), village.Number, _dice.NextSingle()));
        }
        SettleOutside();
        foreach (LandPlan.Put oven in _land.Worked.Things)
            if (oven.Shape is "oven" or "bakehouse" && Villages.Count > 0 && NearVillage(new Vector2(oven.X, oven.Z), 90) is >= 0 and var of) // no text
            {
                bool hut = oven.Shape == "bakehouse"; // no text
                float back = hut ? -0.9f : 0.2f;
                Flues.Add(new Flue(new Vector3(oven.X + back * Mathf.Sin(oven.Turn), oven.Y + (hut ? 3.6f : 1.5f), oven.Z + back * Mathf.Cos(oven.Turn)), -1, of, 0));
            }
    }

    private void Hens(Vector2 yard, int village)
    {
        var places = new List<Vector3>();
        for (int n = 0; n < 5; n++) { float round = n * 2.4f + Any(0, 1), far = 0.7f + 0.35f * n; places.Add(Stand(yard + new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * far)); }
        Herds.Add(new Herd(Chance(0.2f) ? LifeKind.Goose : LifeKind.Hen, village, Stand(yard), 2.2f, [.. places], false));
    }

    /// <summary>The doors, the smoke and the lamp of one house.</summary>
    private void Furnish(int h)
    {
        Home home = Homes[h];
        if (!_built.TryGetValue((home.Place.X, home.Place.Z), out LandPlan.Home built) || built.Shape == "") return;
        Landscape.Thing thing = _land.Worked.Dress(_land.Things[built.Thing]);
        var stands = new Transform3D(new Basis(Vector3.Up, thing.Turn).Scaled(Vector3.One * thing.Size), home.Place with { Y = home.Place.Y - thing.Sink });
        foreach (LandDoors.Door door in LandDoors.Doors.GetValueOrDefault(built.Shape) ?? [])
        {
            float turn = thing.Turn + door.Turn;
            Vector3 middle = stands * new Vector3(door.X, door.Y, door.Z), side = new(Mathf.Cos(turn), 0, -Mathf.Sin(turn)), front = new(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            // A house on a slope has its threshold in the earth: there no door opens.
            if (middle.Y < _land.HeightAt(middle.X + front.X, middle.Z + front.Z) - 0.45f) continue;
            Doorways.Add(new Doorway(h, middle + front * 0.05f, middle + front * 0.07f - side * (door.Wide * thing.Size / 2), turn, door.Wide * thing.Size, door.High * thing.Size, door.Colour, _dice.NextSingle()));
        }
        if (LandDoors.Flues.TryGetValue(built.Shape, out Vector3[]? flues)) Flues.Add(new Flue(stands * flues[_dice.Next(flues.Length)], h, home.Village, _dice.NextSingle()));
        if (_towers.TryGetValue(built.Shape, out Vector3 lamp)) Beacons.Add((stands * lamp, home.Village));
    }

    /// <summary>
    /// Some coasts have their villages beyond the edge of the map: nobody can drive there, but one sees them. The ways of the rules end at the edge, so their people
    /// walk in straight lines between houses.
    /// </summary>
    private void SettleOutside()
    {
        const float far = 130;
        static Vector3 Above(Vector3 door) => door with { Y = Math.Max(door.Y, Dry + 0.1f) }; // some stand on posts in the water, and then nobody walks there
        bool Out(Vector2 at) => at.X <= 4 || at.Y <= 4 || at.X >= _land.MapWide - 4 || at.Y >= _land.MapHigh - 4;
        foreach (var group in _land.Worked.Homes.Where(h => Out(h.Place) && h.Shape != "" && h.Place.X > -far && h.Place.Y > -far && h.Place.X < _land.MapWide + far && h.Place.Y < _land.MapHigh + far).GroupBy(h => h.Village))
        {
            LandPlan.Home[] houses = [.. group];
            if (houses.Length < 2) continue;
            int village = Villages.Count, first = Homes.Count;
            foreach (LandPlan.Home house in houses)
                Homes.Add(new Home(new Vector3(house.Place.X, _land.HeightAt(house.Place.X, house.Place.Y), house.Place.Y), Above(Stand(LandPlan.DoorOf(house))), house.Name, -1, village, -1));
            Vector3 middle = Enumerable.Range(first, houses.Length).Aggregate(Vector3.Zero, (sum, h) => sum + Homes[h].Door) / houses.Length;
            Villages.Add(new Village(village, middle, Enumerable.Range(first, houses.Length).Max(h => Homes[h].Place.DistanceTo(middle)), [.. Enumerable.Range(first, houses.Length)]));
            Vector2 well = WellOf(Villages[village]) ?? new Vector2(middle.X, middle.Z);
            for (int h = first; h < Homes.Count; h++)
            {
                Furnish(h);
                Vector2 door = new(Homes[h].Door.X, Homes[h].Door.Z), side = Vector2.FromAngle(Any(0, Mathf.Tau));
                if (h % 3 == 0 && Stand(door + side * 4).Y > Dry) Hens(door + side * 4, village);
                Go(h, door + side * 3, LifeTask.Sweep);
                Go(h, well + Vector2.FromAngle(Any(0, Mathf.Tau)) * 3, LifeTask.Market);
                Vector3 other = Homes[first + _dice.Next(houses.Length)].Door;
                Go(h, new Vector2(other.X, other.Z) + side * 1.5f, LifeTask.Visit);
                if (h == first && Straight(h, well + side * 2) is { } way) Hounds.Add(new Hound(Homes[h].Door, Any(0, 6), way, village, _dice.NextSingle()));
            }
        }

        LifeWay? Straight(int home, Vector2 to)
        {
            Vector2 from = new(Homes[home].Door.X, Homes[home].Door.Z);
            float long_ = from.DistanceTo(to);
            if (long_ is < 2 or > 60) return null;
            var points = new List<Vector3>();
            for (float s = 0; s <= 1.0001f; s += 1 / Math.Max(2, MathF.Ceiling(long_ / 2)))
            {
                Vector3 at = Stand(from.Lerp(to, s));
                if (at.Y < Dry || points.Count > 0 && Math.Abs(at.Y - points[^1].Y) > 1.6f) return null;
                for (int h = Homes.Count - 1; h >= 0 && Homes[h].Village == Homes[home].Village; h--) if (h != home && new Vector2(Homes[h].Place.X - at.X, Homes[h].Place.Z - at.Z).Length() < 4.6f) return null;
                points.Add(at);
            }
            return new LifeWay([.. points], points.Min(p => p.Y), points.Max(p => p.Y), []);
        }

        void Go(int home, Vector2 to, LifeTask task)
        {
            if (Straight(home, to) is not { } way) return;
            way = new LifeWay([(Homes[home].Place with { Y = way.Start.Y }).Lerp(way.Start, 0.35f), .. way.Points], way.Lowest, way.Highest, way.Bridges);
            People.Add(new Person(One(Style.People), task == LifeTask.Visit && Chance(0.3f) ? LifeKind.Child : null, task, home, Homes[home].Village, way, One(Style.Cloth), Any(0.95f, 1.07f), _dice.NextSingle()));
        }
    }
}
