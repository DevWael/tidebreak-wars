using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What somebody of the land does when he goes out.</summary>
public enum LifeTask { Visit, Fish, Farm, Wash, Pick, Play, Market, Road, Kite, Paint, Fire, Sweep }

/// <summary>
/// Who lives on a map and where: villages, their people, boats, animals, cars and small things. It follows from the map alone, so it is
/// the same in every match, film and replay, and it is worked out once, beside the loading. LifeView.cs lets it live.
/// </summary>
public sealed partial class LifePlan
{
    /// <summary>A house where people live.</summary>
    /// <param name="Door">Where one stands after coming out.</param>
    /// <param name="House">Its number in the rules, or -1.</param>
    public readonly record struct Home(Vector3 Place, Vector3 Door, string Name, int House, int Village, int Cell);

    /// <param name="Reach">How far its last house is from the middle, in m.</param>
    public sealed record Village(int Number, Vector3 Middle, float Reach, int[] Homes);

    /// <summary>One of the people. He lives in the home where his way begins.</summary>
    /// <param name="With">Who walks beside him.</param>
    public readonly record struct Person(LifeKind Kind, LifeKind? With, LifeTask Task, int Home, int Village, LifeWay Way, Color Dye, float Size, float Luck);

    /// <param name="Model">A model of assets/scenery, or null for one of LifeModels.</param>
    /// <param name="Empty">What it looks like without its people.</param>
    /// <param name="Bed">The ground under its mooring, in m.</param>
    public readonly record struct Boat(string? Model, LifeKind Kind, LifeKind Empty, int Village, LifeWay Way, float Turn, float Bed, float Draft, float Size, Color Dye, float Luck);

    /// <summary>A car or cart that goes from one place beside the road to another and back.</summary>
    public readonly record struct Trip(LifeKind Kind, LifeKind? Puller, int Village, int Other, LifeWay Way, Color Dye, float Speed, bool Farm, float Luck);

    public readonly record struct Herd(LifeKind Kind, int Village, Vector3 Middle, float Reach, Vector3[] Places, bool Dog);

    /// <summary>Birds that stand where the sea ends. The way leads down over the sand, from the line of the Flood to that of the Ebb.</summary>
    public readonly record struct Shorebirds(LifeKind Kind, LifeWay Way, int Count, float Luck);

    /// <param name="Dark">Whether it is a lamp.</param>
    public readonly record struct Prop(LifeKind Kind, Vector3 Place, float Turn, float Size, Color Dye, int Village);

    public readonly List<Home> Homes = [];
    public readonly List<Village> Villages = [];
    public readonly List<Person> People = [];
    public readonly List<Boat> Boats = [];
    public readonly List<Trip> Trips = [];
    public readonly List<Herd> Herds = [];
    public readonly List<Shorebirds> Birds = [];
    public readonly List<Prop> Props = [];
    public readonly LifeStyle Style;

    private readonly Map _map;
    private readonly Landscape _land;
    private readonly Random _dice;
    private readonly LifeSearch _search;
    private readonly bool[] _taken; // cells where a small thing stands
    private readonly byte[] _onFoot, _onSand, _onRoad, _onSea; // what a step onto each cell costs, in tenths, or 0
    private readonly byte[] _rim;   // of road cells: how far it is to the side of the road, in cells
    private readonly byte[] _sea;   // how far a cell is from the shore at Flood, in cells, up to 20
    private static readonly byte[]?[] _old = new byte[]?[6]; // see LifeSearch
    private static bool[]? _oldTaken;
    private readonly List<int> _found = []; // for one question at a time
    private readonly List<int>[] _goals = [.. Enum.GetValues<LifeTask>().Select(_ => new List<int>())];
    private const float Dry = Landscape.FloodLine + 0.12f;

    private static readonly object _door = new();
    private static (string Title, LifePlan Plan)? _last;

