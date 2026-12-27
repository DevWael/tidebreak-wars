namespace TidebreakWars.Rules;

// Patrol: a unit goes from point to point for ever, and fights on the way. Every leg is an attack-move, so all that crews know
// about fights, aircraft and the tide holds here too. This file only says where the next leg leads, who waits for whom, and
// which points are left out because the sea is in the way.
//
// An order Patrol adds one point. The first point is where the unit stands when the patrol begins. With CellEnd the way is
// closed into a circle; without it the unit goes there and back. With other orders behind it, it goes round once and then on.
public sealed partial class World
{
    private const int Regroup = 15 * Tide.TicksPerSecond;   // how long whoever is first at a point waits for the others
    private const int LongWait = 15 * Tide.TicksPerSecond;  // a point is left out when the sea would hold the unit up for longer
    private const int PatrolRest = 15 * Tide.TicksPerSecond; // when it can get nowhere it looks again after this time
    private const int Early = 10 * Tide.TicksPerSecond;     // a patrol leaves the flats this much earlier than who only stands there
    private const int TurnsBefore = 15_000;                 // mm: so far ahead of the reach of an enemy an unarmed patrol turns round
    private const int AtPoint = 12_000;                     // mm: it stands at a point

    // None of these is made with Each: they only count in the fingerprint of units that patrol or escort, so all other matches
    // keep the number they always had.
    private readonly List<int>[] _rounds;   // the points of a patrol, each unit with places of its own. Empty: it does not patrol
    private readonly bool[] _circle;        // after the last point comes the first one again
    private readonly int[] _leg;            // how many points it has come to or left out, plus one: says where it goes now
    private readonly int[] _missed;         // points in a row that it could not go to. For an escort: failed tries to follow
    private readonly int[] _band;           // the group that got the order together, or 0
    private readonly int[] _reached;        // the tick in which it came to the last point, or 0
    private readonly int[] _left;           // the cell plus one where it left its way for a fight, or 0
    private readonly int[] _restUntil;      // it does not try again before this tick
    private int _bands;                     // groups so far

    /// <summary>Whether a unit goes round and round between points.</summary>
    public bool IsOnPatrol(int i) => _rounds[i].Count > 0;

    /// <summary>A patrol or an escort: an order that does not end by itself.</summary>
    public bool HasStanding(int i) => _ward[i] != 0 || _rounds[i].Count > 0;

    /// <summary>What a unit was told to do. Order says what it is doing for that now: a patrol, for example, is one attack-move after another.</summary>
    public OrderKind OrderOf(int i) => _ward[i] != 0 ? OrderKind.Escort : IsOnPatrol(i) ? OrderKind.Patrol : Order[i];

    /// <summary>The points of a patrol, whether it is a circle, the number of the point it goes to, and whether it is on the way back. No points: it does not patrol.</summary>
    public (int[] Points, bool Circle, int Next, bool Back) PatrolOf(int i) => IsOnPatrol(i) ? ([.. _rounds[i]], _circle[i], PointAt(i, _leg[i]), GoesBack(i)) : ([], false, 0, false);

    /// <summary>Something waits for a unit that has nothing to do: more orders, or the next leg of a patrol.</summary>
    private bool HasMore(int i) => _ward[i] == 0 && (_plan[i].Count > 0 || _rounds[i].Count > 0);

    private int PeriodOf(int i) => _circle[i] ? _rounds[i].Count : 2 * _rounds[i].Count - 2;

    private bool GoesBack(int i) => !_circle[i] && _leg[i] % PeriodOf(i) is var n && (n == 0 || n >= _rounds[i].Count);

    private int PointAt(int i, int leg)
    {
        int period = PeriodOf(i), n = leg % period;
        return _circle[i] || n < _rounds[i].Count ? n : period - n;
    }

    /// <summary>A new order: patrol and escort are over.</summary>
    private void EndStanding(int i)
    {
        _rounds[i].Clear();
        _circle[i] = false;
        _leg[i] = _missed[i] = _band[i] = _reached[i] = _left[i] = _restUntil[i] = _ward[i] = 0;
    }

