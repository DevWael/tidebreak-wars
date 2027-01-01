using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The lorry of a base: from the main building to one of the works and home again, and the gate opens for it. Only for the eye, only in the bases of the player's own side:
// it goes around whatever stands there, waits for the army, and nobody can hit it or follow it. docs/bases-work.md.
public sealed partial class LifeView
{
    private enum Errand { Waits, Goes, Unloads, Returns }

    private sealed class Lorry
    {
        public Errand Errand;
        public int Home = -1, HomeId, To = -1, ToId;    // slots of buildings, and who they were
        public LifeWay? Way;
        public float Far, Pace, Timer, Roll, Turned, Stuck, Shown, Aside; // Aside: how far it has pulled over to its left for somebody of the army, in m
        public Task<LifeWay?>? Search;
        public int Last = -1;                           // where it went the last time, so that it goes somewhere else
        public int Seed;
    }

    private const int MostLorries = 2;                  // of one player
    private const float LorryPace = 5.2f, LorryHalf = 2.6f, Gate = 5.0f;
    private readonly Dictionary<int, Lorry> _lorries = []; // by player * MostLorries + number
    private readonly Dictionary<int, float> _gates = [];   // by building: until when somebody needs its gate, in seconds of the match
    private LifeSearch? _roads;
    private byte[]? _prices;
    private Task? _searches; // only one way is looked for at a time, on the same paper
    /// <summary>For tests: lorries on their way, and the ones that stand inside of a building.</summary>
    internal int Hauling { get; private set; }
    internal int LorriesWrong { get; private set; }
    internal Vector3 LorryAt { get; private set; }
    internal int Unloading { get; private set; } // men with crates

    /// <summary>Whether somebody goes in or out there now: then the gate is open.</summary>
    public bool NeedsGate(int building) => _gates.TryGetValue(building, out float until) && _time < until && _time > until - 12;

    private static bool Receives(UnitType type) => type.Role is Role.Factory or Role.GoldRefinery or Role.OilRefinery or Role.Airfield or Role.Power or Role.Tech or Role.Silo or Role.NationalWeapon or Role.GiantDock or Role.Barracks or Role.Extractor;

    private bool Is(int slot, int id) => slot >= 0 && slot < _moment.Now.Count && _moment.Now.Alive[slot] && _moment.Now.Id[slot] == id && _moment.Now.Unfolded[slot] >= 1;

    /// <summary>A place before the front of a building.</summary>
    /// <param name="aside">To the left of who looks out of it.</param>
    private Vector3 Before(int slot, float ahead, float aside = 0)
    {
        Snapshot now = _moment.Now;
        UnitType type = _battle.Match.World.Types[now.Type[slot]];
        Vector3 at = now.Place[slot] + new Basis(Vector3.Up, now.Heading[slot]) * (BuildingLife.GateOf(type) + new Vector3(aside, 0, ahead));
        at.Y = _land.HeightAt(at.X, at.Z);
        return at;
    }

    /// <summary>What is made in a hall drives out of the middle of its gate, so the lorry stands beside that way. Right of it: on the other side is the forklift.</summary>
    private float GateSide(int slot) => _battle.Match.World.Types[_moment.Now.Type[slot]] is { Role: Role.Factory or Role.GiantDock } type ? -Math.Min(type.Wide * Map.CellSize / 2000f - 1.5f, 8) : 0;

    private void ShowLorries(float delta)
    {
        Hauling = LorriesWrong = Unloading = 0;
        if (!BuildingLife.Rich) return;
        Snapshot now = _moment.Now;
        if (now.Tick % 20 == 0 || _lorries.Count == 0) HireLorries(now);
        foreach (Lorry it in _lorries.Values) Drive(it, now, delta);
    }

