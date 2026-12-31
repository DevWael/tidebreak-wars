namespace TidebreakWars.Rules;

// The computer at sea. It asks the map what a fleet is worth: on the large ones the harbours are joined at every tide, and
// guns that reach far enough hit every base from the deep channel. A fleet sails to where its guns reach something dear and
// little shoots back, with those along who protect it. No type has a line of its own here: it goes by range, guns and traits.
// Submarines lie in wait instead (Builder.Sea.cs).
public sealed partial class Builder
{
    /// <summary>What the sea of this map is worth to it. Little: ships guard its harbour, and sail at Flood. Good: long guns reach an enemy at every tide. Great: usual ones do too.</summary>
    internal enum SeaWorth : byte { None, Little, Good, Great }

    private const int LongGuns = 105_000, UsualGuns = 74_000;       // mm
    private const int OutAtSea = 3 * Minute;                        // so long a fleet waits for more ships before it sails with what it has
    private SeaWorth? _sea;
    private int _sailAt, _waitsSince = -1, _seaTarget = -1;
    private readonly Dictionary<(int Cell, int Reach), int> _stations = []; // only looked up: from where guns of a reach hit a place

    /// <summary>For what lives at sea and is no submarine.</summary>
    private bool IsOfFleet(int i) => _world.Kind[i] == Mover.Ship && _world.TypeOf(i) is { Dives: 0, Seats: 0 };

    private static bool HitsGround(UnitType type) => type.Prefers[(int)Armour.Heavy] > 0;

    internal SeaWorth Sea
    {
        get
        {
            if (_sea is { } known) return known;
            SeaWorth best = SeaWorth.None;
            bool high = Map.Clock.Still && Map.Clock.Speed == SeaSpeed.HighWater, low = Map.Clock.Still && !high;
            for (int p = 0; p < _match.Players.Length; p++)
            {
                if (_match.Setup.Players[p].Side == _side) continue;
                Match.Shore shore = _match.ShoreOf(_start, _world.StartOf(p));
                int reach = high ? shore.AtFlood : shore.Always;
                SeaWorth worth = reach <= (high ? Lifted(UsualGuns) : UsualGuns) ? SeaWorth.Great : reach <= (high ? Lifted(LongGuns) : LongGuns) ? SeaWorth.Good : !low && shore.AtFlood <= Lifted(LongGuns) ? SeaWorth.Little : SeaWorth.None;
                if (worth > best) best = worth;
            }
            if (FightsAtSea && best < SeaWorth.Good) best = SeaWorth.Good;
            _sea = best;
            return best;
        }
    }

    /// <summary>How much of the army may be ships, in tenths of its price.</summary>
    private int FleetShare => Math.Min(8, (UsualShare * _character.Ships + 50) / 100);

    private int UsualShare => FightsAtSea ? Map.Clock.Still ? 6 : 4 : Sea switch
    {
        SeaWorth.Great => 3 + _taste % 2,
        SeaWorth.Good => 2 + _taste % 3,            // some commanders love the sea more than others
        _ => _presses ? 1 : 3,
    };

    /// <summary>The plan for the base, with the yard further in front where the sea is worth it.</summary>
    private void PlanYard()
    {
        // On a small coast ships reach a base only at high water. Every third commander builds for that one, or nobody would ever come.
        bool sails = Sea == SeaWorth.Little && _taste % 3 == 1 && Yardless?.Invoke(_match, _player) != true;
        if (_level == BotLevel.Easy || Sea < SeaWorth.Good && !sails) return;
        int yard = Array.IndexOf(_plan, _yard), tech = Array.IndexOf(_plan, _match.Own(_player, Role.Tech));
        int to = tech + (Sea == SeaWorth.Great || sails || _taste % 3 == 0 ? 1 : 3); // right after the tech building, or after one more power plant and an extractor
        if (yard <= to) return;
        for (int n = yard; n > to; n--) _plan[n] = _plan[n - 1];
        _plan[to] = _yard;
    }

    /// <summary>What speaks for a ship besides its guns against those of others, in percent: it hits bases from where nobody on land gets to it.</summary>
    private int AtSea(UnitType unit)
    {
        if (unit.Mover != Mover.Ship || Sea < SeaWorth.Good || !HitsGround(unit)) return 100;
        return unit.Range >= LongGuns ? 150 : unit.Range < 60_000 ? 60 : Sea == SeaWorth.Great ? 125 : 105; // a short gun hits nobody on land from there
    }