    private void AddStanding(ref Hash hash, int i)
    {
        if (!_circle[i] && (_leg[i] | _missed[i] | _band[i] | _reached[i] | _left[i] | _restUntil[i] | _ward[i] | _rounds[i].Count) == 0) return;
        foreach (int number in (ReadOnlySpan<int>)[_circle[i] ? 1 : 0, _leg[i], _missed[i], _band[i], _reached[i], _left[i], _restUntil[i], _ward[i], _rounds[i].Count]) hash.Add(number);
        foreach (int cell in _rounds[i]) hash.Add(cell);
    }

    /// <summary>The orders Patrol and Escort.</summary>
    private void ObeyStanding(Command command, int[] units)
    {
        if (command.Kind == OrderKind.Escort) { ObeyEscort(command, units); return; }
        bool closes = command.CellEnd >= 0;
        if (!closes && !Map.InGrid(command.Cell)) return;
        int band = ++_bands;
        foreach (IGrouping<int, int> group in units.GroupBy(i => Type[i]))
        {
            int[] all = [.. group];
            for (int n = 0; n < all.Length; n++)
            {
                int i = all[n], place = closes ? -1 : Slot(all, n, command.Cell);
                if (command.Queue && IsOnPatrol(i) && _plan[i].Count == 0) { AddPoint(i, place); continue; }
                if (command.Queue && (Order[i] != OrderKind.None || _plan[i].Count > 0 || HasStanding(i))) { _plan[i].Add((OrderKind.Patrol, place, -1, band)); continue; }
                _plan[i].Clear();
                StartAfresh(i, command.Cautious);
                if (!BeginPatrol(i, place, band)) Halt(i);
            }
        }
    }

    private bool BeginPatrol(int i, int place, int band)
    {
        EndStanding(i);
        if (place < 0) return false; // a circle needs points first
        Unlock(i);
        Halt(i);
        Release(i);
        _rounds[i].Add(CellOf(i));
        _rounds[i].Add(place);
        (_leg[i], _band[i], _guard[i]) = (1, band, -1);
        // The points that follow at once belong to it.
        while (_plan[i].Count > 0 && _plan[i][0].Kind == OrderKind.Patrol)
        {
            AddPoint(i, _plan[i][0].Cell);
            _plan[i].RemoveAt(0);
        }
        return true;
    }

    /// <summary>One more point at the end, or nothing (-1): then the way becomes a circle. It keeps going to where it goes now.</summary>
    private void AddPoint(int i, int place)
    {
        int next = PointAt(i, _leg[i]), rounds = (_leg[i] - 1) / PeriodOf(i);
        bool back = GoesBack(i);
        if (place >= 0) _rounds[i].Add(place);
        else if (_rounds[i].Count > 2) _circle[i] = true;
        _leg[i] = back && !_circle[i] || next == 0 ? PeriodOf(i) - next : next;
        _leg[i] += rounds * PeriodOf(i); // whoever of the group has begun the next round stays ahead of the others
        _missed[i] = 0;
    }

    /// <summary>Called when a leg of a patrol has ended at its point.</summary>
    private void ReachPoint(int i)
    {
        if (!IsOnPatrol(i) || Order[i] != OrderKind.AttackMove) return;
        _leg[i]++;
        _missed[i] = 0;
        _reached[i] = Math.Max(1, Tick);
    }

    /// <summary>It turns to the next point, because it cannot go to this one now.</summary>
    private void LeaveOut(int i)
    {
        Halt(i);
        _leg[i]++;
        _missed[i]++;
    }

    /// <summary>
    /// Two that come from opposite sides can block each other for good. Who goes round and round meets the others again and again,
    /// so sooner or later that happens to him: after 12 seconds on the spot he turns round and lets the other one pass.
    /// </summary>
    private bool GivesUpLeg(int i)
    {
        if (_idle[i] < 6 || !IsOnPatrol(i) || Order[i] != OrderKind.AttackMove || _step[i] >= 0) return false;
        LeaveOut(i);
        _idle[i] = 0;
        return true;
    }

