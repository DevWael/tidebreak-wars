namespace TidebreakWars.Rules;

// Landings, as the computer does them: it fills a transport, brings it to the back of a base or to a gold field, a vent or a refinery
// far from the army of its enemy, and lets everybody out there. A ship goes at high water, when the enemy's tanks are at home and
// nobody drives between the bases; an aircraft goes when its army fights at the front. Those who float or fly attack at the front at
// the same moment. Who has done his work there and cannot go on by land is fetched again. When nobody comes for him he goes for
// whatever he can reach, so nobody stands at a shore for ever. All of it asks what a type can do: seats, way of moving, weapons.
public sealed partial class Builder
{
    /// <param name="From">The tick from which it thinks of landings.</param>
    /// <param name="Rest">Ticks between two of them.</param>
    /// <param name="Transports">How many it wants.</param>
    /// <param name="Army">Strength that it has to have before it sends somebody away.</param>
    /// <param name="Share">How much of the army goes along at most, in percent.</param>
    private sealed record LandingHabits(int From, int Rest, int Transports, int Army, int Share);

    private LandingHabits OnLandings => _level switch
    {
        BotLevel.Easy => new(10 * Minute, 5 * Minute, 1, 8, 40),
        BotLevel.Medium => new(8 * Minute, 4 * Minute, 1, 12, 35),
        BotLevel.Hard => new(7 * Minute, 3 * Minute, 2, 14, 35),
        _ => new(6 * Minute, 2 * Minute, 2, 14, 35),
    };

    private enum Landing : byte { None, Loading, Going, Ashore, Back }

    /// <summary>For the match tool: the players who land nowhere, to see what it is worth.</summary>
    internal static Func<Match, byte, bool>? Landless;

    private const int LoadsFor = 60 * Second;       // so long a transport waits for those who are late
    private const int SailsBefore = 20 * Second;    // so long before high water a ship begins to load
    private const int GoesFor = 4 * Minute;         // so long it may be on its way
    private const int FetchesFor = 2 * Minute;      // so long somebody waits to be fetched
    private const int FromGoal = 110_000;           // mm: so near to its goal somebody has to come ashore
    private const int WorksWithin = 130_000;        // mm: what he goes for from there by himself
    private const int NearShore = 70_000;           // mm: what stands so near to a landing shoots at it

    private Landing _stage;
    private readonly List<int> _party = [], _ferries = []; // as ids: who goes along, and in what
    private readonly List<int> _theirCores = [];    // only while it looks for a goal
    private int _landing, _shoreAt = -1, _stagedAt, _nextLanding, _looksAt, _landings; // the goal, the ground where they come out, since when this stage goes on
    private readonly Dictionary<(int Goal, int Lane), (int Water, int Shore)> _shores = []; // only looked up

    /// <summary>How many landings it has begun.</summary>
    internal int Landings => _landings;
    /// <summary>For tests and the match tool: who is at a foreign shore without a transport.</summary>
    internal IEnumerable<int> Ashore => _stage is Landing.Ashore or Landing.Back ? _party.Select(_world.SlotOf).Where(i => i >= 0 && !_world.IsAboard(i)) : [];
    /// <summary>For the match tool: everybody who takes part in a landing now, and the transports.</summary>
    internal IEnumerable<int> OnLanding => _party.Concat(_ferries).Select(_world.SlotOf).Where(i => i >= 0);

    internal string LandingNow => $"{_stage} with {_party.Count} in {_ferries.Count}{(_landing > 0 && _stage != Landing.None ? $" for {Enemies().FirstOrDefault(e => e.Cell == _landing) switch { (0, 0) => "nothing", var e => _world.TypeOf(e.Unit).Name }}, {Metres(Base, _landing)} m away" : "")}";

    private bool Lands => !_match.IsSiege && Landless?.Invoke(_match, _player) != true;