    /// <summary>The plan of a map. Only the last one is kept.</summary>
    public static LifePlan Of(Map map, Landscape land)
    {
        lock (_door)
        {
            if (_last is { } last && last.Title == map.Title) return last.Plan;
            _last = null; // it holds the whole land of its map
            var plan = new LifePlan(map, land);
            _last = (map.Title, plan);
            return plan;
        }
    }

    private LifePlan(Map map, Landscape land)
    {
        (_map, _land, Style) = (map, land, LifeStyle.Of(map.Plan.Id));
        _dice = new Random(map.Title.Aggregate(17, (sum, letter) => unchecked(sum * 31 + letter)));
        (_search, _taken, _rim, _sea) = (new LifeSearch(map), LifeSearch.Blank(ref _oldTaken, map.Cells), LifeSearch.Blank(ref _old[0], map.Cells), LifeSearch.Blank(ref _old[1], map.Cells));
        (_onFoot, _onSand, _onRoad, _onSea) = ([], [], [], []);
        if (map.Plan.Practice) return;
        Measure(_rim, c => IsRoad(c), 6);
        Measure(_sea, c => map.Ground[c] < 2400 && !map.IsIce(c) && !IsShut(c), 20);
        (_onFoot, _onSand, _onRoad, _onSea) = (LifeSearch.Blank(ref _old[2], map.Cells), LifeSearch.Blank(ref _old[3], map.Cells), LifeSearch.Blank(ref _old[4], map.Cells), LifeSearch.Blank(ref _old[5], map.Cells));
        for (int c = 0; c < map.Cells; c++) if (map.Has(c)) (_onFoot[c], _onSand[c], _onRoad[c], _onSea[c]) = (LifeSearch.Price(WorkOutFoot(c)), LifeSearch.Price(WorkOutSand(c)), LifeSearch.Price(WorkOutRoad(c)), LifeSearch.Price(WorkOutSea(c)));
        FindHomes();
        KeepStreets(); // LifePlan.Village.cs
        SetMarkets();
        GiveWork();
        MoorBoats();
        MoorAlone();
        SendCars();
        LayRails();
        HangRope();
        LetGraze();
        PutThings();
        FindBirds();
        SetScenes();
        LiveInStreets();
    }

    // ---- The ground ----

    private string KindOf(int cell) => _map.KindAt(cell).Id;
    private bool IsRoad(int cell) => _map.Has(cell) && (KindOf(cell) == "road" || _map.BridgeAt(cell) >= 0);
    /// <summary>Nobody walks through houses, walls and thickets.</summary>
    private bool IsShut(int cell) => !_map.Has(cell) || _map.IsBlocked(cell) || KindOf(cell) is "house" or "wall" or "block" or "hedge" or "jungle" or "mangrove" or "rock" or "quicksand" or "reeds";

    /// <summary>What a step costs somebody on foot, on ground that never floods.</summary>
    private float WorkOutFoot(int cell)
    {
        if (IsShut(cell) || _search.HeightOf(cell) < Dry * 1000) return 0;
        return KindOf(cell) switch { "road" => 1, "packed" => 1.1f, "field" or "farm" => 2.2f, "forest" => 2.5f, "snow" or "dune" => 1.8f, _ => 1.3f };
    }

    /// <summary>The same with the sands that the Flood covers.</summary>
    private float WorkOutSand(int cell) => IsShut(cell) || _map.Ground[cell] < 150 ? 0 : 1.2f;

    private float WorkOutRoad(int cell) => _rim[cell] > 0 ? 1 + 2f / Math.Max((byte)1, _rim[cell]) : 0;

    private float WorkOutSea(int cell)
    {
        if (_sea[cell] == 0) return 0;
        float bed = _map.Ground[cell] / 1000f;
        return (_map.BridgeAt(cell) >= 0 ? 4 : 1) + (bed > 0.4f ? 1.6f : bed > -1.5f ? 0.6f : 0) + (_sea[cell] < 3 ? 6 : _sea[cell] < 5 ? 2 : 0); // a boat is wider than a cell, and rocks are hard
    }

