namespace TidebreakWars.Rules;

// The computer grows with base vehicles: when its own base stands and nobody presses it, it sends one with guards to a place
// that is worth it, and builds there what holds the place and makes units. Whoever has lost his base and still has such a
// vehicle unfolds it at once.
public sealed partial class Builder
{
    /// <param name="From">The tick from which it thinks of a second base.</param>
    /// <param name="Until">From then on what it has must do: with new bases all the time no match would end.</param>
    /// <param name="Bases">How many it wants altogether.</param>
    /// <param name="Guards">Strength that goes with the vehicle.</param>
    /// <param name="Purse">Money that it wants to have before it orders one.</param>
    private sealed record SettleHabits(int From, int Until, int Bases, int Guards, int Purse);

    private SettleHabits OnBases => _level switch
    {
        BotLevel.Easy => new(16 * Minute, 30 * Minute, 2, 0, 4000),
        BotLevel.Medium => new(10 * Minute, 20 * Minute, 2, 3, 3000),
        BotLevel.Hard => new(8 * Minute, 18 * Minute, 2, 5, 3000),
        _ => new(6 * Minute, 18 * Minute, 3, 7, 2500),
    };

    private const long OwnGround = 200_000L * 200_000;  // square mm: nearer to a base it brings nothing new
    private int _settler = -1, _settleAt = -1;      // the id of the vehicle that is under way, and the middle of the base it will be
    private int _settleFrom, _settleLost, _leaveAt; // not before this tick; how many were lost in a row; when the vehicle follows its guards
    private readonly Dictionary<int, int> _shunned = []; // only looked up: until when it leaves a place alone

    private bool IsBase(int i) => _world.TypeOf(i).Role == Role.Command;
    private IEnumerable<int> Bases => _buildings.Where(IsBase);

    /// <summary>All buildings are gone, but not the vehicle: it unfolds as near as it can.</summary>
    private void BeginAgain()
    {
        int vehicle = _mine.FirstOrDefault(i => _world.TypeOf(i).Role == Role.BaseVehicle, -1);
        if (vehicle < 0 || _match.Settlers.Exists(s => s.Unit == _world.IdOf(vehicle))) return;
        int here = _world.CellOf(vehicle);
        for (int n = 0; n < 4000; n++)
        {
            (int x, int y) = Around(n);
            (x, y) = (here % Map.Width + 2 * x, here / Map.Width + 2 * y);
            if (!OnMap(x, y) || y * Map.Width + x is var cell && _match.CheckUnfold(_player, vehicle, cell, false) != Site.Fine) continue;
            SendVehicle(vehicle, y * Map.Width + x);
            return;
        }
    }

    private void SendVehicle(int vehicle, int cell) => _match.Give(new Command(_player, OrderKind.Unfold, cell, -1, [_world.IdOf(vehicle)], Cautious: true));

    private void Settle()
    {
        int vehicle = _mine.FirstOrDefault(i => _world.TypeOf(i).Role == Role.BaseVehicle, -1);
        if (vehicle < 0)
        {
            if (_settler >= 0 && !Bases.Any(b => _world.CellOf(b) == _settleAt))
            {
                // It was lost on the way. Each time it waits longer.
                _shunned[_settleAt] = _world.Tick + 10 * Minute;
                _settleFrom = _world.Tick + 3 * Minute * ++_settleLost;
            }
            else if (_settler >= 0) _settleLost = 0;
            _settler = -1;
            if (WantsBase() && FindPlace(-1) >= 0) OrderVehicle();
            return;
        }
        _role[vehicle] = Post.Settler;
        if (!Bases.Any()) { BeginAgain(); return; }
        int id = _world.IdOf(vehicle), here = _world.CellOf(vehicle);
        bool goes = _match.Settlers.Exists(s => s.Unit == id);
        if (_settler != id) (_settler, _settleAt, _leaveAt) = (id, -1, 0);
        bool danger = IsInDanger(here);
        if (_settleAt >= 0 && (danger && !Bases.Any(b => Far(_world.CellOf(b), here) < 80_000L * 80_000) || Guarded(_settleAt) || !IsFree(_settleAt)))
        {
            // Back to the walls, and somewhere else next time.
            _shunned[_settleAt] = _world.Tick + 4 * Minute;
            _settleAt = -1;
            Give(OrderKind.Move, _world.CellOf(Bases.MinBy(b => Far(_world.CellOf(b), here))), [vehicle], cautious: true);
            _leaveAt = _world.Tick + 30 * Second;
            return;
        }
        if (_settleAt < 0)
        {
            if (danger || _world.Tick < _leaveAt || FindPlace(vehicle) is not (>= 0 and var place)) return;
            _settleAt = place;
            _leaveAt = _world.Tick + SendGuards(place) * Second;
        }
        if (goes || _world.Tick < _leaveAt || _world.Order[vehicle] != OrderKind.None || !CanSettle(here, _settleAt, vehicle)) return;
        SendVehicle(vehicle, _settleAt);
        _leaveAt = _world.Tick + 10 * Second;
    }