    /// <summary>One for each main building of the own side, and a second one when the base has grown.</summary>
    private void HireLorries(Snapshot now)
    {
        Span<int> count = stackalloc int[16];
        count.Clear();
        for (int i = 0; i < now.Count; i++) if (now.Alive[i] && now.Kind[i] == Mover.Fixed && now.Team[i] == now.Eyes && now.Player[i] < 16) count[now.Player[i]]++;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] != Mover.Fixed || now.Team[i] != now.Eyes || now.Player[i] >= 16 || now.Unfolded[i] < 1 || now.Legs[i] || now.Floats[i] || _battle.Match.World.Types[now.Type[i]].Role != Role.Command) continue;
            for (int n = 0; n < (count[now.Player[i]] > 12 ? MostLorries : 1); n++)
            {
                int key = now.Player[i] * MostLorries + n;
                if (_lorries.TryGetValue(key, out Lorry? known) && Is(known.Home, known.HomeId)) continue;
                _lorries[key] = new Lorry { Home = i, HomeId = now.Id[i], Timer = Any(3, 9) + 14 * n, Seed = key, Turned = 1 };
            }
        }
    }

    private void Drive(Lorry it, Snapshot now, float delta)
    {
        if (!Is(it.Home, it.HomeId)) return;
        bool hides = _hides[it.Home] || _fights.Quiet(now.Place[it.Home], _time) < 14 || _moment.Wet && it.Errand == Errand.Waits;
        switch (it.Errand)
        {
            case Errand.Waits:
                if (it.Search is { IsCompleted: true } found)
                {
                    it.Search = null;
                    if (found.IsFaulted) { _ = found.Exception; it.Timer = 60; }
                    else if (found.Result is { } way && Is(it.To, it.ToId)) (it.Way, it.Far, it.Pace, it.Errand, it.Stuck) = (way, 0, 0, Errand.Goes, 0);
                    else it.Timer = Any(8, 15);
                }
                else if (it.Search == null && !hides && (it.Timer -= delta) <= 0) Ask(it, now);
                break;
            case Errand.Unloads:
                it.Timer -= delta;
                if (Is(it.To, it.ToId)) _gates[it.To] = _time + 1;
                if (it.Timer <= 0 || hides) (it.Errand, it.Stuck) = (Errand.Returns, 0);
                break;
            default:
                Hauling++;
                bool back = it.Errand == Errand.Returns;
                if (!back && (hides || !Is(it.To, it.ToId))) { it.Errand = Errand.Returns; back = true; }
                float length = it.Way!.Length, left = back ? it.Far : length - it.Far, wanted = Math.Min(LorryPace * (hides ? 1.4f : 1), 0.5f + left * 0.5f);
                if (Math.Abs(it.Turned - (back ? 1 : 0)) > 0.02f) wanted = Math.Min(wanted, 0.9f);
                Vector3 here = it.Way.At(it.Far, out float leads);
                if (Army(here, leads + (back ? Mathf.Pi : 0), LorryHalf + 1.5f + it.Pace * 0.8f)) { wanted = 0; it.Stuck += delta; } else it.Stuck = Math.Max(0, it.Stuck - delta);
                if (it.Stuck > 9 && !back) (it.Errand, it.Stuck, back) = (Errand.Returns, 0, true);
                it.Pace = Mathf.MoveToward(it.Pace, wanted, delta * (wanted < it.Pace ? 6 : 1.8f));
                it.Far = Math.Clamp(it.Far + it.Pace * delta * (back ? -1 : 1), 0, length);
                it.Turned = Mathf.MoveToward(it.Turned, back ? 1 : 0, delta * 0.42f);
                if (!back && left < 9 && Is(it.To, it.ToId)) _gates[it.To] = _time + 2;
                if (left < 0.25f) (it.Errand, it.Timer, it.Last) = back ? (Errand.Waits, Any(9, 20), it.To) : (Errand.Unloads, Any(8, 12), it.Last);
                break;
        }
        if (it.Way == null) return; // it is still in the yard
        Vector3 place = it.Way.At(it.Far, out float heading);
        heading = Smooth(it.Way, it.Far, heading) + it.Turned * Mathf.Pi;
        it.Aside = Mathf.MoveToward(it.Aside, GivesWay(it, place, heading), delta * 4.5f);
        place += new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading)) * it.Aside;
        // Who builds in its way: it is gone from there, and begins again at home.
        if (Inside(place)) { LorriesWrong++; (it.Way, it.Errand, it.Timer, it.Shown, it.Turned, it.Aside) = (null, Errand.Waits, 20, 0, 1, 0); return; }
        it.Shown = Mathf.MoveToward(it.Shown, hides && it.Errand == Errand.Waits ? 0 : 1, delta * 0.8f);
        if (it.Shown <= 0.02f || !_crowd.Sees(place, 6) || place.Y < _moment.Level + 0.05f || !IsSeen(place)) return;
        var ahead = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        if (it.Seed == 0) LorryAt = place;
        it.Roll = (it.Roll + it.Pace * delta / LifeModels.WheelOf(LifeKind.Lorry)) % Mathf.Tau;
        place.Y = _land.HeightAt(place.X, place.Z);
        Basis turn = OnSlope(place, heading, LorryHalf);
        float lamp = _moment.Dark > 0.1f && !hides ? 1 : 0;
        _crowd.Put(LifeKind.Lorry, new Transform3D(turn.Scaled(Vector3.One * 1.1f * Mathf.SmoothStep(0, 1, it.Shown)), place), BuildingModels.IsBrick(_battle.Match.World.Types[now.Type[it.Home]]) ? Olive : Ochre, 0, it.Roll, lamp);
        if (lamp > 0 && it.Pace > 0.3f) Cone(place + ahead * LorryHalf, heading, 20, 8, new Color(1f, 0.88f, 0.66f) * 0.7f);
        if (it.Errand != Errand.Unloads || hides || !Is(it.To, it.ToId) || _moment.Zoom > 200) return;
        // Two men bring its crates to the gate.
        Vector3 door = Before(it.To, 0.3f, GateSide(it.To) * 0.35f), side = new(ahead.Z, 0, -ahead.X), tail = place - ahead * (LorryHalf + 0.4f) + side * (side.Dot(door - place) < 0 ? -1.7f : 1.7f); // beside it, and not through it
        for (int n = 0; n < 2; n++)
        {
            float round = 2 * tail.DistanceTo(door) / 1.6f, at = (_time + n * round / 2) % round / round;
            bool empty = at > 0.5f;
            Vector3 from = empty ? door : tail, to = empty ? tail : door, here = from.Lerp(to, at * 2 % 1), way = to - from;
            here.Y = _land.HeightAt(here.X, here.Z);
            if (Inside(here)) continue;
            Serves(it.Home, 40 + n);
            Put(LifeKind.Worker, new Transform3D(Turned(Mathf.Atan2(way.X, way.Z), Tall), here), _overall[(it.Seed + n) % 4], empty ? 0 : 0.08f, at * round * 1.6f * 3.9f, 0.46f, empty ? 0 : 1.2f, 0);
            AtWork++;
            Unloading++;
        }
    }

    /// <summary>An army does not see it and would drive through it. So it pulls over, to the side on which there is more room, as long as no wall is there.</summary>
    private float GivesWay(Lorry it, Vector3 place, float heading)
    {
        const float half = 2.4f, most = 6;
        var left = new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading));
        float wanted = 0;
        foreach ((int unit, float wide) in _near.Around(place, 12))
        {
            if (_moment.Now.Kind[unit] is Mover.Fixed or Mover.Air || !_moment.Now.Moving[unit]) continue;
            Vector3 gap = place - _moment.Now.Place[unit];
            float room = wide + half, across = gap.X * left.X + gap.Z * left.Z;
            if (new Vector2(gap.X, gap.Z).Length() > room + 3) continue;
            float aside = across >= 0 ? room - across : -room - across;
            if (Math.Abs(aside) > Math.Abs(wanted) && Math.Sign(aside) == Math.Sign(across >= 0 ? 1 : -1)) wanted = aside;
        }
        wanted = Math.Clamp(wanted, -most, most);
        if (wanted != 0 && Inside(place + left * (wanted + Math.Sign(wanted) * 1.5f))) wanted = Inside(place - left * (wanted + Math.Sign(wanted) * 1.5f)) ? 0 : -wanted;
        return wanted;
    }

    /// <summary>Whether somebody of the army stands in the way.</summary>
    private bool Army(Vector3 place, float heading, float reach)
    {
        Vector3 at = place + new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * reach;
        foreach ((int unit, float wide) in _near.Around(at, 7))
            if (_moment.Now.Kind[unit] is not (Mover.Fixed or Mover.Air) && new Vector2(_moment.Now.Place[unit].X - at.X, _moment.Now.Place[unit].Z - at.Z).Length() < wide + 1.8f) return true;
        return false;
    }

    private bool Inside(Vector3 place)
    {
        foreach ((int unit, _) in _near.Around(place, 2))
        {
            if (_moment.Now.Kind[unit] != Mover.Fixed) continue;
            UnitType type = _battle.Match.World.Types[_moment.Now.Type[unit]];
            Vector3 gap = place - _moment.Now.Place[unit];
            if (Math.Abs(gap.X) < type.Wide * Map.CellSize / 2000f - 0.3f && Math.Abs(gap.Z) < type.Deep * Map.CellSize / 2000f - 0.3f) return true;
        }
        return false;
    }

    /// <summary>Chooses where to go next, and looks for a way beside the game.</summary>
    private void Ask(Lorry it, Snapshot now)
    {
        it.Timer = 4;
        if (_searches is { IsCompleted: false }) return;
        (float best, int to) = (float.MaxValue, -1);
        var stand = new List<Vector4>(); // the middle of each building, and half of its ground
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] != Mover.Fixed || now.Remembered[i] || now.Place[i].DistanceSquaredTo(now.Place[it.Home]) > 190 * 190) continue;
            UnitType type = _battle.Match.World.Types[now.Type[i]];
            stand.Add(new Vector4(now.Place[i].X, now.Place[i].Z, type.Wide * Map.CellSize / 2000f, type.Deep * Map.CellSize / 2000f));
            if (i == it.Home || i == it.Last || now.Player[i] != now.Player[it.Home] || !Receives(type) || type.OnWater || now.Legs[i] || now.Floats[i] || now.Unfolded[i] < 1 || _hides[i]) continue;
            float far = now.Place[i].DistanceTo(now.Place[it.Home]);
            if (far > 130) continue;
            float dear = far * 0.5f + Any(0, 60) - (type.Role is Role.Factory or Role.Airfield or Role.GoldRefinery ? 25 : 0); // the near ones and the large works more often
            if (dear < best) (best, to) = (dear, i);
        }
        if (to < 0) { it.Timer = 15; return; }
        (it.To, it.ToId) = (to, now.Id[to]);
        Vector3 from = Before(it.Home, Gate + it.Seed % MostLorries * 3.4f), goal = Before(to, Gate - 1, GateSide(to));
        int low = (int)(_moment.Level * 1000) + 300;
        _searches = it.Search = Beside.Run(() => WayFor(from, goal, stand, low));
    }

    private LifeWay? WayFor(Vector3 from, Vector3 to, List<Vector4> stand, int low)
    {
        LifeSearch search = _roads ??= new LifeSearch(_map, apart: true);
        byte[] prices = _prices ??= new byte[_map.Cells];
        Array.Clear(prices);
        const float metre = Map.CellSize / 1000f, rim = 1.4f, wide = 55;
        int left = Math.Max(1, (int)((Math.Min(from.X, to.X) - wide) / metre)), right = Math.Min(_map.Wide - 2, (int)((Math.Max(from.X, to.X) + wide) / metre)), top = Math.Max(1, (int)((Math.Min(from.Z, to.Z) - wide) / metre)), down = Math.Min(_map.High - 2, (int)((Math.Max(from.Z, to.Z) + wide) / metre));
        for (int z = top; z <= down; z++)
            for (int x = left; x <= right; x++)
            {
                int cell = z * _map.Width + x;
                if (_map.Ground[cell] > low && _map.CanPark(Mover.Land, cell)) prices[cell] = LifeSearch.Price(1);
            }
        foreach (Vector4 one in stand)
            for (int z = Math.Max(top, (int)((one.Y - one.W - 5) / metre)); z <= Math.Min(down, (int)((one.Y + one.W + 5) / metre)); z++)
                for (int x = Math.Max(left, (int)((one.X - one.Z - 5) / metre)); x <= Math.Min(right, (int)((one.X + one.Z + 5) / metre)); x++)
                {
                    float off = Math.Max(Math.Abs((x + 0.5f) * metre - one.X) - one.Z, Math.Abs((z + 0.5f) * metre - one.Y) - one.W);
                    int cell = z * _map.Width + x;
                    if (off < rim) prices[cell] = 0; else if (off < 4 && prices[cell] > 0) prices[cell] = LifeSearch.Price(1.8f); // not along the walls
                }
        int start = Nearest(from), end = Nearest(to);
        if (start < 0 || end < 0) return null;
        search.Spread(start, prices, 700, 260);
        if (search.CostOf(end) >= float.MaxValue) return null;
        List<Vector2> line = [.. search.WayTo(end).Select(c => new Vector2(_map.CentreX(c) / 1000f, _map.CentreY(c) / 1000f))];
        line = LifeWay.Soft(line, 3);
        if (line.Count < 3) return null;
        return new LifeWay([.. line.Select(p => new Vector3(p.X, _land.HeightAt(p.X, p.Y), p.Y))], 0, 0);

        // In a narrow base something may stand right before the door.
        int Nearest(Vector3 place)
        {
            int middle = CellAt(place), best = -1;
            if (middle < 0) return -1;
            const int reach = 8;
            for (int z = -reach; z <= reach; z++)
                for (int x = -reach; x <= reach; x++)
                    if (middle + z * _map.Width + x is var cell && cell >= 0 && cell < prices.Length && prices[cell] > 0 && (best < 0 || Off(cell) < Off(best))) best = cell;
            return best;
            float Off(int cell) => new Vector2(_map.CentreX(cell) / 1000f - place.X, _map.CentreY(cell) / 1000f - place.Z).LengthSquared();
        }
    }
}