    /// <summary>For each cell that is like this, how far it is to one that is not.</summary>
    private void Measure(byte[] into, Func<int, bool> like, int most)
    {
        List<int> line = _found;
        line.Clear();
        for (int c = 0; c < _map.Cells; c++) into[c] = _map.Has(c) && like(c) ? (byte)255 : (byte)0;
        for (int c = 0; c < _map.Cells; c++) if (into[c] == 255 && IsRim(c)) { into[c] = 1; line.Add(c); }
        for (int n = 0; n < line.Count; n++)
            if (into[line[n]] < most) for (int side = 0; side < 4; side++) if (Beside(line[n], side) is >= 0 and var next && into[next] == 255) { into[next] = (byte)(into[line[n]] + 1); line.Add(next); }
        for (int c = 0; c < _map.Cells; c++) if (into[c] == 255) into[c] = (byte)most;

        bool IsRim(int cell)
        {
            for (int side = 0; side < 4; side++) if (Beside(cell, side) is >= 0 and var next && into[next] == 0) return true;
            return false;
        }
    }

    /// <summary>The cell on one of its four sides, or -1 at the edge. No list: it is asked for every cell of a map.</summary>
    private int Beside(int cell, int side)
    {
        int x = cell % _map.Width, y = cell / _map.Width;
        return side switch
        {
            0 => x > 0 ? cell - 1 : -1,
            1 => x < _map.Wide - 1 ? cell + 1 : -1,
            2 => y > 0 ? cell - _map.Width : -1,
            _ => y < _map.High - 1 ? cell + _map.Width : -1,
        };
    }

    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();
    private bool Chance(float share) => _dice.NextSingle() < share;
    private T One<T>(IReadOnlyList<T> of) => of[_dice.Next(of.Count)];
    private int CellAt(float x, float z) => _map.CellAt((int)(Math.Clamp(x, 0, _land.MapWide - 1) * 1000), (int)(Math.Clamp(z, 0, _land.MapHigh - 1) * 1000));
    private Vector2 Flat(int cell) => new(_map.CentreX(cell) / 1000f, _map.CentreY(cell) / 1000f);
    private Vector3 Stand(Vector2 at) => new(at.X, _land.HeightAt(at.X, at.Y), at.Y);
    private Vector3 Stand(int cell) => Stand(Flat(cell));

    /// <summary>Near to where armies begin or fight for vents nobody lets his sheep graze.</summary>
    private bool IsForWar(Vector2 at, float more = 0)
    {
        foreach (StartPlace start in _map.Plan.Starts)
            if (at.DistanceTo(new Vector2(start.Land[0], start.Land[1]) / 1000) < 62 + more || at.DistanceTo(new Vector2(start.Front[0], start.Front[1]) / 1000) < 30 + more) return true;
        foreach (Vent vent in _map.Vents) if (at.DistanceTo(new Vector2(vent.X, vent.Y) / 1000) < 20 + more) return true;
        return false;
    }

    /// <summary>A soft line through cells, on the ground or on the bridges.</summary>
    private LifeWay WayOf(List<int> cells, Vector2? first = null, Vector2? last = null, bool sea = false)
    {
        if (sea) cells = Straight(cells);
        var line = cells.Select(Flat).ToList();
        if (first is { } a) line[0] = a;
        if (last is { } b) line.Add(b);
        if (line.Count == 1) line.Add(line[0] + new Vector2(0.5f, 0));
        float lowest = float.MaxValue, highest = float.MinValue;
        foreach (int cell in cells.Skip(1)) (lowest, highest) = (Math.Min(lowest, _search.HeightOf(cell) / 1000f), Math.Max(highest, _map.Ground[cell] / 1000f));
        var points = new List<Vector3>();
        foreach (Vector2 at in LifeWay.Soft(line))
        {
            int bridge = _map.BridgeAt(CellAt(at.X, at.Y));
            points.Add(new Vector3(at.X, bridge >= 0 && !sea ? _map.Bridges[bridge].Plan.Deck / 1000f : _land.HeightAt(at.X, at.Y), at.Y));
        }
        return new LifeWay([.. points], lowest, highest, sea ? null : [.. cells.Select(_map.BridgeAt).Where(n => n >= 0).Distinct()]);
    }