    /// <summary>Whether it gets there: on ground that the sea never covers, or over the flats in time.</summary>
    private bool CanSettle(int from, int to, int vehicle) => _match.DryGround[from] is > 0 and var ground && ground == _match.DryGround[to] || vehicle >= 0 && CanCross(from, to, [vehicle]);

    private bool WantsBase()
    {
        if (_match.LacksCommand(_player) || Me.Queue.Any(j => _world.Types[j.Type].Role == Role.BaseVehicle) || !Bases.Any() || _world.Tick < _settleFrom) return false;
        if (Spreads) return IsSafeToSpread; // where money is no question, only safety is
        SettleHabits habits = OnBases;
        int tick = _world.Tick, bases = Bases.Count();
        if (tick < habits.From || !_match.UnlimitedMoney && tick > habits.Until || bases >= habits.Bases + Wealth / 4) return false;
        // The last two are there to finish it: then everything goes into the army.
        if (_many && _match.Players.Length > 2 && _match.Players.Count(p => !p.Out) <= 2) return false;
        // Who is behind puts everything into his army. A weak player with two bases only makes a match long.
        if (_many && _level > BotLevel.Easy) for (int p = 0; p < _match.Players.Length; p++) if (IsEnemy(p) && _power[p] > Strength(_mine)) return false;
        if (_many && Ruined || Me.Money < habits.Purse || !Guarding || Strength(_mine) < 6 + 4 * bases || IsPressed) return false;
        return _level == BotLevel.Easy || !Bases.Any(b => !HasOutfit(b)); // the last one is not finished yet
    }

    /// <summary>Whether enemies with weapons are at its own buildings now.</summary>
    private bool IsPressed => Enemies().Any(e => _world.TypeOf(e.Unit) is { IsBuilding: false, Damage: > 0 } && View.CanSee(e.Unit) && IsAtBuilding(e.Cell, mine: true));

    private bool IsInDanger(int cell)
    {
        int foes = 0, friends = 1;
        foreach ((int at, int danger) in _armed) if (Far(at, cell) < 80_000L * 80_000) foes += danger;
        if (foes == 0) return false;
        foreach (int i in _mine) if (Far(_world.CellOf(i), cell) < 70_000L * 70_000) friends += _world.TypeOf(i).Damage > 0 ? _world.TypeOf(i).Cost / OneStrong : 0;
        return foes > friends;
    }

