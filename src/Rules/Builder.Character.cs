namespace TidebreakWars.Rules;

// How the character of a commander leans what the computer thinks: what it likes, when it goes, where to, in how many groups, and when it
// has had enough. The numbers are in data/game/characters.csv, one row for each country, and nothing here asks which country it is.
public sealed partial class Builder
{
    /// <summary>For the match tool: another character than that of the country, to see what it is worth.</summary>
    internal static Func<Match, byte, Character?>? CharacterFor;

    private const long AtPlace = 70_000L * 70_000;  // square mm: who is this near to where he was sent is there
    private const int LooksFor = 90 * Second;       // so long it waits for somebody to look before it attacks all the same
    private const int TurnsBack = 25 * Second;      // so long before it is too late it calls its tanks home
    private const int LeastGroup = 3;               // strength of a group that can do something by itself
    private const int Quick = 7500 / Tide.TicksPerSecond; // mm in a tick: who drives so fast gets away again
    private const long Elsewhere = 120_000L * 120_000; // square mm: nearer than this it is the same place

    private readonly Character _character;
    private readonly int[] _wing;                   // attackers: 0 the main army, else the group of a split attack that they belong to
    private int _unfitSince = -1;                   // since when it would attack, if its army were in a better state
    private int _lookAt = -1, _lookSince;           // where it wants to have a look before it attacks, and since when
    private int _heldSince = -1;                    // since when an attack that could begin waits for that look
    private int _scouts, _scoutsLost, _scoutLostAt; // how many it had when it last counted, how many it lost shortly after each other, and when the last one
    private readonly Dictionary<int, int> _struckAt = []; // only looked up: since when somebody of it is at a place
    private readonly Dictionary<int, int> _wasThere = []; // only looked up: when it left a place that it had raided

    /// <summary>The plan with some buildings further in front, or one more of them.</summary>
    private static int[] Prefer(int[] plan, IEnumerable<(int Type, int Place)> first)
    {
        var list = plan.ToList();
        foreach ((int type, int place) in first)
        {
            if (type < 0) continue;
            int at = list.FindIndex(Math.Min(place, list.Count), t => t == type);
            if (at >= 0) list.RemoveAt(at);
            list.Insert(Math.Min(place, list.Count), type);
        }
        return [.. list];
    }

    /// <summary>For tests: who is out on an attack or a raid, and where he was sent.</summary>
    internal IEnumerable<(int Unit, bool Raids, int Way)> Out => _mine.Where(i => _role[i] is Post.Attacker or Post.Raider).Select(i => (i, _role[i] == Post.Raider, _way[i]));

    // ---- When ----

    /// <summary>Whether tanks set off now, for who does not go when everybody goes. In a sea that stands still, and with money without end, nobody waits for the water.</summary>
    private bool IsMoment(TidePhase phase, SeaClock clock, bool land)
    {
        if (_character.Moment != Moment.Turn || Map.Clock.Still || Spreads) return land;
        // While the water goes, and a moment after it: he is there when others begin to think of it.
        return phase == TidePhase.Falling && clock.TicksToNextPhase(_world.Tick) < 70 * Second || land && (phase == TidePhase.Falling || phase == TidePhase.Ebb && clock.TicksToNextPhase(_world.Tick) > Tide.RisingAt * clock.Slower - 40 * Second);
    }

    /// <summary>Whether it lets this low water pass, because it is in no hurry. In a slow sea it does not wait for hours, and never with money without end.</summary>
    private bool IsEarly(int tide) => tide <= _character.Late && _character.Late > 0 && _world.Tick < _character.Late * 14 * 60 * Second && !Spreads;

    /// <summary>Whether whoever swims or floats sets off already: the water comes.</summary>
    private bool RidesIn(TidePhase phase, SeaClock clock) => _character.Moment != Moment.Low && phase == TidePhase.Rising && clock.TicksToNextPhase(_world.Tick) < 45 * Second;

    /// <summary>Whether somebody goes with the ships: hovercraft do when their commander comes with the water.</summary>
    private bool GoesBySea(int i) => _world.Kind[i] == Mover.Ship || _world.Kind[i] == Mover.Hover && _character.Moment == Moment.High;