    /// <summary>A boat goes straight where it can, and not by the corners of cells.</summary>
    private List<int> Straight(List<int> cells)
    {
        var few = new List<int> { cells[0] };
        for (int at = 0; at < cells.Count - 1;)
        {
            int next = at + 1;
            for (int far = Math.Min(cells.Count - 1, at + 45); far > at + 1; far--)
            {
                float highest = float.MinValue;
                for (int n = at; n <= far; n++) highest = Math.Max(highest, Math.Max(_map.Ground[cells[n]], -1500));
                Vector2 a = Flat(cells[at]), b = Flat(cells[far]);
                bool free = true;
                int clear = Math.Min(5, (int)Math.Min(_sea[cells[at]], _sea[cells[far]]));
                for (float s = 1; s < a.DistanceTo(b) && free; s += 1.5f) { Vector2 p = a.MoveToward(b, s); int c = CellAt(p.X, p.Y); free = _onSea[c] > 0 && _sea[c] >= clear && _map.Ground[c] <= highest; }
                if (free) { next = far; break; }
            }
            // With points in between, so that the corners stay narrow.
            Vector2 from = Flat(cells[at]), to = Flat(cells[next]);
            for (float s = 12; s < from.DistanceTo(to) - 6; s += 12) { Vector2 p = from.MoveToward(to, s); few.Add(CellAt(p.X, p.Y)); }
            few.Add(cells[next]);
            at = next;
        }
        return few;
    }

    // ---- Villages ----

    private static bool IsHome(string name) => name is "apartments" or "farmhouse" or "fishing-hut" or "house-a" or "house-b" or "house-c" or "norman-a" or "norman-b" or "delta-house";

    private void FindHomes()
    {
        Landscape.Thing[] houses = [.. _land.Things.Where(t => IsHome(t.Name) && t.Size > 0.45f && t.X > 4 && t.Z > 4 && t.X < _land.MapWide - 4 && t.Z < _land.MapHigh - 4)];
        // Whoever lives within 42 m of a neighbour lives in the same village.
        int[] of = [.. Enumerable.Range(0, houses.Length)];
        int Root(int n) { while (of[n] != n) n = of[n] = of[of[n]]; return n; }
        for (int a = 0; a < houses.Length; a++)
            for (int b = 0; b < a; b++)
                if (new Vector2(houses[a].X - houses[b].X, houses[a].Z - houses[b].Z).LengthSquared() < 42 * 42) of[Root(a)] = Root(b);
        foreach (var group in Enumerable.Range(0, houses.Length).GroupBy(Root))
        {
            var homes = new List<int>();
            foreach (int n in group)
            {
                Landscape.Thing house = houses[n];
                int cell = CellAt(house.X, house.Z), number = _map.HouseAt(cell);
                int door = -1;
                float near = float.MaxValue;
                for (int dy = -7; dy <= 7; dy++)
                    for (int dx = -7; dx <= 7; dx++)
                    {
                        int at = CellAt(house.X + 2 * dx, house.Z + 2 * dy);
                        if (_onFoot[at] <= 0) continue;
                        float far = Flat(at).DistanceTo(new Vector2(house.X, house.Z)) + (IsRoad(at) ? -1.5f : 0) + 0.9f * _dice.NextSingle();
                        if (far < near) (near, door) = (far, at);
                    }
                if (door < 0) continue;
                homes.Add(Homes.Count);
                Homes.Add(new Home(new Vector3(house.X, _land.HeightAt(house.X, house.Z), house.Z), Stand(door), house.Name, number, Villages.Count, door));
            }
            if (homes.Count == 0) continue;
            Vector3 middle = homes.Aggregate(Vector3.Zero, (sum, h) => sum + Homes[h].Door) / homes.Count;
            Villages.Add(new Village(Villages.Count, middle, homes.Max(h => Homes[h].Place.DistanceTo(middle)), [.. homes]));
        }
    }

