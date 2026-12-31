namespace TidebreakWars.Rules;

// Which defence it builds, and where. It asks what a type is good for against what it expects of the enemy: everything comes
// from the tables (guns, effects, traits), so a new row in units.csv is built without a line of code here. Easy chooses
// half by chance, and the better the level, the closer it looks.
public sealed partial class Builder
{
    private readonly int[] _arsenal;                // all defences that it may ever build, weapons of mass destruction left out
    private readonly HashSet<int> _noPlace = [];    // those for which it found no ground
    private int _guns;                              // defences that shoot, counted when it compares
    private int _defended;                          // how many it has chosen: each choice has a little luck of its own
    private const int LongShot = 120_000;           // mm: what reaches this far stands behind the others
    private const int PerPower = 14;                // brine-fire that one unit of power costs

    private bool IsDefence(int i) => IsDefence(_world.TypeOf(i));
    private static bool IsDefence(UnitType type) => type is { Tab: Tab.Defences, Role: Role.Turret or Role.AntiAir or Role.Defence };
    private static bool HitsJets(UnitType type) => type.Prefers[(int)Armour.Air] > 0 && type.Guns.Any(g => g.Ceiling >= 50);

    /// <summary>How many defences against the ground it wants now. More than a few win nothing: they stand at home.</summary>
    private int WantedGuards
    {
        get
        {
            int wanted = Me.Money > Rich && !_growing ? MostTurrets : 1;
            wanted += _character.Guns + GunsAhead;
            if (Spreads) return Math.Max(1, MostTurrets + _character.Guns + GunsAhead); // by what stands at its door, and for each base: Builder.Growth.cs
            // Among many players every gun at home makes the match longer, and there it should come to an end: docs/teams.md.
            // So one is enough also for the rich: each of them does more than the turrets of before.
            if (_many && !_match.IsSiege) return 1 + _character.Guns + GunsAhead;
            if (_level == BotLevel.Easy) return wanted;
            bool hurt = false;
            foreach (int i in _buildings) hurt |= _world.Quiet(i) < 60 * Second;
            // One more when the base has what it needs, and one more after an attack.
            return Math.Max(wanted, 1 + _character.Guns + Math.Min(0, GunsAhead) + (Guarding && _world.Tick > 5 * Minute ? 1 : 0) + (hurt && _world.Tick > 3 * Minute ? 1 : 0) + (_level >= BotLevel.Hard && _world.Tick > 12 * Minute ? 1 : 0));
        }
    }

    /// <summary>The defence to order now, or -1: something against aircraft as soon as it has seen some that bite, and otherwise what does most against the enemy.</summary>
    private int NextDefence(int flyers)
    {
        int against = 0, ground = 0;
        foreach (int i in _buildings) if (IsDefence(i)) { if (HitsJets(_world.TypeOf(i))) against++; else ground++; }
        if (flyers > 0 && (against < Math.Min(MostFlak, 1 + flyers / 2500) || WantsFlak && against < MostFlak) && BestDefence(air: true) is >= 0 and var guard) return guard;
        if (TheirAids(Aid.Tanks) > 0 && ground < 2 && BestDefence(air: false) is >= 0 and var answer) return answer;
        if (Count(_hangar) == 0 && (GunsAhead <= 0 || ground > 0)) return -1; // before a rush one gun comes even before the factory
        if (ShoreGun() is >= 0 and var shore) return shore;
        if (ground < WantedGuards) return BestDefence(air: false);
        if (Has(Thought.Varies) && _many && Guarding && _world.Tick > 8 * Minute && ground < WantedGuards + (_buildings.Exists(i => _world.Quiet(i) < Minute) ? 2 : 1)) return BestDefence(air: false, unknown: true);
        // Late one more, of a sort that it does not have yet: a dome over the guns, something that reaches far, a pier against ships. Not every commander does.
        return _level != BotLevel.Easy && Guarding && _world.Tick > (_many && !_match.IsSiege ? 14 : 8) * Minute && (ground == WantedGuards || Has(Thought.Domes) && _many && ground > WantedGuards && ground <= WantedGuards + 2) && _taste % 5 < 3 ? BestDefence(air: false, another: true) : -1;
    }

    private enum Sort { Near, Far, Water, Helps, Stops }

    private Sort SortOf(UnitType type) => type.OnWater ? Sort.Water : type.Damage == 0 ? Sort.Helps : type.Range >= LongShot ? Sort.Far : type.Guns.Any(g => g.Puts != null) ? Sort.Stops : Sort.Near;

    /// <summary>Whether ships are a good part of what the enemy sends.</summary>
    private bool ManyShips
    {
        get
        {
            long ships = 0, all = 0;
            foreach (UnitType enemy in _world.Types.All)
                if (!enemy.IsBuilding) { all += _expects[enemy.Index]; if (enemy.Armour == Armour.Hull) ships += _expects[enemy.Index]; }
            return ships * 6 > all;
        }
    }