    /// <summary>How many more transports it wants of a type now: a ship only when there is a shore for it, and one more when somebody waits to be fetched.</summary>
    private int TransportsWanted(UnitType unit)
    {
        if (!Lands || _world.Tick < OnLandings.From * _character.Landings / 100 - Minute || _many && Ruined || Strength(_mine) < OnLandings.Army) return 0;
        int have = _mine.Count(i => _world.TypeOf(i).Seats > 0) + Me.Queue.Count(j => _world.Types[j.Type].Seats > 0) + _world.Types.All.Sum(t => _grows && t.Seats > 0 ? _ordered[t.Index] : 0);
        if (have >= (_stage == Landing.Back && !_ferries.Any(f => _world.SlotOf(f) >= 0) ? 1 : OnLandings.Transports)) return 0;
        // One of each kind first. By sea there are more places inside, by air it is quicker.
        bool same = _mine.Any(i => _world.TypeOf(i).Seats > 0 && _world.Kind[i] == unit.Mover);
        if (same && _buildings.Any(b => _world.TypeOf(b).Makes.Any(t => _world.Types[t].Seats > 0 && _world.Types[t].Mover != unit.Mover))) return 0;
        return unit.Mover == Mover.Ship && Map.Region(Mover.Ship, Map.Harbour(_start)) < 0 ? 0 : 1;
    }

    private void Land()
    {
        if (!Lands) return;
        _party.RemoveAll(id => _world.SlotOf(id) is var i && (i < 0 || _world.Player[i] != _player));
        _ferries.RemoveAll(id => _world.SlotOf(id) is var i && (i < 0 || _world.Player[i] != _player));
        switch (_stage)
        {
            case Landing.None: BeginLanding(); break;
            case Landing.Loading: LoadParty(); break;
            case Landing.Going: WatchLanding(); break;
            case Landing.Ashore: LeadAshore(); break;
            case Landing.Back: FetchBack(); break;
        }
    }

    private void Enter(Landing stage) => (_stage, _stagedAt) = (stage, _world.Tick);

    /// <summary>It is over: everybody belongs to the army again, and the transports go home.</summary>
    private void EndLanding()
    {
        foreach (int id in _party) if (_world.SlotOf(id) is >= 0 and var i) (_role[i], _way[i], _sentAt[i]) = (Post.Army, -1, _world.Tick);
        foreach (int id in _ferries) if (_world.SlotOf(id) is >= 0 and var i) { _role[i] = Post.Army; GoHome(i); }
        _party.Clear();
        _ferries.Clear();
        _nextLanding = _world.Tick + OnLandings.Rest * _character.Landings / 100;
        Enter(Landing.None);
    }

    private int BerthOf(int ferry) => _world.Kind[ferry] == Mover.Ship ? Map.Harbour(_start) : Base;

    private void GoHome(int ferry)
    {
        if (_world.SeatsTaken(ferry) > 0)
        {
            // Those who come back get out at home.
            if (LandingFor(Base, _world.Kind[_world.PassengersOf(ferry)[0]], _world.Kind[ferry], 200_000) is { Water: >= 0 } home) { Give(OrderKind.Move, home.Water, [ferry]); Then(OrderKind.Leave, -1, ferry); Then(OrderKind.Move, BerthOf(ferry), ferry); return; }
        }
        Give(OrderKind.Move, BerthOf(ferry), [ferry]);
    }

    private void Then(OrderKind kind, int cell, int ferry) => _match.Give(new Command(_player, kind, cell, -1, [_world.IdOf(ferry)], Queue: true));

    // ---- Where to ----

    /// <summary>Where a transport puts somebody ashore for a goal: the place for the transport, and the ground beside it. (-1, -1) when there is none.</summary>
    private (int Water, int Shore) LandingFor(int goal, Mover kind, Mover by, int reach = FromGoal)
    {
        if (by == Mover.Air) return DropFor(goal, kind) is >= 0 and var ground ? (ground, ground) : (-1, -1);
        int lane = (int)kind * 1000 + reach / 1000;
        return _shores.TryGetValue((goal, lane), out var known) ? known : _shores[(goal, lane)] = _world.LandingAt(goal, Map.Harbour(_start), kind, reach);
    }

    /// <summary>Dry ground 30 to 60 m from a goal, where the least of what it knows shoots at them.</summary>
    private int DropFor(int goal, Mover kind)
    {
        int best = -1, region = Map.Region(kind, goal);
        long least = long.MaxValue;
        for (int n = 0; n < 32; n++)
        {
            int far = n < 16 ? 38 : 58, way = _turned ? n + 8 & 15 : n & 15;
            int x = goal % Map.Width + World.WayX[way] * far / 2000, y = goal / Map.Width + World.WayY[way] * far / 2000;
            if (!OnMap(x, y)) continue;
            int cell = y * Map.Width + x;
            if (Map.Region(kind, cell) != region || !Map.NeverCloses(Map.Shore(kind), cell) || !Map.CanPark(kind, cell) || Map.HouseAt(cell) >= 0) continue;
            long cost = Guns(cell) * 1000L + Flak(Base, cell) + n;
            if (cost < least) (least, best) = (cost, cell);
        }
        return best;
    }