    /// <summary>Stalls, a well and benches in the middle of a village: there people meet.</summary>
    private void SetMarkets()
    {
        foreach (Village v in Villages)
        {
            if (v.Homes.Length < 4) continue;
            // Large towns have more than one.
            int markets = Math.Clamp(v.Homes.Length / 30, 1, 4);
            for (int m = 0; m < markets; m++)
            {
                Vector3 near = m == 0 ? v.Middle : Homes[One(v.Homes)].Door;
                Vector2? well = m == 0 ? WellOf(v) : null; // the land has dug one
                if ((well ?? FreeSpot(new Vector2(near.X, near.Z), 0, 14, 2, tries: 60) ?? FreeSpot(new Vector2(near.X, near.Z), 0, 26, 1, tries: 60)) is not { } square) continue;
                float turn = Any(0, Mathf.Tau);
                if (well == null) Put(LifeKind.Well, 0, 1);
                for (int n = 0; n < Math.Min(5, 1 + v.Homes.Length / 4); n++) Put(LifeKind.Stall, 5, 15);
                for (int n = 0; n < 2; n++) Put(LifeKind.Bench, 3, 10);
                Put(LifeKind.Baskets, 3, 9);

                void Put(LifeKind kind, float from, float to)
                {
                    if (FreeSpot(square, from, to, kind == LifeKind.Stall ? 1 : 0, tries: 70) is not { } at) return;
                    Take(at, kind == LifeKind.Stall ? 1 : 0);
                    Vector2 way = square - at;
                    Props.Add(new Prop(kind, Stand(at), kind == LifeKind.Well ? turn : Mathf.Atan2(way.X, way.Y), 1, One(Style.Cloth), v.Number));
                }
            }
        }
    }

    // ---- People ----

    private const int MostPeople = 640;

