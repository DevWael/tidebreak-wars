namespace TidebreakWars.Rules;

// What the computer player knows of a hidden map, what it makes of the rest, and how it finds out more.
public sealed partial class Bot
{
    private const int Stale = 60 * Tide.TicksPerSecond; // after this long a unit it lost sight of can be anywhere
    private const int Half = Forecast.Most;

    private readonly TeamView _view;
    private readonly int[] _x, _y, _health;             // where and how each unit is, as far as it knows
    private readonly bool[] _knows, _sees, _scouts;
    private readonly int[] _wayOf, _sentAt;             // for each scout: the cell it goes to, and since when
    private int _nextTrip, _pause;
    private readonly Queue<(int X, int Y, int Until)> _graves = new(); // where scouts were lost, and how long it remembers that

    private bool KnowsVent(int vent) => vent >= _vents.Length || _view.Knows(VentCell(vent));

    /// <summary>Nobody can send units to a vent that he has not found.</summary>
    private Duty ToVent(int vent, int delay = 0) => KnowsVent(vent) ? new Duty(Goal.Vent, vent, delay) : default;

    /// <summary>The slot of a unit, also of one that was lost where it could not see that. -1 when a new unit has the slot.</summary>
    private int KnownSlot(int id) => _world.Generation[id & 0xFFFF] == id >> 16 ? id & 0xFFFF : -1;

