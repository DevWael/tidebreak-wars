namespace TidebreakWars.Rules;

// A group that is sent with an attack-move goes as one: who is ahead slows down until the others have come up, tanks go first,
// and guns, engineers and helpers stay a little behind. On the last part of a long way the first ones slow down so much that the last ones
// really come up, but nobody who is shot at does. A plain move stays what it was: everybody as quickly as he can.
public sealed partial class World
{
    private const int MarchEvery = 10;              // ticks between looks at a group
    private const int Company = 70;                 // stops of a way, some 170 m: who is further away than this is not waited for
    private const int Ease = 3;                     // stops ahead of his place in the group that nobody minds
    private const int LastPart = 160;               // stops before the end, some 400 m: here the group closes up, so that it meets the enemy together
    private const int LateOnes = 140;               // stops: so far behind him are those for whom the first ones slow down there
    private const int Slowest = 60;                 // percent of the speed of the slowest one, for whoever is far ahead there. Nobody ever stands
    private const int GunsLetPass = 55, OthersLetPass = 80; // percent of the speed of the slowest one, as long as the tanks of their group are not before them
    private const long LongWay = 450_000;            // mm in a straight line: on a shorter way everybody goes at once and as quickly as before, or an order near by would feel like tanks that do not obey
    private const int AtTheGoal = 8;                // stops before the end nobody slows down any more

    private readonly int[] _host;                   // the group that got its attack-move together, or 0
    private readonly int[] _calm;                   // the most it drives now for the sake of its group, in mm per tick, or 0; -1: it waits for those who need the ebb
    private int _hosts;                             // groups so far
    private readonly HashSet<int> _farHosts = [];   // of these, the ones with a long way before them when the order came
    private readonly List<(int Host, int Left, int Unit)> _marching = [];

    /// <summary>These go together from now on.</summary>
    private void Band(int[] units, int target)
    {
        if (units.Length < 2) return;
        _hosts++;
        long x = 0, y = 0;
        foreach (int i in units) { x += X[i]; y += Y[i]; }
        if (target >= 0 && Square(Map.CentreX(target) - x / units.Length, Map.CentreY(target) - y / units.Length) > LongWay * LongWay)
        {
            _farHosts.RemoveWhere(host => !Array.Exists(_host, h => h == host));
            _farHosts.Add(_hosts);
        }
        static long Square(long dx, long dy) => dx * dx + dy * dy;
        foreach (int i in units) if (!TypeOf(i).Jet && Kind[i] != Mover.Fixed) _host[i] = _hosts;
    }

    /// <summary>How many stops of the way a type goes ahead of the middle of its group, or behind it.</summary>
    private int RankOf(int i)
    {
        UnitType type = TypeOf(i);
        if (type.Damage == 0 || KeepsBack(i)) return -7;
        if (type.Armour == Armour.Heavy && type.Range < 70_000 || type.Screen > 0) return 4;
        return type.Range >= 80_000 || type.Guns[0].Least > 0 ? -6 : 0;
    }

    /// <summary>
    /// Where the units of one type go when a group of several kinds is sent to a place: tanks a little beyond it as they come, guns
    /// and helpers a little before it, everybody else right there. So nobody has to sort them on arrival.
    /// </summary>
    private int PlaceOfRank(int[] all, int one, int target)
    {
        int rank = Math.Sign(RankOf(one));
        if (rank == 0 || target < 0 || !Has(one, Wit.Together) || Array.TrueForAll(all, i => Math.Sign(RankOf(i)) == rank)) return target;
        long x = 0, y = 0;
        foreach (int i in all) { x += X[i]; y += Y[i]; }
        long dx = Map.CentreX(target) - x / all.Length, dy = Map.CentreY(target) - y / all.Length, far = Numbers.Sqrt(dx * dx + dy * dy);
        int away = 5000 + 2200 * Numbers.Sqrt(all.Length);
        if (far < away * 3) return target;
        int px = (int)(Map.CentreX(target) + dx * away * rank / far), py = (int)(Map.CentreY(target) + dy * away * rank / far);
        if (px < 2000 || py < 2000 || px >= (Map.Wide - 1) * Map.CellSize || py >= (Map.High - 1) * Map.CellSize) return target;
        int place = Map.CellAt(px, py);
        // Not up a cliff or into the sea.
        return Kind[one] == Mover.Air || Map.CanPark(Kind[one], place) && Map.Region(Kind[one], place) == Map.Region(Kind[one], target) && Math.Abs(Map.Ground[place] - Map.Ground[target]) < 1500 ? place : target;
    }

