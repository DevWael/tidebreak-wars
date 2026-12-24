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
        BotLevel.Easy => new(8 * Second, 40 * Second, 2, 2, 6, 6, 10, 25 * Second, false),
        BotLevel.Medium => new(4 * Second, 15 * Second, 4, 3, 12, 40, 120, 0, true),
        BotLevel.Hard => new(2 * Second, 4 * Second, 6, 3, 9, 70, 120, 0, true),
        _ => new(1 * Second, 4 * Second, 6, 6, 9, 90, 120, 0, true),
    };

    // The whole plan. What is missing first in this list is built next, so a lost building is replaced by itself.
    // One War Hangar spends what six extractors earn, so a second one only comes when money is left over.
    private static readonly string[] _order =
    [
        "fusion-plant", "brine-extractor", "barracks", "war-hangar", "brine-extractor", "radar-uplink", "fusion-plant", "brine-extractor",
        "brine-extractor", "naval-yard", "fusion-plant", "brine-extractor", "brine-extractor", "fusion-plant", "brine-extractor", "brine-extractor",
    ];
    private const int Rich = 2500, MostHangars = 3;
    private const int Turrets = 4;

    private enum Post : byte { Army, Runner, Attacker }

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly BotLevel _level;
    private bool _growing;                          // the base is not finished: money goes there once the guard is strong enough
    private readonly Habits _habits;
    private readonly int[] _plan;
    private readonly int _command, _plant, _extractor, _hangar, _yard, _turret, _skiff, _tank, _ship;
    private readonly Post[] _role;
    private readonly int[] _generation, _way, _sentAt, _busyAt; // _busyAt: until when a factory has enough to do
    private Random64 _dice;
    private int _next, _restUntil, _army, _tried, _attacks;
    private readonly List<int> _mine = [], _buildings = [];
    private readonly int[] _expects, _have;         // what it expects of the enemy, and what it has, for each type, in brine-fire

    public Builder(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        Catalogue types = _world.Types;
        _level = level;
        _plan = [.. _order.Select(types.Find)];
        (_command, _plant, _extractor, _hangar, _yard) = (types.Find("harbour-command"), types.Find("fusion-plant"), types.Find("brine-extractor"), types.Find("war-hangar"), types.Find("naval-yard"));
        (_turret, _skiff, _tank, _ship) = (types.Find("sentinel-turret"), types.Find("skiff-lancer"), types.Find("halberd"), types.Find("lamplighter"));
        int slots = _world.X.Length;
        (_role, _generation, _way, _sentAt, _busyAt) = (new Post[slots], new int[slots], new int[slots], new int[slots], new int[slots]);
        (_expects, _have) = (new int[types.Count], new int[types.Count]);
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
            if (_generation[i] != _world.Generation[i] || _world.Born[i] > _world.Tick - _habits.Reaction) (_generation[i], _role[i], _way[i], _sentAt[i], _busyAt[i]) = (_world.Generation[i], Post.Army, -1, 0, 0);
            (_world.TypeOf(i).IsBuilding ? _buildings : _mine).Add(i);
        }
        if (_buildings.Count == 0) return;
        PlaceReady();
        OrderBuildings();
        OrderUnits();
        PermitAbilities();
        SendCrews();
        Mend();
        SendRunners();
        Defend();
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
            int middle = Turn(Base) + (job.Type == _turret ? 16 * Map.Width + 22 : job.Type == _yard ? 50 - 29 * Map.Width : 0);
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
        _growing = busy || _plan.Distinct().Any(t => Count(t) < _plan.Count(p => p == t) && (t != _extractor || Count(t) < _habits.Extractors && HasRoomForExtractor()));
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
        int[] factories = [.. _buildings.Where(b => _world.TypeOf(b).Makes.Any(t => !_world.Types[t].IsBuilding))];
        foreach (int factory in factories)
        {
            bool yard = _world.TypeOf(factory).OnWater;
            if (_world.Rally[factory] < 0) Give(OrderKind.SetRally, Turn(Turn(Base) + (yard ? 66 - 27 * Map.Width : 26 + 4 * Map.Width)), [factory]);
        }
        if (saving || Me.Supply >= _habits.Most) return;
        Consider();
        // What every factory would make now, and how good that is. A poor choice waits when money is short.
        var wanted = factories.Select(f => (Factory: f, Best: BestOf(f))).Where(w => w.Best.Type >= 0).ToArray();
        int most = wanted.Length == 0 ? 0 : wanted.Max(w => w.Best.Score);
        foreach ((int factory, (int type, int score)) in wanted)
        {
            int id = _world.IdOf(factory);
            if (_busyAt[factory] > _world.Tick || Me.Queue.Any(j => j.Maker == id)) continue;
            if (Me.Money < 1500 && score < most * (_growing && Guarding ? 10 : 7) / 10) continue;
            Give(OrderKind.Build, -1, [factory], type);
            _busyAt[factory] = _world.Tick + _world.Types[type].BuildTicks + _habits.Idle;
        }
    }

    /// <summary>
    /// What it expects to meet: the units it has seen and not seen fall, and besides them a little of everything the enemy
    /// could have. So it has an answer to what is there, and is not helpless against what it has not seen yet.
    /// </summary>
    private void Consider()
    {
        Array.Clear(_expects);
        Array.Clear(_have);
        foreach (int i in _mine) _have[_world.Type[i]] += _world.TypeOf(i).Cost;
        int seen = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || !View.CanSee(i) && !View.Remembers(i) && _world.TypeOf(i).IsBuilding) continue;
            // An old sight counts for less.
            int age = View.CanSee(i) ? 0 : _world.Tick - View.LastSeen(i).Tick;
            int worth = _world.TypeOf(i).Cost * Math.Max(20, 100 - age / (3 * Second)) / 100;
            _expects[_world.Type[i]] += _world.TypeOf(i).IsBuilding ? worth / 4 : worth;
            seen += worth;
        }
        foreach (UnitType type in _world.Types.All) if (type.Tab != Tab.None && type.Damage > 0) _expects[type.Index] += 250 + seen / 40;
    }

    /// <summary>The unit that a factory should make next, or -1. The score is from 0 to about 1000.</summary>
    private (int Type, int Score) BestOf(int factory)
    {
        (int Type, int Score) best = (-1, 0);
        int army = _have.Sum() + 1;
        foreach (int type in _match.Offers(_world.Type[factory]))
        {
            UnitType unit = _world.Types[type];
            if (_match.Missing(_player, type) >= 0) continue;
            int count = _mine.Count(i => _world.Type[i] == type);
            // Things that do not fight: a few are enough.
            if (unit.Damage == 0)
            {
                int want = unit.Role == Role.Engineer ? Me.Supply > 12 ? 2 : Me.Supply > 4 ? 1 : 0 : 0;
                if (count < want) best = Better(best, type, 600);
                continue;
            }
            int score = Worth(unit);
            // Of everything something: the more of the army is of this kind already, the less one more is worth.
            score = score * 100 / (100 + 120 * _have[type] / army);
            // Light and fast ones find vents and salvage, so the first few are worth more than their guns.
            if (unit.Role == Role.Raider && count < 4) score = score * 3 / 2;
            // Ships rule the harbour and the shore, but only land units finish a base on high ground.
            if (unit.Mover == Mover.Ship && _mine.Where(i => _world.Kind[i] == Mover.Ship).Sum(i => _world.TypeOf(i).Cost) * 5 > army * 2) continue;
            best = Better(best, type, score * (92 + _dice.Next(17)) / 100);
        }
        return best;

        static (int, int) Better((int Type, int Score) old, int type, int score) => score > old.Score ? (type, score) : old;
    }

    /// <summary>
    /// How well a type does for its money against what is expected, from 0 to 1000: for each enemy type the share of the
    /// money that it destroys of all that is destroyed when the two fight.
    /// </summary>
    private int Worth(UnitType unit)
    {
        long sum = 0, weights = 0;
        foreach (UnitType enemy in _world.Types.All)
        {
            int weight = _expects[enemy.Index];
            if (weight == 0) continue;
            long gain = Rate(unit, enemy), loss = Rate(enemy, unit);
            weights += weight;
            if (gain > 0) sum += weight * 1000 * gain / (gain + loss + 1);
        }
        return weights == 0 ? 500 : (int)(sum / weights);
    }

    /// <summary>What one type destroys of another in a minute, for each brine-fire that it costs, in 1/1000. Who reaches further shoots longer.</summary>
    private long Rate(UnitType from, UnitType to)
    {
        if (_world.Types.GunFor(from.Index, to.Index) is not { } gun) return 0;
        long harm = _world.Types.Blow(from.Index, to.Index) * (long)gun.HitChance / 100 * 1200 / gun.Reload;   // in 1/100 hit points a minute
        int far = _world.Types.GunFor(to.Index, from.Index)?.Range ?? gun.Range;
        if (from.Crushes && to.Mover == Mover.Foot) harm *= 2;
        return harm * to.Cost / to.Health * 10 / from.Cost * Math.Clamp(gun.Range * 100L / far, 60, 180) / 100;
    }

    /// <summary>Easy forgets about abilities, Medium leaves them to the crews, and better players let units hold their ground too.</summary>
    private void PermitAbilities()
    {
        for (int on = 0; on < 2; on++)
        {
            int[] units = [.. _mine.Where(i => _world.TypeOf(i).Ability.Use != AbilityUse.None && _world.Auto[i] == (on == 0) && Wanted(_world.TypeOf(i).Ability) == (on == 1))];
            if (units.Length > 0) Give(OrderKind.SetAuto, on, units);
        }
        bool Wanted(Ability ability) => ability.Auto ? _level > BotLevel.Easy : _level >= BotLevel.Hard;
    }

    /// <summary>Engineers go along behind an attack and take what it has shot half to pieces.</summary>
    private void SendCrews()
    {
        if (_level == BotLevel.Easy) return;
        foreach (int crew in _mine)
        {
            if (!_world.TypeOf(crew).Repairs || _world.Order[crew] != OrderKind.None) continue;
            int best = -1;
            long nearest = 160_000L * 160_000;
            foreach ((int enemy, int at) in Enemies())
            {
                if (!_world.TypeOf(enemy).IsBuilding || !View.CanSee(enemy) || !_world.CanBeCaptured(enemy) || Far(_world.CellOf(crew), at) >= nearest) continue;
                // Only where friends hold the ground.
                int friends = _mine.Count(i => _world.TypeOf(i).Damage > 0 && Far(_world.CellOf(i), at) < 60_000L * 60_000), foes = Enemies().Count(e => _world.TypeOf(e.Unit).Damage > 0 && Far(e.Cell, at) < 60_000L * 60_000);
                if (friends < 2 || friends < foes * 2) continue;
                (nearest, best) = (Far(_world.CellOf(crew), at), enemy);
            }
            if (best >= 0) _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(best), [_world.IdOf(crew)]));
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
        foreach (int i in _mine) if (_role[i] == Post.Runner) runners++;
        foreach (int i in _mine)
        {
            if (runners >= Runners) break;
            if (_world.Type[i] != _skiff || _role[i] != Post.Army) continue;
            _role[i] = Post.Runner;
            runners++;
        }
        var taken = new List<int>();
        foreach (int i in _mine) if (_role[i] == Post.Runner && _way[i] >= 0) taken.Add(_way[i]);
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Runner) continue;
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
        if (best >= 0 || _mine.Any(i => i != runner && _role[i] == Post.Runner && _way[i] >= 0 && !View.Knows(_way[i]))) return best;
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
    private bool IsNear(int cell) => Far(Base, cell) <= Far(Turn(Map.Cells - 1 - Turn(Base)), cell);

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
        int[] guards = [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i).Damage > 0 && _world.Aim[i] < 0 && _world.Tick - _sentAt[i] > 5 * Second && MayGo(i, intruder))];
        if (guards.Length == 0) return;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        Give(OrderKind.AttackMove, intruder, guards, cautious: true);
    }

    private bool MayGo(int unit, int cell) => _world.Kind[unit] == Mover.Hover || !_world.Map.IsClosed(Map.Shore(_world.Kind[unit]), cell, _world.Tick);

    private void Attack()
    {
        int tick = _world.Tick;
        // Those that are on their way go from one building to the next. Whoever is badly hurt goes home.
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker)];
        foreach (int i in away)
            if (_world.Health[i] < _world.TypeOf(i).Health * 30 || _world.Order[i] == OrderKind.Retreat) _role[i] = Post.Army;
        int[] free = [.. away.Where(i => _role[i] == Post.Attacker && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
        foreach (IGrouping<bool, int> part in free.GroupBy(i => _world.Kind[i] == Mover.Ship))
        {
            int goal = Target(_world.CellOf(part.First()), part.Key);
            if (goal >= 0) Give(OrderKind.AttackMove, goal, part, cautious: true); else foreach (int i in part) _role[i] = Post.Army;
        }
        int[] hurt = [.. _mine.Where(i => _role[i] == Post.Army && _world.Order[i] == OrderKind.None && _world.Health[i] < _world.TypeOf(i).Health * 60 && !_match.IsAtFactory(i) && tick - _sentAt[i] > 15 * Second)];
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
        // Infantry is slow, so it sets off while the sea still goes down, and the tanks catch up with it.
        bool walk = land || phase == TidePhase.Falling && Tide.TicksToNextPhase(tick) < 35 * Second;
        if (!walk && !sea) return;
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i).Damage > 0 && _world.Health[i] > _world.TypeOf(i).Health * 60 && (_world.Kind[i] == Mover.Ship ? sea : walk))];
        int size = ready.Sum(i => _world.TypeOf(i).Supply);
        if (size < (sea ? Math.Min(6, _army) : _army) && Me.Supply < Me.SupplyLimit * 9 / 10 || ready.Length == 0) return;
        int target = Target(Base, sea);
        if (target < 0) return;
        if (walk && !land) ready = [.. ready.Where(i => _world.Kind[i] == Mover.Foot)];
        if (ready.Length == 0) return;
        if (size > _habits.Largest)
        {
            int sent = 0;
            ready = [.. ready.TakeWhile(i => (sent += _world.TypeOf(i).Supply) <= _habits.Largest)];
        }
        foreach (int i in ready) _role[i] = Post.Attacker;
        Give(OrderKind.AttackMove, target, ready, cautious: true);
        if (land) _army = Math.Min(Math.Min(32, _habits.Largest), _army * 5 / 4);
        _attacks++;
    }

    /// <summary>The nearest enemy building it knows of. When it has found none for a long time it goes to look at the far corner of the map.</summary>
    private int Target(int from, bool ships)
    {
        int best = -1;
        long nearest = long.MaxValue;
        foreach ((int enemy, int at) in Enemies())
        {
            if (!_world.TypeOf(enemy).IsBuilding || Far(from, at) >= nearest || ships && Far(at, NearestWater(at)) > 60_000L * 60_000) continue;
            nearest = Far(from, at);
            best = ships ? NearestWater(at) : at;
        }
        // A vent that the enemy holds is worth a fight too, with an extractor or without.
        for (int v = 0; v < _world.Map.Vents.Length; v++)
        {
            int cell = _world.Map.Vents[v].Cell;
            if (ships || _match.Owner[v] != 1 - _side || !View.Knows(cell) || Far(from, cell) >= nearest) continue;
            nearest = Far(from, cell);
            best = cell;
        }
        return best >= 0 || ships || _world.Tick < 6 * 60 * Second ? best : Turn(Map.Cells - 1 - Turn(Base));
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
