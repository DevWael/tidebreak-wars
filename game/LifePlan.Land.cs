using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Boats, cars, animals, birds and small things of a map.
public sealed partial class LifePlan
{
    private const int MostBoats = 70, MostTrips = 60, MostHerds = 26;

    // ---- Boats ----

    private void MoorBoats()
    {
        // The boats that the map already has, first those near a village.
        Landscape.Thing[] old = [.. _land.Things.Where(BridgeView.Floats)];
        foreach (Landscape.Thing boat in old)
        {
            int cell = CellAt(boat.X, boat.Z);
            var at = new Vector2(boat.X, boat.Z);
            LifeWay? way = boat.X > 4 && boat.Z > 4 && boat.X < _land.MapWide - 4 && boat.Z < _land.MapHigh - 4 && Boats.Count(b => b.Way.Length > 5) < MostBoats ? ToSea(cell, at) : null;
            way ??= new LifeWay([Stand(at), Stand(at + new Vector2(0.4f, 0))], -5, 5);
            Boats.Add(new Boat(boat.Name, LifeKind.Smack, LifeKind.SmackEmpty, NearVillage(at, 160), way, boat.Turn, _land.HeightAt(boat.X, boat.Z), boat.Name == "trawler" ? BridgeView.TrawlerDraft : 0, boat.Size, Colors.White, _dice.NextSingle()));
        }
        foreach (Village village in Villages.OrderByDescending(v => v.Homes.Count(h => Homes[h].Name == "fishing-hut")))
        {
            if (Boats.Count(b => b.Way.Length > 5) >= MostBoats) break;
            int own = Boats.Count(b => b.Village == village.Number), wanted = Math.Clamp(1 + village.Homes.Length / 3, 1, 6) - own;
            var middle = new Vector2(village.Middle.X, village.Middle.Z);
            for (int n = 0; n < 60 && wanted > 0; n++)
            {
                float round = Any(0, Mathf.Tau), far = Any(4, village.Reach + 60);
                Vector2 at = middle + new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * far;
                if (at.X < 10 || at.Y < 10 || at.X > _land.MapWide - 10 || at.Y > _land.MapHigh - 10) continue;
                int cell = CellAt(at.X, at.Y);
                float bed = _land.HeightAt(at.X, at.Y);
                // Where the Ebb leaves them on the sand, or just off the shore.
                if (_sea[cell] is 0 or > 7 || bed is > 1.9f or < -1.5f || _taken[cell] || _land.NormalAt(at.X, at.Y).Y < 0.965f || Boats.Any(b => new Vector2(b.Way.Start.X, b.Way.Start.Z).DistanceTo(at) < 11)) continue;
                if (ToSea(cell, at) is not { } way) continue;
                (LifeKind with, LifeKind empty) = One(Style.Boats);
                way.At(2, out float heading);
                Boats.Add(new Boat(null, with, empty, village.Number, way, heading + Any(-0.5f, 0.5f), bed, with is LifeKind.Smack ? 0.7f : 0.15f, Any(0.94f, 1.06f), One(Style.Sails), _dice.NextSingle()));
                Take(at, 2);
                wanted--;
            }
        }
    }