    private void OrderVehicle()
    {
        int type = _match.Own(_player, Role.BaseVehicle);
        if (type >= 0 && _match.WhyNot(_player, type) == Lack.None) _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, type)], Type: type));
    }

    /// <summary>Whether no base stands near a place, of whomever: neither its own nor one that it knows of.</summary>
    private bool IsFree(int cell)
    {
        foreach (int b in Bases) if (Far(_world.CellOf(b), cell) < OwnGround) return false;
        foreach (int b in _theirs) if (IsBase(b) && Far(_world.CellOf(b), cell) < OwnGround) return false;
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).IsBuilding && Far(at, cell) < OwnGround) return false;
        return true;
    }

    /// <summary>The best place for one more base, or -1. What it can earn there counts, and that it is nearer to it than to every enemy.</summary>
    private int FindPlace(int vehicle)
    {
        int best = -1, from = vehicle >= 0 ? _world.CellOf(vehicle) : Base;
        long most = 0;
        foreach (int cell in _match.BasePlaces)
        {
            if (_shunned.TryGetValue(cell, out int until) && _world.Tick < until || !View.Knows(cell)) continue;
            int way = Metres(from, cell);
            if (way > (_level >= BotLevel.Hard ? 800 : 550) || Far(EnemyHome(cell), cell) * 8 / 10 < Far(Base, cell) || !IsFree(cell) || Guarded(cell)) continue;
            if (Map.Region(Mover.Land, cell) != Map.Region(Mover.Land, from) || vehicle >= 0 && _match.CheckUnfold(_player, vehicle, cell, false) != Site.Fine) continue;
            long worth = Riches(cell) * 1000L / (300 + way) * (CanSettle(from, cell, -1) ? 3 : 2);
            if (worth > most) (most, best) = (worth, cell);
        }
        return best;
    }

    /// <summary>What a base at a place could live from and help to hold, in points.</summary>
    private int Riches(int cell)
    {
        int points = 40;
        for (int v = 0; v < Map.Vents.Length; v++)
        {
            if (Far(Map.Vents[v].Cell, cell) > 170_000L * 170_000) continue;
            points += _match.Owner[v] == _side ? 45 : _match.Owner[v] < 0 ? 60 : 25;
        }
        foreach (Landmark place in _match.Landmarks) if (Far(place.Cell, cell) < 170_000L * 170_000) points += 30;
        foreach (GoldField field in _match.Gold) if (View.Knows(field.Cell) && Far(field.Cell, cell) < (field.Fresh ? 330_000L * 330_000 : 170_000L * 170_000)) points += Math.Min(70, field.Seen[_side] / 300);
        return points;
    }

    /// <summary>A part of the army goes ahead and looks whether the place is free.</summary>
    /// <returns>How many seconds the vehicle waits before it follows.</returns>
    private int SendGuards(int place)
    {
        int wanted = OnBases.Guards * OneStrong, sent = 0;
        if (wanted == 0) return 0;
        var guards = new List<int>();
        foreach (int i in _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, Jet: false } && _world.Kind[i] is Mover.Land or Mover.Hover && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 60)
            .OrderBy(i => Far(_world.CellOf(i), Base)).ThenBy(i => i))
        {
            if (sent >= wanted) break;
            if (!CanCross(_world.CellOf(i), place, [i])) continue;
            guards.Add(i);
            sent += _world.TypeOf(i).Cost;
        }
        if (guards.Count == 0) return 0;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        Give(OrderKind.AttackMove, place, guards, cautious: true);
        return 12;
    }

    // ---- What stands around a second base ----

    private Role[] Outfit => _level switch
    {
        BotLevel.Easy => [],
        BotLevel.Medium => [Role.Turret, Role.Barracks],
        _ => [Role.Turret, Role.AntiAir, Role.Barracks, Role.Factory],
    };

    private bool HasNear(int home, int type) => _buildings.Any(b => _world.Type[b] == type && Far(_world.CellOf(b), _world.CellOf(home)) < 125_000L * 125_000);
    private bool HasOutfit(int home) => _world.CellOf(home) == Base || !_world.IsFolding(home) && Outfit.All(role => _match.Own(_player, role) is var type && (Count(type) == 0 || HasNear(home, type)));

    /// <summary>The base for which a building is, when it is not for the first one: a second base that has none of its kind yet. Or -1.</summary>
    private int BranchFor(int type)
    {
        if (!Outfit.Contains(_world.Types[type].Role)) return -1;
        int first = Base;
        foreach (int home in Bases.OrderBy(b => _world.Born[b]).ThenBy(b => b))
            if (_world.CellOf(home) != first && !_world.IsFolding(home) && !HasNear(home, type) && !Guarded(_world.CellOf(home))) return _world.CellOf(home);
        return -1;
    }

    /// <summary>The next building for a second base, or -1.</summary>
    private int NextForBranch()
    {
        if (Spreads) return -1; // then each base gets its share of everything: see BaseFor
        foreach (Role role in Outfit)
            if (_match.Own(_player, role) is >= 0 and var type && Count(type) > 0 && Queued(type) == 0 && BranchFor(type) >= 0 && _match.WhyNot(_player, type) == Lack.None) return type;
        return -1;
    }
}