    /// <summary>A unit on patrol has nothing to do: it sets off for the next point, or waits. False when the patrol is over.</summary>
    private bool TakeNextLeg(int i)
    {
        // With more to do it goes round once.
        if (_missed[i] < PeriodOf(i) && HasGoneRound(i)) { EndStanding(i); return false; }
        if (Tick < _restUntil[i]) return true;
        if (!TypeOf(i).Jet)
        {
            if (Aim[i] >= 0 || _step[i] >= 0 || _queued[i]) return true; // first it finishes what it does here
            if (_reached[i] > 0 && Tick - _reached[i] < Regroup && !IsLate(i, CellOf(i), Tick) && ((Tick + _beat[i]) % 5 != 0 || WaitsForOthers(i))) return true;
        }
        int period = PeriodOf(i);
        for (; _missed[i] < 2 * period; _leg[i]++, _missed[i]++)
        {
            // The last point of the round can be one that it does not have to go to. Not when that is so for all of them: then it waits.
            if (_missed[i] < period && HasGoneRound(i)) { EndStanding(i); return false; }
            int cell = _rounds[i][PointAt(i, _leg[i])];
            if (Near(i, cell, AtPoint)) continue; // it stands there already
            Release(i);
            Go(i, OrderKind.AttackMove, cell);
            if (Order[i] == OrderKind.None) continue; // it can never get there
            _guard[i] = -1;
            _left[i] = _reached[i] = 0;
            _pace[i] = PaceOfBand(i);
            return true;
        }
        // Nowhere to go now.
        _missed[i] = 0;
        if (HasGoneRound(i)) _leg[i] = 1; // it has been nowhere, so that was no round
        _restUntil[i] = Tick + PatrolRest;
        LeaveTheFlats(i);
        return true;
    }

    /// <summary>Whether a unit with more to do has been at all points once, there and back.</summary>
    private bool HasGoneRound(int i) => _plan[i].Count > 0 && _leg[i] > 1 && (_leg[i] - 1) % PeriodOf(i) == 0;

    /// <summary>Whether somebody of its group is still on the way to the point where it stands. Nobody waits for a jet, and no jet waits.</summary>
    private bool WaitsForOthers(int i)
    {
        for (int other = 0; other < Count; other++)
            if (_band[other] == _band[i] && Alive[other] && _leg[other] < _leg[i] && !TypeOf(other).Jet) return true;
        return false;
    }

    /// <summary>The group travels at the speed of its slowest.</summary>
    private int PaceOfBand(int i)
    {
        int slowest = DrySpeed(i);
        for (int other = 0; other < Count; other++)
            if (_band[other] == _band[i] && Alive[other] && !TypeOf(other).Jet) slowest = Math.Min(slowest, DrySpeed(other));
        return slowest;
    }

    /// <summary>The speed by which a way is judged. Who goes slowly for the sake of others must not count on being quick when the sea comes.</summary>
    private int TravelSpeed(int i) => _pace[i] > 0 && _step[i] < 0 && HasStanding(i) ? Math.Min(SpeedOf(i), _pace[i]) : SpeedOf(i);

    /// <summary>
    /// Whether a unit on patrol or escort does not take the way that was found for it: there is none, the sea would catch it at the
    /// end, or hold it up for long. A patrol then leaves the point out. Only when it can go nowhere else it waits for the sea, on
    /// safe ground like everybody.
    /// </summary>
    private bool Refuses(int i, bool found, PathFinder finder)
    {
        if (!HasStanding(i) || _goal[i] < 0 || Order[i] is not (OrderKind.AttackMove or OrderKind.Escort)) return false;
        bool patient = IsOnPatrol(i) && _missed[i] >= PeriodOf(i);
        if (found && !IsLate(i, _goal[i], Tick + finder.Duration) && !IsLateOnTheWay(i) && (patient || WaitOn(i) <= LongWait))
        {
            if (_ward[i] != 0) _missed[i] = 0;
            return false;
        }
        if (IsOnPatrol(i)) LeaveOut(i);
        else { Halt(i); _restUntil[i] = Tick + Math.Min(6, ++_missed[i]) * 5 * Tide.TicksPerSecond; }
        LeaveTheFlats(i);
        return true;
    }

    /// <summary>Who cannot go on does not wait where the sea comes: low ground on the way home may close long before the place where it stands. Soldiers swim.</summary>
    private void LeaveTheFlats(int i)
    {
        if (Kind[i] is not (Mover.Foot or Mover.Air) && !Map.NeverCloses(Map.Shore(Kind[i]), CellOf(i))) GoToSafety(i, OrderKind.Retreat);
    }