    /// <summary>On coasts where nobody has a house fishermen come from far away: their boats lie on the sands, with nets beside them.</summary>
    private void MoorAlone()
    {
        int wanted = Math.Clamp(_map.Wide * _map.High / 9000, 6, 26) - Villages.Count * 3;
        for (int n = 0; n < 4000 && wanted > 0 && Boats.Count < MostBoats; n++)
        {
            Vector2 at = new(Any(14, _land.MapWide - 14), Any(14, _land.MapHigh - 14));
            int cell = CellAt(at.X, at.Y);
            float bed = _land.HeightAt(at.X, at.Y);
            if (_sea[cell] is 0 or > 6 || bed is > 1.7f or < -1.2f || _taken[cell] || IsForWar(at) || _land.NormalAt(at.X, at.Y).Y < 0.965f) continue;
            // Two or three lie together, and then none for a long way.
            if (Boats.Any(b => new Vector2(b.Way.Start.X, b.Way.Start.Z).DistanceTo(at) < 70) || ToSea(cell, at) is null) continue;
            for (int more = _dice.Next(1, 4); more > 0; more--)
            {
                Vector2 beside = more == 1 ? at : at + new Vector2(Any(-1, 1), Any(-1, 1)).Normalized() * Any(12, 18);
                int own = CellAt(beside.X, beside.Y);
                bed = _land.HeightAt(beside.X, beside.Y);
                if (_sea[own] is 0 or > 7 || bed is > 1.9f or < -1.5f || _taken[own] || Boats.Any(b => new Vector2(b.Way.Start.X, b.Way.Start.Z).DistanceTo(beside) < 10) || ToSea(own, beside) is not { } way) continue;
                (LifeKind with, LifeKind empty) = One(Style.Boats);
                way.At(2, out float heading);
                Boats.Add(new Boat(null, with, empty, -1, way, heading + Any(-0.5f, 0.5f), bed, with is LifeKind.Smack ? 0.7f : 0.15f, Any(0.94f, 1.06f), One(Style.Sails), _dice.NextSingle()));
                Take(beside, 2);
                wanted--;
            }
            for (int thing = 0; thing < 2; thing++)
            {
                if (FreeSpot(at, 5, 40, 1, c => _map.Ground[c] is > 2600 and < 6000) is not { } dry) break;
                Take(dry, 1);
                Props.Add(new Prop(One(Style.Drying), Stand(dry), Any(0, Mathf.Tau), 1, One(Style.Cloth), -1));
            }
        }
    }

    private int NearVillage(Vector2 at, float most)
    {
        int best = -1;
        foreach (Village v in Villages)
            if (at.DistanceTo(new Vector2(v.Middle.X, v.Middle.Z)) - v.Reach is var far && far < most) (best, most) = (v.Number, far);
        return best;
    }

    /// <summary>Of all cells that the last search reached those that are like this. The same list each time.</summary>
    private List<int> Find(Func<int, bool> like)
    {
        _found.Clear();
        foreach (int cell in _search.Reached) if (like(cell)) _found.Add(cell);
        return _found;
    }

    /// <summary>The way from a mooring to a place where fish are.</summary>
    private LifeWay? ToSea(int cell, Vector2 from)
    {
        if (_onSea[cell] <= 0) // beside a pier or on the edge of the sand: the nearest water will do
        {
            int near = CellsAround(new Vector3(from.X, 0, from.Y), 7).Where(c => _onSea[c] > 0).DefaultIfEmpty(-1).MinBy(c => c < 0 ? 0 : Flat(c).DistanceSquaredTo(from));
            if (near < 0) return null;
            cell = near;
        }
        // Near first: only from the end of a long bay it has to look far.
        for (int far = 330; far <= 1000; far *= 3)
        {
            _search.Spread(cell, _onSea, int.MaxValue, far);
            List<int> deep = Find(c => _map.Ground[c] < -1200 && _sea[c] > 5 && _search.CostOf(c) > 90 && (_map.Ground[c] < -2500 || _search.CostOf(c) > 300) && _map.BridgeAt(c) < 0);
            for (int n = 0; n < 12 && deep.Count > 0; n++)
            {
                int goal = deep[(int)(deep.Count * (0.3f + 0.69f * _dice.NextSingle()))];
                if (Boats.Any(b => new Vector2(b.Way.End.X, b.Way.End.Z).DistanceTo(Flat(goal)) < 26)) continue;
                return WayOf(_search.WayTo(goal), first: from, sea: true);
            }
        }
        // A bay that falls dry has no deep water, but at Flood one can fish over its sands.
        List<int> wide = Find(c => _map.Ground[c] < 900 && _sea[c] > 4 && _search.CostOf(c) > 60 && _map.BridgeAt(c) < 0);
        for (int n = 0; n < 20 && wide.Count > 0; n++)
        {
            int goal = wide[(int)(wide.Count * _dice.NextSingle())];
            if (Boats.Any(b => new Vector2(b.Way.End.X, b.Way.End.Z).DistanceTo(Flat(goal)) < 20)) continue;
            return WayOf(_search.WayTo(goal), first: from, sea: true);
        }
        return null;
    }