    /// <summary>The strength of the enemies it knows of that stand near a place.</summary>
    private int Guns(int cell)
    {
        int danger = 0;
        foreach ((int at, int more) in _armed) if (Far(at, cell) < (long)NearShore * NearShore) danger += more;
        return danger;
    }

    /// <summary>Nobody has seen who is at home, but somebody always is. Fewer when the armies fight at the front.</summary>
    private int Garrison(int cell)
    {
        foreach (int enemy in _theirCores) if (Far(enemy, cell) < 170_000L * 170_000) return Strength(_mine) / (_mine.Any(i => _role[i] == Post.Attacker) ? 8 : 5);
        return 0;
    }

    /// <summary>What a landing is worth most: what earns or makes something, far from the guns that it knows of. The goal, or -1.</summary>
    private int LandingGoal(Mover kind, int ferry, int strength)
    {
        Mover by = _world.Kind[ferry];
        _theirCores.Clear();
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).IsCore) _theirCores.Add(at);
        int best = -1, sea = by == Mover.Ship ? SeaLeft() - LoadsFor / 2 : int.MaxValue;
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            if (!type.IsBuilding || type.IsOfPlace || type.OnWater || type.Damage > 0 || _many && _world.Player[enemy] != _rival && Metres(Base, at) > 600) continue;
            long worth = type.Cost * (type.IsCore ? 3L : type.OnVent || type.Role is Role.GoldRefinery or Role.OilRefinery or Role.Power ? 3 : 2);
            if (worth <= most) continue;                // before the slower questions
            (int water, int shore) = LandingFor(at, kind, by);
            if (water < 0 || WayTicks(ferry, water) > sea) continue;
            int danger = Guns(shore) + Garrison(shore);
            if (danger * 5 > strength * 4) continue;    // they have to win there, alone
            if (by == Mover.Air && Flak(Base, shore) > 1500 || by == Mover.Ship && DangerAtSea(water) > 5) continue;
            worth = worth * 10 / (10 + 10 * danger / Math.Max(1, strength)) * 1000 / (600 + Metres(shore, at) * 4);
            if (at == _landing) worth = worth * 2 / 3;  // not the same place each time
            if (worth > most) (most, best) = (worth, at);
        }
        return best;
    }

    // ---- The way of a landing ----

    /// <summary>For so many ticks from now the sea carries ships to a shore: 0 when it does not, or not soon.</summary>
    private int SeaLeft()
    {
        SeaClock clock = Map.Clock;
        if (clock.Still) return int.MaxValue;
        int left = clock.TicksToNextPhase(_world.Tick);
        return clock.Phase(_world.Tick) switch { TidePhase.Rising when left < SailsBefore => clock.TicksUntil(TidePhase.Falling, _world.Tick), TidePhase.Flood => left, _ => 0 };
    }

    /// <summary>About how long a transport needs to a place. A way over the sea has bends.</summary>
    private int WayTicks(int ferry, int cell) => (int)(Metres(BerthOf(ferry), cell) * 1000L * (_world.Kind[ferry] == Mover.Ship ? 14 : 10) / 10 / Math.Max(1, _world.TypeOf(ferry).Speed));

    private void BeginLanding()
    {
        LandingHabits habits = OnLandings;
        int tick = _world.Tick;
        if (tick < habits.From * _character.Landings / 100 || tick < _nextLanding || tick < _looksAt || _many && (_rival < 0 || Ruined) || _match.LacksCommand(_player)) return;
        // First the own base.
        int all = Strength(_mine);
        if (Enemies().Where(e => _world.TypeOf(e.Unit) is { IsBuilding: false, Damage: > 0 } && View.CanSee(e.Unit) && IsAtBuilding(e.Cell, mine: true)).Sum(e => _world.TypeOf(e.Unit).Cost) * 3 > all * OneStrong) return;
        _looksAt = tick + 8 * Second;
        int[] ready = [.. _mine.Where(i => _world.TypeOf(i).Seats > 0 && _world.Health[i] > _world.TypeOf(i).Health * 60)];
        if (ready.Length == 0) return;
        foreach (int i in ready) if (_world.Order[i] == OrderKind.None && (_world.SeatsTaken(i) > 0 || Far(_world.CellOf(i), BerthOf(i)) > 50_000L * 50_000)) GoHome(i); // also with those whom it could not put ashore
        bool front = _mine.Any(i => _role[i] == Post.Attacker), sail = SeaLeft() > LoadsFor;
        int[] army = [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, OnlyProtects: false } type && HitsGround(type) && _world.Aim[i] < 0 && _world.Health[i] > type.Health * 65 && Far(_world.CellOf(i), Base) < 170_000L * 170_000)];
        if (all < habits.Army) return;
        foreach (IGrouping<Mover, int> kind in ready.GroupBy(i => _world.Kind[i]).OrderBy(g => g.Key))
        {
            // By air when the army is at the front, or when it has not been there for long.
            if (kind.Key == Mover.Ship ? !sail : !front && tick < _nextLanding + 2 * Minute) continue;
            var party = new List<int>();
            var orders = new List<(int Ferry, int[] Units)>();
            int most = all * habits.Share / 100 * OneStrong, sent = 0;
            foreach (int ferry in kind)
            {
                UnitType transport = _world.TypeOf(ferry);
                int left = transport.Seats - _world.SeatsTaken(ferry);
                var inside = new List<int>();
                // The dearest first: who takes a place shall be worth it. Those who land together also move alike.
                foreach (int i in army.Where(i => !party.Contains(i) && Far(_world.CellOf(i), _world.CellOf(ferry)) < 140_000L * 140_000).OrderByDescending(i => _world.TypeOf(i).Cost / Math.Max(1, World.SeatsFor(transport, _world.TypeOf(i)))).ThenBy(i => Far(_world.CellOf(i), Base)).ThenBy(i => i))
                {
                    int seats = World.SeatsFor(transport, _world.TypeOf(i));
                    if (seats == 0 || seats > left || sent + _world.TypeOf(i).Cost > most) continue;
                    left -= seats;
                    sent += _world.TypeOf(i).Cost;
                    inside.Add(i);
                    party.Add(i);
                }
                if (inside.Count > 0) orders.Add((ferry, [.. inside]));
            }
            if (party.Count == 0 || Strength(party) < (_level < BotLevel.Hard ? 2 : 3)) continue;
            Mover slowest = party.Any(i => _world.Kind[i] == Mover.Land) ? Mover.Land : _world.Kind[party[0]];
            int goal = LandingGoal(slowest, orders[0].Ferry, Strength(party));
            if (goal < 0) continue;
            (_landing, _shoreAt) = (goal, LandingFor(goal, slowest, kind.Key).Shore);
            foreach ((int ferry, int[] units) in orders)
            {
                _ferries.Add(_world.IdOf(ferry));
                _role[ferry] = Post.Ferry;
                foreach (int i in units) { _role[i] = Post.Lander; _party.Add(_world.IdOf(i)); }
                _match.Give(new Command(_player, OrderKind.Enter, -1, _world.IdOf(ferry), [.. units.Select(_world.IdOf)]));
            }
            _landings++;
            Enter(Landing.Loading);
            return;
        }
    }

    private void LoadParty()
    {
        if (_ferries.Count == 0 || _party.Count == 0) { EndLanding(); return; }
        int[] late = [.. _party.Select(_world.SlotOf).Where(i => !_world.IsAboard(i))];
        int waited = _world.Tick - _stagedAt;
        if (late.Length > 0 && (waited < LoadsFor || waited < LoadsFor * 3 / 2 && late.Any(i => _world.BoardsOf(i) is >= 0 and var ferry && Far(_world.CellOf(i), _world.CellOf(ferry)) < 45_000L * 45_000))) return;
        // Who is not inside stays at home.
        foreach (int i in late) { _party.Remove(_world.IdOf(i)); (_role[i], _sentAt[i]) = (Post.Army, _world.Tick); Give(OrderKind.Move, Map.Front(_start), [i], cautious: true); }
        int[] ferries = [.. _ferries.Select(_world.SlotOf)];
        int strength = Strength(_party.Select(_world.SlotOf));
        if (strength < 2 || Guns(_shoreAt) * 5 > strength * 6) { EndLanding(); return; }
        foreach (int ferry in ferries)
        {
            if (_world.SeatsTaken(ferry) == 0) GoHome(ferry);
            else if (!SendOff(ferry)) { EndLanding(); return; }
        }
        Enter(Landing.Going);
        AttackFront();
    }

    /// <summary>There, everybody out, and home. False when it cannot put them ashore there.</summary>
    private bool SendOff(int ferry)
    {
        List<int> inside = _world.PassengersOf(ferry);
        (int water, _) = LandingFor(_landing, inside.Exists(i => _world.Kind[i] == Mover.Land) ? Mover.Land : _world.Kind[inside[0]], _world.Kind[ferry]);
        if (water < 0) return false;
        Give(OrderKind.Move, water, [ferry]);
        Then(OrderKind.Leave, -1, ferry);
        Then(OrderKind.Move, BerthOf(ferry), ferry);
        return true;
    }

    /// <summary>At the same moment those who need no dry ground go for what is nearest, so that the enemy looks there.</summary>
    private void AttackFront()
    {
        int[] free = [.. _mine.Where(i => _role[i] == Post.Army && (_world.Kind[i] == Mover.Hover || _world.TypeOf(i).IsDrone) && _world.TypeOf(i) is { Damage: > 0, OnlyProtects: false, Role: not Role.Scout } && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70)];
        if (Strength(free) < 3) return;
        int goal = -1, front = _many && _rival >= 0 ? Map.Front(_world.StartOf(_rival)) : EnemyHome(Base);
        foreach ((int enemy, int at) in Enemies())
            if (_world.TypeOf(enemy) is { IsBuilding: true, IsOfPlace: false } && (!_many || _world.Player[enemy] == _rival) && Far(at, _landing) > 90_000L * 90_000 && (goal < 0 || Far(at, front) < Far(goal, front))) goal = at;
        if (goal < 0 || Guns(goal) > Strength(free)) return;
        foreach (int i in free) (_role[i], _way[i]) = (Post.Raider, goal);
        Give(OrderKind.AttackMove, goal, free);
    }

    private void WatchLanding()
    {
        int[] party = [.. _party.Select(_world.SlotOf)];
        if (party.Length == 0) { EndLanding(); return; }
        if (party.Any(_world.IsAboard))
        {
            if (_world.Tick - _stagedAt < GoesFor)
            {
                // A siren can have sent it away. And who is ashore already does not wait for the others.
                foreach (int ferry in _ferries.Select(_world.SlotOf)) if (_world.SeatsTaken(ferry) > 0 && _world.Order[ferry] == OrderKind.None && !_world.IsMoving(ferry) && !SendOff(ferry)) GoHome(ferry);
                int[] first = [.. party.Where(i => !_world.IsAboard(i) && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
                if (first.Length > 0 && NextAshore(first, WorksWithin) is >= 0 and var near) Assault(first, near);
                return;
            }
            // The sea has gone, or something holds it up: home with those who are inside.
            foreach (int ferry in _ferries.Select(_world.SlotOf)) if (_world.SeatsTaken(ferry) > 0) GoHome(ferry);
            Enter(Landing.Back);
            return;
        }
        Enter(Landing.Ashore);
        LeadAshore();
    }

    /// <summary>Those who are ashore go for what is near, one thing after the other. When nothing is left there they join the army, or want to be fetched.</summary>
    private void LeadAshore()
    {
        int[] party = [.. _party.Select(_world.SlotOf).Where(i => !_world.IsAboard(i))];
        if (party.Length == 0) { EndLanding(); return; }
        int[] idle = [.. party.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
        if (idle.Length == 0) return;
        int target = NextAshore(party, WorksWithin);
        int foes = Guns(_world.CellOf(party[0])), own = Strength(party);
        if (target >= 0 && (foes * 2 <= own * 3 || _world.Tick - _stagedAt < 20 * Second)) { Assault(idle, target); return; }
        // By land the tanks of the others come here, or these get home: then they belong to the army again.
        if (target < 0 && CanCross(_world.CellOf(idle[0]), Base, idle)) { JoinArmy(party); return; }
        Enter(Landing.Back);
        FetchBack();
    }

    private void JoinArmy(int[] party)
    {
        foreach (int i in party) (_role[i], _sentAt[i]) = (Post.Attacker, _world.Tick);
        _party.RemoveAll(id => party.Contains(_world.SlotOf(id)));
        EndLanding();
    }

    /// <summary>The nearest enemy building that the whole party gets to, or -1.</summary>
    private int NextAshore(int[] party, long within)
    {
        int here = _world.CellOf(party[0]), best = -1;
        Mover kind = party.Any(i => _world.Kind[i] == Mover.Land) ? Mover.Land : _world.Kind[party[0]];
        long nearest = within * within;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.TypeOf(enemy) is not { IsBuilding: true, IsOfPlace: false } type || !party.Any(i => _world.Types.GunFor(_world.Type[i], type.Index) != null)) continue;
            long far = Far(here, at) * (type.Damage > 0 ? 3 : 2) / 2; // what shoots only when nothing else is there
            if (far >= nearest || type.OnWater && FreeOf(kind) || Map.Region(kind, at) != Map.Region(kind, here) && !type.OnWater) continue;
            (nearest, best) = (far, enemy);
        }
        return best;

        static bool FreeOf(Mover kind) => kind != Mover.Hover; // only who floats gets to what stands in the water
    }

    private void Assault(int[] units, int enemy)
    {
        foreach (int i in units) _sentAt[i] = _world.Tick;
        // On the way they shoot at whoever shoots at them, and stop where it is in reach.
        Give(OrderKind.AttackMove, Enemies().First(e => e.Unit == enemy).Cell, units);
    }

    /// <summary>Those who are done wait for a transport. Without one they walk home when the sea lets them, and else go for the nearest thing they reach, however strong it is.</summary>
    private void FetchBack()
    {
        int tick = _world.Tick;
        int[] party = [.. _party.Select(_world.SlotOf)], ashore = [.. party.Where(i => !_world.IsAboard(i))];
        // Whoever is home again belongs to the army.
        foreach (int i in ashore) if (Far(_world.CellOf(i), Base) < 150_000L * 150_000) { _party.Remove(_world.IdOf(i)); (_role[i], _sentAt[i]) = (Post.Army, tick); }
        ashore = [.. ashore.Where(i => _party.Contains(_world.IdOf(i)))];
        if (_party.Count == 0) { EndLanding(); return; }
        int[] ferries = [.. _mine.Where(i => _world.TypeOf(i).Seats > 0 && _world.Health[i] > _world.TypeOf(i).Health * 30)];
        foreach (int i in ferries) if (!_ferries.Contains(_world.IdOf(i))) { _ferries.Add(_world.IdOf(i)); _role[i] = Post.Ferry; }
        foreach (int ferry in ferries)
        {
            if (_world.Order[ferry] != OrderKind.None || _world.IsMoving(ferry) || ashore.Any(i => _world.BoardsOf(i) == ferry)) continue;
            int[] fit = [.. ashore.Where(i => _world.BoardsOf(i) < 0 && World.SeatsFor(_world.TypeOf(ferry), _world.TypeOf(i)) > 0)];
            int free = _world.TypeOf(ferry).Seats - _world.SeatsTaken(ferry, coming: true);
            fit = [.. fit.TakeWhile(i => (free -= World.SeatsFor(_world.TypeOf(ferry), _world.TypeOf(i))) >= 0)];
            bool sails = _world.Kind[ferry] == Mover.Air || SeaLeft() > WayTicks(ferry, _world.CellOf(party[0]));
            if (fit.Length > 0 && sails && tick - _stagedAt < FetchesFor + 2 * Minute) _match.Give(new Command(_player, OrderKind.Enter, -1, _world.IdOf(ferry), [.. fit.Select(_world.IdOf)]));
            else if (_world.SeatsTaken(ferry) > 0) GoHome(ferry);
        }
        if (ashore.Length == 0) return;
        bool waits = ferries.Length > 0 && tick - _stagedAt < FetchesFor + 2 * Minute || Me.Queue.Any(j => _world.Types[j.Type].Seats > 0) && tick - _stagedAt < FetchesFor + 3 * Minute || tick - _stagedAt < FetchesFor / 4;
        int[] idle = [.. ashore.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _world.BoardsOf(i) < 0)];
        if (idle.Length == 0) return;
        if (CanCross(_world.CellOf(idle[0]), Base, idle)) { foreach (int i in idle) _sentAt[i] = tick; Give(OrderKind.AttackMove, Map.Front(_start), idle, cautious: true); return; }
        if (waits) return;
        if (NextAshore(idle, 2_000_000) is >= 0 and var target) Assault(idle, target);
        else JoinArmy(ashore);
    }
}
