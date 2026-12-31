namespace TidebreakWars.Rules;

// Matches with more than two sides, or on a map with more than two start places: whom the computer fights, and how it
// goes there. It picks one player and stays with him for a while. What it counts of him is what its side has seen, and what
// everybody hears: who holds how many vents, and who is out. With two sides on a map for two none of this is asked.
public sealed partial class Builder
{
    private const int Minute = 60 * Second;
    private const int Nearby = 150_000;             // mm: who is this near to a base belongs to the fight there
    internal const int MostHurt = 300;              // what an attack on its own base counts for at most
    private const int Loyal = 4 * Minute;           // how long a choice counts for more than a new one
    private const int Unsure = 4 * Minute;          // a unit that nobody has seen for this long does not count any more

    private readonly bool _many;
    private readonly bool _pressing;                // it finishes what it begins: see Builder.Press.cs
    private bool _presses => _pressing || IsLast;
    private int _tideThen, _rival = -1, _measured, _chosenAt, _choose, _sent, _sentTo = -1;
    // For each player: how strong he is as far as it knows, what he does near its base and near those of its allies, how
    // many others press him, how often it has failed against him, and how much it likes to fight him without a reason.
    private readonly int[] _power = new int[World.MostPlayers], _hurts = new int[World.MostPlayers], _hurtsAllies = new int[World.MostPlayers];
    private readonly int[] _pressed = new int[World.MostPlayers], _failed = new int[World.MostPlayers], _fancy = new int[World.MostPlayers];
    private readonly Dictionary<int, int> _water = [], _freeSince = []; // only looked up: the nearest water to a cell, and since when a vent waits
    private readonly Dictionary<int, bool> _reached = [];               // only looked up: whether tanks, or ships, get near a cell

    public byte Player => _player;
    /// <summary>The player it fights now, or -1.</summary>
    public int Rival => _rival;

    private bool IsEnemy(int player) => _match.Setup.Players[player].Side != _side && !_match.Players[player].Out;
    private bool IsAlly(int player) => player != _player && _match.Setup.Players[player].Side == _side && !_match.Players[player].Out;
    /// <summary>Where a player lives: where he started, or at the base that it knows of when it has seen that he has none there any more.</summary>
    private int HomeOf(int player) => _seat[player] > 0 ? _seat[player] : Map.Home(_world.StartOf(player), Mover.Land);
    private readonly int[] _seat = new int[World.MostPlayers];

    /// <summary>Whoever has moved house, or has only his second base left, is looked for there.</summary>
    private void FindSeats()
    {
        for (int p = 0; p < _match.Players.Length; p++)
        {
            if (!IsEnemy(p)) continue;
            int first = Map.Home(_world.StartOf(p), Mover.Land), best = -1;
            foreach ((int unit, int at) in _known) if (_world.Player[unit] == p && IsBase(unit) && (best < 0 || Far(at, first) < Far(best, first))) best = at;
            _seat[p] = best >= 0 && Far(best, first) > 150_000L * 150_000 && _world.Tick - LookedAt(first) < 5 * Minute ? best : 0;
        }
    }
    private int Metres(int a, int b) => Numbers.Sqrt(Far(a, b)) / 1000;

    // ---- Whom to fight ----

