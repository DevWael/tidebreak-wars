namespace TidebreakWars.Rules;

// Mines of the computer. It lays them where enemies have passed near its own buildings, when so much has passed there that
// a field pays, and never at the door of somebody else. When it has lost units to mines, or knows of some on its side of
// the map, it sends a drone or a crew to clear the way.
public sealed partial class Builder
{
    private const int Square = 8, FieldSafe = 70_000; // Square: cells a side. FieldSafe: mm to the next enemy, for whoever lays or clears
    private const int NotAtTheirDoor = 160_000;     // mm from where an enemy started, and half of it from what he has built
    private readonly int[][] _passed = new int[2][]; // by land and by sea, for each square: the money that enemies who drove through it are worth. It fades. Made when it is needed
    private int[] _square = [];                     // for each unit: the square in which it was counted last, plus one
    private int _fadeAt, _nextField, _sweepAt;
    private int _leftMine = -1, _leftUntil;         // a mine that nobody could clear in time, and until when it goes for others

    /// <param name="From">Ticks before which it lays none: a player has to find his feet first.</param>
    /// <param name="Pause">Ticks between two fields.</param>
    /// <param name="Keeps">What it has to have: tanks come first, and a field is for money that waits.</param>
    private (int From, int Pause, int Mines, int Most, int Keeps) Minelaying => _level switch
    {
        BotLevel.Easy => (10 * Minute, 5 * Minute, 5, 10, 1000),
        BotLevel.Medium => (7 * Minute, 150 * Second, 7, 24, 1000),
        BotLevel.Hard => (6 * Minute, 90 * Second, 9, 36, 1600),
        _ => (5 * Minute, 60 * Second, 10, 45, 1500),
    };

    /// <summary>For the match tool: who lays none. In the game nobody sets it.</summary>
    internal static Func<Match, byte, bool>? WithoutMines;

    private void UseMines()
    {
        if (!_match.HasMines) return;
        ClearTheWay();
        if (WithoutMines?.Invoke(_match, _player) == true) return;
        WatchRoads();
        LayField();
    }