    private void GiveWork()
    {
        if (Homes.Count == 0) return;
        float each = Math.Clamp(MostPeople / (float)Homes.Count, 0.8f, 2.4f);
        Vector2[] washes = [.. _land.Worked.Things.Where(t => t.Shape == "amber-wash").Select(t => new Vector2(t.X, t.Z))]; // no text: there sand is washed for amber
        foreach (Village village in Villages)
        {
            // Where they meet: at the stalls and the well.
            Prop[] places = [.. Props.Where(p => p.Village == village.Number && p.Kind is LifeKind.Stall or LifeKind.Well or LifeKind.Bench && p.Village == village.Number)];
            float owed = 0;
            foreach (int number in village.Homes)
            {
                Home home = Homes[number];
                owed += each * (village.Homes.Length < 4 ? 1.5f : 1);
                if (owed < 1) continue;
                _search.Spread(home.Cell, _onFoot, 900, 175);
                var goals = new Dictionary<LifeTask, List<int>>();
                foreach (List<int> old in _goals) old.Clear();
                void Add(LifeTask task, int cell) { if (!goals.TryGetValue(task, out var list)) goals[task] = list = _goals[(int)task]; list.Add(cell); }
                foreach (int cell in _search.Reached)
                {
                    float far = _search.CostOf(cell);
                    if (far < 6) continue;
                    if (far > 90 && IsRoad(cell)) Add(LifeTask.Road, cell);
                    if (far > 125) continue;
                    if (IsShore(cell)) Add(LifeTask.Fish, cell);
                    if (KindOf(cell) is "field" or "farm" && far > 14) Add(LifeTask.Farm, cell);
                    if (KindOf(cell) is not "road" && far is > 8 and < 34) Add(LifeTask.Play, cell);
                    if (far < 90 && Homes[village.Homes[cell % village.Homes.Length]].Cell == cell) Add(LifeTask.Visit, cell);
                }
                List<int> sands = washes.Length == 0 ? [] : [.. _search.Reached.Where(c => _search.CostOf(c) is > 6 and < 170 && washes.Any(w => new Vector2((c % _map.Width + 0.5f) * 2, (c / _map.Width + 0.5f) * 2).DistanceTo(w) is > 3.4f and < 5.6f))];
                foreach (int other in village.Homes) if (other != number && _search.CostOf(Homes[other].Cell) is > 5 and < 110) Add(LifeTask.Visit, Homes[other].Cell);
                foreach (Prop place in places) if (CellAt(place.Place.X, place.Place.Z) is var at && _search.CostOf(at) is > 5 and < 125) Add(LifeTask.Market, at);
                bool sand = false;
                for (; owed >= 1; owed--)
                {
                    LifeTask task = Choose(goals, home);
                    if (goals.Count == 0 && task != LifeTask.Wash) break;
                    if (task is LifeTask.Fish && Chance(0.35f)) sand = true; // looked for below, in a search of its own
                    if (task == LifeTask.Wash) { AddWash(number, home); continue; }
                    if (sands.Count > 0 && task is (LifeTask.Fish or LifeTask.Farm) && Chance(0.6f)) { AddPerson(LifeTask.Farm, number, _search.WayTo(One(sands)), null); continue; }
                    int goal = One(goals[task]);
                    List<int> way = _search.WayTo(goal);
                    AddPerson(task, number, way, task is LifeTask.Visit or LifeTask.Market ? Beside(goal) : null);
                }
                if (!sand) continue;
                _search.Spread(home.Cell, _onSand, 900, 210);
                List<int> wet = Find(c => _map.Ground[c] is > 250 and < 1700 && _search.CostOf(c) > 40);
                if (wet.Count > 0) AddPerson(LifeTask.Pick, number, _search.WayTo(One(wet)), null);
            }
        }
    }

    /// <summary>Dry ground with the sea close by at Flood.</summary>
    private bool IsShore(int cell)
    {
        if (_map.Ground[cell] > 5200) return false;
        for (int d = 1; d <= 3; d++)
            foreach (int far in (ReadOnlySpan<int>)[cell + d, cell - d, cell + d * _map.Width, cell - d * _map.Width])
                if (_map.InGrid(far) && _map.Ground[far] < 2300) return true;
        return false;
    }

    private LifeTask Choose(Dictionary<LifeTask, List<int>> goals, Home home)
    {
        bool fisher = home.Name == "fishing-hut", farmer = home.Name == "farmhouse";
        (LifeTask Task, float Weight)[] wishes = [(LifeTask.Fish, fisher ? 5 : 2.6f), (LifeTask.Road, 2.4f), (LifeTask.Farm, farmer ? 6 : 2.2f), (LifeTask.Visit, 2.2f), (LifeTask.Market, 3.4f), (LifeTask.Play, 0.9f), (LifeTask.Wash, 0.8f)];
        float all = wishes.Sum(w => w.Task == LifeTask.Wash || goals.ContainsKey(w.Task) ? w.Weight : 0), at = _dice.NextSingle() * all;
        foreach ((LifeTask task, float weight) in wishes)
        {
            if (task != LifeTask.Wash && !goals.ContainsKey(task)) continue;
            at -= weight;
            if (at <= 0) return task;
        }
        return LifeTask.Wash;
    }

