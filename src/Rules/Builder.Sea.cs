namespace TidebreakWars.Rules;

// Submarines: how the computer uses its own, and how it hunts those of the enemy. It knows no more of them than a player:
// where each one was seen last.
public sealed partial class Builder
{
    private const int Traced = 75 * Second, Fresh = 30 * Second;   // how long a trace is worth a search by ships, and by a drone
    private const int LiesInWait = 48_000, TooFar = 58_000;        // mm from its prey: out of reach of most sonar, within reach of a torpedo

    /// <summary>The enemy submarines that it has met and not seen fall, with the place where each was seen last.</summary>
    private List<(int Unit, int Cell, int Age)> Submarines()
    {
        var known = new List<(int, int, int)>();
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || _world.TypeOf(i).Dives == 0 || !View.HasMet(i) || View.SawFall(i)) continue;
            (int x, int y, _, int tick) = View.LastSeen(i);
            known.Add((i, MiddleOf(i, x, y), _world.Tick - tick));
        }
        return known;
    }

    /// <summary>What the enemy is known to have on water that its own ships can reach, in brine-fire. A yard counts half: ships may come from it.</summary>
    private int Afloat() => 1000 + Enemies().Where(e => _world.TypeOf(e.Unit).Armour == Armour.Hull && _world.Map.Region(Mover.Ship, NearestWater(e.Cell)) == _world.Map.Region(Mover.Ship, _world.Map.Harbour(_start))).Sum(e => _world.TypeOf(e.Unit) is { IsBuilding: true } yard ? yard.Cost / 2 : _world.TypeOf(e.Unit).Cost);

    /// <summary>Whoever hears submarines goes to where one was seen last, and a drone comes along to sweep the place.</summary>
    private void HuntSubmarines()
    {
        if (_level == BotLevel.Easy) return;
        int tick = _world.Tick;
        var called = new HashSet<int>();                            // only asked, never gone through
        foreach ((int submarine, int at, int age) in Submarines())
        {
            if (age > Traced) continue;
            int[] hunters = [.. _mine.Where(i => _role[i] == Post.Army && !called.Contains(i) && _world.TypeOf(i).Sonar > 0 && _world.Types.Blow(_world.Type[i], _world.Type[submarine]) > 0 && _world.Aim[i] < 0
                && _world.Health[i] > _world.TypeOf(i).Health * 50 && tick - _sentAt[i] > 8 * Second && Far(_world.CellOf(i), at) < 170_000L * 170_000 && MayGo(i, at)).OrderBy(i => Far(_world.CellOf(i), at)).Take(3)];
            foreach (int i in hunters) { _sentAt[i] = tick; called.Add(i); }
            if (hunters.Length > 0) Give(OrderKind.AttackMove, at, hunters, cautious: true);
            if (age > Fresh || View.CanSee(submarine)) continue;
            int drone = _mine.Where(i => _world.TypeOf(i).Role == Role.Scout && !called.Contains(i)).OrderBy(i => Far(_world.CellOf(i), at)).FirstOrDefault(-1);
            if (drone < 0 || Flak(_world.CellOf(drone), at) > 0) continue;
            called.Add(drone);
            (_way[drone], _sentAt[drone]) = (at, tick);
            Give(OrderKind.Move, at, [drone]);
        }
    }

    /// <summary>
    /// Its submarines do not wait for the Flood. They lie in wait beside ships and harbours of the enemy, in water that stays
    /// deep long enough, and leave when too much is there that could sink them.
    /// </summary>
    private void Prowl()
    {
        if (_level == BotLevel.Easy) return;
        // An attack over the flats is over when the sea falls: there they would lie in the open.
        if (!_world.Map.Clock.Still && _world.Map.Clock.Phase(_world.Tick) is TidePhase.Falling or TidePhase.Ebb)
        {
            int[] late = [.. _mine.Where(i => _role[i] == Post.Attacker && _world.TypeOf(i).Dives > 0)];
            foreach (int i in late) (_role[i], _sentAt[i]) = (Post.Army, _world.Tick);
            if (late.Length > 0) Give(OrderKind.Retreat, -1, late);
        }
        int[] boats = [.. _mine.Where(i => _world.TypeOf(i).Dives > 0 && _world.Health[i] > _world.TypeOf(i).Health * (_role[i] switch { Post.Prowler => 55, Post.Army => 90, _ => 101 }))]; // whoever is at the dock stays until it is whole
        foreach (int i in _mine) if (_role[i] == Post.Prowler && !boats.Contains(i)) _role[i] = Post.Army; // it goes home for repairs
        if (boats.Length == 0) return;
        int first = boats[0], here = _world.CellOf(first), best = -1, home = _world.Map.Harbour(_start);
        long most = 0, ours = boats.Sum(i => (long)_world.TypeOf(i).Cost * _world.Health[i] / (_world.TypeOf(i).Health * 100));
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.Types.GunFor(_world.Type[first], _world.Type[enemy]) is not { Flight: Flight.Torpedo }) continue;
            long danger = 0;
            foreach ((int other, int there) in Enemies())
                if (_world.Types.GunFor(_world.Type[other], _world.Type[first]) is { } gun && Far(at, there) < (gun.Range + 10_000L) * (gun.Range + 10_000L)) danger += _world.TypeOf(other).Cost * (_world.TypeOf(other).Sonar > 0 ? 10 : 6) / 10;
            if (danger > ours * 12 / 10) continue;
            long worth = _world.TypeOf(enemy).Cost * 100_000L / (100_000 + Numbers.Sqrt(Far(here, at)));
            if (worth <= most || Ambush(at, first) is not (>= 0 and var goal)) continue;
            (most, best) = (worth, goal);
        }
        int[] free = [.. boats.Where(i => best < 0 ? _role[i] == Post.Prowler && CanSail(i, home) : _world.Aim[i] < 0 && (_role[i] == Post.Army || Far(_way[i], best) > 20_000L * 20_000 && _world.Tick - _sentAt[i] > 6 * Second))];
        foreach (int i in free) (_role[i], _way[i], _sentAt[i]) = (best < 0 ? Post.Army : Post.Prowler, best, _world.Tick);
        if (free.Length > 0) Give(OrderKind.Move, best < 0 ? home : best, free);
    }

    private int[]? _basins;                         // for each cell that ships can always sail: the number of its piece of sea, from 1 on

    /// <summary>Whether a submarine gets to a place without having to wait on the way: by water that never dries out, or while it is Flood.</summary>
    private bool CanSail(int boat, int cell)
    {
        Map map = _world.Map;
        if (_basins == null)
        {
            _basins = new int[Map.Cells];
            var queue = new Queue<int>();
            for (int start = 0, next = 0; start < Map.Cells; start++)
            {
                if (_basins[start] > 0 || !IsOpen(start)) continue;
                _basins[start] = ++next;
                queue.Enqueue(start);
                while (queue.TryDequeue(out int from))
                    foreach (int to in (ReadOnlySpan<int>)[from - 1, from + 1, from - Map.Width, from + Map.Width])
                    {
                        if (!Map.InGrid(to) || _basins[to] > 0 || Math.Abs(to % Map.Width - from % Map.Width) > 1 || !IsOpen(to)) continue;
                        _basins[to] = next;
                        queue.Enqueue(to);
                    }
            }
        }
        int here = _world.CellOf(boat);
        if (_basins[here] > 0 && _basins[here] == _basins[cell]) return true;
        return map.Clock.Phase(_world.Tick) == TidePhase.Flood && map.Clock.TicksToNextPhase(_world.Tick) > Numbers.Sqrt(Far(here, cell)) * 3L / 2 / _world.SpeedOf(boat);
        bool IsOpen(int c) => map.Has(c) && map.NeverCloses(Mover.Ship, c);
    }

    /// <summary>The place nearest to a submarine from which it reaches its prey and stays hidden, or -1.</summary>
    private int Ambush(int prey, int boat)
    {
        Map map = _world.Map;
        int centre = Turn(prey), region = map.Region(Mover.Ship, _world.CellOf(boat)), best = -1;
        long nearest = long.MaxValue;
        for (int dy = -TooFar / Map.CellSize; dy <= TooFar / Map.CellSize; dy += 3)
            for (int dx = -TooFar / Map.CellSize; dx <= TooFar / Map.CellSize; dx += 3)
            {
                int x = centre % Map.Width + dx, y = centre / Map.Width + dy;
                if (!OnMap(x, y)) continue;
                int cell = Turn(y * Map.Width + x);
                long far = Far(cell, prey), way = Far(cell, _world.CellOf(boat));
                if (far > (long)TooFar * TooFar || far < (long)LiesInWait * LiesInWait || way >= nearest || map.Region(Mover.Ship, cell) != region || !map.CanPark(Mover.Ship, cell) || !CanSail(boat, cell)) continue;
                int there = _world.Tick + Numbers.Sqrt(way) / _world.SpeedOf(boat);
                if (!_world.IsDeepAround(cell, there) || !_world.IsDeepAround(cell, there + 25 * Second)) continue;
                (nearest, best) = (way, cell);
            }
        return best;
    }
}
