namespace TidebreakWars.Rules;

/// <summary>
/// The first opponent for matches with bases: plain, but honest. It has a base, money and orders like a player and knows
/// only what its side has seen. What it builds follows a fixed list, and it attacks when enough units are together and
/// the sea is right for them. A computer that plans takes its place later; see the roadmap.
/// </summary>
public sealed partial class Builder
{
    private Map Map => _world.Map;
    /// <param name="Reaction">Ticks between two looks at everything.</param>
    /// <param name="Rest">Ticks it waits after it has placed a building, before it orders the next.</param>
    /// <param name="Extractors">How many it wants.</param>
    /// <param name="Guards">Strength of the army it wants for each extractor before it builds on.</param>
    /// <param name="Attack">Strength of the first army it sends out. Each later one is a quarter larger.</param>
    /// <param name="Largest">Strength it sends out at once at most. The rest stays at home.</param>
    /// <param name="Most">Strength of its whole army at most.</param>
    /// <remarks>Strength is counted in units of 550 brine-fire: a Halberd is 2, three squads of riflemen are 1.</remarks>
    /// <param name="Idle">Ticks a factory stands still after each unit.</param>
    /// <param name="Thrifty">Whether it collects salvage, repairs its buildings and builds a fleet.</param>
    /// <param name="Quick">How much it cares for the speed of units, in percent. A little on the higher levels: it only decides between units that are about equally good.</param>
    private sealed record Habits(int Reaction, int Rest, int Extractors, int Guards, int Attack, int Largest, int Most, int Idle, bool Thrifty, int Quick);