    /// <param name="another">Only of a sort that it does not have.</param>
    /// <param name="unknown">Only of a type that it does not have.</param>
    private int BestDefence(bool air, bool another = false, bool unknown = false)
    {
        Consider();
        Sort[] has = another ? [.. _buildings.Where(IsDefence).Select(i => SortOf(_world.TypeOf(i)))] : [];
        bool ships = ManyShips;
        int best = -1, luck = _level switch { BotLevel.Easy => 100, BotLevel.Medium => 40, BotLevel.Hard => 20, _ => 10 }, spare = HasManyHands ? Math.Min(Me.PowerMade - Me.PowerUsed, PowerToCome) : Me.PowerMade - Me.PowerUsed;
        long most = 0;
        foreach (int type in _arsenal)
        {
            UnitType unit = _world.Types[type];
            if (HitsJets(unit) != air && !(air && HitsJets(unit)) || _noPlace.Contains(type) || PlacesMany && HasNoPlace(type) || spare + Math.Min(0, unit.Power) < 0 || _match.WhyNot(_player, type) != Lack.None) continue;
            if (another && has.Contains(SortOf(unit)) || unknown && Count(type) > 0 || unit.OnWater && !ships) continue;
            long score = GoodFor(unit, air);
            if (unit.Army is not ("nato" or "soviet")) score = score * 11 / 10; // what only its country has it knows best
            if (unit.Range >= LongShot) score = score * _character.Far / 100;
            int have = Count(type);
            // Of everything something, but some are made to stand together.
            int fond = 0;
            foreach (Bond bond in _world.Types.Bonds) if (bond.Taker == type && bond.Giver == type && have <= bond.Most) fond = bond.Damage * have;
            score = score * (100 + fond) / (100 + 90 * have);
            score = score * (100 + (int)((type * 7919L + _defended * 104_729L + _taste) % (luck + 1))) / 100;
            if (score > most) (most, best) = (score, type);
        }
        if (best >= 0) _defended++;
        return best;
    }

    /// <summary>For the match tool: what it thinks of each defence now, against the ground and against aircraft.</summary>
    internal IEnumerable<(string Id, long Ground, long Air)> Judge()
    {
        Consider();
        foreach (int type in _arsenal) yield return (_world.Types[type].Id, GoodFor(_world.Types[type]), GoodFor(_world.Types[type], air: true));
    }

    /// <summary>How well a defence does for its money against what is expected, from 0 to about 1000.</summary>
    internal long GoodFor(UnitType unit, bool air = false)
    {
        _guns = _buildings.Count(i => _world.TypeOf(i).Tab == Tab.Defences && _world.TypeOf(i).Damage > 0);
        long sum = 0, weights = 0;
        foreach (UnitType enemy in _world.Types.All)
        {
            long weight = _expects[enemy.Index];
            if (weight == 0 || enemy.IsBuilding || air != (enemy.Mover == Mover.Air && enemy.Height > 15)) continue;
            weights += weight;
            long gain = Destroys(unit, enemy, _crowd), loss = Rate(enemy, unit);
            if (unit.Stealth > 0) loss = loss * 7 / 10;
            if (unit.Buried > 0) loss = loss * (100 + unit.Buried) / 200;
            if (unit.Mends > 0) loss = loss * 85 / 100;
            if (gain > 0) sum += weight * 1000 * gain / (gain + Math.Max(loss, gain * 15 / 100) + 1);
        }
        return weights == 0 ? 0 : sum / weights;
    }

    /// <summary>What a defence takes from an enemy in a minute, for each brine-fire that it costs. What it does besides damage counts as well: an enemy that stands still for half of the time is half beaten.</summary>
    private long Destroys(UnitType unit, UnitType enemy, int crowd)
    {
        long cost = Math.Max(100, unit.Cost - unit.Power * PerPower), gain = 0;
        // The same measure as Rate: 1/1000 of the price of the enemy, for each brine-fire of its own price.
        // What only helps others is worth more, the more guns there are that it helps.
        long Worn(int percent) => enemy.Cost * (long)percent * (10 + 3 * Math.Min(_guns, 4)) / cost;
        if (_world.Types.GunFor(unit.Index, enemy.Index) is { } gun)
        {
            gain = Rate(unit, enemy) * unit.Cost / cost;
            gain = Blasted(gun, gain, crowd);
            // A slow shell at a place comes too late for whoever is quick.
            if (gun.Scatter > 0 && gun.FlightTicks(gun.Range) > Second) gain = gain * Walk / Math.Max(Walk, enemy.Speed * 2);
            gain = WithEffects(unit, enemy, gun, gain, cost, _guns);
        }
        if (unit.Aura != null && unit.Aura.Works(enemy)) gain += Worn(Spoils(unit.Aura, 0) / 2);
        int reach = enemy.Guns.Length == 0 ? 0 : _world.Types.GunFor(enemy.Index, unit.Index)?.Range ?? 0;
        if (unit.Returns > 0 && reach > 0 && reach <= unit.ReturnsWithin) gain += Rate(enemy, unit) * enemy.Cost / cost * unit.Returns / 100;
        // A dome is worth what it keeps from the base, and most against those who shoot from where nobody reaches them.
        if (unit.Dome > 0 && _world.Types.GunFor(enemy.Index, unit.Index) is { CanBeSwallowed: true } theirs) gain += Worn(Math.Min(100, unit.Store / 30 + unit.Refill) * (theirs.Range > 65_000 ? 2 : 1));
        if (unit.Guards > 0 && enemy.Guns.Any(g => g.CanBeStopped)) gain += Worn(40);
        return gain;
    }