    /// <summary>Notes where enemies drive that it sees.</summary>
    private void WatchRoads()
    {
        if (_world.Tick < Minelaying.From / 2) return;
        int wide = Map.Width / Square, high = Map.Height / Square;
        if (_square.Length == 0) (_square, _passed[0], _passed[1]) = (new int[_world.X.Length], new int[wide * high], new int[wide * high]);
        if (_world.Tick >= _fadeAt)
        {
            _fadeAt = _world.Tick + Minute;
            foreach (int[] passed in _passed) for (int n = 0; n < passed.Length; n++) passed[n] = passed[n] * 85 / 100;
        }
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            if (type.IsBuilding || type.Mover is Mover.Air or Mover.Foot || !View.CanSee(enemy)) continue;
            int cell = Turn(at), square = cell / Map.Width / Square * wide + cell % Map.Width / Square;
            if (square >= wide * high || _square[enemy] == square + 1) continue;
            _square[enemy] = square + 1;
            _passed[type.Mover == Mover.Ship ? 1 : 0][square] += type.Cost;
        }
    }

    // ---- Laying ----

    private void LayField()
    {
        var habit = Minelaying;
        if (_world.Tick < Math.Max(habit.From, _nextField) || Me.Money < habit.Keeps || _world.MinesOf(_player) + 4 > habit.Most) return;
        _nextField = _world.Tick + 5 * Second;
        if (!_match.IsSiege && _many && Ruined) return;
        foreach (bool sea in (ReadOnlySpan<bool>)[false, true])
        {
            int[] crews = [.. _mine.Where(i => World.LaysMines(_world.TypeOf(i)) && World.LaysAtSea(_world.TypeOf(i)) == sea && _role[i] == Post.Army && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && !(sea ? false : IsBesideTaker(i)))];
            if (crews.Length == 0 || BestRoad(sea) is not { Cell: >= 0 } road) continue;
            int price = MineField.PriceOf(sea), mines = Math.Min(Math.Min(habit.Mines, habit.Most - _world.MinesOf(_player)), Math.Min(Pays(road.Worth, price), (Me.Money - habit.Keeps * 3 / 4) / price));
            if (mines < 3) continue;
            int crew = crews.OrderBy(i => Far(_world.CellOf(i), road.Cell)).First();
            if (Far(_world.CellOf(crew), road.Cell) > 220_000L * 220_000 || Map.Region(_world.Kind[crew], _world.CellOf(crew)) != Map.Region(_world.Kind[crew], road.Cell)) continue;
            // A line across the way on which they come.
            int from = EnemyHome(road.Cell), dx = from % Map.Width - road.Cell % Map.Width, dy = from / Map.Width - road.Cell / Map.Width, length = Math.Max(1, Numbers.Sqrt((long)dx * dx + (long)dy * dy));
            int half = (mines - 1) * (sea ? MineField.SeaGap : MineField.LandGap) / 2 / Map.CellSize, x = road.Cell % Map.Width, y = road.Cell / Map.Width;
            int ax = Math.Clamp(x - dy * half / length, 1, Map.Wide - 2), ay = Math.Clamp(y + dx * half / length, 1, Map.High - 2), bx = Math.Clamp(x + dy * half / length, 1, Map.Wide - 2), by = Math.Clamp(y - dx * half / length, 1, Map.High - 2);
            _match.Give(new Command(_player, OrderKind.LayMines, ay * Map.Width + ax, -1, [_world.IdOf(crew)], CellEnd: by * Map.Width + bx));
            _nextField = _world.Tick + habit.Pause;
            return;
        }
    }

    /// <summary>How many mines what has passed there is worth. A mine takes about a third of a tank or a ship.</summary>
    private static int Pays(long passed, int price) => (int)Math.Min(100, passed * 35 / 100 / price);

    private long Nearest(int[] places, int cell) { long least = long.MaxValue; foreach (int place in places) least = Math.Min(least, Far(place, cell)); return least; }

    /// <summary>The place near its own buildings where most has passed, with nobody there now and no mines of its side.</summary>
    private (int Cell, long Worth) BestRoad(bool sea)
    {
        int wide = Map.Width / Square, best = -1;
        int[] passed = _passed[sea ? 1 : 0];
        long most = 0, worth = 0;
        int[] walls = [.. _buildings.Select(_world.CellOf)];
        Mover mover = sea ? Mover.Ship : Mover.Land;
        for (int n = 0; passed != null && n < passed.Length; n++)
        {
            if (passed[n] == 0) continue;
            long sum = 0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) if (n + y * wide + x is >= 0 and var at && at < passed.Length) sum += passed[at] / (x == 0 && y == 0 ? 1 : 2);
            if (sum * 2 <= most || Pays(sum, MineField.PriceOf(sea)) < 3) continue;
            int cell = Turn((n / wide * Square + Square / 2) * Map.Width + n % wide * Square + Square / 2);
            if (!_world.CanLieAt(sea, cell) || !Map.NeverCloses(mover, cell) && Map.UntilClosed(mover, cell, _world.Tick) < 150 * Second || !IsMineGround(cell, sea)) continue;
            // Where they stop to shoot at its walls all of them come by; further out each takes another way.
            long wall = Nearest(walls, cell), rank = wall < 75_000L * 75_000 && wall > 34_000L * 34_000 ? sum * 2 : sum;
            if (rank > most) (most, best, worth) = (rank, cell, sum);
        }
        return best < 0 && sea ? HarbourMouth() : (best, worth);
    }

    /// <summary>Nobody has come by sea yet, but it knows of enemy ships: the water before its own harbour, towards them.</summary>
    private (int Cell, long Worth) HarbourMouth()
    {
        int fleet = Afloat() - 1000 + Math.Min(1500, ShipsAhead), home = Map.Harbour(_start), from = EnemyHome(home);
        if (fleet < 1200 || Count(_yard) == 0) return (-1, 0);
        int way = Math.Max(1, Numbers.Sqrt(Far(home, from)) / Map.CellSize);
        for (int far = 28; far <= 64; far += 6)
            for (int aside = 0; aside <= 40; aside = aside > 0 ? -aside : -aside + 8)
            {
                if (aside < -32) break;
                int dx = from % Map.Width - home % Map.Width, dy = from / Map.Width - home / Map.Width;
                int x = home % Map.Width + (dx * far - dy * aside) / way, y = home / Map.Width + (dy * far + dx * aside) / way;
                if (OnMap(x, y) && y * Map.Width + x is var cell && _world.CanLieAt(true, cell) && (Map.NeverCloses(Mover.Ship, cell) || Map.UntilClosed(Mover.Ship, cell, _world.Tick) > 150 * Second) && IsMineGround(cell, true)) return (cell, fleet);
            }
        return (-1, 0);
    }

    private bool IsMineGround(int cell, bool sea)
    {
        long near = sea ? 170_000 : 110_000;
        if (!_buildings.Exists(b => Far(_world.CellOf(b), cell) < near * near) || _buildings.Exists(b => Far(_world.CellOf(b), cell) < 24_000L * 24_000)) return false;
        for (int p = 0; p < _match.Players.Length; p++) if (_match.Setup.Players[p].Side != _side && Far(Map.Home(_world.StartOf(p), Mover.Land), cell) < (long)NotAtTheirDoor * NotAtTheirDoor) return false;
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).IsBuilding ? Far(at, cell) < (long)NotAtTheirDoor * NotAtTheirDoor / 4 : View.CanSee(enemy) && Far(at, cell) < (long)FieldSafe * FieldSafe) return false;
        foreach (Mine mine in _world.Mines) if (mine.Side == _side && mine.Sea == sea && Far(Map.CellAt(mine.X, mine.Y), cell) < 30_000L * 30_000) return false;
        return true;
    }

    // ---- Clearing ----

    /// <summary>It knows of mines in its way, and has nobody who could clear them: one more drone than usual.</summary>
    private bool NeedsSweeper => _sweepAt > _world.Tick && !_mine.Exists(i => _role[i] == Post.Sweeper);

    private void ClearTheWay()
    {
        if (_world.Mines.Count == 0 && !_mine.Exists(i => _role[i] == Post.Sweeper)) return;
        int sweepers = 0;
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Sweeper) continue;
            int next = MineNear(_way[i], i, 60_000);
            bool late = next >= 0 && _world.Tick - _sentAt[i] > 90 * Second;
            if (late) (_leftMine, _leftUntil) = (next, _world.Tick + 150 * Second);
            if (next < 0 || late) { (_role[i], _way[i]) = (Post.Army, -1); continue; }
            sweepers++;
            if (_world.Order[i] == OrderKind.None && !_world.IsMoving(i)) GoSweeping(i, next);
        }
        int hit = _world.MineHitWhen[_player], here = hit > 0 && _world.Tick - hit < 4 * Minute ? _world.MineHitAt[_player] : -1;
        if (_level == BotLevel.Easy && (here < 0 || _world.MineHits[_player] < 3) || sweepers >= (_level >= BotLevel.Hard ? 2 : 1)) return;
        // First where it was hit, then what lies on its own side of the map.
        int from = here >= 0 && MineNear(here, -1, 60_000) >= 0 ? here : Base, target = MineNear(from, -1, from == here ? 60_000 : 250_000);
        if (target < 0 || from != here && !IsNear(target)) return;
        int best = -1;
        foreach (int i in _mine)
        {
            if (_role[i] is not Post.Army || MineNear(target, i, 1000) < 0 || _world.TypeOf(i).Role != Role.Scout && _world.Order[i] != OrderKind.None || IsBesideTaker(i) || !CanSweep(i, target)) continue;
            if (best < 0 || Far(_world.CellOf(i), target) / Hurry(i) < Far(_world.CellOf(best), target) / Hurry(best)) best = i;
        }
        if (best < 0) { _sweepAt = _world.Tick + Minute; return; }
        (_role[best], _way[best], _sentAt[best]) = (Post.Sweeper, target, _world.Tick);
        GoSweeping(best, target);

        long Hurry(int i) => Math.Max(1, (long)_world.SpeedOf(i) * _world.SpeedOf(i) / 1000);
    }

    /// <summary>Whether somebody gets there and is not shot at once.</summary>
    private bool CanSweep(int i, int cell)
    {
        if (_world.Kind[i] == Mover.Air) return Flak(cell, cell) == 0 && Flak(_world.CellOf(i), cell) == 0;
        return MayGo(i, cell) && Map.Region(_world.Kind[i], _world.CellOf(i)) == Map.Region(_world.Kind[i], cell) && !_armed.Exists(e => Far(e.Cell, cell) < (long)FieldSafe * FieldSafe);
    }

    /// <summary>The mine nearest to a cell that its side knows of, as a cell, or -1.</summary>
    /// <param name="who">Only one that this unit can clear, or -1.</param>
    private int MineNear(int cell, int who, long reach)
    {
        int best = -1;
        long nearest = reach * reach;
        foreach (Mine mine in _world.Mines)
        {
            if (mine.Side == _side || !mine.IsKnownTo(_side) || who >= 0 && mine.Sea && _world.Kind[who] != Mover.Air || who >= 0 && !_world.CanClear(who)) continue;
            int at = Map.CellAt(mine.X, mine.Y);
            if (who < 0 && _world.Tick < _leftUntil && Far(at, _leftMine) < 20_000L * 20_000) continue;
            if (Far(at, cell) < nearest) (nearest, best) = (Far(at, cell), at);
        }
        return best;
    }

    /// <summary>A drone flies over the field. A crew stops before it and works its way in.</summary>
    private void GoSweeping(int i, int mine)
    {
        int here = _world.CellOf(i), way = Numbers.Sqrt(Far(here, mine)) / Map.CellSize, short_ = _world.Kind[i] == Mover.Air ? 0 : Math.Min(way, 10);
        if (way == 0 || way <= short_) return; // near enough: it goes on by itself
        int x = mine % Map.Width + (here % Map.Width - mine % Map.Width) * short_ / way, y = mine / Map.Width + (here / Map.Width - mine / Map.Width) * short_ / way;
        Give(OrderKind.Move, y * Map.Width + x, [i], cautious: true);
    }
}