    private const int Second = Tide.TicksPerSecond, Runners = 2;
    private const int Walk = 325;                   // mm a tick: the speed of a tank, by which others are judged
    private static Habits Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(6 * Second, 25 * Second, 3, 2, 5, 8, 16, 18 * Second, false, 0),
        BotLevel.Medium => new(4 * Second, 15 * Second, 4, 3, 12, 40, 120, 0, true, 0),
        BotLevel.Hard => new(2 * Second, 8 * Second, 6, 4, 9, 70, 120, 0, true, 4),
        _ => new(2 * Second, 1 * Second, 6, 6, 9, 90, 120, 0, true, 8), // with 12 guards for each extractor it had one less after ten minutes, and won 48% of 400 where it wins 71% with 6; 5 is no better and loses more of them.
            // with 130 the Soviet Union won 4 of 60, with 30 it won 11 of 55: only NATO has quick units that are also good
    };

    // The whole plan. What is missing first in this list is built next, so a lost building is replaced by itself.
    // One War Hangar spends what six extractors earn, so a second one only comes when money is left over.
    private static readonly Role[] _order =
    [
        Role.Power, Role.Extractor, Role.Barracks, Role.Factory, Role.Extractor, Role.Tech, Role.Power, Role.Extractor, Role.Airfield,
        Role.Extractor, Role.Yard, Role.Power, Role.Extractor, Role.Extractor, Role.Power, Role.Extractor, Role.Extractor,
    ];
    private const int Least = 5, Ahead = 35 * Second; // the smallest army it sends, and how long before the Ebb
    private const int Rich = 2500, MostHangars = 3;
    private const int WorthAFighter = 1400;         // brine-fire of enemy aircraft that call for one fighter
    // More turrets than one only when money is left over: what stands at home wins nothing.
    private const int Turrets = 3, Strong = 20; // Strong: supply of an army that can go for the heart of a base

    private enum Post : byte { Army, Runner, Attacker, Raider, Prowler, Taker, Digger, Settler, Follower, Waiter, Sailor, Sweeper, Keeper, Helper, Ferry, Lander, Harbour, Drawn }

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly int _start;                    // its place on the map
    private readonly bool _turned;                  // and whether that is turned half around
    private readonly BotLevel _level;
    private readonly bool _shelters;                // it uses houses
    private bool _landlocked;                       // it found no place for a yard
    private bool _growing;                          // the base is not finished: money goes there once the guard is strong enough
    private readonly Habits _habits;
    private readonly int[] _plan;
    private readonly int _command, _plant, _extractor, _hangar, _yard, _skiff; // of its own union
    private readonly Post[] _role;
    private readonly int[] _generation, _way, _sentAt, _busyAt; // _busyAt: until when a factory has enough to do
    private Random64 _dice;
    private readonly int _taste;
    private int _regroupAt, _next, _restUntil, _army, _tried, _attacks, _strikes = -1; // _strikes: the tide in which it last attacked by land, or gave up waiting
    private readonly List<int> _mine = [], _buildings = [];
    private int _aloft;                             // what it knows of bombers, airships, attack drones and jammers of the enemy, in brine-fire
    private readonly int[] _expects, _have;         // what it expects of the enemy, and what it has, for each type, in brine-fire

    internal byte Who => _player;
    public Builder(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        _character = CharacterFor?.Invoke(match, player) ?? Character.Of(match.Setup, player);
        _gentle = IsGentle(match.Setup, player);
        _calm = CalmOf?.Invoke(match, player) ?? (IsCalm(match.Setup, player) ? Calm.All : Calm.None);
        if (_gentle) _habits = _habits with { Reaction = 4 * Second, Attack = FirstParty, Most = SmallArmy, Idle = Slowly };
        _habits = _habits with { Attack = _habits.Attack * _character.Army / 100, Guards = Math.Max(1, _habits.Guards * _character.Guards / 100), Extractors = _habits.Extractors + _character.Vents };
        (_pumpsSince, _shuns) = (new int[_world.Map.Vents.Length], new int[_world.Map.Vents.Length]);
        Array.Fill(_pumpsSince, -1);
        (_thoughts, _restsUntil, _bare, _groundless) = (Of(match, player, level), new int[_world.X.Length], new long[_world.Types.Count], new int[_world.Types.Count]);
        _start = _world.StartOf(player);
        _turned = _world.Map.IsTurned(_start);
        _many = _world.Sides > 2 || _world.Map.Plan.Starts.Length > 2;
        _pressing = _many && (match.Players.Length > 2 || match.UnlimitedMoney || (level is BotLevel.Medium or BotLevel.Hard) && Has(Thought.Gathers) && match.Isle is null) && level > BotLevel.Easy && Plainly?.Invoke(match, player) != true;
        LookCell = Map.Width > 320 ? 24 : 12;
        Catalogue types = _world.Types;
        _level = level;
        bool old = Plainly?.Invoke(match, player) == true;
        _shelters = !old && Homeless?.Invoke(match, player) != true;
        // With several enemies matches are long, and Medium and Hard too would sit on what they earn. With unlimited money every level spends, each as well as it can.
        _grows = !old && (level == BotLevel.Admiral || match.UnlimitedMoney || _many);
        _settles = !match.UnlimitedMoney ? 150 * Second : Mind.Settles;
        if (level == BotLevel.Admiral && old) _habits = _habits with { Guards = 5 };
        if (level == BotLevel.Admiral && !old && match.Setup.Mission != null) _habits = _habits with { Guards = 12 }; // missions were weighed with a computer that builds on later
        _plan = Prefer([.. _order.Select(role => match.Own(player, role))], (_character.First ?? []).Select(f => (match.Own(player, f.Role), f.Place)));
        int Own(Role role) => match.Own(player, role);
        (_command, _plant, _extractor, _hangar, _yard, _skiff) = (Own(Role.Command), Own(Role.Power), Own(Role.Extractor), Own(Role.Factory), Own(Role.Yard), Own(Role.Raider));
        int slots = _world.X.Length;
        (LookWide, LookHigh) = (Map.Width / LookCell, Map.Height / LookCell);
        _looked = new int[LookWide * LookHigh];
        Array.Fill(_looked, -10_000);
        (_role, _generation, _way, _sentAt, _busyAt) = (new Post[slots], new int[slots], new int[slots], new int[slots], new int[slots]);
        (_expects, _have, _ordered) = (new int[types.Count], new int[types.Count], new int[types.Count]);
        (_compared, _lacks) = (new long[types.Count], new sbyte[types.Count]);
        _dice = new Random64(seed * 37 + (ulong)match.TurnOf(player) + 1);
        for (int n = 0; n < 8; n++) _dice.Next(2);
        _taste = _dice.Next(1000);
        _army = _habits.Attack * (90 + _dice.Next(31)) / 100;
        // On a map for many the computers do not all think in the same tick. The seed decides who begins.
        _next = 20 + (_world.Map.Plan.Starts.Length > 2 ? (match.Players.Length > 2 ? match.TurnOf(player) : player) * _habits.Reaction / match.Players.Length : 0);
        (_gathers, _wing, _saw) = (new bool[slots], new int[slots], new int[slots]);
        _arsenal = [.. match.Offers(player, _command).Where(t => IsDefence(types[t]))];
        _ = (match.BasePlaces, match.DryGround);
        Remember();
        PlanYard();
        PlanAhead();
        if (!_many) return;
        for (int p = 0; p < match.Players.Length; p++) _fancy[p] = _dice.Next(200);
        _ = (match.Camps, match.Basins, _pressing || Has(Thought.Ends) ? match.Road(0, 0) : 0); // measured before the match begins
    }

    private PlayerState Me => _match.Players[_player];
    private TeamView View => _world.Views[_side];

    /// <summary>Both sides think in the same corner of the map: this turns a cell of the map round for the second side, and back.</summary>
    private int Turn(int cell) => !_turned ? cell : _world.Map.Mirror(cell);

    /// <summary>The cell in the middle of a unit. That of a building can lie between two cells: then it is the one on the same end for both sides.</summary>
    private int MiddleOf(int i, int x, int y) => Map.CellAt(x - (_world.IsTurned(i) ? 1 : 0), y - (_world.IsTurned(i) && !_world.Map.Plan.Facing ? 1 : 0));

    private bool OnMap(int x, int y) => (uint)x < _world.Map.Wide && (uint)y < _world.Map.High;

    /// <summary>The same for the place of a building.</summary>
    private int TurnFor(UnitType building, int cell) => Turn(cell) + _world.Map.ShiftFor(building, _start);

    /// <summary>It spends nothing: the pilot of the tests needs the money for the goal of a mission.</summary>
    internal bool Saves { get; set; }
    /// <summary>The id of somebody whom it does not lead: a pilot of the tests brings him somewhere. -1: nobody.</summary>
    internal int Leaves { get; set; } = -1;

    public void Think()
    {
        if (_world.Tick < _next) return;
        _next = _world.Tick + _habits.Reaction;
        ForgetWorkedOut();
        _mine.Clear();
        _buildings.Clear();
        _theirs.Clear();
        _trucks.Clear();
        _giants.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] || _world.TypeOf(i).IsOfPlace || _world.TypeOf(i).IsForNow || _world.IsYoung(i) || _world.Player[i] == _player && (_world.IsCopy(i) || _world.KeeperOf(i) >= 0)) continue; // the guns of a fort and those that a workshop puts up look after themselves, copies go with those they are like, and small ones with their mother
            if (_world.Player[i] != _player) { if (_many && _world.Team[i] == _side && _world.TypeOf(i).IsBuilding) _theirs.Add(i); continue; }
            if (_world.TypeOf(i).Role == Role.GoldTruck) { _trucks.Add(i); continue; }
            if (_world.TypeOf(i).IsGiant) { _giants.Add(i); continue; } // led by itself: Builder.Giants.cs
            if (_generation[i] != _world.Generation[i] || _world.Born[i] > _world.Tick - _habits.Reaction) (_generation[i], _role[i], _way[i], _sentAt[i], _busyAt[i], _wing[i]) = (_world.Generation[i], Post.Army, -1, 0, 0, 0);
            if (_world.IsAboard(i)) continue;       // who leads the transport leads him too
            if (Leaves >= 0 && _world.IdOf(i) == Leaves) continue;
            (_world.TypeOf(i).IsBuilding ? _buildings : _mine).Add(i);
        }
        Steps.To("computers: looks around"); // no text
        AnswerWave();
        if (_buildings.Count == 0) { BeginAgain(); return; }
        LookAround();
        TakeNotes();
        Survey();
        if (_many && _world.Tick >= _measured + Minute) { _measured = _world.Tick; _water.Clear(); _reached.Clear(); } // a bridge may have fallen
        if (_many) { FindSeats(); SeeEnd(); PickRival(); Recover(); }
        if (!Saves) SpendMore();
        Steps.To("computers: base"); // no text
        PlaceReady();
        if (!Saves) { OrderBuildings(); if (!SaveFallen()) Settle(); OrderUnits(); BuyUpgrades(); }
        PermitAbilities();
        CountScouts();
        LookAhead();
        Steps.To("computers: sends crews, scouts and bombers"); // no text
        SendCrews();
        TendNeighbours();
        bool blind = _match.IsMapFrozen(_player); // while its small map stands still nobody goes on a trip
        if (!blind) { SendScouts(); SendBombers(); }
        SendRounds();
        SendSupport();
        HuntSubmarines();
        SendHackers();
        SendSpies();
        Steps.To("computers: mends and walls"); // no text
        Mend();
        if (Plainly?.Invoke(_match, _player) != true && WithoutWalls?.Invoke(_match, _player) != true) BuildWalls();
        Steps.To("computers: places and houses"); // no text
        if (!blind) SendRunners();
        SeekPlaces();
        UseHouses();
        Steps.To("computers: defence, giants and allies"); // no text
        if (_many) DefendAll(); else Defend();
        SpringTrap();
        MindGiants();
        HelpAllies();
        FollowPlans();
        Steps.To("computers: small parties"); // no text
        SeekHarbour();
        CatchHackers();
        CatchSpies();
        FreeCharmed();
        FreeHeld();
        SendDiggers();
        LieInWait();
        FollowRoads();
        Steps.To("computers: mines and raids"); // no text
        UseMines();
        if (!blind) { if (_habits.Thrifty && !_match.IsSiege) Raid(); Prowl(); }
        Steps.To("computers: ships and landings"); // no text
        RepelShips();
        if (!_match.IsSiege) Sail();
        Land();
        FightIsle();
        Steps.To("computers: the attack"); // no text
        SendStings();
        BreakOff();
        MindDecoys();
        if (_match.IsSiege) MendHurt(); // waves have no base to go to: it stays at home
        else if (_many) Campaign(); else Attack();
    }

    private void Give(OrderKind kind, int cell, IEnumerable<int> units, int type = -1, bool legs = false, bool cautious = false)
    {
        if (kind == OrderKind.AttackMove && IsCrossedOut(cell)) return;
        _match.Give(new Command(_player, kind, cell, -1, [.. units.Select(_world.IdOf)], cautious, Type: type, Legs: legs));
    }

    private int Count(int type) => _buildings.Count(i => _world.Type[i] == type);

    // ---- The base ----

    /// <summary>The heart of the first base: the base building that is nearest to where it started.</summary>
    private int Base
    {
        get
        {
            if (_baseAt == _world.Tick) return _base;
            int best = -1, home = _world.Map.Home(_start, Mover.Land);
            foreach (int i in _buildings) if (_world.Type[i] == _command && (best < 0 || Far(_world.CellOf(i), home) < Far(_world.CellOf(best), home))) best = i;
            _base = _world.CellOf(best >= 0 ? best : _buildings[0]);
            _baseAt = _world.Tick;
            return _base;
        }
    }

    /// <summary>Looks for a place around the middle of the base, a few each time, and goes on further out the next time.</summary>
    private void PlaceReady()
    {
        NoteVents();
        if (PlacesMany) { PlaceAll(); return; }
        // A new command structure comes before everything else that waits.
        foreach (Job job in Me.Queue.Where(j => j.Ready).OrderBy(j => j.Type == _command ? 0 : 1).ToArray())
        {
            if (job.Type == _extractor)
            {
                int vent = FreeVent();
                if (vent >= 0 && TryPlace(job.Type, _world.Map.Vents[vent].Cell)) return;
                if (vent < 0) _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type)); // somebody has taken it
                continue;
            }
            int middle = MiddleFor(job.Type, out int other);
            for (int n = 0; n < 70; n++)
            {
                (int x, int y) = Around(_tried++);
                x = middle % Map.Width + 2 * x;
                y = middle / Map.Width + 2 * y;
                if (OnMap(x, y) && TryPlace(job.Type, TurnFor(_world.Types[job.Type], y * Map.Width + x))) return;
            }
            if (_tried > Tries && other >= 0 && Spreads) { (_full, _fullUntil, _tried) = (other, _world.Tick + 4 * Minute, 0); return; }
            bool guard = _world.Types[job.Type].Role == Role.Defence;
            if (_tried <= (guard ? 1000 : 3000)) return; // a thousand reach 60 m: further out it would guard nothing
            _tried = 0;
            if (guard)
            {
                _noPlace.Add(job.Type);         // there is no ground for it here
                _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
                return;
            }
            if (GivesUpDock(job) || GivesUp(job)) return;
            if (job.Type == _command) return;
            if (job.Type != _yard)
            {
                // It takes the money back and builds something else for some minutes. What has no place would keep everything behind it waiting for ever.
                (_placeless, _placelessUntil) = (job.Type, _world.Tick + 4 * Minute);
                _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
                return;
            }
            if (_match.Players.Length <= 2) return;
            // The harbour is too far from the base. It takes the money back and does without ships.
            _landlocked = true;
            _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
            return;
        }
    }

    /// <summary>Around which place it looks for ground for a building: turrets go to the side of the base that faces the enemy, yards into the harbour.</summary>
    /// <param name="other">Another base that it is for, or -1.</param>
    private int MiddleFor(int type, out int other)
    {
        int middle = Turn(_world.Types[type].Tab == Tab.Defences ? PlaceFor(_world.Types[type]) : type == _yard ? _world.Map.Harbour(_start) : type == _command ? OldPlace : Base);
        if (_match.HasGold && PlaceForEarner(type) is >= 0 and var earns) middle = Turn(earns);
        other = type == _yard || type == _command || _world.Types[type].OnWater ? -1 : Spreads ? BaseFor(_world.Types[type]) : BranchFor(type);
        if (other >= 0 && other != Base) middle = Turn(other); else other = -1;
        return middle;
    }

    /// <summary>Where a new command structure goes: the high ground of the start, or beside what is left when that is too far away. From middle to middle: that is what a new one reaches.</summary>
    private int OldPlace => _world.Map.Home(_start, Mover.Land) is var home && _buildings.Any(i => Far(_world.CellOf(i), home) < 128_000L * 128_000) ? home : Base;

    private bool TryPlace(int type, int cell)
    {
        bool legs = _match.WantsLegs(type, cell);
        if (_match.CheckPlace(_player, type, cell, legs, tidy: true) != Site.Fine) return false;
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
            if ((_many ? MayPump(v) : _match.Owner[v] == _side && _match.Extractors[v] < 0) && IsWorthIt(v) && (best < 0 || Far(Base, _world.Map.Vents[v].Cell) < Far(Base, _world.Map.Vents[best].Cell))) best = v;
        return best;
    }

    /// <summary>Whether there is a vent for one more extractor, with those that it and its allies have ordered.</summary>
    private bool HasRoomForExtractor()
    {
        if (_many) return WantsExtractor();
        int free = 0;
        for (int v = 0; v < _world.Map.Vents.Length; v++) if (_match.Owner[v] == _side && _match.Extractors[v] < 0 && IsWorthIt(v)) free++;
        for (int p = 0; p < _match.Players.Length; p++) if (_match.Setup.Players[p].Side == _side) free -= _match.Players[p].Queue.Count(j => j.Type == _extractor);
        return free > 0;
    }

    /// <summary>It has looked everywhere for a place for this, not long ago.</summary>
    private bool HasNoPlace(int type) => type == _placeless && _world.Tick < _placelessUntil || _groundless[type] > _world.Tick;
    private int _placeless = -1, _placelessUntil;

    private void OrderBuildings()
    {
        if (_match.LacksCommand(_player))
        {
            // Nothing else can be built without it, so it does not wait for anything, not even for the money.
            if (_match.WhyNot(_player, _command) == Lack.None) _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, _command)], Type: _command));
            return;
        }
        CountSkies();
        if (_world.Tick < _restUntil) return;
        int maker = _match.MakerFor(_player, _plant);
        if (maker < 0) return;
        bool busy = Me.Queue.Any(j => _world.Types[j.Type].Tab == Tab.Structures), guarding = Me.Queue.Count(j => _world.Types[j.Type].Tab == Tab.Defences) >= GunsAtOnce;
        // Something against aircraft as soon as it has seen some that bite.
        int flyers = Enumerable.Range(0, _world.Count).Where(i => _world.Team[i] != _side && View.HasMet(i) && !View.SawFall(i) && _world.TypeOf(i) is { Mover: Mover.Air } and ({ Damage: > 0 } or { Seats: > 0 })).Sum(i => _world.TypeOf(i).Cost);
        if (TheirAids(Aid.Aircraft) > 0) flyers = Math.Max(flyers, 1); // one battery: more of them only make the match longer
        flyers = Foreseen(flyers);
        if (NeedsPowerForGuns) Order(_plant);
        int hangars = Count(_hangar);
        if (!guarding && NextDefence(flyers) is >= 0 and var defence) Order(defence);
        _growing = busy || _plan.Distinct().Any(t => !(_landlocked && t == _yard) && !IsForLater(t) && Count(t) < _plan.Count(p => p == t) && (t != _extractor || !_many && Count(t) < WantedExtractors && HasRoomForExtractor()));
        if (!busy && FirstRefinery() is >= 0 and var first) { Order(Me.PowerMade - Me.PowerUsed + _world.Types[first].Power < 0 ? _plant : first); return; }
        if (_many && !busy && Count(_plant) > 0 && !FactoryComesFirst && WantsExtractor()) { Order(Me.PowerMade - Me.PowerUsed + _world.Types[_extractor].Power < 0 ? _plant : _extractor); return; }
        if (_grows && Luxury() is >= 0 and var luxury && !_plan.Distinct().Any(t => !(_landlocked && t == _yard) && Count(t) + Queued(t) == 0 && t != _extractor && !(PlacesMany && HasNoPlace(t)) && _match.WhyNot(_player, t) == Lack.None)) { Order(luxury); return; }
        if (!busy && !guarding && Me.Money > 1500 && NextForBranch() is >= 0 and var outfit && !HasNoPlace(outfit)) { Order(outfit); return; }
        if (!busy && NextEarner() is >= 0 and var earner && !HasNoPlace(earner)) { Order(Me.PowerMade - Me.PowerUsed + _world.Types[earner].Power < 0 ? _plant : earner); return; }
        // An army for what it has to guard comes before more to guard.
        bool rich = Wealth > 0; // then he builds several things of the plan at the same time
        if (busy && (!rich || Me.Queue.Count(j => _world.Types[j.Type].Tab == Tab.Structures) >= Math.Min(4, 1 + Wealth)) || hangars > 0 && !Guarding && Me.Money < 3000 && !(_many && Ruined)) return;
        var wanted = new Dictionary<int, int>(); // only looked up, never gone through
        foreach (int type in _plan)
        {
            int so = wanted[type] = wanted.GetValueOrDefault(type) + 1;
            if (Count(type) + (rich ? Queued(type) : 0) >= so || type == _extractor && (_many || so > WantedExtractors || !HasRoomForExtractor()) || type == _yard && (!_habits.Thrifty || _landlocked)) continue;
            if (_many && Ruined && type != _plant && type != _hangar && _world.Types[type].Role != Role.Barracks) continue; // only what can win a vent back
            if (HasNoPlace(type) || IsForLater(type) || _match.WhyNot(_player, type) != Lack.None) continue;
            // Never more than the power allows.
            Order(Me.PowerMade - Me.PowerUsed + _world.Types[type].Power < 0 ? _plant : type);
            return;
        }
        if (Me.LowPower || Me.Money > Rich && Me.PowerMade - Me.PowerUsed < 15) Order(_plant);
        else if (Me.Money > Rich && hangars < (_gentle ? 1 : MostHangars)) Order(_hangar);

        void Order(int type) => _match.Give(new Command(_player, OrderKind.Build, -1, -1, [maker], Type: type));
    }

    private const int OneStrong = 550;              // brine-fire

    /// <summary>What units count for in a fight, by their price and what is left of them. What has no weapon counts for nothing.</summary>
    private int Strength(IEnumerable<int> units)
    {
        long worth = 0;
        foreach (int i in units) if (_world.TypeOf(i).Damage > 0) worth += _world.TypeOf(i).Cost;
        return (int)(worth / OneStrong);
    }

    /// <summary>
    /// The strength it has to expect on the ground: enemies that it has seen and not seen fall, turrets included. One that
    /// it has lost sight of may be somewhere else by now, so after a minute it slowly counts for less.
    /// </summary>
    private int Feared()
    {
        long worth = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0, Jet: false } type || type.Mover == Mover.Ship) continue;
            int age = View.CanSee(i) ? 0 : _world.Tick - View.LastSeen(i).Tick;
            worth += type.Cost * (long)Math.Clamp(100 - (age - 60 * Second) / (2 * Second), 40, 100) / 100;
        }
        return (int)(worth / OneStrong);
    }

    /// <summary>Whether the army is large enough for what it has to guard.</summary>
    private bool Guarding => Strength(_mine) >= Math.Min(30, 1 + _habits.Guards * Count(_extractor));

    private void OrderUnits()
    {
        // A building that waits for money comes first, unless there are too few to guard it.
        bool saving = Me.Queue.Any(j => _world.Types[j.Type].IsBuilding && (j.State == JobState.NoMoney && (Guarding || j.Type == _command) || j.Ready && Me.Money < (j.Type == _command ? 1500 : 500)));
        int[] factories = [.. _buildings.Where(b => _world.TypeOf(b).Makes.Any(t => !_world.Types[t].IsBuilding))];
        foreach (int factory in factories)
        {
            bool yard = _world.TypeOf(factory).OnWater;
            if (_world.Rally[factory] < 0) Give(OrderKind.SetRally, Turn(Turn(Base) + (yard ? 66 - 27 * Map.Width : 26 + 4 * Map.Width)), [factory]);
        }
        if (_many && Ruined && Me.Queue.Any(j => j.Type == _extractor && !j.Ready)) return; // everything goes into the first vent
        if (EarnsAgain()) return;
        if (saving || SavesForGiant() || Strength(_mine) >= Math.Min(Math.Min(MostStrength, CalmStrength), MostOfLeader) || _match.HasEnough(_player)) return;
        // The only answer to something that it knows of comes before more of everything: nobody else spends while it waits for money.
        if (Me.Money < 1500 && Me.Queue.Any(j => j.State == JobState.NoMoney && _world.Types[j.Type].OnlySinks)) return;
        Consider();
        if (_grows) CountQueue(); else Array.Clear(_ordered);
        CountFront();
        FindBare();
        // What every factory would make now, and how good that is. A poor choice waits when money is short.
        var wanted = factories.Select(f => (Factory: f, Best: BestOf(f))).Where(w => w.Best.Type >= 0).OrderByDescending(w => _world.Types[w.Best.Type].OnlySinks).ToArray();
        int most = wanted.Length == 0 ? 0 : wanted.Max(w => w.Best.Score);
        foreach ((int factory, (int type, int score)) in wanted)
        {
            int id = _world.IdOf(factory);
            if (_grows && Me.AtOnce > 1) { FillUp(factory, id); continue; }
            if (_busyAt[factory] > _world.Tick || Me.Queue.Any(j => j.Maker == id)) continue;
            if (Me.Money < 1500 && score < most * (_growing && Guarding ? 10 : 7) / 10) continue;
            Give(OrderKind.Build, -1, [factory], type);
            _ordered[type]++;
            if (_world.Types[type].Role == Role.Spy) _nextHacker = _world.Tick + 100 * Second;
            if (_world.Types[type].Robs) _nextSpy = _world.Tick + SpyRest;
            if (_world.Types[type] is { Helps: true } or { Pulls: true }) _nextHelper = _world.Tick + HelperRest;
            _busyAt[factory] = _world.Tick + _world.Types[type].BuildTicks + _habits.Idle;
            if (_world.Types[type].OnlySinks && Me.Money < 1500) return;
        }
    }

    /// <summary>
    /// What it expects to meet: the units it has seen and not seen fall, and besides them a little of everything the enemy
    /// could have. So it has an answer to what is there, and is not helpless against what it has not seen yet.
    /// </summary>
    private void Consider()
    {
        Array.Fill(_compared, -1);
        Array.Clear(_expects);
        Array.Clear(_have);
        foreach (int i in _mine) _have[_world.Type[i]] += _world.TypeOf(i).Cost;
        int seen = _aloft = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || !View.CanSee(i) && !View.Remembers(i) && _world.TypeOf(i).IsBuilding) continue;
            // An old sight counts for less, and so does somebody with whom it has nothing to do now.
            int age = View.CanSee(i) ? 0 : _world.Tick - View.LastSeen(i).Tick;
            int worth = _world.TypeOf(i).Cost * Math.Max(20, 100 - age / (3 * Second)) / 100;
            if (_many && _world.Player[i] != _rival && _hurts[_world.Player[i]] == 0) worth /= 3;
            _expects[_world.Type[i]] += _world.TypeOf(i).IsBuilding ? worth / 4 : worth;
            if (_world.Kind[i] == Mover.Air && _world.TypeOf(i) is { OneWay: false, Role: not (Role.Fighter or Role.Scout) }) _aloft += worth;
            seen += worth;
        }
        foreach (UnitType type in _world.Types.All) if (type.Tab != Tab.None && type.Damage > 0 && type.Role != Role.GoldTruck && CouldMeet(type)) _expects[type.Index] += (250 + seen / 40) * Imagined / 100;
        _crowd = 0;
        foreach (UnitType enemy in _world.Types.All) if (!enemy.IsBuilding) _crowd += _expects[enemy.Index] / enemy.Cost;
    }

    /// <summary>The unit that a factory should make next, or -1. The score is from 0 to about 1000.</summary>
    private (int Type, int Score) BestOf(int factory)
    {
        (int Type, int Score) best = (-1, 0);
        int army = _have.Sum() + 1, flak = Enemies().Where(e => _world.TypeOf(e.Unit).Role == Role.AntiAir).Sum(e => _world.TypeOf(e.Unit).Cost);
        bool waits = WaitsForGround, hunts = _level > BotLevel.Easy && Submarines().Count > 0, hears = _mine.Any(i => _world.TypeOf(i).Sonar > 0);
        // What a jammer would spoil: drones, and whoever fires missiles.
        int flying = _world.Types.All.Where(t => t.IsDrone || t.Guns.Any(g => g.CanBeStopped)).Sum(t => _expects[t.Index]);
        foreach (int type in _match.Offers(_player, _world.Type[factory]))
        {
            UnitType unit = _world.Types[type];
            if (Lacks(type) || IsTooGreat(unit) || unit.Single && _match.WhyNot(_player, type) == Lack.OnlyOne || _presses && unit.Damage > 0 && unit.Mover != Mover.Ship && StaysBehind(unit)) continue;
            if (unit.Role == Role.GoldTruck) { if (_trucks.Count + Queued(type) + (_grows ? _ordered[type] : 0) < WantedTrucks()) best = Better(best, type, 900); continue; }
            if (unit.Seats > 0) { if (TransportsWanted(unit) > 0) best = Better(best, type, Strength(_mine) * 2 > OnLandings.Army * 3 ? 820 : 620); continue; } // a strong army can spare it
            int count = _mine.Count(i => _world.Type[i] == type) + (_grows ? Queued(type) + _ordered[type] : 0);
            bool full = unit.NeedsPad && _world.FreePads(_player) <= Me.Queue.Count(j => _world.Types[j.Type].NeedsPad) + (_grows ? _world.Types.All.Sum(t => t.NeedsPad ? _ordered[t.Index] : 0) : 0);
            if (!full && !unit.Single && WantedInTheSky(unit) is > 0 and var sky) { best = Better(best, type, sky); continue; }
            if (unit.Single && count + Queued(type) > 0) continue; // a second one is refused, and the factory would wait for nothing
            if (unit.Pulls && !CrossesOver(unit.Mover)) continue; // alone at home it pulls nobody
            // Things that do not fight, or only protect others: a few are enough.
            if (unit.Damage == 0 || unit.Guards > 0 || unit.Pulls || unit.Dome > 0)
            {
                int want = unit.Carries > 0 ? Me.Supply > 24 ? 1 : 0 : unit.Role switch { Role.Engineer => Me.Supply > 12 ? 2 : Me.Supply > 4 ? 1 : 0, Role.Spy => HackersWanted, Role.Thief => SpiesWanted, Role.Scout => MournsScouts ? 0 : (_level >= BotLevel.Hard && Me.Supply > 10 ? 2 : _level > BotLevel.Easy && Me.Supply > 3 ? 1 : 0) + _character.Scouts, Role.Support => _level > BotLevel.Easy && flying >= 3500 ? 1 : 0, Role.Flak => _level > BotLevel.Easy ? Math.Clamp((flying - 1500) / 2500, 0, 2) : 0, Role.Vessel => EscortsWanted(unit, flying), _ => unit.Helps || unit.Pulls ? HelpersWanted(unit) : 0 };
                if (Spreads && unit.OnlyProtects) want += _aloft / 12_000;
                if (count < want + (hunts && unit.Role == Role.Scout ? 1 : 0) + (NeedsSweeper && unit.Role == Role.Scout && count == 0 ? 1 : 0) + (_presses && unit.Role == Role.Scout && Hides() ? 2 : 0)) best = Better(best, type, 600);
                continue;
            }
            // A ship with torpedoes alone goes with the fleet, one or two of them, once the enemy has ships.
            if (unit.Role == Role.Vessel && unit.Prefers[(int)Armour.Hull] > 0 && !HitsGround(unit)) { if (_level > BotLevel.Easy && count + (_grows ? 0 : Queued(type)) < Math.Min(2, Afloat() / 2200)) best = Better(best, type, 860); continue; }
            // A hunter of the sea can do nothing on land: it answers the ships and yards that the enemy is known to have.
            if (unit.OnlySinks) { if (_level > BotLevel.Easy && Me.Supply > 12 && count + (_grows ? 0 : Queued(type)) < Math.Min(2, Afloat() / 2200)) best = Better(best, type, 850); continue; } // before one more boat of the usual kind
            if (full) continue; // no pad for it
            // A fighter hits nothing on the ground, so it comes first when there is enough to shoot down.
            if (unit.Role == Role.Fighter && _level > BotLevel.Easy && count < (Spreads ? Math.Max(Math.Min(2, _aloft / WorthAFighter), _aloft / 9000) : Math.Min(2, _aloft / WorthAFighter))) { best = Better(best, type, 600); continue; }
            int score = Worth(unit) * AtSea(unit) / 100;
            // Bombers that dare not fly are lost money, so with every battery it knows of they are worth less.
            if (Strikes(unit) || Rounds(unit)) score = score * 1000 / (1000 + flak * Daring(unit) / 100);
            if (!unit.Jet) score = score * (100 + (Math.Clamp(unit.Speed * 100 / Walk, 50, 260) - 100) * _habits.Quick / 100) / 100;
            if (Spreads) score = score * Dear(unit) / 100;
            score = score * (100 + 2 * Answers(unit)) / 100; // who can also shoot at what flies, when nobody else does
            bool leads = Has(Thought.Fronts) && unit.Role == Role.Tank; // the others wait for the slowest one on the way: World.March.cs
            if (_presses && unit.Mover != Mover.Ship && !leads) score = score * Arrives(unit) / 100;
            score = score * InFront(unit) / 100;
            if (waits && MindsNoSea(unit)) score *= 2;
            // Of everything something: the more of the army is of this kind already, the less one more is worth.
            score = score * 100 / (100 + 120 * _have[type] / army);
            // A few shields cover everybody behind them. A whole army of them only walks slowly.
            if (unit.Screen > 0 && count >= 2 + army / 12_000) score /= 2;
            // Light and fast ones find vents and salvage, so the first few are worth more than their guns.
            if (unit.Role == Role.Raider && count < 4) score = score * 3 / 2;
            // No admiral is without the ship that only his country has: the first one comes before more of the usual ones.
            if (unit.Role == Role.Vessel && count == 0 && unit.Army is not ("nato" or "soviet")) score = score * 9 / 5;
            // One or two who throw a wall of fire change a battle for everybody beside them. No duel shows it.
            if (unit.Ability.Effect == Effect.FireWall && Me.Supply > 14 && count < Math.Clamp(Me.Supply / 30, 1, 2)) score *= 2;
            // Who can never get to the enemy only helps to guard the base.
            if (!CrossesOver(unit.Mover)) score /= 4;
            // Ships rule the harbour and the shore, but only land units finish a base on high ground.
            if (unit.Mover == Mover.Ship && (_mine.Where(i => _world.Kind[i] == Mover.Ship && !_world.TypeOf(i).OnlySinks).Sum(i => _world.TypeOf(i).Cost) * 10 > army * FleetShare || IsFleetFull(unit))) continue;
            // Somebody has to hear the submarines that it knows of.
            if (hunts && !hears && unit.Sonar > 0) score = score * 2;
            Weighed?.Invoke(_match, _player, unit, Worth(unit), _presses && unit.Mover != Mover.Ship && !leads ? Arrives(unit) : InFront(unit), 10_000 / (100 + 120 * _have[type] / army), score, Liking(type));
            // A little taste of its own, that only changes when it has made one more: a quick thinker must not change its mind more often.
            best = Better(best, type, score * (92 + (type * 7919 + count * 104_729 + _taste) % 17) / 100 * Liking(type) / 100);
        }
        return best;

        static (int, int) Better((int Type, int Score) old, int type, int score) => score > old.Score ? (type, score) : old;
    }

    /// <summary>How much this commander likes a type, in percent, for the whole match: of several that are about equally good each commander has his own, so all of them are met.</summary>
    private int Liking(int type) => (88 + Whim(type + 10_000) / 5) * _character.Likes(_world.Types[type]) / 100 * LikesNow(_world.Types[type]) / 100;

    /// <summary>
    /// How well a type does for its money against what is expected, from 0 to 1000: for each enemy type the share of the
    /// money that it destroys of all that is destroyed when the two fight.
    /// </summary>
    private int Worth(UnitType unit) => (int)(Compare(unit) * Trick(unit) / 100);

    private long Compare(UnitType unit)
    {
        if (_supposed >= 0) return CompareAnew(unit);
        if (_compared[unit.Index] < 0) _compared[unit.Index] = CompareAnew(unit);
        return _compared[unit.Index];
    }

    private long CompareAnew(UnitType unit)
    {
        WearUpgrades(unit);
        long sum = 0, weights = 0, prey = 0;
        foreach (UnitType enemy in _world.Types.All)
        {
            int weight = _expects[enemy.Index];
            if (weight == 0) continue;
            long gain = Rate(unit, enemy), loss = Spared(unit, enemy, _world.Types.GunFor(enemy.Index, unit.Index), Rate(enemy, unit));
            Mirrored(unit, enemy, ref gain, ref loss);
            if (Has(Thought.Blasts))
            {
                gain = Blasted(_world.Types.GunFor(unit.Index, enemy.Index), gain, _crowd);
                loss = Blasted(_world.Types.GunFor(enemy.Index, unit.Index), loss, _have.Sum() / 1000);
            }
            if (gain > 0) gain = WithEffects(unit, enemy, _world.Types.GunFor(unit.Index, enemy.Index)!, gain, unit.Cost, 0);
            gain += Besides(unit, enemy);
            Upgraded(unit, enemy, ref gain, ref loss);
            weights += weight;
            // Who hides under water is found late, or not at all.
            if (unit.Dives > 0 && enemy.Sonar == 0) loss /= 2;
            if (enemy.Dives > 0 && unit.Sonar == 0) gain /= 2;
            // Even against somebody who cannot answer something is lost now and then.
            if (gain > 0) prey += weight;
            if (gain > 0) sum += weight * 1000 * gain / (gain + Math.Max(loss, gain * 15 / 100) + 1);
        }
        if (weights == 0) return 500;
        long worth = sum / weights;
        // Who is made for one kind of enemy counts for a part by what it does to that kind, as long as there is enough of it.
        if (unit.Role is Role.Warrior or Role.Vehicle or Role.Flyer && prey * 10 is var part && part >= weights * 3 && part < weights * 8) worth = (worth * 65 + sum / prey * 35) / 100;
        return worth;
    }

    /// <summary>What one type destroys of another in a minute, for each brine-fire that it costs, in 1/1000. Who reaches further shoots longer.</summary>
    private long Rate(UnitType from, UnitType to)
    {
        if (_world.Types.GunFor(from.Index, to.Index) is not { } gun) return 0;
        long harm = _world.Types.Blow(from.Index, to.Index) * (long)gun.HitChance / 100 * 1200 / (from.NeedsPad ? (from.RearmTicks + 20 * Second) / from.Ammo : from.OneWay ? 40 * Second / from.Figures : gun.Reload);   // in 1/100 hit points a minute; one-way drones have a shot each and are gone
        int far = _world.Types.GunFor(to.Index, from.Index)?.Range ?? gun.Range;
        if (from.Crushes && to.Mover == Mover.Foot) harm *= 2;
        if (Watches) harm = harm * LeftOverAll(from, gun) / 100;
        if (MindsNight) harm = harm * LeftOverNights(from) / 100;
        return harm * to.Cost / to.Health * 10 / from.Cost * Math.Clamp(gun.Range * 100L / far, 40, 180) / 100;
    }

    /// <summary>Easy forgets about abilities. Medium leaves them to the crews, all but the one that nails a tank to its place: that is for better players.</summary>
    private void PermitAbilities()
    {
        for (int on = 0; on < 2; on++)
        {
            int[] units = [.. _mine.Where(i => _world.TypeOf(i).Ability.Use != AbilityUse.None && _world.Auto[i] == (on == 0) && Wanted(_world.TypeOf(i).Ability) == (on == 1))];
            if (units.Length > 0) Give(OrderKind.SetAuto, on, units);
        }
        bool Wanted(Ability ability) => ability.Auto || ability.Range == 100 ? _level > BotLevel.Easy : _level >= BotLevel.Hard;
    }

    /// <summary>Engineers go along behind an attack and take what it has shot half to pieces.</summary>
    private void SendCrews()
    {
        if (_level == BotLevel.Easy) return;
        foreach (int crew in _mine)
        {
            if (!_world.TypeOf(crew).Repairs || _role[crew] == Post.Sweeper || _world.Order[crew] != OrderKind.None || IsBesideTaker(crew)) continue;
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

    // ---- Eyes and wings ----

    private readonly int LookCell;
    private readonly int LookWide, LookHigh;
    private readonly int[] _looked;                 // for each large square of the map: when it saw it last

    private int LookAt(int n) => (n / LookWide * LookCell + LookCell / 2) * Map.Width + n % LookWide * LookCell + LookCell / 2 is var cell && _world.Map.Has(cell) ? Turn(cell) : -1;

    /// <summary>What anti-air it knows of near a place, or on the way there.</summary>
    private int Flak(int from, int to)
    {
        int danger = 0;
        foreach ((int at, long reach, int cost) in _antiAir) if (Beside(at, from, to) < reach * reach) danger += cost;
        return danger;
    }

    /// <summary>The square of the distance from a place to the line between two others.</summary>
    private long Beside(int at, int from, int to)
    {
        long ax = Map.CentreX(from), ay = Map.CentreY(from), dx = Map.CentreX(to) - ax, dy = Map.CentreY(to) - ay, px = Map.CentreX(at) - ax, py = Map.CentreY(at) - ay;
        long all = dx * dx + dy * dy, part = all == 0 ? 0 : Math.Clamp((px * dx + py * dy) * 1000 / all, 0, 1000);
        (px, py) = (px - dx * part / 1000, py - dy * part / 1000);
        return px * px + py * py;
    }

    /// <summary>Scouts look where nobody has looked for the longest time, best where the enemy is, and never into known anti-air.</summary>
    private void SendScouts()
    {
        int tick = _world.Tick;
        for (int n = 0; n < _looked.Length; n++) if (LookAt(n) is var cell && (cell < 0 || View.Sees(cell))) _looked[n] = tick;
        int enemyHome = _world.Map.Plan.Starts.Length == 2 ? _world.Map.Mirror(Base) : _many && _rival >= 0 ? HomeOf(_rival) : EnemyHome(Base);
        bool hides = _presses && Hides(); // then he is not where he started
        foreach (int scout in _mine)
        {
            if (_world.TypeOf(scout).Role != Role.Scout || _role[scout] == Post.Sweeper) continue;
            int here = _world.CellOf(scout), best = -1;
            bool called = _lookAt >= 0 && !_mine.Any(o => _way[o] == _lookAt && _world.TypeOf(o).Role == Role.Scout); // somebody has to look there first
            if (!called && _world.Order[scout] != OrderKind.None && _way[scout] >= 0 && tick - _sentAt[scout] < 25 * Second && Flak(here, _way[scout]) == 0) continue;
            long most = long.MinValue;
            if (called || _way[scout] == _lookAt && _lookAt >= 0) (best, most) = (_lookAt, long.MaxValue);
            List<int> others = [.. _mine.Where(o => o != scout && _world.TypeOf(o).Role == Role.Scout && _way[o] >= 0).Select(o => _way[o])];
            for (int n = 0; n < _looked.Length; n++)
            {
                int cell = LookAt(n);
                if (cell < 0) continue;
                long age = Math.Min(tick - _looked[n], 180 * Second), near = Numbers.Sqrt(Far(here, cell)) / 1000, home = Numbers.Sqrt(Far(enemyHome, cell)) / 1000;
                long worth = age / Second * 4 - near * 2 - (hides ? 0 : home / 2);
                if (age < 20 * Second || worth <= most || others.Exists(o => Far(o, cell) < 60_000L * 60_000) || Flak(here, cell) > 0) continue;
                (most, best) = (worth, cell);
            }
            if (best < 0) best = Base;
            (_way[scout], _sentAt[scout]) = (best, tick);
            Give(OrderKind.Move, best, [scout]);
        }
    }

    /// <summary>Bombers go together for what is worth most and guarded least: what they can destroy, less what is likely to be shot down on the way.</summary>
    private void SendBombers()
    {
        CallBack();
        if (_match.Isle is { State: not IsleState.Sleeps }) return; // Builder.Isle.cs
        if (BombsForAlly || GuardsWithGifts) return;
        foreach (IGrouping<int, int> wing in _mine.Where(i => Strikes(_world.TypeOf(i))).GroupBy(i => _world.Type[i]).ToArray()) SendWing([.. wing]);
    }

    private void SendWing(int[] wing)
    {
        int[] ready = [.. wing.Where(i => _world.TypeOf(i) is var type && _world.Order[i] == OrderKind.None && _world.Ammo[i] == type.Ammo && _world.Health[i] > type.Health * 60)];
        if (ready.Length == 0 || ready.Length < Math.Min(wing.Length, 3) && _level >= BotLevel.Hard) return; // better players wait until all are back
        int from = _world.CellOf(ready[0]), best = -1;
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            int blow = _world.Types.Blow(_world.Type[ready[0]], type.Index);
            // A unit that nobody sees any more has driven on.
            if (blow == 0 || !type.IsBuilding && !View.CanSee(enemy)) continue;
            if (_many && _world.Player[enemy] != _rival && Far(at, Base) > 300_000L * 300_000 || IsTooRough(ready[0], at) || IsTooDark(ready[0], enemy, at)) continue;
            long harm = Math.Min(View.CanSee(enemy) ? _world.Health[enemy] : View.LastSeen(enemy).Health, (long)blow * LeftInAir(ready[0], at) / 100 * LeftInDark(ready[0], enemy, at) / 100 * ready.Length * _world.TypeOf(ready[0]).Ammo * 8 / 10);
            long worth = type.Cost * harm / (type.Health * 100L);
            if (View.CanSee(enemy) && harm >= _world.Health[enemy]) worth = worth * 3 / 2;  // it will be gone
            worth = WorthOfDock(enemy, worth);
            if (_presses && type.IsCore) worth *= 3; // what makes things comes before what stands around
            if (worth <= most) continue; // the guns on the way only make it less
            worth -= Flak(from, at) * 6L * Daring(_world.TypeOf(ready[0])) / 1000 / Math.Max(1, ready.Length);
            if (worth > most) (most, best) = (worth, enemy);
        }
        if (best >= 0 && most > 150) _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(best), [.. ready.Select(_world.IdOf)]));
    }

    /// <summary>What helps others without a weapon stays with the army, and at home when none is out.</summary>
    private void SendSupport()
    {
        int[] helpers = [.. _mine.Where(i => _world.TypeOf(i).Helps && _world.Kind[i] != Mover.Ship)]; // ships go with the fleet
        if (helpers.Length == 0) return;
        int goal = ArmyPlace();
        int[] far = [.. helpers.Where(i => Far(_world.CellOf(i), goal) > 25_000L * 25_000 && (_world.Order[i] == OrderKind.None || Far(_way[i] < 0 ? Base : _way[i], goal) > 25_000L * 25_000))];
        foreach (int i in far) _way[i] = goal;
        int[] fly = [.. far.Where(i => _world.Kind[i] == Mover.Air || _world.TypeOf(i).Jams > 0)], walk = [.. far.Except(fly)];
        if (fly.Length > 0) Give(OrderKind.Move, goal, fly);
        // Soldiers stop before they come into the reach of an enemy, and use what they can on the way.
        if (walk.Length > 0) Give(OrderKind.AttackMove, goal, walk, cautious: true);
    }

    private void Mend()
    {
        if (!_habits.Thrifty) return;
        int[] hurt = [.. _buildings.Where(i => !_world.Repairing[i] && _world.Health[i] < _world.TypeOf(i).Health * 70)];
        if (hurt.Length > 0 && Me.Money > 400) Give(OrderKind.Repair, 1, hurt);
    }

    // ---- The army ----

    private long Far(int a, int b) => Map.Between(a, b);

    /// <summary>The enemies it sees or remembers. They stay the same while it thinks.</summary>
    private List<(int Unit, int Cell)> Enemies() => _known;

    private readonly List<(int Unit, int Cell)> _known = [];
    private readonly List<(int Cell, int Danger)> _armed = [];              // those of them that can shoot
    private readonly List<(int Cell, long Reach, int Cost)> _antiAir = [];  // and those that hit what flies

    /// <summary>Notes once for a whole round of thinking what it knows: it asks about some thousand places.</summary>
    private void LookAround()
    {
        _known.Clear();
        _armed.Clear();
        _antiAir.Clear();
        _known.AddRange(Find());
        foreach ((int enemy, int at) in _known)
        {
            UnitType type = _world.TypeOf(enemy);
            NoticeUpgrades(enemy);
            if (type.Damage > 0) _armed.Add((at, type.IsBuilding ? 3 : Math.Max(1, type.Cost / OneStrong * (View.CanSee(enemy) && _world.IsInside(enemy) ? 2 : 1))));
            if (type.Prefers[(int)Armour.Air] != 0) _antiAir.Add((at, type.Guns.Max(g => g.Ceiling > 0 ? g.Range : 0) + 10_000L, type.Cost));
        }
        if (_match.Plans.Count > 0) _known.RemoveAll(e => IsCrossedOut(e.Cell)); // still a danger, but no goal
    }

    private IEnumerable<(int Unit, int Cell)> Find()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side) continue;
            if (View.CanSee(i)) yield return (i, MiddleOf(i, _world.X[i], _world.Y[i]));
            else if (View.Remembers(i) && View.LastSeen(i) is var last && (_world.TypeOf(i).IsBuilding || _world.Tick - last.Tick < 20 * Second)) yield return (i, MiddleOf(i, last.X, last.Y));
        }
    }

    private void SendRunners()
    {
        int runners = 0, wanted = _many && _match.Owner.Count(o => o == _side) < MostExtractors ? Runners + 1 : Runners;
        // Without a hovercraft anybody has to go who can.
        bool any = _many && !_mine.Any(i => _world.Type[i] == _skiff);
        foreach (int i in _mine) if (_role[i] == Post.Runner) runners++;
        foreach (int i in _mine)
        {
            if (runners >= (any ? 1 : wanted)) break;
            if (_world.Type[i] != _skiff && !(any && _world.TypeOf(i).Damage > 0 && _world.Kind[i] is (Mover.Land or Mover.Hover or Mover.Foot)) || _role[i] != Post.Army || Rests(i)) continue;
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
            if (_many && (IsForAlly(cell, _world.Map.Vents[v].Start) || _world.Type[runner] != _skiff && _world.Map.Region(_world.Kind[runner], cell) != _world.Map.Region(_world.Kind[runner], here))) continue;
            Consider(cell, Far(Base, cell) / 2);
        }
        if (best >= 0 && !TakesTheNearest) return best;
        for (int f = 0; f < (_habits.Thrifty && !Holds(Calm.Salvage) ? _match.Fields.Length : 0); f++)
        {
            int cell = _world.Map.Salvage[f];
            // What lies there it only knows when it looks. Under water there is nothing to get.
            if (!View.Knows(cell) || !IsNear(cell) || View.Sees(cell) && _match.Fields[f] == 0 || !_match.IsDry(cell, _world.Tick + 5 * Second) || Guarded(cell) || _many && IsForAlly(cell, -1)) continue;
            Consider(cell, 0);
        }
        // One of them is enough to look at the rest of the map.
        if (best >= 0 || _mine.Any(i => i != runner && _role[i] == Post.Runner && _way[i] >= 0 && !View.Knows(_way[i]))) return best;
        if (_way[runner] >= 0 && !View.Knows(_way[runner]) && _world.Order[runner] != OrderKind.None) return _way[runner];
        for (int y = LookCell / 2; y < _world.Map.High; y += LookCell)
            for (int x = LookCell / 2; x < _world.Map.Wide; x += LookCell)
            {
                int cell = Turn(y * Map.Width + x);
                if (!View.Knows(cell) && !KeepsAway(cell) && _world.Map.Region(Mover.Hover, cell) == _world.Map.Region(Mover.Hover, here) && Far(here, cell) * Whim(y * Map.Width + x) / 100 is var extra && Wins(cell, extra) && !Guarded(cell)) Consider(cell, extra);
            }
        return best;

        long Cost(int cell, long extra) => (Far(here, cell) + extra) * (cell == _way[runner] ? 4 : 10) / 10; // it does not turn round for something that is only a little nearer

        bool Wins(int cell, long extra) => Cost(cell, extra) < nearest;

        void Consider(int cell, long extra)
        {
            long far = Cost(cell, extra);
            if (cell != _way[runner] && taken.Contains(cell) || far >= nearest) return;
            nearest = far;
            best = cell;
        }
    }

    /// <summary>
    /// How little it cares to look at a piece of the map first, from 0 to 119 and other in every match. Without it the same
    /// computer explores the same land on the same way in every match, and the side whose way leads past salvage earlier
    /// leads in all of them.
    /// </summary>
    private int Whim(int place) => (int)(((ulong)(place + 1) * 0x9E3779B97F4A7C15UL ^ (ulong)(_taste + 1) * 0xC2B2AE3D27D4EB4FUL) * 0xD6E8FEB86659FD93UL >> 40) % 120;

    /// <summary>
    /// Its own half of the map. The other half is for the army. What lies in the middle belongs to both: on natural land it is
    /// never equally far, and with a sharp line only one side would ever go there. Far is a square, so this is 5% of the way.
    /// </summary>
    private bool IsNear(int cell) => Far(Base, cell) * 9 / 10 <= Far(EnemyHome(cell), cell);

    /// <summary>The nearest base of an enemy who is still there. Everybody knows who started where.</summary>
    private int EnemyHome(int from)
    {
        int best = -1;
        for (int p = 0; p < _match.Players.Length; p++)
            if (_match.Setup.Players[p].Side != _side && !_match.IsOut(_match.Setup.Players[p].Side) && _world.Map.Home(_world.StartOf(p), Mover.Land) is var home && (best < 0 || Far(from, home) < Far(from, best))) best = home;
        return best >= 0 ? best : _world.Map.Home(_world.Map.Plan.Starts.Length == 2 ? 1 - _start : _start, Mover.Land);
    }

    /// <summary>Whether it knows of enemies at a place that a lone hovercraft should not meet.</summary>
    private bool Guarded(int cell)
    {
        int danger = 0;
        foreach ((int at, int more) in _armed) if (Far(at, cell) < 60_000L * 60_000 && (danger += more) >= 2) return true;
        return false;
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
                long far = Far(at, MiddleOf(building, _world.X[building], _world.Y[building]));
                if (far < nearest) (nearest, intruder) = (far, at);
            }
        }
        if (intruder < 0) return;
        // Submarines are led by Prowl, and against ships by RepelShips: from here they were sent out again each time they had just been called home.
        int[] guards = [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && _world.TypeOf(i) is { Damage: > 0, Dives: 0 } && !_world.TypeOf(i).Jet && !_world.TypeOf(i).OnlySinks && _world.Aim[i] < 0 && _world.Tick - _sentAt[i] > 5 * Second && MayGo(i, intruder))];
        if (guards.Length == 0) return;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        Give(OrderKind.AttackMove, intruder, guards, cautious: true);
    }

    private bool MayGo(int unit, int cell) => _world.Kind[unit] == Mover.Hover || (_world.TypeOf(unit).Dives == 0 || CanSail(unit, cell)) && !_world.Map.IsClosed(Map.Shore(_world.Kind[unit]), cell, _world.Tick);

    /// <summary>
    /// Hovercraft do not mind the sea, so while the tanks have to stay at home they strike extractors that nobody guards.
    /// Without raids both sides would live for ever from vents far away from the fighting.
    /// </summary>
    private void Raid()
    {
        if (_character.Raid == 0 || Holds(Calm.Raids))
        {
            // Those who drew the enemy away from a landing come back to the army.
            foreach (int i in _mine) if (_role[i] == Post.Raider && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0) _role[i] = Post.Army;
            return;
        }
        if (_character.Packs > 1 || _character.Stays > 0) { RaidInPacks(); return; }
        int[] raiders = [.. _mine.Where(i => _role[i] == Post.Raider)];
        if (raiders.Length > 0)
        {
            int[] fit = [.. raiders.Where(i => _world.Health[i] > _world.TypeOf(i).Health * 40 && !IsTooRough(i, _way[i], away: true))];
            int goal = fit.Length >= 2 || _hunting && fit.Length > 0 ? Prey(_world.CellOf(fit[0])) : -1;
            foreach (int i in raiders)
            {
                if (goal >= 0 && fit.Contains(i)) continue;
                // It is over, or this one has had enough.
                _role[i] = Post.Army;
                _sentAt[i] = _world.Tick;
                Give(OrderKind.Move, _world.Map.Front(_start), [i]);
            }
            int[] free = goal < 0 ? [] : [.. fit.Where(i => _world.Aim[i] < 0 && (_world.Order[i] == OrderKind.None || _way[i] != goal))];
            foreach (int i in free) _way[i] = goal;
            if (free.Length > 0) Give(OrderKind.AttackMove, goal, free);
            return;
        }
        // At Ebb they go with the tanks. But trucks are out at Ebb more than ever.
        _hunting = _level >= BotLevel.Hard && TruckToHunt(Base) >= 0;
        if (!_hunting && !IsNightForRaids && _world.Map.Clock.Phase(_world.Tick) is TidePhase.Ebb) return;
        int[] ready = ReadyToRaid();
        if (Watches && Prey(Base) is >= 0 and var there) ready = [.. ready.Where(i => !IsTooRough(i, there))];
        if (_presses) ready = [.. ready.Take(MostRaiders)];
        // Behind somebody who freezes a road the tanks come along, so he need not wait for others who float.
        int[] behind = ready.FirstOrDefault(i => _world.TypeOf(i).Paves, -1) is >= 0 and var ahead ? FollowersOf(ahead) : [];
        if (ready.Length + behind.Length < (_hunting ? OnGold.Party : _character.Raid) || Prey(Base) is not (>= 0 and var first)) return;
        foreach (int i in ready) (_role[i], _way[i]) = (Post.Raider, first);
        Give(OrderKind.AttackMove, first, ready);
        if (behind.Length > 0) Follow(behind);
    }

    /// <summary>Those at home who do not mind the sea and have nothing to do.</summary>
    private int[] ReadyToRaid() => [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && !Stings(_world.TypeOf(i)) && (_world.Type[i] == _skiff || _world.Kind[i] == Mover.Hover && _world.TypeOf(i).Role == Role.Raider || _world.TypeOf(i) is { IsDrone: true, Damage: > 0 } or { Skates: true, Damage: > 0 } || _world.TypeOf(i).Damage > 0 && _world.Kind[i] == Mover.Foot && _world.Floats(i) || _world.TypeOf(i) is { Role: Role.Vehicle, Mover: Mover.Hover, Damage: > 0 }) && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70)];

    private bool _hunting;                          // the raiders are after trucks

    /// <summary>A gold truck, or the nearest vent with an enemy extractor that it knows of and that looks unguarded, or -1.</summary>
    private int Prey(int from)
    {
        int best = TruckToHunt(from);
        if (best >= 0) return best;
        foreach ((int enemy, int at) in Enemies())
            if ((_world.TypeOf(enemy).OnVent || _world.TypeOf(enemy).Role is Role.GoldRefinery or Role.OilRefinery) && !Guarded(at) && (!_many || _world.Player[enemy] == _rival || Far(from, at) < 500_000L * 500_000) && (best < 0 || Far(from, at) < Far(from, best))) best = at;
        return best;
    }

    private void Attack()
    {
        if (GuardsWithGifts) return;
        int tick = _world.Tick;
        // Those that are on their way go from one building to the next. Whoever is badly hurt goes home.
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker)];
        foreach (int i in away)
            // A crew that has learned something is worth more than a new one, so it goes home earlier.
            if (_world.Health[i] < _world.TypeOf(i).Health * (_character.Home + 6 * _world.Rank[i]) || _world.Order[i] == OrderKind.Retreat) _role[i] = Post.Army;
        CallHome(away);
        int[] free = [.. away.Where(i => _role[i] == Post.Attacker && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
        // They wait a moment for each other. One by one they would only be shot one by one.
        if (tick < _regroupAt) free = []; else _regroupAt = tick + 5 * Second;
        foreach (IGrouping<(bool Ships, int Wing), int> part in free.GroupBy(i => (_world.Kind[i] == Mover.Ship, _wing[i])))
        {
            // While most of the others still fight, they help them instead of going on alone.
            int[] fighting = [.. away.Where(i => _role[i] == Post.Attacker && _world.Kind[i] == Mover.Ship == part.Key.Ships && _wing[i] == part.Key.Wing && !free.Contains(i))];
            if (fighting.Length > 2 * part.Count())
            {
                int[] late = [.. part.Where(i => fighting.Min(f => _world.DistanceBetween(i, f)) > 25_000L * 25_000)];
                if (late.Length > 0) Give(OrderKind.AttackMove, _world.CellOf(fighting.MinBy(f => _world.DistanceBetween(late[0], f))), late, cautious: true);
                continue;
            }
            int goal = Target(_world.CellOf(part.First()), part.Key.Ships, Strength(part) >= StrongNow / 2);
            if (goal >= 0) Give(OrderKind.AttackMove, goal, part, cautious: true); else foreach (int i in part) _role[i] = Post.Army;
        }
        int[] hurt = [.. _mine.Where(i => _role[i] == Post.Army && !_world.TypeOf(i).Jet && _world.Order[i] == OrderKind.None && _world.Health[i] < _world.TypeOf(i).Health * 60 && !_match.IsAtFactory(i) && tick - _sentAt[i] > 15 * Second)];
        foreach (int i in hurt)
        {
            int factory = _buildings.FirstOrDefault(b => _world.TypeOf(i).MadeBy.Contains(_world.Type[b]), -1);
            if (factory < 0) continue;
            _sentAt[i] = tick;
            Give(OrderKind.Move, MiddleOf(factory, _world.X[factory], _world.Y[factory]), [i], cautious: true);
        }

        // When the sea stands still there is no better moment to wait for. But whoever sends every few units at once only loses them
        // one by one, so then it gathers and attacks in the rhythm of the normal tide.
        SeaClock clock = _world.Map.Clock.Still ? SeaClock.Normal : _world.Map.Clock;
        int tide = clock.TidesBefore(tick + Ahead);
        // Land units set off so that they reach the flats when the sea leaves them, ships when it has just covered them.
        TidePhase phase = clock.Phase(tick);
        bool land = phase == TidePhase.Ebb && clock.TicksToNextPhase(tick) > Slowed(65 * Second) || phase == TidePhase.Falling && clock.TicksToNextPhase(tick) < Ahead;
        bool sea = phase == TidePhase.Flood && clock.TicksToNextPhase(tick) > 60 * Second || RidesIn(phase, clock);
        land = IsMoment(phase, clock, land) && !IsEarly(tide) || FollowsFeint;
        if (phase == TidePhase.Rising && _strikes < tide)
        {
            // The Ebb is over and it did not dare. Waiting for ever wins nothing, so next time fewer will do.
            _strikes = tide;
            if (tide > 0) _army = Math.Max(_habits.Attack, _army * 85 / 100);
        }
        if (!land && !sea) return;
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && !Stings(_world.TypeOf(i)) && CrossesOver(_world.Kind[i]) && _world.TypeOf(i).Damage > 0 && !_world.TypeOf(i).Jet && !_world.TypeOf(i).OnlySinks && _world.Health[i] > _world.TypeOf(i).Health * 60 && (GoesBySea(i) && sea ? !IsOfFleet(i) : land && _world.Kind[i] != Mover.Ship))];
        // Those who are out there already count too: whoever comes after them does not come alone. And against an enemy
        // who is known to be weak fewer will do, so whoever is ahead does not let him recover.
        // A very large army goes in any case.
        int size = Strength(ready) + Strength(_mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] == Mover.Ship == sea)), needed = Math.Min(_army, Math.Max(Least, Feared() * 13 / 10 * Me.Bonus.Taken / 100) * _character.Army / 100);
        if (Spreads && !sea) needed = Math.Max(needed, Fist);
        if (DockToBreak(Base) >= 0) needed = needed * 6 / 10; // now or never
        needed = InCover(needed, EnemyHome(Base), ready);
        if (size < (sea ? Math.Min(6, needed) : needed) && (Spreads || Me.Supply < Math.Min(108, 324 / _match.Players.Length)) || ready.Length == 0) return;
        int target = Target(Base, sea, size >= StrongNow);
        if (target < 0 || !sea && (!IsFit(ready) || !HasLooked(target))) return;
        if (land && Feigns(ready, target)) return;
        if (size > MostSent)
        {
            int sent = 0;
            ready = [.. ready.TakeWhile(i => (sent += _world.TypeOf(i).Cost) <= MostSent * OneStrong)];
        }
        foreach (int i in ready) _role[i] = Post.Attacker;
        RejoinArmy(ready);
        Send(ready, target, land, !land);
        if (land) (_army, _strikes) = (Math.Min(Math.Min(26, _habits.Largest), _army * (300 + _character.Grows) / 300), tide);
        _attacks++;
    }

    /// <summary>Whether units of a kind ever get to the enemy. While the sea comes and goes all do; when it stands still some have to stay on their side, or need a bridge that has fallen.</summary>
    private bool CrossesOver(Mover mover)
    {
        Map map = _world.Map;
        if (!map.Clock.Still || mover is not (Mover.Land or Mover.Ship)) return true;
        for (int p = 0; p < _match.Players.Length; p++)
            if (_world.SideOf(p) != _side && map.Region(mover, map.Home(_start, mover)) == map.Region(mover, map.Home(_world.StartOf(p), mover))) return true;
        return false;
    }

    /// <summary>The nearest enemy building it knows of. When it has found none for a long time it goes to look at the far corner of the map.</summary>
    /// <param name="strong">A strong army goes for what decides the match: the buildings that make buildings and units.</param>
    private int Target(int from, bool ships, bool strong)
    {
        if (!ships && DockToBreak(from) is >= 0 and var dock) return dock;
        if (!ships && HeartOfHabit(from) is >= 0 and var heart) return heart;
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
            if (ships || _match.Owner[v] < 0 || _match.Owner[v] == _side || !View.Knows(cell) || Far(from, cell) >= nearest || !CanReach(cell, false)) continue;
            nearest = Far(from, cell);
            best = cell;
        }
        return best >= 0 || ships || _world.Tick < 6 * 60 * Second ? best : EnemyHome(from);
    }

    /// <summary>Whether ships, or tanks, can come near enough to a place to shoot at it. Tanks do not get onto an island.</summary>
    private bool CanReach(int cell, bool ships)
    {
        if (!_many) return Reaches(cell, ships);
        int key = cell * 2 + (ships ? 1 : 0);
        return _reached.TryGetValue(key, out bool known) ? known : _reached[key] = Reaches(cell, ships);
    }

    private bool Reaches(int cell, bool ships)
    {
        if (ships) return Far(cell, NearestWater(cell)) <= 60_000L * 60_000;
        Mover mover = CrossesOver(Mover.Land) ? Mover.Land : Mover.Hover; // without tanks those go who can swim or float
        int region = _world.Map.Region(mover, _world.Map.Front(_start));
        for (int n = 0; n < 500; n++)
        {
            (int x, int y) = Around(n);
            if (_turned) (x, y) = (-x, y * _world.Map.South(_start));
            (x, y) = (cell % Map.Width + 2 * x, cell / Map.Width + 2 * y);
            if (OnMap(x, y) && _world.Map.Region(mover, y * Map.Width + x) == region) return true;
        }
        return false;
    }

    /// <summary>The nearest place to a cell that ships reach at Flood.</summary>
    private int NearestWater(int cell)
    {
        if (!_many) return FindWater(cell);
        return _water.TryGetValue(cell, out int known) ? known : _water[cell] = FindWater(cell);
    }

    private int FindWater(int cell)
    {
        for (int n = 0; n < 1600; n++)
        {
            (int x, int y) = Around(n);
            if (_turned) (x, y) = (-x, y * _world.Map.South(_start));
            (x, y) = (cell % Map.Width + 2 * x, cell / Map.Width + 2 * y);
            if (OnMap(x, y) && _world.Map.EverOpen(Mover.Ship, y * Map.Width + x) && !_world.Map.IsBlocked(y * Map.Width + x)) return y * Map.Width + x;
        }
        return cell;
    }
}