    /// <summary>Brings its picture of all units and vents up to date.</summary>
    private void Remember()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            _sees[i] = _view.CanSee(i);
            _knows[i] = _sees[i];
            if (_sees[i]) { (_x[i], _y[i], _health[i]) = (_world.X[i], _world.Y[i], _world.Health[i]); continue; }
            if (_world.Team[i] == _team || !_view.Remembers(i)) continue;
            (int x, int y, int health, int tick) = _view.LastSeen(i);
            if (_world.Tick - tick > Stale) continue;
            (_x[i], _y[i], _health[i], _knows[i]) = (x, y, health, true);
        }
        for (int v = 0; v < _vents.Length; v++)
        {
            // Everybody hears who took a vent. How far somebody is with taking one, only those who see it know.
            int owner = _forecast.KnownOwner[v] = _match.Owner[v];
            bool sees = _view.Sees(VentCell(v));
            _forecast.KnownTaker[v] = sees ? _match.Taker[v] : owner;
            _forecast.KnownCapture[v] = sees ? _match.Capture[v] : owner < 0 ? 0 : Match.CaptureTime;
        }
    }

    /// <summary>
    /// Both sides get the same units at the same time, so it can count: what has come by now, less what it saw fall and
    /// what it knows the place of, must be somewhere. It takes them to be at the enemy's base and at the vents he holds.
    /// </summary>
    private void GuessTheRest()
    {
        for (int n = 1; n < _world.Sides; n++) GuessTheRest((_team + n) % _world.Sides);
    }

    private void GuessTheRest(int side)
    {
        int players = _match.Setup.Players.Count(p => p.Side == side);
        if (players == 0) return;
        int count = 0, missing = 0;
        Span<int> of = stackalloc int[_world.Types.Count];
        for (int type = 0; type < of.Length; type++) of[type] = _match.Supplied(side, type) - _view.FallenOf(side, type);
        for (int i = 0; i < _world.Count; i++) if (_knows[i] && _world.Team[i] == side) { count++; of[_world.Type[i]]--; }
        foreach (ref int n in of) { n = Math.Max(0, n); missing += n; }
        int room = Math.Max(0, Match.ArmyLimit * players - count);
        for (int type = 0; type < of.Length; type++)
        {
            UnitType unit = _world.Types[type];
            int left = missing <= room ? of[type] : of[type] * room / missing, home = _world.Map.Home(StartOf(side), unit.Mover), places = 1;
            bool MayGuard(int v) => _match.Owner[v] == side && KnowsVent(v) && !_view.Sees(VentCell(v)) && !_world.Map.IsClosed(unit.Mover, VentCell(v), _world.Tick);
            for (int v = 0; v < _vents.Length; v++) if (MayGuard(v)) places++;
            int share = left / places;
            for (int v = 0; v < _vents.Length; v++) if (MayGuard(v)) { Suppose(unit, share, _vents[v].X, _vents[v].Y); left -= share; }
            Suppose(unit, left, Map.CentreX(home), Map.CentreY(home));
        }

        int StartOf(int of) => _world.StartOf(Array.FindIndex(_match.Setup.Players, p => p.Side == of)); // of the first of several allies

        void Suppose(UnitType unit, int left, int x, int y)
        {
            for (; left > 0 && _groups.Count - _mine < Half; left -= 6)
            {
                int size = Math.Min(6, left);
                _groups.Add(new Group { Team = side, Start = StartOf(side), Type = unit, Count = size, X = x, Y = y, Health = size * unit.Health * 9 / 10 });
                _members.Add([]);
            }
        }
    }

    // ---- Scouts ----

    /// <summary>Sends its fastest units to where it knows least. Until all vents are found they never rest.</summary>
    private void Explore()
    {
        bool searching = !Enumerable.Range(0, _vents.Length).All(KnowsVent);
        int out_ = 0;
        while (_graves.TryPeek(out var old) && old.Until < _world.Tick) _graves.Dequeue();
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_scouts[i]) continue;
            if (!_world.Alive[i])
            {
                // The next one waits a little and stays away from there.
                _graves.Enqueue((_x[i], _y[i], _world.Tick + 2 * Stale));
                _pause = _world.Tick + 15 * Tide.TicksPerSecond;
                Dismiss(i);
                continue;
            }
            if (_world.Health[i] < _world.TypeOf(i).Health * 50) { Dismiss(i); continue; }
            out_++;
            bool done = _view.Sees(_wayOf[i]) || _world.Order[i] == OrderKind.None && _world.Tick - _sentAt[i] > Tide.TicksPerSecond;
            if (!done && Danger(_wayOf[i]) == 0) continue;
            int next = WhereToLook(i, searching ? 1 : 40);
            if (!done && next == _wayOf[i]) continue; // still the best place, in spite of the danger
            if (next < 0)
            {
                Dismiss(i);
                _nextTrip = _world.Tick + _skill.ScoutRest;
                out_--;
            }
            else if (!Go(i, next)) return;
        }
        if (_world.Tick < _pause || _world.Tick < _nextTrip && !searching) return;
        for (int wanted = searching && Level > BotLevel.Easy ? 2 : _skill.Scouts; out_ < wanted; out_++)
        {
            int best = -1;
            for (int n = 0; n < _world.Count; n++)
            {
                if (!_world.Alive[n] || _world.Player[n] != _player || _scouts[n] || _world.Aim[n] >= 0 || _world.Health[n] < _world.TypeOf(n).Health * 80) continue;
                if (best < 0 || _world.TypeOf(n).Speed > _world.TypeOf(best).Speed) best = n;
            }
            if (best < 0) return;
            int next = WhereToLook(best, searching ? 1 : 40);
            if (next < 0) { _nextTrip = _world.Tick + _skill.ScoutRest; return; }
            if (!Go(best, next)) return;
        }

        bool Go(int i, int cell)
        {
            if (!Pay()) return false;
            (_scouts[i], _wayOf[i], _sentAt[i], _duty[i]) = (true, cell, _world.Tick, default);
            Send(OrderKind.Move, cell, [i]);
            return true;
        }

        void Dismiss(int i) => (_scouts[i], _duty[i]) = (false, default);
    }

    /// <summary>The place that would tell it the most for the way there, or -1 when nothing is worth a trip.</summary>
    private int WhereToLook(int scout, int least)
    {
        const int step = 4, look = 5;                   // in cells of sight
        const int dry = 4, hint = 60;                   // what a place counts where no vent can be, and one where a vent must be
        int best = -1, bestValue = least, region = _world.Map.Region(_world.Kind[scout], _world.CellOf(scout));
        bool hasAll = Enumerable.Range(0, _vents.Length).All(KnowsVent);
        // Everything comes in pairs, one for each side. So who has found one vent knows about where the other is.
        int[] hints = _world.Map.Plan.Starts.Length > 2 ? [] : [.. Enumerable.Range(0, _vents.Length).Where(v => !KnowsVent(v) && KnowsVent(_vents.Length - 1 - v)).Select(v => _world.Map.Mirror(VentCell(_vents.Length - 1 - v)))];
        int wide = _view.Land.UsedWide, high = _view.Land.UsedHigh;
        for (int cy = step / 2; cy < high; cy += step)
            for (int cx = step / 2; cx < wide; cx += step)
            {
                // Both sides count from their own corner.
                int x = !_turned ? cx : wide - 1 - cx, down = _world.Map.South(_start), y = down > 0 ? cy : high - 1 - cy;
                int cell = MapCell(x, y);
                if (_world.Map.Region(_world.Kind[scout], cell) != region) continue;
                // What the way there costs is quickly said, and a place cannot tell more than this: so most of them fall out here.
                long wayX = Map.CentreX(cell) - _world.X[scout], wayY = Map.CentreY(cell) - _world.Y[scout];
                int value = -Numbers.Sqrt(wayX * wayX + wayY * wayY) / 4000, most = 25 * 10 + hint * hints.Length;
                if (value + most <= bestValue || (value -= Danger(cell)) + most <= bestValue) continue;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int sx = x + dx * look, sy = y + dy * look;
                        if ((uint)sx >= wide || (uint)sy >= high) continue;
                        int at = sy * _view.Land.Wide + sx;
                        if (!_view.Vision.KnowsCell(at)) value += hasAll || MayHoldVent(MapCell(sx, sy)) ? 10 : dry;
                        else if (!_view.Vision.SeesCell(at)) value += Math.Min(5, (_world.Tick - _view.Vision.LostSightAt(at)) / (15 * Tide.TicksPerSecond));
                    }
                foreach (int place in hints) if (Map.Between(place, cell) < 60_000L * 60_000) value += hint;
                for (int other = 0; other < _world.Count; other++)
                    if (_scouts[other] && other != scout && Map.Between(_wayOf[other], cell) < 100_000L * 100_000) value -= 60;
                if (value > bestValue) { bestValue = value; best = cell; }
            }
        return best;
    }

    /// <summary>
    /// Vents lie where the tide comes and goes, so that is where a scout looks first. When all unknown land counted alike, the
    /// nearest hill decided which way he went, in every match the same, and on some maps one side found its vents much later.
    /// </summary>
    private bool MayHoldVent(int cell) => _world.Map.IsTidal(cell);

    /// <summary>The cell of the map in the middle of a cell of sight. That is a corner of four, and each side takes the one on its own side.</summary>
    private int MapCell(int x, int y) =>
        Map.CellAt(x * Sightlines.CellSize + Sightlines.CellSize / 2 - (_turned ? 1 : 0), y * Sightlines.CellSize + Sightlines.CellSize / 2 - (_world.Map.South(_start) > 0 ? 0 : 1));

    /// <summary>How much a scout would suffer at a place from the enemies it knows of.</summary>
    private int Danger(int cell)
    {
        int danger = 0;
        for (int g = _mine; g < _known; g++)
        {
            long dx = Map.CentreX(cell) - _groups[g].X, dy = Map.CentreY(cell) - _groups[g].Y, near = _groups[g].Type.Range + 10_000;
            if (_groups[g].Type.Range > 0 && dx * dx + dy * dy < near * near) danger += 25 * _groups[g].Count;
        }
        foreach ((int x, int y, _) in _graves)
        {
            long dx = Map.CentreX(cell) - x, dy = Map.CentreY(cell) - y;
            if (dx * dx + dy * dy < 60_000L * 60_000) danger += 50;
        }
        return danger;
    }
}