    /// <summary>Works out for everybody who goes with a group whether he has to slow down.</summary>
    private void March()
    {
        if (_hosts == 0 || Tick % MarchEvery != 0) return;
        _marching.Clear();
        for (int i = 0; i < Count; i++)
        {
            _calm[i] = 0;
            if (_host[i] == 0 || !Alive[i]) continue;
            if (Order[i] != OrderKind.AttackMove) continue;
            // Who fights is not on the way: nobody waits for him, and the others hurry to him.
            if (Tick - _lastSeen[i] < 2 * Tide.TicksPerSecond) { _marching.Add((_host[i], -1, i)); continue; }
            if (IsMoving(i) && _step[i] < 0 && _landsAt[i] == 0 && Has(i, Wit.Together)) _marching.Add((_host[i], Kind[i] == Mover.Air ? Numbers.Sqrt(Distance(i, _path[i][^1].Cell)) / 2400 : _path[i].Count - _next[i], i));
        }
        Muster();
        _marching.Sort();
        for (int first = 0, end; first < _marching.Count; first = end)
        {
            for (end = first + 1; end < _marching.Count && _marching[end].Host == _marching[first].Host; end++) { }
            if (_marching[first].Left < 0 || end - first < 2) continue; // somebody has met the enemy
            // The units stand in the order of what they have before them. A window over those who are near enough moves along.
            int from = first, to = first, slowest = int.MaxValue;
            bool led = false;
            for (int n = first; n < end; n++) { slowest = Math.Min(slowest, SpeedOf(_marching[n].Unit)); led |= RankOf(_marching[n].Unit) > 0; }
            long sum = 0;
            for (int n = first; n < end; n++)
            {
                (_, int left, int i) = _marching[n];
                bool closes = left < LastPart && _farHosts.Contains(_host[i]) && Has(i, Wit.Closes);
                int company = closes ? LateOnes : Company;
                for (; to < end && _marching[to].Left <= left + company; to++) sum += Place(_marching[to]);
                for (; _marching[from].Left < left - company; from++) sum -= Place(_marching[from]);
                int others = to - from - 1;
                if (_calm[i] < 0 || others == 0 || left < AtTheGoal || Hurries(i)) continue;
                long ahead = (sum - Place(_marching[n])) / others - Place(_marching[n]);
                int ease = Ease + others / 10;               // a long column cannot be short
                if (ahead <= ease) continue;
                // The tanks are often the slowest: if nobody went slower than they do, those that set out before them would arrive before them.
                int least = Tick - _lastHit[i] <= 5 * Tide.TicksPerSecond ? 100 : closes ? Slowest : led && RankOf(i) <= 0 && Has(i, Wit.Passes) ? RankOf(i) < 0 ? GunsLetPass : OthersLetPass : 100;
                _calm[i] = Math.Max(40, slowest * (int)Math.Max(least, 140 - (ahead - ease) * 5) / 100);
            }
        }

        // What it has before it, as if it stood at its place in the group.
        int Place((int Host, int Left, int Unit) one) => one.Left + RankOf(one.Unit);
    }

    private bool HoldsBack(int i) => _calm[i] < 0 && _step[i] < 0 && IsMoving(i) && Order[i] == OrderKind.AttackMove;

    private readonly Dictionary<int, (long Waits, long All, long Gate)> _musters = [];

    /// <summary>
    /// A part of a group stands on the shore until the ebb, and the others could cross at once: they would come alone and be lost one after the other.
    /// So they go no further than the place where the first ones wait. Who is shot at or shoots does not wait.
    /// </summary>
    private void Muster()
    {
        _musters.Clear();
        foreach ((int host, _, int i) in _marching)
        {
            (long waits, long all, long gate) = _musters.GetValueOrDefault(host, (0, 0, long.MaxValue));
            all += TypeOf(i).Cost;
            if (GateOf(i) is >= 0 and var cell) (waits, gate) = (waits + TypeOf(i).Cost, Math.Min(gate, Map.Between(cell, _path[i][^1].Cell)));
            _musters[host] = (waits, all, gate);
        }
        foreach ((int host, int left, int i) in _marching)
        {
            if (left < 0 || !Has(i, Wit.Musters) || Tick - _lastHit[i] < 5 * Tide.TicksPerSecond || Hurries(i)) continue;
            (long waits, long all, long gate) = _musters[host];
            if (waits * 4 < all || GateOf(i) >= 0 || Kind[i] != Mover.Air && !Map.NeverCloses(Kind[i], CellOf(i))) continue;
            // As far as the next place where it could stand: is that beyond the shore on which the others wait?
            List<PathFinder.Stop> path = _path[i];
            int goal = path[^1].Cell;
            for (int n = _next[i], near = n + 6; n < path.Count; n++)
            {
                if (Map.Between(path[n].Cell, goal) < gate) { _calm[i] = -1; break; }
                if (n >= near && (Kind[i] == Mover.Air || Map.NeverCloses(Kind[i], path[n].Cell))) break;
            }
        }
    }

    /// <summary>Where it has to wait for the sea on its way, or -1.</summary>
    private int GateOf(int i)
    {
        if (!IsMoving(i)) return -1;
        List<PathFinder.Stop> path = _path[i];
        for (int n = _next[i]; n < path.Count; n++) if (path[n].NotBefore > Tick + 3 * Tide.TicksPerSecond) return path[n].Cell;
        return -1;
    }

    /// <summary>Nobody dawdles where the sea comes soon.</summary>
    private bool Hurries(int i)
    {
        if (Kind[i] == Mover.Air) return false;
        int cell = CellOf(i);
        Mover kind = Map.Shore(Kind[i]);
        return !Map.NeverCloses(kind, cell) && Map.UntilClosed(kind, cell, Tick) < 90 * Tide.TicksPerSecond || OnQuicksand(i);
    }
}