    private void PickRival()
    {
        if (_rival >= 0 && !IsEnemy(_rival)) (_rival, _choose, _strikes) = (-1, 0, -1);
        if (_world.Tick < _choose) return;
        _choose = _world.Tick + 5 * Second;
        Compare();
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] != Mover.Ship)];
        if (_sentTo >= 0 && _world.Tick - _sent > Minute / 2 && Strength(away) < 3)
        {
            // What it sent out is gone or has come home. Somebody else may be easier.
            if (IsEnemy(_sentTo)) _failed[_sentTo] = Math.Min(4, _failed[_sentTo] + 1);
            _sentTo = -1;
        }
        int front = away.Length < 3 ? -1 : MiddleOf(away), best = -1, most = int.MinValue;
        int own = Strength(_mine) + 5;
        for (int p = 0; p < _match.Players.Length; p++)
        {
            if (!IsEnemy(p)) continue;
            int worth = Appeal(p, own, front);
            if (worth > most) (most, best) = (worth, p);
        }
        if (best == _rival) return;
        (_rival, _chosenAt) = (best, _world.Tick);
    }

    /// <summary>How much speaks for fighting a player now, in points. Two metres of way count for one.</summary>
    private int Appeal(int player, int own, int front)
    {
        int way = Metres(Base, HomeOf(player));
        if (front >= 0) way = Math.Min(way, Metres(front, HomeOf(player)) + 150);
        int points = _fancy[player] - way / 2;
        // The strong one costs more than he brings. Who is nearly finished shall not recover.
        points -= Costs(_power[player], own, Decides);
        if (_power[player] * 3 < own && _world.Tick > 8 * Minute) points += 40;
        // Whoever attacks it, or its friends, comes first.
        points += Math.Min(MostHurt, _hurts[player] * 20) + Math.Min(200, _hurtsAllies[player] * 10);
        // Not everybody at the same one: he would have no chance, and the others grow in peace.
        // Late it is the other way round: see Decides. A person never has them all against him for that reason.
        bool together = Decides && _match.Setup.Players[player].Computer != null;
        points += Company(_presses && _world.Tick > 10 * Minute && !together ? _pressed[player] - 1 : _pressed[player], _failed[player], together);
        if (_presses) points += Finishing(player, own) + Dying(player);
        for (int ally = 0; ally < _match.Players.Length; ally++) if (IsAlly(ally) && AimOf(ally) == player) { points += Joining(ally, player, own); break; }
        points += HarbourAppeal(player) + Mood(player);
        if (player == _rival) points += _world.Tick - _chosenAt < Loyal || Decides ? 250 : 100;
        return points;
    }

    /// <summary>What the strength of an enemy costs, in points. When the match has to be decided the weaker one counts for more.</summary>
    internal static int Costs(int power, int own, bool decides) => Math.Min(130, power * 60 / own) * (decides ? 2 : 1);

    /// <summary>What it counts, in points, that others attack an enemy already, and that it has failed against him.</summary>
    internal static int Company(int pressed, int failed, bool together) => together ? 100 * Math.Min(2, pressed) - 30 * failed : -150 * Math.Min(2, pressed) - 70 * failed;

    /// <summary>Whom an ally fights. Computers tell each other. A person shows it by where he sends his units.</summary>
    private int AimOf(int ally)
    {
        if (_match.Setup.Players[ally].Computer != null) return _match.RivalOf(ally);
        Span<int> toward = stackalloc int[World.MostPlayers];
        toward.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] || _world.Player[i] != ally || _world.TypeOf(i).Damage == 0 || _world.GoalOf(i) is not (>= 0 and var goal)) continue;
            for (int p = 0; p < _match.Players.Length; p++) if (IsEnemy(p) && Far(goal, HomeOf(p)) < (long)Nearby * Nearby) toward[p]++;
        }
        int best = 0;
        for (int p = 1; p < toward.Length; p++) if (toward[p] > toward[best]) best = p;
        return toward[best] >= 4 ? best : -1;
    }

    /// <summary>Brings up to date what it thinks of each player.</summary>
    private void Compare()
    {
        Span<long> seen = stackalloc long[World.MostPlayers], near = stackalloc long[World.MostPlayers], beside = stackalloc long[World.MostPlayers];
        Span<int> crowd = stackalloc int[World.MostPlayers]; // for each player: the sides whose units were seen at his base, one bit each
        seen.Clear(); near.Clear(); beside.Clear(); crowd.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0 } type) continue;
            (int x, int y, _, int tick) = View.LastSeen(i);
            int age = _world.Tick - tick, player = _world.Player[i], at = Map.CellAt(x, y);
            if (!type.Jet && type.Mover != Mover.Ship && !type.IsOfPlace) seen[player] += Faded(type, age, View.Remembers(i));
            if (type.IsBuilding || age > Minute) continue;
            if (age < 8 * Second) { if (IsAtBuilding(at, mine: true)) near[player] += type.Cost; else if (IsAtBuilding(at, mine: false)) beside[player] += type.Cost; }
            for (int p = 0; p < _match.Players.Length; p++) if (IsEnemy(p) && _world.SideOf(p) != _world.Team[i] && Far(at, HomeOf(p)) < (long)Nearby * Nearby) crowd[p] |= 1 << _world.Team[i];
        }
        int tide = Map.Clock.TidesBefore(_world.Tick);
        bool again = tide > _tideThen;
        _tideThen = tide;
        for (int p = 0; p < _match.Players.Length; p++)
        {
            if (!IsEnemy(p)) continue;
            // Everybody hears who holds which vent, and vents make armies. So it has an idea of somebody whom it has never seen.
            int side = _world.SideOf(p), vents = _match.Owner.Count(o => o == side) / Math.Max(1, _match.Setup.Players.Where((s, n) => s.Side == side && !_match.Players[n].Out).Count());
            int late = Math.Max(0, _world.Tick / Minute - 15); // who lives long has a large army
            int guess = Math.Min(30 + 3 * Math.Min(20, late), 3 + vents * (Math.Min(4, 1 + _world.Tick / (3 * Minute)) + Math.Min(5, late / 5)));
            // Whoever has just looked at his base knows better.
            if (_presses && _world.Tick - LookedAt(HomeOf(p)) < 90 * Second) guess /= 2;
            if (IsLast) guess = 0; // it has looked, and there is no army behind the hill
            _power[p] = Math.Max((int)(seen[p] / OneStrong), guess * 2 / 3);
            _hurts[p] = _hurts[p] * 9 / 10 + (int)(near[p] / OneStrong);
            _hurtsAllies[p] = _hurtsAllies[p] * 9 / 10 + (int)(beside[p] / OneStrong);
            _pressed[p] = System.Numerics.BitOperations.PopCount((uint)crowd[p]);
            if (_failed[p] > 0 && again) _failed[p]--; // with every tide it is ready to try again
        }
    }

    /// <summary>What a unit that was seen some time ago still counts for. It may have fallen where nobody saw it.</summary>
    private static long Faded(UnitType type, int age, bool remembers) => type.IsBuilding ? remembers || age == 0 ? type.Cost : 0 : age >= Unsure ? 0 : type.Cost * (long)Math.Min(100, 100 - (age - Minute) / (Second * 9 / 4)) / 100;

    /// <summary>Whether a place is at a building of its own, or of an ally.</summary>
    private bool IsAtBuilding(int cell, bool mine)
    {
        foreach (int i in mine ? _buildings : _theirs) if (Far(cell, _world.CellOf(i)) < 80_000L * 80_000) return true;
        return false;
    }

    private readonly List<int> _theirs = [];        // the buildings of its allies

    private int MiddleOf(int[] units) => Map.CellAt((int)units.Average(i => (long)_world.X[i]), (int)units.Average(i => (long)_world.Y[i]));

    /// <summary>The strength it has to expect where it goes: that of its rival, and of others who were seen near him.</summary>
    private int FearedThere()
    {
        long others = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || _world.Player[i] == _rival || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0, Jet: false, IsBuilding: false } type || type.Mover == Mover.Ship) continue;
            (int x, int y, _, int tick) = View.LastSeen(i);
            if (_world.Tick - tick < Minute && Far(Map.CellAt(x, y), HomeOf(_rival)) < (long)Nearby * Nearby) others += type.Cost;
        }
        return _power[_rival] + (int)(others / OneStrong) / 2; // they fight each other too
    }

    /// <summary>What stays at home while the others are away: enough for those who were seen near it.</summary>
    private int NeededAtHome()
    {
        long near = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0, Jet: false, IsBuilding: false } type || type.Mover == Mover.Ship) continue;
            (int x, int y, _, int tick) = View.LastSeen(i);
            if (_world.Tick - tick < 20 * Second && Far(Map.CellAt(x, y), Base) < 200_000L * 200_000) near += type.Cost;
        }
        return (int)(near / OneStrong);
    }

    // ---- The way there ----

    private const int FlatsOpen = Tide.FallingAt + 25 * Second, FlatsClose = Tide.RisingAt + 40 * Second; // from when on tanks can set off, and until when they have to be across

    /// <summary>Ticks until tanks have to be off the flats, or 0 when they cannot go there now. A sea that stands still keeps them open, or closed, for ever.</summary>
    private int TimeToCross()
    {
        SeaClock clock = Map.Clock;
        if (clock.Still) return clock.Speed == SeaSpeed.LowWater ? 60 * Minute : 0;
        int t = clock.At(_world.Tick);
        return (t < FlatsClose ? FlatsClose - t : t >= FlatsOpen ? Tide.Cycle - t + FlatsClose : 0) is > 0 and var left ? left * clock.Slower + clock.HoldLeft(_world.Tick) : 0;
    }

    /// <summary>Ticks that the slowest of some units needs for a way. The real one is a quarter longer than the straight line.</summary>
    private int TimeFor(int from, int to, IEnumerable<int> units)
    {
        int slowest = int.MaxValue;
        foreach (int i in units) slowest = Math.Min(slowest, Math.Max(1, _world.SpeedOf(i)));
        return slowest == int.MaxValue ? 0 : Slowed(Numbers.Sqrt(Far(from, to)) / slowest * 5 / 4);
    }

    /// <summary>Whether tanks get from one place to another before the sea comes: over the flats in time, or on the same dry ground.</summary>
    private bool CanCross(int from, int to, IEnumerable<int> units) => _presses && HasRoad(from, to) ||
        Map.Clock.Still && (Map.Clock.Speed == SeaSpeed.LowWater || units.All(i => _world.Kind[i] != Mover.Land || Map.Region(Mover.Land, from) == Map.Region(Mover.Land, to))) ||
        TimeToCross() > TimeFor(from, to, units) + 10 * Second || Far(from, to) < 130_000L * 130_000 && Map.NeverCloses(Mover.Land, from) && Map.NeverCloses(Mover.Land, to);

    /// <summary>Dry ground on the way to a place that is too far for one Ebb, or -1. There an army waits for the next.</summary>
    private int Camp(int from, int to, IEnumerable<int> units)
    {
        int best = -1, region = Map.Region(Mover.Land, from);
        long nearest = Far(from, to);
        foreach (int cell in _match.Camps)
        {
            long far = Far(cell, to);
            if (far >= nearest || far < 200_000L * 200_000 || Map.Region(Mover.Land, cell) != region || !Map.IsSafe(_side, Mover.Land, cell) || !CanCross(from, cell, units) || Guarded(cell)) continue;
            (nearest, best) = (far, cell);
        }
        // Less than a good piece of the way is not worth it.
        return best >= 0 && Metres(from, to) - Metres(best, to) > 150 ? best : -1;
    }

    // ---- The attack ----

    /// <summary>Like Attack, but against one of many: it goes for his buildings, and waits on dry ground when he is far away.</summary>
    private void Campaign()
    {
        int tick = _world.Tick;
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker)];
        foreach (int i in away)
            if (_world.Health[i] < _world.TypeOf(i).Health * (_character.Home + 6 * _world.Rank[i]) && !(_presses && IsWinning(i, away))) _role[i] = Post.Army;
        CallHome(away);
        int[] free = [.. away.Where(i => _role[i] == Post.Attacker && _world.Order[i] is OrderKind.None && _world.Aim[i] < 0)];
        if (tick < _regroupAt) free = []; else _regroupAt = tick + 5 * Second;
        foreach (IGrouping<(bool Ships, int Wing), int> part in free.GroupBy(i => (_world.Kind[i] == Mover.Ship, _wing[i]))) SendOn([.. part], part.Key.Ships, part.Key.Wing);
        MendHurt();
        if (_rival < 0 || GuardsWithGifts) return;
        if (_presses) Storm(away);

        // A sea that stands still gives no sign to go. Then the usual tide is the rhythm, and land and sea still take turns.
        bool still = Map.Clock.Still;
        SeaClock clock = still ? SeaClock.Normal : Map.Clock;
        TidePhase phase = clock.Phase(tick);
        bool sea = phase == TidePhase.Flood && clock.TicksToNextPhase(tick) > 60 * Second || RidesIn(phase, clock), land = !sea && (still || TimeToCross() > 45 * Second) || _presses && OpensByRoad();
        if (_presses && sea && land) sea = tick / _habits.Reaction % 2 == 0; // both can go: they take turns
        if (sea) land = false;
        int tide = clock.TidesBefore(tick + (Tide.Cycle - FlatsOpen) * clock.Slower); // the one whose Ebb the tanks can use now
        land = land && IsMoment(phase, clock, land) && !IsEarly(tide) || !sea && FollowsFeint;
        if (phase == TidePhase.Rising && _strikes < tide)
        {
            _strikes = tide;
            _waited++;
            if (tide > 0) _army = Math.Max(_habits.Attack * 2 / 3, _army * 80 / 100);
        }
        if (!land && !sea || IsTooEarly(sea)) return;
        int goal = Goal(Base, sea, false);
        if (goal < 0) return;
        // Slow ones stay at home when it is far: they would come one by one, or not at all.
        int far = Metres(Base, goal);
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && CrossesOver(_world.Kind[i]) && !_world.TypeOf(i).OnlySinks && _world.TypeOf(i).Damage > 0 && !_world.TypeOf(i).Jet && _world.Health[i] > _world.TypeOf(i).Health * 60 && (GoesBySea(i) && sea ? !IsOfFleet(i) : land && _world.Kind[i] != Mover.Ship && (far < (_presses ? 800 : 450) || _world.SpeedOf(i) > 250)) && Far(_world.CellOf(i), Base) < 300_000L * 300_000)];
        int keep = land ? NeededAtHome() * OneStrong : 0;
        if (keep > 0) ready = [.. ready.OrderByDescending(_world.SpeedOf).ThenBy(i => _world.Born[i]).ThenBy(i => i).SkipWhile(i => (keep -= _world.TypeOf(i).Cost) > 0)];
        if (ready.Length == 0) return;
        int size = Strength(ready) + Strength(_mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] == Mover.Ship == sea)), needed = Math.Max(Least, FearedThere() * 12 / 10 * Me.Bonus.Taken / 100) * _character.Army / 100, expects = needed;
        int goes = _presses ? Dares(needed, sea) : Math.Min(_army, needed);
        int usual = goes;
        if (BreaksIn && !sea) goes = ToBreak(FearedThere(), OnLand(), usual); // more than usual: then it waits for all of them, however large its army is
        needed = First(InCover(goes, goal, ready));
        if (_presses ? !IsArmy(Strength(ready), size, needed, sea) : size < (sea ? First(Math.Min(6, needed)) : needed) && (goes > usual || Me.Supply < Math.Min(108, 324 / _match.Players.Length))) { if (land) AskForArmy(goal, ready, expects); return; }
        int target = Goal(Base, sea, size >= StrongNow || _presses && IsStronger(size));
        if (target < 0 || land && (!IsFit(ready) || !HasLooked(target))) return;
        if (land && Feigns(ready, target)) return;
        if (land) AskForArmy(target, ready, expects, goes: true);
        int camp = _presses && land && _match.Players.Count(p => !p.Out) <= LastFew ? Assembly(target, ready) : -1;
        bool stops = land && !CanCross(Base, target, ready); // on the way, where it is dry
        if (camp >= 0) target = camp;
        else if (stops) target = Camp(Base, target, ready);
        if (target < 0) return;
        int most = Math.Max(MostSent * 3 / 2, goes > usual ? goes : 0) * OneStrong, sent = 0;
        ready = [.. ready.TakeWhile(i => (sent += _world.TypeOf(i).Cost) <= most)];
        foreach (int i in ready) (_role[i], _gathers[i]) = (Post.Attacker, camp >= 0);
        RejoinArmy(ready);
        int[] rest = _presses && land ? Float(ready) : ready;
        if (rest.Length > 0) Send(rest, target, land && !stops && camp < 0, !land);
        if (land) (_army, _strikes, _sent, _sentTo) = (Math.Min(Math.Min(30, _habits.Largest), _army * (400 + _character.Grows) / 400), tide, tick, _rival);
        if (land) _waited = 0;
        _attacks++;
    }

    /// <summary>Those who are out there and have nothing to do go on to the next place, or wait where it is dry.</summary>
    private void SendOn(int[] part, bool ships, int wing)
    {
        if (_presses && !ships) part = Gather(part);
        if (part.Length == 0) return;
        int[] fighting = [.. _mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] == Mover.Ship == ships && _wing[i] == wing && !_gathers[i] && !part.Contains(i))];
        if (fighting.Length > 2 * part.Length)
        {
            int[] late = [.. part.Where(i => fighting.Min(f => _world.DistanceBetween(i, f)) > 25_000L * 25_000)];
            if (late.Length == 0) return;
            int others = _world.CellOf(fighting.MinBy(f => _world.DistanceBetween(late[0], f)));
            if (ships || CanCross(_world.CellOf(late[0]), others, late)) Give(OrderKind.AttackMove, others, late, cautious: true);
            return;
        }
        // Those who stand together go together.
        while (part.Length > 0)
        {
            int first = part[0], here = _world.CellOf(first);
            int[] group = [.. part.Where(i => _world.DistanceBetween(i, first) < 90_000L * 90_000)];
            part = [.. part.Except(group)];
            if (_presses && !ships && Regroups(group)) continue;
            if (_presses && !ships && wing == 0 && Main(group) is >= 0 and var main && CanCross(here, main, group)) { Give(OrderKind.AttackMove, main, group, cautious: true); continue; }
            if (_presses && !ships) group = Float(group);
            if (group.Length == 0) continue;
            int goal = _rival < 0 ? -1 : Goal(here, ships, Strength(group) >= StrongNow / 2 || _presses && IsStronger(Strength(group)));
            if (goal >= 0 && !ships && !CanCross(here, goal, group))
            {
                goal = TimeToCross() > 0 ? Camp(here, goal, group) : -1;
                if (goal < 0 && (Map.IsSafe(_side, Mover.Land, here) || Map.NeverCloses(Mover.Land, here))) continue; // here it is dry
            }
            if (goal >= 0) Give(OrderKind.AttackMove, goal, group, cautious: true);
            else foreach (int i in group) _role[i] = Post.Army;
        }
    }

    /// <summary>Whoever is hurt goes to a factory, and whoever was left somewhere goes home.</summary>
    private void MendHurt()
    {
        int tick = _world.Tick;
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Army || _world.TypeOf(i).Jet || _world.Order[i] != OrderKind.None || tick - _sentAt[i] < 15 * Second) continue;
            bool hurt = _world.Health[i] < _world.TypeOf(i).Health * 60 && !_match.IsAtFactory(i);
            int factory = hurt ? _buildings.FirstOrDefault(b => _world.TypeOf(i).MadeBy.Contains(_world.Type[b]), -1) : -1, here = _world.CellOf(i);
            bool astray = factory < 0 && Far(here, Base) > 260_000L * 260_000 && _world.TypeOf(i).Damage > 0 && _world.Aim[i] < 0;
            int goal = factory >= 0 ? MiddleOf(factory, _world.X[factory], _world.Y[factory]) : astray ? Map.Front(_start) : -1;
            if (goal < 0 || astray && _world.Kind[i] == Mover.Ship) continue;
            _sentAt[i] = tick;
            if (_world.Kind[i] == Mover.Land && !CanCross(here, goal, [i])) continue;
            Give(OrderKind.Move, goal, [i], cautious: true);
        }
    }

    /// <summary>The place to attack: what is nearest of the rival, or what makes his buildings and units when the army is strong. When it knows nothing of him it goes and looks.</summary>
    private int Goal(int from, bool ships, bool strong)
    {
        if (!ships && DockToBreak(from) is >= 0 and var dock && _world.Player[_known.First(k => k.Cell == dock).Unit] == _rival) return dock;
        if (!ships && _rival == _aboutThen && HeartOfHabit(from) is >= 0 and var heart) return heart;
        int best = -1, side = _world.SideOf(_rival);
        long nearest = long.MaxValue;
        // A strong army that knows nothing of what keeps him alive goes to where he lives and finds it. Else it takes one lonely vent after the other, and he builds in peace.
        if (strong && !ships && _presses && _world.Tick > Late && KnownCores(_rival) == 0 && HomeOf(_rival) is var seat && _world.Tick - LookedAt(seat) > Minute && Far(from, seat) > 60_000L * 60_000) return seat;
        for (int round = strong ? 0 : 1; round < 2 && best < 0; round++)
            foreach ((int enemy, int at) in Enemies())
            {
                if (_world.Player[enemy] != _rival || _world.TypeOf(enemy) is not { IsBuilding: true, IsOfPlace: false } type) continue;
                if (round == 0 ? !type.IsCore : type.Damage > 0 && !strong) continue;
                long far = Far(from, at);
                if (far >= nearest || !CanReach(at, ships)) continue;
                nearest = far;
                best = ships ? NearestWater(at) : at;
            }
        if (ships) return best;
        for (int v = 0; v < Map.Vents.Length && (!strong || best < 0); v++)
        {
            int cell = Map.Vents[v].Cell;
            if (_match.Owner[v] != side || !View.Knows(cell) || Far(from, cell) >= nearest || !CanReach(cell, false)) continue;
            nearest = Far(from, cell);
            best = cell;
        }
        if (best >= 0) return best;
        // Everybody knows where he started. When nothing is left there it looks around that place, further and further out.
        int home = HomeOf(_rival);
        if (_world.Tick - LookedAt(home) > 3 * Minute) return home;
        for (int n = 0; n < _looked.Length; n++)
        {
            if (_world.Tick - _looked[n] < 3 * Minute || LookAt(n) is not (>= 0 and var cell) || Far(home, cell) >= nearest || Map.Region(Mover.Land, cell) != Map.Region(Mover.Land, home)) continue;
            nearest = Far(home, cell);
            best = cell;
        }
        return best >= 0 ? best : home;
    }

    /// <summary>When it last looked at a place.</summary>
    private int LookedAt(int cell)
    {
        cell = Turn(cell);
        return _looked[Math.Min(LookHigh - 1, cell / Map.Width / LookCell) * LookWide + Math.Min(LookWide - 1, cell % Map.Width / LookCell)];
    }

    // ---- Defence ----

    /// <summary>Guards go for the nearest intruder at its own base. When there is none, they help an ally who is near enough.</summary>
    private void DefendAll()
    {
        int intruder = -1, own = -1;
        long nearest = long.MaxValue;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.TypeOf(enemy).IsBuilding || !View.CanSee(enemy)) continue;
            foreach (int building in _buildings) if (Far(at, _world.CellOf(building)) < 75_000L * 75_000 && Far(at, Base) is var far && far < nearest) (nearest, intruder) = (far, at);
            if (_trucks.Count > 0 && _world.TypeOf(enemy).Damage > 0 && Far(at, Base) is var there && there < nearest && IsAtTruck(at)) (nearest, intruder) = (there, at);
        }
        own = intruder;
        if (intruder < 0)
            foreach ((int enemy, int at) in Enemies())
            {
                if (_world.TypeOf(enemy) is not { IsBuilding: false, Damage: > 0 } || !View.CanSee(enemy) || Far(at, Base) is var far && (far >= nearest || far > 900_000L * 900_000)) continue;
                if (IsAtBuilding(at, mine: false)) (nearest, intruder) = (far, at);
            }
        if (intruder < 0) return;
        int danger = 0, sent = 0;
        foreach ((int enemy, int at) in Enemies()) if (View.CanSee(enemy) && Far(at, intruder) < 110_000L * 110_000 && _world.TypeOf(enemy).Damage > 0) danger += _world.TypeOf(enemy).Cost;
        bool heart = own >= 0 && danger > 4 * OneStrong && _buildings.Any(b => _world.TypeOf(b).IsCore && Far(_world.CellOf(b), intruder) < 110_000L * 110_000);
        var guards = new List<int>();
        foreach (int i in _mine.OrderBy(i => Far(_world.CellOf(i), intruder)).ThenBy(i => i))
        {
            UnitType type = _world.TypeOf(i);
            int here = _world.CellOf(i);
            if (type.Damage == 0 || type.Jet || type.OnlySinks || Rests(i) || _world.Aim[i] >= 0 || _world.Tick - _sentAt[i] < 5 * Second || _world.Health[i] < type.Health * 40) continue;
            // An army that is away and does not fight comes back when the heart of the base is in danger.
            if (_role[i] != Post.Army && !(heart && (_role[i] is Post.Attacker or Post.Taker or Post.Harbour) && sent < danger * 3 / 2)) continue;
            if (!MayGo(i, intruder) || _world.Kind[i] == Mover.Land && !CanCross(here, intruder, [i])) continue;
            if (own < 0 && (sent > danger * 3 / 2 || _world.Kind[i] == Mover.Foot && Far(here, intruder) > 300_000L * 300_000)) continue;
            if (own >= 0 && Far(here, intruder) > 900_000L * 900_000) continue;
            sent += type.Cost;
            guards.Add(i);
        }
        if (guards.Count == 0) return;
        foreach (int i in guards) (_role[i], _sentAt[i]) = (Post.Army, _world.Tick);
        Give(OrderKind.AttackMove, intruder, guards, cautious: true);
    }

    // ---- Vents and money ----

    /// <summary>Whether a vent, or salvage, is for an ally: his own, or nearer to him than to it.</summary>
    private bool IsForAlly(int cell, int start)
    {
        for (int p = 0; p < _match.Players.Length; p++)
            if (IsAlly(p) && (start >= 0 ? start == _world.StartOf(p) : start != _start && Far(HomeOf(p), cell) < Far(HomeOf(_player), cell))) return true;
        return false;
    }

    /// <summary>What it may build on: its own vents, neutral ones, those of players who are out, and one that an ally has left alone for long.</summary>
    private bool MayPump(int vent)
    {
        if (_match.Owner[vent] != _side || _match.Extractors[vent] >= 0) { _freeSince.Remove(vent); return false; }
        if (!_freeSince.TryGetValue(vent, out int since)) _freeSince[vent] = since = _world.Tick;
        return !IsForAlly(Map.Vents[vent].Cell, Map.Vents[vent].Start) || Map.Vents[vent].Start < 0 && _world.Tick - since > 3 * Minute;
    }

    /// <summary>How many extractors it wants on a large map: as many as it can hold.</summary>
    private int MostExtractors => _level switch { BotLevel.Easy => 3, BotLevel.Medium => 7, BotLevel.Hard => 9, _ => 11 } + MoreExtractors;

    /// <summary>An extractor pays for itself in two minutes, so a free vent comes before everything else.</summary>
    private bool WantsExtractor()
    {
        if (Count(_extractor) >= MostExtractors || _match.WhyNot(_player, _extractor) == Lack.Forbidden) return false;
        int free = 0;
        for (int v = 0; v < Map.Vents.Length; v++) if (MayPump(v) && !Guarded(Map.Vents[v].Cell)) free++;
        return free > Me.Queue.Count(j => j.Type == _extractor);
    }

    /// <summary>It earns next to nothing: whatever it has goes into vents first.</summary>
    private bool Ruined => _world.Tick > 3 * Minute && Count(_extractor) == 0 && !EarnsWithoutVent;

    /// <summary>Without income and money it sells what it can do without, and begins again.</summary>
    private void Recover()
    {
        if (!Ruined || Me.Money > _world.Types[_extractor].Cost * 2 / 3 || Me.Income > 600 || _level == BotLevel.Easy || !WantsExtractor()) return; // without a free vent it would sell for nothing
        foreach (Role role in (ReadOnlySpan<Role>)[Role.Airfield, Role.Yard, Role.AntiAir, Role.Tech])
            foreach (int i in _buildings)
            {
                if (_world.TypeOf(i).Role != role) continue;
                Give(OrderKind.Sell, -1, [i]);
                return;
            }
    }
}