    /// <summary>How many ships it wants of a kind that protects the others or helps them, by how many there are to protect.</summary>
    private int EscortsWanted(UnitType unit, int flying)
    {
        if (_level == BotLevel.Easy) return 0;
        int fleet = _mine.Where(i => IsOfFleet(i) && _world.TypeOf(i).Damage > 0 && HitsGround(_world.TypeOf(i))).Sum(i => _world.TypeOf(i).Cost);
        if (fleet < 1500) return 0;
        return unit.Guards > 0 && flying < 1500 ? 0 : fleet > 8000 ? 2 : 1;
    }

    // ---- The fleet ----

    /// <summary>Ships gather in the harbour and sail together. Out there they go from one target to the next, and come home when they are hurt.</summary>
    private void Sail()
    {
        if (_level == BotLevel.Easy) return;
        int tick = _world.Tick;
        int[] fleet = [.. _mine.Where(i => IsOfFleet(i) && _role[i] != Post.Harbour)];
        if (fleet.Length == 0) { _waitsSince = -1; return; }
        foreach (int i in fleet)
        {
            // Badly hurt ones go home to the yard. A flat that falls dry is no place for a ship.
            bool hurt = _world.Health[i] < _world.TypeOf(i).Health * 40, late = IsLate(i);
            if (_role[i] != Post.Sailor || !hurt && !late) continue;
            (_role[i], _sentAt[i], _way[i]) = (Post.Army, tick, -1);
            // Where the harbour is far, the way home runs dry too: then it goes to the next deep water and sails on from there.
            if (late && !hurt && !Drifts && Far(_world.CellOf(i), Map.Harbour(_start)) > FarOut * FarOut) Give(OrderKind.Retreat, -1, [i]);
            else Give(OrderKind.Move, _world.Map.Harbour(_start), [i], cautious: true);
        }
        if (tick < _sailAt) return;
        _sailAt = tick + 4 * Second;
        int[] guns = [.. fleet.Where(i => HitsGround(_world.TypeOf(i)) && (_role[i] == Post.Sailor || _world.Health[i] > _world.TypeOf(i).Health * 60))], away = [.. guns.Where(i => _role[i] == Post.Sailor)], ready = [.. guns.Where(i => _role[i] == Post.Army && _world.Order[i] != OrderKind.Attack && _restsUntil[i] <= tick && (Drifts || !IsLate(i) && tick - _sentAt[i] > Settling))];
        if (guns.Length == 0) return;
        _comes = HighWaterWithin(90 * Second); // who is there a little early waits for it
        if (away.Length > 0) Steer(away);
        _comes = HighWaterWithin(LongestWait); // who sails now thinks of what he reaches then
        if (ready.Length > 0)
        {
            if (_waitsSince < 0) _waitsSince = tick;
            int size = Strength(ready), all = size + Strength(away);
            (int target, int danger) = Quarry(ready, size);
            if (target >= 0) danger = InCover(danger, target, ready);
            bool enough = !GuardsWithGifts && SailsAlone(size, danger) || IsVisit(ready.Length, size, danger) || size >= 4 && size * 10 >= danger * (_level >= BotLevel.Hard ? 13 : 11) || size >= 3 && tick - _waitsSince > OutAtSea && size * 10 >= danger * 8 || away.Length > 0 && size >= 2 && all * 10 >= danger * 13;
            if (target >= 0 && enough && !WaitsForHighWater(ready, target))
            {
                foreach (int i in ready) if (StationFor(i, target) >= 0) _role[i] = Post.Sailor;
                _waitsSince = -1;
                _attacks++;
                Lead(ready, target);
            }
            else if (!Drifts)
            {
                // Who was left alone far out does not lie there for ever.
                int[] lost = [.. ready.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && tick - _sentAt[i] > Minute && Far(_world.CellOf(i), Map.Harbour(_start)) > FarOut * FarOut)];
                foreach (int i in lost) _sentAt[i] = tick;
                if (lost.Length > 0) Give(OrderKind.Move, Map.Harbour(_start), lost, cautious: true);
            }
        }
        _comes = false;
        // Who protects stays with those that shoot, those out there first.
        int[] others = [.. fleet.Where(i => !HitsGround(_world.TypeOf(i)) && _world.Health[i] > _world.TypeOf(i).Health * 40 && (Drifts || !IsLate(i) && tick - _sentAt[i] > (_role[i] == Post.Sailor ? 0 : Settling)))];
        int[] led = away.Length > 0 ? away : guns;
        int middle = _world.CellOf(led.MinBy(i => led.Sum(o => Numbers.Sqrt(_world.DistanceBetween(i, o)) / 100L)));
        int[] behind = [.. others.Where(i => Far(_world.CellOf(i), middle) > 24_000L * 24_000 && (_world.Order[i] == OrderKind.None || Far(_way[i] < 0 ? _world.CellOf(i) : _way[i], middle) > 24_000L * 24_000))];
        foreach (int i in others) _role[i] = away.Length > 0 ? Post.Sailor : Post.Army;
        foreach (int i in behind) _way[i] = middle;
        if (behind.Length > 0) Give(OrderKind.Move, middle, behind, cautious: true);
    }

    /// <summary>Whether a ship has water where it is, also at a later moment.</summary>
    private bool Afloat(int i, int tick) => _match.Basins[_world.CellOf(i)] > 0 || !Map.IsClosed(Mover.Ship, _world.CellOf(i), tick);

    /// <summary>Those that are out there and do not fight go on to the next target.</summary>
    private void Steer(int[] away)
    {
        int[] idle = [.. away.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0)];
        if (idle.Length == 0) return;
        (int target, int danger) = Quarry(away, Strength(away));
        // Too few are left. They wait for the next at home.
        if (target < 0 || Strength(away) * 10 < danger * 7) { foreach (int i in idle) (_role[i], _way[i], _sentAt[i]) = (Post.Army, -1, _world.Tick); Give(OrderKind.Move, Map.Harbour(_start), idle, cautious: true); return; }
        // At their station they wait for a while for the light, or for a scout.
        int[] on = [.. idle.Where(i => _way[i] != StationFor(i, target) || _world.Tick - _sentAt[i] > 60 * Second)];
        if (on.Length > 0) Lead(on, target);
    }

    /// <summary>Each ship goes to the place from which its own guns reach the target.</summary>
    private void Lead(int[] ships, int target)
    {
        _seaTarget = target;
        foreach (IGrouping<int, int> group in ships.GroupBy(i => StationFor(i, target)))
        {
            if (group.Key < 0) continue;
            foreach (int i in group) (_way[i], _sentAt[i]) = (group.Key, _world.Tick);
            Give(OrderKind.AttackMove, group.Key, group, cautious: true);
        }
    }

    private const int Settling = 40 * Second;       // whoever was called back first gets to deep water
    private const long FarOut = 500_000;            // mm

    /// <summary>The sea leaves the place where a ship is within the next moments. One that has gone aground waits there for the water.</summary>
    private bool IsLate(int i) => _world.TypeOf(i).Settles == 0 && !Afloat(i, _world.Tick + 40 * Second);

    /// <summary>For the match tool only: a computer whose ships are sent back and forth while the sea falls, as before.</summary>
    internal static Func<Match, byte, bool>? Adrift;
    private bool Drifts => Adrift?.Invoke(_match, _player) == true;

    /// <summary>For the match tool only: a computer that builds no early yard on a small coast, as before.</summary>
    internal static Func<Match, byte, bool>? Yardless;

    /// <summary>For the match tool only: a computer that sails at any water, as before.</summary>
    internal static Func<Match, byte, bool>? Tideless;

    /// <summary>A fleet that would come a little before high water sets off later and comes with it: then its guns reach further. Nobody waits for it for long.</summary>
    private bool WaitsForHighWater(int[] ready, int target)
    {
        // Until the sea has come and gone once nobody waits: the first ships out there find each other early.
        if (!_comes || _world.Tick < Map.Clock.Cycle) return false;
        int slowest = ready.Min(i => _world.SpeedOf(i)), way = Numbers.Sqrt(Far(_world.CellOf(ready[0]), target)) * 4 / 3 / Math.Max(1, slowest); // ticks: the lanes are not straight
        int early = Map.Clock.TicksUntil(TidePhase.Flood, _world.Tick) - way;
        return early > 0;
    }

    private const int LongestWait = 4 * Minute;
    private bool _comes;                            // while it plans for the high water that is coming, and never between two ticks

    private bool HighWaterWithin(int ticks) => !Map.Clock.Still && !_world.IsHighWater && Tideless?.Invoke(_match, _player) != true && Map.Clock.TicksUntil(TidePhase.Flood, _world.Tick) < ticks;

    /// <summary>High water that lasts long enough to go somewhere for it. Then guns at sea reach further, and ships get over the flats.</summary>
    private bool SeaIsHigh => _comes || _world.IsHighWater && (Map.Clock.Still || Map.Clock.TicksToNextPhase(_world.Tick) > 75 * Second);

    private int Lifted(int range) => _world.AtHighWater(_player, range);

    /// <summary>How far the first gun of a ship will reach where it goes now.</summary>
    private int GunsNow(int ship) => SeaIsHigh ? _world.RangeAtHighWater(_player, _world.Type[ship]) : _world.RangeOf(_player, _world.Type[ship]);

    private int StationFor(int ship, int target)
    {
        int own = Station(target, GunsNow(ship));
        return own >= 0 ? own : Station(target, SeaIsHigh ? Lifted(LongGuns) : LongGuns); // it cannot hit the target, but it covers those that can
    }

    /// <summary>The target with the most to win for the danger there, and the strength of what can shoot at a ship there. Or -1.</summary>
    private (int Cell, int Danger) Quarry(int[] ships, int strength)
    {
        // The reach of the larger half of the guns.
        int[] far = [.. ships.OrderByDescending(GunsNow).ThenBy(i => i)];
        int half = 0, all = far.Sum(i => _world.TypeOf(i).Cost), reach = UsualGuns, from = _world.CellOf(ships[0]);
        foreach (int i in far) { half += _world.TypeOf(i).Cost; if (half * 2 >= all) { reach = GunsNow(i); break; } }
        (int Cell, int Danger) best = (-1, 0);
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            if (type.IsOfPlace || !type.IsBuilding && !(type.Armour == Armour.Hull && View.CanSee(enemy))) continue;
            if (_many && _world.Player[enemy] != _rival && Metres(from, at) > 350) continue;
            int station = Station(at, reach);
            if (station < 0) continue;
            long worth = type.Cost * (type.IsCore ? 3L : type.OnVent ? 3 : type.IsBuilding && type.Damage > 0 ? 1 : 2) * 1000 / (250 + Metres(from, station));
            if (worth <= most) continue;                // before the slower question
            int danger = DangerAtSea(station);
            worth = worth * 10 / (10 + 10 * danger / Math.Max(1, strength));
            if (at == _seaTarget) worth = worth * 3 / 2;
            if (worth > most) (most, best) = (worth, (at, danger));
        }
        return best;
    }

    /// <summary>The strength of the enemies it knows of that can shoot at a ship at a place.</summary>
    private int DangerAtSea(int cell)
    {
        long danger = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            long reach = 0;
            foreach (Weapon gun in type.Guns) if (gun.Prefers[(int)Armour.Hull] > 0) reach = Math.Max(reach, World.IsAfloat(type) && _world.IsHighWater ? Lifted(gun.Range) : gun.Range);
            if (reach > 0 && Far(at, cell) < (reach + 10_000) * (reach + 10_000)) danger += type.Cost;
        }
        return (int)(danger / OneStrong);
    }

    /// <summary>The place at sea from which guns of a reach hit something: as far away from it as they allow, in water that stays, or at Flood in any that ships get to. Or -1.</summary>
    private int Station(int target, int reach)
    {
        bool flood = SeaIsHigh;
        int key = (reach / 1000) * 2 + (flood ? 1 : 0);
        if (_stations.TryGetValue((target, key), out int known)) return known;
        int harbour = Map.Harbour(_start), basin = _match.Basins[harbour], region = Map.Region(Mover.Ship, harbour), cells = Math.Max(4, (reach - 8000) / Map.CellSize), best = -1, x = target % Map.Width, y = target / Map.Width;
        long most = long.MinValue;
        for (int dy = -cells; dy <= cells; dy += 3)
            for (int dx = -cells; dx <= cells; dx += 3)
            {
                int far = dx * dx + dy * dy, turned = _turned ? -1 : 1;
                if (far > cells * cells || !OnMap(x + dx * turned, y + dy * turned)) continue;
                int cell = (y + dy * turned) * Map.Width + x + dx * turned;
                bool always = basin > 0 && _match.Basins[cell] == basin && _match.IsRoomy(cell);
                if (!always && !(flood && Map.Region(Mover.Ship, cell) == region && !Map.IsClosed(Mover.Ship, cell, _comes ? _world.Tick + Map.Clock.TicksUntil(TidePhase.Flood, _world.Tick) : _world.Tick)) || !Map.CanPark(Mover.Ship, cell)) continue;
                long value = Numbers.Sqrt(far) * 4L - Numbers.Sqrt(Far(cell, harbour)) / Map.CellSize + (always ? 40 : 0);
                if (value > most) (most, best) = (value, cell);
            }
        return _stations[(target, key)] = best;
    }

    // ---- Against ships ----

    /// <summary>Whether an enemy ship shoots, or could shoot, at one of its buildings from where it is.</summary>
    private bool Shells(int enemy, int at, List<int> buildings)
    {
        UnitType type = _world.TypeOf(enemy);
        if (type is { Seats: > 0, Mover: Mover.Ship } && _world.SeatsTaken(enemy) > 0) return IsAtBuilding(at, mine: true); // a landing
        if (type.Mover != Mover.Ship || type.Damage == 0 || !HitsGround(type)) return false;
        long reach = (_world.IsHighWater && World.IsAfloat(type) ? Lifted(type.Range) : type.Range) + 6000L;
        foreach (int building in buildings) if (Far(at, _world.CellOf(building)) < reach * reach) return true;
        return false;
    }

    /// <summary>Enemy ships that lie off its base are answered by everybody who gets there: ships, submarines, hovercraft, and drones.</summary>
    private void RepelShips()
    {
        if (_level == BotLevel.Easy) return;
        int foe = -1, cost = 0;
        List<int> guarded = Guarded();
        foreach ((int enemy, int at) in Enemies())
            if (View.CanSee(enemy) && Shells(enemy, at, guarded)) { cost += _world.TypeOf(enemy).Cost; if (foe < 0 || _world.TypeOf(enemy).Range > _world.TypeOf(foe).Range) foe = enemy; }
        if (foe < 0) return;
        int there = _world.CellOf(foe), sent = 0;
        var guards = new List<int>();
        foreach (int i in _mine.OrderBy(i => Far(_world.CellOf(i), there)).ThenBy(i => i))
        {
            UnitType type = _world.TypeOf(i);
            if (sent > cost * 3 / 2) break;
            if (type.Damage == 0 || type.Jet || _role[i] is not (Post.Army or Post.Prowler) || _world.Aim[i] >= 0 || _world.Tick - _sentAt[i] < 6 * Second || _world.Health[i] < type.Health * 45) continue;
            if (_world.Types.GunFor(type.Index, _world.Type[foe]) == null || Far(_world.CellOf(i), there) > 300_000L * 300_000) continue;
            if (_world.Kind[i] is Mover.Land or Mover.Foot || _world.Kind[i] != Mover.Air && !MayGo(i, there)) continue;
            sent += type.Cost;
            guards.Add(i);
        }
        // A handful against a fleet only falls one by one.
        if (guards.Count == 0 || sent * 2 < cost) return;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(foe), [.. guards.Select(_world.IdOf)], Cautious: true));
    }

    /// <summary>A defence against ships once their ships are near, when it has none: what reaches furthest and hurts them most. Or -1.</summary>
    private int ShoreGun()
    {
        if (_level == BotLevel.Easy || !_match.Players[_player].Queue.All(j => _world.Types[j.Type].Tab != Tab.Defences)) return -1;
        long ships = 0;
        foreach ((int enemy, int at) in Enemies()) if (Shells(enemy, at, _buildings) || _world.TypeOf(enemy) is { Armour: Armour.Hull, IsBuilding: false } && Metres(at, Base) < 200) ships += _world.TypeOf(enemy).Cost;
        ships = Math.Max(ships, ShipsAhead);
        if (ships < 1000) return -1;
        int have = _buildings.Count(i => IsDefence(i) && AgainstHulls(_world.TypeOf(i)) >= 60), best = -1;
        if (have >= Math.Min(3, 1 + ships / 5000)) return -1;
        long most = 0;
        foreach (int type in _arsenal)
        {
            UnitType unit = _world.Types[type];
            int good = AgainstHulls(unit);
            if (good < 60 || _noPlace.Contains(type) || PlacesMany && !HasManyHands && HasNoPlace(type) || Me.PowerMade - Me.PowerUsed + Math.Min(0, unit.Power) < 0 || _match.WhyNot(_player, type) != Lack.None) continue;
            if (good > most) (most, best) = (good, type);
        }
        return best;
    }

    /// <summary>What a defence does to ships for its money, about 100 for a good one. What does not reach them from the shore does nothing.</summary>
    private int AgainstHulls(UnitType unit)
    {
        Weapon? gun = unit.Guns.Where(g => g.Prefers[(int)Armour.Hull] > 0).MaxBy(g => g.Range);
        if (gun == null || gun.Range < 62_000) return 0;
        UnitType? hull = _world.Types.All.FirstOrDefault(t => t.Role == Role.Vessel);
        if (hull == null) return 0;
        long each = _world.Types.Blow(unit.Index, hull.Index) / 100 * gun.HitChance / 100 * 1200 / gun.Reload; // hit points a minute
        return (int)(each * gun.Range / unit.Cost / 2000 * (unit.OnWater ? 5 : 3) / 3);
    }
}
