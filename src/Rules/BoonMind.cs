namespace TidebreakWars.Rules;

/// <summary>
/// How the computer chooses powers and when it uses them. It knows what its side has seen and nothing else. Every level uses
/// all of them; the better ones look more often, lose less time and do not waste a use on something small.
/// </summary>
public sealed class BoonMind
{
    /// <param name="Reaction">Ticks between two looks.</param>
    /// <param name="Choice">Ticks until it takes one of the powers that it can choose.</param>
    /// <param name="Pause">Ticks between two uses, of whatever power.</param>
    /// <param name="Enough">What a use has to be worth, in percent of what it is for a good player.</param>
    private sealed record Habits(int Reaction, int Choice, int Pause, int Enough);

    private const int Second = Tide.TicksPerSecond;
    private static Habits Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(6 * Second, 40 * Second, 90 * Second, 60),
        BotLevel.Medium => new(3 * Second, 15 * Second, 40 * Second, 80),
        BotLevel.Hard => new(2 * Second, 5 * Second, 15 * Second, 100),
        _ => new(1 * Second, 2 * Second, 5 * Second, 100),
    };

    private const int MostPlaces = 32;              // that it compares in one look

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly Habits _habits;
    private Random64 _dice;
    private int _next, _chooseAt = -1, _pauseUntil, _jumped = -1, _jumpFor = -1;
    private readonly List<(int Building, int Until)> _tried = []; // where soldiers have jumped: not again so soon
    private readonly List<int> _own = [], _fighters = [], _enemies = [], _guns = [];    // slots: what it owns or sees, and who of them can shoot

    internal byte Who => _player;
    public BoonMind(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        _dice = new Random64(seed * 97 + (ulong)match.TurnOf(player) + 1);
        _next = 50 + _dice.Next(20);
    }

    /// <summary>For the match tool: the only powers that a player may choose, none of them, or null for all. In the game nobody sets it.</summary>
    internal static Func<Match, int, BoonKind[]?>? Only;

    private Map Map => _world.Map;
    private TeamView View => _world.Views[_side];

    public void Think()
    {
        if (_world.Tick < _next || _match.Players[_player].Out) return;
        _next = _world.Tick + _habits.Reaction;
        Choose();
        LeadJumpers();
        if (_world.Tick < _pauseUntil || _match.BoonsOf(_player) is not { Chosen.Count: > 0 } own) return;
        bool looked = false;
        foreach (BoonKind kind in own.Chosen)
        {
            if (_match.WhyNotBoon(_player, kind) != BoonLack.None || Only?.Invoke(_match, _player) is { } only && !only.Contains(kind)) continue;
            if (!looked) Look();
            looked = true;
            int cell = kind switch
            {
                BoonKind.Smoke => PlaceForSmoke(), BoonKind.Repair => PlaceForRepair(), BoonKind.Photo => PlaceForPhoto(), BoonKind.Hold => WantsSeaHeld() ? 0 : -1,
                BoonKind.Drop => PlaceToJump(), BoonKind.Rush => PlaceForRush(), _ => PlaceForDark(),
            };
            if (cell < 0 || _match.WhyNotBoon(_player, kind, cell) != BoonLack.None) continue;
            _match.Give(new Command(_player, OrderKind.UseBoon, cell, -1, [], Type: (int)kind));
            _pauseUntil = _world.Tick + _habits.Pause;
            if (kind == BoonKind.Drop && _jumpFor >= 0) _tried.Add((_jumpFor, _world.Tick + 5 * 60 * Second));
            return; // one at a time
        }
    }

    /// <summary>All are worth taking, so chance decides: no two matches are alike.</summary>
    private void Choose()
    {
        IReadOnlyList<BoonKind> offers = _match.OffersFor(_player);
        if (Only?.Invoke(_match, _player) is { } only) offers = only.Length == 0 ? [] : offers.Any(only.Contains) ? [.. offers.Where(only.Contains)] : offers; // it takes another one to get on, and never uses it
        if (offers.Count == 0) { _chooseAt = -1; return; }
        if (_chooseAt < 0) _chooseAt = _world.Tick + _habits.Choice;
        if (_world.Tick < _chooseAt) return;
        _match.Give(new Command(_player, OrderKind.ChooseBoon, -1, -1, [], Type: (int)offers[_dice.Next(offers.Count)]));
        _chooseAt = -1;
    }

    private void Look()
    {
        _own.Clear(); _fighters.Clear(); _enemies.Clear(); _guns.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side)
            {
                if (!_world.Alive[i] || _world.IsCopy(i) || _world.IsAboard(i)) continue;
                _own.Add(i);
                if (IsFighter(i) && _world.Kind[i] is not (Mover.Fixed or Mover.Air)) _fighters.Add(i);
            }
            else if (View.CanSee(i) || View.Remembers(i) && _world.TypeOf(i).IsBuilding)
            {
                _enemies.Add(i);
                if (IsFighter(i) && _world.Kind[i] != Mover.Air) _guns.Add(i);
            }
        }
    }

    private bool IsFighter(int i) => _world.TypeOf(i) is { Damage: > 0, OnlyProtects: false };
    private int CostOf(int i) => _world.TypeOf(i).Cost;
    private int Needs(int worth) => worth * _habits.Enough / 100;

    // Where a unit is. An enemy building that is out of sight stands where it was seen.
    private (int X, int Y) At(int i) => _world.Team[i] == _side || View.CanSee(i) ? (_world.X[i], _world.Y[i]) : (View.LastSeen(i).X, View.LastSeen(i).Y);

    private static bool Within((int X, int Y) a, (int X, int Y) b, long far) { long dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy < far * far; }

    private int Worth(List<int> units, (int X, int Y) at, int far) { int sum = 0; foreach (int i in units) if (Within(At(i), at, far)) sum += CostOf(i); return sum; }

    /// <summary>The middle of the units in a list for which something is worth most, and nothing when that is too little.</summary>
    private (int X, int Y)? Best(List<int> units, int enough, Func<(int X, int Y), int> worth)
    {
        (int X, int Y)? best = null;
        int most = enough - 1, step = units.Count / MostPlaces + 1;
        for (int n = 0; n < units.Count; n += step) if (At(units[n]) is var at && worth(at) is var here && here > most) (most, best) = (here, at);
        return best;
    }

    private int CellOf((int X, int Y)? at) => at is { } place ? Map.CellAt(place.X, place.Y) : -1;

    // ---- Each power ----

    /// <summary>Own fighters who drive at enemy guns and are not there yet: smoke goes between them, right before the guns.</summary>
    private int PlaceForSmoke()
    {
        int best = -1, most = Needs(2000);
        foreach (int gun in _guns)
        {
            if (_world.Kind[gun] != Mover.Fixed || CostOf(gun) < 500) continue;
            (int X, int Y) at = At(gun);
            long x = 0, y = 0;
            int count = 0, worth = 0;
            foreach (int i in _fighters)
            {
                if (_world.Kind[i] == Mover.Ship || _world.Order[i] is not (OrderKind.AttackMove or OrderKind.Attack) || Within(At(i), at, 42_000) || !Within(At(i), at, 110_000)) continue;
                x += _world.X[i];
                y += _world.Y[i];
                count++;
                worth += CostOf(i);
            }
            if (count < 3 || worth <= most) continue;
            long dx = x / count - at.X, dy = y / count - at.Y, far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
            (most, best) = (worth, Map.CellAt((int)(at.X + dx * Math.Min(far, 32_000) / far), (int)(at.Y + dy * Math.Min(far, 32_000) / far)));
        }
        return best;
    }

    /// <summary>Where most is broken: at the front or in the base.</summary>
    private int PlaceForRepair()
    {
        List<int> hurt = [.. _own.Where(i => _world.Kind[i] != Mover.Air && _world.Health[i] < _world.TypeOf(i).Health * 70)];
        return CellOf(Best(hurt, Needs(1300), at =>
        {
            long sum = 0;
            foreach (int i in hurt)
                if (Within(At(i), at, Boon.Of(BoonKind.Repair).Radius))
                    sum += (long)CostOf(i) * Math.Min(_world.TypeOf(i).IsBuilding ? 30 : 60, 100 - _world.Health[i] / _world.TypeOf(i).Health) / 100;
            return (int)sum;
        }));
    }

    /// <summary>Where a fight goes on: everything there shows and is hit harder. Smoke of the enemy is a reason too.</summary>
    private int PlaceForPhoto()
    {
        int radius = Boon.Of(BoonKind.Photo).Radius;
        foreach (Smoke smoke in _world.Smokes)
            if (smoke.Side != _side && View.SeesRim(smoke.X, smoke.Y, smoke.Radius) && smoke.Until - _world.Tick > 8 * Second && Worth(_own, (smoke.X, smoke.Y), 80_000) >= Needs(3500) && Worth(_guns, (smoke.X, smoke.Y), 90_000) >= Needs(800)) return Map.CellAt(smoke.X, smoke.Y);
        List<int> there = [.. _guns.Where(i => _world.Kind[i] != Mover.Fixed)];
        return CellOf(Best(there, Needs(3000), at => Worth(_fighters, at, 80_000) < Needs(2500) ? 0 : Worth(there, at, radius)));
    }

    /// <summary>The sea would soon take tanks that want to stay, or leave ships behind in a bay. Enemies who would be saved too count against it.</summary>
    private bool WantsSeaHeld()
    {
        int own = 0, theirs = 0;
        foreach (int i in _own) if (IsLate(i)) own += CostOf(i);
        if (own < Needs(3000)) return false;
        foreach (int i in _enemies) if (_world.Kind[i] is Mover.Land or Mover.Ship && View.CanSee(i) && IsLate(i)) theirs += CostOf(i);
        return own > 2 * theirs;
    }

    private bool IsLate(int i)
    {
        if (_world.Kind[i] is not (Mover.Land or Mover.Ship) || _world.IsCarried(i)) return false;
        int cell = _world.CellOf(i), tick = _world.Tick;
        return !Map.NeverCloses(_world.Kind[i], cell) && !Map.IsClosed(_world.Kind[i], cell, tick) && Map.UntilClosed(_world.Kind[i], cell, tick) < 25 * Second;
    }

    /// <summary>A dry place beside a building that nobody guards. When the own base is attacked they jump there.</summary>
    private int PlaceToJump()
    {
        foreach (int i in _own)
            if (_world.TypeOf(i).IsCore && Worth(_guns, At(i), 80_000) > Needs(2000) + Worth(_fighters, At(i), 80_000) && DryBeside(At(i)) is >= 0 and var home) { _jumpFor = -1; return home; }
        _tried.RemoveAll(t => _world.Tick >= t.Until);
        int best = -1, most = 0;
        foreach (int i in _enemies)
        {
            if (_world.TypeOf(i) is not { IsBuilding: true, IsOfPlace: false, OnWater: false } type || type.Cost < 600 || _tried.Exists(t => t.Building == _world.IdOf(i)) || Worth(_guns, At(i), 75_000) > 250) continue;
            int worth = CostOf(i) * (type.Income > 0 ? 3 : type.IsCore ? 2 : 1);
            if (worth > most && DryBeside(At(i)) is >= 0 and var cell) (most, best, _jumpFor) = (worth, cell, _world.IdOf(i));
        }
        return best;
    }

    private int DryBeside((int X, int Y) at)
    {
        for (int far = 18_000; far <= 34_000; far += 8000)
            for (int n = 0; n < 16; n++)
            {
                int way = (n + _player * 5) % 16;
                int x = at.X + World.WayX[way] * (far / 1000), y = at.Y + World.WayY[way] * (far / 1000);
                if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) continue;
                if (Map.CellAt(x, y) is var cell && _match.WhyNotBoon(_player, BoonKind.Drop, cell) == BoonLack.None) return cell;
            }
        return -1;
    }

    /// <summary>Those who have just come down go for the building for which they came.</summary>
    private void LeadJumpers()
    {
        foreach (UsedBoon used in _match.UsedBoons) if (used.Kind == BoonKind.Drop && used.Player == _player) _jumped = used.Works;
        if (_jumped < 0 || _world.Tick < _jumped) return;
        int from = _jumped;
        // The builder takes a new unit for itself in its next round of thinking, so they are led for a while.
        if (_world.Tick - from > 15 * Second) { _jumped = -1; return; }
        if (_world.SlotOf(_jumpFor) is not (>= 0 and var building) || !View.HasMet(building)) return;
        int[] squads = [.. Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.Player[i] == _player && _world.Kind[i] == Mover.Foot && Math.Abs(_world.Born[i] - from) <= 1 && Within(At(i), At(building), 80_000))];
        if (squads.Length > 0) _match.BuilderOf(_player)?.SendJumpers(squads, building);
    }

    /// <summary>Where most own fighters shoot at somebody.</summary>
    private int PlaceForRush()
    {
        List<int> fighting = [.. _fighters.Where(i => _world.Aim[i] >= 0 && _world.HasteOf(i) == 0)];
        return CellOf(Best(fighting, Needs(3500), at => Worth(fighting, at, Boon.Of(BoonKind.Rush).Radius)));
    }

    /// <summary>Turrets that an army stands before. What else stands there counts a little: it stops too.</summary>
    private int PlaceForDark()
    {
        List<int> stops = [.. _enemies.Where(i => _world.TypeOf(i) is { IsBuilding: true, IsOfPlace: false } && !(View.CanSee(i) && _world.IsStunned(i)))];
        return CellOf(Best(stops, Needs(900), at =>
        {
            if (Worth(_fighters, at, 90_000) < Needs(2000)) return 0;
            int sum = 0;
            foreach (int i in stops) if (Within(At(i), at, Boon.Of(BoonKind.Dark).Radius)) sum += IsFighter(i) ? CostOf(i) : CostOf(i) / 4;
            return sum;
        }));
    }
}