    // ---- Cars and carts ----

    private void SendCars()
    {
        if (_map.Bridges.Length + _rim.Count(r => r > 0) < 60) return;
        // Where a car can stand: at the side of a road, near a village or where a road ends.
        var stops = new List<(int Cell, int Village)>();
        foreach (Village v in Villages)
        {
            int[] near = [.. CellsAround(v.Middle, v.Reach + 24).Where(c => _rim[c] >= 1 && _map.BridgeAt(c) < 0 && _map.Ground[c] > Dry * 1000 + 500)];
            for (int n = 0; n < Math.Min(3, 1 + v.Homes.Length / 4) && near.Length > 0; n++) stops.Add((One(near), v.Number));
        }
        if (stops.Count == 0) return;
        foreach ((int from, int village) in stops)
        {
            if (Trips.Count >= MostTrips) break;
            _search.Spread(from, _onRoad, 1300, 2400);
            (int Cell, int Village)[] goals = [.. stops.Where(s => s.Village != village && _search.CostOf(s.Cell) is > 60 and < float.MaxValue)];
            int to = goals.Length > 0 ? goals.OrderBy(g => _search.CostOf(g.Cell) * Any(0.6f, 1.6f)).First().Cell : -1;
            int other = to >= 0 ? goals.First(g => g.Cell == to).Village : -1;
            if (to < 0)
            {
                // No other village: to the far end of the road.
                List<int> ends = Find(c => _search.CostOf(c) > 110 && _map.Ground[c] > Dry * 1000 + 500 && !IsForWar(Flat(c)));
                if (ends.Count == 0) continue;
                to = ends[^(1 + _dice.Next(1 + ends.Count / 5))];
            }
            LifeWay way = WayOf(_search.WayTo(to));
            if (way.Length < 60) continue;
            LifeKind kind = One(Style.Cars);
            float speed = kind switch { LifeKind.Cart => 2.1f, LifeKind.Bicycle => 4.2f, LifeKind.Tractor => 4.5f, LifeKind.Moped => 7.5f, _ => 8.5f };
            Trips.Add(new Trip(kind, kind == LifeKind.Cart ? LifeKind.Donkey : null, village, other, way, One(Style.Cloth), speed * Any(0.9f, 1.1f), false, _dice.NextSingle()));
        }
        // Tractors, or buffaloes with a cart, go up and down large fields.
        int ploughs = 0;
        foreach (Village v in Villages)
        {
            if (ploughs >= 8 || Villages.Count > 12 && Chance(0.4f)) continue;
            int[] fields = [.. CellsAround(v.Middle, v.Reach + 110).Where(c => KindOf(c) is "field" or "farm" && _map.Ground[c] > Dry * 1000)];
            for (int n = 0; n < 12 && fields.Length > 300; n++)
            {
                Vector2 at = Flat(One(fields));
                if (IsForWar(at, 20)) continue;
                float way = Any(0, Mathf.Pi);
                Vector2 along = new(Mathf.Sin(way), Mathf.Cos(way)), across = new(along.Y, -along.X);
                var line = new List<Vector3>();
                bool free = true;
                for (int row = 0; row < 6 && free; row++)
                    for (int s = -5; s <= 5 && free; s++)
                    {
                        Vector2 p = at + across * (row - 2.5f) * 5 + along * (row % 2 == 0 ? s : -s) * 4;
                        int c = CellAt(p.X, p.Y);
                        free = KindOf(c) is "field" or "farm" && _onFoot[c] > 0;
                        line.Add(Stand(p));
                    }
                if (!free) continue;
                Trips.Add(new Trip(LifeKind.Tractor, null, v.Number, -1, new LifeWay([.. line], 0, 0), One(Style.Cloth), 2.4f, true, _dice.NextSingle()));
                foreach (Vector3 p in line) Take(new Vector2(p.X, p.Z), 1);
                ploughs++;
                break;
            }
        }
    }