    /// <summary>What a condition takes from an enemy, in percent: how much of the time, and how much of what he could do.</summary>
    private static int Spoils(Condition what, int reload)
    {
        int time = Math.Max(reload, what.Lasts + what.Rest), part = Math.Min(100, what.Lasts * 100 / Math.Max(1, reload == 0 ? what.Lasts : time));
        int own = what.Stops ? 100 : (100 - what.Speed) / 2;
        return part * own / 100 + (what.Then is { } then ? Spoils(then, what.Steps * Math.Max(1, reload)) / 2 : 0);
    }

    /// <summary>Around which place it looks for ground: what shoots goes to the side that faces the enemy, what floats into the harbour, and what protects or reaches very far stays in the middle.</summary>
    private int PlaceFor(UnitType type) =>
        type.OnWater ? _world.Map.Harbour(_start) : type.Dome > 0 || type.Power > 0 || type.Damage > 0 && type.Range >= LongShot || FarFromHome ? Base : _world.Map.Front(_start);

    /// <summary>The first base is gone, and what is left stands somewhere else: nothing can be built at the old front any more.</summary>
    private bool FarFromHome => Far(Base, _world.Map.Front(_start)) > 150_000L * 150_000;

    // ---- Using them ----

    /// <summary>Somebody who can make a building better goes and stands beside it, when he has nothing else to do.</summary>
    private void TendNeighbours()
    {
        if (_level == BotLevel.Easy) return;
        foreach (Bond bond in _world.Types.Bonds)
        {
            if (_world.Types[bond.Giver].IsBuilding) continue;
            foreach (int building in _buildings)
            {
                if (_world.Type[building] != bond.Taker || _mine.Any(i => _world.Type[i] == bond.Giver && (_world.DistanceBetween(i, building) < (long)bond.Reach * bond.Reach || _way[i] == _world.CellOf(building) && _world.Order[i] == OrderKind.Move))) continue;
                int free = _mine.FirstOrDefault(i => _world.Type[i] == bond.Giver && _world.Order[i] == OrderKind.None && Far(_world.CellOf(i), Base) < 150_000L * 150_000 && !IsBesideTaker(i) && !_buildings.Any(b => _world.Health[b] < _world.TypeOf(b).Health * 90 && _world.DistanceBetween(i, b) < 60_000L * 60_000), -1);
                if (free < 0) break;
                _way[free] = _world.CellOf(building);
                Give(OrderKind.Move, _way[free], [free], cautious: true);
            }
        }
    }

    /// <summary>He stands beside a building that he makes better, and stays there.</summary>
    private bool IsBesideTaker(int i)
    {
        foreach (Bond bond in _world.Types.Bonds)
            if (bond.Giver == _world.Type[i])
                foreach (int building in _buildings) if (_world.Type[building] == bond.Taker && _world.DistanceBetween(i, building) < (long)bond.Reach * bond.Reach) return true;
        return false;
    }

    /// <summary>Soldiers who would walk much less through a tunnel are sent to its mouth first. Returns those who go on foot all the way, or do not walk.</summary>
    private int[] ThroughTunnel(int[] units, int target)
    {
        int[] mouths = [.. _buildings.Where(i => _world.TypeOf(i).Tunnel)];
        if (mouths.Length < 2) return units;
        var left = new List<int>();
        foreach (int i in units)
        {
            int here = _world.CellOf(i), best = -1;
            long least = Numbers.Sqrt(Far(here, target)) * 7L / 10;
            if (_world.Kind[i] == Mover.Foot)
                foreach (int mouth in mouths)
                    if (_world.OtherEnd(mouth) is >= 0 and var end && Numbers.Sqrt(Far(here, _world.CellOf(mouth))) + (long)Numbers.Sqrt(Far(_world.CellOf(end), target)) is var way && way < least) (least, best) = (way, mouth);
            if (best < 0) { left.Add(i); continue; }
            _match.Give(new Command(_player, OrderKind.Move, _world.CellOf(best), -1, [_world.IdOf(i)]));
            _match.Give(new Command(_player, OrderKind.AttackMove, target, -1, [_world.IdOf(i)], Queue: true));
        }
        return [.. left];
    }
}