    /// <summary>Whether the army is in the state in which its commander lets it go.</summary>
    private bool IsFit(IReadOnlyCollection<int> units)
    {
        if (_character.Fit == 0 || units.Count == 0) return true;
        long now = 0, whole = 0;
        foreach (int i in _mine) if (_role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, Jet: false } type) (now, whole) = (now + (long)type.Cost * _world.Health[i] / type.Health, whole + type.Cost);
        if (_unfitSince < 0) _unfitSince = _world.Tick;
        // Whoever only scratches it keeps it at home for a while, and not for ever: it asks for less and less.
        bool fit = now >= whole * Math.Max(0, _character.Fit - (_world.Tick - _unfitSince) / (4 * Second));
        if (fit) _unfitSince = -1;
        return fit;
    }

    /// <summary>Whether it has seen the place where it wants to go. It sends somebody to look, and does not wait for ever for what he says: whoever shoots down all scouts gains a while and no more.</summary>
    private bool HasLooked(int target)
    {
        if (_character.Looks == 0) return true;
        if (_heldSince < 0) _heldSince = _world.Tick;
        if (_world.Tick - LookedAt(target) >= _character.Looks * Second && _world.Tick - _heldSince < LooksFor)
        {
            if (_lookAt < 0) (_lookAt, _lookSince) = (target, _world.Tick);
            else if (Far(_lookAt, target) > Elsewhere) _lookAt = target;
            return false;
        }
        _lookAt = _heldSince = -1;
        return true;
    }

    /// <summary>Whether it sends no new scout for a while. Else it spends all that it earns on them, against an enemy who shoots down every one: so Hard lost 19 of 24 matches and Admiral 23. Easy does not think of it, and missions were weighed without it.</summary>
    private bool MournsScouts => _level > BotLevel.Easy && _match.Setup.Mission == null && _scoutsLost > 0 && _world.Tick - _scoutLostAt < Math.Min(_scoutsLost, 5) * 30 * Second;

    private void CountScouts()
    {
        int now = _mine.Count(i => _world.TypeOf(i).Role == Role.Scout);
        if (now < _scouts) (_scoutsLost, _scoutLostAt) = (_scoutsLost + _scouts - now, _world.Tick);
        else if (_world.Tick - _scoutLostAt > 4 * 60 * Second) _scoutsLost = 0;
        _scouts = now;
    }

    /// <summary>Before its hour comes it sends somebody to where it will go, so that nobody waits then.</summary>
    private void LookAhead()
    {
        if (_character.Looks == 0 || _lookAt >= 0 && _world.Tick - _lookSince < LooksFor) return;
        _lookAt = -1;
        if (Strength(_mine) * 10 < _army * 6 || _many && _rival < 0) return;
        int target = _many ? Goal(Base, false, true) : Target(Base, false, true);
        if (target >= 0 && _world.Tick - LookedAt(target) > _character.Looks * Second * 2 / 3) (_lookAt, _lookSince) = (target, _world.Tick);
    }

    // ---- Until when ----

    /// <summary>Those who have had enough: badly hurt, called home by the water, or long enough at one place. Who wins stays.</summary>
    private void CallHome(int[] away)
    {
        if (!_character.Leaves && _character.Stays == 0) return;
        var home = new List<int>();
        foreach (int i in away)
        {
            if (_role[i] != Post.Attacker || _world.Kind[i] is Mover.Ship or Mover.Air) continue;
            bool late = _character.Leaves && _world.Kind[i] == Mover.Land && !Spreads && IsLastMoment(i);
            if (!late && (_character.Stays == 0 || _world.Aim[i] < 0 || !IsLongThere(_world.CellOf(i)))) continue;
            if (IsWinning(i, away)) continue;
            home.Add(i);
        }
        if (home.Count == 0) return;
        foreach (int i in home) (_role[i], _sentAt[i], _way[i]) = (Post.Army, _world.Tick, -1);
        Give(OrderKind.Move, Map.Front(_start), home, cautious: true);
    }

    /// <summary>Whether a tank still gets home over the flats before the sea comes, and soon will not. Who has no flats behind him has time.</summary>
    private bool IsLastMoment(int i)
    {
        int here = _world.CellOf(i), left = Map.Clock.Still ? 0 : TimeToCross(), needs = TimeFor(here, Base, [i]) + 10 * Second;
        return left > needs && left < needs + TurnsBack && Far(here, Base) > 130_000L * 130_000 && !HasRoad(here, Base);
    }

    /// <summary>Whether somebody of it fights around a place for longer than its commander likes. Whoever comes back later begins anew.</summary>
    private bool IsLongThere(int cell)
    {
        int place = cell / Map.Width / 40 * Map.Width + cell % Map.Width / 40, tick = _world.Tick;
        if (!_struckAt.TryGetValue(place, out int since) || tick - since > (_character.Stays + 60) * Second) _struckAt[place] = since = tick;
        return tick - since > _character.Stays * Second;
    }

    // ---- Where ----

    /// <summary>The strength from which on it goes for the heart of a base.</summary>
    private int StrongNow => Strong * _character.Aims / 100;

    /// <summary>
    /// Splits an attack: each group goes for something else, far from what the others go for. The quick ones have the longest way. Groups that
    /// could do nothing by themselves are not made.
    /// </summary>
    /// <returns>Those who are left for the first place.</returns>
    private int[] Fan(int[] ready, int target)
    {
        foreach (int i in ready) _wing[i] = 0;
        int groups = Math.Min(_character.Fronts, Strength(ready) / LeastGroup);
        if (groups < 2) return ready;
        int[] left = [.. ready.OrderByDescending(_world.SpeedOf).ThenBy(i => i)];
        var places = new List<int> { target };
        for (int share = Strength(ready) * OneStrong / groups; places.Count < groups;)
        {
            int next = OtherPlace(places), sent = 0;
            if (next < 0) break;
            int[] group = [.. left.TakeWhile(i => (sent += _world.TypeOf(i).Cost) - _world.TypeOf(i).Cost < share)];
            places.Add(next);
            if (_many && !CanCross(Base, next, group)) continue;
            Give(OrderKind.AttackMove, next, group, cautious: true);
            foreach (int i in group) _wing[i] = places.Count - 1;
            left = [.. left.Except(group)];
        }
        return left;
    }

    /// <summary>What is worth an attack and lies far from some other places: the nearest building of the enemy that is not made to shoot. Or -1.</summary>
    private int OtherPlace(List<int> places)
    {
        int best = -1;
        long least = long.MaxValue;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_many && _world.Player[enemy] != _rival || _world.TypeOf(enemy) is not { IsBuilding: true, OnWater: false, Damage: 0, IsOfPlace: false } || Far(Base, at) >= least) continue;
            if (places.Exists(p => Far(p, at) < Elsewhere) || !CanReach(at, false)) continue;
            (least, best) = (Far(Base, at), at);
        }
        // Nothing known? A vent on the other half may well have an owner, and everybody knows where vents are.
        if (best >= 0 || EnemyHome(Base) is not (>= 0 and var home)) return best;
        foreach (Vent vent in Map.Vents)
            if (Far(home, vent.Cell) < Far(Base, vent.Cell) && Far(home, vent.Cell) < least && !places.Exists(p => Far(p, vent.Cell) < Elsewhere) && CanReach(vent.Cell, false)) (least, best) = (Far(home, vent.Cell), vent.Cell);
        return best;
    }

    /// <summary>Who floats does not stop where the ships have to: hovercraft go on to what stands on land.</summary>
    /// <returns>The ships.</returns>
    private int[] OverWater(int[] ready)
    {
        int[] floats = [.. ready.Where(i => _world.Kind[i] == Mover.Hover)];
        if (floats.Length == 0) return ready;
        bool strong = Strength(floats) >= StrongNow;
        int goal = _many ? Goal(Base, false, strong) : Target(Base, false, strong);
        if (goal >= 0) Give(OrderKind.AttackMove, goal, floats, cautious: true);
        return [.. ready.Except(floats)];
    }

    // ---- Raids ----

    /// <summary>
    /// Several raids at the same time, each with a prey of its own. Whoever stays nowhere for long is gone before help comes, and does not
    /// come back to the same place at once.
    /// </summary>
    private void RaidInPacks()
    {
        int tick = _world.Tick, packs = 0;
        var taken = new List<int>();
        foreach (IGrouping<int, int> pack in _mine.Where(i => _role[i] == Post.Raider).GroupBy(i => _way[i]).ToArray())
        {
            int[] fit = [.. pack.Where(i => _world.Health[i] > _world.TypeOf(i).Health * 40 && !IsTooRough(i, pack.Key, away: true))];
            bool there = fit.Any(i => Far(_world.CellOf(i), pack.Key) < AtPlace), done = there && _character.Stays > 0 && IsLongThere(pack.Key);
            int goal = fit.Length < Math.Min(2, _character.Raid) ? -1 : !done && IsPrey(pack.Key) ? pack.Key : PreyFor(_world.CellOf(fit[0]), taken, pack.Key);
            if (done || there && goal != pack.Key) _wasThere[pack.Key] = tick;
            foreach (int i in pack)
            {
                if (goal >= 0 && fit.Contains(i)) continue;
                (_role[i], _sentAt[i]) = (Post.Army, tick);
                Give(OrderKind.Move, Map.Front(_start), [i]);
            }
            if (goal < 0) continue;
            packs++;
            taken.Add(goal);
            int[] free = [.. fit.Where(i => _way[i] != goal || _world.Aim[i] < 0 && _world.Order[i] == OrderKind.None)];
            foreach (int i in free) _way[i] = goal;
            if (free.Length > 0) Give(OrderKind.AttackMove, goal, free);
        }
        if (packs >= _character.Packs || !_character.Tides && !IsNightForRaids && Map.Clock.Phase(tick) == TidePhase.Ebb) return;
        int[] ready = [.. ReadyToRaid().Concat(QuickOnLand(tick))];
        int size = Math.Max(_character.Raid, Math.Min(MostRaiders, ready.Length / (_character.Packs - packs)));
        for (int n = 0; packs < _character.Packs && ready.Length - n >= _character.Raid; packs++, n += size)
        {
            int prey = PreyFor(Base, taken, -1);
            if (prey < 0) return;
            taken.Add(prey);
            int[] party = [.. ready.Skip(n).Take(size).Where(i => _world.Kind[i] is not (Mover.Land or Mover.Foot) || CanCross(Base, prey, [i]))];
            if (party.Length < Math.Min(2, _character.Raid)) continue;
            foreach (int i in party) (_role[i], _way[i]) = (Post.Raider, prey);
            Give(OrderKind.AttackMove, prey, party);
        }
    }

    /// <summary>Whoever raids at every water also sends the quick ones on wheels, while the sea leaves them the time to come back.</summary>
    private IEnumerable<int> QuickOnLand(int tick)
    {
        SeaClock clock = Map.Clock;
        if (!_character.Tides || !clock.Still && (clock.Phase(tick) != TidePhase.Ebb || clock.TicksToNextPhase(tick) < 50 * Second)) return [];
        return _mine.Where(i => _role[i] == Post.Army && _world.Kind[i] is Mover.Land or Mover.Foot && _world.TypeOf(i) is { Armour: not Armour.Heavy, Damage: > 0, Speed: >= Quick, Role: not Role.Flak } && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70);
    }

    private bool IsPrey(int cell) => Enemies().Exists(e => e.Cell == cell && IsWorthRaid(_world.TypeOf(e.Unit)));

    private static bool IsPreyType(UnitType type) => type.OnVent || type.Role is Role.GoldRefinery or Role.OilRefinery;

    /// <summary>The nearest unguarded thing that earns money for the enemy, where nobody else of it goes and nobody was just now.</summary>
    private int PreyFor(int from, List<int> taken, int not)
    {
        int best = _level >= BotLevel.Hard && !taken.Exists(t => !IsPrey(t)) ? TruckToHunt(from) : -1;
        if (best >= 0) return best;
        long least = long.MaxValue;
        foreach ((int enemy, int at) in Enemies())
            if (at != not && IsWorthRaid(_world.TypeOf(enemy)) && !taken.Contains(at) && !Guarded(at) && (!_many || _world.Player[enemy] == _rival || Far(from, at) < 500_000L * 500_000)
                && !(_wasThere.TryGetValue(at, out int when) && _world.Tick - when < 90 * Second) && PreyWay(from, enemy, at) is var way && way < least) (least, best) = (way, at);
        return best;
    }
}
