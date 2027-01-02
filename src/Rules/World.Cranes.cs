namespace TidebreakWars.Rules;

// Cranes over deep water. Who holds one (Match.Landmarks.cs) has a way over it at every tide: the search takes the line of the
// crane for a road that only his side may use. A vehicle that comes to its end is not driven over but hangs on a hook, and meets
// nobody until it is down. Two lines of hooks run side by side, one for each direction, so nobody waits for an empty one.
public sealed partial class World
{
    /// <summary>mm a tick under the crane.</summary>
    public const int LiftPace = 560;
    /// <summary>Ticks that hanging on and letting down take together.</summary>
    public const int LiftWait = 50;
    private const int HookEvery = 30;               // ticks between two vehicles on one line
    private const int AsideLine = 3600;                 // mm from the middle: each line lets down on the right
    private const int Patience = 8 * Tide.TicksPerSecond;   // then it is let down between those who stand there

    private readonly int[] _aloft;                  // the crane that it hangs on, plus one, and below zero on the way back
    private readonly int[] _hookFree;               // for each crane and direction: from when the next hook is there

    /// <summary>The crane that a vehicle hangs on, or -1.</summary>
    public int CraneOf(int i) => Math.Abs(_aloft[i]) - 1;
    /// <summary>How high a vehicle hangs, from 0 on the ground to 1000.</summary>
    public int HangsHigh(int i) => _aloft[i] == 0 ? 0 : Math.Clamp(Math.Min(Tick - _setOffAt[i], _landsAt[i] - Tick) * 1000 / (LiftWait / 2), 0, 1000);

    /// <summary>One of them drives over a high bridge and the other passes below it.</summary>
    private bool IsOverAndUnder(int i, int other) => IsOver(i) && IsUnderneath(other) || IsOver(other) && IsUnderneath(i);
    private bool IsOver(int i) => Kind[i] is Mover.Land or Mover.Foot && CellOf(i) is var cell && Map.IsDeck(cell) && !Map.PassesBelow(Kind[i], cell);
    private bool IsUnderneath(int i) => Kind[i] is Mover.Ship or Mover.Hover;

    /// <summary>Whether its way goes over a crane now. Then it hangs on it as soon as a hook is free, or waits for that.</summary>
    private bool TakesCrane(int i, int target)
    {
        int crane = Kind[i] == Mover.Land ? Map.CraneAt(target) : -1;
        if (crane < 0 || !Near(i, target, 5500)) return false;
        List<PathFinder.Stop> path = _path[i];
        int beyond = _next[i];
        while (beyond < path.Count && Map.CraneAt(path[beyond].Cell) == crane) beyond++;
        if (beyond == path.Count || Map.IsShut(Team[i], target)) { if (!_queued[i]) Request(i); return true; }
        BridgePlan plan = Map.Bridges[crane].Plan;
        long wayX = plan.To[0] - plan.From[0], wayY = plan.To[1] - plan.From[1], far = Math.Max(1, Numbers.Sqrt(wayX * wayX + wayY * wayY));
        bool forth = (Map.CentreX(path[beyond].Cell) - X[i]) * wayX + (Map.CentreY(path[beyond].Cell) - Y[i]) * wayY >= 0;
        int line = 2 * crane + (forth ? 0 : 1);
        _idle[i] = 0;
        _yields[i] = Tick;
        if (Tick < _hookFree[line]) return true;
        int down = PlaceBeyond(i, forth ? plan.To : plan.From, forth ? wayX * 1000 / far : -wayX * 1000 / far, forth ? wayY * 1000 / far : -wayY * 1000 / far, Tick >= _hookFree[line] + Patience);
        if (down < 0) return true;
        // On from there: the first stop of its way that lies further.
        while (beyond < path.Count - 1 && Map.Between(path[beyond + 1].Cell, down) <= Map.Between(path[beyond].Cell, down)) beyond++;
        _next[i] = beyond;
        int dx = Map.CentreX(down) - X[i], dy = Map.CentreY(down) - Y[i];
        (_overX[i], _overY[i], _downAt[i], _setOffAt[i], _landsAt[i]) = (X[i], Y[i], down, Tick, Tick + LiftWait + Numbers.Sqrt((long)dx * dx + (long)dy * dy) / LiftPace);
        _aloft[i] = (crane + 1) * (forth ? 1 : -1);
        _hookFree[line] = Tick + HookEvery;
        Aim[i] = -1;
        Note(EventKind.SetOff, i, (int)Crossing.Lift);
        return true;
    }

    /// <summary>A free place behind the far end of a crane, on the right of its line.</summary>
    private int PlaceBeyond(int i, int[] end, long wayX, long wayY, bool anywhere)
    {
        int best = -1;
        for (int far = 5000; far <= 21_000; far += 4000)
            for (int side = AsideLine; side >= -AsideLine / 2; side -= AsideLine * 3 / 2)
            {
                int cell = Map.CellAt((int)(end[0] + (wayX * far - wayY * side) / 1000), (int)(end[1] + (wayY * far + wayX * side) / 1000));
                if (!Map.Has(cell) || !CanLand(i, cell) || Map.IsBlocked(cell)) continue;
                if (best < 0) best = cell;
                bool free = true;
                for (int other = 0; other < Count && free; other++)
                    free = other == i || !Alive[other] || Kind[other] is Mover.Air or Mover.Ship || Distance(other, _landsAt[other] != 0 ? CellOf(other) : cell) is var near && (_landsAt[other] != 0 ? CellOf(other) != cell : near > Square(TypeOf(i).Reach + TypeOf(other).Reach + 300));
                if (free) return cell;
            }
        return anywhere ? best : -1;
    }

    /// <summary>It hangs under the crane: up, across and down.</summary>
    private void Swing(int i)
    {
        int oldX = X[i], oldY = Y[i], toX = Map.CentreX(_downAt[i]), toY = Map.CentreY(_downAt[i]), all = Math.Max(1, _landsAt[i] - _setOffAt[i] - LiftWait), gone = Math.Clamp(Tick + 1 - _setOffAt[i] - LiftWait / 2, 0, all);
        X[i] = _checkX[i] = _overX[i] + (int)((long)(toX - _overX[i]) * gone / all);
        Y[i] = _checkY[i] = _overY[i] + (int)((long)(toY - _overY[i]) * gone / all);
        FaceTowards(i, toX - _overX[i], toY - _overY[i]);
        (_wayX[i], _wayY[i], _moved[i], _idle[i]) = (X[i] - oldX, Y[i] - oldY, true, 0);
        if (Tick + 1 < _landsAt[i]) return;
        _landsAt[i] = _aloft[i] = 0;
        Note(EventKind.Landed, i, (int)Crossing.Lift);
    }

    private void AddCranes(ref Hash hash)
    {
        foreach (int tick in _hookFree) hash.Add(tick);
        for (int i = 0; i < Count; i++) if (_aloft[i] != 0) hash.Add((long)i << 32 | (uint)_aloft[i]);
    }
}