    /// <summary>A place in front of a stall, or near a door.</summary>
    private Vector2 Beside(int cell)
    {
        float way = Any(0, Mathf.Tau);
        return Flat(cell) + new Vector2(Mathf.Sin(way), Mathf.Cos(way)) * Any(1.9f, 3.1f);
    }

    private void AddPerson(LifeTask task, int home, List<int> cells, Vector2? last)
    {
        LifeWay way = WayOf(cells, last: last);
        // It begins inside of the house, so that nobody appears out of nothing.
        var inside = new Vector3(Homes[home].Place.X, way.Start.Y, Homes[home].Place.Z);
        way = new LifeWay([inside.Lerp(way.Start, 0.35f), .. way.Points], way.Lowest, way.Highest, way.Bridges);
        LifeKind kind = task switch
        {
            LifeTask.Farm => LifeKind.Farmer, LifeTask.Fish or LifeTask.Pick => Chance(0.6f) ? LifeKind.Fisher : One(Style.People), LifeTask.Play or LifeTask.Kite => LifeKind.Child, _ => One(Style.People),
        };
        LifeKind? with = (task is LifeTask.Market or LifeTask.Visit or LifeTask.Road) && Chance(0.4f) ? Chance(0.4f) ? LifeKind.Child : One(Style.People) : task == LifeTask.Fish && Chance(0.2f) ? LifeKind.Child : null;
        People.Add(new Person(kind, with, task, home, Homes[home].Village, way, One(Style.Cloth), task == LifeTask.Play ? Any(0.88f, 1.08f) : Any(0.95f, 1.07f), _dice.NextSingle()));
    }

    private void AddWash(int number, Home home)
    {
        if (FreeSpot(new Vector2(home.Door.X, home.Door.Z), 3, 13, 1) is not { } at) return;
        float turn = Any(0, Mathf.Tau);
        Take(at, 1);
        Props.Add(new Prop(LifeKind.Washing, Stand(at), turn, 1, Colors.White, home.Village));
        Vector2 beside = at + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * 0.9f;
        _search.Spread(home.Cell, _onFoot, 900, 40);
        int cell = CellAt(at.X, at.Y);
        if (_search.CostOf(cell) < 40) AddPerson(LifeTask.Wash, number, _search.WayTo(cell), beside);
    }

    /// <summary>A place where a small thing can stand: flat, dry, not on a road, and nothing else is there.</summary>
    /// <param name="wide">How much room it needs around it, in cells.</param>
    private Vector2? FreeSpot(Vector2 near, float from, float to, int wide, Func<int, bool>? like = null, int tries = 14)
    {
        for (int n = 0; n < tries; n++)
        {
            float way = Any(0, Mathf.Tau), far = Any(from, to);
            Vector2 at = near + new Vector2(Mathf.Sin(way), Mathf.Cos(way)) * far;
            float rim = 2 * wide + 8;
            if (at.X < rim || at.Y < rim || at.X > _land.MapWide - rim || at.Y > _land.MapHigh - rim) continue;
            int cell = CellAt(at.X, at.Y);
            bool free = like == null || like(cell);
            float low = float.MaxValue, high = float.MinValue;
            for (int dy = -wide; dy <= wide && free; dy++)
                for (int dx = -wide; dx <= wide && free; dx++)
                {
                    int one = cell + dy * _map.Width + dx;
                    free = _onFoot[one] > 0 && !IsRoad(one) && !_taken[one];
                    (low, high) = (Math.Min(low, _map.Ground[one]), Math.Max(high, _map.Ground[one]));
                }
            if (free && high - low < 350 * (wide + 1)) return at;
        }
        return null;
    }

    private void Take(Vector2 at, int wide)
    {
        int cell = CellAt(at.X, at.Y);
        for (int dy = -wide; dy <= wide; dy++) for (int dx = -wide; dx <= wide; dx++) if (_map.InGrid(cell + dy * _map.Width + dx)) _taken[cell + dy * _map.Width + dx] = true;
    }
}
