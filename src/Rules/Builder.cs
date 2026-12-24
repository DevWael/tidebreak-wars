namespace TidebreakWars.Rules;

/// <summary>
/// The first opponent for matches with bases: plain, but honest. It has a base, money and orders like a player and knows
/// only what its side has seen. What it builds follows a fixed list, and it attacks when enough units are together and
/// the sea is right for them. A computer that plans takes its place later; see the roadmap.
/// </summary>
public sealed class Builder
{
    /// <param name="Reaction">Ticks between two looks at everything.</param>
    /// <param name="Rest">Ticks it waits after it has placed a building, before it orders the next.</param>
    /// <param name="Extractors">How many it wants.</param>
    /// <param name="Guards">Supply of the army it wants for each extractor before it builds on.</param>
    /// <param name="Attack">Supply of the first army it sends out. Each later one is a quarter larger.</param>
    /// <param name="Largest">Supply it sends out at once at most. The rest stays at home.</param>
    /// <param name="Most">Supply of its whole army at most.</param>
    /// <param name="Idle">Ticks a factory stands still after each unit.</param>
    /// <param name="Thrifty">Whether it collects salvage, repairs its buildings and builds a fleet.</param>
    private sealed record Habits(int Reaction, int Rest, int Extractors, int Guards, int Attack, int Largest, int Most, int Idle, bool Thrifty);