    private IEnumerable<int> CellsAround(Vector3 middle, float reach)
    {
        int left = Math.Max(1, (int)((middle.X - reach) / 2)), right = Math.Min(_map.Wide - 2, (int)((middle.X + reach) / 2)), top = Math.Max(1, (int)((middle.Z - reach) / 2)), low = Math.Min(_map.High - 2, (int)((middle.Z + reach) / 2));
        for (int y = top; y <= low; y++) for (int x = left; x <= right; x++) yield return y * _map.Width + x;
    }

    // ---- Animals ----

    private void LetGraze()
    {
        // The sheep that the map already has, by flock. They get legs now.
        Landscape.Thing[] sheep = [.. _land.Things.Where(t => t.Name == "sheep")];
        foreach (var flock in sheep.GroupBy(s => (Mathf.FloorToInt(s.X / 40), Mathf.FloorToInt(s.Z / 40))))
        {
            Vector3[] places = [.. flock.Select(s => Stand(new Vector2(s.X, s.Z)))];
            Vector3 middle = places.Aggregate(Vector3.Zero, (sum, p) => sum + p) / places.Length;
            Herds.Add(new Herd(LifeKind.Sheep, NearVillage(new Vector2(middle.X, middle.Z), 200), middle, places.Max(p => p.DistanceTo(middle)), places, false));
        }
        foreach (Village v in Villages)
        {
            if (Herds.Count >= MostHerds + (sheep.Length > 0 ? 30 : 0)) break;
            if (Villages.Count > 20 && Chance(0.3f)) continue;
            LifeKind kind = One(Style.Animals);
            bool small = kind is LifeKind.Hen or LifeKind.Goose;
            int wide = small ? 2 : 5;
            if (FreeSpot(new Vector2(v.Middle.X, v.Middle.Z), small ? 4 : v.Reach * 0.6f + 14, v.Reach + (small ? 10 : 70), wide, c => KindOf(c) is not ("snow" or "packed") && !IsForWar(Flat(c), 6), 40) is not { } at) continue;
            int count = kind switch { LifeKind.Sheep => _dice.Next(9, 17), LifeKind.Goat => _dice.Next(5, 10), LifeKind.Hen => _dice.Next(5, 9), LifeKind.Goose => _dice.Next(5, 9), LifeKind.Donkey => 2, _ => _dice.Next(3, 7) };
            float reach = wide * 1.7f;
            var places = new List<Vector3>();
            for (int n = 0; n < count * 6 && places.Count < count; n++)
            {
                float round = Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_dice.NextSingle());
                Vector2 p = at + new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * far;
                if (places.Any(o => new Vector2(o.X, o.Z).DistanceTo(p) < (small ? 0.7f : 1.7f))) continue;
                places.Add(Stand(p));
            }
            Take(at, wide);
            Herds.Add(new Herd(kind, v.Number, Stand(at), reach, [.. places], kind is LifeKind.Sheep or LifeKind.Goat));
        }
    }

    // ---- Things ----

    private void PutThings()
    {
        foreach (Village v in Villages)
        {
            var middle = new Vector2(v.Middle.X, v.Middle.Z);
            void Put(LifeKind kind, Vector2 near, float from, float to, int wide = 1, Func<int, bool>? like = null, float? turn = null, float size = 1)
            {
                if (FreeSpot(near, from, to, wide, like) is not { } at) return;
                Take(at, wide);
                Props.Add(new Prop(kind, Stand(at), turn ?? Any(0, Mathf.Tau), size, One(Style.Cloth), v.Number));
            }
            foreach (int number in v.Homes)
            {
                Home home = Homes[number];
                var door = new Vector2(home.Door.X, home.Door.Z);
                if (Chance(0.4f)) Put(One<LifeKind>([LifeKind.Woodpile, LifeKind.Baskets, LifeKind.Bench, LifeKind.Woodpile, LifeKind.Handcart]), door, 2.5f, 8, 0);
                if (home.Name == "farmhouse" && Chance(0.5f)) for (int n = 0; n < 3; n++) Put(LifeKind.Hive, door, 6, 16, 0);
                if (Chance(0.3f)) Put(LifeKind.LampPost, door, 2, 7, 0);
            }
            // On the shore: nets, racks, pots, and small boats that nobody uses today.
            for (int n = 0; n < Math.Min(7, 1 + v.Homes.Length / 2); n++) Put(One(Style.Drying), middle, 4, v.Reach + 45, 1, IsShore);
            // In the fields: hay, and somebody who frightens the birds.
            for (int n = 0; n < 6; n++) Put(LifeKind.Hay, middle, v.Reach * 0.5f + 12, v.Reach + 80, 1, c => KindOf(c) is "field" or "farm" or "meadow" && !IsForWar(Flat(c)));
            if (Chance(0.5f)) Put(LifeKind.Scarecrow, middle, v.Reach * 0.5f + 12, v.Reach + 70, 1, c => KindOf(c) is "field" or "farm");
        }
    }

    // ---- Birds ----

    private void FindBirds()
    {
        int wanted = Math.Clamp(_map.Wide * _map.High / 16000, 8, 34);
        for (int n = 0; n < wanted * 60 && Birds.Count < wanted; n++)
        {
            int cell = _dice.Next(2, _map.Wide - 2) + _dice.Next(2, _map.High - 2) * _map.Width;
            if (_map.Ground[cell] is < 1100 or > 1900 || IsShut(cell) || _map.IsIce(cell) || Birds.Any(b => new Vector2(b.Way.Start.X, b.Way.Start.Z).DistanceTo(Flat(cell)) < 90)) continue;
            // Up to the line of the Flood and down to that of the Ebb, always along the slope.
            var up = new List<Vector3>();
            var down = new List<Vector3>();
            if (!Walk(up, 1, Landscape.FloodLine) || !Walk(down, -1, -0.35f)) continue;
            up.Reverse();
            var way = new LifeWay([.. up, .. down.Skip(1)], 0, 0);
            if (way.Length is < 8 or > 320) continue;
            LifeKind kind = One(Style.Shore);
            Birds.Add(new Shorebirds(kind, way, kind == LifeKind.Wader ? _dice.Next(9, 22) : kind == LifeKind.Seal ? _dice.Next(4, 9) : _dice.Next(1, 4), _dice.NextSingle()));

            bool Walk(List<Vector3> into, int sign, float until)
            {
                Vector2 at = Flat(cell);
                for (int s = 0; s < 220; s++)
                {
                    Vector3 here = Stand(at);
                    if (into.Count == 0 || (here.Y - into[^1].Y) * sign > 0) into.Add(here);
                    if ((here.Y - until) * sign >= 0) return true;
                    Vector3 lean = _land.NormalAt(at.X, at.Y, 3);
                    var slope = new Vector2(-lean.X, -lean.Z);
                    if (slope.Length() < 0.0004f) return false;
                    at += slope.Normalized() * sign * 1.5f;
                    if (at.X < 4 || at.Y < 4 || at.X > _land.MapWide - 4 || at.Y > _land.MapHigh - 4 || IsShut(CellAt(at.X, at.Y))) return false;
                }
                return false;
            }
        }
    }
}