    /// <summary>
    /// Whether the sea has closed a place at a tick, or will soon close it. Like IsTrap, but it leaves earlier: who comes to the flats
    /// again and again is caught by every small delay on the way.
    /// </summary>
    private bool IsLate(int i, int cell, int tick)
    {
        Mover kind = Map.Shore(Kind[i]);
        if (Kind[i] == Mover.Air || TypeOf(i).Skates || Map.NeverCloses(kind, cell)) return false;
        return Map.IsClosed(kind, cell, tick) || IsTrap(Team[i], Type[i], cell, tick)
            || Map.UntilClosed(kind, cell, tick) < Map.RetreatTime(Team[i], kind, TypeOf(i).Speed, cell) * (long)Settings.RetreatPercent / 100 + Settings.RetreatExtra + Early;
    }

    /// <summary>Whether a unit would be on ground that the sea takes soon after. The search for ways allows that; for somebody who is delayed again and again it is too near. Soldiers swim.</summary>
    private bool IsLateOnTheWay(int i)
    {
        if (Kind[i] == Mover.Foot) return false;
        long at = (long)Tick << 4;
        for (int n = 0; n < _path[i].Count; n++)
        {
            at = Math.Max(at + DriveOver(i, _path[i][n].Cell, at), (long)_path[i][n].NotBefore << 4);
            if (n % 4 == 0 && IsLate(i, _path[i][n].Cell, (int)(at >> 4))) return true;
        }
        return false;
    }

    /// <summary>How long a unit drives over a cell, in 1/16 ticks, as RouteStillWorks counts it.</summary>
    private long DriveOver(int i, int cell, long at) => 2400L * 16 / Math.Max(1, PathFinder.SpeedOn(Map, TypeOf(i).Tread, TravelSpeed(i), cell, (int)(at >> 4), Wades(i)));

    /// <summary>How long the sea holds a unit up on its way.</summary>
    private int WaitOn(int i)
    {
        long wait = 0, at = (long)Tick << 4;
        foreach (PathFinder.Stop stop in _path[i])
        {
            at += DriveOver(i, stop.Cell, at);
            long opens = (long)stop.NotBefore << 4;
            if (opens <= at) continue;
            wait += opens - at;
            at = opens;
        }
        return (int)(wait >> 4);
    }

    /// <summary>The place from which a unit does not go far in a fight: its post, or for a patrol where it left its way. -1: it has none.</summary>
    private int PostOf(int i) => Order[i] == OrderKind.None ? _guard[i] : Order[i] == OrderKind.AttackMove && IsOnPatrol(i) ? _left[i] - 1 : -1;

    /// <summary>A patrol that thinks about leaving its way remembers where that was.</summary>
    private void NoteTheWay(int i)
    {
        if (Order[i] == OrderKind.AttackMove && IsOnPatrol(i) && (_left[i] == 0 || _step[i] < 0 && IsMoving(i))) _left[i] = CellOf(i) + 1;
    }

    /// <summary>
    /// Who cannot fight turns round before the enemy, if there is another point to go to. It looks further than the crews in
    /// a fight do: an anti-air battery reaches as far as they look.
    /// </summary>
    private bool TurnsRound(int i)
    {
        if (!IsOnPatrol(i) || Order[i] != OrderKind.AttackMove || _march[i] < 0 || !KeepsBack(i) && TypeOf(i).Damage > 0 || _missed[i] >= PeriodOf(i)) return false;
        long dx = Map.CentreX(_march[i]) - X[i], dy = Map.CentreY(_march[i]) - Y[i], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), ahead = Math.Min(far, TurnsBefore);
        (dx, dy) = (dx * ahead / far, dy * ahead / far);
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (Team[enemy] == Team[i] || !Shows(i, enemy)) continue;
            long reach = TypeOf(enemy).Jams > 0 && TypeOf(i).IsDrone ? JamsWithin(enemy) : ReachOf(enemy, i);
            if (reach == 0) continue;
            long ex = X[enemy] - X[i], ey = Y[enemy] - Y[i], there = (ex - dx) * (ex - dx) + (ey - dy) * (ey - dy);
            // Only if it would come nearer.
            if (there > (reach + 6000) * (reach + 6000) || there >= ex * ex + ey * ey) continue;
            LeaveOut(i);
            return true;
        }
        return false;
    }
}