    private const int Second = Tide.TicksPerSecond, Runners = 2;
    private static Habits Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(8 * Second, 40 * Second, 2, 2, 5, 4, 8, 35 * Second, false),
        BotLevel.Medium => new(4 * Second, 15 * Second, 4, 3, 12, 40, 120, 0, true),
        BotLevel.Hard => new(2 * Second, 4 * Second, 6, 5, 9, 70, 120, 0, true),
        _ => new(1 * Second, 4 * Second, 6, 7, 9, 90, 120, 0, true),
    };

    // The whole plan. What is missing first in this list is built next, so a lost building is replaced by itself.
    // One War Hangar spends what six extractors earn, so a second one only comes when money is left over.
    private static readonly string[] _order =
    [
        "fusion-plant", "brine-extractor", "war-hangar", "brine-extractor", "radar-uplink", "fusion-plant", "brine-extractor",
        "brine-extractor", "naval-yard", "fusion-plant", "brine-extractor", "brine-extractor", "fusion-plant", "brine-extractor", "brine-extractor",
    ];
    private const int Rich = 2500, MostHangars = 3;
    private const int Turrets = 3, Strong = 20; // Strong: supply of an army that can go for the heart of a base

    private enum Role : byte { Army, Runner, Attacker, Raider }

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly Habits _habits;
    private readonly int[] _plan;
    private readonly int _command, _plant, _extractor, _hangar, _yard, _turret, _skiff, _tank, _ship;
    private readonly Role[] _role;
    private readonly int[] _generation, _way, _sentAt, _busyAt; // _busyAt: until when a factory has enough to do
    private Random64 _dice;
    private int _next, _restUntil, _army, _tried, _attacks, _strikes = -1; // _strikes: the tide in which it last attacked by land, or gave up waiting
    private readonly List<int> _mine = [], _buildings = [];

    public Builder(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        Catalogue types = _world.Types;
        _plan = [.. _order.Select(types.Find)];
        (_command, _plant, _extractor, _hangar, _yard) = (types.Find("harbour-command"), types.Find("fusion-plant"), types.Find("brine-extractor"), types.Find("war-hangar"), types.Find("naval-yard"));
        (_turret, _skiff, _tank, _ship) = (types.Find("sentinel-turret"), types.Find("skiff-lancer"), types.Find("halberd"), types.Find("lamplighter"));
        int slots = _world.X.Length;
        (_role, _generation, _way, _sentAt, _busyAt) = (new Role[slots], new int[slots], new int[slots], new int[slots], new int[slots]);
        _dice = new Random64(seed * 37 + player + 1);
        for (int n = 0; n < 8; n++) _dice.Next(2);
        _army = _habits.Attack * (90 + _dice.Next(31)) / 100;
        _next = 20;
    }

    private PlayerState Me => _match.Players[_player];
    private TeamView View => _world.Views[_side];

    /// <summary>Both sides think in the same corner of the map: this turns a cell round for the second side, and back.</summary>
    private int Turn(int cell) => _side == 0 ? cell : Map.Cells - 1 - cell;

    public void Think()
    {
        if (_world.Tick < _next) return;
        _next = _world.Tick + _habits.Reaction;
        _mine.Clear();
        _buildings.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] || _world.Player[i] != _player) continue;
            if (_generation[i] != _world.Generation[i] || _world.Born[i] > _world.Tick - _habits.Reaction) (_generation[i], _role[i], _way[i], _sentAt[i], _busyAt[i]) = (_world.Generation[i], Role.Army, -1, 0, 0);
            (_world.TypeOf(i).IsBuilding ? _buildings : _mine).Add(i);
        }
        if (_buildings.Count == 0) return;
        PlaceReady();
        OrderBuildings();
        OrderUnits();
        Mend();
        SendRunners();
        Defend();
        if (_habits.Thrifty) Raid();
        Attack();
    }

    private void Give(OrderKind kind, int cell, IEnumerable<int> units, int type = -1, bool legs = false, bool cautious = false) =>
        _match.Give(new Command(_player, kind, cell, -1, [.. units.Select(_world.IdOf)], cautious, Type: type, Legs: legs));

    private int Count(int type) => _buildings.Count(i => _world.Type[i] == type);

    // ---- The base ----

    private int Base => _world.CellOf(_buildings.FirstOrDefault(i => _world.Type[i] == _command, _buildings[0]));

    /// <summary>Looks for a place around the middle of the base, a few each time, and goes on further out the next time.</summary>
    private void PlaceReady()
    {
        foreach (Job job in Me.Queue.Where(j => j.Ready).ToArray())
        {
            if (job.Type == _extractor)
            {
                int vent = FreeVent();
                if (vent >= 0 && TryPlace(job.Type, _world.Map.Vents[vent].Cell)) return;
                if (vent < 0) _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type)); // somebody has taken it
                continue;
            }
            // Turrets go to the side of the base that faces the enemy, yards into the harbour.
            int middle = Turn(job.Type == _turret ? _world.Map.Front(_side) : job.Type == _yard ? _world.Map.Harbour(_side) : Base);
            for (int n = 0; n < 70; n++)
            {
                (int x, int y) = Around(_tried++);
                x = middle % Map.Width + 2 * x;
                y = middle / Map.Width + 2 * y;
                if ((uint)x < Map.Width && (uint)y < Map.Height && TryPlace(job.Type, Turn(y * Map.Width + x))) return;
            }
            if (_tried > 3000) _tried = 0;
            return;
        }
    }

    private bool TryPlace(int type, int cell)
    {
        bool legs = _match.WantsLegs(type, cell);
        if (_match.CheckPlace(_player, type, cell, legs) != Site.Fine) return false;
        Give(OrderKind.Place, cell, [], type, legs);
        _restUntil = _world.Tick + _habits.Rest;
        _tried = 0;
        return true;
    }

    /// <summary>The places around a middle, ring by ring.</summary>
    private static (int X, int Y) Around(int n)
    {
        if (n == 0) return (0, 0);
        int ring = (Numbers.Sqrt(n) + 1) / 2, at = n - (2 * ring - 1) * (2 * ring - 1), along = at % (2 * ring);
        return (at / (2 * ring)) switch { 0 => (along - ring, -ring), 1 => (ring, along - ring), 2 => (ring - along, ring), _ => (-ring, ring - along) };
    }

    /// <summary>The nearest vent it holds that has no extractor, or -1.</summary>
    private int FreeVent()
    {
        int best = -1;
        for (int v = 0; v < _world.Map.Vents.Length; v++)
            if (_match.Owner[v] == _side && _match.Extractors[v] < 0 && (best < 0 || Far(Base, _world.Map.Vents[v].Cell) < Far(Base, _world.Map.Vents[best].Cell))) best = v;
        return best;
    }

    /// <summary>Whether there is a vent for one more extractor, with those that it and its allies have ordered.</summary>
    private bool HasRoomForExtractor()
    {
        int free = 0;
        for (int v = 0; v < _world.Map.Vents.Length; v++) if (_match.Owner[v] == _side && _match.Extractors[v] < 0) free++;
        for (int p = 0; p < _match.Players.Length; p++) if (_match.Setup.Players[p].Side == _side) free -= _match.Players[p].Queue.Count(j => j.Type == _extractor);
        return free > 0;
    }

    private void OrderBuildings()
    {
        if (_world.Tick < _restUntil) return;
        int maker = _match.MakerFor(_player, _plant);
        if (maker < 0) return;
        bool busy = Me.Queue.Any(j => _world.Types[j.Type].Tab == Tab.Structures), guarding = Me.Queue.Any(j => j.Type == _turret);
        int turrets = Count(_turret), hangars = Count(_hangar);
        if (!guarding && turrets < Math.Min(Turrets, Count(_extractor) - 1) && hangars > 0 && Me.PowerMade - Me.PowerUsed >= 10) Order(_turret);
        // An army for what it has to guard comes before more to guard.
        if (busy || hangars > 0 && !Guarding && Me.Money < 3000) return;
        var wanted = new Dictionary<int, int>(); // only looked up, never gone through
        foreach (int type in _plan)
        {
            int so = wanted[type] = wanted.GetValueOrDefault(type) + 1;
            if (Count(type) >= so || type == _extractor && (so > _habits.Extractors || !HasRoomForExtractor()) || type == _yard && !_habits.Thrifty ) continue;
            if (_match.WhyNot(_player, type) != Lack.None) continue;
            // Never more than the power allows.
            Order(Me.PowerMade - Me.PowerUsed + _world.Types[type].Power < 0 ? _plant : type);
            return;
        }
        if (Me.LowPower || Me.Money > Rich && Me.PowerMade - Me.PowerUsed < 15) Order(_plant);
        else if (Me.Money > Rich && hangars < MostHangars) Order(_hangar);

        void Order(int type) => _match.Give(new Command(_player, OrderKind.Build, -1, -1, [maker], Type: type));
    }

    /// <summary>Whether the army is large enough for what it has to guard.</summary>
    private bool Guarding => Me.Supply >= Math.Min(30, 1 + _habits.Guards * Count(_extractor));

    private void OrderUnits()
    {
        // A building that waits for money comes first, unless there are too few to guard it.
        bool saving = Me.Queue.Any(j => _world.Types[j.Type].IsBuilding && (j.State == JobState.NoMoney && Guarding || j.Ready && Me.Money < 500));
        foreach (int factory in _buildings)
        {
            if (_world.Type[factory] != _hangar && _world.Type[factory] != _yard) continue;
            int id = _world.IdOf(factory);
            if (_world.Rally[factory] < 0) Give(OrderKind.SetRally, _world.Type[factory] == _yard ? _world.Map.Home(_side, Mover.Ship) : _world.Map.Front(_side), [factory]);
            if (saving || Me.Queue.Any(j => j.Maker == id)) continue;
            if (_busyAt[factory] > _world.Tick || Me.Supply >= _habits.Most) continue;
            int skiffs = _mine.Count(i => _world.Type[i] == _skiff), tanks = _mine.Count(i => _world.Type[i] == _tank);
            // Ships rule the harbour and the shore, but only land units finish a base on high ground.
            if (_world.Type[factory] == _yard && _mine.Count(i => _world.Type[i] == _ship) * 3 > tanks - 6) continue;
            int type = _world.Type[factory] == _yard ? _ship : skiffs < (_habits.Thrifty && tanks > 2 ? 7 : 4) || skiffs * 3 < tanks ? _skiff : _tank;
            if (_match.Missing(_player, type) >= 0) type = _skiff;
            if (type == _skiff && skiffs > 8) continue; // it waits for its uplink
            Give(OrderKind.Build, -1, [factory], type);
            _busyAt[factory] = _world.Tick + _world.Types[type].BuildTicks + _habits.Idle;
        }
    }

    private void Mend()
    {
        if (!_habits.Thrifty) return;
        int[] hurt = [.. _buildings.Where(i => !_world.Repairing[i] && _world.Health[i] < _world.TypeOf(i).Health * 70)];
        if (hurt.Length > 0 && Me.Money > 400) Give(OrderKind.Repair, 1, hurt);
    }

    // ---- The army ----

    private static long Far(int a, int b) => World.DistanceTo(a, b);

    /// <summary>The enemies it sees or remembers.</summary>
    private IEnumerable<(int Unit, int Cell)> Enemies()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side) continue;
            if (View.CanSee(i)) yield return (i, _world.CellOf(i));
            else if (View.Remembers(i) && View.LastSeen(i) is var last && (_world.TypeOf(i).IsBuilding || _world.Tick - last.Tick < 20 * Second)) yield return (i, Map.CellAt(last.X, last.Y));
        }
    }

    private void SendRunners()
    {
        int runners = 0;
        foreach (int i in _mine) if (_role[i] == Role.Runner) runners++;
        foreach (int i in _mine)
        {
            if (runners >= Runners) break;
            if (_world.Type[i] != _skiff || _role[i] != Role.Army) continue;
            _role[i] = Role.Runner;
            runners++;
        }
        var taken = new List<int>();
        foreach (int i in _mine) if (_role[i] == Role.Runner && _way[i] >= 0) taken.Add(_way[i]);
        foreach (int i in _mine)
        {
            if (_role[i] != Role.Runner) continue;
            int goal = WhereToRun(i, taken);
            if (goal < 0 || goal == _way[i] && (_world.Order[i] != OrderKind.None || Far(_world.CellOf(i), goal) < 8000L * 8000)) continue;
            taken.Remove(_way[i]);
            taken.Add(goal);
            _way[i] = goal;
            _sentAt[i] = _world.Tick;
            Give(OrderKind.AttackMove, goal, [i]);
        }
    }

    /// <summary>First the vents it can take, then salvage, then ground that nobody has seen.</summary>
    private int WhereToRun(int runner, List<int> taken)
    {
        int here = _world.CellOf(runner), best = -1;
        long nearest = long.MaxValue;
        for (int v = 0; v < _world.Map.Vents.Length; v++)
        {
            int cell = _world.Map.Vents[v].Cell;
            if (_match.Owner[v] == _side || !View.Knows(cell) || !IsNear(cell) || Guarded(cell)) continue;
            Consider(cell, Far(Base, cell) / 2);
        }
        if (best >= 0) return best;
        for (int f = 0; f < (_habits.Thrifty ? _match.Fields.Length : 0); f++)
        {
            int cell = _world.Map.Salvage[f];
            // What lies there it only knows when it looks. Under water there is nothing to get.
            if (!View.Knows(cell) || !IsNear(cell) || View.Sees(cell) && _match.Fields[f] == 0 || !_match.IsDry(cell, _world.Tick + 5 * Second) || Guarded(cell)) continue;
            Consider(cell, 0);
        }
        // One of them is enough to look at the rest of the map.
        if (best >= 0 || _mine.Any(i => i != runner && _role[i] == Role.Runner && _way[i] >= 0 && !View.Knows(_way[i]))) return best;
        if (_way[runner] >= 0 && !View.Knows(_way[runner]) && _world.Order[runner] != OrderKind.None) return _way[runner];
        for (int y = 6; y < Map.Height; y += 12)
            for (int x = 6; x < Map.Width; x += 12)
            {
                int cell = Turn(y * Map.Width + x);
                if (!View.Knows(cell) && _world.Map.Region(Mover.Hover, cell) == _world.Map.Region(Mover.Hover, here) && !Guarded(cell)) Consider(cell, 0);
            }
        return best;

        void Consider(int cell, long extra)
        {
            long far = Far(here, cell) + extra;
            if (cell != _way[runner] && taken.Contains(cell) || far >= nearest) return;
            nearest = far;
            best = cell;
        }
    }

    /// <summary>Its own half of the map. The other half is for the army.</summary>
    private bool IsNear(int cell) => Far(Base, cell) <= Far(_world.Map.Home(1 - _side, Mover.Land), cell);

    /// <summary>Whether it knows of enemies at a place that a lone hovercraft should not meet.</summary>
    private bool Guarded(int cell)
    {
        int danger = 0;
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).Damage > 0 && Far(at, cell) < 60_000L * 60_000) danger += _world.TypeOf(enemy).IsBuilding ? 3 : _world.TypeOf(enemy).Supply;
        return danger >= 2;
    }

    private void Defend()
    {
        int intruder = -1;
        long nearest = 75_000L * 75_000;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.TypeOf(enemy).IsBuilding || !View.CanSee(enemy)) continue;
            foreach (int building in _buildings)
            {
                long far = Far(at, _world.CellOf(building));
                if (far < nearest) (nearest, intruder) = (far, at);
            }
        }
        if (intruder < 0) return;
        int[] guards = [.. _mine.Where(i => _role[i] == Role.Army && _world.Aim[i] < 0 && _world.Tick - _sentAt[i] > 5 * Second && MayGo(i, intruder))];
        if (guards.Length == 0) return;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        Give(OrderKind.AttackMove, intruder, guards, cautious: true);
    }

    private bool MayGo(int unit, int cell) => _world.Kind[unit] == Mover.Hover || !_world.Map.IsClosed(_world.Kind[unit], cell, _world.Tick);

    private const int RaidParty = 4;

    /// <summary>
    /// Hovercraft do not mind the sea, so while the tanks have to stay at home they strike extractors that nobody guards.
    /// Without raids both sides would live for ever from vents far away from the fighting.
    /// </summary>
    private void Raid()
    {
        int[] raiders = [.. _mine.Where(i => _role[i] == Role.Raider)];
        if (raiders.Length > 0)
        {
            int[] fit = [.. raiders.Where(i => _world.Health[i] > _world.TypeOf(i).Health * 40)];
            int goal = fit.Length >= 2 ? Prey(_world.CellOf(fit[0])) : -1;
            foreach (int i in raiders)
            {
                if (goal >= 0 && fit.Contains(i)) continue;
                // It is over, or this one has had enough.
                _role[i] = Role.Army;
                _sentAt[i] = _world.Tick;
                Give(OrderKind.Move, _world.Map.Front(_side), [i]);
            }
            int[] free = goal < 0 ? [] : [.. fit.Where(i => _world.Aim[i] < 0 && (_world.Order[i] == OrderKind.None || _way[i] != goal))];
            foreach (int i in free) _way[i] = goal;
            if (free.Length > 0) Give(OrderKind.AttackMove, goal, free);
            return;
        }
        if (Tide.Phase(_world.Tick) is TidePhase.Ebb) return; // then they go with the tanks
        int[] ready = [.. _mine.Where(i => _role[i] == Role.Army && _world.Type[i] == _skiff && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70)];
        if (ready.Length < RaidParty || Prey(Base) is not (>= 0 and var first)) return;
        foreach (int i in ready) (_role[i], _way[i]) = (Role.Raider, first);
        Give(OrderKind.AttackMove, first, ready);
    }

    /// <summary>The nearest vent with an enemy extractor that it knows of and that looks unguarded, or -1.</summary>
    private int Prey(int from)
    {
        int best = -1;
        foreach ((int enemy, int at) in Enemies())
            if (_world.TypeOf(enemy).OnVent && !Guarded(at) && (best < 0 || Far(from, at) < Far(from, best))) best = at;
        return best;
    }

    private void Attack()
    {
        int tick = _world.Tick;
        // Those that are on their way go from one building to the next. Whoever is badly hurt goes home.
        int[] away = [.. _mine.Where(i => _role[i] == Role.Attacker)];
        foreach (int i in away)
            if (_world.Health[i] < _world.TypeOf(i).Health * 30 || _world.Order[i] == OrderKind.Retreat) _role[i] = Role.Army;
        int[] free = [.. away.Where(i => _role[i] == Role.Attacker && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
        foreach (IGrouping<bool, int> part in free.GroupBy(i => _world.Kind[i] == Mover.Ship))
        {
            // While most of the others still fight, they help them instead of going on alone.
            int[] fighting = [.. away.Where(i => _role[i] == Role.Attacker && _world.Kind[i] == Mover.Ship == part.Key && !free.Contains(i))];
            if (fighting.Length > 2 * part.Count())
            {
                int[] late = [.. part.Where(i => fighting.Min(f => _world.DistanceBetween(i, f)) > 25_000L * 25_000)];
                if (late.Length > 0) Give(OrderKind.AttackMove, _world.CellOf(fighting.MinBy(f => _world.DistanceBetween(late[0], f))), late, cautious: true);
                continue;
            }
            int goal = Target(_world.CellOf(part.First()), part.Key, part.Sum(i => _world.TypeOf(i).Supply) >= Strong / 2);
            if (goal >= 0) Give(OrderKind.AttackMove, goal, part, cautious: true); else foreach (int i in part) _role[i] = Role.Army;
        }
        int[] hurt = [.. _mine.Where(i => _role[i] == Role.Army && _world.Order[i] == OrderKind.None && _world.Health[i] < _world.TypeOf(i).Health * 60 && !_match.IsAtFactory(i) && tick - _sentAt[i] > 15 * Second)];
        foreach (int i in hurt)
        {
            int factory = _buildings.FirstOrDefault(b => _world.TypeOf(i).MadeBy.Contains(_world.Type[b]), -1);
            if (factory < 0) continue;
            _sentAt[i] = tick;
            Give(OrderKind.Move, _world.CellOf(factory), [i], cautious: true);
        }

        // Land units go when the sea has just left the flats, ships when it has just covered them.
        TidePhase phase = Tide.Phase(tick);
        bool land = phase == TidePhase.Ebb && Tide.TicksToNextPhase(tick) > 65 * Second, sea = phase == TidePhase.Flood && Tide.TicksToNextPhase(tick) > 60 * Second;
        int tide = tick / Tide.Cycle;
        if (phase == TidePhase.Rising && _strikes < tide)
        {
            // The Ebb is over and it did not dare. Waiting for ever wins nothing, so next time fewer will do.
            _strikes = tide;
            if (tide > 0) _army = Math.Max(_habits.Attack, _army * 85 / 100);
        }
        if (!land && !sea) return;
        int[] ready = [.. _mine.Where(i => _role[i] == Role.Army && _world.Health[i] > _world.TypeOf(i).Health * 60 && (_world.Kind[i] == Mover.Ship ? sea : land))];
        int size = ready.Sum(i => _world.TypeOf(i).Supply);
        if (size < (sea ? Math.Min(6, _army) : _army) && Me.Supply < Me.SupplyLimit * 9 / 10 || ready.Length == 0) return;
        int target = Target(Base, sea, size >= Strong);
        if (target < 0) return;
        if (size > _habits.Largest)
        {
            int sent = 0;
            ready = [.. ready.TakeWhile(i => (sent += _world.TypeOf(i).Supply) <= _habits.Largest)];
        }
        foreach (int i in ready) _role[i] = Role.Attacker;
        Give(OrderKind.AttackMove, target, ready, cautious: true);
        if (land) (_army, _strikes) = (Math.Min(Math.Min(26, _habits.Largest), _army * 4 / 3), tide);
        _attacks++;
    }

    /// <summary>The nearest enemy building it knows of. When it has found none for a long time it goes to look at the far corner of the map.</summary>
    /// <param name="strong">A strong army goes for what decides the match: the buildings that make buildings and units.</param>
    private int Target(int from, bool ships, bool strong)
    {
        int best = -1;
        long nearest = long.MaxValue;
        if (strong && !ships)
            foreach ((int enemy, int at) in Enemies())
                if (_world.TypeOf(enemy) is { IsCore: true, OnWater: false } && Far(from, at) < nearest) (nearest, best) = (Far(from, at), at);
        if (best >= 0) return best;
        foreach ((int enemy, int at) in Enemies())
        {
            // A turret is only in the way. What counts stands behind it.
            if (!_world.TypeOf(enemy).IsBuilding || _world.TypeOf(enemy).Damage > 0 || Far(from, at) >= nearest || !CanReach(at, ships)) continue;
            nearest = Far(from, at);
            best = ships ? NearestWater(at) : at;
        }
        // A vent that the enemy holds is worth a fight too, with an extractor or without.
        for (int v = 0; v < _world.Map.Vents.Length; v++)
        {
            int cell = _world.Map.Vents[v].Cell;
            if (ships || _match.Owner[v] != 1 - _side || !View.Knows(cell) || Far(from, cell) >= nearest || !CanReach(cell, false)) continue;
            nearest = Far(from, cell);
            best = cell;
        }
        return best >= 0 || ships || _world.Tick < 6 * 60 * Second ? best : _world.Map.Home(1 - _side, Mover.Land);
    }

    /// <summary>Whether ships, or tanks, can come near enough to a place to shoot at it. Tanks do not get onto an island.</summary>
    private bool CanReach(int cell, bool ships)
    {
        if (ships) return Far(cell, NearestWater(cell)) <= 60_000L * 60_000;
        int region = _world.Map.Region(Mover.Land, _world.Map.Front(_side));
        for (int n = 0; n < 500; n++)
        {
            (int x, int y) = Around(n);
            x = cell % Map.Width + 2 * x;
            y = cell / Map.Width + 2 * y;
            if ((uint)x < Map.Width && (uint)y < Map.Height && _world.Map.Region(Mover.Land, y * Map.Width + x) == region) return true;
        }
        return false;
    }

    /// <summary>The nearest place to a cell that ships reach at Flood.</summary>
    private int NearestWater(int cell)
    {
        for (int n = 0; n < 1600; n++)
        {
            (int x, int y) = Around(n);
            x = cell % Map.Width + 2 * x;
            y = cell / Map.Width + 2 * y;
            if ((uint)x < Map.Width && (uint)y < Map.Height && _world.Map.EverOpen(Mover.Ship, y * Map.Width + x) && !_world.Map.IsBlocked(y * Map.Width + x)) return y * Map.Width + x;
        }
        return cell;
    }
}
